import Foundation

@MainActor
final class AppAnalytics {
    static let shared = AppAnalytics()
    static let anonymousAnalyticsEnabledKey = "NotchMuseAnonymousAnalyticsEnabled"
    private static let idKey = "NotchMuseAnonymousAnalyticsID"
    private static let apiKey = "phc_BrVaMmLTntrPQqULx5tdJqpxDCRH75Kq2PQbB56kw25u"
    private static let endpoint = URL(string: "https://notchmuse.com/t/capture/")!
    static let isTestMode = ProcessInfo.processInfo.arguments.dropFirst().contains { $0.hasPrefix("--") }
        || ProcessInfo.processInfo.environment["XCTestConfigurationFilePath"] != nil

    private let defaults: UserDefaults
    private var session: URLSession?
    private var heartbeat: Timer?

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
    }

    var isEnabled: Bool {
        get { defaults.object(forKey: Self.anonymousAnalyticsEnabledKey) as? Bool ?? true }
        set {
            defaults.set(newValue, forKey: Self.anonymousAnalyticsEnabledKey)
            if !newValue {
                session?.invalidateAndCancel()
                session = nil
            }
        }
    }

    var existingDistinctID: String? {
        defaults.string(forKey: Self.idKey).flatMap(UUID.init(uuidString:)).map { "mac_\($0.uuidString)" }
    }

    // Keep arbitrary properties out of the wire format. Player, provider and mode
    // strings come from built-in source and mode identifiers at the call sites.
    static func buildPayload(event: String, properties: [String: Any] = [:], distinctID: String) -> Data? {
        var fields: [String: Any] = [
            "platform": "macOS",
            "app_version": Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "dev",
            "build": Bundle.main.infoDictionary?["CFBundleVersion"] as? String ?? "0",
            "os_version": ProcessInfo.processInfo.operatingSystemVersionString,
            "locale": Locale.current.identifier,
            "is_preview": Bundle.main.bundleIdentifier?.contains("preview") == true,
            "$geoip_disable": true,
            "$process_person_profile": false
        ]
        switch event {
        case "app_launched":
            fields["is_first_launch"] = properties["is_first_launch"] as? Bool
        case "player_active":
            fields["player_name"] = properties["player_name"] as? String
        case "lyrics_match_result":
            fields["outcome"] = properties["outcome"] as? String
            fields["provider"] = properties["provider"] as? String
            fields["latency_ms"] = properties["latency_ms"] as? Int
            fields["player_name"] = properties["player_name"] as? String
        case "display_mode_changed":
            fields["mode"] = properties["mode"] as? String
        case "feature_used":
            fields["feature"] = properties["feature"] as? String
        case "app_active_heartbeat", "update_checked", "announcement_opened", "support_window_opened":
            break
        default:
            return nil
        }
        return try? JSONSerialization.data(withJSONObject: [
            "api_key": apiKey, "event": event, "distinct_id": distinctID, "properties": fields
        ], options: .sortedKeys)
    }

    func makeRequest(event: String, properties: [String: Any]) -> URLRequest? {
        guard isEnabled else { return nil }
        let uuid = defaults.string(forKey: Self.idKey).flatMap(UUID.init(uuidString:)) ?? UUID()
        let storedID = uuid.uuidString
        if defaults.string(forKey: Self.idKey) != storedID { defaults.set(storedID, forKey: Self.idKey) }
        guard let body = Self.buildPayload(event: event, properties: properties, distinctID: "mac_\(storedID)") else { return nil }
        var request = URLRequest(url: Self.endpoint, timeoutInterval: 8)
        request.httpMethod = "POST"
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.httpBody = body
        return request
    }

    func capture(_ event: String, properties: [String: Any] = [:]) {
        guard !Self.isTestMode, let request = makeRequest(event: event, properties: properties) else { return }
        if session == nil {
            let configuration = URLSessionConfiguration.ephemeral
            configuration.httpCookieStorage = nil
            configuration.urlCredentialStorage = nil
            configuration.timeoutIntervalForResource = 8
            session = URLSession(configuration: configuration)
        }
        session?.dataTask(with: request) { _, _, _ in }.resume()
    }

    func startHeartbeat() {
        guard !Self.isTestMode, heartbeat == nil else { return }
        let timer = Timer(timeInterval: 30 * 60, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.capture("app_active_heartbeat") }
        }
        RunLoop.main.add(timer, forMode: .common)
        heartbeat = timer
    }

    func stopHeartbeat() {
        heartbeat?.invalidate()
        heartbeat = nil
    }
}
