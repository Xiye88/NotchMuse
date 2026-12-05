#!/usr/bin/env python3
"""Render evidence from a complete Batch 2 capture and zero-network replay."""
import argparse
import hashlib
import json
import plistlib
import re
import unicodedata
from collections import Counter, defaultdict
from datetime import datetime, timezone
from urllib.parse import urlsplit

from build_batch2_4000_fixtures import BATCH1, CATALOG, GROUPS, VARIANTS, WORK, ROOT, batch1_keys, identities
from report_4000_benchmark import ACTIVE_SOURCES, clean_cell, describe_case, full_evidence, metrics, pct, ratio, summarize, tsv
from report_batch1_3600 import captured_digests, row_key, rows, unclassified_evidence
from run_batch1_3600 import atomic_rows, read_rows, run

OUT = ROOT / "docs/benchmarks"
SPECIAL = ("medley", "dj", "cover", "slowed", "speed_edit")
VERSION_TAGS = {
    "0.8x": re.compile(r"(?<![\d.])0\.8(?:0+)?\s*(?:x(?![a-z])|×|倍)", re.I),
    "pitch_down": re.compile(r"降[调調]|\bpitch(?:ed)?[ -]down\b", re.I),
}
QUALITY_FLAGS = ("too_short", "credits_or_instrumental_notice", "suspected_wrong_language",
                 "timeline_order_or_overlap", "timeline_tail_cluster")
PROFILE_NAMES = {"standard", "domestic", "soda", "youtube", "local_file"}
ACTIONS = {
    "dirty_metadata": "复查清洗与原始输入的配对差异",
    "matcher_reject": "复查版本、歌手、时长和候选歧义的匹配拒绝",
    "selection_reject": "复查候选的独立录音证据与时间轴",
    "quality": "人工抽听告警样本，核验有效唱词、语言与时轴",
    "source_miss": "用授权试用评估独立来源的增量，单独核对串烧、速度版和海外覆盖",
}
REASON_ACTIONS = {
    "passed_matcher_no_timeline": "分开追踪候选有无同步时轴、歌词详情是否取得、正文是否被过滤，先对齐录音再评估可恢复量",
    "search_candidates_no_pass": "用原始元数据对照定位标题污染、合作署名和版本差异，确认相容录音后再调整规则",
    "canonical_hit_with_changed_query": "逐对核对脏标题与原始输入，优先修复清洗后丢掉的录音身份或版本信息",
    "resolver_metadata_unverified": "核对解析源的来源 ID、时长和独立上游证据，验证孤源判定时加跑全部守卫",
    "identity_ambiguous": "抽查相同录音重复出版与真实异版，先核实独立录音共识",
}
UNCLASSIFIED_LABELS = {
    "passed_matcher_no_timeline": "搜索阶段有通过或入选的候选，最终未产出可用歌词候选",
    "search_candidates_no_pass": "搜索返回排序候选，未记录通过项",
    "insufficient_search_evidence": "可用搜索记录不足以进一步细分",
    "selection_without_verified_candidate": "选择有拒绝结果，相容录音证据不足",
    "winner_incompatible_with_reference": "选中结果的录音与曲库对照不相容或身份待定",
}


def kind(row):
    return row["canonical"]["metadataSource"].rsplit(":", 1)[-1]


def version_tags(row):
    label = kind(row)
    if label in SPECIAL:
        yield label
    title = unicodedata.normalize("NFKC", row["canonical"]["title"])
    for name, pattern in VERSION_TAGS.items():
        if pattern.search(title):
            yield name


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
    attempts = defaultdict(list)
    pacing_marker = WORK / "lrcmux-pacing-start-ns"
    pacing_start = (datetime.fromtimestamp(int(pacing_marker.read_text()) / 1e9, timezone.utc)
                    .replace(tzinfo=None) if pacing_marker.is_file() else None)
    resolver_starts = []
    for receipt in (WORK / "http/v2").glob("*.attempt"):
        attempt = plistlib.loads(receipt.read_bytes())
        counts[str(attempt.get("status", "transport_error"))] += 1
        status = attempt.get("status")
        url = attempt["requested"]["url"]
        url = url["relative"] if isinstance(url, dict) else url
        host = urlsplit(url).hostname
        if pacing_start and host == "api.lrcmux.dev" and attempt["startedAt"] >= pacing_start:
            resolver_starts.append((attempt["startedAt"], receipt.name))
        run_id, attempt_index = receipt.stem.rsplit("-", 1)
        index = int(attempt_index)
        attempts[run_id].append((index, status, attempt["startedAt"], attempt["capturedAt"]))
        if status == 429 or status is not None and 500 <= status < 600:
            try:
                detail = json.loads(attempt["body"]).get("detail", "")
            except (ValueError, AttributeError):
                detail = ""
            incidents.append(dict(phase="lyrics", host=host, status=status,
                                  detail=str(detail)[:250], receipt=receipt.name, attempt=index + 1,
                                  started_at=attempt["startedAt"].isoformat() + "Z",
                                  request_key=run_id.split("-", 1)[0], run_id=run_id))
    for incident in incidents:
        run = sorted(attempts[incident.pop("run_id")])
        chain = [entry for entry in run if entry[0] >= incident["attempt"] - 1]
        later = [entry[1] for entry in chain[1:]]
        incident["retry_wait_seconds"] = [(after[2] - before[3]).total_seconds()
                                           for before, after in zip(chain, chain[1:])]
        final = WORK / "http/v2" / (incident["request_key"] + ".plist")
        incident["retry_statuses"] = later
        incident["snapshot_status"] = plistlib.loads(final.read_bytes()).get("status") if final.is_file() else None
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
    resolver_starts.sort()
    gaps = [((b - a).total_seconds(), before, after)
            for (a, before), (b, after) in zip(resolver_starts, resolver_starts[1:])]
    pace_audit = dict(attempts=len(resolver_starts), minimum_seconds=min((gap[0] for gap in gaps), default=None),
                      below_2_5_seconds=[dict(seconds=seconds, before=before, after=after)
                                         for seconds, before, after in gaps if seconds < 2.5])
    return dict(statuses=counts, http_429_5xx=quota, metadata_http_429_5xx=catalog_quota,
                lyrics_http_429_5xx=quota-catalog_quota, incidents=sorted(incidents, key=lambda i: i["receipt"]),
                lrcmux_pacing=pace_audit)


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
        if row.get("root") == "unclassified":
            row["unclassified_evidence"] = unclassified_evidence(row)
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
             "B站、Bandcamp 等风格只用于软件输入转换。人声命中要求产出同步歌词，且候选录音元数据相容。"
             "守卫获得同步歌词计为误配。语种标签和守卫标签来自曲库分层，质量告警与存疑守卫仍需试听核验。", "",
             (f"守卫观察到 {total['guard_false_matches']}/{total['guards']} 组误配。"
              f"已评测 {summary['guard_recordings']} 首。可判定 {total['evaluable_guards']} 组，"
              f"其中误配率 {pct(total['guard_false_match_rate'])}。待判定 {total['unresolved_guards']} 组。"
              if total["guards"] else "本次回放尚未覆盖守卫桶，其误配率缺少实测数据。"), "",
             f"`{summary['replay']}`", "",
             f"歌词冻结 HTTP 429/5xx 共 {transport['lyrics_http_429_5xx']} 次。元数据采集 HTTP 429/5xx 共 {transport['metadata_http_429_5xx']} 次。", ""]
    if partial:
        lines.extend(["本次仅覆盖采集中止前已落盘的完整录音组。子集按采集顺序形成，"
                      "尚未覆盖的分层不计算命中率或五源漏搜率。", ""])
    if transport["incidents"]:
        lines.extend(["LRCMux 续采请求间隔为 2.8s。遇 503 时等待至少 30s、60s 后重试，最多两次。其他主机保持 0.85s，最多两个在途请求。", "",
                      "| 阶段 | 主机 | 状态 | 同轮后续尝试 | 冻结状态 | 上游说明 |",
                      "|---|---|---:|---|---:|---|"])
        for incident in transport["incidents"]:
            later = " → ".join(f"{x if x is not None else '传输错误'}（{wait:.2f}s）"
                               for x, wait in zip(incident.get("retry_statuses", []),
                                                  incident.get("retry_wait_seconds", [])))
            lines.append(f"| {incident['phase']} | {incident['host']} | {incident['status']} | {later or '—'} | "
                         f"{incident.get('snapshot_status') or '—'} | {clean_cell(incident.get('detail', '—'))} |")
        lines.append("")
    pace = transport["lrcmux_pacing"]
    if pace["minimum_seconds"] is not None:
        lines.extend([f"按续采回执核验 LRCMux 共 {pace['attempts']:,} 次请求，"
                      f"最短启动间隔 {pace['minimum_seconds']:.3f}s。"
                      f"低于 2.5s 的间隔有 {len(pace['below_2_5_seconds'])} 次。", ""])
        if pace["below_2_5_seconds"]:
            lines.extend(["首轮进程切片后未继承限速时间。修复后的采集器在分片间保留 LRCMux 的限速和退避截止时间。"
                          "偏差对应的原始回执列在 JSON 汇总。", ""])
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
        lines.extend([f"## {heading}", ""])
        if heading == "版本专项":
            lines.extend(["0.8x 和降调按曲库标题中的明确标记统计，可以与其他版本桶重叠。", ""])
        lines.extend(["| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 守卫误配率 | 待判定 |",
                      "|---|---:|---:|---:|---:|---:|"])
        for name, counts in table.items():
            if not counts["evaluations"] and partial:
                continue
            vocals = f"{counts['hits']}/{counts['vocals']}" if counts["vocals"] else "—"
            guards = f"{counts['guard_false_matches']}/{counts['evaluable_guards']}" if counts["evaluable_guards"] else "—"
            lines.append(f"| {name} | {vocals} | {pct(counts['hit_rate'])} | {guards} | {pct(counts['guard_false_match_rate'])} | "
                         f"{counts['unresolved_guards']} |")
        lines.append("")
    if summary["guard_false_matches"]:
        lines.extend(["## 守卫误配录音", "",
                      "| 录音 | 曲库标题 / 歌手 | 受影响原型 | 胜出歌词源 |",
                      "|---|---|---|---|"])
        for item in summary["guard_false_matches"]:
            lines.append(f"| {clean_cell(item['id'])} | {clean_cell(item['title'])} / "
                         f"{clean_cell(item['artist'])} | {'、'.join(item['profiles'])} | "
                         f"{'、'.join(item['sources'])} |")
        lines.append("")
        if any(re.search(r"instrumental with (?:background|backing) vocals", item["title"], re.I)
               for item in summary["guard_false_matches"]):
            lines.extend(["双端的显式伴奏后缀允许 `version`、`mix` 和 `edit`，"
                          "本次可见的 `Instrumental with Background Vocals` 越过了这条防线。"
                          "Round 2 优先覆盖带和声但无主唱的伴奏标记，并用相同守卫复验。", ""])
    q = summary["quality"]
    lines.extend(["## 质量告警", "",
                  f"已评测人声命中 {total['hits']}/{total['vocals']}（{pct(total['hit_rate'])}）。"
                  f"命中中有 {q['flagged']}/{q['hits']} 组触发质量告警（{pct(ratio(q['flagged'], q['hits']))}）。"
                  f"可复核源响应时间轴原始顺序的命中有 {q['raw_order_observed']} 组。各告警可重叠。", "",
                  "有效唱词少于 6 行或跨度低于曲长 20% 记为过短。语言检测以日语唱词的中韩文证据、"
                  "以及印尼语和泰语曲目的强英文证据为主。", "",
                  "| 告警 | 明细 |", "|---|---:|"])
    lines.extend(f"| {key} | {value} |" for key, value in q["flags"].items())
    lines.extend(["", "## 失败根因", "", "| 根因 | 组数 | 占人声失败 |", "|---|---:|---:|"])
    for root, data in summary["metrics"]["roots"].items():
        if root != "guard_false_match":
            lines.append(f"| {root} | {data['count']} | {pct(data['share'])} |")
    lines.extend(["", "### 未归因失败的可观测证据", "",
                  "以下分层保留原根因。搜索阶段通过只表示候选通过当时的输入匹配，录音身份仍需对照。", "",
                  "| 观察 | 组数 |", "|---|---:|"])
    for reason, count in summary["unclassified"].items():
        lines.append(f"| {UNCLASSIFIED_LABELS[reason]} | {count} |")
    lines.extend(["", "## 五源贡献", "", "独家命中和移除即失效以五源证据完整的人声评测为分母。", "",
                  "| 歌词源 | 相容候选 | 选中命中 | 移除即失效 | 独家命中 |",
                  "|---|---:|---:|---:|---:|"])
    for provider, data in summary["metrics"]["providers"].items():
        total_complete = data["complete_source_vocals"]
        lines.append(f"| {provider} | {data['compatible_candidates']} | {data['selected']} | "
                     f"{data['required']}/{total_complete} | {data['exclusive_hits']}/{total_complete} |")
    lines.extend(["", "## 五源确认漏搜", "",
                  "只统计五活跃源搜索观察齐全、没有相容录音证据的查询。原始元数据对照每首只计一次。", "",
                  "| 语种 | 原型漏搜 | 原始录音漏搜 / 五源齐全 | 漏搜率 | 原始录音总数 |", "|---|---:|---:|---:|---:|"])
    for lang, data in summary["source_misses"].items():
        lines.append(f"| {lang} | {data['profiles']} | {data['controls']}/{data['complete_controls']} | "
                     f"{pct(ratio(data['controls'], data['complete_controls']))} | {data['total_controls']} |")
    overseas = [(lang, data) for lang, data in summary["source_misses"].items()
                if lang != "zh-Hans" and data["controls"] > 0]
    overseas.sort(key=lambda item: (-item[1]["controls"], item[0]))
    if partial:
        conclusion = "部分评测的曲库覆盖随采集顺序变化，完整试用优先级待全量回放。"
    elif overseas:
        priority = "、".join(f"{lang} {data['controls']}/{data['complete_controls']}" for lang, data in overseas[:3])
        conclusion = (f"建议先做第六源的授权试用。海外五源确认漏搜较多的分层为 {priority}。"
                      "优先测试正确录音的同步歌词独家增量，加入既有命中和守卫对照。正式接入以覆盖实测与授权条款为条件。")
    else:
        conclusion = "海外原始录音对照暂未观察到五源确认漏搜。第六源试用优先级取决于同步歌词和现有来源证据缺口。"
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
    return "\n".join(lines).replace("\x00", " / ") + "\n"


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
    results = summarize(evidence, ACTIVE_SOURCES)
    # Preserve root counts, but expose examples only in the dedicated sample section.
    for root in results["roots"].values():
        root.pop("examples", None)
    scored = [r for r in evidence if r["profile"] in PROFILE_NAMES]
    vocal = [r for r in scored if r["canonical"]["bucket"] != "guard"]
    guards = [r for r in scored if r["canonical"]["bucket"] == "guard"]
    controls = [r for r in evidence if r["profile"] == "canonical" and r["canonical"]["bucket"] != "guard"]
    special = {key: [] for key in (*SPECIAL, *VERSION_TAGS)}
    for row in vocal:
        for key in version_tags(row):
            special[key].append(row)
    by_special = {key: metrics(pool, ACTIVE_SOURCES) for key, pool in special.items()}
    guard_kinds = {key: metrics([r for r in guards if kind(r) == key], ACTIVE_SOURCES)
                   for key in sorted({kind(r) for r in guards})}
    source_misses = {}
    for lang in sorted({r["canonical"]["language"] for r in vocal}):
        original = [r for r in controls if r["canonical"]["language"] == lang]
        source_misses[lang] = dict(profiles=sum(r.get("root") == "source_miss" and r["canonical"]["language"] == lang for r in vocal),
                                   controls=sum(r.get("root") == "source_miss" for r in original),
                                   complete_controls=sum(full_evidence(r, ACTIVE_SOURCES) for r in original),
                                   total_controls=len(original))
    opportunities = defaultdict(list)
    for r in vocal:
        if r.get("root") in ACTIONS:
            opportunities[(r["root"], r["reason"])].append(r)
        elif r.get("unclassified_evidence") in REASON_ACTIONS:
            opportunities[("unclassified", r["unclassified_evidence"])].append(r)
        for flag in r.get("quality", {}).get("flags", []) if r["outcome"] == "hit" else []:
            opportunities[("quality", flag)].append(r)
    opportunities = [dict(root=root, reason=reason, cases=len(pool), recordings=len({row_key(r)[0] for r in pool}),
                          action=REASON_ACTIONS[reason] if reason in REASON_ACTIONS else ACTIONS[root])
                     for (root, reason), pool in opportunities.items()]
    opportunities.sort(key=lambda x: (-x["recordings"], -x["cases"], x["reason"]))
    sample = examples(vocal, lambda r: [
        *([f"质量 · {f}" for f in r.get("quality", {}).get("flags", [])] if r["outcome"] == "hit" else []),
        *([f"版本失败 · {key}" for key in version_tags(r)] if r["outcome"] != "hit" else []),
        *([f"失败根因 · {r['root']}"] if r.get("root") else []),
        *([f"未归因证据 · {r['unclassified_evidence']}"] if r.get("unclassified_evidence") else [])])
    sample.update(examples(guards, lambda r: [f"守卫 · {kind(r)} · {r['outcome']}"]
                           if r["outcome"] in ("guard_unresolved", "guard_false_match") else []))
    false_matches = defaultdict(list)
    for row in guards:
        if row["outcome"] == "guard_false_match":
            false_matches[row_key(row)[0]].append(row)
    guard_exceptions = [
        dict(id=key, title=pool[0]["canonical"]["title"], artist=pool[0]["canonical"]["artist"],
             profiles=sorted(row["profile"] for row in pool),
             sources=sorted({row["winner"]["provider"] for row in pool}))
        for key, pool in sorted(false_matches.items())
    ]
    summary = dict(partial=args.partial, controls=sum(r["profile"] == "canonical" for r in evidence),
                   guard_recordings=len({row_key(r)[0] for r in guards}), guard_false_matches=guard_exceptions,
                   metrics=results, catalog=Counter(r["bucket"] for r in catalog),
                   metadata_sources=Counter(r["metadata_source"].split(":")[0] for r in catalog),
                   batch1_catalog_sha256=hashlib.sha256(BATCH1.read_bytes()).hexdigest(),
                   fixture_sha256={p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in (CATALOG, VARIANTS)},
                   quality=quality(vocal),
                   versions=by_special, guard_kinds=guard_kinds, source_misses=source_misses,
                   unclassified=Counter(r["unclassified_evidence"] for r in vocal if "unclassified_evidence" in r),
                   opportunities=opportunities[:5], examples=dict(sorted(sample.items())), transport=transport(), replay=receipt)
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "batch2_4000_summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2) + "\n")
    (OUT / "batch2_4000_baseline_report.md").write_text(render(summary))


if __name__ == "__main__":
    main()
