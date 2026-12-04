#!/usr/bin/env python3
"""Compare Batch 1 Round 3 decisions against the frozen full-catalog replay."""
import argparse
import hashlib
import json
import re
from collections import Counter, defaultdict
from pathlib import Path

from report_4000_benchmark import ACTIVE_SOURCES, ROOTS, clean_cell, full_evidence, tsv
from report_batch1_3600 import LANGUAGES, row_key, rows
from run_batch1_3600 import CATALOG, ROOT, VARIANTS

PROFILES = ("standard", "domestic", "soda", "youtube", "local_file")
SELECTION_TARGETS = ("content_ambiguity", "qualified_candidate_lost_to_duration_over")
GUARD_ISSUES = ("guard_false_match", "guard_unresolved")
GUARD_KINDS = ("live", "backing", "instrumental", "piano")


def fixture_keys(summary):
    for path in (CATALOG, VARIANTS):
        sha = hashlib.sha256(path.read_bytes()).hexdigest()
        if sha != summary["transport"]["fixture_sha256"][path.name]:
            raise ValueError(f"Frozen fixture changed: {path}")
    catalog = tsv(CATALOG)
    controls = {(row["id"], "canonical") for row in catalog}
    variants = tsv(VARIANTS)
    expected = {(row["id"], profile) for row in catalog for profile in PROFILES}
    if len(catalog) != 3600 or len(controls) != 3600 or len(variants) != 18000 or expected != {
        (row["id"], row["profile"]) for row in variants
    }:
        raise ValueError("Expected exactly 3,600 controls and the frozen 18,000 variant rows")
    return controls | expected


def replay_receipt(path):
    for line in reversed(path.read_text(encoding="utf-8").splitlines()):
        if line.startswith("Snapshot HTTP "):
            values = dict(re.findall(r"\b(network|missing)=(\d+)\b", line))
            if values == {"network": "0", "missing": "0"}:
                return line
            break
    raise ValueError(f"Expected a final zero-network, zero-missing replay receipt in {path}")


def read_replay(path, expected):
    result = {}
    for raw, row in rows(path):
        key = row_key(row)
        if key not in expected or key in result:
            raise ValueError(f"Unexpected or duplicate recording/profile key {key} in {path}")
        providers = row["providers"]
        if providers and sorted(provider["name"] for provider in providers) != sorted(ACTIVE_SOURCES):
            raise ValueError(f"Expected the five active sources for {key} in {path}")
        result[key] = {
            "canonical": row["canonical"],
            "input": row["input"],
            "player": row["player"],
            "normalized": row.get("normalized"),
            "outcome": row["outcome"],
            "root": row.get("root"),
            "reason": row["reason"],
            "winner": row.get("winner"),
            "selection_rejections": row["selectionRejections"],
            "source_statuses": {provider["name"]: provider["status"] for provider in providers},
            "five_sources_complete": full_evidence(row, ACTIVE_SOURCES),
            "sha256": hashlib.sha256(raw).hexdigest(),
        }
    if result.keys() != expected:
        missing = sorted(expected - result.keys())
        raise ValueError(f"Missing {len(missing)} frozen recording/profile keys in {path}: {missing[:5]}")
    return result


def compare(before, after):
    for (identifier, profile), old in sorted(before.items()):
        new = after[(identifier, profile)]
        for field in ("canonical", "input", "player"):
            if old[field] != new[field]:
                raise ValueError(f"Frozen {field} differs for {identifier}/{profile}")
        yield {
            "id": identifier,
            "profile": profile,
            "canonical": old["canonical"],
            "input": old["input"],
            "player": old["player"],
            "before": {key: value for key, value in old.items() if key not in ("canonical", "input", "player")},
            "after": {key: value for key, value in new.items() if key not in ("canonical", "input", "player")},
        }


def transitions(pool, positive):
    return Counter((row["before"]["outcome"] == positive, row["after"]["outcome"] == positive) for row in pool)


def rate_cell(count, total):
    return f"{count:,}/{total:,}（{count / total:.2%}）"


def hit_row(label, pool):
    changes = transitions(pool, "hit")
    before = changes[True, True] + changes[True, False]
    after = changes[True, True] + changes[False, True]
    pp = 100 * (after - before) / len(pool)
    return (f"| {label} | {rate_cell(before, len(pool))} | {rate_cell(after, len(pool))} | "
            f"{pp:+.2f} | {changes[False, True]} | {changes[True, False]} |")


def guard_row(label, pool):
    old, new = (Counter(row[phase]["outcome"] for row in pool) for phase in ("before", "after"))
    false, unresolved, live = "guard_false_match", "guard_unresolved", "guard_live_hit"
    return (f"| {label} | {len(pool)} | {old[false]} → {new[false]} | "
            f"{old[unresolved]} → {new[unresolved]} | {old[live]} → {new[live]} |")


def is_guard(row):
    return row["canonical"]["bucket"] == "guard"


def guard_kind(row):
    return row["canonical"]["metadataSource"].rsplit(":", 1)[-1]


def explain_guard(phase):
    result = f"{phase['outcome']} · {phase['reason']}"
    if winner := phase["winner"]:
        result += (f" · {winner['provider']} {winner['title']} / {winner['artist']}"
                   f" · {winner.get('duration', '—')}s · {winner['identity']}")
    if rejections := phase["selection_rejections"]:
        result += " · " + ", ".join(f"{key}={value}" for key, value in sorted(rejections.items()))
    if phase["outcome"] == "guard_unresolved":
        statuses = phase["source_statuses"]
        result += " · " + ", ".join(f"{name}={status}" for name, status in sorted(statuses.items()))
    return clean_cell(result)


def guard_case(row):
    recording = row["canonical"]
    raw = row["input"]
    title = clean_cell(f"{raw['title']} / {raw['artist']} · 曲库 {recording['duration']:g}s")
    return (f"| {row['id']} | {title} | {guard_kind(row)} | {row['profile']} | "
            f"{explain_guard(row['before'])} | {explain_guard(row['after'])} |")


def guard_changes(lines, guards):
    prior_false = [row for row in guards if row["before"]["outcome"] == "guard_false_match"]
    prior_unresolved = [row for row in guards if row["before"]["outcome"] == "guard_unresolved"]
    residual = [row for row in guards if row["after"]["outcome"] in GUARD_ISSUES]
    affected = defaultdict(list)
    for row in prior_false:
        affected[row["id"]].append(row)
    lines += ["", "## 基线误配录音的处理结果", "",
              "| 录音 | 曲目 / 歌手 | 类型 | 基线误配原型 | 原误配行的 After | 全部五原型 After 误配 |",
              "|---|---|---|---|---|---:|"]
    for identifier, cases in sorted(affected.items()):
        recording = cases[0]["canonical"]
        outcomes = Counter(row["after"]["outcome"] for row in cases)
        false_after = sum(row["id"] == identifier and row["after"]["outcome"] == "guard_false_match" for row in guards)
        profiles = "、".join(row["profile"] for row in cases)
        title = clean_cell(f"{recording['title']} / {recording['artist']}")
        status = "、".join(f"{key} {n}" for key, n in sorted(outcomes.items()))
        lines.append(f"| {identifier} | {title} | {guard_kind(cases[0])} | {profiles} | {status} | {false_after} |")

    header = ["", "| 录音 | 原型输入及曲库时长 | 类型 | 原型 | Before | After |",
              "|---|---|---|---|---|---|"]
    lines += ["", f"### 基线 {len(prior_false)} 组误配逐条复算"]
    lines += header
    lines.extend(guard_case(row) for row in prior_false)

    counts = Counter(row["after"]["outcome"] for row in prior_unresolved)
    after = "、".join(f"{key} {count}" for key, count in sorted(counts.items()))
    lines += ["", f"### 基线 {len(prior_unresolved)} 组待判定逐条复算", "", f"After 结果为 {after}。"]
    lines += header
    lines.extend(guard_case(row) for row in prior_unresolved)

    lines += ["", "### After 守卫残余案例", ""]
    if residual:
        lines.append("逐条列出 After 的误配和待判定，含新出现的案例。")
        lines += header
        lines.extend(guard_case(row) for row in residual)
    else:
        lines.append("1,000 组守卫均已判定，误配为 0。")


def root_changes(lines, vocals):
    old, new = (Counter(row[phase]["root"] for row in vocals if row[phase]["outcome"] != "hit")
                for phase in ("before", "after"))
    lines += ["", "## 人声失败根因", "",
              "| 根因 | Before | After | 增减 |", "|---|---:|---:|---:|"]
    known_roots = tuple(root for root in ROOTS if root != "guard_false_match")
    extra_roots = sorted((old.keys() | new.keys()) - set(known_roots), key=lambda root: root or "")
    for root in (*known_roots, *extra_roots):
        lines.append(f"| {root or '无根因标签'} | {old[root]} | {new[root]} | {new[root] - old[root]:+d} |")

    lines += ["", "### 两项选择层原因", "",
              "同一原型行按曲库录音 ID 配对。改判为其他失败的行仍计入人声失败。",
              "", "| 原因 | Before | After | 原病例恢复命中 | 原病例保留原因 | 原病例改判其他失败 | 新进该原因 |",
              "|---|---:|---:|---:|---:|---:|---:|"]
    for reason in SELECTION_TARGETS:
        old_keys, new_keys = ({(row["id"], row["profile"]) for row in vocals
                               if row[phase]["root"] == "selection_reject" and row[phase]["reason"] == reason}
                              for phase in ("before", "after"))
        recovered = sum((row["id"], row["profile"]) in old_keys and row["after"]["outcome"] == "hit"
                        for row in vocals)
        stable = len(old_keys & new_keys)
        rerouted = len(old_keys) - recovered - stable
        lines.append(f"| {reason} | {len(old_keys)} | {len(new_keys)} | {recovered} | {stable} | "
                     f"{rerouted} | {len(new_keys - old_keys)} |")


def gates(lines, vocals, guards):
    hits = sum(row["after"]["outcome"] == "hit" for row in vocals)
    standard = [row for row in vocals if row["profile"] == "standard"]
    standard_hits = sum(row["after"]["outcome"] == "hit" for row in standard)
    guard_errors = Counter(guard_kind(row) for row in guards if row["after"]["outcome"] == "guard_false_match")
    checks = [
        ("守卫误配 ≤ 2/1,000", rate_cell(guard_errors.total(), len(guards)), guard_errors.total() <= 2),
        ("伴奏守卫误配为 0", str(guard_errors["backing"]), guard_errors["backing"] == 0),
        ("纯音乐守卫误配为 0", str(guard_errors["instrumental"]), guard_errors["instrumental"] == 0),
        ("全量人声命中 ≥ 90.6%", rate_cell(hits, len(vocals)), hits * 1000 >= len(vocals) * 906),
        ("标准流媒体人声命中 ≥ 95%", rate_cell(standard_hits, len(standard)), standard_hits * 100 >= len(standard) * 95),
    ]
    lines += ["", "## 验收门槛", "", "| 门槛 | After | 判定 |", "|---|---:|---|",
              "| 同一曲库与五种原型，含原始元数据控制 | 21,600 组配对 | 通过 |",
              "| 回放联网与缺包均为 0 | 0 / 0 | 通过 |"]
    for label, observed, passed in checks:
        lines.append(f"| {label} | {observed} | {'通过' if passed else '未通过'} |")
    before_hits = sum(row["before"]["outcome"] == "hit" for row in vocals)
    piano = guard_errors["piano"]
    lines += ["", f"钢琴守卫零误配目标{'达到' if piano == 0 else '未达到'}，实测 {piano} 组。"
              f"全量基线命中为 {before_hits:,}，After 增减 {hits - before_hits:+,} 组。",
              "11 语种的回归情况由评审结合各语种的配对转归与百分点核对。"]


def render(paired, before_receipt, after_receipt, baseline, evidence, comparison):
    main = [row for row in paired if row["profile"] != "canonical"]
    controls = [row for row in paired if row["profile"] == "canonical"]
    vocals = [row for row in main if not is_guard(row)]
    guards = [row for row in main if is_guard(row)]
    previous = baseline["results"]["total"]
    before_hits = sum(row["before"]["outcome"] == "hit" for row in vocals)
    before_guards = Counter(row["before"]["outcome"] for row in guards)
    if (len(main), len(vocals), len(guards), before_hits, before_guards["guard_false_match"],
            before_guards["guard_unresolved"]) != (
            previous["evaluations"], previous["vocals"], previous["guards"], previous["hits"],
            previous["guard_false_matches"], previous["unresolved_guards"]):
        raise ValueError("Before replay totals do not match the published Batch 1 audit")
    if {row["canonical"]["language"] for row in vocals} != set(LANGUAGES):
        raise ValueError("Comparison missed one or more frozen languages")
    if {guard_kind(row) for row in guards} != set(GUARD_KINDS):
        raise ValueError("Comparison missed one or more frozen guard kinds")

    lines = ["# NotchMuse Batch 1 Round 3 全量回放", "",
             "Before 使用 `82a739c` 的 [Batch 1 已归档基线](batch1_3600_audit_report.md)。After 在同一批冻结 HTTP 响应上运行 Round 3。",
             "两次共用 3,600 首录音、五种原型与 3,600 条原始元数据控制。21,600 组曲库身份、播放器输入与原型键逐行匹配。",
             "原型命中要求带时轴歌词及相容录音元数据。正文与时间轴准确性需要试听。",
             "", f"Before · `{before_receipt}`", "", f"After · `{after_receipt}`",
             "", f"逐行对照保存在 `{comparison}`。每行含两次回放的判定、候选来源状态和原始 JSONL 行 SHA-256。",
             "原始元数据控制参与完整性核验，单独列在表末。"]
    gates(lines, vocals, guards)

    hit_header = ["", "| 分层 | Before | After | Δ pp | 未命中 → 命中 | 命中 → 未命中 |",
                  "|---|---:|---:|---:|---:|---:|"]
    lines += ["", "## 总体与五种原型"] + hit_header
    lines.append(hit_row("全量原型", vocals))
    for profile in PROFILES:
        lines.append(hit_row(profile, [row for row in vocals if row["profile"] == profile]))
    lines.append(hit_row("canonical 人声对照", [row for row in controls if not is_guard(row)]))
    lines += ["", "## 11 语种人声命中"] + hit_header
    for language in LANGUAGES:
        lines.append(hit_row(language, [row for row in vocals if row["canonical"]["language"] == language]))

    lines += ["", "## 1,000 组正式守卫与对照", "",
              "纯音乐、伴奏和钢琴显示带时轴歌词即计为误配。Live 需要相容现场录音。",
              "待判定表示冻结来源证据不完整。",
              "", "| 守卫分层 | 组数 | 误配 Before → After | 待判定 Before → After | Live 正配 Before → After |",
              "|---|---:|---:|---:|---:|", guard_row("全量原型", guards)]
    for kind in GUARD_KINDS:
        lines.append(guard_row(kind, [row for row in guards if guard_kind(row) == kind]))
    for profile in PROFILES:
        lines.append(guard_row(profile, [row for row in guards if row["profile"] == profile]))
    lines.append(guard_row("canonical 守卫对照", [row for row in controls if is_guard(row)]))
    after_guards = Counter(row["after"]["outcome"] for row in guards)
    before_evaluable = len(guards) - before_guards["guard_unresolved"]
    after_evaluable = len(guards) - after_guards["guard_unresolved"]
    live_changes = transitions(guards, "guard_live_hit")
    lines += ["", f"可判定守卫误配率 Before 为 {rate_cell(before_guards['guard_false_match'], before_evaluable)}，"
              f"After 为 {rate_cell(after_guards['guard_false_match'], after_evaluable)}。",
              f"Live 正配保留 {live_changes[True, True]} 组，新增 {live_changes[False, True]} 组，失去 {live_changes[True, False]} 组。"]

    root_changes(lines, vocals)
    guard_changes(lines, guards)
    if evidence:
        lines += ["", evidence.strip()]
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--before", type=Path, default=ROOT / ".build/batch1-3600/replay.jsonl")
    parser.add_argument("--after", type=Path, default=ROOT / ".build/batch1-round3/replay.jsonl")
    parser.add_argument("--output", type=Path, default=ROOT / "docs/benchmarks/batch1_round3_final_report.md")
    parser.add_argument("--comparison", type=Path, default=ROOT / ".build/batch1-round3/comparison.jsonl")
    parser.add_argument("--evidence", type=Path, help="Append Markdown covering forensic findings and local verification")
    args = parser.parse_args()
    try:
        baseline = json.loads((ROOT / "docs/benchmarks/batch1_3600_summary.json").read_text(encoding="utf-8"))
        expected = fixture_keys(baseline)
        before_receipt = replay_receipt(args.before.with_suffix(".log"))
        after_receipt = replay_receipt(args.after.with_suffix(".log"))
        before = read_replay(args.before, expected)
        after = read_replay(args.after, expected)
        paired = list(compare(before, after))
        comparison_path = args.comparison.resolve()
        comparison_path = comparison_path.relative_to(ROOT) if comparison_path.is_relative_to(ROOT) else comparison_path
        evidence = args.evidence.read_text(encoding="utf-8") if args.evidence else None
        report = render(paired, before_receipt, after_receipt, baseline, evidence, comparison_path)
        args.comparison.parent.mkdir(parents=True, exist_ok=True)
        with args.comparison.open("w", encoding="utf-8") as handle:
            for row in paired:
                handle.write(json.dumps(row, ensure_ascii=False, sort_keys=True) + "\n")
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(report, encoding="utf-8")
    except (OSError, ValueError) as error:
        parser.error(str(error))
    print(f"Compared {len(paired):,} replay rows. Wrote {args.comparison} and {args.output}.")


if __name__ == "__main__":
    main()
