import CryptoKit
import Foundation
import LyricsCore

enum DebugLog {
    static func spotify(_ text: String) {}
    static func metadata(_ text: String) -> String { text }
    static func lyrics(_ text: String) {}
    static func lyricsDiagnostic(_ text: @autoclosure () -> String) {}
}

private actor Traffic {
    var requests: [URLRequest] = []
    var fetches = 0
    var acceptedPosts = 0
    func record(_ request: URLRequest) { requests.append(request) }
    func fetch() { fetches += 1 }
    func acceptedPost() { acceptedPosts += 1 }
}

@main struct WP4FeedbackLoopTests {
    @MainActor static func main() async throws {
        var checks = 0
        func check(_ value: Bool, _ label: String) {
            precondition(value, label)
            checks += 1
        }
        func review(_ args: String...) throws {
            let process = Process()
            process.executableURL = URL(fileURLWithPath: CommandLine.arguments[2])
            process.arguments = [CommandLine.arguments[3]] + args
            process.standardOutput = FileHandle.nullDevice
            try process.run()
            process.waitUntilExit()
            check(process.terminationStatus == 0, "CLI review failed")
        }
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: root) }
        let traffic = Traffic()
        let base = URL(string: CommandLine.arguments[1] + "/api/v1/")!
        precondition(base.host == "127.0.0.1")
        let sync = LyricsCorrectionSync(baseURL: base) { request in
            precondition(request.url?.host == "127.0.0.1")
            await traffic.record(request)
            let data = try await LyricsCorrectionSync().transport(request)
            if request.httpMethod == "POST" { await traffic.acceptedPost() }
            return data
        }
        let store = PublicLyricsMappingStore(directory: root, preview: false, sync: sync)
        let manual = ManualLyricsStore(directory: root, preview: false)
        func song(_ title: String = "星光", duration: Double = 201.25, album: String = "Studio") -> SpotifyTrack {
            SpotifyTrack(name: title, artist: "Artist", album: album, duration: duration)
        }
        let track = song()
        let key = ManualLyricsStore.recordingKey(for: track, playerSource: "Apple Music", nativeTrackID: "42", isrc: nil)
        let doc = TimedLyricDocument(lines: (0..<10).map { LyricLine(time: Double($0)*18+10, text: "private lyrics \($0)") })
        let localDoc = TimedLyricDocument(lines: [LyricLine(time: 5, text: "local file")])
        func record(_ provider: String, _ document: TimedLyricDocument) -> ManualLyricOverride {
            let candidate = ManualLyricCandidate(provider: provider, providerID: "123", title: track.name, artist: track.artist)
            return ManualLyricOverride(recordingKey: key, candidate: candidate, document: document, offset: -2.7)
        }
        let chosen = record("NetEase", doc), local = record("LocalLRC", localDoc)
        func submit(_ record: ManualLyricOverride, consent: Bool) async {
            await sync.share(consent: consent, record: record, track: track, searchTitle: "/Users/private/song.lrc",
                             searchArtist: "user@example.com", sources: ["QQ", "Bearer token"])
        }
        try manual.update(chosen, target: key, current: key)
        await submit(chosen, consent: false)
        await submit(local, consent: true)
        check(await traffic.requests.isEmpty, "no sharing without consent or for local file")
        check(manual.override(for: key) == chosen, "offline local apply")
        await submit(chosen, consent: true)
        let requests = await traffic.requests
        check(requests.count == 1 && requests[0].httpMethod == "POST", "one opt-in post")
        let body = requests[0].httpBody!
        let fields = try JSONSerialization.jsonObject(with: body) as! [String: Any]
        let allowed = Set("recording_key platform native_track_id isrc title artist album duration_seconds search_title search_artist auto_failure_reason auto_sources chosen_provider chosen_provider_id document_hash app_version rules_version client_ts".split(separator: " ").map(String.init))
        check(Set(fields.keys).isSubset(of: allowed) && fields["chosen_provider_id"] as? String == "123", "wire allowlist")
        let raw = String(decoding: body, as: UTF8.self)
        for value in ["private", "Users", "lyrics 0", "example.com", "offset", "-2.7", "token"] {
            check(!raw.contains(value), "sensitive metadata leaked")
        }
        let automatic: LyricsClient.CandidateSource = { track in
            let lines = (0..<10).map { LyricLine(time: Double($0)*18+10, text: "automatic vocal line \($0)") }
            return LyricsCandidate(document: TimedLyricDocument(lines: lines), provider: "Automatic",
                sourceTitle: track.name, sourceArtist: track.artist, sourceAlbum: track.album,
                sourceDuration: track.duration, matcherScore: 100)
        }
        let load: LyricsClient.MappingLoader = { candidate in
            precondition(candidate.provider == "NetEase" && candidate.providerID == "123")
            await traffic.fetch()
            return doc
        }
        func client(_ mappings: PublicLyricsMappingStore, _ loader: @escaping LyricsClient.MappingLoader) -> LyricsClient {
            LyricsClient(candidateSources: [automatic], names: ["Automatic"], manualStore: manual,
                         mappingStore: mappings, mappingLoader: loader)
        }
        let main = client(store, load)
        func resolve(_ client: LyricsClient, _ track: SpotifyTrack, platform: String = "Apple Music",
                     id: String = "42") async throws -> String? {
            _ = try await client.syncedLyrics(for: track, playerSource: platform, nativeTrackID: id)
            return client.selectedProvider
        }
        await store.refresh()
        check(store.lookup(key: key, track: track, platform: "Apple Music", isrc: nil) == nil, "pending private")
        try review("verify", "--id", "1", "--evidence", "timeline and recording checked", "--reviewer", "QA")
        await store.refresh(force: true)
        let file = root.appendingPathComponent("lyrics_mappings.json")
        let data = try Data(contentsOf: file)
        let reopened = PublicLyricsMappingStore(directory: root, preview: false, sync: sync)
        let preview = PublicLyricsMappingStore(directory: root, preview: true, sync: sync)
        check(reopened.lookup(key: key, track: track, platform: "Apple Music", isrc: nil) != nil, "validated disk cache")
        check(preview.lookup(key: key, track: track, platform: "Apple Music", isrc: nil) == nil, "isolated preview")
        try manual.update(local, target: key, current: key)
        let count = await traffic.requests.count
        check(try await resolve(main, track) == "LocalLRC", "manual lock wins")
        check(await traffic.requests.count == count, "no catalog request under lock")
        check(await traffic.fetches == 0, "no provider request under lock")
        try manual.update(nil, target: key, current: key)
        check(try await resolve(main, track) == "NetEase", "verified provider")
        check(main.selectedDocument == doc && main.selectedOverride == nil, "verified document")
        check(try await resolve(main, song(duration: 206.25)) == "NetEase", "inclusive tolerance")
        for mismatch in [song("星光 (Live)"), song("星光 (Remix)"), song(album: "現場"), song(duration: 206.26)] {
            check(try await resolve(main, mismatch) == "Automatic", "strict fallback: \(mismatch)")
        }
        check(try await resolve(main, track, platform: "QQ Music") == "Automatic", "platform")
        check(try await resolve(main, track, id: "43") == "Automatic", "recording key")
        check(try await resolve(main, song("星光 (Instrumental)")) == nil, "instrumental guard")
        check(await traffic.fetches == 2, "guards run before lookup")
        check(try await resolve(client(store, { _ in localDoc }), track) == "Automatic", "document mismatch")
        check(try await resolve(client(store, { _ in throw URLError(.timedOut) }), track) == "Automatic", "provider timeout")

        func fixture(_ bytes: Data?) async throws -> String? {
            let transport = LyricsCorrectionSync(baseURL: base) { _ in
                guard let bytes else { throw URLError(.notConnectedToInternet) }
                return bytes
            }
            let isolated = PublicLyricsMappingStore(directory: root.appendingPathComponent(UUID().uuidString), sync: transport)
            return try await resolve(client(isolated, load), track)
        }
        func changed(_ values: [String: Any], recompute: Bool = true) throws -> Data {
            var payload = try JSONSerialization.jsonObject(with: data) as! [String: Any]
            payload.merge(values) { _, rhs in rhs }
            if recompute {
                payload.removeValue(forKey: "sha256")
                let unsigned = try JSONSerialization.data(withJSONObject: payload, options: [.sortedKeys, .withoutEscapingSlashes])
                payload["sha256"] = SHA256.hash(data: unsigned).map { String(format: "%02x", $0) }.joined()
            }
            return try JSONSerialization.data(withJSONObject: payload)
        }
        let offlineSync = LyricsCorrectionSync(baseURL: base) { _ in throw URLError(.timedOut) }
        let offline = PublicLyricsMappingStore(directory: root, preview: false, sync: offlineSync)
        await offline.refresh(force: true)
        check(try await resolve(client(offline, load), track) == "Automatic", "offline revalidation")
        check(try await fixture(nil) == "Automatic", "offline")
        check(try await fixture(changed(["catalog_version": 9], recompute: false)) == "Automatic", "corrupt checksum")
        check(try await fixture(changed(["generated_at": 1, "expires_at": 2])) == "Automatic", "expired")
        check(try await fixture(changed(["revoked_keys": [key]])) == "Automatic", "revocation overrides mapping")
        try review("revoke", "--key", key, "--reason", "conflicting source")
        await store.refresh(force: true)
        check(try await resolve(main, track) == "Automatic", "revoked after refresh")
        let replay = PublicLyricsMappingStore(directory: root, preview: false,
            sync: LyricsCorrectionSync(baseURL: base) { _ in data })
        await replay.refresh(force: true)
        check(try await resolve(client(replay, load), track) == "Automatic", "stale replay after revoke")
        try review("rollback", "--version", "1")
        await store.refresh(force: true)
        check(try await resolve(main, track) == "NetEase", "restored reviewed version")

        let zeroDuration = song("未知时长", duration: 0)
        let zeroKey = ManualLyricsStore.recordingKey(for: zeroDuration, playerSource: "NetEase", nativeTrackID: nil, isrc: nil)
        for (provider, id) in [("Soda", "7668140588072962058"), ("AMLL", "a1b2-c3.ttml")] {
            var candidate = ManualLyricCandidate(provider: provider, providerID: id, title: zeroDuration.name,
                                                 artist: zeroDuration.artist, duration: 201.25)
            check(LyricsCorrectionSync.canShare(candidate, track: zeroDuration, recordingKey: zeroKey, isrc: nil),
                  "\(provider) can share candidate duration")
            let record = ManualLyricOverride(recordingKey: zeroKey, candidate: candidate, document: doc, offset: -2.7)
            await sync.share(consent: true, record: record, track: zeroDuration, searchTitle: "/private/song.lrc",
                             searchArtist: "user@example.com", sources: ["Soda", "AMLL"])
            let payload = await traffic.requests.last!.httpBody!
            let fields = try JSONSerialization.jsonObject(with: payload) as! [String: Any]
            check(fields["recording_key"] as? String == "netease|metadata|未知时长|artist|201|studio", "metadata wire key")
            check(fields["duration_seconds"] as? Double == 201.25 && fields["chosen_provider_id"] as? String == id, "duration and ID")
            check(fields["auto_sources"] as? [String] == ["AMLL", "Soda"] && fields["auto_failure_reason"] as? String == "wrong_match",
                  "supported sources and failure reason")
            check(fields["search_title"] == nil && fields["search_artist"] == nil &&
                  !String(decoding: payload, as: UTF8.self).contains("private lyrics"), "fallback shares only projected fields")
            candidate.duration = nil
            check(!LyricsCorrectionSync.canShare(candidate, track: zeroDuration, recordingKey: zeroKey, isrc: nil),
                  "no valid duration to share")
        }
        check(await traffic.acceptedPosts == 3, "server accepts both new providers")
        print("WP4 feedback loop PASS (\(checks) checks)")
    }
}
