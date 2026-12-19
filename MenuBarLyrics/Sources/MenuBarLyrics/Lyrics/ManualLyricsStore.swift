import CryptoKit
import Foundation
import LyricsCore

struct ManualLyricCandidate: Identifiable, Sendable {
    enum Precision: String, Codable, Sendable {
        case word, line, plain
        static func timed(_ document: TimedLyricDocument) -> Self {
            document.lines.contains { $0.timingFidelity == .word } ? .word : .line
        }
    }
    let provider: String
    let providerID: String
    let title: String
    let artist: String
    var album: String?
    var duration: TimeInterval?
    var precision: Precision?
    var preloadedDocument: TimedLyricDocument?
    var id: String { provider + "|" + providerID }

    init(provider: String, providerID: String, title: String, artist: String,
         album: String? = nil, duration: TimeInterval? = nil, precision: Precision? = nil,
         preloadedDocument: TimedLyricDocument? = nil) {
        self.provider = provider
        self.providerID = providerID
        self.title = title
        self.artist = artist
        self.album = album
        self.duration = duration
        self.precision = precision ?? preloadedDocument.map(Precision.timed)
        self.preloadedDocument = preloadedDocument
    }

    init(_ source: LyricsCandidate) {
        self.init(provider: source.provider, providerID: source.sourceTrackID ?? ManualLyricsStore.hash(source.document),
                  title: source.sourceTitle, artist: source.sourceArtist, album: source.sourceAlbum,
                  duration: source.sourceDuration, preloadedDocument: source.document)
    }

    static func textDocument(_ text: String, provider: String) -> (TimedLyricDocument, Precision) {
        let text = text.trimmingCharacters(in: CharacterSet(charactersIn: "\u{feff}"))
        let parsed = LyricParser.parseDocument(text, provider: provider)
        if !parsed.lines.isEmpty { return (parsed, .timed(parsed)) }
        // Plain rows are read as a static scrollable sheet, never fed to the timing clock.
        let rows = text.split(whereSeparator: \.isNewline).map { $0.trimmingCharacters(in: .whitespaces) }
            .filter { !$0.isEmpty }.map { LyricLine(time: 0, text: $0) }
        return (TimedLyricDocument(lines: rows, metadata: LyricsMetadata(provider: provider)), .plain)
    }
}

struct ManualLyricsSearchReport: Sendable {
    enum Status: Sendable { case success, empty, timeout, error, cancelled }
    var candidates: [ManualLyricCandidate] = []
    var statuses: [String: Status] = [:]

    mutating func append(_ rows: [ManualLyricCandidate]) {
        var seen = Set(candidates.map(\.id))
        candidates.append(contentsOf: rows.filter { seen.insert($0.id).inserted })
    }
}

enum ManualLyricsError: Error { case empty, changedTrack, invalidRecord }

struct ManualLyricOverride: Codable, Equatable, Sendable {
    let recordingKey: String
    let provider: String
    let providerID: String
    let title: String
    let artist: String
    let album: String
    let duration: TimeInterval
    let documentHash: String
    let lines: [LyricLine]
    let sourceOffset: TimeInterval
    let precision: ManualLyricCandidate.Precision
    let offsetSeconds: TimeInterval
    let savedAt: Date
    let schemaVersion: Int

    init(recordingKey: String, candidate: ManualLyricCandidate, document: TimedLyricDocument, offset: TimeInterval) {
        self.recordingKey = recordingKey
        provider = candidate.provider
        providerID = candidate.providerID
        title = candidate.title
        artist = candidate.artist
        album = candidate.album ?? ""
        duration = candidate.duration ?? 0
        documentHash = ManualLyricsStore.hash(document)
        lines = document.lines
        sourceOffset = document.metadata.lyricOffset
        precision = candidate.precision == .plain ? .plain : .timed(document)
        offsetSeconds = precision == .plain ? 0 : offset
        savedAt = Date()
        schemaVersion = 1
    }

    var document: TimedLyricDocument {
        TimedLyricDocument(lines: lines, metadata: LyricsMetadata(provider: provider, platformTrackID: providerID,
                                                                  lyricOffset: sourceOffset))
    }
    var candidate: ManualLyricCandidate {
        ManualLyricCandidate(provider: provider, providerID: providerID, title: title, artist: artist,
                             album: album, duration: duration, precision: precision, preloadedDocument: document)
    }

    func offset(for candidate: ManualLyricCandidate, document: TimedLyricDocument) -> TimeInterval {
        provider == candidate.provider && providerID == candidate.providerID && documentHash == ManualLyricsStore.hash(document)
            ? offsetSeconds : 0
    }
}

enum ManualLyricTiming {
    // Provider offset is already represented by document.normalizedLines.
    static func position(_ playback: TimeInterval, global: TimeInterval, track: TimeInterval) -> TimeInterval {
        playback + global + track
    }
}

@MainActor
final class ManualLyricsStore {
    static let shared = ManualLyricsStore()
    private let fileURL: URL
    private var values: [String: ManualLyricOverride] = [:]
    private var readError: Error?

    init(directory: URL = URL.applicationSupportDirectory.appendingPathComponent("NotchMuse"),
         preview: Bool = Bundle.main.object(forInfoDictionaryKey: "NotchMusePreview") as? Bool == true) {
        fileURL = directory.appendingPathComponent(preview ? "manual_lyrics_overrides_preview.json" : "manual_lyrics_overrides.json")
        guard FileManager.default.fileExists(atPath: fileURL.path) else { return }
        do {
            let records = try JSONDecoder().decode([ManualLyricOverride].self, from: Data(contentsOf: fileURL))
            for record in records { values[record.recordingKey] = record }
        } catch { readError = error }
    }

    func override(for key: String) -> ManualLyricOverride? {
        guard let record = values[key], record.schemaVersion == 1, !record.lines.isEmpty,
              record.documentHash == Self.hash(record.document) else { return nil }
        return record
    }

    func update(_ record: ManualLyricOverride?, target: String, current: String?) throws {
        guard current == target, record == nil || record?.recordingKey == target else { throw ManualLyricsError.changedTrack }
        if let readError { throw readError }
        if let record, record.lines.isEmpty || record.documentHash != Self.hash(record.document) {
            throw ManualLyricsError.invalidRecord
        }
        if record == nil && values[target] == nil { return }
        var next = values
        next[target] = record
        try FileManager.default.createDirectory(at: fileURL.deletingLastPathComponent(), withIntermediateDirectories: true)
        try JSONEncoder().encode(Array(next.values)).write(to: fileURL, options: .atomic)
        values = next
    }

    nonisolated static func recordingKey(for track: SpotifyTrack, playerSource: String?, nativeTrackID: String?, isrc: String?) -> String {
        func normalized(_ text: String) -> String {
            text.precomposedStringWithCanonicalMapping.lowercased().split(whereSeparator: \.isWhitespace)
                .joined(separator: " ").replacingOccurrences(of: "%", with: "%25").replacingOccurrences(of: "|", with: "%7C")
        }
        let platform = normalized(playerSource ?? "unknown")
        if let id = (nativeTrackID ?? track.nativeTrackID)?.trimmingCharacters(in: .whitespacesAndNewlines),
           !["", "0", "-1", "null", "unknown", "missing value", "undefined"].contains(id.lowercased()),
           id.range(of: #"^[a-zA-Z0-9:._-]{1,256}$"#, options: .regularExpression) != nil {
            return "\(platform)|native|\(id)"
        }
        if let isrc = RecordingISRC.normalized(isrc) { return "\(platform)|isrc|\(isrc)" }
        let bucket = track.duration.isFinite && track.duration > 0 ? String(format: "%.0f", track.duration) : "unknown"
        return [platform, "metadata", normalized(track.name), normalized(track.artist), bucket, normalized(track.album)].joined(separator: "|")
    }

    nonisolated static func hash(_ document: TimedLyricDocument) -> String {
        let encoder = JSONEncoder()
        encoder.outputFormatting = .sortedKeys
        guard var bytes = try? encoder.encode(document.lines) else { return "" }
        bytes.append(contentsOf: String(document.metadata.lyricOffset).utf8)
        return SHA256.hash(data: bytes).map { String(format: "%02x", $0) }.joined()
    }
}
