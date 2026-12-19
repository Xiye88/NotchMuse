import Foundation
import LyricsCore

struct NetEaseLyricsSource {
    struct LyricPayload: Sendable {
        let lines: [LyricLine]
        let isInstrumental: Bool
        var hasBackwardStarts = false

        var evidence: LyricsCandidate.Evidence { isInstrumental ? .instrumental : .timedLyrics }
    }

    func syncedLyrics(for track: SpotifyTrack) async throws -> [LyricLine] {
        try await candidate(for: track)?.document.normalizedLines ?? []
    }

    func candidate(for track: SpotifyTrack) async throws -> LyricsCandidate? {
        let songs = try await search(track)
        guard let song = selectedSong(songs, for: track) else { return nil }
        guard let payload = try await lyricPayload(songID: String(song.id)) else { return nil }
        return makeCandidate(song: song, lines: payload.lines, for: track, evidence: payload.evidence, hasBackwardStarts: payload.hasBackwardStarts)
    }

    func manualCandidates(for track: SpotifyTrack, limit: Int = 5) async throws -> [ManualLyricCandidate] {
        let songs = try await search(track)
        return Array(songs.prefix(limit)).map { song in
            ManualLyricCandidate(provider: "NetEase", providerID: String(song.id), title: song.name,
                artist: song.artists.map(\.name).joined(separator: ", "), album: song.album?.name,
                duration: Double(song.duration) / 1000)
        }
    }

    func loadManualCandidate(_ candidate: ManualLyricCandidate) async throws -> TimedLyricDocument {
        guard let payload = try await lyricPayload(songID: candidate.providerID) else { throw ManualLyricsError.empty }
        return TimedLyricDocument(lines: payload.lines, metadata: LyricsMetadata(provider: "NetEase", platformTrackID: candidate.providerID), hasBackwardStarts: payload.hasBackwardStarts)
    }

    func selectedSong(_ songs: [Song], for track: SpotifyTrack) -> Song? {
        // Apply the existing recording gate before ranking; another album must
        // not hide the requested release during metadata deduplication.
        let bound = songs.filter {
            LyricsSelection.albumMatches($0.album?.name, track: track) &&
            TrackMatcher.identityRejectReason(track, title: $0.name, artist: $0.artists.map(\.name).joined(separator: ", "), album: $0.album?.name, duration: Double($0.duration) / 1000) == nil &&
            abs(Double($0.duration) / 1000 - track.duration) <= 2
        }
        let songs = bound.isEmpty ? songs : bound
        let candidates = songs.map {
            TrackMatcher.Candidate(title: $0.name, artists: $0.artists.map(\.name), durationMs: $0.duration)
        }
        guard let index = matchingIndex(for: track, candidates: candidates) else { return nil }
        return songs[index]
    }

    func makeCandidate(song: Song, lines: [LyricLine], for track: SpotifyTrack,
                       evidence: LyricsCandidate.Evidence = .timedLyrics, hasBackwardStarts: Bool = false) -> LyricsCandidate? {
        guard !lines.isEmpty || evidence == .instrumental else { return nil }
        let match = TrackMatcher.Candidate(title: song.name, artists: song.artists.map(\.name), durationMs: song.duration)
        return LyricsCandidate(document: TimedLyricDocument(lines: lines, metadata: LyricsMetadata(provider: "NetEase", platformTrackID: String(song.id)), hasBackwardStarts: hasBackwardStarts),
            provider: "NetEase", sourcePlatform: "netease", sourceTrackID: String(song.id),
            sourceTitle: song.name, sourceArtist: song.artists.map(\.name).joined(separator: ", "), sourceAlbum: song.album?.name,
            sourceDuration: Double(song.duration) / 1000, sourceISRC: nil, matcherScore: TrackMatcher.score(track, candidate: match), evidence: evidence)
    }

    /// A public richer endpoint; IDs still come from conservative search or live-authorized Exact-ID.
    func lyricPayload(songID: String) async throws -> LyricPayload? {
        do {
            let (data, response) = try await LyricsHTTP.data(for: lyricRequest(songID: songID, rich: true))
            let validated = try LyricsHTTP.validate(data: data, response: response)
            if let payload = try parsePayload(validated) { return payload }
        } catch is CancellationError {
            throw CancellationError()
        } catch {
            // Existing endpoint remains available if the richer public endpoint fails.
        }
        try Task.checkCancellation()
        let (data, response) = try await LyricsHTTP.data(for: lyricRequest(songID: songID, rich: false))
        return try parsePayload(LyricsHTTP.validate(data: data, response: response))
    }

    func lyricRequest(songID: String, rich: Bool) -> URLRequest {
        var components = URLComponents(string: rich ? "https://music.163.com/api/song/lyric/v1" : "https://music.163.com/api/song/lyric")!
        components.queryItems = [URLQueryItem(name: "id", value: songID), URLQueryItem(name: "lv", value: "-1")]
        if rich {
            components.queryItems! += ["kv", "tv", "rv", "yv", "ytv", "yrv"].map { URLQueryItem(name: $0, value: "-1") }
        }
        return request(components.url!)
    }

    /// nil denotes an unsupported response, while [] is a legitimate no-lyrics result.
    func parseLyrics(_ data: Data) throws -> [LyricLine]? {
        try parsePayload(data)?.lines
    }

    func parsePayload(_ data: Data) throws -> LyricPayload? {
        let payload = try JSONDecoder().decode(LyricResponse.self, from: data)
        guard payload.code == 200 else { return nil }
        if payload.pureMusic == true { return LyricPayload(lines: [], isInstrumental: true) }
        if let yrc = payload.yrc?.lyric {
            let document = LyricParser.parseYRCDocument(yrc)
            if !document.lines.isEmpty {
                return LyricPayload(lines: withTranslations(document.normalizedLines, from: payload.tlyric?.lyric),
                                    isInstrumental: false, hasBackwardStarts: document.hasBackwardStarts)
            }
        }
        guard let lyric = payload.lrc?.lyric else { return nil }
        let document = LyricParser.parseDocument(lyric)
        return LyricPayload(lines: withTranslations(document.normalizedLines, from: payload.tlyric?.lyric),
                            isInstrumental: false, hasBackwardStarts: document.hasBackwardStarts)
    }

    /// Only mutually unique timestamps within 450ms qualify. Crowded or duplicate
    /// starts remain untranslated rather than pairing two lines by array index.
    private func withTranslations(_ lines: [LyricLine], from translationText: String?) -> [LyricLine] {
        guard let translationText else { return lines }
        let translations = LyricParser.parse(translationText)
        return lines.map { line in
            let matches = translations.filter { abs($0.time - line.time) <= 0.45 }
            guard matches.count == 1, let translation = matches.first,
                  lines.filter({ abs($0.time - translation.time) <= 0.45 }).count == 1 else { return line }
            return LyricLine(time: line.time, text: line.text, translation: translation.text,
                             endTime: line.endTime, segments: line.segments, endTimeIsEstimated: line.endTimeIsEstimated)
        }
    }

    func matchingIndex(for track: SpotifyTrack, candidates: [TrackMatcher.Candidate]) -> Int? {
        let matchingTrack = SpotifyTrack(
            name: track.name,
            artist: track.artist.replacingOccurrences(of: "/", with: ","),
            album: track.album,
            duration: track.duration,
            relaxedDurationMatching: track.relaxedDurationMatching
        )
        if let index = TrackMatcher.bestMatchIndex(for: matchingTrack, candidates: candidates, provider: "NetEase") {
            return index
        }
        guard track.duration > 0, track.duration <= 65 else { return nil }
        let exactIdentityMatches = candidates.indices.filter { index in
            let candidate = candidates[index]
            let fullDurationTrack = SpotifyTrack(
                name: matchingTrack.name,
                artist: matchingTrack.artist,
                album: matchingTrack.album,
                duration: Double(candidate.durationMs) / 1000
            )
            return TrackMatcher.score(fullDurationTrack, candidate: candidate) >= TrackMatcher.acceptanceThreshold
        }
        return exactIdentityMatches.count == 1 ? exactIdentityMatches[0] : nil
    }

    private func search(_ track: SpotifyTrack) async throws -> [Song] {
        let searchRequest = searchRequest(for: track)
        let (data, response) = try await LyricsHTTP.data(for: searchRequest)
        return try parseSearch(LyricsHTTP.validate(data: data, response: response))
    }

    func parseSearch(_ data: Data) throws -> [Song] {
        let songs = try JSONDecoder().decode(SearchResponse.self, from: data).result?.songs ?? []
        var seen = Set<NetEaseMetadataKey>()
        return songs.filter { seen.insert(metadataKey(for: $0)).inserted }
    }

    func searchRequest(for track: SpotifyTrack) -> URLRequest {
        var form = URLComponents()
        form.queryItems = [
            URLQueryItem(name: "s", value: TrackMatcher.chineseSearchQuery(for: track)),
            URLQueryItem(name: "type", value: "1"),
            URLQueryItem(name: "limit", value: "10"),
            URLQueryItem(name: "offset", value: "0")
        ]
        var searchRequest = request(URL(string: "https://music.163.com/api/search/get")!)
        searchRequest.httpMethod = "POST"
        searchRequest.setValue("application/x-www-form-urlencoded", forHTTPHeaderField: "Content-Type")
        searchRequest.httpBody = form.percentEncodedQuery?.data(using: .utf8)
        return searchRequest
    }

    private func request(_ url: URL) -> URLRequest {
        var request = URLRequest(url: url)
        request.setValue("https://music.163.com/", forHTTPHeaderField: "Referer")
        request.setValue("NotchMuse/0.3 (macOS)", forHTTPHeaderField: "User-Agent")
        request.timeoutInterval = 8
        return request
    }

    private func metadataKey(for song: Song) -> NetEaseMetadataKey {
        NetEaseMetadataKey(
            title: normalize(song.name),
            artists: Set(song.artists.map { normalize($0.name) }),
            album: song.album?.name.map(normalize),
            duration: (song.duration + 500) / 1000
        )
    }

    private func normalize(_ value: String) -> String {
        value.folding(options: [.caseInsensitive, .diacriticInsensitive], locale: .current)
            .unicodeScalars.filter(CharacterSet.alphanumerics.contains)
            .map(String.init).joined()
    }

}

private struct NetEaseMetadataKey: Hashable {
    let title: String
    let artists: Set<String>
    let album: String?
    let duration: Int
}

private struct SearchResponse: Decodable {
    let result: SearchResult?
}

private struct SearchResult: Decodable {
    let songs: [Song]
}

struct Song: Decodable {
    let id: Int
    let name: String
    let artists: [Artist]
    let duration: Int
    let album: NetEaseAlbum?
}

struct NetEaseAlbum: Decodable { let name: String? }

struct Artist: Decodable {
    let name: String
}

private struct LyricResponse: Decodable {
    let code: Int?
    let pureMusic: Bool?
    let yrc: LRC?
    let lrc: LRC?
    let tlyric: LRC?

    private enum CodingKeys: String, CodingKey { case code, pureMusic, yrc, lrc, tlyric }

    init(from decoder: Decoder) throws {
        let values = try decoder.container(keyedBy: CodingKeys.self)
        code = try values.decodeIfPresent(Int.self, forKey: .code)
        pureMusic = try? values.decode(Bool.self, forKey: .pureMusic)
        yrc = try values.decodeIfPresent(LRC.self, forKey: .yrc)
        lrc = try values.decodeIfPresent(LRC.self, forKey: .lrc)
        // Providers occasionally return an object or malformed scalar here. Ignore only
        // the translation field so valid original lyrics still decode.
        tlyric = try? values.decode(LRC.self, forKey: .tlyric)
    }
}

private struct LRC: Decodable {
    let lyric: String?
}
