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
        case circuitOpen(String)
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
    private var perHost = 1.0
    private static let lrcmuxHost = "api.lrcmux.dev"
    private var lrcmuxCooldownFile: URL?
    private var active = 0
    private var concurrency = 2
    private var hostReady: [String: Double] = [:]
    private var hostClosed: Set<String> = []
    private var rateLimitedHosts: Set<String> = []
    private var busyHosts: Set<String> = []
    private var consecutiveEmpty: [String: Int] = [:]
    private var emptyBlockedSources: Set<String> = []
    private var joins = 0
    private var retryFailures = false
    private var network = 0
    private var disk = 0
    private var missing = 0
    private var pending: [String: Task<Attempt, Error>] = [:]
    private var issued: Set<String> = []

    func configure(mode: Mode, root: String, interval: Double, concurrency: Int, retryFailures: Bool,
                   slowLRCMux: Bool = false) throws {
        let url = URL(fileURLWithPath: root, isDirectory: true).appendingPathComponent("v2", isDirectory: true)
        if mode == .capture {
            try FileManager.default.createDirectory(at: url, withIntermediateDirectories: true,
                                                    attributes: [.posixPermissions: 0o700])
        }
        self.mode = mode
        directory = url
        perHost = interval
        if mode == .capture && slowLRCMux {
            let cooldown = url.appendingPathComponent("lrcmux-next-start")
            lrcmuxCooldownFile = cooldown
            if FileManager.default.fileExists(atPath: cooldown.path) {
                let value = try String(contentsOf: cooldown, encoding: .utf8)
                guard let timestamp = Double(value), timestamp.isFinite else {
                    throw Failure.corruptSnapshot(cooldown.lastPathComponent)
                }
                let remaining = max(0, timestamp - Date().timeIntervalSince1970)
                hostReady[Self.lrcmuxHost] = ProcessInfo.processInfo.systemUptime + remaining
            }
        }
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
        let source = Self.trace?.provider ?? host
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
        if let existing = pending[digest] {
            joins += 1
            attempt = try await existing.value
        } else if let frozen, !(mode == .capture && retryFailures && !issued.contains(digest) && failed(frozen)) {
            disk += 1
            attempt = frozen
        } else if mode == .replay {
            missing += 1
            Self.trace?.addRequest(url: url, key: digest, status: nil, error: "missing_snapshot")
            throw Failure.missingSnapshot(digest)
        } else {
            issued.insert(digest)
            let task = Task { try await capture(request, requestKey, host: host, source: source, file: file) }
            pending[digest] = task
            defer { pending.removeValue(forKey: digest) }
            attempt = try await task.value
        }
        Self.trace?.addRequest(url: url, key: digest, status: attempt.status,
                               error: attempt.urlError.map { code in
                                   if code == -99999 { return "paused_host" }
                                   if code == -99998 { return "paused_ratelimit" }
                                   if code == -99997 { return "geo_or_empty_blocked" }
                                   return String(code)
                               },
                               body: attempt.body)
        if let code = attempt.urlError {
            if code == -99999 { throw Failure.circuitOpen("paused_host") }
            if code == -99998 { throw Failure.circuitOpen("paused_ratelimit") }
            if code == -99997 {
                if mode == .capture && !retryFailures && emptyBlockedSources.insert(source).inserted {
                    fputs("Snapshot HTTP \(source)=geo_or_empty_blocked restored from snapshot\n", stderr)
                }
                throw Failure.circuitOpen("geo_or_empty_blocked")
            }
            throw Failure.transport(code)
        }
        guard let status = attempt.status,
              let response = HTTPURLResponse(url: attempt.responseURL ?? url, statusCode: status,
                                             httpVersion: nil, headerFields: attempt.headers) else {
            throw Failure.corruptSnapshot(file.lastPathComponent)
        }
        return (attempt.body, response)
    }

    private func capture(_ original: URLRequest, _ key: RequestKey, host: String, source: String, file: URL) async throws -> Attempt {
        let encoder = PropertyListEncoder()
        let runID = UUID().uuidString
        let pacedResolver = host == Self.lrcmuxHost ? lrcmuxCooldownFile : nil
        for retry in 0..<3 {
            let attempt: Attempt
            if try await reserve(host, source: source) {
                var request = original
                request.timeoutInterval = max(10, original.timeoutInterval)
                // Set the interval at dispatch, after reserve() has returned
                // to the actor. Using only the reservation time can amplify
                // scheduling jitter into shorter gaps between HTTP starts.
                hostReady[host] = ProcessInfo.processInfo.systemUptime + (pacedResolver != nil ? 2.8 : perHost)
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
                busyHosts.remove(host)
                if attempt.status == 200 && attempt.body.isEmpty {
                    consecutiveEmpty[source, default: 0] += 1
                    if consecutiveEmpty[source, default: 0] >= 5, emptyBlockedSources.insert(source).inserted {
                        fputs("Snapshot HTTP \(source)=geo_or_empty_blocked after 5 consecutive empty HTTP 200 responses\n", stderr)
                    }
                } else {
                    consecutiveEmpty[source] = 0
                }
                let initial = file.deletingPathExtension().lastPathComponent
                let history = file.deletingLastPathComponent().appendingPathComponent("\(initial)-\(runID)-\(retry).attempt")
                try encoder.encode(attempt).write(to: history, options: .atomic)
            } else {
                let stopped = emptyBlockedSources.contains(source) ? -99997 : rateLimitedHosts.contains(host) ? -99998 : -99999
                attempt = Attempt(requested: key, responseURL: nil, status: nil, headers: [:], body: Data(),
                                  urlError: stopped, capturedAt: Date(), startedAt: nil)
            }
            let retryable = attempt.urlError.map { !(-99999 ... -99997).contains($0) } ??
                [408, 429, 500, 502, 503, 504].contains(attempt.status ?? 0)
            let serverPause = retryAfter(attempt.headers) ?? 0
            let resolverUnavailable = pacedResolver != nil && attempt.status == 503
            if resolverUnavailable {
                let wait = max(retry == 0 ? 30.0 : 60.0, serverPause)
                hostReady[host] = max(hostReady[host] ?? 0, ProcessInfo.processInfo.systemUptime + wait)
                let action = retry < 2 ? "retry" : "next_request"
                fputs("Snapshot HTTP LRCMux=503 attempt=\(retry + 1) \(action)_after=\(wait)s\n", stderr)
            }
            if retryable && retry < 2 && !resolverUnavailable {
                let pause = max(pow(2, Double(retry + 2)), serverPause, attempt.status == 429 ? 60 : 0)
                hostReady[host] = max(hostReady[host] ?? 0, ProcessInfo.processInfo.systemUptime + pause)
            }
            if let pacedResolver, let ready = hostReady[host], attempt.startedAt != nil {
                let remaining = max(0, ready - ProcessInfo.processInfo.systemUptime)
                let timestamp = Date().timeIntervalSince1970 + remaining
                try String(timestamp).write(to: pacedResolver, atomically: true, encoding: .utf8)
            }
            if !retryable || retry == 2 {
                if retryable && !resolverUnavailable && (attempt.status == 429 || retryAfter(attempt.headers) != nil) {
                    hostClosed.insert(host)
                    rateLimitedHosts.insert(host)
                }
                try encoder.encode(attempt).write(to: file, options: .atomic)
                return attempt
            }
        }
        preconditionFailure("All HTTP attempts must return or record a terminal result")
    }

    private func failed(_ attempt: Attempt) -> Bool {
        if let status = attempt.status {
            return status == 200 ? attempt.body.isEmpty : status != 404
        }
        return true
    }

    private func reserve(_ host: String, source: String) async throws -> Bool {
        // No suspension between checking and reserving the slot.
        while !hostClosed.contains(host) && !emptyBlockedSources.contains(source) {
            try Task.checkCancellation()
            let now = ProcessInfo.processInfo.systemUptime
            let wait = (hostReady[host] ?? 0) - now
            if active < concurrency && !busyHosts.contains(host) && wait <= 0 {
                active += 1
                busyHosts.insert(host)
                network += 1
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
        "Snapshot HTTP network=\(network) disk=\(disk) joins=\(joins) missing=\(missing) " +
            "paused_hosts=\(hostClosed.sorted().joined(separator: ",")) geo_or_empty_blocked=\(emptyBlockedSources.sorted().joined(separator: ","))"
    }
}
