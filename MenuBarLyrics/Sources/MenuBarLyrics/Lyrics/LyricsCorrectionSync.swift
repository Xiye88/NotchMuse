import CryptoKit
import Foundation
import LyricsCore

private func sha256(_ data: Data) -> String {
    SHA256.hash(data: data).map { String(format: "%02x", $0) }.joined()
}

private final class NoCorrectionRedirects: NSObject, URLSessionTaskDelegate {
    func urlSession(_ session: URLSession, task: URLSessionTask, willPerformHTTPRedirection response: HTTPURLResponse,
                    newRequest request: URLRequest, completionHandler: @escaping @Sendable (URLRequest?) -> Void) {
        completionHandler(nil)
    }
}

struct LyricsCorrectionSync: Sendable {
    typealias Transport = @Sendable (URLRequest) async throws -> Data
    static let providers: Set<String> = ["NetEase", "QQ", "Kugou", "LRCLIB", "LRCMux", "Soda", "AMLL"]
    // Ephemeral rate bucket for this app run, independent of analytics and hardware IDs.
    private static let bucket = sha256(Data(UUID().uuidString.utf8))
    private static let session = URLSession(configuration: .ephemeral, delegate: NoCorrectionRedirects(), delegateQueue: nil)
    var baseURL = URL(string: "https://notchmuse.com/api/v1/")!
    var transport: Transport = { request in
        let (data, response) = try await session.data(for: request)
        guard let http = response as? HTTPURLResponse, (200..<300).contains(http.statusCode) else {
            throw URLError(.badServerResponse)
        }
        return data
    }

    private static func safe(_ value: String, limit: Int = 160) -> Bool {
        let text = value.precomposedStringWithCompatibilityMapping
        return text.unicodeScalars.count <= limit && text.range(
            of: #"[/\\@<>\p{C}\p{Zl}\p{Zp}]|%2f|%5c|%40|token|password|secret|authorization|cookie|bearer|account|offset|email|api[_-]?key|javascript:|data:|file:|sk-|ghp_|eyJ[\w-]+\.|\[\d+:\d+|\.(lrc|mp3|flac|wav|m4a)\b"#,
            options: [.regularExpression, .caseInsensitive]) == nil
    }

    static func supports(_ provider: String, id: String) -> Bool {
        let pattern = switch provider {
        case "NetEase": #"\A[1-9][0-9]{0,18}\z"#
        case "AMLL": #"\A(?:[A-Za-z0-9_-]{1,128}|[A-Za-z0-9_-]{1,123}\.ttml)\z"#
        default: #"\A[A-Za-z0-9_-]{1,128}\z"#
        }
        return providers.contains(provider) && safe(id) && id.range(of: pattern, options: .regularExpression) != nil
    }

    private struct Submission {
        let key, platform: String
        let duration: Double
        let native, isrc: String?
    }

    private static func submission(provider: String, id: String, candidateDuration: Double,
                                   track: SpotifyTrack, recordingKey: String, isrc: String?) -> Submission? {
        let duration = track.duration <= 0 ? candidateDuration : track.duration
        guard supports(provider, id: id), (0.01...86400).contains(duration),
              !track.name.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
              !track.artist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
              safe(track.name), safe(track.artist) else { return nil }
        let parts = recordingKey.components(separatedBy: "|")
        guard parts.count >= 3, parts[0] != "unknown",
              parts[0].range(of: #"\A[a-z][a-z0-9 ._()-]{0,63}\z"#, options: .regularExpression) != nil else { return nil }
        let native = parts[1] == "native" ? parts[2] : nil
        let code = RecordingISRC.normalized(parts[1] == "isrc" ? parts[2] : isrc)
        guard native.map({ $0.count <= 128 }) ?? true, parts[1] != "metadata" || safe(track.album),
              ManualLyricsStore.recordingKey(for: track, playerSource: parts[0], nativeTrackID: native, isrc: code) == recordingKey
        else { return nil }
        let effectiveTrack = SpotifyTrack(name: track.name, artist: track.artist, album: track.album,
                                          duration: duration, nativeTrackID: track.nativeTrackID)
        let key = ManualLyricsStore.recordingKey(for: effectiveTrack, playerSource: parts[0], nativeTrackID: native, isrc: code)
        guard safe(key, limit: 640) else { return nil }
        return Submission(key: key, platform: parts[0], duration: duration, native: native, isrc: code)
    }

    static func canShare(_ candidate: ManualLyricCandidate, track: SpotifyTrack, recordingKey: String, isrc: String?) -> Bool {
        submission(provider: candidate.provider, id: candidate.providerID, candidateDuration: candidate.duration ?? 0,
                   track: track, recordingKey: recordingKey, isrc: isrc) != nil
    }

    func share(consent: Bool, record: ManualLyricOverride, track: SpotifyTrack,
               searchTitle: String, searchArtist: String, sources: [String], isrc: String? = nil) async {
        guard consent, let submission = Self.submission(provider: record.provider, id: record.providerID,
            candidateDuration: record.duration, track: track, recordingKey: record.recordingKey, isrc: isrc) else { return }

        let supportedSources = Array(Set(sources.filter(Self.providers.contains)).sorted().prefix(6))
        var reason = supportedSources.isEmpty ? "source_missing" : "wrong_match"
        if record.duration > 0 && abs(record.duration - submission.duration) > 5 {
            reason = "duration_mismatch"
        } else if TrackMatcher.parsedTitle(record.title).versions != TrackMatcher.parsedTitle(track.name).versions {
            reason = "version_mismatch"
        } else if record.title != track.name || record.artist != track.artist {
            let selected = record.title + "|" + record.artist
            let original = track.name + "|" + track.artist
            let simplify = StringTransform("Traditional-Simplified")
            reason = selected.applyingTransform(simplify, reverse: false) == original.applyingTransform(simplify, reverse: false)
                ? "traditional_simplified" : "alias"
        }
        // Build a projection explicitly. Never encode the override, diagnostic text or document.
        var body: [String: Any] = [
            "recording_key": submission.key, "platform": submission.platform, "title": track.name, "artist": track.artist,
            "duration_seconds": submission.duration, "chosen_provider": record.provider, "chosen_provider_id": record.providerID,
            "document_hash": record.documentHash, "rules_version": "1", "client_ts": Int(Date().timeIntervalSince1970),
            "app_version": Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "dev",
            "auto_failure_reason": reason, "auto_sources": supportedSources
        ]
        body["native_track_id"] = submission.native
        body["isrc"] = submission.isrc
        for (key, value) in [("album", track.album), ("search_title", searchTitle), ("search_artist", searchArtist)]
            where Self.safe(value) && !value.isEmpty { body[key] = value }
        guard let data = try? JSONSerialization.data(withJSONObject: body), data.count <= 8192 else { return }
        var request = URLRequest(url: baseURL.appendingPathComponent("lyrics-corrections"), timeoutInterval: 4)
        request.httpMethod = "POST"
        request.httpBody = data
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.setValue(Self.bucket, forHTTPHeaderField: "X-Device-Hash")
        _ = try? await transport(request)
    }
}

@MainActor
final class PublicLyricsMappingStore {
    struct Mapping: Decodable, Equatable, Sendable {
        let recording_key, platform, provider, provider_id, rules_version: String
        let native_track_id, isrc, document_hash: String?
        let expected_duration: Double
        let duration_tolerance: Double?
        let version_tags: [String]
        let verified_at: Int

        func matches(_ track: SpotifyTrack, platform source: String?, isrc code: String?) -> Bool {
            let tolerance = duration_tolerance ?? 5
            guard platform == source?.lowercased(), recording_key.hasPrefix(platform + "|"),
                  rules_version == "1", (0...5).contains(tolerance), expected_duration > 0, track.duration > 0,
                  abs(track.duration - expected_duration) <= tolerance,
                  LyricsCorrectionSync.supports(provider, id: provider_id),
                  !LyricsSelection.isExplicitInstrumental(track.name, album: track.album) else { return false }
            if let native_track_id, recording_key != "\(platform)|native|\(native_track_id)" { return false }
            if let isrc, RecordingISRC.normalized(isrc) != isrc || (code != nil && RecordingISRC.normalized(code) != isrc) {
                return false
            }
            let aliases = ["现场": "live", "混音": "remix", "翻唱": "cover", "伴奏": "instrumental", "重录": "rerecorded"]
            let text = (track.name + " " + track.album).replacingOccurrences(of: "重錄", with: "重录")
            let tags = TrackMatcher.parsedTitle(text).versions.map { aliases[$0] ?? $0 }
            return Set(tags) == Set(version_tags)
        }
    }

    private struct Catalog: Decodable {
        let schema_version, catalog_version, generated_at, expires_at: Int
        let mappings: [Mapping]
        let revoked_keys: Set<String>

        static func decode(_ data: Data) throws -> Catalog {
            guard data.count <= 4_194_304,
                  var value = try JSONSerialization.jsonObject(with: data) as? [String: Any],
                  let expected = value.removeValue(forKey: "sha256") as? String,
                  try sha256(JSONSerialization.data(withJSONObject: value, options: [.sortedKeys, .withoutEscapingSlashes])) == expected
            else { throw URLError(.cannotDecodeContentData) }
            let catalog = try JSONDecoder().decode(Self.self, from: data)
            guard catalog.schema_version == 1, catalog.catalog_version >= 0,
                  catalog.generated_at > 0, catalog.expires_at > catalog.generated_at,
                  catalog.expires_at - catalog.generated_at <= 86400,
                  Set(catalog.mappings.map(\.recording_key)).count == catalog.mappings.count
            else { throw URLError(.badServerResponse) }
            return catalog
        }
    }

    static let shared = PublicLyricsMappingStore()
    private let file: URL
    private let sync: LyricsCorrectionSync
    private var catalog: Catalog?
    private var nextRefresh = Date.distantPast
    private var refreshFailed = false

    init(directory: URL = URL.applicationSupportDirectory.appendingPathComponent("NotchMuse"),
         preview: Bool = Bundle.main.object(forInfoDictionaryKey: "NotchMusePreview") as? Bool == true,
         sync: LyricsCorrectionSync = LyricsCorrectionSync()) {
        file = directory.appendingPathComponent(preview ? "lyrics_mappings_preview.json" : "lyrics_mappings.json")
        self.sync = sync
        if let data = try? Data(contentsOf: file), let saved = try? Catalog.decode(data),
           saved.generated_at <= Int(Date().timeIntervalSince1970) + 300 {
            catalog = saved
            nextRefresh = Date(timeIntervalSince1970: Double(saved.generated_at) + 300)
        }
    }

    func refresh(force: Bool = false) async {
        guard force || Date() >= nextRefresh else { return }
        let request = URLRequest(url: sync.baseURL.appendingPathComponent("lyrics-mappings"),
                                 cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: 1)
        do {
            let data = try await sync.transport(request)
            try Task.checkCancellation()
            let incoming = try Catalog.decode(data)
            guard incoming.catalog_version >= (catalog?.catalog_version ?? 0),
                  incoming.generated_at <= Int(Date().timeIntervalSince1970) + 300 else { throw URLError(.badServerResponse) }
            catalog = incoming
            refreshFailed = false
            nextRefresh = Date().addingTimeInterval(300)
            try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
            try data.write(to: file, options: .atomic)
        } catch {
            if !Task.isCancelled {
                // Keep the version watermark, but never select a stale mapping after failed revalidation.
                refreshFailed = true
                nextRefresh = Date().addingTimeInterval(30)
            }
        }
    }

    func lookup(key: String, track: SpotifyTrack, platform: String?, isrc: String?) -> Mapping? {
        guard !refreshFailed, let catalog, catalog.expires_at > Int(Date().timeIntervalSince1970),
              !catalog.revoked_keys.contains(key),
              let mapping = catalog.mappings.first(where: { $0.recording_key == key }),
              mapping.matches(track, platform: platform, isrc: isrc) else { return nil }
        return mapping
    }

    nonisolated static func fetch(_ candidate: ManualLyricCandidate) async throws -> TimedLyricDocument {
        switch candidate.provider {
        case "NetEase": return try await NetEaseLyricsSource().loadManualCandidate(candidate)
        case "QQ": return try await QQMusicLyricsSource().loadManualCandidate(candidate)
        case "Kugou": return try await KugouLyricsSource().loadManualCandidate(candidate)
        case "Soda": return try await SodaMusicLyricsSource().loadReviewedCandidate(candidate)
        case "AMLL": return try await AMLLLyricsSource.shared.loadReviewedCandidate(candidate)
        case "LRCLIB", "LRCMux":
            let track = SpotifyTrack(name: candidate.title, artist: candidate.artist, album: candidate.album ?? "",
                                     duration: candidate.duration ?? 0)
            if candidate.providerID.range(of: #"^[a-f0-9]{64}$"#, options: .regularExpression) != nil {
                // Rows without upstream IDs use WP3 content IDs. Never substitute the first search hit.
                let rows = candidate.provider == "LRCLIB"
                    ? try await LRCLIBLyricsSource().manualCandidates(for: track)
                    : try await LRCMuxLyricsSource().manualCandidates(for: track)
                guard let document = rows.first(where: { $0.providerID == candidate.providerID })?.preloadedDocument
                else { throw ManualLyricsError.empty }
                return document
            }
            if candidate.provider == "LRCLIB" { return try await LRCLIBLyricsSource().loadManualCandidate(candidate) }
            guard let result = try await LRCMuxLyricsSource().candidate(for: track),
                  result.sourceTrackID == candidate.providerID else { throw ManualLyricsError.empty }
            return result.document
        default: throw ManualLyricsError.empty
        }
    }
}
