#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
BUILD=$(mktemp -d /tmp/notchmuse-manual.XXXXXX)
trap 'rm -rf "$BUILD"' EXIT
SRC=MenuBarLyrics/Sources/MenuBarLyrics
L="$SRC/Lyrics"
swiftc -emit-library -emit-module -module-name LyricsCore MenuBarLyrics/Sources/LyricsCore/*.swift \
    -o "$BUILD/libLyricsCore.dylib" -emit-module-path "$BUILD/LyricsCore.swiftmodule"
swiftc -parse-as-library -swift-version 6 -module-cache-path "$BUILD/modules" -I "$BUILD" -L "$BUILD" -lLyricsCore -Xlinker -rpath -Xlinker "$BUILD" \
    MenuBarLyrics/Tests/ManualLyricsTests.swift "$SRC/Players/SpotifyReader.swift" "$L/"*LyricsSource.swift \
    "$L/ManualLyricsStore.swift" "$L/LyricsCorrectionSync.swift" "$L/LyricsHTTP.swift" "$L/TrackMatcher.swift" "$L/LyricsCandidate.swift" \
    "$L/LyricsSelection.swift" "$L/LyricsClient.swift" "$L/LyricsBackendShadow.swift" "$L/SpotifyIdentityResolver.swift" \
    -o "$BUILD/tests"
"$BUILD/tests" "$@"
