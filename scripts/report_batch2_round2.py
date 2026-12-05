#!/usr/bin/env python3
"""Compare the two frozen corpora by original recording and player profile."""
import json
import re
from collections import Counter
from pathlib import Path

from report_batch1_3600 import rows, row_key, unclassified_evidence

ROOT = Path(__file__).resolve().parents[1]
WORK = ROOT / ".build/batch2-round2"
BEFORE = {
    1: ROOT / ".build/batch1-round3/comparison.jsonl",
    2: ROOT / ".build/lyrics-batch2/replay.jsonl",
}
TARGETS = {
    "canonical_hit_with_changed_query",
    "search_candidates_no_pass",
    "passed_matcher_no_timeline",
    "ambiguous_gap",
}
SCORED = {"standard", "domestic", "soda", "youtube", "local_file"}


def observed(row):
    missing = sorted({p["name"] for p in row["providers"] if p["status"] == "missing_snapshot"
                      or any(r.get("error") == "missing_snapshot" for r in p["requests"])})
    target = unclassified_evidence(row) if row.get("root") == "unclassified" else row["reason"]
    return dict(outcome=row["outcome"], target=target, missing=missing,
                normalized=row.get("normalized"),
                provider=(row.get("winner") or {}).get("provider"),
                flags=(row.get("quality") or {}).get("flags", []))


def receipt(batch):
    log = WORK / f"replay-{batch}.log"
    line = log.read_text().splitlines()[-1]
    match = re.fullmatch(r"Snapshot HTTP network=(\d+) disk=(\d+) joins=(\d+) missing=(\d+) .*", line)
    if match is None or int(match[1]) != 0:
        raise ValueError(f"Zero-network replay not verified in {log}")
    return dict(zip(("network", "disk", "joins", "missing"), map(int, match.groups())))


def paired(batch):
    prior = {}
    for _, row in rows(BEFORE[batch]):
        if batch == 1:
            # Round 3's accepted per-key decision is retained in the comparison archive.
            archived = row["after"]
            previous = dict(outcome=archived["outcome"], target=archived["reason"], missing=[],
                            normalized=archived.get("normalized"), flags=[],
                            provider=(archived.get("winner") or {}).get("provider"))
        else:
            previous = observed(row)
        key = row_key(row)
        if key in prior:
            raise ValueError(f"Duplicate baseline row {key}")
        prior[key] = row["canonical"], row["input"], previous
    after = WORK / f"batch-{batch}.jsonl"
    for _, row in rows(after):
        key = row_key(row)
        canonical, raw_input, previous = prior.pop(key)
        if (canonical, raw_input) != (row["canonical"], row["input"]):
            raise ValueError(f"Frozen input changed at {key}")
        if key[1] not in SCORED | {"canonical"}:
            raise ValueError(f"Unexpected profile at {key}")
        yield key, canonical, previous, observed(row)
    if prior:
        raise ValueError(f"Missing {len(prior)} baseline rows")


def compare(batch):
    result = dict(before=Counter(), after=Counter(), targets=Counter(), guard_transitions=Counter(),
                  profiles={profile: Counter() for profile in sorted(SCORED)},
                  lost=[], missing_rows=0, changed_inputs=0, guards=0, vocals=0, controls=0, transport=receipt(batch))
    for key, canonical, before, after in paired(batch):
        if key[1] == "canonical":
            result["controls"] += 1
            continue
        result["missing_rows"] += bool(after["missing"])
        result["changed_inputs"] += before["normalized"] != after["normalized"]
        if canonical["bucket"] == "guard":
            result["guards"] += 1
            result["guard_transitions"][(before["outcome"], after["outcome"])] += 1
        else:
            result["vocals"] += 1
            result["profiles"][key[1]]["before"] += before["outcome"] == "hit"
            result["profiles"][key[1]]["after"] += after["outcome"] == "hit"
        for phase, row in (("before", before), ("after", after)):
            result[phase][row["outcome"]] += 1
            result[phase]["timing_alert_hits"] += row["outcome"] == "hit" and "timeline_order_or_overlap" in row["flags"]
        if before["outcome"] == "hit" and after["outcome"] != "hit":
            result["lost"].append(dict(id=key[0], profile=key[1], title=canonical["title"], before=before, after=after))
        if before["outcome"] != "hit" and after["outcome"] == "hit":
            result["after"]["gained"] += 1
            if before["target"] in TARGETS:
                result["targets"][before["target"]] += 1
    expected = (3600, 17000, 1000) if batch == 1 else (4000, 18000, 2000)
    if (result["controls"], result["vocals"], result["guards"]) != expected:
        raise ValueError(f"Batch {batch} has invalid recording/profile coverage")
    result["guard_transitions"] = {f"{a} → {b}": n for (a, b), n in result["guard_transitions"].items()}
    return result


def main():
    b1, b2 = compare(1), compare(2)
    (WORK / "comparison.json").write_text(json.dumps({"batch1": b1, "batch2": b2}, ensure_ascii=False, indent=2) + "\n")
    for label, r in (("Batch 1", b1), ("Batch 2", b2)):
        print(label, r["transport"], "hits", r["before"]["hit"], "→", r["after"]["hit"],
              "gained", r["after"]["gained"], "lost", len(r["lost"]), "guards", r["guard_transitions"],
              "alerts", r["before"]["timing_alert_hits"], "→", r["after"]["timing_alert_hits"],
              "targets", dict(r["targets"]), "missing_rows", r["missing_rows"])


if __name__ == "__main__":
    main()
