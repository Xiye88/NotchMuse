#!/usr/bin/env python3
"""Capture the frozen 3,600-track catalog in six resumable shards, then replay it."""
import argparse
import fcntl
import hashlib
import json
import os
import plistlib
import re
import signal
import subprocess
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CATALOG = ROOT / "scripts/fixtures/benchmark_partial_catalog.tsv"
VARIANTS = ROOT / "scripts/fixtures/benchmark_profiles_partial.tsv"
PROFILES = {"canonical", "standard", "domestic", "soda", "youtube", "local_file"}


def read_rows(path):
    result = {}
    if not path.exists():
        return result
    with path.open("rb") as handle:
        for line in handle:
            if not line.endswith(b"\n"):
                break
            row = json.loads(line)
            identifier, profile = row["canonical"]["id"], row["profile"]
            batch = result.setdefault(identifier, {})
            if profile in batch:
                raise ValueError(f"Duplicate {identifier}/{profile} in {path.name}")
            batch[profile] = line
    return {key: rows for key, rows in result.items() if rows.keys() == PROFILES}


def atomic_rows(path, rows):
    pending = path.with_suffix(".next")
    with pending.open("wb") as handle:
        for batch in rows:
            handle.writelines(batch)
    pending.replace(path)


def new_attempts(cache, since, seen):
    with os.scandir(cache / "v2") as files:
        for entry in files:
            if (not entry.name.endswith(".attempt") or entry.name in seen or
                    entry.stat().st_mtime_ns < since):
                continue
            try:
                receipt = plistlib.loads(Path(entry.path).read_bytes())
            except (FileNotFoundError, OSError):
                continue
            seen.add(entry.name)
            yield entry.name, receipt.get("status")


def run(benchmark, cache, manifest, output, log, mode, since, seen):
    with log.open("a", encoding="utf-8") as handle:
        args = [str(benchmark), "--round1", "--mode", mode,
                "--catalog", str(manifest), "--profiles", str(VARIANTS),
                "--http-cache", str(cache), "--rows", str(output),
                "--source-scope", "active-five", "--interval", "0.85",
                "--concurrency", "2", "--workers", "12"]
        if mode == "capture":
            # Reuse successful snapshots and preserve prior attempts when retrying.
            # The Swift transport backs off on 5xx. A new 429 pauses the run.
            args.extend(["--retry-failures", "yes"])
        print(f"{mode} {manifest.name} → {output.name}", flush=True)
        handle.write(f"\n# {mode} {manifest.name}\n")
        handle.flush()
        with subprocess.Popen(args, stdout=handle, stderr=handle) as proc:
            try:
                while proc.poll() is None:
                    if mode == "capture":
                        rejects = [(name, status) for name, status in new_attempts(cache, since, seen)
                                   if status == 429]
                        if rejects:
                            raise RuntimeError(f"Paused at upstream HTTP response {rejects[0]}; progress retained")
                    try:
                        proc.wait(timeout=2)
                    except subprocess.TimeoutExpired:
                        continue
            except BaseException:
                if proc.poll() is None:
                    proc.send_signal(signal.SIGINT)
                raise
            if proc.returncode:
                raise RuntimeError(f"{mode} exited with status {proc.returncode}; see {log}")
    summaries = [line for line in log.read_text().splitlines() if line.startswith("Snapshot HTTP network=")]
    if not summaries or (mode == "replay" and not re.search(r"^Snapshot HTTP network=0 .* missing=0 ", summaries[-1])):
        raise RuntimeError(f"Missing or invalid transport summary in {log}")
    print(summaries[-1], flush=True)
    if mode == "capture":
        rejects = [(name, status) for name, status in new_attempts(cache, since, seen)
                   if status == 429]
        if rejects:
            raise RuntimeError(f"Paused before the next shard after upstream response {rejects[0]}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--benchmark", type=Path, required=True, help="Compiled Round 1 benchmark executable")
    parser.add_argument("--cache", type=Path, default=ROOT / ".build/lyrics-4000/http")
    parser.add_argument("--work", type=Path, default=ROOT / ".build/batch1-3600")
    args = parser.parse_args()
    benchmark, cache, work = (p.resolve() for p in (args.benchmark, args.cache, args.work))
    work.mkdir(parents=True, exist_ok=True)
    with (work / "capture.lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        execute(benchmark, cache, work)


def execute(benchmark, cache, work):
    header, *lines = CATALOG.read_bytes().rstrip(b"\n").split(b"\n")
    catalog = {line.split(b"\t", 1)[0].decode(): line for line in lines}
    if len(lines) != 3600 or len(catalog) != 3600:
        raise ValueError("Expected the original catalog of 3,600 distinct recordings")
    identity = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in (benchmark, CATALOG, VARIANTS)}
    record = work / "manifest.json"
    if record.exists():
        manifest = json.loads(record.read_text())
        if manifest["sha256"] != identity:
            raise RuntimeError("Benchmark or fixtures changed since the first shard")
    else:
        manifest = {"sha256": identity, "started_ns": time.time_ns()}
        record.write_text(json.dumps(manifest, indent=2) + "\n")
    since, seen = manifest["started_ns"], set()
    # An operator may relaunch after reviewing the frozen HTTP receipt. Count
    # prior attempts in the final audit without treating them as a new incident.
    previous = list(new_attempts(cache, since, seen))
    if previous:
        print(f"Resuming with {len(previous)} previously frozen HTTP attempts", flush=True)
    shards = []
    identifiers = list(catalog)
    for index in range(6):
        name = f"shard-{index + 1:02}"
        ids = identifiers[index * 600:(index + 1) * 600]
        output, part = work / f"{name}.jsonl", work / f"{name}-pending.jsonl"
        if not output.exists():
            saved = read_rows(work / f"{name}-checkpoint.jsonl")
            saved.update(read_rows(part))
            saved.update(read_rows(part.with_suffix(".jsonl.partial")))
            if not saved.keys() <= set(ids):
                raise ValueError(f"{name} checkpoint contains unexpected recording IDs")
            atomic_rows(work / f"{name}-checkpoint.jsonl", (saved[key].values() for key in ids if key in saved))
            missing = [key for key in ids if key not in saved]
            if missing:
                pending = work / f"{name}-input.tsv"
                pending.write_bytes(b"\n".join([header, *(catalog[key] for key in missing)]) + b"\n")
                # The prior interrupted output may overlap the saved checkpoint.
                # Its complete batches are now preserved, so the next run uses a fresh file.
                for stale in (part, part.with_suffix(".jsonl.partial")):
                    stale.unlink(missing_ok=True)
                run(benchmark, cache, pending, part, work / f"{name}.log", "capture", since, seen)
                saved.update(read_rows(part))
            if saved.keys() != set(ids):
                raise RuntimeError(f"{name} lacks complete rows")
            atomic_rows(output, (saved[key].values() for key in ids))
        if read_rows(output).keys() != set(ids):
            raise RuntimeError(f"{name} has invalid recording/profile coverage")
        shards.append(output)
        print(f"{name} frozen: {len(shards) * 600}/3600 recordings", flush=True)
    combined = work / "capture.jsonl"
    if not combined.exists():
        with combined.with_suffix(".next").open("wb") as handle:
            for shard in shards:
                with shard.open("rb") as src:
                    for line in src:
                        handle.write(line)
        combined.with_suffix(".next").replace(combined)
    replay = work / "replay.jsonl"
    if not replay.exists():
        run(benchmark, cache, CATALOG, replay, work / "replay.log", "replay", since, seen)
    print("Full replay complete; run the report verifier to compare every record.", flush=True)


if __name__ == "__main__":
    main()
