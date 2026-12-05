import CrashSignalSupport
import Darwin
import Foundation

@MainActor
final class CrashReporter {
    static let shared = CrashReporter()
    private static let endpoint = URL(string: "https://notchmuse.com/t/crash/")!
    private static let kinds = ["signal", "uncaught_exception", "unobserved_task", "non_fatal"]
    private static let maxBytes = 32 * 1024
    private let pendingURL: URL
    private var installed = false
    private var upload: URLSessionDataTask?

    init(pendingURL: URL = FileManager.default.homeDirectoryForCurrentUser
        .appendingPathComponent("Library/Application Support/NotchMuse/pending-crash.log")) {
        self.pendingURL = pendingURL
    }

    nonisolated static func sanitize(_ text: String) -> String {
        text.replacingOccurrences(of: #"(/(?:Users|home)/)[^/\s]+/"#, with: "$1<redacted>/",
                                  options: .regularExpression)
    }

    nonisolated fileprivate static func limited(_ text: String, to count: Int) -> String {
        String(text.unicodeScalars.prefix(count))
    }

    static func parsePendingCrashLog(_ content: String, appVersion: String, build: String, osVersion: String,
                                     arch: String, distinctID: String?) -> Data? {
        let lines = content.split(whereSeparator: \.isNewline)
        guard let first = lines.first else { return nil }
        var frames = lines[...]
        var fields: [String: String] = [:]
        if first.hasPrefix("SIGNAL ") {
            fields["kind"] = "signal"
            let name = first.dropFirst("SIGNAL ".count).split(whereSeparator: \.isWhitespace).first ?? ""
            fields["exception_type"] = switch name {
            case "4": "SIGILL"
            case "5": "SIGTRAP"
            case "6": "SIGABRT"
            case "10": "SIGBUS"
            case "11": "SIGSEGV"
            default: String(name)
            }
            frames = frames.dropFirst()
        } else {
            while let line = frames.first {
                let pair = line.split(separator: "=", maxSplits: 1, omittingEmptySubsequences: false)
                guard pair.count == 2, ["kind", "exception_type", "message", "timestamp"].contains(pair[0]) else { break }
                fields[String(pair[0])] = String(pair[1])
                frames = frames.dropFirst()
            }
        }
        let stackFrames = frames.filter { line in
            let value = String(line)
            return value.split(separator: "=", maxSplits: 1, omittingEmptySubsequences: false).count != 2
        }
        return buildPayload(kind: fields["kind"] ?? "", exceptionType: fields["exception_type"] ?? "",
                            message: fields["message"] ?? "", frames: stackFrames.map(String.init),
                            timestampUTC: fields["timestamp"], appVersion: appVersion, build: build,
                            osVersion: osVersion, arch: arch, distinctID: distinctID)
    }

    static func buildPayload(kind: String, exceptionType: String, message: String, frames: [String],
                             timestampUTC: String?, appVersion: String, build: String, osVersion: String,
                             arch: String, distinctID: String?) -> Data? {
        guard kinds.contains(kind), !exceptionType.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
              !appVersion.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else { return nil }
        var stack: [String] = Array(
            frames.lazy.map { $0.trimmingCharacters(in: .whitespacesAndNewlines) }
                .filter { !$0.isEmpty }.prefix(40).map { limited(sanitize($0), to: 240) }
        )
        var record: [String: Any] = [
            "platform": "macOS", "kind": kind, "exception_type": limited(exceptionType, to: 120),
            "message": limited(sanitize(message), to: 500), "app_version": limited(appVersion, to: 32),
            "build": limited(build, to: 32), "os_version": limited(osVersion, to: 120), "arch": limited(arch, to: 32)
        ]
        if let timestampUTC, !timestampUTC.isEmpty, timestampUTC.unicodeScalars.count <= 40 {
            record["timestamp_utc"] = timestampUTC
        }
        if let distinctID, distinctID.range(of: #"\A(?:mac|win)_[A-Za-z0-9-]{8,64}\z"#,
                                            options: .regularExpression) != nil {
            record["distinct_id"] = distinctID
        }
        while true {
            record["frames"] = stack
            guard let data = try? JSONSerialization.data(withJSONObject: record, options: .withoutEscapingSlashes) else { return nil }
            if data.count <= maxBytes { return data }
            guard !stack.isEmpty else { return nil }
            stack.removeLast()
        }
    }

    static func makeRequest(payload: Data) -> URLRequest {
        var request = URLRequest(url: endpoint, timeoutInterval: 8)
        request.httpMethod = "POST"
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.httpBody = payload
        return request
    }

    func installAndFlushIfNeeded(analytics: AppAnalytics = .shared) {
        guard !AppAnalytics.isTestMode else { return }
        let enabled = analytics.isEnabled
        if !enabled {
            upload?.cancel()
            upload = nil
            if installed {
                nm_stop_crash_capture()
                NSSetUncaughtExceptionHandler(nil)
                installed = false
            }
        }

        if let log = consumePendingLog(isEnabled: enabled),
           let payload = Self.parsePendingCrashLog(log,
               appVersion: Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "dev",
               build: Bundle.main.object(forInfoDictionaryKey: "CFBundleVersion") as? String ?? "0",
               osVersion: ProcessInfo.processInfo.operatingSystemVersionString,
               arch: Self.architecture, distinctID: analytics.existingDistinctID) {
            let configuration = URLSessionConfiguration.ephemeral
            configuration.httpCookieStorage = nil
            configuration.httpShouldSetCookies = false
            configuration.urlCredentialStorage = nil
            configuration.timeoutIntervalForRequest = 8
            configuration.timeoutIntervalForResource = 8
            let session = URLSession(configuration: configuration, delegate: CrashNoRedirect(), delegateQueue: nil)
            upload = session.dataTask(with: Self.makeRequest(payload: payload)) { _, _, _ in }
            upload?.resume()
            session.finishTasksAndInvalidate()
        }

        guard enabled, !installed else { return }
        do {
            try FileManager.default.createDirectory(at: pendingURL.deletingLastPathComponent(),
                                                   withIntermediateDirectories: true,
                                                   attributes: [.posixPermissions: 0o700])
        } catch { return }
        guard pendingURL.path.withCString({ nm_start_crash_capture($0) }) else { return }
        NSSetUncaughtExceptionHandler(writeUncaughtCrash)
        installed = true
    }

    func consumePendingLog(isEnabled: Bool) -> String? {
        guard isEnabled else {
            try? FileManager.default.removeItem(at: pendingURL)
            return nil
        }
        guard let file = try? FileHandle(forReadingFrom: pendingURL) else { return nil }
        defer { try? file.close() }
        // Remove the pending record before making a network request.
        guard (try? FileManager.default.removeItem(at: pendingURL)) != nil,
              let data = try? file.read(upToCount: Self.maxBytes + 1), data.count <= Self.maxBytes else { return nil }
        return String(data: data, encoding: .utf8)
    }

    private static var architecture: String {
        #if arch(arm64)
        return "arm64"
        #elseif arch(x86_64)
        return "x86_64"
        #else
        return "unknown"
        #endif
    }
}

private func writeUncaughtCrash(_ exception: NSException) {
    let type = CrashReporter.limited(exception.name.rawValue, to: 120)
        .components(separatedBy: .newlines).joined(separator: " ")
    let timestamp = ISO8601DateFormatter().string(from: Date())
    // Exception reasons can contain input data. Capture the exception class and stack only.
    let frames = exception.callStackSymbols.prefix(40).map {
        CrashReporter.limited(CrashReporter.sanitize($0), to: 180)
    }
    let lines = ["kind=uncaught_exception", "exception_type=\(type)", "message=", "timestamp=\(timestamp)"] + frames
    let data = Data(lines.joined(separator: "\n").utf8)
    data.withUnsafeBytes { nm_write_crash_log($0.baseAddress, $0.count) }
}

private final class CrashNoRedirect: NSObject, URLSessionTaskDelegate {
    func urlSession(_ session: URLSession, task: URLSessionTask, willPerformHTTPRedirection response: HTTPURLResponse,
                    newRequest request: URLRequest, completionHandler: @escaping @Sendable (URLRequest?) -> Void) {
        completionHandler(nil)
    }
}
