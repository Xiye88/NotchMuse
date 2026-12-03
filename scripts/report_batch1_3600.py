#!/usr/bin/env python3
"""Verify Batch 1 capture/replay equality and render its full audit."""
import argparse
import csv
import hashlib
import json
import plistlib
from collections import Counter, defaultdict
from itertools import pairwise
from pathlib import Path
from urllib.parse import parse_qs, urlparse

from report_4000_benchmark import ACTIVE_SOURCES, clean_cell, describe_case, examples_for, pct, summarize, tsv
from run_batch1_3600 import ROOT, CATALOG, PROFILES

LANGUAGES = ("zh-Hans", "yue", "en", "ja", "ko", "id", "ms", "it", "es", "fr", "de")
OPPORTUNITIES = {
    "canonical_hit_with_changed_query": "播放端清洗残留。配对原始输入已命中，可逐类检查标题、歌手及查询词。",
    "adapter_dropped": "适配器丢弃。复核缺歌手或被判为非音乐的输入，保留明确的非音乐拦截。",
    "resolver_metadata_unverified": "LRCMux 的曲目元数据通过匹配，歌词时间轴缺录音绑定。验证底层曲目 ID 与直连源或播放器录音的对应关系。",
    "identity_ambiguous": "候选元数据相容，选择层缺独立录音证据。核查空专辑与跨脚本署名的孤源样本，优先补录音标识。",
    "timeline_conflict": "相容候选的时间轴冲突。对齐共同唱词锚点，区分固定偏移、剪辑和不同演出。",
    "content_ambiguity": "相容候选的正文分歧。先识别语言版本、翻译叠加及分行差异，再判断信号是否独立。",
    "title_mismatch": "相容录音的标题比较失败。核对副标题、语言标记和原型残留。",
    "artist_mismatch": "相容录音的歌手比较失败。核对合作署名和跨脚本别名。",
    "ambiguous_gap": "不同候选分差不足。核对重复录音簇与真正竞争版本。",
    "duration_over": "时长门槛拒绝。使用配对时长定位漂移或错版。",
    "qualified_candidate_lost_to_duration_over": "有曲库相容候选，但排序选中超出参考时长的候选。核对 YouTube 漂移、候选时长簇和 Live 版本证据。",
}
UNCLASSIFIED = {
    "passed_matcher_no_timeline": "有搜索候选达到原型输入的匹配分数门槛，来源未交付带时轴候选。",
    "search_candidates_no_pass": "已记录匹配诊断，候选均未通过原型输入的匹配环节。",
    "insufficient_search_evidence": "查询候选为空或缺少完整的匹配诊断，证据不足以确认五源漏搜。",
    "winner_incompatible_with_reference": "已选择带时轴候选，但其身份未通过曲库对照。",
    "selection_without_verified_candidate": "来源交付了候选且选择层记录拒绝，曲库对照未证实存在相容候选。",
}


def rows(path):
    with path.open("rb") as file:
        for line in file:
            yield line, json.loads(line)


def row_key(row):
    return row["canonical"]["id"], row["profile"]


def request_issue(provider, request):
    return request.get("error") or (
        request.get("status") != 200 and not (provider == "LRCMux" and request.get("status") == 404)
    )


def unclassified_evidence(row):
    if row.get("winner"):
        return "winner_incompatible_with_reference"
    if row["reason"] != "no_candidates":
        return "selection_without_verified_candidate"
    ranked = [candidate for p in row["providers"] for candidate in p["ranked"]]
    if any(c["reason"] in ("eligible", "selected") for c in ranked):
        return "passed_matcher_no_timeline"
    if ranked:
        return "search_candidates_no_pass"
    return "insufficient_search_evidence"


def example_evidence(row):
    for provider in row["providers"]:
        provider["ranked"] = provider["ranked"][:5]
        for request in provider["requests"]:
            if "searchCandidates" in request:
                request["searchCandidates"] = request["searchCandidates"][:5]
    return row


def captured_digests(path):
    digests = {}
    for line, row in rows(path):
        key = row_key(row)
        if key in digests:
            raise ValueError(f"Duplicate capture key {key}")
        digests[key] = hashlib.sha256(line).digest()
    return digests


def verify_replay(folder):
    path = folder / "replay.jsonl"
    final = (folder / "replay.log").read_text().splitlines()[-1]
    if not final.startswith("Snapshot HTTP network=0 ") or " missing=0 " not in final:
        raise ValueError(f"Replay did not complete without network and cache misses: {final}")
    capture = captured_digests(folder / "capture.jsonl")
    expected = {(row["id"], profile) for row in tsv(CATALOG) for profile in PROFILES}
    if len(expected) != 21600 or capture.keys() != expected:
        raise ValueError("Capture did not cover the original 3,600 × 6 roster")
    compact, guard_issues, seen = [], [], set()
    for line, row in rows(path):
        key = row_key(row)
        if key in seen or hashlib.sha256(line).digest() != capture.get(key):
            raise ValueError(f"Capture and replay evidence differ at {key}")
        seen.add(key)
        if key[1] != "canonical" and row["outcome"] in ("guard_false_match", "guard_unresolved"):
            guard_issues.append(example_evidence(row))
        compact.append({
            "canonical": row["canonical"], "profile": row["profile"], "player": row["player"],
            "outcome": row["outcome"], "root": row.get("root"), "reason": row["reason"],
            "winner": row.get("winner"), "potentialSources": row["potentialSources"],
            "requiredSources": row["requiredSources"],
            "triage": unclassified_evidence(row) if row.get("root") == "unclassified" else None,
            "providers": [{"name": p["name"], "status": p["status"],
                           "requests": [{"status": req.get("status"), "error": req.get("error")}
                                        for req in p["requests"] if request_issue(p["name"], req)]}
                          for p in row["providers"]],
        })
    if seen != expected:
        raise ValueError("Replay missed frozen recording/profile keys")
    return compact, sorted(guard_issues, key=row_key), final


def transport_audit(folder, cache):
    manifest = json.loads((folder / "manifest.json").read_text())
    start = manifest["started_ns"]
    events, by_host, errors = [], defaultdict(Counter), []
    for file in (cache / "v2").glob("*.attempt"):
        if file.stat().st_mtime_ns < start:
            continue
        receipt = plistlib.loads(file.read_bytes())
        if receipt.get("startedAt") is None:
            continue
        uri = receipt["requested"]["url"]
        url = urlparse(uri["relative"] if isinstance(uri, dict) else uri)
        host = url.hostname
        status = receipt.get("status")
        by_host[host][str(status) if status is not None else "transport_error"] += 1
        events += [(receipt["startedAt"], 1, host), (receipt["capturedAt"], -1, host)]
        if status == 429 or status is not None and 500 <= status <= 599:
            terminal = file.with_name(file.name.split("-", 1)[0] + ".plist")
            terminal_status = plistlib.loads(terminal.read_bytes()).get("status") if terminal.exists() else None
            query = parse_qs(url.query)
            errors.append(dict(receipt=file.name, utc=receipt["capturedAt"].isoformat() + "Z", host=host,
                               status=status, terminal_status=terminal_status,
                               title=query.get("title", [""])[0], artist=query.get("artist", [""])[0]))
    active = peak = 0
    host_starts = defaultdict(list)
    for instant, delta, host in sorted(events):
        active += delta
        peak = max(active, peak)
        if delta == 1:
            host_starts[host].append(instant)
    intervals = [(b-a).total_seconds() for starts in host_starts.values() for a, b in pairwise(starts)]
    clock_step_file = folder / "clock-step.json"
    clock_step = json.loads(clock_step_file.read_text()) if clock_step_file.exists() else None
    return dict(attempts=len(events)//2, peak_in_flight=peak, http_429_5xx=len(errors),
                http_429=sum(row["status"] == 429 for row in errors),
                incidents=sorted(errors, key=lambda row: row["utc"]), clock_step=clock_step,
                per_host_interval_seconds=0.85, minimum_observed_interval_seconds=min(intervals, default=None),
                host_statuses=by_host, fixture_sha256=manifest["sha256"])


def previous_sample():
    with (ROOT / "docs/benchmarks/lyrics_round2_comparison.tsv").open(encoding="utf-8", newline="") as file:
        data = list(csv.DictReader(file, delimiter="\t"))
    sample_keys = {(row["id"], row["profile"]) for row in data}
    identifiers = {row["id"] for row in data}
    valid_keys = {(ident, profile) for ident in identifiers for profile in PROFILES - {"canonical"}}
    if len(data) != 2250 or len(identifiers) != 450 or sample_keys != valid_keys:
        raise ValueError("Missing the original Round 2 sample")
    return identifiers, data


def rate_pair(pool, outcome_field, language=None):
    vocals = [row for row in pool if row["bucket"] != "guard" and (language is None or row["language"] == language)]
    hits = sum(row[outcome_field] == "hit" for row in vocals)
    return {"hits": hits, "count": len(vocals), "rate": hits / len(vocals) if vocals else None}


def sampling(full_rows, sample_ids, before):
    opinions = [dict(language=r["canonical"]["language"], bucket=r["canonical"]["bucket"],
                    id=r["canonical"]["id"], outcome=r["outcome"]) for r in full_rows if r["profile"] != "canonical"]
    known = [row for row in opinions if row["id"] in sample_ids]
    other = [row for row in opinions if row["id"] not in sample_ids]
    if Counter((r["id"], r["bucket"], r["language"]) for r in known) != Counter(
            (r["id"], r["bucket"], r["language"]) for r in before):
        raise ValueError("Full results and Round 2 disagree on the 450-track roster")
    result = {}
    for language in (None, *LANGUAGES):
        earlier = rate_pair(before, "after_outcome", language)
        sampled = rate_pair(known, "outcome", language)
        remainder = rate_pair(other, "outcome", language)
        full = rate_pair(opinions, "outcome", language)
        result[language or "all"] = dict(round2_sample=earlier, current_sample=sampled, remainder=remainder, full=full,
                                         sample_minus_remainder_pp=(sampled["rate"] - remainder["rate"]) * 100)
    return result


def opportunities(compact, sample_ids):
    buckets = defaultdict(list)
    for row in compact:
        if row["profile"] in ("canonical",) or row["canonical"]["bucket"] == "guard":
            continue
        if row.get("root") in ("matcher_reject", "selection_reject", "dirty_metadata"):
            buckets[(row["root"], row["reason"])].append(row)
    result = []
    for (root, reason), group in buckets.items():
        identifiers = {r["canonical"]["id"] for r in group}
        remainder = [r for r in group if r["canonical"]["id"] not in sample_ids]
        remainder_ids = {r["canonical"]["id"] for r in remainder}
        examples = examples_for(remainder, limit=10)
        if len(examples) < 10:
            sampled = [r for r in group if r["canonical"]["id"] in sample_ids]
            examples += examples_for(sampled, limit=10 - len(examples))
        result.append(dict(root=root, reason=reason, cases=len(group), recordings=len(identifiers),
                           outside_sample_cases=len(remainder), outside_sample_recordings=len(remainder_ids),
                           profiles=dict(Counter(r["profile"] for r in group)),
                           languages=dict(Counter(r["canonical"]["language"] for r in group)),
                           finding=OPPORTUNITIES.get(reason, "以候选和配对控制复核录音身份，再用守卫验证。"),
                           examples=examples))
    return sorted(result, key=lambda item: (-item["outside_sample_recordings"], -item["cases"], item["reason"]))[:5]


def triage_unclassified(compact):
    groups = defaultdict(list)
    for row in compact:
        if row["triage"] and row["profile"] != "canonical" and row["canonical"]["bucket"] != "guard":
            groups[row["triage"]].append(row)
    return [dict(key=key, count=len(group), reasons=Counter(row["reason"] for row in group),
                 description=UNCLASSIFIED[key], examples=examples_for(group, limit=10))
            for key, group in sorted(groups.items(), key=lambda item: (-len(item[1]), item[0]))]


def hydrate_examples(groups, replay):
    wanted = {row_key(row) for group in groups for row in group["examples"][:10]}
    detailed = {}
    for _, row in rows(replay):
        key = row_key(row)
        if key in wanted:
            detailed[key] = example_evidence(row)
    for group in groups:
        group["examples"] = [detailed[row_key(row)] for row in group["examples"][:10]]


def fraction(metric):
    return f"{metric['hits']}/{metric['count']}（{pct(metric['rate'])}）"


def append_case(lines, row):
    describe_case(lines, row)
    if winner := row.get("winner"):
        lines.extend(("", clean_cell(f"最终选中 · {winner['provider']} · {winner['title']} / {winner['artist']} "
                                      f"· {winner.get('duration', '未知')}s · {winner['identity']}")))


def render(summary):
    phase, transport, guards = summary["results"], summary["transport"], summary["guard_issues"]
    total = phase["total"]
    lines = ["# NotchMuse Batch 1 3,600 首体检", "",
             f"五活跃源覆盖 3,600 首与五种原型，共 {total['evaluations']:,} 组评测，"
             "另有 3,600 条原始元数据配对控制。采集与回放的 21,600 条记录逐条一致。", "",
             "五种软件原型使用冻结的播放器元数据，经 macOS 正式解析、匹配和选择逻辑处理。"
             "命中要求带时轴歌词且候选录音元数据相容。歌词正文和时间轴准确性需要试听。"
             "汽水原型使用五个活跃源，汽水源未参与本次采集。", "",
             f"人声命中 **{total['hits']:,}/{total['vocals']:,}（{pct(total['hit_rate'])}）**。"
             f"五源证据齐全的人声评测为 {total['complete_source_vocals']:,} 组。语种按曲库标签统计。",
             "",
             f"全守卫 **{total['guard_false_matches']}/1,000（{pct(total['guard_false_matches']/total['guards'])}）观察到误配**，"
             f"其中可判定 {total['evaluable_guards']}，待判定 {total['unresolved_guards']}。"
             f"可判定守卫的误配率为 {pct(total['guard_false_match_rate'])}。",
             "纯音乐、钢琴和伴奏守卫只要显示带时轴歌词即计为误配。Live 守卫选中相容演出才计为正配。",
             "",
             "## 450 首抽样和全量按语种对照", "",
             "Round 2 列来自 `e523dc1` 已提交的 450 首对照表。抽样偏差用本轮的同一 450 首"
             "与其余 3,150 首比较。每首有多个原型，这些差异属于描述性数据。", "",
             "| 语种 | Round 2 450 首 | 本轮同一 450 首 | 其余 3,150 首 | 全量 | 抽样减其余 pp |",
             "|---|---:|---:|---:|---:|---:|"]
    for language, s in summary["sampling"].items():
        values = (fraction(s[key]) for key in ("round2_sample", "current_sample", "remainder", "full"))
        lines.append(f"| {language} | " + " | ".join(values) + f" | {s['sample_minus_remainder_pp']:+.1f} |")
    biggest = sorted(LANGUAGES, key=lambda lang: -summary["sampling"][lang]["sample_minus_remainder_pp"])[:2]
    gap = "、".join(f"{lang} {summary['sampling'][lang]['sample_minus_remainder_pp']:+.1f} pp" for lang in biggest)
    lines += ["", f"样本和其余曲库的最大差距为 {gap}。"]
    for key, heading in (("by_profile", "五种软件原型"), ("by_bucket", "七个曲库桶")):
        lines += ["", f"## {heading}", "", "| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |",
                  "|---|---:|---:|---:|---:|"]
        for name, result in phase[key].items():
            vocal = f"{result['hits']}/{result['vocals']}" if result["vocals"] else "—"
            guard = f"{result['guard_false_matches']}/{result['evaluable_guards']}" if result["guards"] else "—"
            lines.append(f"| {name} | {vocal} | {pct(result['hit_rate'])} | {guard} | {result['unresolved_guards']} |")
    lines += ["", "## 守卫按类型", "", "| 类型 | 总数 | 误配 | 待判定 | Live 正配 |", "|---|---:|---:|---:|---:|"]
    for kind, result in phase["guards_by_kind"].items():
        lines.append(f"| {kind} | {result['guards']} | {result['guard_false_matches']} | "
                     f"{result['unresolved_guards']} | {result['live_guard_hits']} |")
    lines += ["", "## 守卫异常逐条核查", ""]
    if not guards:
        lines.append("1,000 组均可判定，误配为 0。")
    else:
        false_ids = {row["canonical"]["id"] for row in guards if row["outcome"] == "guard_false_match"}
        lines += [f"误配涉及 {len(false_ids)} 首录音。" if false_ids else "下表列出全部待判定结果。", ""]
        lines += ["| id | 原型 | 守卫类型 | 原始标题 / 歌手 | 结果 | 来源和原因 |", "|---|---|---|---|---|---|"]
        for row in guards:
            raw = row["input"]
            evidence = []
            for provider in row["providers"]:
                issues = {request.get("error") or f"HTTP {request.get('status')}"
                          for request in provider["requests"] if request_issue(provider["name"], request)}
                detail = f" ({', '.join(sorted(issues))})" if issues else ""
                evidence.append(f"{provider['name']}={provider['status']}{detail}")
            winner = row.get("winner") or {}
            decision = (f"{winner['provider']} · {winner['title']} / {winner['artist']} "
                        f"· {winner.get('duration', '未知')}s / 曲库 {row['canonical']['duration']:.3f}s "
                        f"· {winner['lines']} 行 · {winner['identity']}" if winner else row["reason"])
            lines.append(f"| {raw['id']} | {row['profile']} | {row['canonical']['metadataSource'].split(':')[-1]} | "
                         f"{clean_cell(raw['title'])} / {clean_cell(raw['artist'])} | {row['outcome']} | "
                         f"{clean_cell(decision)} · {clean_cell(', '.join(evidence))} |")
    lines += ["", "## Top 5 可验证的收尾问题", "",
              "按原 450 首样本之外受影响的不同录音数排序。改善收益待回归实测。", ""]
    for index, problem in enumerate(summary["opportunities"], 1):
        profiles = "、".join(f"{name} {count}" for name, count in Counter(problem["profiles"]).most_common())
        languages = "、".join(f"{name} {count}" for name, count in Counter(problem["languages"]).most_common(3))
        lines.append(f"{index}. **{problem['reason']}** · {problem['recordings']} 首、{problem['cases']} 组。"
                     f"原样本外有 {problem['outside_sample_recordings']} 首、{problem['outside_sample_cases']} 组。"
                     f"{problem['finding']} 受影响原型为 {profiles}。最常见语种为 {languages}。")
    lines += ["", "## 失败根因", "", f"人声失败共 {phase['vocal_failures']} 组。",
              "", "| 根因 | 次数 | 占失败 | 子原因 |", "|---|---:|---:|---|"]
    for root, result in phase["roots"].items():
        if root == "guard_false_match":
            continue
        reasons = "、".join(f"{clean_cell(key)} {value}" for key, value in result["reasons"].most_common())
        lines.append(f"| {root} | {result['count']} | {pct(result['share'])} | {reasons} |")
    lines += ["", "### 未定根因的证据分层", "",
              "以下子类保留在原有 `unclassified` 分母中。匹配器判定针对原型输入，曲库对照判定针对原始元数据。", "",
              "| 观测证据 | 组数 | 上游判定 |", "|---|---:|---|"]
    for item in summary["unclassified_evidence"]:
        reasons = "、".join(f"{key} {count}" for key, count in item["reasons"].most_common())
        lines.append(f"| {item['description']} | {item['count']} | {reasons} |")
    lines += ["", "## 五源确认漏搜", "",
              "每项要求五个来源都有充分查询证据。这些数据反映已发出的查询。原始元数据控制列按不同录音统计。",
              "", "| 语种 | 原型确认漏搜 | 原始元数据确认漏搜 / 五源齐全录音 |", "|---|---:|---:|"]
    for language in LANGUAGES:
        control = phase["canonical_source_vacuum"][language]
        lines.append(f"| {language} | {phase['source_vacuum_observed'][language]} | "
                     f"{control['confirmed_query_misses']}/{control['complete_sources']} |")
    lines += ["", "## 来源贡献与独家命中", "",
              "移除贡献统计去掉该来源后失去的确认命中。独家命中表示只有该源提供相容带时轴候选。"
              "两项均以五源证据齐全的人声原型为分母。", "",
              "| 来源 | 选中并确认 | 移除贡献 | 独家命中 | 五源齐全分母 |", "|---|---:|---:|---:|---:|"]
    for name, p in phase["providers"].items():
        lines.append(f"| {name} | {p['selected']} | {p['required']}（{pct(p['required_rate'])}） | "
                     f"{p['exclusive_hits']}（{pct(p['exclusive_rate'])}） | {p['complete_source_vocals']} |")
    lines += ["", "按语种的分源贡献率、独家命中率和覆盖分母见 JSON。", "",
              "## HTTP 采集和回放核验", "",
              f"新增带凭证的上游请求 {transport['attempts']:,} 次，429 为 {transport['http_429']} 次，"
              f"5xx 为 {transport['http_429_5xx'] - transport['http_429']} 次。"
              f"零 429/5xx 门禁{'通过' if not transport['http_429_5xx'] else '未达到'}。", "",
              f"采集器按单调时钟控制同主机 {transport['per_host_interval_seconds']:.2f} 秒间隔，"
              f"最多 2 个在途。用系统时间戳重建 HTTP 凭证，原始峰值 {transport['peak_in_flight']}，"
              f"原始最短同主机间隔 {transport['minimum_observed_interval_seconds'] or 0:.3f} 秒。", ""]
    if (step := transport["clock_step"]) is not None:
        lines += [f"macOS `timed` 在 {step['local_time']} 将系统时钟回拨 {abs(step['adjust_seconds'])*1000:.3f} ms。"
                  "按系统时间戳重建出的在途峰值和间隔异常均集中在此次回拨附近。", ""]
    if transport["incidents"]:
        lines += ["| UTC | 主机 | 查询 | HTTP 错误 | 冻结的终态 |", "|---|---|---|---:|---:|"]
        for incident in transport["incidents"]:
            query = clean_cell(f"{incident['title']} / {incident['artist']}")
            lines.append(f"| {incident['utc']} | {incident['host']} | {query} | {incident['status']} | "
                         f"{incident['terminal_status'] or '无响应'} |")
        lines.append("")
    lines += [f"`{summary['replay_receipt']}`", "",
              "六个分片依次落盘，每片 600 首。复现命令从仓库根目录执行，续跑时沿用首次编译的同一二进制。", "",
              "```sh",
              "mkdir -p .build/batch1-3600",
              "scripts/run_7platform_benchmark.sh --build-only .build/batch1-3600/benchmark",
              "python3 -Bu scripts/run_batch1_3600.py --benchmark .build/batch1-3600/benchmark",
              "python3 -B scripts/report_batch1_3600.py",
              "```", "", "## 失败样本", "",
              "每类最多列 10 首不同录音。样本不足时只展示实际案例。"]
    for root, result in phase["roots"].items():
        if not result["examples"] or root == "guard_false_match":
            continue
        lines.extend(("", f"### {root}"))
        for row in result["examples"]:
            append_case(lines, row)
    lines.extend(("", "## Top 5 共性问题的补充样本"))
    for finding in summary["opportunities"]:
        lines.extend(("", f"### {finding['reason']}"))
        for row in finding["examples"]:
            append_case(lines, row)
    lines.extend(("", "## 未定根因的补充样本"))
    for item in summary["unclassified_evidence"]:
        lines.extend(("", f"### {item['key']}"))
        for row in item["examples"]:
            append_case(lines, row)
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--work", type=Path, default=ROOT / ".build/batch1-3600")
    parser.add_argument("--cache", type=Path, default=ROOT / ".build/lyrics-4000/http")
    parser.add_argument("--output", type=Path, default=ROOT / "docs/benchmarks")
    args = parser.parse_args()
    compact, guard_issues, receipt = verify_replay(args.work)
    sample_ids, before = previous_sample()
    summary = dict(results=summarize(compact, ACTIVE_SOURCES), sampling=sampling(compact, sample_ids, before),
                   transport=transport_audit(args.work, args.cache), opportunities=opportunities(compact, sample_ids),
                   guard_issues=guard_issues, replay_receipt=receipt, unclassified_evidence=triage_unclassified(compact))
    total = summary["results"]["total"]
    if (total["evaluations"], total["vocals"], total["guards"]) != (18000, 17000, 1000):
        raise ValueError(f"Unexpected denominators {total}")
    roots = summary["results"]["roots"]
    if sum(value["count"] for key, value in roots.items() if key != "guard_false_match") != summary["results"]["vocal_failures"]:
        raise ValueError("Vocal failure categories do not cover every failure once")
    if len(guard_issues) != total["guard_false_matches"] + total["unresolved_guards"]:
        raise ValueError("Guard exceptions do not reconcile with the aggregate")
    if sum(item["count"] for item in summary["unclassified_evidence"]) != roots["unclassified"]["count"]:
        raise ValueError("Unclassified evidence groups do not reconcile")
    hydrate_examples([*roots.values(), *summary["opportunities"], *summary["unclassified_evidence"]],
                     args.work / "replay.jsonl")
    args.output.mkdir(parents=True, exist_ok=True)
    (args.output / "batch1_3600_audit_report.md").write_text(render(summary), encoding="utf-8")
    (args.output / "batch1_3600_summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
