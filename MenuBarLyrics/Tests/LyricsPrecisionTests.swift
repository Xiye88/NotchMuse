import Foundation
import LyricsCore

enum LyricsPrecisionTests {
    struct Vectors: Decodable {
        struct Player: Decodable { let name, title, artist, expectedArtist, expectedTitle: String; let youtube: Bool?; let lookupTitle, lookupArtist: String? }
        struct Browser: Decodable { let name, title, artist, album: String; let duration: Double; let blocked: Bool }
        struct Candidate: Decodable { let title, artist: String; let duration: Double }
        struct Match: Decodable {
            let name, title, artist: String
            let duration: Double
            let video: Bool
            let queryContains: String?
            let candidates: [Candidate]
            let winner: Int?
        }
        struct Soda: Decodable {
            let httpStatuses, bodySizes: [Int]
            let blocked: [Bool]
            let ttlSeconds: Double
        }
        struct Selection: Decodable {
            let referenceDuration, videoDuration, matchingAudioDuration, distractorDuration: Double
            let times: [Double]
            let lines: [String]
        }
        struct Round3: Decodable {
            struct Line: Decodable {
                let time: Double
                let text: String
                init(from decoder: Decoder) throws {
                    var values = try decoder.unkeyedContainer()
                    time = try values.decode(Double.self)
                    text = try values.decode(String.self)
                }
            }
            struct Source: Decodable {
                let provider, platform, document: String
                let duration: Double
                let album: String?
            }
            struct Case: Decodable {
                let name, title, artist: String
                let duration: Double
                let album, winner: String?
                let video, agrees, checkWinner: Bool?
                let candidates: [Source]
            }
            let documents: [String: [Line]]
            let cases: [Case]
        }
        struct InstrumentalTitle: Decodable { let title: String; let blocked: Bool }
        struct LrclibFallback: Decodable { let name, response: String; let winner: String? }
        let lrclibFallback: [LrclibFallback]
        let instrumentalTitles: [InstrumentalTitle]
        let selection: Selection
        let round3: Round3
        let soda: Soda
        let players: [Player]
        let browser: [Browser]
        let matcher: [Match]
    }

    static func run(_ path: String) throws {
        let vectors = try JSONDecoder().decode(Vectors.self, from: Data(contentsOf: URL(fileURLWithPath: path)))
        var failures: [String] = []
        for row in vectors.players {
            let actual = MediaRemoteMetadataSanitizer.sanitize(title: row.title, artist: row.artist, album: nil,
                                                               isBrowserOrYouTube: row.youtube ?? false)
            if actual?.title != row.expectedTitle || actual?.artist != row.expectedArtist ||
                actual?.lyricsLookup?.title != row.lookupTitle || actual?.lyricsLookup?.artist != row.lookupArtist {
                failures.append(row.name)
            }
        }
        for row in vectors.instrumentalTitles {
            if LyricsSelection.isExplicitInstrumental(row.title) != row.blocked { failures.append(row.title) }
        }
        for row in vectors.browser {
            let event = MediaRemoteEvent(bundleIdentifier: "com.google.Chrome", playing: true, title: row.title,
                                        artist: row.artist, album: row.album, duration: row.duration)
            if MediaRemoteMetadataSanitizer.isLikelyNonMusicBrowserEvent(event) != row.blocked { failures.append(row.name) }
        }
        for row in vectors.matcher {
            let track = SpotifyTrack(name: row.title, artist: row.artist, album: "", duration: row.duration,
                                     relaxedDurationMatching: row.video)
            let candidates = row.candidates.map {
                TrackMatcher.Candidate(title: $0.title, artists: [$0.artist], durationMs: Int(($0.duration * 1000).rounded()))
            }
            if let term = row.queryContains, !TrackMatcher.chineseSearchQuery(for: track).contains(term) {
                failures.append("\(row.name): source query spelling")
            }
            let actual = TrackMatcher.diagnostics(for: track, candidates: candidates)
            if actual.selectedIndex != row.winner { failures.append("\(row.name): \(actual.rejectReason)") }
        }
        for row in vectors.lrclibFallback {
            let reference = SpotifyTrack(name: "Golden Example", artist: "Example Singer", album: "Golden Release", duration: 180)
            let candidate = try LRCLIBLyricsSource().parseCandidate(Data(row.response.utf8), for: reference)
            let chosen = candidate.flatMap { $0.document.lines.isEmpty ? nil : $0.sourceTrackID }
            if chosen != row.winner { failures.append(row.name) }
        }
        let circuit = SodaMusicLyricsSource.EmptyResponseCircuit()
        for (index, status) in vectors.soda.httpStatuses.enumerated() {
            circuit.observe(status: status, byteCount: vectors.soda.bodySizes[index], now: Double(index))
            if circuit.allowsRequest(now: Double(index)) == vectors.soda.blocked[index] { failures.append("soda sequence \(index)") }
        }
        let expires = Double(vectors.soda.blocked.count - 1) + vectors.soda.ttlSeconds
        if circuit.allowsRequest(now: expires - 1) || !circuit.allowsRequest(now: expires) { failures.append("soda TTL") }
        let video = vectors.selection
        let track = SpotifyTrack(name: "Twenty January", artist: "An Artist", album: "",
                                 duration: video.videoDuration, relaxedDurationMatching: true)
        let context = LyricsSelectionContext(track: track, playerSource: "YouTube Music", nativeTrackID: nil, isrc: nil)
        func source(_ provider: String, platform: String, duration: Double, id: String? = "recording") -> LyricsCandidate {
            let document = TimedLyricDocument(lines: zip(video.times, video.lines).map { LyricLine(time: $0, text: $1) })
            return LyricsCandidate(document: document, provider: provider, sourcePlatform: platform, sourceTrackID: id,
                                   sourceTitle: track.name, sourceArtist: track.artist, sourceDuration: duration,
                                   matcherScore: TrackMatcher.score(track, candidate: .init(title: track.name, artists: [track.artist],
                                                                    durationMs: Int((duration * 1000).rounded()))))
        }
        let a = source("QQ", platform: "qq", duration: video.referenceDuration)
        let b = source("NetEase", platform: "netease", duration: video.matchingAudioDuration)
        let other = source("LRCLIB", platform: "lrclib", duration: video.distractorDuration)
        let chosen = LyricsSelection.select([a, b, other], context: context).winner?.sourceDuration
        if chosen == nil || abs(chosen! - video.referenceDuration) > 3 { failures.append("YouTube audio consensus") }
        let lone = source("LRCMux", platform: "musixmatch", duration: video.referenceDuration, id: nil)
        if LyricsSelection.select([lone], context: context).winner != nil { failures.append("unbound lone resolver") }
        for row in vectors.round3.cases {
            let isVideo = row.video ?? false
            let track = SpotifyTrack(name: row.title, artist: row.artist, album: row.album ?? "",
                                     duration: row.duration, relaxedDurationMatching: isVideo)
            let context = LyricsSelectionContext(track: track, playerSource: isVideo ? "YouTube Music" : "Apple Music",
                                                 nativeTrackID: nil, isrc: nil)
            let candidates = try row.candidates.map { item -> LyricsCandidate in
                guard let document = vectors.round3.documents[item.document] else {
                    throw Benchmark7Platforms.InvalidInput("Unknown document: \(item.document)")
                }
                return LyricsCandidate(document: TimedLyricDocument(lines: document.map { LyricLine(time: $0.time, text: $0.text) }),
                                       provider: item.provider, sourcePlatform: item.platform,
                                       sourceTrackID: item.provider == "LRCMux" ? nil : item.provider,
                                       sourceTitle: row.title, sourceArtist: row.artist, sourceAlbum: item.album,
                                       sourceDuration: item.duration,
                                       matcherScore: TrackMatcher.score(track, candidate: .init(title: row.title, artists: [row.artist],
                                                                                               durationMs: Int((item.duration * 1000).rounded()))))
            }
            let decision = LyricsSelection.select(candidates, context: context)
            if row.checkWinner != false && decision.winner?.provider != row.winner {
                failures.append("\(row.name): \(decision.winner?.provider ?? decision.reason)")
            }
            if let agrees = row.agrees, LyricsSelection.timelinesAgree(candidates[0], candidates[1], allowPrimaryBody: true) != agrees {
                failures.append("\(row.name): timeline comparison")
            }
        }
        if !failures.isEmpty { throw Benchmark7Platforms.InvalidInput(failures.joined(separator: "\n")) }
        print("Shared Swift precision vectors passed")
    }
}
