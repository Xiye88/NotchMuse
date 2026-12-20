import Foundation
import LyricsCore
import zlib

final class SodaLocalQueueIndex: @unchecked Sendable {
    struct Track: Equatable, Sendable {
        let id: String
        let name: String
        let artists: [String]
        let durationMs: Int
        let albumName: String?
        var requiresArtistConfirmation = false
    }

    private static let sodaDirectory = FileManager.default.homeDirectoryForCurrentUser
        .appendingPathComponent("Library/Application Support/SodaMusic")
    private static let defaultPath = sodaDirectory.appendingPathComponent("LunaStorage/QueueCache")
    private static let defaultEntriesURL = sodaDirectory.appendingPathComponent("LunaCacheV2/entries.db")
    private static let maximumEntriesSize = 64 * 1_024 * 1_024
    private let fileURL: URL
    private let entriesURL: URL?
    private let lock = NSLock()
    private var hasCache = false
    private var cachedModificationDate: Date?
    private var cachedTracks: [Track] = []

    init(fileURL: URL, entriesURL: URL? = nil) {
        self.fileURL = fileURL
        self.entriesURL = entriesURL
    }

    convenience init() {
        self.init(fileURL: Self.defaultPath, entriesURL: Self.defaultEntriesURL)
    }

    convenience init(path: URL) {
        self.init(fileURL: path)
    }

    func currentModificationDate() -> Date? {
        let queueDate = Self.modificationDate(at: fileURL)
        let entriesDate = entriesURL.flatMap { Self.modificationDate(at: $0) }
        return [queueDate, entriesDate].compactMap { $0 }.max()
    }

    static func defaultModificationDate() -> Date? {
        SodaLocalQueueIndex().currentModificationDate()
    }

    func tracks() -> [Track] {
        lock.lock()
        defer { lock.unlock() }
        let modificationDate = Self.modificationDate(at: fileURL)
        if hasCache && modificationDate == cachedModificationDate { return cachedTracks }

        let parsed = Self.readTracks(from: fileURL)
        hasCache = true
        cachedModificationDate = modificationDate
        cachedTracks = parsed
        return parsed
    }

    func matchingTrack(for track: SpotifyTrack) -> Track? {
        let rows = tracks()
        let candidates = rows.map {
            TrackMatcher.Candidate(title: $0.name, artists: $0.artists, durationMs: $0.durationMs)
        }
        if let index = TrackMatcher.bestMatchIndex(for: track, candidates: candidates, provider: "SodaQueueCache") {
            return rows[index]
        }
        guard let entriesURL else { return nil }
        return Self.matchingEntry(for: track, at: entriesURL)
    }

    private static func matchingEntry(for track: SpotifyTrack, at url: URL) -> Track? {
        let trimmedTitle = track.name.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !trimmedTitle.isEmpty,
              let attributes = try? FileManager.default.attributesOfItem(atPath: url.path),
              attributes[.type] as? FileAttributeType == .typeRegular,
              let size = attributes[.size] as? NSNumber, size.uint64Value <= maximumEntriesSize,
              let data = try? Data(contentsOf: url, options: .mappedIfSafe),
              data.count <= maximumEntriesSize else { return nil }

        // Use the ID start as the record position, since both title variants can hit it.
        var matches: [Int: (id: String, titleEnd: Int, exact: Bool)] = [:]
        let titles = trimmedTitle == track.name ? [track.name] : [track.name, trimmedTitle]
        for title in titles {
            let needle = Data((title + "track").utf8)
            var searchStart = data.startIndex
            while let range = data.range(of: needle, in: searchStart..<data.endIndex) {
                searchStart = range.lowerBound + 1
                guard let id = entryID(in: data, before: range.lowerBound, titleByteCount: title.utf8.count),
                      matches[id.lowerBound] == nil else { continue }
                matches[id.lowerBound] = (String(decoding: data[id], as: UTF8.self), range.upperBound, title == track.name)
            }
        }

        let primaryArtist = track.artist.replacingOccurrences(
            of: #"(?i)\s+(?:feat\.?|ft\.?|featuring|x)\s+.*$"#, with: "", options: .regularExpression)
            .components(separatedBy: CharacterSet(charactersIn: ",，;/×、")).first ?? track.artist
        let artist = compactArtist(primaryArtist)
        var nextRecordStart = data.endIndex
        var exactIDs = Set<String>()
        let durationMs = Int(exactly: (max(0, track.duration) * 1000).rounded(.towardZero)) ?? 0
        for position in matches.keys.sorted(by: >) {
            guard let match = matches[position] else { continue }
            let windowEnd = min(match.titleEnd + 600, nextRecordStart)
            nextRecordStart = position
            if match.exact { exactIDs.insert(match.id) }
            guard windowEnd > match.titleEnd, !artist.isEmpty else { continue }
            let window = String(decoding: data[match.titleEnd..<windowEnd], as: UTF8.self)
            // Adjacent records can sit inside the same 600-byte window.
            let nextHeader = window.range(of: #"(?<![0-9])[0-9]{15,20}(?![0-9])[\x00-\x1F]{0,2}[^\p{Cc}\uFFFD]+?track"#,
                                          options: .regularExpression)
            let artistWindow = String(window[..<(nextHeader?.lowerBound ?? window.endIndex)])
            if artistWindow.localizedCaseInsensitiveContains(track.artist) || compactArtist(artistWindow).contains(artist) {
                return Track(id: match.id, name: track.name, artists: [track.artist], durationMs: durationMs,
                             albumName: track.album.isEmpty ? nil : track.album)
            }
        }

        guard exactIDs.count == 1, let id = exactIDs.first else { return nil }
        return Track(id: id, name: track.name, artists: [track.artist], durationMs: durationMs,
                     albumName: track.album.isEmpty ? nil : track.album, requiresArtistConfirmation: true)
    }

    private static func entryID(in data: Data, before titleStart: Int, titleByteCount: Int) -> Range<Int>? {
        var end = titleStart
        func isDigit(_ byte: UInt8) -> Bool { (48...57).contains(byte) }
        // Leave ordinary title bytes intact when the search matched only a suffix.
        while end > data.startIndex, titleStart - end < 2,
              !isDigit(data[end - 1]), data[end - 1] < 32 || Int(data[end - 1]) == titleByteCount {
            end -= 1
        }
        var start = end
        while start > max(data.startIndex, titleStart - 24), isDigit(data[start - 1]) {
            start -= 1
        }
        return (15...20).contains(end - start) ? start..<end : nil
    }

    private static func compactArtist(_ value: String) -> String {
        TrackMatcher.simplifiedChinese(value).lowercased().filter { !$0.isWhitespace && $0 != "\u{FFFD}" }
    }

    private static func readTracks(from fileURL: URL) -> [Track] {
        guard let compressed = try? Data(contentsOf: fileURL, options: .mappedIfSafe),
              compressed.count <= 32 * 1_024 * 1_024,
              compressed.count >= 6,
              compressed.prefix(4) == Data("LUNA".utf8),
              compressed[4] == 0x1f,
              compressed[5] == 0x8b,
              let jsonData = gunzip(Data(compressed.dropFirst(4))),
              let object = try? JSONSerialization.jsonObject(with: jsonData) else {
            return []
        }

        var tracks: [Track] = []
        collectTracks(from: object, into: &tracks)
        var seen = Set<String>()
        return tracks.filter { seen.insert("\($0.id)\u{1F}\($0.name)\u{1F}\($0.artists.joined(separator: ","))\u{1F}\($0.durationMs)").inserted }
    }

    private static func modificationDate(at fileURL: URL) -> Date? {
        (try? FileManager.default.attributesOfItem(atPath: fileURL.path)[.modificationDate]) as? Date
    }

    private static func collectTracks(from value: Any, into tracks: inout [Track]) {
        if let dictionary = value as? [String: Any] {
            if let track = decodeTrack(dictionary) { tracks.append(track) }
            for child in dictionary.values { collectTracks(from: child, into: &tracks) }
        } else if let array = value as? [Any] {
            for child in array { collectTracks(from: child, into: &tracks) }
        }
    }

    private static func decodeTrack(_ dictionary: [String: Any]) -> Track? {
        guard let id = stringValue(dictionary["id"]),
              id.range(of: #"^\d{15,20}$"#, options: .regularExpression) != nil,
              let name = stringValue(dictionary["name"]), !name.isEmpty,
              let artists = artistNames(dictionary["artists"]), !artists.isEmpty,
              let durationMs = integerValue(dictionary["duration"]), durationMs > 0 else {
            return nil
        }
        return Track(id: id, name: name, artists: artists, durationMs: durationMs,
                     albumName: albumName(dictionary["album"] ?? dictionary["album_name"] ?? dictionary["albumName"]))
    }

    private static func artistNames(_ value: Any?) -> [String]? {
        if let dictionary = value as? [String: Any], let names = dictionary["name"] as? [Any] {
            return names.compactMap(stringValue).filter { !$0.isEmpty }
        }
        if let array = value as? [Any] {
            return array.compactMap { item in
                if let dictionary = item as? [String: Any] { return stringValue(dictionary["name"]) }
                return stringValue(item)
            }.filter { !$0.isEmpty }
        }
        if let name = stringValue(value), !name.isEmpty { return [name] }
        return nil
    }

    private static func albumName(_ value: Any?) -> String? {
        if let dictionary = value as? [String: Any] { return stringValue(dictionary["name"]) }
        let name = stringValue(value)?.trimmingCharacters(in: .whitespacesAndNewlines)
        return name?.isEmpty == false ? name : nil
    }

    private static func stringValue(_ value: Any?) -> String? {
        if let value = value as? String { return value }
        if let value = value as? NSNumber { return value.stringValue }
        return nil
    }

    private static func integerValue(_ value: Any?) -> Int? {
        if let value = value as? Int { return value }
        if let value = value as? NSNumber { return value.intValue }
        if let value = value as? String { return Int(value) }
        return nil
    }

    private static func gunzip(_ data: Data) -> Data? {
        var stream = z_stream()
        guard inflateInit2_(&stream, 16 + MAX_WBITS, ZLIB_VERSION, Int32(MemoryLayout<z_stream>.size)) == Z_OK else {
            return nil
        }
        defer { inflateEnd(&stream) }

        let maximumSize = 16 * 1_024 * 1_024
        var output = Data()
        var buffer = [UInt8](repeating: 0, count: 64 * 1_024)
        let result: Int32 = data.withUnsafeBytes { source in
            guard let sourceBase = source.bindMemory(to: Bytef.self).baseAddress else { return Z_DATA_ERROR }
            stream.next_in = UnsafeMutablePointer(mutating: sourceBase)
            stream.avail_in = uInt(source.count)

            while true {
                let status = buffer.withUnsafeMutableBytes { destination -> Int32 in
                    stream.next_out = destination.bindMemory(to: Bytef.self).baseAddress
                    stream.avail_out = uInt(destination.count)
                    return inflate(&stream, Z_NO_FLUSH)
                }
                let produced = buffer.count - Int(stream.avail_out)
                if produced > 0 { output.append(contentsOf: buffer.prefix(produced)) }
                if output.count > maximumSize { return Z_MEM_ERROR }
                if status == Z_STREAM_END { return status }
                guard status == Z_OK, stream.avail_in > 0 || produced > 0 else { return status }
            }
        }
        return result == Z_STREAM_END ? output : nil
    }
}

struct SodaMusicLyricsSource {
    typealias NetworkLoader = @Sendable (URLRequest) async throws -> (Data, URLResponse)

    private static let userAgent = "LunaPC/2.1.0(12292405)"
    private static let browserUserAgent = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15"
    private static let defaultQueueIndex = SodaLocalQueueIndex()
    private let deviceID: String
    private let installID: String
    private let queueIndex: SodaLocalQueueIndex
    private let networkLoader: NetworkLoader?

    init(
        deviceID: String = "738\(Int.random(in: 10_000_000...99_999_999))\(Int.random(in: 10_000_000...99_999_999))",
        installID: String = "739\(Int.random(in: 10_000_000...99_999_999))\(Int.random(in: 10_000_000...99_999_999))",
        queueIndex: SodaLocalQueueIndex = SodaMusicLyricsSource.defaultQueueIndex,
        networkLoader: NetworkLoader? = nil
    ) {
        self.deviceID = deviceID
        self.installID = installID
        self.queueIndex = queueIndex
        self.networkLoader = networkLoader
    }

    func syncedLyrics(for track: SpotifyTrack) async throws -> [LyricLine] {
        try await candidate(for: track)?.document.normalizedLines ?? []
    }

    func candidate(for track: SpotifyTrack) async throws -> LyricsCandidate? {
        if let localTrack = queueIndex.matchingTrack(for: track) {
            do {
                let data = try await loadH5(trackID: localTrack.id)
                if let candidate = try parseH5Candidate(data, for: track, queueTrack: localTrack) { return candidate }
            } catch {
                // A temporary H5 failure can still use the existing provider path.
            }
        }

        guard let searchData = try await load(searchRequest(for: track)),
              let trackID = try matchingTrackID(in: searchData, for: track),
              let detailData = try await load(detailRequest(trackID: trackID)) else { return nil }
        return try parseCandidate(detailData, for: track, expectedTrackID: trackID)
    }

    func seoTrackRequest(trackID: String) -> URLRequest {
        var components = URLComponents(string: "https://beta-luna.douyin.com/luna/h5/seo_track")!
        components.queryItems = [
            URLQueryItem(name: "track_id", value: trackID),
            URLQueryItem(name: "device_platform", value: "web")
        ]
        var request = URLRequest(url: components.url!)
        request.setValue(Self.browserUserAgent, forHTTPHeaderField: "User-Agent")
        request.setValue("https://beta-luna.douyin.com/", forHTTPHeaderField: "Referer")
        request.timeoutInterval = 8
        return request
    }

    func parseH5Candidate(_ data: Data, for track: SpotifyTrack, queueTrack: SodaLocalQueueIndex.Track) throws -> LyricsCandidate? {
        guard let payload = try JSONSerialization.jsonObject(with: data) as? [String: Any] else { return nil }
        if integerValue(payload["status_code"]) == 1_000_091 { return nil }
        guard let lyric = payload["lyric"] as? [String: Any],
              let content = lyric["content"] as? String,
              let type = lyric["type"] as? String else { return nil }

        let h5Track = findTrack(in: payload)
        if let id = h5Track?.id, id != queueTrack.id { return nil }
        if queueTrack.requiresArtistConfirmation, h5Track?.artists.isEmpty != false { return nil }
        let title = h5Track?.name ?? queueTrack.name
        let artists = h5Track?.artists.isEmpty == false ? h5Track!.artists : queueTrack.artists
        let durationMs = h5Track?.durationMs ?? queueTrack.durationMs
        let album = h5Track?.albumName ?? queueTrack.albumName
        let candidate = TrackMatcher.Candidate(title: title, artists: artists, durationMs: durationMs)
        guard TrackMatcher.bestMatchIndex(for: track, candidates: [candidate], provider: "Soda") == 0 else { return nil }

        let lines = type.lowercased() == "krc"
            ? KugouLyricsSource().parseKRC(content)
            : LyricParser.parse(content)
        guard !lines.isEmpty else { return nil }
        return LyricsCandidate(document: TimedLyricDocument(lines: lines, metadata: LyricsMetadata(provider: "Soda", platformTrackID: queueTrack.id)),
            provider: "Soda", sourcePlatform: "soda", sourceTrackID: queueTrack.id,
            sourceTitle: title, sourceArtist: artists.joined(separator: ", "), sourceAlbum: album,
            sourceDuration: Double(durationMs) / 1000, sourceISRC: nil,
            matcherScore: TrackMatcher.score(track, candidate: candidate))
    }

    private func loadH5(trackID: String) async throws -> Data {
        let result: (Data, URLResponse)
        if let networkLoader { result = try await networkLoader(seoTrackRequest(trackID: trackID)) }
        else { result = try await LyricsHTTP.data(for: seoTrackRequest(trackID: trackID)) }
        return try LyricsHTTP.validate(data: result.0, response: result.1)
    }

    private func findTrack(in value: Any) -> SodaH5Track? {
        if let dictionary = value as? [String: Any] {
            if let track = SodaH5Track(dictionary: dictionary) { return track }
            for key in ["seo_track", "track"] {
                if let child = dictionary[key], let track = findTrack(in: child) { return track }
            }
            for child in dictionary.values {
                if let track = findTrack(in: child) { return track }
            }
        } else if let array = value as? [Any] {
            for child in array {
                if let track = findTrack(in: child) { return track }
            }
        }
        return nil
    }

    private func integerValue(_ value: Any?) -> Int? {
        if let value = value as? Int { return value }
        if let value = value as? NSNumber { return value.intValue }
        if let value = value as? String { return Int(value) }
        return nil
    }

    private func load(_ request: URLRequest) async throws -> Data? {
        let circuit = EmptyResponseCircuit.shared
        guard circuit.allowsRequest() else { return nil }
        let result: (Data, URLResponse)
        do {
            if let networkLoader { result = try await networkLoader(request) }
            else { result = try await LyricsHTTP.data(for: request) }
        } catch {
            if !Task.isCancelled { circuit.observe(status: nil, byteCount: 0) }
            throw error
        }
        let status = (result.1 as? HTTPURLResponse)?.statusCode
        circuit.observe(status: status, byteCount: result.0.count)
        if status == 200 && result.0.isEmpty { return nil }
        return try LyricsHTTP.validate(data: result.0, response: result.1)
    }

    final class EmptyResponseCircuit: @unchecked Sendable {
        static let shared = EmptyResponseCircuit()
        private let lock = NSLock()
        private var consecutive = 0
        private var blockedUntil: Double = 0

        func allowsRequest(now: Double = ProcessInfo.processInfo.systemUptime) -> Bool {
            lock.withLock { now >= blockedUntil }
        }

        func observe(status: Int?, byteCount: Int, now: Double = ProcessInfo.processInfo.systemUptime) {
            lock.withLock {
                guard now >= blockedUntil else { return }
                consecutive = status == 200 && byteCount == 0 ? consecutive + 1 : 0
                if consecutive == 3 {
                    blockedUntil = now + 30 * 60
                    consecutive = 0
                }
            }
        }
    }

    func searchRequest(for track: SpotifyTrack) -> URLRequest {
        var components = URLComponents(string: "https://api.qishui.com/luna/pc/search/track")!
        components.queryItems = commonQueryItems + [
            URLQueryItem(name: "q", value: "\(track.name) \(track.artist)"),
            URLQueryItem(name: "cursor", value: ""),
            URLQueryItem(name: "search_id", value: ""),
            URLQueryItem(name: "search_method", value: "input")
        ]
        return request(url: components.url!)
    }

    func detailRequest(trackID: String) -> URLRequest {
        var components = URLComponents(string: "https://api.qishui.com/luna/pc/track_v2")!
        components.queryItems = commonQueryItems
        var request = request(url: components.url!)
        request.httpMethod = "POST"
        request.setValue("application/x-www-form-urlencoded", forHTTPHeaderField: "Content-Type")
        var body = URLComponents()
        body.queryItems = [
            URLQueryItem(name: "track_id", value: trackID),
            URLQueryItem(name: "media_type", value: "track"),
            URLQueryItem(name: "queue_type", value: "")
        ]
        request.httpBody = body.percentEncodedQuery?.data(using: .utf8)
        return request
    }

    func matchingTrackID(in data: Data, for track: SpotifyTrack) throws -> String? {
        let response = try JSONDecoder().decode(SodaSearchResponse.self, from: data)
        let tracks = response.resultGroups.flatMap(\.data).compactMap { item in
            item.meta.itemType == "track" ? item.entity.track : nil
        }
        let candidates = tracks.map {
            TrackMatcher.Candidate(title: $0.name, artists: $0.artists.map(\.name), durationMs: $0.duration)
        }
        guard let index = TrackMatcher.bestMatchIndex(for: track, candidates: candidates, provider: "Soda") else { return nil }
        return tracks[index].id
    }

    func parseDetail(_ data: Data, for track: SpotifyTrack) throws -> [LyricLine] {
        try parseCandidate(data, for: track)?.document.normalizedLines ?? []
    }

    func parseCandidate(_ data: Data, for track: SpotifyTrack, expectedTrackID: String? = nil) throws -> LyricsCandidate? {
        let response = try JSONDecoder().decode(SodaDetailResponse.self, from: data)
        guard expectedTrackID == nil || response.track.id == expectedTrackID else { return nil }
        let candidate = TrackMatcher.Candidate(
            title: response.track.name,
            artists: response.track.artists.map(\.name),
            durationMs: response.track.duration
        )
        guard TrackMatcher.bestMatchIndex(for: track, candidates: [candidate], provider: "Soda") == 0,
              let lyric = response.lyric else { return nil }
        let lines = lyric.type.lowercased() == "krc"
            ? KugouLyricsSource().parseKRC(lyric.content)
            : LyricParser.parse(lyric.content)
        guard !lines.isEmpty else { return nil }
        return LyricsCandidate(document: TimedLyricDocument(lines: lines, metadata: LyricsMetadata(provider: "Soda", platformTrackID: response.track.id)),
            provider: "Soda", sourcePlatform: "soda", sourceTrackID: response.track.id,
            sourceTitle: response.track.name, sourceArtist: response.track.artists.map(\.name).joined(separator: ", "), sourceAlbum: response.track.album?.name,
            sourceDuration: Double(response.track.duration) / 1000, sourceISRC: nil,
            matcherScore: TrackMatcher.score(track, candidate: candidate))
    }

    private var commonQueryItems: [URLQueryItem] {
        [
            URLQueryItem(name: "aid", value: "386088"),
            URLQueryItem(name: "app_name", value: "luna_pc"),
            URLQueryItem(name: "device_id", value: deviceID),
            URLQueryItem(name: "install_id", value: installID),
            URLQueryItem(name: "did", value: deviceID),
            URLQueryItem(name: "iid", value: installID),
            URLQueryItem(name: "device_platform", value: "PC"),
            URLQueryItem(name: "device_type", value: "pc"),
            URLQueryItem(name: "version_code", value: "2.1.0"),
            URLQueryItem(name: "version_name", value: "2.1.0")
        ]
    }

    private func request(url: URL) -> URLRequest {
        var request = URLRequest(url: url)
        request.setValue(Self.userAgent, forHTTPHeaderField: "User-Agent")
        request.setValue("https://api.qishui.com/", forHTTPHeaderField: "Referer")
        request.timeoutInterval = 8
        return request
    }
}

private struct SodaH5Track {
    let id: String?
    let name: String?
    let artists: [String]
    let durationMs: Int?
    let albumName: String?

    init?(dictionary: [String: Any]) {
        let id = (dictionary["id"] as? String) ?? (dictionary["track_id"] as? String)
        let name = dictionary["name"] as? String
        let artists = SodaLocalQueueIndexArtistParser.names(dictionary["artists"])
        let duration = SodaLocalQueueIndexArtistParser.integer(dictionary["duration"] ?? dictionary["duration_ms"])
        let album = SodaLocalQueueIndexArtistParser.album(dictionary["album"] ?? dictionary["album_name"] ?? dictionary["albumName"])
        guard id != nil || name != nil || !artists.isEmpty || duration != nil || album != nil else { return nil }
        self.id = id
        self.name = name
        self.artists = artists
        self.durationMs = duration
        self.albumName = album
    }
}

private enum SodaLocalQueueIndexArtistParser {
    static func names(_ value: Any?) -> [String] {
        if let dictionary = value as? [String: Any], let values = dictionary["name"] as? [Any] {
            return values.compactMap { $0 as? String }.filter { !$0.isEmpty }
        }
        if let values = value as? [Any] {
            return values.compactMap {
                if let dictionary = $0 as? [String: Any] { return dictionary["name"] as? String }
                return $0 as? String
            }.filter { !$0.isEmpty }
        }
        if let value = value as? String, !value.isEmpty { return [value] }
        return []
    }

    static func integer(_ value: Any?) -> Int? {
        if let value = value as? Int { return value }
        if let value = value as? NSNumber { return value.intValue }
        if let value = value as? String { return Int(value) }
        return nil
    }

    static func album(_ value: Any?) -> String? {
        if let dictionary = value as? [String: Any] { return dictionary["name"] as? String }
        if let value = value as? String, !value.isEmpty { return value }
        return nil
    }
}

private struct SodaSearchResponse: Decodable {
    let resultGroups: [Group]

    struct Group: Decodable { let data: [Item] }
    struct Item: Decodable {
        let meta: Meta
        let entity: Entity
    }
    struct Meta: Decodable {
        let itemType: String
        enum CodingKeys: String, CodingKey { case itemType = "item_type" }
    }
    struct Entity: Decodable { let track: SodaTrack? }

    enum CodingKeys: String, CodingKey { case resultGroups = "result_groups" }
}

private struct SodaDetailResponse: Decodable {
    let lyric: SodaLyric?
    let track: SodaTrack
}

private struct SodaTrack: Decodable {
    let id: String
    let name: String
    let duration: Int
    let artists: [SodaArtist]
    let album: SodaAlbum?
}

private struct SodaAlbum: Decodable { let name: String? }
private struct SodaArtist: Decodable { let name: String }
private struct SodaLyric: Decodable {
    let content: String
    let type: String
}
