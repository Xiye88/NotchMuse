#!/usr/bin/env python3
"""Render evidence from a complete Batch 2 capture and zero-network replay."""
import argparse
import hashlib
import json
import plistlib
from collections import Counter, defaultdict
from urllib.parse import urlsplit

from build_batch2_4000_fixtures import BATCH1, CATALOG, GROUPS, VARIANTS, WORK, ROOT, batch1_keys, identities
from report_4000_benchmark import ACTIVE_SOURCES, clean_cell, describe_case, full_evidence, pct, ratio, summarize, tsv
from report_batch1_3600 import captured_digests, row_key, rows
from run_batch1_3600 import atomic_rows, read_rows, run

OUT = ROOT / "docs/benchmarks"
SPECIAL = ("medley", "dj", "cover", "slowed", "speed_edit")
QUALITY_FLAGS = ("too_short", "credits_or_instrumental_notice", "suspected_wrong_language",
                 "timeline_order_or_overlap", "timeline_tail_cluster")
PROFILE_NAMES = {"standard", "domestic", "soda", "youtube", "local_file"}
ACTIONS = {
    "dirty_metadata": "复查清洗与原始输入的配对差异",
    "matcher_reject": "复查版本、歌手、时长和候选歧义的匹配拒绝",
    "selection_reject": "复查候选的独立录音证据与时间轴",
    "quality": "人工抽听告警样本，核验有效唱词、语言与时轴",
    "source_miss": "用授权试用评估独立海外来源的增量",
}


def kind(row):
    return row["canonical"]["metadataSource"].rsplit(":", 1)[-1]


def bounded(row):
    for p in row["providers"]:
        p["ranked"] = p["ranked"][:5]
        for req in p["requests"]:
            if "searchCandidates" in req:
                req["searchCandidates"] = req["searchCandidates"][:5]
    return row


def transport():
    counts = Counter()
    incidents = []
    for receipt in (WORK / "http/v2").glob("*.attempt"):
        attempt = plistlib.loads(receipt.read_bytes())
        counts[str(attempt.get("status", "transport_error"))] += 1
        status = attempt.get("status")
        if status == 429 or status is not None and 500 <= status < 600:
            url = attempt["requested"]["url"]
            url = url["relative"] if isinstance(url, dict) else url
            try:
                detail = json.loads(attempt["body"]).get("detail", "")
            except (ValueError, AttributeError):
                detail = ""
            incidents.append(dict(phase="lyrics", host=urlsplit(url).hostname, status=status,
                                  detail=str(detail)[:250], receipt=receipt.name))
    for receipt in (WORK / "metadata").glob("*.attempt"):
        attempt = json.loads(receipt.read_bytes())
        status = attempt.get("status")
        counts["catalog_" + str(status if status is not None else "transport_error")] += 1
        if status == 429 or status is not None and 500 <= status < 600:
            incidents.append(dict(phase="catalog", host=urlsplit(attempt["url"]).hostname,
                                  status=status, receipt=receipt.name))
    quota = sum(n for label, n in counts.items()
                if (status := label.removeprefix("catalog_")).isdigit() and (int(status) == 429 or 500 <= int(status) < 600))
    catalog_quota = sum(n for label, n in counts.items()
                        if label.startswith("catalog_") and (status := label.removeprefix("catalog_")).isdigit()
                        and (int(status) == 429 or 500 <= int(status) < 600))
    return dict(statuses=counts, http_429_5xx=quota, metadata_http_429_5xx=catalog_quota,
                lyrics_http_429_5xx=quota-catalog_quota, incidents=sorted(incidents, key=lambda i: i["receipt"]))


def load_evidence(directory, *, partial):
    receipt = (directory / "replay.log").read_text().splitlines()[-1]
    if not receipt.startswith("Snapshot HTTP network=0 ") or " missing=0 " not in receipt:
        raise ValueError("Replay did not finish with zero network and zero missing snapshots")
    catalog = tsv(CATALOG)
    occupied = batch1_keys()
    subgroups = Counter()
    for track in catalog:
        keys = identities(track)
        if not occupied.isdisjoint(keys):
            raise ValueError(f"Duplicate recording in Batch 2: {track['id']}")
        occupied.update(keys)
        subgroups[(track["bucket"], track["language"], track["metadata_source"].rsplit(":", 1)[-1])] += 1
    if subgroups != Counter({(b, lang, s): n for b, lang, _, s, n, _ in GROUPS}):
        raise ValueError("Catalog quotas differ from the frozen design")
    expected = {(r["id"], p) for r in catalog for p in PROFILE_NAMES | {"canonical"}}
    fixture = tsv(VARIANTS)
    if len(fixture) != 20000 or {(r["id"],r["profile"]) for r in fixture} != {
            key for key in expected if key[1] != "canonical"}:
        raise ValueError("Player fixture keys do not match the catalog")
    captured = captured_digests(directory / "capture.jsonl")
    if partial:
        if not captured or not captured.keys() <= expected:
            raise ValueError("Partial capture outside the frozen fixture")
        expected = set(captured)
    if captured.keys() != expected:
        raise ValueError("Capture did not cover every recording and profile")
    seen, output = set(), []
    for raw, row in rows(directory / "replay.jsonl"):
        key = row_key(row)
        if key in seen or captured.get(key) != hashlib.sha256(raw).digest():
            raise ValueError(f"Capture and replay differ at {key}")
        seen.add(key)
        if row.get("winner") and "quality" not in row:
            raise ValueError(f"Missing quality evidence at {key}")
        output.append(bounded(row))
    if seen != expected:
        raise ValueError("Missing replay recording/profile")
    return catalog, output, receipt


def quality(rows):
    hits = [row for row in rows if row["outcome"] == "hit"]
    flags = Counter(flag for row in hits for flag in row["quality"]["flags"])
    return dict(hits=len(hits), flagged=sum(bool(row["quality"]["flags"]) for row in hits),
                flags={flag: flags[flag] for flag in QUALITY_FLAGS}, raw_order_observed=sum(row["quality"].get("rawBackwardStarts") is not None for row in hits))


def examples(rows, classify, limit=10):
    samples, seen = defaultdict(list), defaultdict(set)
    for row in sorted(rows, key=row_key):
        for label in classify(row):
            identifier = row["canonical"]["id"]
            if identifier not in seen[label] and len(samples[label]) < limit:
                seen[label].add(identifier)
                samples[label].append(row)
    return samples


def render(summary):
    total = summary["metrics"]["total"]
    transport = summary["transport"]
    partial = summary["partial"]
    status = "部分评测，完整冻结待完成" if partial else "完成全量冻结与回放"
    mode = "阶段诊断" if partial else "全量诊断"
    lines = [f"# Batch 2 Round 1 4,000 首{mode}", "", f"状态 **{status}**。"
             f"已逐条核对 {total['evaluations']:,}/20,000 条原型记录和 "
             f"{summary['controls']:,}/4,000 条原始元数据对照，采集与回放一致。", "",
             "曲库语种来自市场、艺人和题材分层。标题污染属于软件模拟输入，版本分层依据真实发行元数据。",
             "B站、Bandcamp 等风格只用于软件输入转换。语种标签不证明原唱语言。质量告警需结合试听。", "",
             (f"守卫观察到 {total['guard_false_matches']}/{total['guards']} 组误配。"
              f"可判定 {total['evaluable_guards']} 组，待判定 {total['unresolved_guards']} 组。"
              if total["guards"] else "本次回放尚未覆盖守卫桶，其误配率缺少实测数据。"), "",
             f"`{summary['replay']}`", "",
             f"歌词冻结 HTTP 429/5xx 共 {transport['lyrics_http_429_5xx']} 次。元数据采集 HTTP 429/5xx 共 {transport['metadata_http_429_5xx']} 次。", ""]
    if partial:
        lines.extend(["本次仅覆盖采集中止前已落盘的完整录音组。子集按采集顺序形成，"
                      "尚未覆盖的分层不计算命中率或五源漏搜率。", ""])
    if transport["incidents"]:
        lines.extend(["| 阶段 | 主机 | 状态 | 上游说明 |", "|---|---|---:|---|"])
        for incident in transport["incidents"]:
            lines.append(f"| {incident['phase']} | {incident['host']} | {incident['status']} | "
                         f"{clean_cell(incident.get('detail', '—'))} |")
        lines.append("")
    lines.extend(["## 曲库与评测覆盖", "", "| 曲库桶 | 冻结曲目 | 完成评测 |", "|---|---:|---:|"])
    for bucket, count in summary["catalog"].items():
        evaluated = summary["metrics"]["by_bucket"].get(bucket, {}).get("evaluations", 0)
        lines.append(f"| {bucket} | {count:,} | {evaluated:,}/{count * 5:,} |")
    lines.append("")
    for heading, table in (("分桶", summary["metrics"]["by_bucket"]), ("分语种", summary["metrics"]["by_language"]),
                           ("分软件原型", summary["metrics"]["by_profile"]), ("版本专项", summary["versions"]),
                           ("守卫按类型", summary["guard_kinds"])):
        if not table:
            continue
        lines.extend([f"## {heading}", "", "| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |",
                      "|---|---:|---:|---:|---:|"])
        for name, counts in table.items():
            vocals = f"{counts['hits']}/{counts['vocals']}" if counts["vocals"] else "—"
            guards = f"{counts['guard_false_matches']}/{counts['evaluable_guards']}" if counts["evaluable_guards"] else "—"
            lines.append(f"| {name} | {vocals} | {pct(counts['hit_rate'])} | {guards} | {counts['unresolved_guards']} |")
        lines.append("")
    q = summary["quality"]
    lines.extend(["## 质量告警", "",
                  f"已评测人声命中 {total['hits']}/{total['vocals']}（{pct(total['hit_rate'])}）。"
                  f"命中中有 {q['flagged']}/{q['hits']} 组触发质量告警（{pct(ratio(q['flagged'], q['hits']))}）。"
                  f"可复核源响应时间轴原始顺序的命中有 {q['raw_order_observed']} 组。各告警可重叠。", "",
                  "| 告警 | 明细 |", "|---|---:|"])
    lines.extend(f"| {key} | {value} |" for key, value in q["flags"].items())
    lines.extend(["", "## 失败根因", "", "| 根因 | 组数 | 占人声失败 |", "|---|---:|---:|"])
    for root, data in summary["metrics"]["roots"].items():
        if root != "guard_false_match":
            lines.append(f"| {root} | {data['count']} | {pct(data['share'])} |")
    lines.extend(["", "## 五源确认漏搜", "",
                  "只统计五活跃源搜索观察齐全、没有相容录音证据的查询。原始元数据对照每首只计一次。", "",
                  "| 语种 | 原型漏搜 | 原始录音漏搜 / 五源齐全 |", "|---|---:|---:|"])
    for lang, data in summary["source_misses"].items():
        lines.append(f"| {lang} | {data['profiles']} | {data['controls']}/{data['complete_controls']} |")
    conclusion = ("本阶段只有华语曲目进入回放，海外曲库覆盖待验证。" if partial else
                  "新源试用优先按各语种原始录音对照中确认的漏搜频率分配样本。")
    lines.extend(["", conclusion + " [第六源只读调研](../research/batch2_overseas_lyrics_sources.md)", "",
                  "## Top 5 改造机会", "",
                  "按失败或告警在不同录音上的观察数排序。计数表示排查范围。", ""])
    for issue in summary["opportunities"]:
        lines.append(f"- **{issue['reason']}** · {issue['recordings']} 首、{issue['cases']} 组。{issue['action']}。")
    lines.extend(["", "## 真实样本", "", "原始 HTTP 载荷保存在本地快照中。样本展示曲目信息、质量计数和拒绝证据。"])
    for heading, pool in summary["examples"].items():
        lines.extend(["", f"### {heading}"])
        for row in pool:
            describe_case(lines, row)
            if (q := row.get("quality")):
                labels = "、".join(q["flags"]) or "无"
                lines.extend(["", f"质量 · {labels} · 有效 {q['effectiveLines']} 行 · 跨度 {q['spanSeconds']:.2f}s · "
                              f"重叠 {q['overlaps']} · 识别语种 {clean_cell(q.get('detectedLanguage', '未确定'))}"])
    return "\n".join(lines) + "\n"


def replay_complete_subset():
    """Recover only the groups that had all six rows fsynced before the stop."""
    groups = {}
    for pattern in ("shard-*-checkpoint.jsonl", "shard-*-pending.jsonl.partial",
                    "shard-*-pending.jsonl", "shard-??.jsonl"):
        for file in sorted(WORK.glob(pattern)):
            groups.update(read_rows(file))
    if not groups:
        groups = read_rows(WORK / "pilot/capture.jsonl")
    if not groups:
        raise ValueError("No complete recording groups are available for replay")
    directory = WORK / "partial"
    directory.mkdir(parents=True, exist_ok=True)
    header, *records = CATALOG.read_bytes().splitlines()
    selected = [row for row in records if row.split(b"\t", 1)[0].decode() in groups]
    if len(selected) != len(groups):
        raise ValueError("Partial capture contains an ID outside the finalized corpus")
    fixture = directory / "catalog.tsv"
    data = b"\n".join([header, *selected]) + b"\n"
    unchanged = fixture.exists() and fixture.read_bytes() == data
    fixture.write_bytes(data)
    atomic_rows(directory / "capture.jsonl", (batch.values() for batch in groups.values()))
    if not unchanged or not (directory / "replay.jsonl").is_file():
        run(WORK / "benchmark", WORK / "http", fixture, directory / "replay.jsonl", directory / "replay.log",
            "replay", 0, set(), profiles=VARIANTS, quality=True, strict_transport=True)
    return directory


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--partial", action="store_true", help="Verify and report only complete groups from a stopped capture")
    args = parser.parse_args()
    directory = replay_complete_subset() if args.partial else WORK
    catalog, evidence, receipt = load_evidence(directory, partial=args.partial)
    metrics = summarize(evidence, ACTIVE_SOURCES)
    # Preserve root counts, but expose examples only in the dedicated sample section.
    for root in metrics["roots"].values():
        root.pop("examples", None)
    scored = [r for r in evidence if r["profile"] in PROFILE_NAMES]
    vocal = [r for r in scored if r["canonical"]["bucket"] != "guard"]
    guards = [r for r in scored if r["canonical"]["bucket"] == "guard"]
    controls = [r for r in evidence if r["profile"] == "canonical" and r["canonical"]["bucket"] != "guard"]
    by_special = {key: summarize([r for r in vocal if kind(r) == key], ACTIVE_SOURCES)["total"] for key in SPECIAL}
    guard_kinds = {key: summarize([r for r in guards if kind(r) == key], ACTIVE_SOURCES)["total"]
                   for key in sorted({kind(r) for r in guards})}
    source_misses = {}
    for lang in sorted({r["canonical"]["language"] for r in vocal}):
        original = [r for r in controls if r["canonical"]["language"] == lang]
        source_misses[lang] = dict(profiles=sum(r.get("root") == "source_miss" and r["canonical"]["language"] == lang for r in vocal),
                                   controls=sum(r.get("root") == "source_miss" for r in original),
                                   complete_controls=sum(full_evidence(r, ACTIVE_SOURCES) for r in original))
    opportunities = defaultdict(list)
    for r in vocal:
        if r.get("root") in ACTIONS:
            opportunities[(r["root"], r["reason"])].append(r)
        for flag in r.get("quality", {}).get("flags", []) if r["outcome"] == "hit" else []:
            opportunities[("quality", flag)].append(r)
    opportunities = [dict(root=root, reason=reason, cases=len(pool), recordings=len({row_key(r)[0] for r in pool}), action=ACTIONS[root])
                     for (root, reason), pool in opportunities.items()]
    opportunities.sort(key=lambda x: (-x["recordings"], -x["cases"], x["reason"]))
    sample = examples(vocal, lambda r: [
        *([f"质量 · {f}" for f in r.get("quality", {}).get("flags", [])] if r["outcome"] == "hit" else []),
        *([f"版本失败 · {kind(r)}"] if r["outcome"] != "hit" and kind(r) in SPECIAL else []),
        *([f"失败根因 · {r['root']}"] if r.get("root") else [])])
    sample.update(examples(guards, lambda r: [f"守卫 · {kind(r)} · {r['outcome']}"]
                           if r["outcome"] in ("guard_unresolved", "guard_false_match") else []))
    summary = dict(partial=args.partial, controls=sum(r["profile"]=="canonical" for r in evidence),
                   metrics=metrics, catalog=Counter(r["bucket"] for r in catalog),
                   metadata_sources=Counter(r["metadata_source"].split(":")[0] for r in catalog),
                   batch1_catalog_sha256=hashlib.sha256(BATCH1.read_bytes()).hexdigest(), quality=quality(vocal),
                   versions=by_special, guard_kinds=guard_kinds, source_misses=source_misses,
                   opportunities=opportunities[:5], examples=dict(sorted(sample.items())), transport=transport(), replay=receipt)
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "batch2_4000_summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2) + "\n")
    (OUT / "batch2_4000_baseline_report.md").write_text(render(summary))


if __name__ == "__main__":
    main()
