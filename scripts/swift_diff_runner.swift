import Foundation
import LyricsCore

// Support the diagnostics referenced by the four supplied source files.
// Keep stdout reserved for the JSON result.
enum DebugLog {
    static func spotify(_ message: String) {}
    static func lyricsDiagnostic(_ message: String) {}
    static func metadata(_ value: String) -> String { value }
}

@main
struct SwiftDiffRunner {
    private struct Fixture: Decodable {
        let cases: [FixtureCase]
    }

    private struct FixtureCase: Decodable {
        let id: String
        let category: String?
        let track: FixtureTrack
        let candidates: [FixtureCandidate]
    }

    private struct FixtureTrack: Decodable {
        let title: String
        let artist: String
        let album: String?
        let duration: Double
        let platform: String?
        let isMusicVideo: Bool?
        let nativeId: String?
        let isrc: String?
    }

    private struct FixtureCandidate: Decodable {
        let provider: String
        let platform: String
        let id: String?
        let title: String
        let artist: String
        let album: String?
        let duration: Double
        let evidence: String?
        let liveIdentityVerified: Bool?
        let isrc: String?
        let lines: [FixtureLine]
        let offset: Double?
        let rawBackwardStarts: Bool?
    }

    private struct FixtureLine: Decodable {
        let start: Double
        let end: Double?
        let text: String
        let translation: String?
    }

    private struct Output: Encodable {
        let platform: String
        let results: [CaseResult]
    }

    private struct CaseResult: Encodable {
        let id: String
        let candidateScores: [String: Int]
        let winnerProvider: String?
        let winnerId: String?
        let reason: String
        let rejected: [String: String]
        let lineCount: Int
        let firstLineTime: Double?
        let lastLineTime: Double?
    }

    private enum FixtureError: Error, LocalizedError {
        case unknownEvidence(String)

        var errorDescription: String? {
            switch self {
            case .unknownEvidence(let value):
                return "Unknown candidate evidence: \(value)"
            }
        }
    }

    static func main() throws {
        let fixturePath = CommandLine.arguments.count > 1
            ? CommandLine.arguments[1]
            : "scripts/fixtures/cross_platform_differential_cases.json"

        let data = try Data(contentsOf: URL(fileURLWithPath: fixturePath))
        let fixture = try JSONDecoder().decode(Fixture.self, from: data)
        let results = try fixture.cases.map { try run($0) }

        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .sortedKeys]

        let output = Output(platform: "macOS_Swift", results: results)
        let encoded = try encoder.encode(output)
        FileHandle.standardOutput.write(encoded)
        FileHandle.standardOutput.write(Data("\n".utf8))
    }

    private static func run(_ fixtureCase: FixtureCase) throws -> CaseResult {
        let t = fixtureCase.track
        let track = SpotifyTrack(
            name: t.title,
            artist: t.artist,
            album: t.album ?? "",
            duration: t.duration,
            nativeTrackID: t.nativeId,
            relaxedDurationMatching: t.isMusicVideo ?? false
        )

        let context = LyricsSelectionContext(
            track: track,
            playerSource: t.platform,
            nativeTrackID: t.nativeId,
            isrc: t.isrc
        )

        var candidateScores: [String: Int] = [:]
        var builtCandidates: [LyricsCandidate] = []
        builtCandidates.reserveCapacity(fixtureCase.candidates.count)

        for c in fixtureCase.candidates {
            let lines = c.lines.map { line in
                LyricLine(
                    time: line.start,
                    text: line.text,
                    translation: line.translation,
                    endTime: line.end
                )
            }

            let document = TimedLyricDocument(
                lines: lines,
                metadata: LyricsMetadata(
                    provider: c.provider,
                    platformTrackID: c.id,
                    isrc: c.isrc,
                    lyricOffset: c.offset ?? 0
                ),
                hasBackwardStarts: c.rawBackwardStarts ?? false
            )

            let score = TrackMatcher.score(
                track,
                candidate: TrackMatcher.Candidate(
                    title: c.title,
                    artists: [c.artist],
                    durationMs: Int((c.duration * 1000.0).rounded())
                )
            )
            candidateScores[c.provider] = score

            let evidence: LyricsCandidate.Evidence
            switch c.evidence ?? "timed_lyrics" {
            case "timed_lyrics":
                evidence = .timedLyrics
            case "instrumental":
                evidence = .instrumental
            case "user_contribution":
                evidence = .userContribution
            default:
                throw FixtureError.unknownEvidence(c.evidence ?? "")
            }

            builtCandidates.append(
                LyricsCandidate(
                    document: document,
                    provider: c.provider,
                    sourcePlatform: c.platform,
                    sourceTrackID: c.id,
                    sourceTitle: c.title,
                    sourceArtist: c.artist,
                    sourceAlbum: c.album,
                    sourceDuration: c.duration,
                    sourceISRC: c.isrc,
                    matcherScore: score,
                    liveIdentityVerified: c.liveIdentityVerified ?? false,
                    evidence: evidence
                )
            )
        }

        let decision = LyricsSelection.select(builtCandidates, context: context)
        let lines = decision.winner?.document.normalizedLines ?? []

        return CaseResult(
            id: fixtureCase.id,
            candidateScores: candidateScores,
            winnerProvider: decision.winner?.provider,
            winnerId: decision.winner?.sourceTrackID,
            reason: decision.winner != nil ? "selected" : decision.reason,
            rejected: decision.rejected,
            lineCount: lines.count,
            firstLineTime: lines.first?.time,
            lastLineTime: lines.last?.time
        )
    }
}
