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
from urllib.parse import urlparse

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
            requested = receipt.get("requested", {}).get("url", "")
            host = requested.get("relative", "") if isinstance(requested, dict) else requested
            yield entry.name, receipt.get("status"), urlparse(host).hostname


def quota_error(status, strict, host=None, *, slow_lrcmux=False):
    if slow_lrcmux and status == 503 and host == "api.lrcmux.dev":
        return False
    if status == 429:
        return True
    return strict and status is not None and 500 <= status <= 599


def run(benchmark, cache, manifest, output, log, mode, since, seen, *,
        profiles=VARIANTS, quality=False, strict_transport=False, slow_lrcmux=False):
    with log.open("a", encoding="utf-8") as handle:
        args = [str(benchmark), "--round1", "--mode", mode,
                "--catalog", str(manifest), "--profiles", str(profiles),
                "--http-cache", str(cache), "--rows", str(output),
                "--source-scope", "active-five", "--interval", "0.85",
                "--concurrency", "2", "--workers", "12"]
        if quality:
            args.extend(["--quality", "yes"])
        if mode == "capture" and slow_lrcmux:
            args.extend(["--slow-lrcmux", "yes"])
        if mode == "capture" and not strict_transport:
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
                        rejects = [(name, status, host) for name, status, host in new_attempts(cache, since, seen)
                                   if quota_error(status, strict_transport, host, slow_lrcmux=slow_lrcmux)]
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
        rejects = [(name, status, host) for name, status, host in new_attempts(cache, since, seen)
                   if quota_error(status, strict_transport, host, slow_lrcmux=slow_lrcmux)]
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


def execute(benchmark, cache, work, *, catalog_file=CATALOG, profiles=VARIANTS,
            total=3600, shard_size=600, quality=False, strict_transport=False,
            slow_lrcmux=False, upgrade_transport=False):
    header, *lines = catalog_file.read_bytes().rstrip(b"\n").split(b"\n")
    catalog = {line.split(b"\t", 1)[0].decode(): line for line in lines}
    if len(lines) != total or len(catalog) != total:
        raise ValueError(f"Expected {total:,} distinct recordings in {catalog_file}")
    fixtures = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in (catalog_file, profiles)}
    identity = {**fixtures, "benchmark": hashlib.sha256(benchmark.read_bytes()).hexdigest()}
    record = work / "manifest.json"
    if record.exists():
        manifest = json.loads(record.read_text())
        if manifest["sha256"] != identity:
            previous = manifest["sha256"]
            if not upgrade_transport or any(previous.get(name) != digest for name, digest in fixtures.items()):
                raise RuntimeError("Benchmark or fixtures changed since the first shard")
            manifest.setdefault("previous_transport_binaries", []).append(previous["benchmark"])
            manifest["sha256"] = identity
            pending_manifest = record.with_suffix(".next")
            pending_manifest.write_text(json.dumps(manifest, indent=2) + "\n")
            pending_manifest.replace(record)
    else:
        manifest = {"sha256": identity, "started_ns": time.time_ns()}
        record.write_text(json.dumps(manifest, indent=2) + "\n")
    since, seen = (0 if strict_transport else manifest["started_ns"]), set()
    (cache / "v2").mkdir(parents=True, exist_ok=True)
    # An operator may relaunch after reviewing the frozen HTTP receipt. Count
    # prior attempts in the final audit without treating them as a new incident.
    previous = list(new_attempts(cache, since, seen))
    if strict_transport and any(quota_error(status, True, host, slow_lrcmux=slow_lrcmux)
                                for _, status, host in previous):
        raise RuntimeError("A frozen HTTP 429/5xx receipt already failed the zero-error capture gate")
    if previous:
        print(f"Resuming with {len(previous)} previously frozen HTTP attempts", flush=True)
    shards = []
    identifiers = list(catalog)
    for index, start in enumerate(range(0, total, shard_size)):
        name = f"shard-{index + 1:02}"
        ids = identifiers[start:start + shard_size]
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
                run(benchmark, cache, pending, part, work / f"{name}.log", "capture", since, seen, profiles=profiles,
                    quality=quality, strict_transport=strict_transport, slow_lrcmux=slow_lrcmux)
                saved.update(read_rows(part))
            if saved.keys() != set(ids):
                raise RuntimeError(f"{name} lacks complete rows")
            atomic_rows(output, (saved[key].values() for key in ids))
        if read_rows(output).keys() != set(ids):
            raise RuntimeError(f"{name} has invalid recording/profile coverage")
        shards.append(output)
        print(f"{name} frozen: {min(start + shard_size, total)}/{total} recordings", flush=True)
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
        run(benchmark, cache, catalog_file, replay, work / "replay.log", "replay", since, seen,
            profiles=profiles, quality=quality, strict_transport=strict_transport)
    print("Full replay complete; run the report verifier to compare every record.", flush=True)


if __name__ == "__main__":
    main()
