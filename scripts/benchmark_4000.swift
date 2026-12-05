import Foundation
import LyricsCore

/// Evidence emitted by the benchmark build of the production matcher.
final class BenchmarkTrace: @unchecked Sendable {
    let provider: String

    let inspectQuality: Bool

    init(provider: String, inspectQuality: Bool = false) { self.provider = provider; self.inspectQuality = inspectQuality }
    struct Candidate: Encodable {
        let title: String
        let artists: [String]
        let durationMs: Int
        let score: Int
        let reason: String
        let comparedAgainst: Benchmark4000.Identity
        var key: String {
            ([title] + artists + [String(durationMs), comparedAgainst.title, comparedAgainst.artist,
                                  comparedAgainst.album, String(comparedAgainst.duration)]).joined(separator: "\u{1f}")
        }
    }

    struct RawCandidate: Encodable {
        let title: String?
        let artist: String?
    }

    struct Request: Encodable {
        let host: String
        let key: String
        let status: Int?
        let error: String?
        let searchCandidates: [RawCandidate]?
    }

    private let lock = NSLock()
    private var candidates: [String: Candidate] = [:]
    private var requests: [Request] = []
    private var rawTimes: [String: Int] = [:]

    func rawBackwardStarts(for id: String?) -> Int? { lock.withLock { rawTimes[id ?? ""] } }

    func add(_ candidate: TrackMatcher.Candidate, against track: SpotifyTrack, score: Int, reason: String) {
        let row = Candidate(title: candidate.title, artists: candidate.artists, durationMs: candidate.durationMs,
                            score: score, reason: reason, comparedAgainst: Benchmark4000.Identity(track))
        lock.withLock {
            if candidates[row.key] == nil || reason != "eligible" { candidates[row.key] = row }
        }
    }

    func addRequest(url: URL, key: String, status: Int?, error: String?, body: Data? = nil) {
        let search = Self.searchCandidates(url: url, status: status, body: body)
        let timing = inspectQuality && status == 200 ? body.map { BenchmarkLyricQuality.rawTimings(url: url, body: $0) } ?? [:] : [:]
        lock.withLock {
            rawTimes.merge(timing, uniquingKeysWith: max)
            requests.append(Request(host: url.host ?? "", key: key, status: status, error: error, searchCandidates: search))
        }
    }

    // Interpret public search-result envelopes independently of lyrics filters.
    // A nil array means the response did not prove anything about search recall.
    private static func searchCandidates(url: URL, status: Int?, body: Data?) -> [RawCandidate]? {
        if url.host == "api.lrcmux.dev", status == 404 { return [] }
        guard status == 200, let body, let decoded = try? JSONSerialization.jsonObject(with: body) else { return nil }
        typealias JSON = [String: Any]
        func get(_ keys: String...) -> Any? {
            keys.reduce(decoded as Any?) { ($0 as? JSON)?[$1] }
        }
        var rows: [JSON]?
        switch url.host {
        case "lrclib.net": rows = decoded as? [JSON]
        case "api.lrcmux.dev": rows = (get("track") as? JSON).map { [$0] }
        case "music.163.com" where url.path.contains("/search/"):
            rows = get("result", "songs") as? [JSON]
            if rows == nil, (get("result", "songCount") as? Int) == 0 { rows = [] }
        case "u.y.qq.com": rows = get("req_1", "data", "body", "song", "list") as? [JSON]
        case "c.y.qq.com" where url.path.contains("smartbox"):
            rows = get("data", "song", "itemlist") as? [JSON]
        case "mobilecdn.kugou.com":
            rows = (get("data", "info") as? [JSON]).map { $0.flatMap { [$0] + ($0["group"] as? [JSON] ?? []) } }
        case "api.qishui.com" where url.path.hasSuffix("/search/track"):
            rows = (get("result_groups") as? [JSON]).map { groups in
                groups.flatMap { $0["data"] as? [JSON] ?? [] }.compactMap { ($0["entity"] as? JSON)?["track"] as? JSON }
            }
        default: break
        }
        return rows?.map { row in
            let title = (row["trackName"] ?? row["songname"] ?? row["title"] ?? row["name"]) as? String
            let artistField = row["artistName"] ?? row["singername"] ?? row["artist"] ?? row["artists"] ?? row["singer"]
            let artists = (artistField as? [JSON])?.compactMap { $0["name"] as? String }.joined(separator: ", ")
            return RawCandidate(title: title, artist: artistField as? String ?? artists)
        }
    }

    func evidence() -> ([Candidate], [Request]) {
        lock.withLock { (candidates.values.sorted { (-$0.score, $0.key) < (-$1.score, $1.key) }, requests) }
    }
}

enum Benchmark4000 {
    static let usage = """
    benchmark_7platforms --round1 --mode capture|replay --catalog tracks.tsv --profiles profiles.tsv     --http-cache directory --rows results.jsonl [--limit N] [--interval 0.8...1.2] [--workers 8] [--source-scope all|active-five] [--concurrency 1|2] [--retry-failures yes]
    """
    private static let profileNames = ["standard", "domestic", "soda", "youtube", "local_file"]
    private static let sources: [(String, LyricsClient.CandidateSource)] = [
        ("LRCLIB", { try await LRCLIBLyricsSource().candidate(for: $0) }),
        ("NetEase", { try await NetEaseLyricsSource().candidate(for: $0) }),
        ("LRCMux", { try await LRCMuxLyricsSource().candidate(for: $0) }),
        ("QQ", { try await QQMusicLyricsSource().candidate(for: $0) }),
        ("Kugou", { try await KugouLyricsSource().candidate(for: $0) }),
        ("Soda", {
            try await SodaMusicLyricsSource(deviceID: "7382026773187073251", installID: "7392026773187073251").candidate(for: $0)
        })
    ]

    struct Metadata: Codable {
        let id: String
        let bucket: String
        let language: String
        let title: String
        let artist: String
        let album: String
        let duration: Double
        let metadataSource: String

        var track: SpotifyTrack { SpotifyTrack(name: title, artist: artist, album: album, duration: duration) }
        var isGuard: Bool { bucket == "guard" }
        var liveGuard: Bool { isGuard && metadataSource.hasSuffix(":live") }
    }

    struct Identity: Codable {
        let title: String
        let artist: String
        let album: String
        let duration: Double

        init(_ track: SpotifyTrack) {
            title = track.name; artist = track.artist; album = track.album; duration = track.duration
        }
    }

    struct Selected: Encodable {
        let provider: String
        let id: String?
        let title: String
        let artist: String
        let album: String?
        let duration: Double?
        let lines: Int
        let identity: String

        init(_ candidate: LyricsCandidate, identity: String) {
            provider = candidate.provider; id = candidate.sourceTrackID; title = candidate.sourceTitle
            artist = candidate.sourceArtist; album = candidate.sourceAlbum; duration = candidate.sourceDuration
            lines = candidate.document.normalizedLines.count
            self.identity = identity
        }
    }

    struct Provider: Encodable {
        let name: String
        let status: String
        let requests: [BenchmarkTrace.Request]
        let ranked: [BenchmarkTrace.Candidate]
        let candidate: Selected?
    }

    struct Row: Encodable {
        let canonical: Metadata
        let input: Metadata
        let profile: String
        let player: String
        let normalized: Identity?
        let outcome: String
        let root: String?
        let reason: String
        let winner: Selected?
        let quality: BenchmarkLyricQuality?
        let selectionRejections: [String: String]
        let providers: [Provider]
        let potentialSources: [String]
        let requiredSources: [String]
    }

    struct Input {
        let metadata: Metadata
        let profile: String
        let player: PlayerSource?
    }

    static func run(_ args: [String]) async throws {
        if args == ["--help"] { print(usage); return }
        typealias Invalid = Benchmark7Platforms.InvalidInput
        let allowed = Set(["--mode", "--catalog", "--profiles", "--http-cache", "--rows", "--limit", "--interval", "--concurrency", "--retry-failures", "--workers", "--source-scope", "--quality", "--slow-lrcmux"])
        var flags: [String: String] = [:]
        guard args.count.isMultiple(of: 2) else { throw Invalid(usage) }
        for i in stride(from: 0, to: args.count, by: 2) {
            guard allowed.contains(args[i]), flags[args[i]] == nil else { throw Invalid(usage) }
            flags[args[i]] = args[i + 1]
        }
        guard let mode = BenchmarkSnapshotHTTP.Mode(rawValue: flags["--mode"] ?? ""),
              let catalogFile = flags["--catalog"], let profileFile = flags["--profiles"],
              let root = flags["--http-cache"], let outputPath = flags["--rows"],
              let limit = Int(flags["--limit"] ?? String(Int.max)), limit > 0,
              let concurrency = Int(flags["--concurrency"] ?? "2"), (1...2).contains(concurrency),
              let workers = Int(flags["--workers"] ?? "8"), (1...16).contains(workers),
              let interval = Double(flags["--interval"] ?? "1.0"), (0.8...1.2).contains(interval),
              ["all", "active-five"].contains(flags["--source-scope"] ?? "all") else { throw Invalid(usage) }
        let activeNames = Set(sources.map { $0.0 }.filter { flags["--source-scope"] != "active-five" || $0 != "Soda" })
        let inspectQuality = flags["--quality"] == "yes"
        if flags["--quality"] != nil && !inspectQuality { throw Invalid(usage) }
        let retryFailures = flags["--retry-failures"] == "yes"
        let slowLRCMux = flags["--slow-lrcmux"] == "yes"
        if flags["--slow-lrcmux"] != nil && (!slowLRCMux || mode != .capture) { throw Invalid(usage) }
        if flags["--retry-failures"] != nil && (mode != .capture || !retryFailures) { throw Invalid(usage) }
        let catalog = try load(catalogFile).map(\.metadata)
        let profileRows = try load(profileFile)
        let byID = Dictionary(grouping: profileRows, by: { $0.metadata.id })
        guard !catalog.isEmpty, Set(catalog.map(\.id)).count == catalog.count,
              catalog.allSatisfy({ row in
                  let inputs = byID[row.id] ?? []
                  return inputs.count == profileNames.count && Set(inputs.map(\.profile)) == Set(profileNames)
                      && inputs.allSatisfy { $0.player != nil && $0.metadata.bucket == row.bucket && $0.metadata.language == row.language }
              }) else { throw Invalid("Catalog requires unique IDs and exactly five aligned profiles per recording") }

        try await BenchmarkSnapshotHTTP.shared.configure(mode: mode, root: root, interval: interval, concurrency: concurrency,
                                                         retryFailures: retryFailures, slowLRCMux: slowLRCMux)
        let outputURL = URL(fileURLWithPath: outputPath)
        let progressURL = outputURL.appendingPathExtension("partial")
        try Data().write(to: progressURL, options: .atomic)
        let output = try FileHandle(forWritingTo: progressURL)
        defer { try? output.close() }
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.sortedKeys, .withoutEscapingSlashes]
        let recordings = Array(catalog.prefix(limit))
        var total = 0
        try await withThrowingTaskGroup(of: [Row].self) { group in
            var remaining = recordings.makeIterator()
            func enqueue() {
                guard let row = remaining.next() else { return }
                let inputs = byID[row.id] ?? []
                group.addTask {
                    let control = await evaluate(canonical: row, input: Input(metadata: row, profile: "canonical", player: nil),
                                                 cleanHit: false, activeNames: activeNames, inspectQuality: inspectQuality)
                    var batch = [control]
                    for input in inputs {
                        batch.append(await evaluate(canonical: row, input: input, cleanHit: control.outcome == "hit", activeNames: activeNames, inspectQuality: inspectQuality))
                    }
                    return batch
                }
            }
            for _ in 0..<min(workers, recordings.count) { enqueue() }
            for try await batch in group {
                for row in batch { try output.write(contentsOf: try encoder.encode(row) + Data([10])) }
                total += 1
                if total % 10 == 0 || total == recordings.count {
                    let status = await BenchmarkSnapshotHTTP.shared.summary()
                    fputs("\(total)/\(recordings.count) recordings. \(status)\n", stderr)
                }
                enqueue()
            }
        }
        try output.close()
        try FileManager.default.replaceOrMove(outputURL, with: progressURL)
        print(await BenchmarkSnapshotHTTP.shared.summary())
    }

    private static func load(_ path: String) throws -> [Input] {
        typealias Invalid = Benchmark7Platforms.InvalidInput
        let lines = try String(contentsOfFile: path, encoding: .utf8)
            .components(separatedBy: "\n").map { $0.hasSuffix("\r") ? String($0.dropLast()) : $0 }
            .filter { !$0.isEmpty }
        let columns = lines.first?.split(separator: "\t").map(String.init) ?? []
        return try lines.dropFirst().enumerated().map { index, line in
            let fields = line.split(separator: "\t", omittingEmptySubsequences: false).map(String.init)
            guard fields.count == columns.count else { throw Invalid("Column count at \(path):\(index + 2)") }
            let row = Dictionary(zip(columns, fields), uniquingKeysWith: { first, _ in first })
            guard let id = row["id"], !id.isEmpty, let title = row["title"], !title.isEmpty,
                  let artist = row["artist"], let album = row["album"],
                  let duration = row["duration"].flatMap(Double.init), duration.isFinite, duration > 0,
                  let bucket = row["bucket"], let language = row["language"], let source = row["metadata_source"] else {
                throw Invalid("Invalid metadata at \(path):\(index + 2)")
            }
            return Input(metadata: Metadata(id: id, bucket: bucket, language: language, title: title, artist: artist,
                                             album: album, duration: duration, metadataSource: source),
                         profile: row["profile"] ?? "canonical", player: row["player"].flatMap(PlayerSource.init(rawValue:)))
        }
    }

    private static func adapted(_ input: Input) -> LyricsSelectionContext? {
        let spec = input.metadata
        guard let player = input.player else {
            return LyricsSelectionContext(track: spec.track, playerSource: nil, nativeTrackID: nil, isrc: nil)
        }
        let separator = "\u{1f}"
        let snapshot: MusicPlayerSnapshot
        switch player {
        case .appleMusic:
            snapshot = AppleMusicAdapter.parse(["playing", spec.title, spec.artist, spec.album, String(spec.duration), "0", ""].joined(separator: separator))
        case .spotify:
            let payload = ["playing", spec.title, spec.artist, spec.album, String(spec.duration * 1000), "0"].joined(separator: separator)
            snapshot = SpotifyAdapter.snapshot(from: SpotifyReader.parse(payload))
        default:
            let bundle = player == .youtubeMusic ? "com.google.Chrome" : (player.bundleIdentifier ?? "")
            let event = MediaRemoteEvent(bundleIdentifier: bundle, playing: true, title: spec.title,
                artist: spec.artist.isEmpty ? nil : spec.artist, album: spec.album.isEmpty ? nil : spec.album,
                duration: spec.duration)
            snapshot = player == .netEaseMusic ? NetEaseMusicAdapter.snapshot(from: event, isRunning: true)
                : MediaRemotePlayerAdapter.snapshot(from: event, source: player, isRunning: true)
        }
        guard let track = snapshot.currentTrack else { return nil }
        return LyricsSelectionContext(track: track.spotifyTrack, playerSource: player.rawValue,
                                      nativeTrackID: track.nativeTrackID, isrc: track.isrc)
    }

    private static func identity(_ canonical: Metadata, title: String, artist: String,
                                 duration: Double?, album: String? = nil) -> String {
        if canonical.liveGuard {
            let live = #"(?i)\blive\b|concert|现场|現場"#
            guard (title + " " + (album ?? "")).range(of: live, options: .regularExpression) != nil else {
                return "version_mismatch"
            }
        }
        if let reason = TrackMatcher.identityRejectReason(canonical.track, title: title, artist: artist, album: nil, duration: duration) {
            return reason
        }
        guard let duration, duration > 0 else { return "duration_unknown" }
        return abs(canonical.duration - duration) <= 8 ? "compatible_metadata" : "duration_over"
    }

    private static func identity(_ canonical: Metadata, _ candidate: LyricsCandidate) -> String {
        if candidate.provider == "Soda", canonical.id == candidate.sourceTrackID.map({ "soda:" + $0 }) {
            return "native_id"
        }
        return identity(canonical, title: candidate.sourceTitle, artist: candidate.sourceArtist, duration: candidate.sourceDuration, album: candidate.sourceAlbum)
    }

    private static func compatible(_ identity: String) -> Bool {
        identity == "native_id" || identity == "compatible_metadata"
    }

    private static func fetch(_ name: String, _ source: LyricsClient.CandidateSource, context: LyricsSelectionContext,
                              canonical: Metadata, inspectQuality: Bool) async -> (Provider, LyricsCandidate?, Int?) {
        let trace = BenchmarkTrace(provider: name, inspectQuality: inspectQuality)
        var candidate: LyricsCandidate?
        let status = await BenchmarkSnapshotHTTP.$trace.withValue(trace) {
            do {
                candidate = try await source(context.track)
                return candidate == nil ? "empty" : "candidate"
            } catch BenchmarkSnapshotHTTP.Failure.missingSnapshot {
                return "missing_snapshot"
            } catch BenchmarkSnapshotHTTP.Failure.circuitOpen(let reason) {
                return reason
            } catch BenchmarkSnapshotHTTP.Failure.transport(let code) {
                return "transport_\(code)"
            } catch let error as LyricsHTTP.StatusError {
                return error.code == 404 && name == "LRCMux" ? "empty" : "http_\(error.code)"
            } catch is DecodingError {
                return "invalid_response"
            } catch {
                return "provider_error"
            }
        }
        let (ranked, requests) = trace.evidence()
        return (Provider(name: name, status: status, requests: requests, ranked: ranked,
                         candidate: candidate.map { Selected($0, identity: identity(canonical, $0)) }), candidate,
                trace.rawBackwardStarts(for: candidate?.sourceTrackID))
    }

    private static func observedMiss(_ report: Provider, canonical: Metadata) -> Bool {
        guard report.status == "empty" else { return false }
        let responses = report.requests.compactMap(\.searchCandidates)
        let expectedTitle = TrackMatcher.parsedTitle(canonical.title).name
        return !responses.isEmpty && responses.joined().allSatisfy { raw in
            guard let title = raw.title, !title.isEmpty else { return false }
            return TrackMatcher.parsedTitle(title).name != expectedTitle
        }
    }

    private static func evaluate(canonical: Metadata, input: Input, cleanHit: Bool, activeNames: Set<String>, inspectQuality: Bool) async -> Row {
        let player = input.player?.rawValue ?? "Canonical"
        guard let context = adapted(input) else {
            return Row(canonical: canonical, input: input.metadata, profile: input.profile, player: player, normalized: nil,
                       outcome: canonical.isGuard ? "guard_clear" : "miss", root: "dirty_metadata",
                       reason: "adapter_dropped", winner: nil, quality: nil, selectionRejections: [:],
                       providers: [], potentialSources: [], requiredSources: [])
        }
        let evidence = await withTaskGroup(of: (Provider, LyricsCandidate?, Int?).self) { group in
            for (name, source) in sources where activeNames.contains(name) {
                group.addTask { await fetch(name, source, context: context, canonical: canonical, inspectQuality: inspectQuality) }
            }
            var rows: [(Provider, LyricsCandidate?, Int?)] = []
            for await row in group { rows.append(row) }
            return rows.sorted { $0.0.name < $1.0.name }
        }
        let activeEvidence = evidence.filter { activeNames.contains($0.0.name) }
        let candidates = activeEvidence.compactMap { $0.1 }
        let reports = activeEvidence.map { $0.0 }
        let decision = LyricsSelection.select(candidates, context: context)
        let winner = decision.winner.map { Selected($0, identity: identity(canonical, $0)) }
        let quality = inspectQuality ? decision.winner.map { candidate in
            BenchmarkLyricQuality(winner: candidate, language: canonical.language, duration: canonical.duration,
                                  rawBackwardStarts: activeEvidence.first { $0.0.name == candidate.provider }?.2)
        } : nil
        let confirmed = winner.map { $0.lines > 0 && compatible($0.identity) } ?? false
        let incomplete = reports.contains { row in
            !["empty", "candidate"].contains(row.status) || row.requests.contains {
                let status = $0.status ?? 0
                return $0.error != nil || (status != 200 && !(status == 404 && row.name == "LRCMux"))
            }
        }
        let potential = reports.compactMap { row in row.candidate.flatMap {
            $0.lines > 0 && compatible($0.identity) ? row.name : nil
        } }
        let required = confirmed ? candidates.map(\.provider).filter { removed in
            let without = LyricsSelection.select(candidates.filter { $0.provider != removed }, context: context).winner
            return without.map { !compatible(identity(canonical, $0)) || $0.document.normalizedLines.isEmpty } ?? true
        }.sorted() : []
        let outcome: String
        if canonical.isGuard {
            if winner != nil && !canonical.liveGuard { outcome = "guard_false_match" }
            else if winner != nil { outcome = confirmed ? "guard_live_hit" : "guard_false_match" }
            else { outcome = incomplete ? "guard_unresolved" : "guard_clear" }
        } else if confirmed {
            outcome = "hit"
        } else {
            outcome = winner == nil ? "miss" : "wrong_or_unverified_selection"
        }

        var root: String?
        var reason = winner?.identity ?? decision.reason
        if outcome == "miss" || outcome == "wrong_or_unverified_selection" || outcome == "guard_false_match" {
            let track = context.track
            let changed = TrackMatcher.parsedTitle(track.name).name != TrackMatcher.parsedTitle(canonical.title).name
                || TrackMatcher.artistKeys([track.artist]).group != TrackMatcher.artistKeys([canonical.artist]).group
            let rejections = reports.flatMap(\.ranked).filter { candidate in
                compatible(identity(canonical, title: candidate.title, artist: candidate.artists.joined(separator: ", "),
                                    duration: Double(candidate.durationMs) / 1000))
            }.map(\.reason)
            if outcome == "guard_false_match" {
                root = "guard_false_match"
            } else if cleanHit && changed && (!incomplete || reports.allSatisfy { row in
                row.status != "missing_snapshot" && !row.requests.contains { $0.error == "missing_snapshot" }
            }) {
                root = "dirty_metadata"
                reason = "canonical_hit_with_changed_query"
            } else if !potential.isEmpty {
                root = "selection_reject"
                if let winner {
                    reason = "qualified_candidate_lost_to_" + winner.identity
                } else {
                    reason = potential.compactMap { decision.rejected[$0] }.sorted().first ?? decision.reason
                }
            } else if !rejections.isEmpty && rejections.allSatisfy({ !["selected", "eligible"].contains($0) }),
                      let reject = ["ambiguous_gap", "title_mismatch", "artist_mismatch", "version_mismatch", "duration_over_8s"]
                        .first(where: { rejections.contains($0) }) {
                root = "matcher_reject"
                reason = reject == "duration_over_8s" ? "duration_over" : reject
            } else if incomplete {
                let missing = reports.contains { $0.status == "missing_snapshot" || $0.requests.contains { $0.error == "missing_snapshot" } }
                let network = reports.contains { $0.status.hasPrefix("transport_") || $0.status == "paused_ratelimit" ||
                    $0.requests.contains { [408, 429, 500, 502, 503, 504].contains($0.status ?? 0) } }
                root = missing ? "snapshot_missing" : network ? "network_or_ratelimit" : "provider_response_error"
                reason = reports.filter { $0.status != "empty" && $0.status != "candidate" }
                    .map { "\($0.name)=\($0.status)" }.joined(separator: ", ")
                if reason.isEmpty { reason = "incomplete_provider_request_chain" }
            } else if winner == nil && reports.count == activeNames.count && rejections.isEmpty &&
                        reports.allSatisfy({ observedMiss($0, canonical: canonical) }) {
                root = "source_miss"
                reason = "no_compatible_recording_in_observed_searches"
            } else {
                root = "unclassified"
            }
        }
        return Row(canonical: canonical, input: input.metadata, profile: input.profile, player: player,
                   normalized: Identity(context.track), outcome: outcome, root: root, reason: reason, winner: winner, quality: quality,
                   selectionRejections: decision.rejected, providers: evidence.map { $0.0 }, potentialSources: potential, requiredSources: required)
    }
}

private extension FileManager {
    func replaceOrMove(_ destination: URL, with source: URL) throws {
        if fileExists(atPath: destination.path) {
            _ = try replaceItemAt(destination, withItemAt: source)
        } else {
            try moveItem(at: source, to: destination)
        }
    }
}
