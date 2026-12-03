#!/usr/bin/env python3
"""Verify the paired 450-recording benchmark and emit its recording-level diff."""
import argparse
import csv
import hashlib
import json
import sys
from collections import Counter
from pathlib import Path

from build_4000_fixtures import PROFILES
from report_4000_benchmark import ACTIVE_SOURCES, LIVE_450_BUCKETS, jsonl, summarize


def keyed(path):
    return {(row["canonical"]["id"], row["profile"]): row for row in jsonl(path)}


def rate(hits, total):
    return f"{hits}/{total} ({hits / total:.1%})" if total else "—"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("before", "after", "capture", "stage123", "capture-log", "replay-log", "transport-audit"):
        parser.add_argument(f"--{name}", type=Path, required=name != "stage123")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    before, capture, after = (keyed(path) for path in (args.before, args.capture, args.after))
    canonical = [r for (_, profile), r in before.items() if profile == "canonical"]
    expected = {(r["canonical"]["id"], profile) for r in canonical for profile in (*PROFILES, "canonical")}
    if len(expected) != 2700 or expected != before.keys() or expected != after.keys() or capture != after:
        parser.error("Expected exactly the 2,700 paired rows and identical capture/replay evidence")
    if Counter(r["canonical"]["bucket"] for r in canonical) != LIVE_450_BUCKETS:
        parser.error("The paired rows are outside the frozen seven-bucket roster")
    replay_status = args.replay_log.read_text().splitlines()[-1]
    if not replay_status.startswith("Snapshot HTTP network=0 ") or " missing=0 " not in replay_status:
        parser.error("Replay was not complete and network-free")
    capture_status = args.capture_log.read_text().splitlines()[-1]
    if not capture_status.startswith("Snapshot HTTP network="):
        parser.error("Capture summary is missing")
    audit = json.loads(args.transport_audit.read_text())
    if not {"attempts", "http_429_5xx", "peak", "minimum_host_spacing"} <= audit.keys():
        parser.error("Capture transport receipt is incomplete")

    old = summarize(list(before.values()), ACTIVE_SOURCES)
    new = summarize(list(after.values()), ACTIVE_SOURCES)
    typical = [key for key, row in before.items() if key[1] in PROFILES and not row["canonical"]["bucket"] == "guard"]
    lost = [key for key in typical if before[key]["outcome"] == "hit" and after[key]["outcome"] != "hit"]
    original_guards = [key for key, row in before.items() if key[1] in PROFILES and
                       row["canonical"]["bucket"] == "guard" and row["outcome"] != "guard_unresolved"]
    gates = {
        "总体 ≥90%": new["total"]["hit_rate"] >= .90,
        "本地文件名 ≥90%": new["by_profile"]["local_file"]["hit_rate"] >= .90,
        "YouTube ≥85%": new["by_profile"]["youtube"]["hit_rate"] >= .85,
        "标准流媒体 ≥96%": new["by_profile"]["standard"]["hit_rate"] >= .96,
        "标准流媒体逐行零回退": not any(profile == "standard" for _, profile in lost),
        "马来语、德语、日语、印尼语均净提升": all(
            new["by_language"][language]["hits"] > old["by_language"][language]["hits"]
            for language in ("ms", "de", "ja", "id")
        ),
        "原 123 组守卫零误配": len(original_guards) == 123 and all(
            after[key]["outcome"] != "guard_false_match" for key in original_guards
        ),
        "采集同主机至少 0.81 秒、最多两在途、无 429/5xx": (
            audit["attempts"] > 0 and audit["http_429_5xx"] == 0 and audit["peak"] <= 2
            and audit["minimum_host_spacing"] >= .81
        ),
    }

    args.output.mkdir(parents=True, exist_ok=True)
    table = args.output / "lyrics_round2_comparison.tsv"
    with table.open("w", encoding="utf-8", newline="") as file:
        writer = csv.writer(file, delimiter="\t", lineterminator="\n")
        writer.writerow(("id", "bucket", "language", "profile", "before_outcome", "after_outcome",
                         "before_provider", "after_provider", "before_reason", "after_reason",
                         "before_lookup_title", "after_lookup_title", "before_lookup_artist", "after_lookup_artist"))
        for key in sorted(before):
            if key[1] not in PROFILES:
                continue
            a, b = before[key], after[key]
            writer.writerow((*[a["canonical"][field] for field in ("id", "bucket", "language")], key[1],
                             a["outcome"], b["outcome"], (a.get("winner") or {}).get("provider"),
                             (b.get("winner") or {}).get("provider"), a["reason"], b["reason"],
                             (a.get("normalized") or {}).get("title"), (b.get("normalized") or {}).get("title"),
                             (a.get("normalized") or {}).get("artist"), (b.get("normalized") or {}).get("artist")))
    md = ["# 歌词匹配 Round 2 对比", "",
          f"验收状态 **{'全部通过' if all(gates.values()) else '存在未通过门禁'}**。Before 使用 `a444b63` 的既有快照和决策。"
          "After 使用同一冻结清单及五活跃源，对新增请求补采后执行零联网回放。",
          "", "命中要求返回带时轴歌词且录音元数据与曲库相容。语种按曲库分层。"
          "守卫统计使用固定对照样本，并额外检查全部 125 个守卫原型。",
          "", "## 验收门禁", "", "| 门禁 | 结果 |", "|---|---|"]
    md += [f"| {key} | {'通过' if passed else '未通过'} |" for key, passed in gates.items()]
    for label, bands in (("总体", None), ("按原型", "by_profile"), ("按语种", "by_language"), ("按桶", "by_bucket")):
        md += ["", f"## {label}", "", "| 分层 | Before | After | 净变化 |", "|---|---:|---:|---:|"]
        left = old[bands] if bands else {"全部": old["total"]}
        right = new[bands] if bands else {"全部": new["total"]}
        for name, a in left.items():
            b = right[name]
            if a["vocals"]:
                md.append(f"| {name} | {rate(a['hits'], a['vocals'])} | {rate(b['hits'], b['vocals'])} | {b['hits']-a['hits']:+} |")
    stage = ""
    if args.stage123:
        split = summarize(jsonl(args.stage123), ACTIVE_SOURCES)
        stage = (f"完成清洗和匹配修复后，旧快照的 2,250 个原型出现 "
                 f"{split['roots']['selection_reject']['count']} 次选择拒绝和 "
                 f"{split['roots']['snapshot_missing']['count']} 次缺包主归因。该阶段仅用于定位变更查询及选择层剩余问题。")
    md += ["", "## 守卫和选择层", "",
           f"固定守卫对照集 Before 为 0/123，After 有 {sum(after[key]['outcome'] == 'guard_false_match' for key in original_guards)} 次误配，"
           f"{sum(after[key]['outcome'] == 'guard_unresolved' for key in original_guards)} 次无法判定。守卫误配率按 123 组固定分母计算。"
           f"全守卫 After 误配 {new['total']['guard_false_matches']}/{new['total']['evaluable_guards']}，"
           f"待判定 {new['total']['unresolved_guards']}。",
           "", stage, "",
           f"补采并回放后，选择拒绝为 {new['roots']['selection_reject']['count']} 次。"
           f"标准原型原先命中、现在失败的逐行回退共 {sum(profile == 'standard' for _, profile in lost)} 组。",
           "", "## HTTP 凭证与逐行结果", "",
           f"补采 {audit['attempts']} 次，最大同时在途 {audit['peak']}，最短同主机间隔 "
           f"{audit['minimum_host_spacing']:.3f} 秒，429/5xx 共 {audit['http_429_5xx']} 次。",
           "", f"`{capture_status}`", "", f"`{replay_status}`",
           "", f"[逐行对照 TSV]({table.name}) 覆盖 2,250 个原型行。", ""]
    for label, path in (("Before", args.before), ("After", args.after)):
        md.append(f"- {label} 逐条 JSONL SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`")
    output = args.output / "lyrics_round2_comparison.md"
    output.write_text("\n".join(md) + "\n", encoding="utf-8")
    print(output)
    print(json.dumps(gates, ensure_ascii=False))
    return 0 if all(gates.values()) else 2


if __name__ == "__main__":
    sys.exit(main())
