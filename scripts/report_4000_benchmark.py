#!/usr/bin/env python3
"""Summarize frozen Round 1 observations and expose incomplete coverage."""
import argparse
import csv
import hashlib
import json
from collections import Counter, defaultdict
from pathlib import Path

from build_4000_fixtures import PROFILES, TARGETS

ACTIVE_SOURCES = ("LRCLIB", "NetEase", "LRCMux", "QQ", "Kugou")
SOURCES = (*ACTIVE_SOURCES, "Soda")
LIVE_450_BUCKETS = dict(chinese=113, western=112, japan=62, korea=44, southeast_asia=56, europe=38, guard=25)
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
    with path.open(encoding="utf-8") as file:
        rows = [json.loads(line) for line in file if line.strip()]
    keys = [(row["canonical"]["id"], row["profile"]) for row in rows]
    if len(keys) != len(set(keys)):
        raise ValueError(f"Duplicate recording/profile keys in {path}")
    return rows


def unavailable(provider):
    return (provider["status"] not in ("empty", "candidate") or any(
        request.get("error") or (request.get("status") != 200 and not
                                 (provider["name"] == "LRCMux" and request.get("status") == 404))
        for request in provider["requests"]))


def full_evidence(row, sources):
    providers = {provider["name"]: provider for provider in row["providers"]}
    return all(name in providers and not unavailable(providers[name]) for name in sources)


def ratio(n, d):
    return n / d if d else None


def metrics(rows, sources):
    guards = [r for r in rows if r["canonical"]["bucket"] == "guard"]
    vocals = [r for r in rows if r["canonical"]["bucket"] != "guard"]
    hits = sum(r["outcome"] == "hit" for r in vocals)
    wrong = sum(r["outcome"] == "wrong_or_unverified_selection" for r in vocals)
    false_matches = sum(r["outcome"] == "guard_false_match" for r in guards)
    known_guards = sum(r["outcome"] != "guard_unresolved" for r in guards)
    return dict(evaluations=len(rows), hits=hits, vocals=len(vocals), hit_rate=ratio(hits, len(vocals)),
                wrong_or_unverified=wrong, complete_source_vocals=sum(full_evidence(row, sources) for row in vocals),
                guard_false_matches=false_matches, guards=len(guards), evaluable_guards=known_guards,
                unresolved_guards=len(guards) - known_guards,
                guard_false_match_rate=ratio(false_matches, known_guards),
                live_guard_hits=sum(r["outcome"] == "guard_live_hit" for r in guards))


def groups(rows, group, sources, labels=()):
    by_group = {label: [] for label in labels}
    for row in rows:
        by_group.setdefault(group(row), []).append(row)
    return {key: metrics(pool, sources) for key, pool in by_group.items()}


def source_contributions(rows, sources):
    vocals = [row for row in rows if row["canonical"]["bucket"] != "guard"]
    complete = [row for row in vocals if full_evidence(row, sources)]
    result = {}
    for name in sources:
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
                            complete_source_vocals=len(complete), required=required,
                            required_rate=ratio(required, len(complete)), exclusive_hits=exclusive,
                            exclusive_rate=ratio(exclusive, len(complete)))
    return result


def examples_for(rows, limit=15):
    # Alternate reason/language/profile strata so common file-name cases do not
    # crowd out rare matcher and selection reasons.
    strata = defaultdict(list)
    for row in rows:
        strata[(row["reason"], row["canonical"]["language"], row["profile"])].append(row)
    variants = sorted(strata, key=lambda key: (len(strata[key]), key))
    seen, result = set(), []
    while variants and len(result) < limit:
        for key in variants:
            pool = strata[key]
            while pool and pool[-1]["canonical"]["id"] in seen:
                pool.pop()
            if pool:
                row = pool.pop()
                seen.add(row["canonical"]["id"])
                result.append(row)
            if len(result) == limit:
                break
        variants = [key for key in variants if strata[key]]
    return result


def summarize(rows, sources=SOURCES):
    outputs = sorted((row for row in rows if row["profile"] in PROFILES),
                     key=lambda row: (row["canonical"]["id"], row["profile"]))
    by_root = defaultdict(list)
    for row in outputs:
        root = row.get("root")
        if root is not None and (row["canonical"]["bucket"] != "guard" or row["outcome"] == "guard_false_match"):
            by_root[root].append(row)
    vocal_failures = sum(row["canonical"]["bucket"] != "guard" and row["outcome"] != "hit" for row in outputs)
    languages = sorted({row["canonical"]["language"] for row in outputs})
    by_language = {language: [row for row in outputs if row["canonical"]["language"] == language]
                   for language in languages}
    canonical = [row for row in rows if row["profile"] == "canonical"]
    canonical_vocals = [row for row in canonical if row["canonical"]["bucket"] != "guard"]
    canonical_by_language = {language: [r for r in canonical_vocals if r["canonical"]["language"] == language]
                             for language in languages}
    return dict(
        recordings=len({row["canonical"]["id"] for row in outputs}),
        active_sources=sources,
        total=metrics(outputs, sources),
        by_bucket=groups(outputs, lambda row: row["canonical"]["bucket"], sources),
        by_language=groups(outputs, lambda row: row["canonical"]["language"], sources, languages),
        by_profile=groups(outputs, lambda row: row["profile"], sources, PROFILES),
        soda_special_by_profile=groups([row for row in outputs if row["canonical"]["bucket"] == "soda_special"],
                                      lambda row: row["profile"], sources),
        guards_by_kind=groups([row for row in outputs if row["canonical"]["bucket"] == "guard"],
                              lambda row: row["canonical"]["metadataSource"].split(":")[-1], sources),
        vocal_failures=vocal_failures,
        roots={root: dict(count=len(by_root[root]),
                          share=ratio(len(by_root[root]), vocal_failures) if root != "guard_false_match" else None,
                          reasons=Counter(row["reason"] for row in by_root[root]), examples=examples_for(by_root[root]))
               for root in ROOTS},
        providers=source_contributions(outputs, sources),
        providers_by_language={language: source_contributions(pool, sources) for language, pool in by_language.items()},
        source_vacuum_observed={language: sum(row.get("root") == "source_miss" for row in pool)
                                for language, pool in by_language.items()},
        soda_probe=Counter(provider["status"] for row in outputs for provider in row["providers"] if provider["name"] == "Soda"),
        canonical_source_vacuum={language: dict(
            recordings=len(pool), complete_sources=sum(full_evidence(row, sources) for row in pool),
            confirmed_query_misses=sum(row.get("root") == "source_miss" for row in pool))
            for language, pool in canonical_by_language.items()},
        canonical=metrics(canonical, sources),
    )


def pct(value):
    return "—" if value is None else f"{value:.1%}"


def fraction(count, total):
    return f"{count}/{total}" if total else "—"


def table(lines, section, data):
    lines += ["", f"## {section}", "",
              "| 分层 | 人声确认命中 / 已评测 | 命中率 | 人生活跃源齐全 | 守卫误配 / 可判定 | 守卫误配率 | 守卫待判定 | Live 正配 |",
              "|---|---:|---:|---:|---:|---:|---:|---:|"]
    for key, x in data.items():
        lines.append(f"| {key} | {fraction(x['hits'], x['vocals'])} | {pct(x['hit_rate'])} | {x['complete_source_vocals']} | "
                     f"{fraction(x['guard_false_matches'], x['evaluable_guards'])} | {pct(x['guard_false_match_rate'])} | "
                     f"{x['unresolved_guards']} | {x['live_guard_hits']} |")


def clean_cell(text):
    return " ".join(str(text).splitlines()).replace("|", r"\|").replace("\t", " ")


def describe_case(lines, row):
    raw = row["input"]
    lines += ["", f"**{clean_cell(raw['id'])} · {clean_cell(row['player'])}** · `{clean_cell(row['reason'])}`", "",
              f"输入 · {clean_cell(raw['title'])} / {clean_cell(raw['artist'])} / {clean_cell(raw['album'])} / {raw['duration']:.3f}s"]
    if (normalized := row.get("normalized")) is not None:
        lines.append(f"清洗后 · {clean_cell(normalized['title'])} / {clean_cell(normalized['artist'])} / "
                     f"{clean_cell(normalized['album'])} / {normalized['duration']:.3f}s")
    if not row["providers"]:
        lines += ["", "播放器适配器未产生曲目，未调用歌词来源。"]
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
             "快照模式运行生产播放器解析、生产来源适配器、TrackMatcher 和 LyricsSelection。"
             "纳入决策的来源全部收集，播放时限与提前结束策略未纳入。"
             "Canonical 是未污染输入的配对控制，不计入五个原型分母。"
             "HTTP 快照路径使用 `v2/<key>.plist`，逐次尝试的原始正文、响应头和状态留在本地缓存。",
             "",
             "纯音乐、钢琴和伴奏收到任何带时轴歌词均算误配。Live 守卫只有被替换成不相容录音时才算误配。"
             "守卫缺少充分证据时单独保留为待判定。"
             "缺包、解析异常和限流均占用评测分母，需结合活跃源齐全列看待命中率。", "",
             "## 样本配额", "",
             "| 桶 | 目标 | 已冻结曲库 | 实弹清单 |", "|---|---:|---:|---:|"]
    for bucket, target in TARGETS.items():
        lines.append(f"| {bucket} | {target} | {summary['catalog_buckets'].get(bucket, 0)} | "
                     f"{summary['live_buckets'].get(bucket, 0)} |")
    if summary["baseline_450"]:
        lines += ["", "## 复跑 450 首实弹及验收", "",
                  "同一主机 0.81 秒启动间隔，最多 2 个在途请求。不同主机独立等待。"
                  "重复 HTTP 请求复用磁盘快照或加入在途请求。请求参数会影响候选，参与复用键比较。"
                  "单源连续 5 次空 HTTP 200 后保留探测证据，剩余请求标记 `geo_or_empty_blocked`。", "",
                  "```sh",
                  "mkdir -p .build/lyrics-4000/live450",
                  "(",
                  "set -e",
                  "for mode in capture replay; do",
                  '  scripts/run_7platform_benchmark.sh --round1 --mode "$mode" --source-scope active-five \\',
                  "    --catalog scripts/fixtures/benchmark_partial_live.tsv \\",
                  "    --profiles scripts/fixtures/benchmark_profiles_partial.tsv --http-cache .build/lyrics-4000/http \\",
                  '    --rows ".build/lyrics-4000/live450/$mode.jsonl" --interval 0.81 --concurrency 2 --workers 12 \\',
                  '    > ".build/lyrics-4000/live450/$mode.log" 2>&1',
                  "done",
                  "python3 -B scripts/report_4000_benchmark.py --baseline-450 \\",
                  "  --catalog scripts/fixtures/benchmark_partial_catalog.tsv --live-catalog scripts/fixtures/benchmark_partial_live.tsv \\",
                  "  --live-rows .build/lyrics-4000/live450/capture.jsonl --replay-rows .build/lyrics-4000/live450/replay.jsonl \\",
                  "  --capture-log .build/lyrics-4000/live450/capture.log --replay-log .build/lyrics-4000/live450/replay.log \\",
                  "  --output docs/benchmarks",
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
        if phase["soda_special_by_profile"]:
            table(lines, f"{name} 汽水专项分原型", phase["soda_special_by_profile"])
        table(lines, f"{name} 守卫分类型", phase["guards_by_kind"])
        lines.extend(["", f"## {name} 失败根因", "",
                      "`source_miss` 要求纳入决策的活跃源均完成且观测到的查询未提供相容候选。"
                      "该结论仅针对本次查询。其他来源不可用时，任务仍可记录已观测到的匹配或选择拒绝。",
                      "",
                      "| 根因 | 次数 | 占人声失败 | 子原因 |",
                      "|---|---:|---:|---|"])
        for root, x in phase["roots"].items():
            reasons = ", ".join(f"{clean_cell(k)} × {v}" for k, v in x["reasons"].most_common())
            lines.append(f"| {root} | {x['count']} | {pct(x['share'])} | {reasons} |")
        lines += ["", f"## {name} 来源贡献", "",
                  "候选数和选中数按已观测证据汇总。移除贡献按移除该源后失去确认命中计数。"
                  "独家命中表示活跃源证据齐全且只有该源提供相容带时轴候选。分语种明细和每次请求的快照键见 summary.json。", "",
                  "| 源 | 状态计数 | 相容候选 | 赢家 | 已观测移除贡献 | 活跃源齐全移除贡献 | 活跃源齐全独家命中 |",
                  "|---|---|---:|---:|---:|---:|---:|"]
        for source, x in phase["providers"].items():
            status = ", ".join(f"{k} {v}" for k, v in x["statuses"].most_common())
            lines.append(f"| {source} | {status} | {x['compatible_candidates']} | {x['selected']} | "
                         f"{x['required_with_observed_sources']} | {x['required']} ({pct(x['required_rate'])}) | "
                         f"{x['exclusive_hits']} ({pct(x['exclusive_rate'])}) |")
        if len(phase["active_sources"]) == 5:
            soda = ", ".join(f"{key} {value}" for key, value in phase["soda_probe"].most_common())
            lines += ["", f"汽水探测状态 · {soda}。采用五活跃源计算命中和贡献。", "",
                      "| 语种 | 原型活跃源齐全评测 | 原型确认漏搜 | 原始元数据确认漏搜 / 齐全录音 |",
                      "|---|---:|---:|---:|"]
            for language, count in phase["source_vacuum_observed"].items():
                control = phase["canonical_source_vacuum"][language]
                lines.append(f"| {language} | {phase['by_language'][language]['complete_source_vocals']} | {count} | "
                             f"{fraction(control['confirmed_query_misses'], control['complete_sources'])} |")
            names = phase["active_sources"]
            lines += ["", "每格依次为该源的移除贡献率与独家命中率，分母为该语种活跃源齐全的人声评测。", "",
                      "| 语种 | " + " | ".join(names) + " |", "|---" + "|---:" * len(names) + "|"]
            for language, providers in phase["providers_by_language"].items():
                cells = [f"{pct(providers[source]['required_rate'])} / {pct(providers[source]['exclusive_rate'])}"
                         for source in names]
                lines.append(f"| {language} | " + " | ".join(cells) + " |")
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
    parser.add_argument("--baseline-450", action="store_true")
    parser.add_argument("--capture-log", type=Path)
    parser.add_argument("--replay-log", type=Path)
    parser.add_argument("--transport-audit", type=Path)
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
    transport = {}
    if args.baseline_450:
        if (not covers(live, live_ids) or not covers(replay, live_ids) or len(live_ids) != len(live_catalog)
                or dict(Counter(row["bucket"] for row in live_catalog)) != LIVE_450_BUCKETS
                or not live_ids <= catalog_ids):
            parser.error("450 baseline requires the exact seven frozen quotas and complete capture/replay rows")
        outcome_fields = ("outcome", "winner", "normalized", "root", "reason", "selectionRejections",
                          "potentialSources", "requiredSources", "providers")
        def results(rows):
            return {(row["canonical"]["id"], row["profile"]): tuple(row.get(key) for key in outcome_fields)
                    for row in rows}
        if results(live) != results(replay):
            parser.error("Capture and replay decisions or provider evidence differ")
        if any(any(p["status"] == "missing_snapshot" or any(r.get("error") == "missing_snapshot" for r in p["requests"])
                   for p in row["providers"]) for row in replay):
            parser.error("Replay produced missing snapshots")
        for label, path in (("capture", args.capture_log), ("replay", args.replay_log)):
            if not path:
                parser.error(f"450 baseline requires the {label} transport log")
            status = [line for line in path.read_text().splitlines() if line.startswith("Snapshot HTTP network=")]
            if not status:
                parser.error(f"Missing transport summary in {path}")
            transport[label] = status[-1]
        if not transport["replay"].startswith("Snapshot HTTP network=0 ") or " missing=0 " not in transport["replay"]:
            parser.error("Replay contacted the network or missed snapshots")
        keys = [request["key"] for row in live for provider in row["providers"] for request in provider["requests"]]
        transport["request_references"] = len(keys)
        transport["unique_request_keys"] = len(set(keys))
        transport["rows_sha256"] = {mode: hashlib.sha256(path.read_bytes()).hexdigest()
                                    for mode, path in (("capture", args.live_rows), ("replay", args.replay_rows))}
        if args.transport_audit:
            transport["audit"] = json.loads(args.transport_audit.read_text(encoding="utf-8"))
        phases = {"450 首分层实弹": summarize(live, ACTIVE_SOURCES)}
        status = "450 首分层实弹正式基线完成，快照回放逐条相符"
    else:
        complete_transport = all(full_evidence(row, SOURCES) or not row.get("normalized") for row in live + replay)
        phases = {"500 首实弹": summarize(live), "4000 首离线回放": summarize(replay)}
        status = ("全量完成" if full and complete_transport else
                  "全量覆盖，部分来源响应异常" if full else "未完成全量基线")
    if args.pilot_rows:
        phases["小样验证"] = summarize(jsonl(args.pilot_rows))
    summary = dict(status=status, baseline_450=args.baseline_450, transport=transport,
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
