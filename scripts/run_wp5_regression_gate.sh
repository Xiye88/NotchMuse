#!/bin/sh
# Deterministic local suites only. The precision wrapper exits after the shared vectors.
set -eu
cd "$(dirname "$0")/.."
summary=$(mktemp /tmp/notchmuse-wp5.XXXXXX)
trap 'rm -f "$summary"' EXIT
failed=0

run_gate() {
    label=$1
    shift
    printf '\n== %s ==\n' "$label"
    if "$@"; then
        result=PASS
    else
        result=FAIL
        failed=1
    fi
    printf '%-36s %s\n' "$label" "$result" >> "$summary"
}

run_gate 'WP1 timing and frames' scripts/test_lyrics_timing.sh
run_gate 'Bilingual lyrics' scripts/test_bilingual_lyrics.sh
run_gate 'WP3 manual lyrics' scripts/test_manual_lyrics.sh
run_gate 'WP4 Swift feedback loop' scripts/test_wp4_feedback_loop.sh
run_gate 'WP4 server and review CLI' python3 -m unittest scripts/vps/test_lyrics_corrections.py
run_gate 'Automatic selection' scripts/test_lyrics_selection.sh
run_gate 'Lyrics diagnostics' scripts/test_lyrics_diagnostics.sh
run_gate 'Shared precision vectors (Swift)' env PATH="/tmp/rg-shim:$PATH" scripts/test_lyrics_precision.sh

printf '\n%-36s %s\n' 'WP5 regression gate' 'Result'
cat "$summary"
exit "$failed"
