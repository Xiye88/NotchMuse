#!/bin/zsh
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
exec "$ROOT/scripts/run_7platform_benchmark.sh" --precision-vectors "$ROOT/scripts/fixtures/matcher_regression_vectors.json"
