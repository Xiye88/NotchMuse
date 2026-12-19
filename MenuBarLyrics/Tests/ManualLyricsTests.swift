import Foundation
import LyricsCore

enum DebugLog {
    static func spotify(_ text: String) {}
    static func metadata(_ text: String) -> String { text }
    static func lyrics(_ text: String) {}
    static func lyricsDiagnostic(_ text: @autoclosure () -> String) {}
}

@main struct ManualLyricsTests {
    @MainActor static func main() async throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: root) }
        func open(_ preview: Bool = false) -> ManualLyricsStore { ManualLyricsStore(directory: root, preview: preview) }
        let store = open()
        let track = SpotifyTrack(name: "Hello", artist: "Adele", album: "25", duration: 295)
        func key(_ id: String?, platform: String = "Spotify", song: SpotifyTrack? = nil, isrc: String? = nil) -> String {
            ManualLyricsStore.recordingKey(for: song ?? track, playerSource: platform, nativeTrackID: id, isrc: isrc)
        }
        let a = key("a"), b = key("b")
        precondition(a != b && a != key("a", platform: "Apple Music"))
        precondition(key(nil) != key(nil, song: SpotifyTrack(name: "Hello (Live)", artist: "Adele", album: "25", duration: 295)))
        precondition(key(nil) != key(nil, song: SpotifyTrack(name: "Hello", artist: "Adele", album: "25", duration: 292)))
        precondition(key(nil, isrc: "GB-BKS-15-00214") == key(nil, isrc: "GBBKS1500214"))
        let (doc, precision) = ManualLyricCandidate.textDocument("[offset:300]\n[00:10.00]<00:10.00>A<00:11.00>B<00:12.00>", provider: "LocalLRC")
        precondition(precision == .word)
        let row = ManualLyricCandidate(provider: "LocalLRC", providerID: "local", title: "Hello", artist: "Adele", preloadedDocument: doc)
        let record = ManualLyricOverride(recordingKey: a, candidate: row, document: doc, offset: 0.2)
        try store.update(record, target: a, current: a)
        let reopened = open()
        precondition(reopened.override(for: a) == record && open(true).override(for: a) == nil)
        try open(true).update(ManualLyricOverride(recordingKey: b, candidate: row, document: doc, offset: -0.1), target: b, current: b)
        precondition(open().override(for: b) == nil && open(true).override(for: b)?.offsetSeconds == -0.1)
        do {
            try reopened.update(record, target: a, current: b)
            preconditionFailure("stale apply")
        } catch ManualLyricsError.changedTrack {}
        do {
            try reopened.update(nil, target: a, current: b)
            preconditionFailure("stale restore")
        } catch ManualLyricsError.changedTrack {}
        let client = LyricsClient(candidateSources: [{ _ in preconditionFailure("manual hit ran a network search") }], manualStore: reopened)
        let lines = try await client.syncedLyrics(for: track, bypassCache: true, playerSource: "Spotify", nativeTrackID: "a")
        precondition(client.selectedProvider == "LocalLRC" && client.selectedDocument == record.document)
        precondition(lines == doc.normalizedLines && lines[0].segments.count == 2)
        func visible(_ time: Double, _ offset: Double) -> Bool {
            let position = ManualLyricTiming.position(time, global: 0.4, track: offset)
            return LyricClock.moment(at: position, in: lines) != nil
        }
        precondition(!visible(9.09, 0.2) && visible(9.11, 0.2))
        precondition(!visible(9.49, -0.2) && visible(9.51, -0.2))
        precondition(record.offset(for: row, document: doc) == 0.2)
        precondition(record.offset(for: row, document: LyricParser.parseDocument("[00:10]Other")) == 0)
        try reopened.update(ManualLyricOverride(recordingKey: a, candidate: row, document: doc, offset: 0), target: a, current: a)
        precondition(open().override(for: a)?.offsetSeconds == 0)
        try reopened.update(nil, target: a, current: a)
        precondition(open().override(for: a) == nil && open(true).override(for: b) != nil)
        let other = LyricsCandidate(document: doc, provider: "QQ", sourceTrackID: "other", sourceTitle: "Other", sourceArtist: "Someone")
        let strict = LyricsClient(candidateSources: [{ _ in other }], names: ["QQ"], manualStore: reopened)
        let rejected = try await strict.syncedLyrics(for: track, playerSource: "Spotify", nativeTrackID: "a")
        precondition(rejected.isEmpty && strict.manualEvidence(for: a).count == 1 && strict.manualEvidence(for: b).isEmpty)
        let plain = ManualLyricCandidate.textDocument("One\nTwo", provider: "LocalLRC")
        precondition(plain.1 == .plain && plain.0.lines.map(\.text) == ["One","Two"])
        print("PASS manual persistence, Preview isolation, offline precedence, timing, hash, track switch, rejected evidence and restore")

        if CommandLine.arguments.contains("--live") {
            let result = await client.searchManualCandidates(title: track.name, artist: track.artist, track: track)
            for name in result.statuses.keys.sorted() {
                let rows = result.candidates.filter { $0.provider == name }
                print(name, result.statuses[name]!, rows.count)
                guard let row = rows.first else { continue }
                do {
                    let loaded = try await client.loadManualCandidateLines(row)
                    print("preview rows", loaded.lines.count)
                } catch { print("preview failed", type(of: error), (error as NSError).code) }
            }
        }
    }
}
