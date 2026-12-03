import CryptoKit
import Foundation

/// HTTP attempts for Round 1. The renderer and playback deadlines do not run
/// here, so waiting for an upstream quota cannot change a matcher decision.
actor BenchmarkSnapshotHTTP {
    static let shared = BenchmarkSnapshotHTTP()
    @TaskLocal static var trace: BenchmarkTrace?

    enum Mode: String { case capture, replay }
    enum Failure: Error {
        case missingSnapshot(String)
        case corruptSnapshot(String)
        case transport(Int)
        case circuitOpen(rateLimited: Bool)
    }

    private struct RequestKey: Codable {
        let url: URL
        let method: String
        let headers: [String: String]
        let body: Data?
    }

    private struct Attempt: Codable {
        let requested: RequestKey
        let responseURL: URL?
        let status: Int?
        let headers: [String: String]
        let body: Data
        let urlError: Int?
        let capturedAt: Date
        let startedAt: Date?
    }

    private let session: URLSession = {
        let config = URLSessionConfiguration.ephemeral
        config.urlCache = nil
        config.httpShouldSetCookies = false
        config.httpMaximumConnectionsPerHost = 1
        return URLSession(configuration: config)
    }()
    private var mode: Mode?
    private var directory: URL?
    private var perHost = 3.2
    private var active = 0
    private var concurrency = 2
    private var globalReady = 0.0
    private var hostReady: [String: Double] = [:]
    private var hostClosed: Set<String> = []
    private var rateLimitedHosts: Set<String> = []
    private var emptySodaResponses = 0
    private var retryFailures = false
    private var network = 0
    private var disk = 0
    private var missing = 0
    private var pending: [String: Task<Attempt, Error>] = [:]

    func configure(mode: Mode, root: String, interval: Double, concurrency: Int, retryFailures: Bool) throws {
        let url = URL(fileURLWithPath: root, isDirectory: true).appendingPathComponent("v2", isDirectory: true)
        if mode == .capture {
            try FileManager.default.createDirectory(at: url, withIntermediateDirectories: true,
                                                    attributes: [.posixPermissions: 0o700])
        }
        self.mode = mode
        directory = url
        perHost = interval
        self.concurrency = concurrency
        self.retryFailures = retryFailures
    }

    func data(for request: URLRequest) async throws -> (Data, URLResponse)? {
        guard let directory, let mode else { return nil }
        guard let url = request.url, let host = url.host else { throw URLError(.badURL) }
        let requestKey = RequestKey(url: url, method: request.httpMethod ?? "GET",
                                    headers: request.allHTTPHeaderFields ?? [:], body: request.httpBody)
        var canonicalBody = requestKey.body
        if request.value(forHTTPHeaderField: "Content-Type")?.hasPrefix("application/json") == true,
           let body = requestKey.body, let object = try? JSONSerialization.jsonObject(with: body) {
            canonicalBody = try JSONSerialization.data(withJSONObject: object, options: .sortedKeys)
        }
        let key = RequestKey(url: url, method: requestKey.method, headers: requestKey.headers, body: canonicalBody)
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.sortedKeys, .withoutEscapingSlashes]
        let digest = SHA256.hash(data: try encoder.encode(key)).map { String(format: "%02x", $0) }.joined()
        let file = directory.appendingPathComponent(digest + ".plist")
        let frozen: Attempt?
        if FileManager.default.fileExists(atPath: file.path) {
            guard let read = try? PropertyListDecoder().decode(Attempt.self, from: Data(contentsOf: file)) else {
                throw Failure.corruptSnapshot(file.lastPathComponent)
            }
            frozen = read
        } else {
            frozen = nil
        }
        let attempt: Attempt
        if let frozen, !(mode == .capture && retryFailures && failed(frozen)) {
            disk += 1
            attempt = frozen
        } else if mode == .replay {
            missing += 1
            Self.trace?.addRequest(url: url, key: digest, status: nil, error: "missing_snapshot")
            throw Failure.missingSnapshot(digest)
        } else if let existing = pending[digest] {
            attempt = try await existing.value
        } else {
            let task = Task { try await capture(request, requestKey, host: host, file: file) }
            pending[digest] = task
            defer { pending.removeValue(forKey: digest) }
            attempt = try await task.value
        }
        Self.trace?.addRequest(url: url, key: digest, status: attempt.status,
                               error: attempt.urlError.map { code in
                                   if code == -99999 { return "paused_host" }
                                   if code == -99998 { return "paused_ratelimit" }
                                   return String(code)
                               },
                               body: attempt.body)
        if let code = attempt.urlError {
            if code == -99999 || code == -99998 { throw Failure.circuitOpen(rateLimited: code == -99998) }
            throw Failure.transport(code)
        }
        guard let status = attempt.status,
              let response = HTTPURLResponse(url: attempt.responseURL ?? url, statusCode: status,
                                             httpVersion: nil, headerFields: attempt.headers) else {
            throw Failure.corruptSnapshot(file.lastPathComponent)
        }
        return (attempt.body, response)
    }

    private func capture(_ original: URLRequest, _ key: RequestKey, host: String, file: URL) async throws -> Attempt {
        let encoder = PropertyListEncoder()
        let runID = UUID().uuidString
        for retry in 0..<3 {
            let attempt: Attempt
            if try await reserve(host) {
                var request = original
                request.timeoutInterval = max(10, original.timeoutInterval)
                let startedAt = Date()
                do {
                    let (body, result) = try await session.data(for: request)
                    guard let response = result as? HTTPURLResponse else { throw URLError(.badServerResponse) }
                    let headers = response.allHeaderFields.reduce(into: [String: String]()) { result, header in
                        result[String(describing: header.key)] = String(describing: header.value)
                    }
                    attempt = Attempt(requested: key, responseURL: response.url, status: response.statusCode,
                                      headers: headers, body: body, urlError: nil, capturedAt: Date(), startedAt: startedAt)
                } catch {
                    attempt = Attempt(requested: key, responseURL: nil, status: nil, headers: [:], body: Data(),
                                      urlError: (error as? URLError)?.code.rawValue ?? -1, capturedAt: Date(), startedAt: startedAt)
                }
                active -= 1
                if host == "api.qishui.com", attempt.status == 200 {
                    emptySodaResponses = attempt.body.isEmpty ? emptySodaResponses + 1 : 0
                    if emptySodaResponses >= 3 { hostClosed.insert(host) }
                }
                let initial = file.deletingPathExtension().lastPathComponent
                let history = file.deletingLastPathComponent().appendingPathComponent("\(initial)-\(runID)-\(retry).attempt")
                try encoder.encode(attempt).write(to: history, options: .atomic)
            } else {
                attempt = Attempt(requested: key, responseURL: nil, status: nil, headers: [:], body: Data(),
                                  urlError: rateLimitedHosts.contains(host) ? -99998 : -99999,
                                  capturedAt: Date(), startedAt: nil)
            }
            let retryable = attempt.urlError.map { $0 != -99999 && $0 != -99998 } ??
                [408, 429, 500, 502, 503, 504].contains(attempt.status ?? 0)
            if !retryable || retry == 2 {
                if retryable && (attempt.status == 429 || retryAfter(attempt.headers) != nil) {
                    hostClosed.insert(host)
                    rateLimitedHosts.insert(host)
                }
                try encoder.encode(attempt).write(to: file, options: .atomic)
                return attempt
            }
            let pause = max(pow(2, Double(retry + 2)), retryAfter(attempt.headers) ?? 0,
                            attempt.status == 429 ? 60 : 0)
            hostReady[host] = max(hostReady[host] ?? 0, ProcessInfo.processInfo.systemUptime + pause)
        }
        preconditionFailure("All HTTP attempts must return or record a terminal result")
    }

    private func failed(_ attempt: Attempt) -> Bool {
        if let status = attempt.status {
            return status == 200 ? attempt.body.isEmpty : status != 404
        }
        return true
    }

    private func reserve(_ host: String) async throws -> Bool {
        // No suspension between checking and reserving the slot.
        while !hostClosed.contains(host) {
            try Task.checkCancellation()
            let now = ProcessInfo.processInfo.systemUptime
            let wait = max(globalReady, hostReady[host] ?? 0) - now
            if active < concurrency && wait <= 0 {
                active += 1
                network += 1
                globalReady = now + 0.25
                hostReady[host] = now + perHost
                return true
            }
            try await Task.sleep(for: .seconds(max(0.05, min(wait, 0.5))))
        }
        return false
    }

    private func retryAfter(_ headers: [String: String]) -> Double? {
        guard let value = headers.first(where: { $0.key.lowercased() == "retry-after" })?.value else { return nil }
        if let seconds = Double(value) { return seconds }
        let format = DateFormatter()
        format.locale = Locale(identifier: "en_US_POSIX")
        format.dateFormat = "EEE, dd MMM yyyy HH:mm:ss zzz"
        return format.date(from: value)?.timeIntervalSinceNow
    }

    func summary() -> String {
        "Snapshot HTTP network=\(network) disk=\(disk) missing=\(missing) paused_hosts=\(hostClosed.sorted().joined(separator: ","))"
    }
}
