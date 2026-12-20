import Foundation
import LyricsCore

// Standalone source-boundary tests; no network or player access.
enum DebugLog {
    static func spotify(_ text: String) { }
    static func metadata(_ text: String) -> String { text }
    static func lyricsDiagnostic(_ text: String) { }
    static func lyrics(_ text: String) { }
}

private actor AMLLFixtureRequests {
    var paths: [String] = []
    func record(_ path: String) { paths.append(path) }
}

@main struct LyricsProviderCandidateTests {
    static func main() async throws {
        var checks = 0
        func check(_ passed: Bool, _ message: String) { precondition(passed, message); checks += 1 }
        let track = SpotifyTrack(name: "Song", artist: "Artist", album: "Request Album", duration: 200, nativeTrackID: "spotify:track:4uLU6hMCjMI75M1A2tKUQC")
        let line = LyricLine(time: 10, text: "fixture")
        let lrclibData = Data(#"[{"id":42,"trackName":"Song","artistName":"Artist","albumName":"Actual Album","duration":201,"syncedLyrics":"[offset:500]\n[00:10.00]fixture"}]"#.utf8)
        let lrclib = try LRCLIBLyricsSource().parseCandidate(lrclibData, for: track)!
        check(lrclib.sourceTrackID == "42" && lrclib.sourcePlatform == "lrclib", "LRCLIB preserves catalog namespace")
        check(lrclib.sourceAlbum == "Actual Album" && lrclib.sourceDuration == 201, "LRCLIB preserves selected album/duration")
        check(lrclib.document.metadata.lyricOffset == 0.5 && lrclib.document.normalizedLines[0].time == 9.5, "LRCLIB offset normalized once")
        check(try LRCLIBLyricsSource().parse(lrclibData, for: track) == lrclib.document.normalizedLines, "LRCLIB legacy parser compatibility")
        check(TrackMatcher.artistGroupKey("Artist feat. Guest", expectedArtists: ["Artist, Guest"]) == Set(["artist", "guest"]), "feat. syntax shares the canonical artist group")
        check(TrackMatcher.artistGroupKey("Artist and Guest", expectedArtists: ["Artist, Guest"]) == Set(["artist", "guest"]), "and syntax is accepted only with matching expected artists")
        check(TrackMatcher.artistGroupKey("Artist and Guest", expectedArtists: ["Artist"]) == Set(["artistandguest"]), "and syntax does not split without sufficient context")
        check(TrackMatcher.artistGroupKey("The Band", expectedArtists: ["The Band"]) == Set(["theband"]), "natural-language artist names remain intact")
        let collaborators = SpotifyTrack(name: "Song", artist: "Artist, Guest", album: "Request Album", duration: 200)
        let andCandidateData = Data(#"[{"id":99,"trackName":"Song","artistName":"Artist and Guest","albumName":"Request Album","duration":200,"syncedLyrics":"[00:10.00]fixture"}]"#.utf8)
        check(try LRCLIBLyricsSource().parseCandidate(andCandidateData, for: collaborators)?.sourceTrackID == "99", "context-aware and artist candidate remains selectable")
        func duplicatePayload(_ secondLRC: String, _ secondDuration: Double = 200) throws -> Data {
            try JSONSerialization.data(withJSONObject: [
                ["id": 1, "trackName": "Song", "artistName": "Artist", "albumName": "Original", "duration": 200, "syncedLyrics": "[00:10.00]fixture"],
                ["id": 2, "trackName": "song", "artistName": "ARTIST", "albumName": "Alternate", "duration": secondDuration, "syncedLyrics": secondLRC]
            ])
        }
        check(try LRCLIBLyricsSource().parseCandidate(duplicatePayload("[00:10.00]fixture"), for: track) != nil, "identical duplicate uploads do not create ambiguity")
        check(try LRCLIBLyricsSource().parseCandidate(duplicatePayload("[00:20.00]fixture"), for: track) == nil, "same metadata conflicting vocal start rejects before dedup")
        check(try LRCLIBLyricsSource().parseCandidate(duplicatePayload("[00:10.00]different words"), for: track) == nil, "same metadata different lyric text rejects before dedup")
        check(try LRCLIBLyricsSource().parseCandidate(duplicatePayload("[offset:1000]\n[00:10.00]fixture"), for: track) == nil, "different effective offset is conflicting timeline")
        check(try LRCLIBLyricsSource().parseCandidate(duplicatePayload("[00:10.00]fixture", 202), for: track) == nil, "competing recording duration not silently deduplicated")
        let netease = NetEaseLyricsSource()
        let search = Data(#"{"result":{"songs":[{"id":456,"name":"Song","artists":[{"name":"Artist"}],"duration":200500,"album":{"name":"Catalog Album"}}]}}"#.utf8)
        let song = netease.selectedSong(try netease.parseSearch(search), for: track)!
        let neteaseCandidate = netease.makeCandidate(song: song, lines: [line], for: track)!
        check(neteaseCandidate.sourceTrackID == "456" && neteaseCandidate.sourcePlatform == "netease", "NetEase preserves actual selected ID")
        check(neteaseCandidate.sourceAlbum == "Catalog Album" && neteaseCandidate.sourceDuration == 200.5, "NetEase milliseconds converted exactly")
        check(neteaseCandidate.sourceISRC == nil, "metadata match does not manufacture ISRC")
        let releases = Data(#"{"result":{"songs":[{"id":1,"name":"Song","artists":[{"name":"Artist"}],"duration":200000,"album":{"name":"Single"}},{"id":2,"name":"Song","artists":[{"name":"Artist"}],"duration":200000,"album":{"name":"Request Album"}}]}}"#.utf8)
        let releaseSongs = try netease.parseSearch(releases)
        check(releaseSongs.count == 2 && netease.selectedSong(releaseSongs, for: track)?.id == 2, "different albums survive dedup; strict requested album ranked first")
        let conflictReleases = Data(#"[{"id":1,"trackName":"Song","artistName":"Artist","albumName":"Single","duration":200,"syncedLyrics":"[00:30.00]other version"},{"id":2,"trackName":"Song","artistName":"Artist","albumName":"Request Album","duration":200,"syncedLyrics":"[00:10.00]fixture"}]"#.utf8)
        check(try LRCLIBLyricsSource().parseCandidate(conflictReleases, for: track)?.sourceTrackID == "2", "ineligible release cannot hide the strict album-bound upload")
        let sameAlbumConflict = String(decoding: conflictReleases, as: UTF8.self).replacingOccurrences(of: "Single", with: "Request Album")
        check(try LRCLIBLyricsSource().parseCandidate(Data(sameAlbumConflict.utf8), for: track) == nil, "same requested album with conflicting lyrics still refuses")
        let mux = LRCMuxLyricsSource()
        func muxData(_ source: String, _ url: String) -> Data {
            Data("""
            {"track":{"title":"Song","artist":"Artist","album":"Resolved Album","duration":200,"isrc":"USAAA2600001"},"meta":{"source":{"id":"\(source)","name":"Fixture","url":"\(url)"},"level":"line"},"lines":[{"text":"fixture","start":10000,"end":12000}]}
            """.utf8)
        }
        let muxCandidate = try mux.parseCandidate(muxData("netease", "https://music.163.com/#/song?id=987"), for: track)!
        check(muxCandidate.sourceTrackID == "987" && muxCandidate.sourcePlatform == "netease", "LRCMux exposes verified-host source ID")
        check(muxCandidate.sourceAlbum == "Resolved Album" && muxCandidate.sourceISRC == "USAAA2600001", "LRCMux preserves resolver metadata separately")
        check(muxCandidate.document.timingFidelity == .estimated, "LRCMux synthetic line ends remain estimated")
        check(try mux.parseCandidate(muxData("netease", "https://example.com/song?id=987"), for: track)!.sourceTrackID == nil, "LRCMux rejects foreign host identity")
        check(try mux.parseCandidate(muxData("kugou", "https://kugou.com"), for: track)!.sourceTrackID == nil, "provider homepage does not identify recording")
        let marker = Data(#"{"code":200,"pureMusic":true,"lrc":{"lyric":"[00:05.00]纯音乐，请欣赏"}}"#.utf8)
        let markerPayload = try netease.parsePayload(marker)
        check(markerPayload?.isInstrumental == true && markerPayload?.lines == [], "NetEase pureMusic evidence is preserved without rendering the notice")
        let qq = QQMusicLyricsSource()
        let qqData = Data(#"{"req_1":{"data":{"body":{"song":{"list":[{"mid":"source-mid","title":"Song","singer":[{"name":"Artist"}],"interval":201,"album":{"name":"QQ Album"}}]}}}}}"#.utf8)
        let qqSong = try qq.matchingSong(in: qqData, for: track)!
        let qqCandidate = qq.makeCandidate(song: qqSong, lines: [line], for: track)!
        check(qqCandidate.sourceTrackID == "source-mid" && qqCandidate.sourcePlatform == "qq", "QQ actual MID retained")
        check(qqCandidate.sourceAlbum == "QQ Album" && qqCandidate.sourceDuration == 201, "QQ selected metadata retained")
        check(try qq.matchingSongMID(in: qqData, for: track) == qqCandidate.sourceTrackID, "QQ old MID parser compatibility")
        let qqReleases = Data(#"{"req_1":{"data":{"body":{"song":{"list":[{"mid":"single","title":"Song","singer":[{"name":"Artist"}],"interval":200,"album":{"name":"Single"}},{"mid":"bound","title":"Song","singer":[{"name":"Artist"}],"interval":200,"album":{"name":"Request Album"}}]}}}}}"#.utf8)
        check(try qq.matchingSongMID(in: qqReleases, for: track) == "bound", "QQ applies the strict album gate before ambiguity ranking")
        let kugou = KugouLyricsSource()
        let kugouCandidate = kugou.makeCandidate(song: .init(hash: "recording-hash", title: "Song", artist: "Artist", duration: 200), lyrics: .init(id: "lyric-download-id", accessKey: "fixture", title: "Song", artist: "Artist", durationMs: 200750), lines: [line], for: track)!
        check(kugouCandidate.sourceTrackID == "recording-hash", "Kugou recording hash distinguishes lyric download ID")
        check(kugouCandidate.sourceDuration == 200.75 && kugouCandidate.sourcePlatform == "kugou", "Kugou lyric metadata retained")
        let userContribution = Data(#"{"status":200,"candidates":[{"id":"ugc","accesskey":"fixture","song":"Song","singer":"Artist","duration":200000,"product_from":"ugc"}]}"#.utf8)
        let ugc = try kugou.matchingLyrics(in: userContribution, for: track)
        check(ugc?.isUserContribution == true, "Kugou marks a user upload from provider provenance")
        let jayTrack = SpotifyTrack(name: "髮如雪", artist: "周杰倫", album: "十一月的蕭邦", duration: 299)
        let kugouSearchJSON = Data(#"{"status":1,"data":{"info":[{"hash":"jay-hash","songname":"发如雪","singername":"周杰伦","album_name":"十一月的萧邦","duration":299}]}}"#.utf8)
        let matchedKugouJay = try kugou.matchingSong(in: kugouSearchJSON, for: jayTrack)
        check(matchedKugouJay?.hash == "jay-hash" && matchedKugouJay?.album == "十一月的萧邦", "Kugou matches Traditional Chinese Jay Chou and preserves album_name")
        let kugouJayCand = matchedKugouJay.flatMap { kugou.makeCandidate(song: $0, lyrics: .init(id: "1", accessKey: "k", title: "发如雪", artist: "周杰伦", durationMs: 299000), lines: [line], for: jayTrack) }
        check(kugouJayCand?.sourceAlbum == "十一月的萧邦", "Kugou candidate retains sourceAlbum for Tier 3 identity")
        let jjAppleTrack = SpotifyTrack(name: "修煉愛情", artist: "JJ Lin", album: "因你而在 Stories Untold", duration: 287)
        check(TrackMatcher.identityRejectReason(jjAppleTrack, title: "修炼爱情", artist: "林俊杰", album: "因你而在") == nil, "English alias JJ Lin matches 林俊杰")
        check(TrackMatcher.chineseSearchQuery(for: jjAppleTrack) == "修炼爱情 林俊杰", "Chinese search query normalizes JJ Lin and Traditional title")
        check(LyricsSelection.albumMatches("因你而在", track: jjAppleTrack), "bilingual CJK+Latin Apple Music album matches CJK album")
        check(LyricsSelection.albumMatches("范特西", track: SpotifyTrack(name: "愛在西元前", artist: "Jay Chou", album: "范特西 - EP", duration: 234)), "EP suffix matches base album")
        check(!LyricsSelection.albumMatches("其他专辑", track: jjAppleTrack), "different CJK album remains rejected")
        let suyanApple = SpotifyTrack(name: "素颜 (with 何曼婷)", artist: "许嵩", album: "素颜 - Single", duration: 239)
        check(TrackMatcher.identityRejectReason(suyanApple, title: "素颜", artist: "许嵩, 何曼婷", album: "素颜") == nil, "Apple Music (with collaborator) matches multi-artist track")
        check(TrackMatcher.identityRejectReason(suyanApple, title: "素颜", artist: "许嵩, 其他人", album: "素颜") == "artist_mismatch", "wrong collaborator stays rejected")
        check(TrackMatcher.chineseSearchQuery(for: suyanApple) == "素颜 许嵩", "search query strips (with collaborator) noise")
        let elrcLines = LyricParser.parse("[00:26.45] <00:26.450>我<00:26.623>在<00:26.831>沙<00:27.105>滩<00:27.264>")
        check(elrcLines.count == 1 && elrcLines[0].text == "我在沙滩", "Enhanced LRC strips inline <mm:ss.xxx> tags cleanly")
        check(elrcLines[0].timingFidelity == .word && elrcLines[0].segments.count == 4, "Enhanced LRC parses word-level timing segments")
        check(LyricsSelection.albumMatches("十一月的萧邦", track: SpotifyTrack(name: "夜曲", artist: "周杰伦", album: "11月的萧邦", duration: 226)), "Arabic and Chinese month numerals match in album names")
        let ost = SpotifyTrack(name: "像晴天像雨天(電視劇《難哄》心動曲)", artist: "汪蘇瀧", album: "", duration: 236.617)
        check(TrackMatcher.chineseSearchQuery(for: ost) == "像晴天像雨天 汪苏泷", "traditional soundtrack billing is removed from the Chinese lookup")
        check(TrackMatcher.identityRejectReason(ost, title: "像晴天像雨天", artist: "汪苏泷", album: nil) == nil, "soundtrack billing is removed during recording comparison")
        check(TrackMatcher.identityRejectReason(ost, title: "像晴天像雨天 (Live)", artist: "汪苏泷", album: nil) == "version_mismatch", "soundtrack parsing preserves live recording identity")
        let cleanRoom = SpotifyTrack(name: "乾淨的房間", artist: "田馥甄", album: "", duration: 236)
        check(TrackMatcher.identityRejectReason(cleanRoom, title: "干净的房间", artist: "田馥甄", album: nil) == nil, "maps the contextual 乾淨 pair")
        check(TrackMatcher.parsedTitle("乾隆").name != TrackMatcher.parsedTitle("干隆").name, "乾 is preserved outside the specific contextual pair")
        let gee = SpotifyTrack(name: "Gee", artist: "Girls' Generation", album: "Gee - EP", duration: 202.24)
        check(TrackMatcher.chineseSearchQuery(for: gee) == "Gee 少女时代", "uses the provider's localized artist credit")
        check(TrackMatcher.identityRejectReason(gee, title: "Gee", artist: "소녀시대", album: "Gee") == nil, "same recording artist matches across catalog languages")
        check(TrackMatcher.identityRejectReason(gee, title: "Gee (Japanese Version)", artist: "少女时代", album: "Gee") != nil, "alias cannot admit a different language recording")
        let sheena = SpotifyTrack(name: "長く短い祭", artist: "椎名林檎 & 浮雲", album: "", duration: 249.547)
        check(!TrackMatcher.chineseSearchQuery(for: sheena).contains("&"), "Chinese provider lookup tokenizes Han collaboration separators")
        let ytm = SpotifyTrack(name: "少女的祈禱", artist: "楊千嬅", album: "", duration: 211.107, relaxedDurationMatching: true)
        check(TrackMatcher.identityRejectReason(ytm, title: "少女的祈禱", artist: "楊千嬅", album: "楊千嬅萬紫千紅演唱會") == "album_version_mismatch", "albumless YouTube metadata cannot silently pick a live concert version")
        let soda = SodaMusicLyricsSource(deviceID: "fixture", installID: "fixture")
        let sodaData = Data(#"{"track":{"id":"soda-recording","name":"Song","artists":[{"name":"Artist"}],"duration":200250,"album":{"name":"Soda Album"}},"lyric":{"type":"lrc","content":"[00:10.00]fixture"}}"#.utf8)
        let sodaCandidate = try soda.parseCandidate(sodaData, for: track, expectedTrackID: "soda-recording")!
        check(sodaCandidate.sourceTrackID == "soda-recording" && sodaCandidate.sourcePlatform == "soda", "Soda details preserve identity")
        check(sodaCandidate.sourceAlbum == "Soda Album" && sodaCandidate.sourceDuration == 200.25, "Soda details preserve album/duration")
        check(try soda.parseCandidate(sodaData, for: track, expectedTrackID: "different-id") == nil, "Soda detail ID disagreement rejected")
        check(try soda.parseDetail(sodaData, for: track) == sodaCandidate.document.normalizedLines, "Soda legacy parser compatibility")

        let queueFixture = Data(base64Encoded: "TFVOQR+LCAAAAAAAAv+rViosTS1NVbKqVsosSc0tVrKKBrJSlKyUzMzNLczNTY1MDA0NLIC0sYWpko5SXmIuULHSsz1Tnk6cAeQnFpVkFpcUg/RDpKKVXkyb/WRn94sNy5Ria3WUUkqLEksy8/OUrIzMDI3MzYFacpJKcxEalJ52zH26dtmLhlal2lodqOWGRsYmpmbmFpYGYBbCYv+SjNQi7PZCpNDsNACB2tjaWgBGi4bX6QAAAA==")!
        let queueURL = FileManager.default.temporaryDirectory.appendingPathComponent("notchmuse-soda-queue-\(UUID().uuidString)")
        try queueFixture.write(to: queueURL)
        defer { try? FileManager.default.removeItem(at: queueURL) }
        let queueIndex = SodaLocalQueueIndex(fileURL: queueURL)
        let queueTracks = queueIndex.tracks()
        check(queueTracks.count == 2 && queueTracks[0].id == "6778775241108752385", "Soda QueueCache LUNA gzip extracts track IDs")
        check(queueTracks[0].albumName == "初学者" && queueIndex.matchingTrack(for: SpotifyTrack(name: "演员", artist: "薛之谦", album: "初学者", duration: 261.3))?.id == "6778775241108752385", "Soda QueueCache uses strict shared track matching")
        let corruptURL = FileManager.default.temporaryDirectory.appendingPathComponent("notchmuse-soda-corrupt-\(UUID().uuidString)")
        try Data("broken".utf8).write(to: corruptURL)
        defer { try? FileManager.default.removeItem(at: corruptURL) }
        check(SodaLocalQueueIndex(fileURL: corruptURL).tracks().isEmpty, "Soda QueueCache corruption degrades to no tracks")
        check(SodaLocalQueueIndex(fileURL: corruptURL.appendingPathExtension("missing")).tracks().isEmpty, "Soda QueueCache missing file degrades to no tracks")
        let queueTrack = queueTracks[0]
        let h5KRC = Data(#"{"status_code":0,"seo_track":{"id":"6778775241108752385","name":"演员","artists":{"name":["薛之谦"]},"duration":261277,"album":{"name":"初学者"}},"lyric":{"type":"krc","content":"[1000,500]<0,500,0>简单点\n[2000,500]<0,500,0>说话"}}"#.utf8)
        let h5Candidate = try soda.parseH5Candidate(h5KRC, for: SpotifyTrack(name: "演员", artist: "薛之谦", album: "初学者", duration: 261.3), queueTrack: queueTrack)
        check(h5Candidate?.document.normalizedLines.map(\.text) == ["简单点", "说话"] && h5Candidate?.sourceTrackID == queueTrack.id, "Soda H5 SEO KRC parses word-timed lyrics")
        let noLyric = Data(#"{"status_code":1000091}"#.utf8)
        check(try soda.parseH5Candidate(noLyric, for: track, queueTrack: queueTrack) == nil, "Soda H5 no-lyrics status returns nil safely")

        let entriesURL = queueURL.appendingPathExtension("entries.db")
        defer { try? FileManager.default.removeItem(at: entriesURL) }
        func entry(_ id: String, _ title: String, _ artist: String, prefix: [UInt8] = []) -> Data {
            var bytes = Data([0xff, 0x00])
            bytes.append(contentsOf: id.utf8)
            bytes.append(contentsOf: prefix)
            bytes.append(contentsOf: (title + "track").utf8)
            bytes.append(contentsOf: [0xfe, 0x00])
            bytes.append(contentsOf: ("7441234567890123456" + artist).utf8)
            return bytes
        }
        let correctID = "7440106728757086225"
        let otherID = "6740106728757086226"
        let uniqueID = "123456789012345"
        let localTrack = SpotifyTrack(name: "租购", artist: "薛之谦", album: "租购", duration: 198.625)
        let entriesIndex = SodaLocalQueueIndex(fileURL: queueURL, entriesURL: entriesURL)
        check(entriesIndex.matchingTrack(for: localTrack) == nil, "missing entries file yields no cache match")
        try Data([0xff, 0xfe, 0x00]).write(to: entriesURL)
        check(entriesIndex.matchingTrack(for: localTrack) == nil, "corrupt entries file yields no cache match")
        let oversized = try FileHandle(forWritingTo: entriesURL)
        try oversized.write(contentsOf: entry(correctID, "租购", "薛之谦"))
        try oversized.truncate(atOffset: 64 * 1_024 * 1_024 + 1)
        try oversized.close()
        check(entriesIndex.matchingTrack(for: localTrack) == nil, "oversized entries file is skipped even with a plausible record")

        var entries = entry("7440106728757086225123", "租购", "薛之谦")
        entries.append(entry("6440106728757086225", "假租购", "薛之谦"))
        entries.append(entry("7440106728757086224", "租购", "薛之谦"))
        entries.append(entry(otherID, "租购", "其他歌手", prefix: [6]))
        entries.append(entry(correctID, "租购", "薛之谦", prefix: [0, 6]))
        entries.append(entry("7740106728757086225", "租购", "另一位歌手"))
        entries.append(entry("7740106728757086224", "演员", "薛之谦"))
        entries.append(entry(uniqueID, "有过涟漪就够了", ""))
        entries.append(entry("7740106728757086223", "Artist Fixture", "周 杰倫"))
        try entries.write(to: entriesURL)
        check(entriesIndex.matchingTrack(for: localTrack) == .init(id: correctID, name: "租购", artists: ["薛之谦"], durationMs: 198625, albumName: "租购"), "entries returns the last artist-matched title with exact ID and request metadata")
        check(entriesIndex.matchingTrack(for: SpotifyTrack(name: " 租购\n", artist: "其他歌手", album: "", duration: 200))?.id == otherID, "trimmed title handles adjacent same-title records with a different artist")
        check(entriesIndex.matchingTrack(for: SpotifyTrack(name: "租购", artist: "未知歌手", album: "", duration: 200)) == nil, "multiple exact titles without artist evidence remain ambiguous")
        check(entriesIndex.matchingTrack(for: SpotifyTrack(name: "Artist Fixture", artist: "周杰伦, 嘉宾", album: "", duration: 200))?.id == "7740106728757086223", "entries finds a simplified, space-insensitive primary artist")
        check(entriesIndex.matchingTrack(for: SpotifyTrack(name: "演员", artist: "薛之谦", album: "初学者", duration: 261.3)) == queueTrack, "QueueCache keeps priority and original duration")
        let queueDate = Date(timeIntervalSince1970: 1_800_000_000)
        let entriesDate = queueDate.addingTimeInterval(10)
        try FileManager.default.setAttributes([.modificationDate: queueDate], ofItemAtPath: queueURL.path)
        try FileManager.default.setAttributes([.modificationDate: entriesDate], ofItemAtPath: entriesURL.path)
        check(entriesIndex.currentModificationDate() == entriesDate, "entries mtime triggers the retry timestamp")
        try FileManager.default.setAttributes([.modificationDate: entriesDate.addingTimeInterval(10)], ofItemAtPath: queueURL.path)
        check(entriesIndex.currentModificationDate() == entriesDate.addingTimeInterval(10), "newer QueueCache mtime still triggers the retry timestamp")

        let uniqueTrack = SpotifyTrack(name: "有过涟漪就够了", artist: "俊智", album: "", duration: 200)
        let onlyTitle = entriesIndex.matchingTrack(for: uniqueTrack)
        check(onlyTitle?.id == uniqueID && onlyTitle?.requiresArtistConfirmation == true, "a unique exact title can look up H5 for artist confirmation")
        let noArtistKRC = Data(#"{"status_code":0,"lyric":{"type":"krc","content":"[1000,500]<0,500,0>测试"}}"#.utf8)
        check(try soda.parseH5Candidate(noArtistKRC, for: uniqueTrack, queueTrack: onlyTitle!) == nil, "title-only entries require artist evidence from H5")
        let confirmedKRC = Data(#"{"status_code":0,"seo_track":{"id":"123456789012345","name":"有过涟漪就够了","artists":{"name":["俊智"]},"duration":200000},"lyric":{"type":"krc","content":"[1000,500]<0,500,0>测试"}}"#.utf8)
        check(try soda.parseH5Candidate(confirmedKRC, for: uniqueTrack, queueTrack: onlyTitle!)?.sourceTrackID == uniqueID, "H5 artist confirmation admits the title-only cache match")

        let sodaH5 = SodaMusicLyricsSource(deviceID: "fixture", installID: "fixture", queueIndex: entriesIndex) { request in
            let url = request.url!
            let items = URLComponents(url: url, resolvingAgainstBaseURL: false)?.queryItems
            precondition(url.path == "/luna/h5/seo_track" && items?.contains(URLQueryItem(name: "track_id", value: correctID)) == true,
                         "entries ID must go to the official H5 endpoint")
            precondition(request.value(forHTTPHeaderField: "Cookie") == nil, "H5 does not need account cookies")
            let payload = Data(#"{"status_code":0,"lyric":{"type":"krc","content":"[12000,500]<0,500,0>离线测试\n[14000,500]<0,500,0>逐字歌词"}}"#.utf8)
            return (payload, HTTPURLResponse(url: url, statusCode: 200, httpVersion: nil, headerFields: nil)!)
        }
        let official = try await sodaH5.candidate(for: localTrack)!
        check(official.sourceTrackID == correctID && official.document.timingFidelity == .word, "entries lookup returns official word timing through the source entry point")
        check(ManualLyricCandidate(official).precision == .word, "Soda KRC carries word precision to the rematch sheet")
        let matchedKugou = LyricsCandidate(document: official.document, provider: "Kugou", sourcePlatform: "kugou",
            sourceTrackID: "fixture-kugou", sourceTitle: localTrack.name, sourceArtist: localTrack.artist,
            sourceAlbum: localTrack.album, sourceDuration: localTrack.duration, matcherScore: 100)
        let sodaContext = LyricsSelectionContext(track: localTrack, playerSource: "Soda Music", nativeTrackID: "mediaremote-item", isrc: nil)
        check(LyricsSelection.select([matchedKugou, official], context: sodaContext).winner == official, "Soda word timing wins at the same metadata tier during Soda playback")
        check(LyricsSelection.identityTier(official, context: sodaContext) == 3, "opaque playback identity does not promote a catalog candidate")
        let mismatchedID = LyricsSelectionContext(track: localTrack, playerSource: "Soda Music", nativeTrackID: otherID, isrc: nil)
        check(LyricsSelection.rejection(official, context: mismatchedID) == "exact_id_mismatch", "a conflicting Soda catalog ID remains a hard rejection")
        let appleContext = LyricsSelectionContext(track: localTrack, playerSource: "Apple Music", nativeTrackID: nil, isrc: nil)
        check(LyricsSelection.select([official, matchedKugou], context: appleContext).winner == matchedKugou, "Soda preference stays scoped to Soda playback")

        let coverID = "7668140588072962058"
        let coverTitle = "突然好想你(女生弹唱版)"
        let artistID = "7634319714180974626"
        let coverDate = entriesDate.addingTimeInterval(20)
        var coverEntry = Data(coverID.utf8)
        coverEntry.append(UInt8(coverTitle.utf8.count))
        coverEntry.append(contentsOf: (coverTitle + "track" + artistID + "苏晚星").utf8)
        try coverEntry.write(to: entriesURL)
        try FileManager.default.setAttributes([.modificationDate: coverDate], ofItemAtPath: entriesURL.path)

        let coverH5 = SodaMusicLyricsSource(deviceID: "fixture", installID: "fixture", queueIndex: entriesIndex) { request in
            let url = request.url!
            let items = URLComponents(url: url, resolvingAgainstBaseURL: false)?.queryItems
            precondition(url.path == "/luna/h5/seo_track" && items?.contains(URLQueryItem(name: "track_id", value: coverID)) == true,
                         "the normalized title must request the exact official track ID")
            let payload = Data(#"{"status_code":0,"seo_track":{"id":"7668140588072962058","name":"突然好想你(女生弹唱版)","artists":{"name":["苏晚星"]},"duration":201000},"lyric":{"type":"krc","content":"[1000,500]<0,250,0>离线<250,250,0>样本"}}"#.utf8)
            return (payload, HTTPURLResponse(url: url, statusCode: 200, httpVersion: nil, headerFields: nil)!)
        }
        for name in ["突然好想你 (女生弹唱版)", "突然好想你（女生弹唱版）", "突然好想你（女生彈唱版）"] {
            let playing = SpotifyTrack(name: name, artist: "苏晚星", album: "", duration: 201)
            let match = entriesIndex.matchingTrack(for: playing)
            check(match?.id == coverID && match?.requiresArtistConfirmation == false, "entries confirms the cover ID and artist for \(name)")
            let candidate = try await coverH5.candidate(for: playing)
            check(candidate?.provider == "Soda" && candidate?.sourceTrackID == coverID && candidate?.document.timingFidelity == .word,
                  "official H5 metadata validates \(name) and returns Soda word timing")
        }

        let coverTrack = SpotifyTrack(name: "突然好想你 (女生弹唱版)", artist: "苏晚星", album: "", duration: 201)
        let wrongArtist = SpotifyTrack(name: coverTrack.name, artist: "其他歌手", album: "", duration: 201)
        check(entriesIndex.matchingTrack(for: wrongArtist) == nil, "a single title with a conflicting artist cannot fall back to H5")

        let packedID = "7668140588072962059"
        var packedEntry = entry(packedID, "早期不同标题", "苏晚星")
        packedEntry.append(contentsOf: [0xb3])
        packedEntry.append(contentsOf: packedID.utf8)
        packedEntry.append(contentsOf: [0xd9, UInt8(coverTitle.utf8.count)])
        packedEntry.append(contentsOf: coverTitle.utf8)
        packedEntry.append(contentsOf: [0xa5])
        packedEntry.append(contentsOf: "track".utf8)
        packedEntry.append(contentsOf: [0xb3])
        packedEntry.append(contentsOf: artistID.utf8)
        packedEntry.append(contentsOf: [0xaa])
        packedEntry.append(contentsOf: "蘇 晚星".utf8)
        try packedEntry.write(to: entriesURL)
        try FileManager.default.setAttributes([.modificationDate: coverDate], ofItemAtPath: entriesURL.path)
        check(entriesIndex.matchingTrack(for: coverTrack)?.id == coverID, "unchanged entries mtime reuses the extracted index")
        try FileManager.default.setAttributes([.modificationDate: coverDate.addingTimeInterval(10)], ofItemAtPath: entriesURL.path)
        let multipleArtists = SpotifyTrack(name: coverTrack.name, artist: "嘉宾 × 苏晚星", album: "", duration: 201)
        check(entriesIndex.matchingTrack(for: multipleArtists)?.id == packedID, "changed mtime rebuilds the index and matches a packed artist among multiple credits")
        let olderTitle = SpotifyTrack(name: "早期不同标题", artist: "苏晚星", album: "", duration: 201)
        check(entriesIndex.matchingTrack(for: olderTitle) == nil, "the later record replaces an older title for the same ID")

        let amllDirectory = FileManager.default.temporaryDirectory.appendingPathComponent("notchmuse-amll-\(UUID().uuidString)")
        defer { try? FileManager.default.removeItem(at: amllDirectory) }
        let amllCache = amllDirectory.appendingPathComponent("amll-index.jsonl")
        let isrc = "USAAA2600001", spotifyID = "4uLU6hMCjMI75M1A2tKUQC"
        func amllContext(_ platform: String, _ id: String?, _ isrc: String? = nil) -> LyricsSelectionContext {
            .init(track: track, playerSource: platform, nativeTrackID: id, isrc: isrc)
        }
        let exactContext = amllContext("spotify", "spotify:track:" + spotifyID, isrc)
        let directPath = "spotify-lyrics/\(spotifyID).ttml"
        check(AMLLLyricsSource.directPath(for: exactContext) == directPath, "AMLL strips the Spotify track URI prefix")
        check(AMLLLyricsSource.directPath(for: amllContext("appleMusic", "1234567890")) == "am-lyrics/1234567890.ttml" &&
              AMLLLyricsSource.directPath(for: amllContext("NetEaseMusic", "12345")) == "ncm-lyrics/12345.ttml" &&
              AMLLLyricsSource.directPath(for: amllContext("QQMusic", "001QqIDabc")) == "qq-lyrics/001QqIDabc.ttml",
              "AMLL routes the catalog IDs to their own folders")
        check(AMLLLyricsSource.directPath(for: amllContext("apple", "A12BADFE12345678")) == nil &&
              AMLLLyricsSource.directPath(for: amllContext("qq", "../12345")) == nil && AMLLLyricsSource.cacheURL(preview: true) != AMLLLyricsSource.cacheURL(preview: false),
              "AMLL rejects local and path-like IDs and isolates Preview")

        let vocal = ["First verse", "Next phrase", "Soft dawn", "Closing door", "Bright waves", "City lights"]
        let body = zip([10, 40, 70, 100, 145, 185], vocal).map { time, words in
            "<p begin='\(time)s' end='\(time + 2)s'><span begin='\(time)s' end='\(time + 2)s'>\(words)</span><span m:role='x-translation'>译文</span></p>"
        }.joined()
        let payload = """
        <tt xmlns:m="http://www.w3.org/ns/ttml#metadata" xmlns:amll="http://www.example.com/ns/amll">
        <head><metadata><amll:meta key="musicName" value="Song"/><amll:meta key="artists" value="Artist"/>
        <amll:meta key="album" value="Single"/><amll:meta key="album" value="Request Album"/>
        <amll:meta key="spotifyId" value="\(spotifyID)"/><amll:meta key="isrc" value="\(isrc)"/></metadata></head>
        <body dur="200s">\(body)</body></tt>
        """
        let requests = AMLLFixtureRequests()
        let direct = AMLLLyricsSource(cacheURL: amllCache) { path, _ in
            await requests.record(path)
            return path == directPath ? payload : nil
        }
        let exactAMLL = await direct.candidate(for: exactContext)
        check(exactAMLL?.sourceTrackID == spotifyID && exactAMLL?.sourceISRC == isrc && exactAMLL?.sourceAlbum == "Request Album" &&
              exactAMLL.map { LyricsSelection.identityTier($0, context: exactContext) } == 1, "AMLL verifies aliases and retains native and ISRC identity")
        check(await requests.paths == [directPath], "AMLL exact hit uses one GET")
        let conflicting = AMLLLyricsSource(cacheURL: amllCache.appendingPathExtension("conflict")) { path, _ in
            path == directPath ? payload.replacingOccurrences(of: "value=\"Artist\"", with: "value=\"Other Artist\"") : nil
        }
        check(await conflicting.candidate(for: exactContext) == nil, "AMLL exact ID cannot override a conflicting artist")
        check(await direct.candidate(for: amllContext("spotify", spotifyID, "USAAA2600002")) == nil, "AMLL rejects conflicting ISRC")

        let index = """
        malformed row
        {"rawLyricFile":"wrong.ttml","metadata":[["musicName",["Song (Live)"]],["artists",["Artist"]],["album",["Request Album"]]]}
        {"rawLyricFile":"../unsafe.ttml","metadata":[["musicName",["Song"]],["artists",["Artist"]]]}
        {"rawLyricFile":"match.ttml","metadata":[["musicName",["Song"]],["artists",["Artist"]],["album",["Request Album"]],["isrc",["\(isrc)"]]]}
        """
        let indexRequests = AMLLFixtureRequests()
        let indexed = AMLLLyricsSource(cacheURL: amllCache) { path, _ in
            await indexRequests.record(path)
            if path == "metadata/raw-lyrics-index.jsonl" {
                try? await Task.sleep(for: .milliseconds(80))
                return index
            }
            return path == "raw-lyrics/match.ttml" ? "<tt xmlns:m='http://www.w3.org/ns/ttml#metadata'><body dur='200s'>\(body)</body></tt>" : nil
        }
        check(await indexed.candidate(for: exactContext) == nil, "AMLL direct miss and cold index yield immediately")
        var recovered: LyricsCandidate?
        for _ in 0..<100 {
            recovered = await indexed.candidate(for: exactContext)
            if recovered != nil { break }
            try await Task.sleep(for: .milliseconds(20))
        }
        let paths = await indexRequests.paths
        check(recovered?.sourceISRC == isrc && recovered?.sourceTrackID == "match.ttml" &&
              recovered.map { LyricsSelection.identityTier($0, context: exactContext) } == 2,
              "AMLL JSONL verifies title, artist and ISRC and loads the raw lyric after 404")
        check(paths.filter { $0 == "metadata/raw-lyrics-index.jsonl" }.count == 1 &&
              !paths.contains("raw-lyrics/wrong.ttml") && FileManager.default.fileExists(atPath: amllCache.path),
              "AMLL refresh coalesces and skips malformed, live and unsafe index entries")
        let metadataContext = amllContext("apple", nil)
        let unbound = await indexed.candidate(for: metadataContext)
        check(unbound?.evidence == .userContribution && unbound.map {
            LyricsSelection.select([$0], context: metadataContext).winner == nil
        } == true, "AMLL metadata-only lyrics need independent corroboration")
        let manualAMLL = await indexed.manualCandidates(for: track)
        check(manualAMLL.first?.precision == .word && manualAMLL.first?.preloadedDocument?.lines.first?.translation == "译文",
              "AMLL manual search provides a playable bilingual document")
        let peer = LyricsCandidate(document: .init(lines: zip([10.0, 40, 70, 100, 145, 185], vocal).map {
            LyricLine(time: $0.0, text: $0.1)
        }), provider: "NetEase", sourcePlatform: "netease", sourceTrackID: "42", sourceTitle: track.name,
            sourceArtist: track.artist, sourceAlbum: track.album, sourceDuration: 200, matcherScore: 100)
        let corroborated = LyricsSelection.select([peer] + [unbound].compactMap { $0 }, context: metadataContext)
        check(corroborated.winner?.provider == "AMLL", "AMLL word timing can upgrade the same corroborated recording")

        for candidate in [lrclib, neteaseCandidate, muxCandidate, qqCandidate, kugouCandidate, sodaCandidate] {
            check(candidate.sourceTitle == "Song" && candidate.sourceArtist == "Artist", "selected title/artist retained")
            check(candidate.sourceTrackID != track.nativeTrackID, "request native identity never fabricated for generic provider")
            check(candidate.matcherScore != nil, "actual matcher score preserved")
        }
        print("PASS \(checks) provider candidate checks")
    }
}
