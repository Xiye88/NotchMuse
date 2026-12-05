#!/usr/bin/env python3
"""Capture five 800-recording shards into Batch 2, then replay entirely offline."""
import argparse
import fcntl
from pathlib import Path

from build_batch2_4000_fixtures import CATALOG, VARIANTS, WORK
from run_batch1_3600 import execute


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--benchmark", type=Path, default=WORK / "benchmark-lrcmux-persistent")
    parser.add_argument("--upgrade-transport", action="store_true",
                        help="Accept a transport-only rebuild when both frozen fixture hashes match")
    args = parser.parse_args()
    work = WORK.resolve()
    if work.name != "lyrics-batch2" or work.parent != WORK.parent.resolve():
        raise ValueError("Batch 2 data must use its own work directory")
    cache = work / "http"
    if cache.resolve() != cache or (cache / "v2").resolve() != cache / "v2":
        raise ValueError("The Batch 2 cache cannot reuse another directory")
    work.mkdir(parents=True, exist_ok=True)
    with (work / "capture.lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        execute(args.benchmark.resolve(), cache, work, catalog_file=CATALOG, profiles=VARIANTS,
                total=4000, shard_size=800, quality=True, strict_transport=True,
                slow_lrcmux=True, upgrade_transport=args.upgrade_transport)


if __name__ == "__main__":
    main()
