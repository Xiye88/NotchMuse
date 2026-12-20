import Foundation
import LyricsCore

struct AMLLLyricsSource: Sendable {
    typealias Loader = @Sendable (String, Double) async -> String?
    static let provider = "AMLL"
    static let shared = AMLLLyricsSource()
    private let index: AMLLIndex
    private let load: Loader

    init(cacheURL: URL = Self.cacheURL(), load: @escaping Loader = { await Self.download($0, timeout: $1) }) {
        self.load = load
        self.index = AMLLIndex(cacheURL: cacheURL, load: load)
    }

    static func cacheURL(preview: Bool = Bundle.main.object(forInfoDictionaryKey: "NotchMusePreview") as? Bool == true) -> URL {
        URL.cachesDirectory.appendingPathComponent(preview ? "NotchMuse Preview" : "NotchMuse")
            .appendingPathComponent("amll-index.jsonl")
    }

    private struct NativeID {
        let platform: String
        let key: String
        let path: String
        let id: String

        init?(_ context: LyricsSelectionContext) {
            guard let platform = context.platform, let raw = context.nativeTrackID else { return nil }
            let route: (String, String, String)
            switch platform {
            case "spotify": route = ("spotify-lyrics", "spotifyId", #"\A[A-Za-z0-9]{22}\z"#)
            case "apple": route = ("am-lyrics", "appleMusicId", #"\A[0-9]{1,15}\z"#)
            case "netease": route = ("ncm-lyrics", "ncmMusicId", #"\A[0-9]{1,12}\z"#)
            case "qq": route = ("qq-lyrics", "qqMusicId", #"\A[A-Za-z0-9]{1,32}\z"#)
            default: return nil
            }
            // AppleScript persistent library IDs are 16-digit hex, outside the catalog namespace.
            let id = platform == "spotify" && raw.hasPrefix("spotify:track:") ? String(raw.dropFirst(14)) : raw
            guard id.range(of: route.2, options: .regularExpression) != nil else { return nil }
            self.platform = platform; self.key = route.1; self.id = id
            self.path = route.0 + "/" + id + ".ttml"
        }
    }

    static func directPath(for context: LyricsSelectionContext) -> String? { NativeID(context)?.path }

    func candidate(for context: LyricsSelectionContext) async -> LyricsCandidate? {
        let native = NativeID(context)
        if let native, let text = await load(native.path, 1.5), !Task.isCancelled,
           let candidate = makeCandidate(text, context: context, native: native, direct: true),
           LyricsSelection.rejection(candidate, context: context) == nil { return candidate }
        guard !Task.isCancelled else { return nil }
        let hits = await matches(context, native: native)
        // Several top-ranked raw files can describe different takes or conflicting timelines.
        guard let hit = hits.first, hits.dropFirst().first?.rank != hit.rank,
              let text = await load("raw-lyrics/" + hit.row.filename, 1.5), !Task.isCancelled,
              let candidate = makeCandidate(text, context: context, native: native, row: hit.row),
              LyricsSelection.rejection(candidate, context: context) == nil else { return nil }
        return candidate
    }

    func manualCandidates(for track: SpotifyTrack) async -> [ManualLyricCandidate] {
        let context = LyricsSelectionContext(track: track, playerSource: nil, nativeTrackID: nil, isrc: nil)
        let hits = await matches(context, native: nil).prefix(3)
        return await withTaskGroup(of: (Int, ManualLyricCandidate?).self) { group in
            for (order, hit) in hits.enumerated() {
                group.addTask {
                    guard let text = await load("raw-lyrics/" + hit.row.filename, 1.5), !Task.isCancelled,
                          let candidate = makeCandidate(text, context: context, native: nil, row: hit.row) else { return (order, nil) }
                    return (order, ManualLyricCandidate(candidate))
                }
            }
            var results: [(Int, ManualLyricCandidate)] = []
            for await (order, candidate) in group {
                if let candidate { results.append((order, candidate)) }
            }
            return results.sorted { $0.0 < $1.0 }.map(\.1)
        }
    }

    func loadReviewedCandidate(_ candidate: ManualLyricCandidate) async throws -> TimedLyricDocument {
        let id = candidate.providerID
        guard id.range(of: #"\A[A-Za-z0-9_-]{1,123}\.ttml\z"#, options: .regularExpression) != nil,
              let text = await load("raw-lyrics/" + id, 1.5) else { throw ManualLyricsError.empty }
        try Task.checkCancellation()
        let document = LyricParser.parseTTML(text)
        guard !document.lines.isEmpty else { throw ManualLyricsError.empty }
        return document
    }

    private func matches(_ context: LyricsSelectionContext, native: NativeID?) async -> [(row: AMLLIndex.Row, rank: Int)] {
        let track = context.track
        let title = TrackMatcher.parsedTitle(track.name).name
        let isrc = RecordingISRC.normalized(context.isrc)
        return await index.snapshot().compactMap { row in
            let exact = native.map { row.fields[$0.key]?.contains($0.id) == true } ?? false
            let sameISRC = isrc.map { row.fields["isrc"]?.compactMap(RecordingISRC.normalized).contains($0) == true } ?? false
            guard exact || sameISRC || row.titles.contains(title),
                  let identity = Self.identity(row.fields, track: track, duration: Self.duration(row.fields) ?? track.duration)
            else { return nil }
            let rank = exact ? 3 : sameISRC ? 2 : LyricsSelection.albumMatches(identity.album, track: track) ? 1 : 0
            return (row, rank)
        }.sorted { $0.rank > $1.rank || ($0.rank == $1.rank && $0.row.filename < $1.row.filename) }
    }

    private func makeCandidate(_ text: String, context: LyricsSelectionContext, native: NativeID?,
                               row: AMLLIndex.Row? = nil, direct: Bool = false) -> LyricsCandidate? {
        let document = LyricParser.parseTTML(text)
        guard !document.lines.isEmpty else { return nil }
        let fields = document.metadata.ttmlFields
        let indexed = row?.fields ?? [:]
        let merged = fields.merging(indexed) { current, _ in current }
        var exact = false
        if let native {
            let lists = [fields[native.key] ?? [], indexed[native.key] ?? []].filter { !$0.isEmpty }
            guard lists.allSatisfy({ $0.contains(native.id) }) else { return nil }
            exact = !lists.isEmpty || (direct && native.platform != "netease")
        }
        if direct && !exact { return nil }
        let isrcLists = [fields, indexed].map { Set(($0["isrc"] ?? []).compactMap(RecordingISRC.normalized)) }.filter { !$0.isEmpty }
        let isrcs = isrcLists.first.map { first in isrcLists.dropFirst().reduce(first) { $0.intersection($1) } } ?? []
        if !isrcLists.isEmpty && isrcs.isEmpty { return nil }
        let expectedISRC = RecordingISRC.normalized(context.isrc)
        if let expectedISRC, !isrcs.isEmpty, !isrcs.contains(expectedISRC) { return nil }
        let sameISRC = expectedISRC.map(isrcs.contains) ?? false
        let confirmed = exact || sameISRC
        let track = context.track
        let reportedDurations = [Self.duration(fields), Self.duration(indexed)].compactMap { $0 }
        let maxDelta = track.relaxedDurationMatching ? 22.0 : 5.0
        guard reportedDurations.allSatisfy({ abs($0 - track.duration) <= maxDelta }),
              let duration = reportedDurations.first ?? (confirmed ? track.duration : document.metadata.ttmlDuration),
              duration > 0,
              let identity = Self.identity(merged, track: track, duration: duration),
              Self.identity(indexed.merging(fields) { current, _ in current }, track: track, duration: duration) != nil
        else { return nil }
        return LyricsCandidate(document: document, provider: Self.provider, sourcePlatform: exact ? native?.platform : "amll",
            sourceTrackID: exact ? native?.id : row?.filename, sourceTitle: identity.title, sourceArtist: identity.artist,
            sourceAlbum: identity.album, sourceDuration: duration, sourceISRC: sameISRC ? expectedISRC : (isrcs.count == 1 ? isrcs.first : nil),
            matcherScore: identity.score, evidence: confirmed ? .timedLyrics : .userContribution)
    }

    private static func duration(_ fields: [String: [String]]) -> Double? {
        fields["duration"]?.compactMap { raw in
            let value = Double(raw.hasSuffix("s") ? String(raw.dropLast()) : raw)
            return value.flatMap { $0.isFinite && $0 > 0 ? $0 : nil }
        }.first
    }

    private static func identity(_ fields: [String: [String]], track: SpotifyTrack, duration: Double)
        -> (title: String, artist: String, album: String?, score: Int)? {
        let artists = fields["artists"] ?? []
        let artist = artists.joined(separator: ", ")
        guard !artist.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty,
              duration.isFinite, duration > 0, duration < 24 * 3600 else { return nil }
        let albums = (fields["album"] ?? []).filter { !$0.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty }
        let albumOptions: [String?] = albums.isEmpty ? [nil] : albums.map(Optional.some)
        for title in fields["musicName"] ?? [] {
            let score = TrackMatcher.score(track, candidate: .init(title: title, artists: artists, durationMs: Int((duration * 1000).rounded())))
            guard score >= TrackMatcher.acceptanceThreshold else { continue }
            let compatible = albumOptions.filter {
                !LyricsSelection.isExplicitInstrumental(title, album: $0 ?? "") &&
                    TrackMatcher.identityRejectReason(track, title: title, artist: artist, album: $0, duration: duration) == nil
            }
            if !compatible.isEmpty {
                let album = compatible.first(where: { LyricsSelection.albumMatches($0, track: track) }) ?? compatible[0]
                return (title, artist, album, score)
            }
        }
        return nil
    }

    private static func download(_ path: String, timeout: Double) async -> String? {
        let limit = path == AMLLIndex.path ? 8 * 1024 * 1024 : 2 * 1024 * 1024
        for base in ["https://cdn.jsdelivr.net/gh/amll-dev/amll-ttml-db@main/",
                     "https://raw.githubusercontent.com/amll-dev/amll-ttml-db/main/"] {
            guard !Task.isCancelled, let url = URL(string: base + path) else { return nil }
            let request = URLRequest(url: url, cachePolicy: .reloadIgnoringLocalCacheData, timeoutInterval: timeout)
            if let (data, response) = try? await LyricsHTTP.data(for: request), data.count <= limit,
               (response as? HTTPURLResponse)?.statusCode == 200, let text = String(data: data, encoding: .utf8) {
                return text
            }
        }
        return nil
    }
}

private actor AMLLIndex {
    static let path = "metadata/raw-lyrics-index.jsonl"
    private static let ttl: TimeInterval = 24 * 3600

    struct Row: Sendable {
        let filename: String
        let fields: [String: [String]]
        let titles: Set<String>
    }

    private let cacheURL: URL
    private let load: AMLLLyricsSource.Loader
    private var rows: [Row] = []
    private var freshUntil = Date.distantPast
    private var nextAttempt = Date.distantPast

    init(cacheURL: URL, load: @escaping AMLLLyricsSource.Loader) {
        self.cacheURL = cacheURL; self.load = load
    }

    // Disk I/O, download, and decoding run once in the background, even during a cold miss.
    func snapshot() -> [Row] {
        let now = Date()
        if freshUntil > now { return rows }
        if nextAttempt <= now {
            nextAttempt = .distantFuture
            Task.detached(priority: .utility) { [cacheURL, load] in
                if let attributes = try? cacheURL.resourceValues(forKeys: [.contentModificationDateKey, .fileSizeKey]),
                   let date = attributes.contentModificationDate, date.addingTimeInterval(Self.ttl) > Date(),
                   (attributes.fileSize ?? Int.max) <= 8 * 1024 * 1024,
                   let cached = try? String(contentsOf: cacheURL, encoding: .utf8) {
                    let decoded = Self.decode(cached)
                    if !decoded.isEmpty {
                        await self.finish(decoded, expires: date.addingTimeInterval(Self.ttl))
                        return
                    }
                }
                let text = await load(Self.path, 8)
                let decoded = Self.decode(text ?? "")
                if !decoded.isEmpty, let text {
                    try? FileManager.default.createDirectory(at: cacheURL.deletingLastPathComponent(), withIntermediateDirectories: true)
                    try? text.write(to: cacheURL, atomically: true, encoding: .utf8)
                }
                await self.finish(decoded, expires: Date().addingTimeInterval(Self.ttl))
            }
        }
        return []
    }

    private func finish(_ rows: [Row], expires: Date) {
        self.rows = rows
        freshUntil = rows.isEmpty ? .distantPast : expires
        nextAttempt = rows.isEmpty ? Date().addingTimeInterval(60) : expires
    }

    private static func decode(_ text: String) -> [Row] {
        let decoder = JSONDecoder()
        var seen = Set<String>()
        return text.split(whereSeparator: \.isNewline).compactMap { line in
            guard let decoded = try? decoder.decode(IndexEntry.self, from: Data(line.utf8)),
                  decoded.rawLyricFile.range(of: #"\A[A-Za-z0-9_-]{1,128}\.ttml\z"#, options: .regularExpression) != nil,
                  seen.insert(decoded.rawLyricFile).inserted else { return nil }
            return Row(filename: decoded.rawLyricFile, fields: decoded.metadata,
                       titles: Set((decoded.metadata["musicName"] ?? []).map { TrackMatcher.parsedTitle($0).name }))
        }
    }

    private struct IndexEntry: Decodable {
        let rawLyricFile: String
        let metadata: [String: [String]]
        enum CodingKeys: CodingKey { case rawLyricFile, metadata }

        init(from decoder: Decoder) throws {
            let object = try decoder.container(keyedBy: CodingKeys.self)
            rawLyricFile = try object.decode(String.self, forKey: .rawLyricFile)
            var values = try object.nestedUnkeyedContainer(forKey: .metadata)
            var fields: [String: [String]] = [:]
            while !values.isAtEnd {
                var pair = try values.nestedUnkeyedContainer()
                let key = try pair.decode(String.self)
                fields[key, default: []] += try pair.decode([String].self)
            }
            metadata = fields
        }
    }
}
