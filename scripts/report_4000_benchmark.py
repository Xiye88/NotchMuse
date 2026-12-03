#!/usr/bin/env python3
"""Summarize frozen Round 1 observations and expose incomplete coverage."""
import argparse
import csv
import hashlib
import json
from collections import Counter, defaultdict
from pathlib import Path

from build_4000_fixtures import PROFILES, TARGETS

SOURCES = ("LRCLIB", "NetEase", "LRCMux", "QQ", "Kugou", "Soda")
ROOTS = ("source_miss", "matcher_reject", "selection_reject", "dirty_metadata",
         "network_or_ratelimit", "provider_response_error", "snapshot_missing",
         "unclassified", "guard_false_match")


def tsv(path):
    if path is None:
        return []
    with path.open(encoding="utf-8", newline="") as file:
        return list(csv.DictReader(file, delimiter="\t", quoting=csv.QUOTE_NONE))


def jsonl(path):
    if path is None:
        return []
    rows = [json.loads(line) for line in path.read_text(encoding="utf-8").splitlines() if line]
    keys = [(row["canonical"]["id"], row["profile"]) for row in rows]
    if len(keys) != len(set(keys)):
        raise ValueError(f"Duplicate recording/profile keys in {path}")
    return rows


def unavailable(provider):
    return (provider["status"] not in ("empty", "candidate") or any(
        request.get("error") or (request.get("status") != 200 and not
                                 (provider["name"] == "LRCMux" and request.get("status") == 404))
        for request in provider["requests"]))


def full_evidence(row):
    return len(row["providers"]) == len(SOURCES) and not any(map(unavailable, row["providers"]))


def ratio(n, d):
    return n / d if d else None


def metrics(rows):
    guards = [r for r in rows if r["canonical"]["bucket"] == "guard"]
    vocals = [r for r in rows if r["canonical"]["bucket"] != "guard"]
    hits = sum(r["outcome"] == "hit" for r in vocals)
    wrong = sum(r["outcome"] == "wrong_or_unverified_selection" for r in vocals)
    false_matches = sum(r["outcome"] == "guard_false_match" for r in guards)
    known_guards = sum(r["outcome"] != "guard_unresolved" for r in guards)
    return dict(evaluations=len(rows), hits=hits, vocals=len(vocals), hit_rate=ratio(hits, len(vocals)),
                wrong_or_unverified=wrong, six_source_vocals=sum(map(full_evidence, vocals)),
                guard_false_matches=false_matches, guards=len(guards), evaluable_guards=known_guards,
                unresolved_guards=len(guards) - known_guards,
                guard_false_match_rate=ratio(false_matches, known_guards),
                live_guard_hits=sum(r["outcome"] == "guard_live_hit" for r in guards))


def groups(rows, group, labels=()):
    by_group = {label: [] for label in labels}
    for row in rows:
        by_group.setdefault(group(row), []).append(row)
    return {key: metrics(pool) for key, pool in by_group.items()}


def source_contributions(rows):
    vocals = [row for row in rows if row["canonical"]["bucket"] != "guard"]
    complete = [row for row in vocals if full_evidence(row)]
    result = {}
    for name in SOURCES:
        statuses = Counter(p["status"] for row in rows for p in row["providers"] if p["name"] == name)
        candidates = sum(name in row["potentialSources"] for row in vocals)
        selected = sum(row["outcome"] == "hit" and row["winner"]["provider"] == name for row in vocals)
        required = sum(name in row["requiredSources"] for row in complete)
        exclusive = sum(row["outcome"] == "hit" and row["potentialSources"] == [name] for row in complete)
        observed_required = sum(name in row["requiredSources"] for row in vocals)
        observed_exclusive = sum(row["outcome"] == "hit" and row["potentialSources"] == [name] for row in vocals)
        result[name] = dict(statuses=statuses, compatible_candidates=candidates, selected=selected,
                            required_with_observed_sources=observed_required,
                            exclusive_with_observed_sources=observed_exclusive,
                            six_source_vocals=len(complete), required=required,
                            required_rate=ratio(required, len(complete)), exclusive_hits=exclusive,
                            exclusive_rate=ratio(exclusive, len(complete)))
    return result


def summarize(rows):
    outputs = [row for row in rows if row["profile"] in PROFILES]
    examples = defaultdict(list)
    root_counts = Counter()
    reason_counts = defaultdict(Counter)
    seen = defaultdict(set)
    for row in outputs:
        root = row.get("root")
        if root is None or (row["canonical"]["bucket"] == "guard" and row["outcome"] != "guard_false_match"):
            continue
        root_counts[root] += 1
        reason_counts[root][row["reason"]] += 1
        identifier = row["canonical"]["id"]
        if len(examples[root]) < 20 and identifier not in seen[root]:
            seen[root].add(identifier)
            examples[root].append(row)
    vocal_failures = sum(row["canonical"]["bucket"] != "guard" and row["outcome"] != "hit" for row in outputs)
    languages = sorted({row["canonical"]["language"] for row in outputs})
    return dict(
        recordings=len({row["canonical"]["id"] for row in outputs}),
        total=metrics(outputs),
        by_bucket=groups(outputs, lambda row: row["canonical"]["bucket"], TARGETS),
        by_language=groups(outputs, lambda row: row["canonical"]["language"], languages),
        by_profile=groups(outputs, lambda row: row["profile"], PROFILES),
        soda_special_by_profile=groups([row for row in outputs if row["canonical"]["bucket"] == "soda_special"],
                                      lambda row: row["profile"], PROFILES),
        guards_by_kind=groups([row for row in outputs if row["canonical"]["bucket"] == "guard"],
                              lambda row: row["canonical"]["metadataSource"].split(":")[-1]),
        vocal_failures=vocal_failures,
        roots={root: dict(count=root_counts[root],
                          share=ratio(root_counts[root], vocal_failures) if root != "guard_false_match" else None,
                          reasons=reason_counts[root], examples=examples[root]) for root in ROOTS},
        providers=source_contributions(outputs),
        providers_by_language={language: source_contributions([row for row in outputs
                              if row["canonical"]["language"] == language]) for language in languages},
        source_vacuum_observed={language: sum(row.get("root") == "source_miss" for row in outputs
                                if row["canonical"]["language"] == language) for language in languages},
        canonical=metrics([row for row in rows if row["profile"] == "canonical"]),
    )


def pct(value):
    return "—" if value is None else f"{value:.1%}"


def table(lines, section, data):
    lines += ["", f"## {section}", "",
              "| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |",
              "|---|---:|---:|---:|---:|---:|---:|"]
    for key, x in data.items():
        lines.append(f"| {key} | {x['hits']}/{x['vocals']} | {pct(x['hit_rate'])} | {x['six_source_vocals']} | "
                     f"{x['guard_false_matches']}/{x['evaluable_guards']} | {pct(x['guard_false_match_rate'])} | {x['live_guard_hits']} |")


def clean_cell(text):
    return str(text).replace("|", r"\|").replace("\n", " ").replace("\r", " ")


def describe_case(lines, row):
    raw = row["input"]
    lines += ["", f"**{clean_cell(raw['id'])} · {clean_cell(row['player'])}** · `{clean_cell(row['reason'])}`", "",
              f"输入 · {clean_cell(raw['title'])} / {clean_cell(raw['artist'])} / {clean_cell(raw['album'])} / {raw['duration']:.3f}s"]
    if (normalized := row.get("normalized")) is not None:
        lines.append(f"清洗后 · {clean_cell(normalized['title'])} / {clean_cell(normalized['artist'])} / "
                     f"{clean_cell(normalized['album'])} / {normalized['duration']:.3f}s")
    if not row["providers"]:
        lines += ["", "播放器适配器未产生曲目，六个来源未调用。"]
        return
    lines += ["", "| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |", "|---|---|---|---|"]
    for provider in row["providers"]:
        candidates = []
        for candidate in provider["ranked"][:5]:
            artists = "/".join(candidate["artists"])
            candidates.append(f"{candidate['title']} / {artists} · {candidate['durationMs'] / 1000:g}s · {candidate['reason']}")
        if not candidates and (selected := provider.get("candidate")):
            candidates.append(f"{selected['title']} / {selected['artist']} · {selected.get('duration', '未知')}s · {selected['identity']}")
        if not candidates:
            raw = [c for request in provider["requests"] for c in request.get("searchCandidates", []) if c.get("title")]
            candidates = [f"{candidate['title']} / {candidate.get('artist', '')} · 搜索候选" for candidate in raw[:5]]
        name = provider["name"]
        lines.append(f"| {name} | {provider['status']} | {clean_cell('；'.join(candidates))} | "
                     f"{clean_cell(row['selectionRejections'].get(name, ''))} |")


def markdown(summary, notes):
    lines = ["# NotchMuse 歌词匹配 Round 1 基线", "",
             f"状态 **{summary['status']}**", "",
             *[f"- {note}" for note in notes],
             "",
             "人声命中按产出带时轴歌词且候选与曲库标题、歌手、版本及时长相容，或汽水原生 ID 相同统计。"
             "元数据相容属于代理指标，仍需核验录音、歌词语言与时间轴。语种标签来自艺人或市场分层。",
             "",
             "快照模式运行生产播放器解析、六个生产来源适配器、TrackMatcher 和 LyricsSelection。"
             "六源收集等待所有来源完成，播放时限与提前结束策略未纳入。"
             "Canonical 是未污染输入的配对控制，不计入五个原型分母。"
             "HTTP 快照路径使用 `v2/<key>.plist`，逐次尝试的原始正文、响应头和状态留在本地缓存。",
             "",
             "纯音乐、钢琴和伴奏收到任何带时轴歌词均算误配。Live 守卫只有被替换成不相容录音时才算误配。"
             "守卫缺少充分证据时单独保留为待判定。"
             "缺包、解析异常和限流均占用评测分母，需结合六源完整列看待命中率。", "",
             "## 样本配额", "",
             "| 桶 | 目标 | 已冻结曲库 | 实弹清单 |", "|---|---:|---:|---:|"]
    for bucket, target in TARGETS.items():
        lines.append(f"| {bucket} | {target} | {summary['catalog_buckets'].get(bucket, 0)} | "
                     f"{summary['live_buckets'].get(bucket, 0)} |")
    lines += ["", "## 复跑命令", "",
              "曲库构建返回 0 后会生成 4,000 首主清单、500 首实弹清单和五个原型的输入。"
              "配额不足时返回 2 并写入本地缓存下的 partial-fixtures。"
              "运行同一条 capture 命令会复用已完成请求并接着冻结缓存缺失项。"
              "上游恢复后使用 `--retry-failures yes` 重新采集失败项。", "",
              "```sh",
              "python3 -B scripts/build_4000_fixtures.py && (",
              "  set -e",
              "  cache=.build/lyrics-4000/http-full",
              "  profiles=scripts/fixtures/benchmark_profiles.tsv",
              "  run=scripts/run_7platform_benchmark.sh",
              "  live=scripts/fixtures/benchmark_500_live.tsv",
              "  catalog=scripts/fixtures/benchmark_4000_catalog.tsv",
              "  $run --round1 --mode capture --catalog $live --profiles $profiles --http-cache $cache --rows .build/lyrics-4000/live.jsonl",
              "  $run --round1 --mode capture --catalog $catalog --profiles $profiles --http-cache $cache --rows .build/lyrics-4000/capture.jsonl",
              "  $run --round1 --mode replay --catalog $catalog --profiles $profiles --http-cache $cache --rows .build/lyrics-4000/replay.jsonl",
              "  python3 -B scripts/report_4000_benchmark.py --catalog $catalog --live-catalog $live \\",
              "    --live-rows .build/lyrics-4000/live.jsonl --replay-rows .build/lyrics-4000/replay.jsonl --output docs/benchmarks",
              ")",
              "```"]
    if summary["opportunities"]:
        lines += ["", "## Round 2 候选方向", ""]
        lines.extend(f"{index}. {item}" for index, item in enumerate(summary["opportunities"], 1))
    for name, phase in summary["phases"].items():
        lines.extend(["", f"## {name} 覆盖", "",
                      f"观测 {phase['recordings']} 首、{phase['total']['evaluations']} 个原型评测。"
                      f"人声未命中或选择不相容共 {phase['vocal_failures']} 个。"
                      f"守卫待判定 {phase['total']['unresolved_guards']} 个。"])
        table(lines, f"{name} 分桶", phase["by_bucket"])
        table(lines, f"{name} 分语种", phase["by_language"])
        table(lines, f"{name} 分软件原型", phase["by_profile"])
        table(lines, f"{name} 汽水专项分原型", phase["soda_special_by_profile"])
        table(lines, f"{name} 守卫分类型", phase["guards_by_kind"])
        lines.extend(["", f"## {name} 失败根因", "",
                      "`source_miss` 要求六源完成且观测到的查询未提供相容候选。"
                      "该结论仅针对本次查询。其他来源不可用时，任务仍可记录已观测到的匹配或选择拒绝。",
                      "",
                      "| 根因 | 次数 | 占人声失败 | 子原因 |",
                      "|---|---:|---:|---|"])
        for root, x in phase["roots"].items():
            reasons = ", ".join(f"{k} × {v}" for k, v in x["reasons"].most_common())
            lines.append(f"| {root} | {x['count']} | {pct(x['share'])} | {reasons} |")
        lines += ["", f"## {name} 来源贡献", "",
                  "候选数和选中数按已观测证据汇总。移除贡献按移除该源后失去确认命中计数。"
                  "独家命中表示六源证据完整且只有该源提供相容带时轴候选。分语种明细和每次请求的快照键见 summary.json。", "",
                  "| 源 | 状态计数 | 相容候选 | 赢家 | 已观测移除贡献 | 六源完整移除贡献 | 六源完整独家命中 |",
                  "|---|---|---:|---:|---:|---:|---:|"]
        for source, x in phase["providers"].items():
            status = ", ".join(f"{k} {v}" for k, v in x["statuses"].most_common())
            lines.append(f"| {source} | {status} | {x['compatible_candidates']} | {x['selected']} | "
                         f"{x['required_with_observed_sources']} | {x['required']} ({pct(x['required_rate'])}) | "
                         f"{x['exclusive_hits']} ({pct(x['exclusive_rate'])}) |")
        for root, x in phase["roots"].items():
            if not x["examples"]:
                continue
            lines += ["", f"### {name} 样本 · {root}", "",
                      f"下列 {len(x['examples'])} 首按录音去重。Markdown 每源显示前五个匹配候选，"
                      "其余结构化证据见 summary.json 和本地 JSONL。"]
            for row in x["examples"]:
                describe_case(lines, row)
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--catalog", type=Path)
    parser.add_argument("--live-catalog", type=Path)
    parser.add_argument("--live-rows", type=Path)
    parser.add_argument("--replay-rows", type=Path)
    parser.add_argument("--pilot-rows", type=Path)
    parser.add_argument("--note", action="append", default=[])
    parser.add_argument("--opportunity", action="append", default=[])
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    catalog, live_catalog = tsv(args.catalog), tsv(args.live_catalog)
    catalog_buckets = Counter(row["bucket"] for row in catalog)
    catalog_ids = {row["id"] for row in catalog}
    live_ids = {row["id"] for row in live_catalog}
    live = jsonl(args.live_rows)
    replay = jsonl(args.replay_rows)

    def covers(rows, target):
        expected = {(identifier, profile) for identifier in target for profile in (*PROFILES, "canonical")}
        return bool(expected) and {(r["canonical"]["id"], r["profile"]) for r in rows} == expected

    full = (catalog_buckets == TARGETS and len(catalog_ids) == 4000 and len(live_ids) == len(live_catalog) == 500
            and live_ids <= catalog_ids and covers(live, live_ids) and covers(replay, catalog_ids))
    complete_transport = all(full_evidence(row) or not row.get("normalized") for row in live + replay)
    phases = {"500 首实弹": summarize(live), "4000 首离线回放": summarize(replay)}
    if args.pilot_rows:
        phases["小样验证"] = summarize(jsonl(args.pilot_rows))
    summary = dict(status="全量完成" if full and complete_transport else
                   "全量覆盖，部分来源响应异常" if full else "未完成全量基线",
                   catalog_records=len(catalog), catalog_buckets=catalog_buckets,
                   live_records=len(live_catalog), live_buckets=Counter(row["bucket"] for row in live_catalog),
                   fixture_sha256={str(p.name): hashlib.sha256(p.read_bytes()).hexdigest()
                                   for p in (args.catalog, args.live_catalog) if p},
                   phases=phases, notes=args.note, opportunities=args.opportunity)
    args.output.mkdir(parents=True, exist_ok=True)
    (args.output / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    (args.output / "lyrics_4000_baseline_report.md").write_text(markdown(summary, args.note), encoding="utf-8")


if __name__ == "__main__":
    main()
