#!/bin/zsh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
REPORT="${1:-/tmp/notchmuse-7platform-report.txt}"
BUILD_DIR="$(mktemp -d "${TMPDIR:-/tmp}/notchmuse-benchmark.XXXXXX")"
trap 'rm -rf "$BUILD_DIR"' EXIT
BIN="$BUILD_DIR/notchmuse-benchmark-7platforms"
if [[ "${1:-}" == --* ]]; then
  args=("$@")
else
  args=("$ROOT/scripts/fixtures/benchmark_100_catalog.tsv" "$ROOT/scripts/fixtures/ytm_100.tsv" "$REPORT")
  if [ -n "${2:-}" ]; then args+=("$2"); fi
fi

# Swap the transport at compile time. The app sources and deadlines stay in use.
SOURCE="$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/LyricsHTTP.swift"
TRANSPORT='let result = try await URLSession.shared.data(for: request, delegate: timing)'
test "$(rg -Fc "$TRANSPORT" "$SOURCE")" = 1
sed "s/$TRANSPORT/let result = try await BenchmarkLyricsHTTP.shared.data(for: request, deadline: deadline)/" \
  "$SOURCE" > "$BUILD_DIR/LyricsHTTP.swift"

# Keep a single anonymous Soda device per run so identical searches share a key.
CLIENT="$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/LyricsClient.swift"
sed 's/SodaMusicLyricsSource()/SodaMusicLyricsSource(deviceID: "7382026773187073251", installID: "7392026773187073251")/g' \
  "$CLIENT" > "$BUILD_DIR/LyricsClient.swift"

# Instrument a build-directory copy so the benchmark can retain matcher evidence.
MATCHER="$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/TrackMatcher.swift"
python3 - "$MATCHER" "$BUILD_DIR/TrackMatcher.swift" <<'PYTHON'
from pathlib import Path
import sys

source = Path(sys.argv[1]).read_text()
signature = "    static func score(_ track: SpotifyTrack, candidate: Candidate) -> Int {"
anchor = "        let result = diagnostics(for: track, candidates: candidates)"
assert source.count(signature) == source.count(anchor) == 1
source = source.replace(signature, """
    static func score(_ track: SpotifyTrack, candidate: Candidate) -> Int {
        let value = untracedScore(track, candidate: candidate)
        if let trace = BenchmarkSnapshotHTTP.trace {
            let reason = value >= acceptanceThreshold ? "eligible" : rejectReason(track, candidate: candidate, score: value)
            trace.add(candidate, against: track, score: value, reason: reason)
        }
        return value
    }

    private static func untracedScore(_ track: SpotifyTrack, candidate: Candidate) -> Int {""")
source = source.replace(anchor, anchor + """
        if let trace = BenchmarkSnapshotHTTP.trace {
            for item in result.candidates {
                let reason = item.score >= acceptanceThreshold && result.rejectReason == "ambiguous_gap"
                    ? "ambiguous_gap" : item.rejectReason
                trace.add(candidates[item.index], against: track, score: item.score, reason: reason)
            }
        }
""")
Path(sys.argv[2]).write_text(source)
PYTHON

# QQ and Kugou wrap their entire provider operation in a playback timer.
# Bypass only that timer when tracing a paced snapshot.
for NAME in QQMusicLyricsSource KugouLyricsSource; do
  SOURCE="$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/$NAME.swift"
  SIGNATURE='    func candidate(for track: SpotifyTrack) async throws -> LyricsCandidate? {'
  test "$(rg -Fc "$SIGNATURE" "$SOURCE")" = 1
  awk -v signature="$SIGNATURE" '{
    if (inCandidate && sub(/^        try await withThrowingTaskGroup/, "        return try await withThrowingTaskGroup")) inCandidate = 0
    print
    if ($0 == signature) {
      inCandidate = 1
      print "        if BenchmarkSnapshotHTTP.trace != nil { return try await fetchCandidate(for: track) }"
    }
  }' "$SOURCE" > "$BUILD_DIR/$NAME.swift"
done

swift build --disable-sandbox --package-path "$ROOT/MenuBarLyrics" >/dev/null

optimization=-O
if [[ "${args[1]}" == --round1 ]]; then optimization=-Onone; fi
swiftc -parse-as-library "$optimization" -swift-version 5 \
  -I "$ROOT/MenuBarLyrics/.build/debug/Modules" \
  "$ROOT/MenuBarLyrics/.build/debug/LyricsCore.build/LyricClock.swift.o" \
  "$ROOT/MenuBarLyrics/.build/debug/LyricsCore.build/LyricParser.swift.o" \
  "$ROOT/scripts/benchmark_7platforms.swift" \
  "$ROOT/scripts/benchmark_4000.swift" \
  "$ROOT/scripts/benchmark_snapshot_http.swift" \
  "$ROOT/scripts/benchmark_lyrics_http.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Support/DebugLog.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/AppLocalization.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Players/SpotifyReader.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Players/AppleMusicAdapter.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Players/NetEaseEventConverger.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Players/NetEaseMusicAdapter.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Players/MusicPlayerAdapter.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Players/MediaRemoteBridge.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Players/MediaRemotePlayerAdapter.swift" \
  "$BUILD_DIR/TrackMatcher.swift" \
  "$BUILD_DIR/LyricsHTTP.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/LyricsCandidate.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/LyricsSelection.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/LyricsBackendShadow.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/SpotifyIdentityResolver.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/LRCLIBLyricsSource.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/NetEaseLyricsSource.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/LRCMuxLyricsSource.swift" \
  "$BUILD_DIR/QQMusicLyricsSource.swift" \
  "$BUILD_DIR/KugouLyricsSource.swift" \
  "$ROOT/MenuBarLyrics/Sources/MenuBarLyrics/Lyrics/SodaMusicLyricsSource.swift" \
  "$BUILD_DIR/LyricsClient.swift" \
  -o "$BIN"

"$BIN" "${args[@]}"
