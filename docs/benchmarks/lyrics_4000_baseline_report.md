# NotchMuse 歌词匹配 Round 1 基线

状态 **450 首分层实弹正式基线完成，快照回放逐条相符**

- 已完成冻结清单的 450 首分层实弹。2,250 组软件原型与 450 组原始元数据对照全部回放一致。
- 汽水沿用本机代理环境。五次实际探测均为 HTTP 200 空正文，触发 geo_or_empty_blocked，续跑从快照恢复熔断。汽水软件原型仍参与评测，决策采用 LRCLIB、NetEase、LRCMux、QQ、Kugou 五个活跃源。
- 本次共冻结 9,822 次实际 HTTP 尝试，最大在途 2，HTTP 429/5xx 共 0 次。启动期调度抖动使实测最小同主机间隔为 0.719 秒。调整到发起时计时后，最终续采阶段实测最小间隔为 0.806 秒。
- 来源贡献率和独家命中率按五源证据齐全的人声评测计算。语种是曲库分层标签，录音、歌词语种和时间轴的逐条人工听审核验尚未进行。
- HTTP 原始响应、逐条 JSONL 和采集日志保存于本地忽略目录 .build/lyrics-4000。报告以捕获的真实失败为准。某根因少于 10 个独立录音时展示实际数量。

人声命中按产出带时轴歌词且候选与曲库标题、歌手、版本及时长相容，或汽水原生 ID 相同统计。元数据相容属于代理指标，仍需核验录音、歌词语言与时间轴。语种标签来自艺人或市场分层。

快照模式运行生产播放器解析、生产来源适配器、TrackMatcher 和 LyricsSelection。纳入决策的来源全部收集，播放时限与提前结束策略未纳入。Canonical 是未污染输入的配对控制，不计入五个原型分母。HTTP 快照路径使用 `v2/<key>.plist`，逐次尝试的原始正文、响应头和状态留在本地缓存。

纯音乐、钢琴和伴奏收到任何带时轴歌词均算误配。Live 守卫只有被替换成不相容录音时才算误配。守卫缺少充分证据时单独保留为待判定。缺包、解析异常和限流均占用评测分母，需结合活跃源齐全列看待命中率。

## 样本配额

| 桶 | 目标 | 已冻结曲库 | 实弹清单 |
|---|---:|---:|---:|
| chinese | 900 | 900 | 113 |
| western | 900 | 900 | 112 |
| japan | 500 | 500 | 62 |
| korea | 350 | 350 | 44 |
| southeast_asia | 450 | 450 | 56 |
| europe | 300 | 300 | 38 |
| soda_special | 400 | 0 | 0 |
| guard | 200 | 200 | 25 |

## 复跑 450 首实弹及验收

同一主机 0.81 秒启动间隔，最多 2 个在途请求。不同主机独立等待。重复 HTTP 请求复用磁盘快照或加入在途请求。请求参数会影响候选，参与复用键比较。单源连续 5 次空 HTTP 200 后保留探测证据，剩余请求标记 `geo_or_empty_blocked`。

```sh
mkdir -p .build/lyrics-4000/live450
(
set -e
for mode in capture replay; do
  scripts/run_7platform_benchmark.sh --round1 --mode "$mode" --source-scope active-five \
    --catalog scripts/fixtures/benchmark_partial_live.tsv \
    --profiles scripts/fixtures/benchmark_profiles_partial.tsv --http-cache .build/lyrics-4000/http \
    --rows ".build/lyrics-4000/live450/$mode.jsonl" --interval 0.81 --concurrency 2 --workers 12 \
    > ".build/lyrics-4000/live450/$mode.log" 2>&1
done
python3 -B scripts/report_4000_benchmark.py --baseline-450 \
  --catalog scripts/fixtures/benchmark_partial_catalog.tsv --live-catalog scripts/fixtures/benchmark_partial_live.tsv \
  --live-rows .build/lyrics-4000/live450/capture.jsonl --replay-rows .build/lyrics-4000/live450/replay.jsonl \
  --capture-log .build/lyrics-4000/live450/capture.log --replay-log .build/lyrics-4000/live450/replay.log \
  --output docs/benchmarks
)
```

## Round 2 候选方向

1. 优先清洗本地音频文件名的曲序和扩展名，并在 artist 空白时谨慎拆分 Artist - Title。本地原型命中 0/425，其中 409 个失败有原始元数据命中或适配器丢弃的直接证据。
2. 校准 YouTube 录音时长。带 +15 秒漂移的原型有 102 次未确认命中，其中 22 次返回与清单录音元数据不相容或待核实的歌词。用配对控制复测同名版本排序。
3. 复核跨源时间轴分歧。22 次选择失败归于 timeline_conflict、content_ambiguity 或 timeline_out_of_recording。重点对齐歌词边界、词级时间格式与同一录音标识，复测各类守卫。
4. 为疑似孤源的录音补证。identity_ambiguous 与 resolver_metadata_unverified 共 57 次，优先依赖可核验的录音 ID、专辑及时间轴吻合，验证空专辑条件。
5. 优先复核原始元数据下的五源漏搜语种（yue 1/38、zh-Hans 1/75）。Kugou 在活跃源齐全样本的移除贡献为 137 次，按语种回归现有独家候选，再评估补源收益。

## 450 首分层实弹 覆盖

观测 450 首、2250 个原型评测。人声未命中或选择不相容共 598 个。守卫待判定 2 个。

## 450 首分层实弹 分桶

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人生活跃源齐全 | 守卫误配 / 可判定 | 守卫误配率 | 守卫待判定 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|---:|
| chinese | 415/565 | 73.5% | 564 | — | — | 0 | 0 |
| korea | 155/220 | 70.5% | 213 | — | — | 0 | 0 |
| southeast_asia | 191/280 | 68.2% | 234 | — | — | 0 | 0 |
| europe | 133/190 | 70.0% | 178 | — | — | 0 | 0 |
| western | 405/560 | 72.3% | 557 | — | — | 0 | 0 |
| japan | 228/310 | 73.5% | 307 | — | — | 0 | 0 |
| guard | — | — | 0 | 0/123 | 0.0% | 2 | 11 |

## 450 首分层实弹 分语种

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人生活跃源齐全 | 守卫误配 / 可判定 | 守卫误配率 | 守卫待判定 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|---:|
| de | 23/40 | 57.5% | 34 | — | — | 0 | 0 |
| en | 405/560 | 72.3% | 557 | 0/20 | 0.0% | 0 | 11 |
| es | 30/40 | 75.0% | 39 | — | — | 0 | 0 |
| fr | 26/35 | 74.3% | 35 | — | — | 0 | 0 |
| id | 109/155 | 70.3% | 145 | — | — | 0 | 0 |
| it | 54/75 | 72.0% | 70 | — | — | 0 | 0 |
| ja | 228/310 | 73.5% | 307 | — | — | 0 | 0 |
| ko | 155/220 | 70.5% | 213 | — | — | 0 | 0 |
| ms | 82/125 | 65.6% | 89 | — | — | 0 | 0 |
| none | — | — | 0 | 0/103 | 0.0% | 2 | 0 |
| yue | 133/190 | 70.0% | 189 | — | — | 0 | 0 |
| zh-Hans | 282/375 | 75.2% | 375 | — | — | 0 | 0 |

## 450 首分层实弹 分软件原型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人生活跃源齐全 | 守卫误配 / 可判定 | 守卫误配率 | 守卫待判定 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|---:|
| standard | 408/425 | 96.0% | 416 | 0/24 | 0.0% | 1 | 3 |
| domestic | 397/425 | 93.4% | 416 | 0/25 | 0.0% | 0 | 3 |
| soda | 399/425 | 93.9% | 416 | 0/24 | 0.0% | 1 | 2 |
| youtube | 323/425 | 76.0% | 414 | 0/25 | 0.0% | 0 | 3 |
| local_file | 0/425 | 0.0% | 391 | 0/25 | 0.0% | 0 | 0 |

## 450 首分层实弹 守卫分类型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人生活跃源齐全 | 守卫误配 / 可判定 | 守卫误配率 | 守卫待判定 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|---:|
| instrumental | — | — | 0 | 0/38 | 0.0% | 2 | 0 |
| piano | — | — | 0 | 0/40 | 0.0% | 0 | 0 |
| live | — | — | 0 | 0/20 | 0.0% | 0 | 11 |
| backing | — | — | 0 | 0/25 | 0.0% | 0 | 0 |

## 450 首分层实弹 失败根因

`source_miss` 要求纳入决策的活跃源均完成且观测到的查询未提供相容候选。该结论仅针对本次查询。其他来源不可用时，任务仍可记录已观测到的匹配或选择拒绝。

| 根因 | 次数 | 占人声失败 | 子原因 |
|---|---:|---:|---|
| source_miss | 11 | 1.8% | no_compatible_recording_in_observed_searches × 11 |
| matcher_reject | 9 | 1.5% | title_mismatch × 9 |
| selection_reject | 98 | 16.4% | resolver_metadata_unverified × 36, identity_ambiguous × 21, content_ambiguity × 12, timeline_conflict × 9, qualified_candidate_lost_to_duration_over × 8, unverified_user_contribution × 4, qualified_candidate_lost_to_artist_mismatch × 3, album_version_mismatch × 2, timeline_out_of_recording × 1, unverified_cross_platform_timeline × 1, unresolved_content_ambiguity × 1 |
| dirty_metadata | 416 | 69.6% | canonical_hit_with_changed_query × 413, adapter_dropped × 3 |
| network_or_ratelimit | 0 | 0.0% |  |
| provider_response_error | 1 | 0.2% | NetEase=invalid_response × 1 |
| snapshot_missing | 0 | 0.0% |  |
| unclassified | 63 | 10.5% | no_candidates × 47, duration_over × 10, rejected × 5, artist_mismatch × 1 |
| guard_false_match | 0 | — |  |

## 450 首分层实弹 来源贡献

候选数和选中数按已观测证据汇总。移除贡献按移除该源后失去确认命中计数。独家命中表示活跃源证据齐全且只有该源提供相容带时轴候选。分语种明细和每次请求的快照键见 summary.json。

| 源 | 状态计数 | 相容候选 | 赢家 | 已观测移除贡献 | 活跃源齐全移除贡献 | 活跃源齐全独家命中 |
|---|---|---:|---:|---:|---:|---:|
| LRCLIB | empty 1371, candidate 873 | 810 | 134 | 98 | 84 (4.1%) | 59 (2.9%) |
| NetEase | empty 1404, candidate 803, invalid_response 37 | 770 | 334 | 26 | 26 (1.3%) | 10 (0.5%) |
| LRCMux | empty 1266, candidate 978 | 937 | 164 | 12 | 11 (0.5%) | 6 (0.3%) |
| QQ | empty 1177, candidate 1033, invalid_response 34 | 1029 | 81 | 88 | 88 (4.3%) | 4 (0.2%) |
| Kugou | candidate 1376, empty 868 | 1351 | 814 | 138 | 137 (6.7%) | 43 (2.1%) |

汽水探测状态 · geo_or_empty_blocked 2181, invalid_response 34, paused_host 29。采用五活跃源计算命中和贡献。

| 语种 | 原型活跃源齐全评测 | 原型确认漏搜 | 原始元数据确认漏搜 / 齐全录音 |
|---|---:|---:|---:|
| de | 34 | 0 | 0/7 |
| en | 557 | 0 | 0/112 |
| es | 39 | 0 | 0/8 |
| fr | 35 | 0 | 0/7 |
| id | 145 | 0 | 0/30 |
| it | 70 | 0 | 0/14 |
| ja | 307 | 1 | 0/62 |
| ko | 213 | 0 | 0/44 |
| ms | 89 | 0 | 0/19 |
| none | 0 | 0 | — |
| yue | 189 | 5 | 1/38 |
| zh-Hans | 375 | 5 | 1/75 |

每格依次为该源的移除贡献率与独家命中率，分母为该语种活跃源齐全的人声评测。

| 语种 | LRCLIB | NetEase | LRCMux | QQ | Kugou |
|---|---:|---:|---:|---:|---:|
| de | 0.0% / 0.0% | 0.0% / 0.0% | 0.0% / 0.0% | 0.0% / 0.0% | 11.8% / 0.0% |
| en | 1.8% / 1.1% | 1.4% / 0.0% | 0.7% / 0.2% | 4.5% / 0.0% | 6.8% / 0.5% |
| es | 0.0% / 0.0% | 0.0% / 0.0% | 0.0% / 0.0% | 0.0% / 0.0% | 12.8% / 5.1% |
| fr | 0.0% / 0.0% | 0.0% / 0.0% | 0.0% / 0.0% | 11.4% / 2.9% | 14.3% / 0.0% |
| id | 8.3% / 5.5% | 0.7% / 0.0% | 0.0% / 0.0% | 2.8% / 0.0% | 11.0% / 3.4% |
| it | 1.4% / 0.0% | 1.4% / 0.0% | 2.9% / 2.9% | 0.0% / 0.0% | 11.4% / 2.9% |
| ja | 2.9% / 2.6% | 1.0% / 0.3% | 0.0% / 0.0% | 3.9% / 1.0% | 6.5% / 6.2% |
| ko | 8.5% / 7.5% | 2.3% / 2.3% | 2.3% / 1.4% | 1.9% / 0.0% | 3.3% / 0.0% |
| ms | 9.0% / 0.0% | 0.0% / 0.0% | 0.0% / 0.0% | 0.0% / 0.0% | 19.1% / 4.5% |
| none | — / — | — / — | — / — | — / — | — / — |
| yue | 9.0% / 6.9% | 2.1% / 2.1% | 0.0% / 0.0% | 6.3% / 0.0% | 2.6% / 1.6% |
| zh-Hans | 2.4% / 2.1% | 1.1% / 0.0% | 0.0% / 0.0% | 7.2% / 0.0% | 3.2% / 1.3% |

### 450 首分层实弹 样本 · source_miss

下列 3 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1148682014 · IINA** · `no_compatible_recording_in_observed_searches`

输入 · 01. じん feat. LiSA & メイリア from GARNiDELiA - 夜咄ディセイブ (feat. メイリア & LiSA).flac /  /  / 201.426s
清洗后 · 夜咄ディセイブ (feat. メイリア & LiSA).flac / 01. じん feat. LiSA & メイリア from GARNiDELiA /  / 201.426s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | CountDown (feat. しん) / Mob、しん · 155s · title_mismatch；HERO / しん · 153s · title_mismatch；High building / しん · 196s · title_mismatch；Lake Map (feat. しん) / Mob、しん · 168s · title_mismatch；Momentum / しん · 128s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Dream / LISA · 223.716s · title_mismatch；Error / GARNiDELiA · 300.627s · title_mismatch；LALISA / LISA · 200.689s · title_mismatch；Lamb. / GARNiDELiA · 236.402s · title_mismatch；crossing field / LiSA · 250.946s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:966481945 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 郵差 (廣東話) / 王菲 / 只愛陌生人 / 258.333s
清洗后 · 郵差 (廣東話) / 王菲 / 只愛陌生人 / 258.333s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 《爱笑的天使》20周年合唱版 / 李嫣、窦靖童、王菲 · 215s · title_mismatch；世界赠予我的 / 王菲 · 244s · title_mismatch；主角 / 王菲 · 300s · title_mismatch；传奇 / 王菲 · 289s · title_mismatch；传奇 / 王菲 · 296s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 人间 / 王菲 · 285.266s · title_mismatch；传奇 / 王菲 · 296.124s · title_mismatch；匆匆那年 / 王菲 · 240.991s · title_mismatch；如愿 / 王菲 · 265.383s · title_mismatch；季候风 / 王菲 · 277.64s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1796520820 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 只在今夜(電視劇《難哄》自癒曲) / 毛不易 /  / 246.625s
清洗后 · 只在今夜(電視劇《難哄》自癒曲) / 毛不易 /  / 246.625s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 只在今夜 / 一节 · 214s · title_mismatch；只在今夜 / 太阳花 · 246s · title_mismatch；只在今夜 / 毛不易 · 150s · title_mismatch；只在今夜 / 毛不易 · 246s · title_mismatch；只在今夜 / 蒋孜怡 · 27s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一程山路 / 毛不易 · 215.8s · title_mismatch；一荤一素 / 毛不易 · 281.346s · title_mismatch；像我这样的人 / 毛不易 · 207.466s · title_mismatch；只在今夜 / 毛不易 · 246.625s · title_mismatch；呓语 / 毛不易 · 271.192s · title_mismatch |  |
| QQ | empty | 只在今夜 / 一只小猪 · 217s · title_mismatch；只在今夜 / 一节 · 214s · title_mismatch；只在今夜 / 太阳花 · 246s · title_mismatch；只在今夜 / 毛不易 · 246s · title_mismatch；只在今夜 / 蒋孜怡 · 27s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

### 450 首分层实弹 样本 · matcher_reject

下列 9 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1515876643 · VLC** · `title_mismatch`

输入 · 03 - Laila Namamu Teratas.m4a / Search /  / 297.253s
清洗后 · 03 - Laila Namamu Teratas.m4a / Search /  / 297.253s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Laila Namamu Teratas / Search · 295.186s · title_mismatch；Laila Namamu Teratas / Search · 295.426s · title_mismatch；Laila Namamu Teratas / Search · 295.586s · title_mismatch；Laila Namamu Teratas / Search · 297.253s · title_mismatch；Laila Namamu Teratas / Search · 299.311s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:258512044 · IINA** · `title_mismatch`

输入 · 01. Foo Fighters - This Is a Call.flac /  /  / 233.360s
清洗后 · This Is a Call.flac / 01. Foo Fighters /  / 233.360s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Best of You / Foo Fighters · 256s · title_mismatch；Beyond Me / Foo Fighters · 234s · title_mismatch；But Here We Are / Foo Fighters · 283s · title_mismatch；Everlong / Foo Fighters · 250s · title_mismatch；Hey, Johnny Park! / Foo Fighters · 248s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | This Is A Call / Foo Fighters · 233.43s · title_mismatch；This Is A Call / Foo Fighters · 302.706s · title_mismatch；This Is A Call (Live) / Foo Fighters · 263.626s · title_mismatch；This Is A Call (Live) / Foo Fighters · 302.706s · title_mismatch；This Is A Call (live) / Foo Fighters · 302.693s · title_mismatch |  |
| QQ | empty | All Eyes / Imagine Dragons · 179s · title_mismatch；Call From Babylon / Blue Lagoon · 210s · title_mismatch；He Got Game / Public Enemy/Stephen Stills · 286s · title_mismatch；No Apologies / Sum 41 · 181s · title_mismatch；Red Balloon / Emily Hearn · 199s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1779704235 · IINA** · `title_mismatch`

输入 · 01. Nidji - Indahnya Cinta.flac /  /  / 231.120s
清洗后 · Indahnya Cinta.flac / 01. Nidji /  / 231.120s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Indahnya Cinta / Nidji · 231.084s · title_mismatch；Indahnya Cinta / Ungu Sufi · 98s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:965771855 · foobar2000** · `title_mismatch`

输入 · 王菲 - 紅豆.mp3 /  /  / 256.027s
清洗后 · 紅豆.mp3 / 王菲 /  / 256.027s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 世界赠予我的 / 王菲 · 244s · title_mismatch；人间 / 王菲 · 285s · title_mismatch；人间 / 王菲 · 287s · title_mismatch；传奇 / 王菲 · 289s · title_mismatch；传奇 / 王菲 · 296s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 偿还 / 王菲 · 255.733s · title_mismatch；偿还 / 王菲 · 257.64s · title_mismatch；偿还 / 王菲 · 258.84s · title_mismatch；偿还+红豆 (Live) / 王菲 · 228.706s · title_mismatch；红豆 / 方大同 · 236.093s · title_mismatch |  |
| QQ | empty | Red Bean / 方大同 · 239s · title_mismatch；《红豆》王菲 / 江南第一深禽a · 159s · title_mismatch；《红豆》｜王菲 / 汽水薯条可乐 · 253s · title_mismatch；偿还 / 王菲 · 257s · title_mismatch；红豆 / 半吨兄弟 · 197s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1071752115 · IINA** · `title_mismatch`

输入 · 01. 林俊傑 - 小酒窩 (feat. 蔡卓妍).flac /  /  / 216.024s
清洗后 · 小酒窩 (feat. 蔡卓妍).flac / 01. 林俊傑 /  / 216.024s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 小酒窝 / 林俊杰 · 217s · title_mismatch；小酒窝 / 林俊杰、蔡卓妍 · 216s · title_mismatch；小酒窝 / 林俊杰、蔡卓妍 · 217s · title_mismatch；小酒窝 / 林俊杰、蔡卓妍 · 218s · title_mismatch；小酒窝 / 林俊杰、蔡卓妍 · 230s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 他... 是JJ林俊杰... Love~(江南、害怕、小酒窝(solo)、背对背拥抱、她说) / 林俊杰 · 179.591s · title_mismatch；小酒窝 / 林俊杰 · 217.706s · title_mismatch；小酒窝 / 林俊杰/蔡卓妍 · 218.026s · title_mismatch；小酒窝 / 蔡卓妍/林俊杰 · 217.293s · title_mismatch；小酒窝 (Live) / 林俊杰 · 212s · title_mismatch |  |
| QQ | empty | GO! / CORTIS · 170s · title_mismatch；REDRED / CORTIS · 163s · title_mismatch；{中},.,.小酒窝 林俊杰,蔡卓妍 / HAPPY/夏天。 · 238s · title_mismatch；《小酒窝》蔡卓妍 / 姐姐的秘密宝藏 · 66s · title_mismatch；《小酒窝》蔡卓妍 是你最美的微笑 / 零一音乐 · 249s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1443062143 · VLC** · `title_mismatch`

输入 · 03 - We Found Love (feat. Calvin Harris).m4a / Rihanna /  / 215.227s
清洗后 · 03 - We Found Love (feat. Calvin Harris).m4a / Rihanna /  / 215.227s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Diamonds / Rihanna · 223s · title_mismatch；Diamonds / Rihanna · 225s · title_mismatch；Diamonds (Album Version) / Rihanna · 225s · title_mismatch；Kiss It Better / Rihanna · 253s · title_mismatch；Kiss It Better (Explicit) / Rihanna · 253s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | We Found Love / Calvin Harris/In A Hopeless Place/Rihanna · 214.266s · title_mismatch；We Found Love / Rihanna/Calvin Harris · 215s · title_mismatch；We Found Love / Rihanna/Calvin Harris · 215.226s · title_mismatch；We Found Love (Cahill Club) / Rihanna/Calvin Harris · 389.654s · title_mismatch；We Found Love (Cahill Edit) / Rihanna/Calvin Harris · 216.946s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1223145657 · foobar2000** · `title_mismatch`

输入 · Judika - Jikalau Kau Cinta.mp3 /  /  / 242.942s
清洗后 · Jikalau Kau Cinta.mp3 / Judika /  / 242.942s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Bagaimana Kalau Aku Tidak Baik Baik Saja / judika · 231s · title_mismatch；Begitu Indah / judika · 285s · title_mismatch；Boru Panggoaran / judika、Cleo Mora · 293s · title_mismatch；Cinta Ini Milik Kita / judika、Duma Riris · 255s · title_mismatch；Cinta Karena Cinta / judika · 231s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Jikalau Kau Cinta / Brielle & Band · 202.44s · title_mismatch；Jikalau Kau Cinta / Cantika Davinca/Ageng Music · 452.873s · title_mismatch；Jikalau Kau Cinta / Firdatia · 271.412s · title_mismatch；Jikalau Kau Cinta / Judika · 242.996s · title_mismatch；Jikalau Kau Cinta / Metha Zulia · 224.438s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1443370693 · foobar2000** · `title_mismatch`

输入 · 李克勤 - 開學禮.mp3 /  /  / 189.947s
清洗后 · 開學禮.mp3 / 李克勤 /  / 189.947s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一生不变 / 李克勤 · 260s · title_mismatch；一生不变 / 李克勤 · 262s · title_mismatch；一生不变 / 李克勤 · 264s · title_mismatch；一生不变 / 李克勤 · 266s · title_mismatch；合久必婚 / 李克勤 · 192s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | .mp3 (feat. 花隈千冬) / イナナキ/花隈千冬 · 148.63s · title_mismatch；一生不变 / 李克勤 · 262.373s · title_mismatch；想你的旧名字 / 李克勤 · 271.882s · title_mismatch；护花使者 / 李克勤 · 197.373s · title_mismatch；晚风心里吹 / 李克勤 · 202.268s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1071517710 · IINA** · `title_mismatch`

输入 · 01. 林俊傑 - 背對背擁抱.flac /  /  / 234.891s
清洗后 · 背對背擁抱.flac / 01. 林俊傑 /  / 234.891s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 为你写诗+背对背拥抱 (28秒Live片段) / 林俊杰、吴克群 · 28s · title_mismatch；凌晨背对背拥抱林俊杰 / Lm · 242s · title_mismatch；妈妈抱抱＋背对背拥抱 (网友改编) / 林俊杰、奥飞动漫 · 280s · title_mismatch；林俊杰《背对背拥抱 (2011音乐万万岁现场)》 / 阿哲的音乐信箱 · 237s · title_mismatch；林俊杰《背对背拥抱 (3D环绕版)》 / 耳机分你一半 · 242s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 我们背对背拥抱 / 阿杰 · 93s · title_mismatch；群星-背对背拥抱(DJ版)(Remix) / 马泽龙 · 214.68s · title_mismatch；背对背拥抱 / Lie · 239.438s · title_mismatch；背对背拥抱 / 林俊杰 · 234.893s · title_mismatch；背对背拥抱 / 林俊杰 · 234.919s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

### 450 首分层实弹 样本 · selection_reject

下列 15 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1442467571 · YouTube Music** · `album_version_mismatch`

输入 · Retak / Ella - Topic / Siri Bintang Pujaan (Remastered) / 332.800s
清洗后 · Retak / Ella / Siri Bintang Pujaan (Remastered) / 332.800s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Retak / ELLA · 316s · eligible；Retak / ELLA · 316.368s · eligible；Retak / ELLA · 316.995s · eligible；Retak / ELLA · 317s · eligible；Retak / ELLA · 317.831s · eligible | album_version_mismatch |
| LRCLIB | empty | Retak / Ella · 316s · eligible；Retak / Ella · 317s · eligible；Retak / Ella · 318s · eligible；Retak / Ella · 319s · eligible；Retak / Ella · 321.453s · eligible |  |
| LRCMux | candidate | Retak / Ella · 319s · eligible | album_version_mismatch |
| NetEase | empty | Retak / Ella · 316.32s · ambiguous_gap；Retak / Ella · 317.8s · ambiguous_gap；Retak / Ella · 317.92s · ambiguous_gap；Retak / Ella · 321.453s · ambiguous_gap；Retak / MusicverseWS · 209.664s · duration_over_8s |  |
| QQ | empty | RETAKE / 野田愛実 · 332.8s · title_mismatch；Retaking of Theve II / ihaterottenluv · 332.8s · title_mismatch；retake / R7CKY · 332.8s · title_mismatch；毕业祭！ / RETAKE · 332.8s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:542910174 · YouTube Music** · `album_version_mismatch`

输入 · 十面埋伏【動態歌詞】 / 陳奕迅 - Topic /  / 247.133s
清洗后 · 十面埋伏 / 陳奕迅 /  / 247.133s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 十面埋伏 / 陈奕迅 · 229s · eligible；十面埋伏 / 陈奕迅 · 232s · eligible；十面埋伏 / 陈奕迅 · 232.285s · eligible；Shall We Talk / 陈奕迅 · 227s · title_mismatch；十年 / 陈奕迅 · 205s · title_mismatch | album_version_mismatch |
| LRCLIB | empty | 十面埋伏 / 陳奕迅 · 229s · eligible；十面埋伏 / 陳奕迅 · 231s · eligible；十面埋伏 / 陳奕迅 · 231.758s · eligible；十面埋伏 / 陳奕迅 · 231.84s · eligible；十面埋伏 / 陳奕迅 · 231.888s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | 十面埋伏 / 陈奕迅 · 232.133s · ambiguous_gap；十面埋伏 / 江偌绮（傲七爷） · 191.304s · duration_over_8s；十面埋伏 / 陈冬霖 · 210s · duration_over_8s；十面埋伏 / 陈奕迅 · 195.24s · duration_over_8s；十面埋伏 (Live) / 陈奕迅 · 229.25s · version_mismatch |  |
| QQ | candidate | 十面埋伏 / 陈奕迅 · 247.133s · selected；十面埋伏 / 陈奕迅 · 232s · selected | album_version_mismatch |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1440766128 · Kugou Music** · `content_ambiguity`

输入 · Thinkin Bout You / Frank Ocean /  / 200.747s
清洗后 · Thinkin Bout You / Frank Ocean /  / 200.747s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Thinkin Bout You / Frank Ocean · 200s · eligible；Thinkin Bout You / Frank Ocean · 201s · eligible；Thinkin Bout You / Frank Ocean · 201.142s · eligible；Thinkin Bout You / Frank Ocean · 205s · eligible；Acura Integurl / Frank Ocean · 119s · title_mismatch | content_ambiguity |
| LRCLIB | candidate | Thinkin Bout You / Frank Ocean · 200s · eligible；Thinkin Bout You / Frank Ocean · 201s · selected；Thinkin Bout You / Frank Ocean · 202s · eligible；Thinkin Bout You / Frank Ocean · 193s · eligible；Thinkin Bout You / Frank Ocean · 110s · duration_over_8s | content_ambiguity |
| LRCMux | candidate | Thinkin Bout You / Frank Ocean · 201s · eligible | unresolved_content_ambiguity |
| NetEase | empty | Thinkin Bout You / Frank Ocean · 200.75s · ambiguous_gap；Thinkin Bout You / Frank Ocean · 200.806s · ambiguous_gap；Thinkin Bout You / JAKE HOPE · 169.25s · duration_over_8s；Thinkin Bout You / Jonasu/Jantine · 151.626s · duration_over_8s；Thinkin Bout You / KATIE · 263.592s · duration_over_8s |  |
| QQ | empty | Thinkin Bout You / Frank Ocean · 200.747s · selected；Thinkin Bout You / KATIE · 200.747s · artist_mismatch；Thinkin' Bout You / Jake Isaac · 200.747s · artist_mismatch；Thinkin Bout You (Album Version) / Frank Ocean · 200s · title_mismatch；Thinkin Bout You (Ryan Hemsworth Bootleg) / Frank Ocean · 200.747s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1753311081 · YouTube Music** · `content_ambiguity`

输入 · Noah - Hidup Untukmu, Mati Tanpamu (Official Video) / Noah /  / 337.386s
清洗后 · Hidup Untukmu, Mati Tanpamu / Noah /  / 337.386s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Hidup Untukmu, Mati Tanpamu / NOAH · 322s · eligible；Hidup Untukmu, Mati Tanpamu / NOAH · 322.428s · eligible；. a mill (Explicit) / NOAH · 147s · title_mismatch；.idk why (Explicit) / NOAH · 170s · title_mismatch；.limit / NOAH · 221s · title_mismatch | content_ambiguity |
| LRCLIB | candidate | Hidup Untukmu, Mati Tanpamu / Noah · 335s · selected；Hidup Untukmu Mati Tanpamu / Noah · 323s · eligible；Hidup Untukmu, Mati Tanpamu / NOAH · 322s · eligible；Hidup Untukmu, Mati Tanpamu / Noah · 322s · eligible；Hidup Untukmu, Mati Tanpamu / Noah · 324.344s · eligible | content_ambiguity |
| LRCMux | empty |  |  |
| NetEase | empty | Hidup Untukmu, Mati Tanpamu / Noah · 322.372s · selected；Hidup Untukmu, Mati Tanpamu / Mario G klau/Elmatu · 432.445s · duration_over_8s；Hidup Untukmu, Mati Tanpamu / Second Team · 282.148s · duration_over_8s |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1566636563 · YouTube Music** · `content_ambiguity`

输入 · Alcohol-Free【動態歌詞】 / TWICE - Topic /  / 225.573s
清洗后 · Alcohol-Free / TWICE /  / 225.573s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Alcohol-Free / TWICE · 210s · eligible；Alcohol-Free / TWICE · 213s · eligible；Alcohol-Free / TWICE · 213.577s · eligible；Alcohol-Free (Japanese ver.) / TWICE · 213s · title_mismatch；Alcohol-Free (Japanese ver.) / TWICE · 213.577s · title_mismatch | content_ambiguity |
| LRCLIB | empty | Alcohol-Free / TWICE · 210s · eligible；Alcohol-Free / TWICE · 211s · eligible；Alcohol-Free / TWICE · 214s · eligible；Alcohol-Free​ / TWICE · 212.688s · eligible；Alcohol‐Free / TWICE · 210.573s · eligible |  |
| LRCMux | candidate | Alcohol-Free / TWICE · 210s · eligible | resolver_metadata_unverified |
| NetEase | candidate | Alcohol-Free / TWICE · 210.573s · selected；Alcohol-Free（翻自 TWICE） / P1AN/咸味丸啾/倩倩1204/yuuu/Ziyi/Milk Bill · 210.657s · duration_over_8s；Alcohol Free (Live) / TWICE · 211.464s · version_mismatch；Alcohol-Free (City Pop Remix) / TWICE · 219.611s · version_mismatch；Alcohol-Free (English ver.) / TWICE · 210.573s · title_mismatch | content_ambiguity |
| QQ | empty | Alcohol-Free / TWICE · 225.573s · ambiguous_gap；Alcohol-Free / TWiCE · 225.573s · ambiguous_gap；Alcohol-Free / IU · 225.573s · artist_mismatch；Alcohol-Free / 韩阔卡的第143号搬运工 · 225.573s · artist_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1515876643 · Kugou Music** · `content_ambiguity`

输入 · Laila Namamu Teratas / Search /  / 297.253s
清洗后 · Laila Namamu Teratas / Search /  / 297.253s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Laila Namamu Teratas / Search · 295.627s · eligible；Laila Namamu Teratas / Search · 297s · eligible；Laila Namamu Teratas / Search · 297.351s · eligible；Laila Namamu Teratas / Search · 298.083s · eligible；Laila Namamu Teratas / Search · 299s · eligible | content_ambiguity |
| LRCLIB | candidate | Laila Namamu Teratas / Search · 295.586s · eligible；Laila Namamu Teratas / Search · 296s · eligible；Laila Namamu Teratas / Search · 297s · eligible；Laila Namamu Teratas / Search · 297.24s · selected；Laila Namamu Teratas / Search · 299s · eligible | content_ambiguity |
| LRCMux | candidate | Laila Namamu Teratas / Search · 299s · eligible | identity_ambiguous |
| NetEase | empty | Laila Namamu Teratas / Search · 295.426s · ambiguous_gap；Laila Namamu Teratas / Search · 295.586s · ambiguous_gap；Laila Namamu Teratas / Search · 297.253s · ambiguous_gap；Laila Namamu Teratas / Search · 295.186s · ambiguous_gap；Laila Namamu Teratas / Search · 299.311s · ambiguous_gap |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:723748853 · YouTube Music** · `identity_ambiguous`

输入 · Die Zeit heilt alle Wunder (Official Audio) / Wir Sind Helden / Die Reklamation / 264.867s
清洗后 · Die Zeit heilt alle Wunder / Wir Sind Helden / Die Reklamation / 264.867s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Die Zeit Heilt Alle Wunder / Wir Sind Helden · 251.062s · eligible；Die Zeit heilt alle Wunder / Wir Sind Helden · 249s · eligible；Die Zeit heilt alle Wunder / Wir Sind Helden · 251s · eligible；Aurélie / Wir Sind Helden · 214s · title_mismatch；Believe Yourself / Kaeroll J、Wir Sind Helden、Brenn!、Bonny Light Horseman · 127s · title_mismatch | identity_ambiguous |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Die Zeit Heilt Alle Wunder / Wir Sind Helden · 249.866s · ambiguous_gap；Die Zeit heilt alle Wunder / Wir Sind Helden · 249.866s · ambiguous_gap；Die Zeit heilt alle Wunder / Wir Sind Helden · 249.916s · ambiguous_gap；Die Zeit heilt alle Wunder / Wir Sind Helden · 251.026s · ambiguous_gap；Die Zeit Heilt Alle Wunden (Homerecording / Extended Aaaaargh-Version) / Wir Sind Helden · 285.2s · title_mismatch |  |
| QQ | invalid_response | Die Zeit heilt alle Wunder / Wir Sind Helden · 249s · selected；Alles / Wir Sind Helden · 258s · title_mismatch；Aurélie / Wir Sind Helden · 213s · title_mismatch；Denkmal / Wir Sind Helden · 196s · title_mismatch；Die Konkurrenz / Wir Sind Helden · 223s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:258512044 · NetEase Cloud Music** · `identity_ambiguous`

输入 · This Is a Call / Foo Fighters / Foo Fighters / 233.360s
清洗后 · This Is a Call / Foo Fighters / Foo Fighters / 233.360s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | This Is a Call / Foo Fighters · 233s · eligible；This Is a Call / Foo Fighters · 233.116s · eligible；This Is a Call / Foo Fighters · 234.788s · eligible | timeline_conflict |
| LRCLIB | candidate | This Is A Call / Foo Fighters · 233s · eligible；This Is a Call / Foo Fighters · 233s · selected | timeline_conflict |
| LRCMux | candidate | This Is a Call / Foo Fighters · 233s · eligible | identity_ambiguous |
| NetEase | candidate | This Is A Call / Foo Fighters · 233.43s · selected | timeline_conflict |
| QQ | candidate | This Is a Call / Foo Fighters · 233s · selected；This Is a Call / Stewart Mac · 233.36s · artist_mismatch；This Is A Call / Thousand Foot Krutch · 230s · artist_mismatch；All Eyes / Imagine Dragons · 179s · title_mismatch；SAITAMA DANCE MIRROR BALLERS!!! 2 / the telephones · 232s · title_mismatch | identity_ambiguous |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1440819062 · Soda Music** · `identity_ambiguous`

输入 · Birthday / Katy Perry /  / 215.042s
清洗后 · Birthday / Katy Perry /  / 215.042s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Birthday / Katy Perry · 215s · eligible；Birthday / Katy Perry · 215.092s · eligible；Birthday / Katy Perry · 217s · eligible；Birthday / Katy Perry · 212s · eligible；365 / Zedd、Katy Perry · 181s · title_mismatch | identity_ambiguous |
| LRCLIB | empty | Birthday / Katy Perry · 215s · eligible；Birthday / Katy Perry · 216s · eligible；Birthday / Katy Perry · 212s · eligible |  |
| LRCMux | candidate | Birthday / Katy Perry · 215s · eligible | identity_ambiguous |
| NetEase | empty | Birthday / Katy Perry · 215.042s · ambiguous_gap；Birthday / Katy Perry · 217.04s · ambiguous_gap；Birthday (Cash Cash Dubstrumental) / Katy Perry · 265s · title_mismatch；Birthday (Cash Cash Remix) / Katy Perry/Cash Cash · 265s · version_mismatch；Birthday (MOTi Remix) / Katy Perry · 251s · version_mismatch |  |
| QQ | candidate | Birthday / Katy Perry · 215s · selected；Birthday / Katy Perry · 215.042s · selected | identity_ambiguous |
| Soda | geo_or_empty_blocked |  |  |

**itunes:270148947 · YouTube Music** · `identity_ambiguous`

输入 · Francis Cabrel - Petite Marie (Official Video) / Francis Cabrel /  / 221.040s
清洗后 · Petite Marie / Francis Cabrel /  / 221.040s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Petite Marie / francis cabrel · 206s · eligible；Petite Marie / francis cabrel · 230s · eligible；Petite Marie / francis cabrel · 231s · eligible；Petite Marie / Cindy Daniel、francis cabrel · 242s · eligible；Petite Marie / Cynthia Colombo · 217s · artist_mismatch | identity_ambiguous |
| LRCLIB | empty | Petite Marie / Francis Cabrel · 206s · eligible；Petite Marie / Francis Cabrel · 207s · eligible；Petite Marie / Francis Cabrel · 208s · eligible；Petite Marie / Francis Cabrel · 210s · eligible；Petite Marie / Francis Cabrel · 212s · eligible |  |
| LRCMux | empty | Petite Marie (Remastered) / Francis Cabrel · 207s · version_mismatch |  |
| NetEase | empty | Petite Marie / Francis Cabrel · 218.933s · selected；Petite Marie / Francis Cabrel · 206.1s · duration_over_8s；Petite Marie / Francis Cabrel · 206.68s · duration_over_8s；Petite Marie (Live) / Francis Cabrel · 237s · version_mismatch；Petite Marie (Live) / Francis Cabrel · 296.309s · version_mismatch |  |
| QQ | candidate | Petite Marie / Francis Cabrel · 221.04s · selected；Petite Marie / Francis Cabrel · 206s · selected | identity_ambiguous |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1223145657 · Soda Music** · `identity_ambiguous`

输入 · Jikalau Kau Cinta / Judika / Judika / 242.942s
清洗后 · Jikalau Kau Cinta / Judika / Judika / 242.942s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Jikalau Kau Cinta / judika · 242s · eligible；Jikalau Kau Cinta / judika · 242.942s · eligible | timeline_conflict |
| LRCLIB | candidate | Jikalau Kau Cinta / Judika · 243s · selected | timeline_conflict |
| LRCMux | candidate | Jikalau Kau Cinta / Judika · 243s · eligible | identity_ambiguous |
| NetEase | candidate | Jikalau Kau Cinta / Judika · 242.996s · selected | timeline_conflict |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1839393372 · YouTube Music** · `identity_ambiguous`

输入 · Hey Ladies (Official Audio) / Rossa / Rossa / 207.547s
清洗后 · Hey Ladies / Rossa / Rossa / 207.547s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Hey Ladies / ROSSA · 192s · eligible；Hey Ladies / Rossa · 192.574s · eligible；Hey Ladies / Beastie Boys · 227s · duration_over_8s；Hey Ladies / JapanIndoStyle · 186s · duration_over_8s；#ГРУСТНАЯАРМИЯ2 (Explicit) / Bliss、Rossa、6RA · 143s · title_mismatch | identity_ambiguous |
| LRCLIB | empty | Hey Ladies / Rossa · 190.615s · eligible；Hey Ladies / Rossa · 190.667s · eligible；Hey Ladies / Rossa · 192.52s · eligible；Hey Ladies / Rossa · 193s · eligible；hey-ladies / rossa · 192s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Hey Ladies / Rossa · 192.546s · ambiguous_gap；Hey Ladies / Beastie Boys · 228.066s · duration_over_8s；Hey Ladies / Elizabechd Runoe Jonase · 229.506s · duration_over_8s；Hey Ladies / Destiny's Child · 255.953s · duration_over_8s；Hey Ladies / Rossa · 402.311s · duration_over_8s |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:294584911 · YouTube Music** · `identity_ambiguous`

输入 · Invece No / Laura Pausini - Topic / Primavera in anticipo (Deluxe Italian Version) / 250.533s
清洗后 · Invece No / Laura Pausini / Primavera in anticipo (Deluxe Italian Version) / 250.533s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Invece No / Laura Pausini · 235.467s · eligible；Invece No / Laura Pausini · 236s · eligible；Invece No / Laura Pausini · 236.956s · eligible；Invece no / Laura Pausini · 235s · eligible；Agora não (Portuguese version) / Laura Pausini · 236s · title_mismatch | identity_ambiguous |
| LRCLIB | empty | Invece No / Laura Pausini · 233s · eligible；Invece No / Laura Pausini · 234.71s · eligible；Invece No / Laura Pausini · 235s · eligible；Invece No / Laura Pausini · 235.493s · eligible；Invece No / Laura Pausini · 235.755s · eligible |  |
| LRCMux | candidate | Invece no / Laura Pausini · 235s · eligible | identity_ambiguous |
| NetEase | empty | Invece no / Laura Pausini · 235.533s · ambiguous_gap；Invece no / Laura Pausini/Tribute Band · 235.893s · ambiguous_gap；Invece no / Tribute Band/Laura Pausini · 235.893s · ambiguous_gap；Invece no (2013 Remaster) / Laura Pausini · 234.709s · version_mismatch；Invece no (Karaoke Version Originally Performed by Laura Pausini) / Doc Maf Ensemble · 232.285s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1477807410 · YouTube Music** · `identity_ambiguous`

输入 · Standing In The Eyes Of The World (Official Audio) / Ella / The Best Of / 259.293s
清洗后 · Standing In The Eyes Of The World / Ella / The Best Of / 259.293s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Standing In The Eyes Of The World / ELLA · 243s · eligible；Standing In The Eyes Of The World / Ella · 244s · eligible；Standing In The Eyes Of The World / Ella · 245s · eligible；Standing In The Eyes Of The World / V.E.、TooPhat、Ruffedge、KRU、Shazzy、Phlowtron、Ella · 356s · duration_over_8s；Standing In The Eyes Of The World / V.E.、TooPhat、Ruffedge、KRU、Shazzy、Phlowtron、Ella · 357s · duration_over_8s | identity_ambiguous |
| LRCLIB | empty | Standing In The Eyes Of The World / Ella · 240s · eligible；Standing In The Eyes Of The World / Ella · 242s · eligible；Standing In The Eyes Of The World / Ella · 244s · eligible；Standing In The Eyes Of The World / Ella · 245s · eligible；Standing In The Eyes Of The World / Ella · 246s · eligible |  |
| LRCMux | candidate | Standing In The Eyes Of The World / Ella · 243s · eligible | identity_ambiguous |
| NetEase | empty | Standing In The Eyes Of The World / Ella · 243.252s · ambiguous_gap；STANDING IN THE SUNSET GLOW The 1st movement：NOW AND THEN～The 2nd movement：GRIEVE OVER / 岩崎琢 · 1216s · title_mismatch；Standing In The Rain / Nell · 315.026s · title_mismatch；Standing In The Sun / Slash · 243.573s · title_mismatch；Standing In the Rain / Action Bronson/Mark Ronson/Dan Auerbach · 202.04s · title_mismatch |  |
| QQ | empty | Standing In The Eyes Of The World / ELLA · 243s · ambiguous_gap；Standing In The Eyes Of The World / ELLA · 244s · ambiguous_gap；Ring Ring Ring / S.H.E · 228s · title_mismatch；Roksta (Explicit) / Hunnid G/6IX/IJ · 225s · title_mismatch；Standing In The Eyes Of The World / Martin Looi · 231s · duration_over_8s |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:756564663 · YouTube Music** · `identity_ambiguous`

输入 · 習慣失戀 / 容祖兒 - Topic / Hopelessly Romantic Collection / 251.933s
清洗后 · 習慣失戀 / 容祖兒 / Hopelessly Romantic Collection / 251.933s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 习惯失恋 / 容祖儿 · 235s · eligible；习惯失恋 / 容祖儿 · 236s · eligible；习惯失恋 / 容祖儿 · 237s · eligible；习惯失恋 / 容祖儿 · 238s · eligible；习惯失恋 / 容祖儿 · 238.863s · eligible | identity_ambiguous |
| LRCLIB | candidate | 習慣失戀 / 容祖兒 · 249s · selected；習慣失戀 / 容祖兒 · 237s · eligible；習慣失戀 / 容祖兒 · 239s · eligible；習慣失戀 / 容祖兒 · 241s · eligible；習慣失戀 / 容祖兒 · 140s · duration_over_8s | identity_ambiguous |
| LRCMux | empty |  |  |
| NetEase | empty | 习惯失恋 / 容祖儿 · 236.653s · ambiguous_gap；习惯失恋 / 容祖儿 · 228.346s · duration_over_8s；习惯失恋 (Live In Hong Kong / 2015) / 容祖儿 · 240.21s · version_mismatch；习惯失恋 (Live) / 容祖儿 · 258.12s · version_mismatch；习惯失恋 (live) / 容祖儿 · 361.133s · version_mismatch |  |
| QQ | candidate | 习惯失恋 / 容祖儿 · 251.933s · selected；习惯失恋 / 容祖儿 · 236s · selected | identity_ambiguous |
| Soda | geo_or_empty_blocked |  |  |

### 450 首分层实弹 样本 · dirty_metadata

下列 15 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1506122309 · IINA** · `adapter_dropped`

输入 · 01. Frank Ocean - Dear April (Side A - Acoustic).flac /  /  / 231.040s

播放器适配器未产生曲目，未调用歌词来源。

**itunes:1704145516 · YouTube Music** · `adapter_dropped`

输入 · NewJeans - Beautiful Restriction (from "A Time Called You") [Music from The Netflix Series] (MV) /  /  / 247.453s

播放器适配器未产生曲目，未调用歌词来源。

**itunes:1753302922 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Pernah Memiliki (feat. David Noah) / D’MASIV & Rossa - Topic / Pernah Memiliki (feat. David Noah) - Single / 298.562s
清洗后 · Pernah Memiliki / D’MASIV & Rossa, David Noah / Pernah Memiliki (feat. David Noah) - Single / 298.562s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pernah Memiliki / d'Masiv、Rossa、David Noah · 280s · eligible；Pernah Memiliki / d'Masiv、Rossa、David Noah · 283s · eligible；Baila / David Noah · 163s · title_mismatch；Belum Siap Kehilangan (feat. David NOAH) / Stevan Pasaribu、David Noah · 300s · title_mismatch；Blind Date / David Noah、Simone Miller · 189s · title_mismatch |  |
| LRCLIB | empty | Pernah Memiliki / D'MASIV Feat. Rossa, David NOAH · 281.016s · eligible；Pernah Memiliki / D'MASIV, Rossa Feat David NOAH · 282s · eligible；Pernah Memiliki / D'MASIV Feat. Rossa, David NOAH · 4s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Pernah Memiliki / D'Masiv/Rossa/David NOAH · 280.961s · selected；Pernah Memiliki / GRAGIE · 256.898s · duration_over_8s；Seperti Ini / warto kunco · 123.014s · title_mismatch；Sudah Tak Mungkin / warto kunco · 125.942s · title_mismatch | identity_ambiguous |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:6781024200 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Queen - Under Pressure (feat. David Bowie) [4K] / Queen /  / 261.264s
清洗后 · Under Pressure / Queen, David Bowie /  / 261.264s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Under Pressure / David Bowie、Queen · 245s · eligible；Under Pressure / David Bowie、Queen · 248.816s · eligible；Under Pressure / Queen、David Bowie · 243s · eligible；Under Pressure / Queen、David Bowie · 245s · eligible；Under Pressure / Queen、David Bowie · 248s · eligible | identity_ambiguous |
| LRCLIB | empty | Under Pressure / Queen & David Bowie · 243s · eligible；Under Pressure / Queen & David Bowie · 246s · eligible；Under Pressure / Queen, David Bowie · 245s · eligible；Under Pressure / Queen, David Bowie · 248s · eligible；Under Pressure / Queen; David Bowie · 248s · eligible |  |
| LRCMux | empty | Under Pressure (Single Version; 2017 Remaster) / Queen · 248s · version_mismatch |  |
| NetEase | empty | Under Pressure / David Bowie/Queen · 240s · ambiguous_gap；Under Pressure / Queen/David Bowie · 244s · ambiguous_gap；Under Pressure / Queen/David Bowie · 244.807s · ambiguous_gap；Under Pressure / Queen/David Bowie · 245.146s · ambiguous_gap；Under Pressure / Queen/David Bowie · 245.266s · ambiguous_gap |  |
| QQ | candidate | Under Pressure / Queen/David Bowie · 261.264s · selected；Under Pressure / Queen/David Bowie · 245s · selected | identity_ambiguous |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1893742004 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · WDA (Whole Different Animal) [feat. G-DRAGON] / aespa - Topic / LEMONADE - The 2nd Album / 189.000s
清洗后 · WDA (Whole Different Animal) / aespa, G-DRAGON / LEMONADE - The 2nd Album / 189.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Armageddon / aespa · 196s · title_mismatch；Black / G-DRAGON、JENNIE · 205s · title_mismatch；Drama / aespa · 214s · title_mismatch；HOME SWEET HOME (feat. TAEYANG, DAESUNG) / G-DRAGON · 211s · title_mismatch；I NEED A GIRL / TAEYANG、G-DRAGON · 220s · title_mismatch |  |
| LRCLIB | empty | WDA (Whole Different Animal) / aespa Feat. G-Dragon · 175s · eligible；WDA (Whole Different Animal) / aespa feat. G-DRAGON · 174s · eligible；WDA (Whole Different Animal) / aespa feat. G‐DRAGON · 173s · eligible；WDA (Whole Different Animal) / aespa feat. G‐DRAGON · 174s · eligible；WDA (Whole Different Animal) / aespa feat. G‐DRAGON · 175s · eligible |  |
| LRCMux | empty | WDA (Whole Different Animal) (feat. G-DRAGON) / aespa · 174s · title_mismatch |  |
| NetEase | empty | WDA Whole Different Animal Feat.G-DRAGON / Semo · 199.157s · duration_over_8s；Black / G-DRAGON/JENNIE · 205.773s · title_mismatch；DRAMA / G-DRAGON · 234.772s · title_mismatch；HOME SWEET HOME / G-DRAGON/TAEYANG/DAESUNG · 211.33s · title_mismatch；TAKE ME / G-DRAGON · 219.004s · title_mismatch |  |
| QQ | empty | WDA (Whole Different Animal) /  · 189s · artist_mismatch；Wda (Whole Different Animal) / CHERRYWHISPER · 182s · artist_mismatch；WDA (Whole Different Animal) / TF/LongTran Final/Andree Son · 177s · duration_over_8s；Wda (Whole Different Animal) / 3MIX: SERENADE · 207s · duration_over_8s；Wda (Whole Different Animal) / KIM ZAMIR · 180s · duration_over_8s |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:723749025 · foobar2000** · `canonical_hit_with_changed_query`

输入 · Wir Sind Helden - Aurélie.mp3 /  /  / 213.160s
清洗后 · Aurélie.mp3 / Wir Sind Helden /  / 213.160s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Aurélie / Wir Sind Helden · 214s · title_mismatch；Believe Yourself / Kaeroll J、Wir Sind Helden、Brenn!、Bonny Light Horseman · 127s · title_mismatch；DENKMAL / HBz、Wir Sind Helden · 144s · title_mismatch；Die Nacht / Wir Sind Helden · 468s · title_mismatch；Du Erkennst Mich Nicht Wieder / Wir Sind Helden · 294s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:270148950 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - Je l'aime à mourir.m4a / Francis Cabrel /  / 163.253s
清洗后 · 03 - Je l'aime à mourir.m4a / Francis Cabrel /  / 163.253s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Boulevard de l'enfance / francis cabrel、Gauvain Sers · 214s · title_mismatch；C'est la faute à Dylan / C'est la Faute à Bashung、francis cabrel · 181s · title_mismatch；C'est quand le bonheur ? / francis cabrel · 318s · title_mismatch；Cara Mariuccia / Corsu - Mezu Mezu、A Filetta、francis cabrel · 219s · title_mismatch；Gardien de nuit / francis cabrel · 176s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | Je l'aime à mourir (Remastered) / Francis Cabrel · 163s · title_mismatch |  |
| NetEase | empty | Je L'Aime A Mourir / Francis Cabrel · 165.982s · title_mismatch；Je l'aime à mourir / Doll'/Francis Cabrel · 219.062s · title_mismatch；Je l'aime à mourir / Francis Cabrel · 163.305s · title_mismatch；Je l'aime à mourir / Francis Cabrel · 164.165s · title_mismatch；Je l'aime à mourir / Francis Cabrel/Roc Band · 219.062s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:280862228 · foobar2000** · `canonical_hit_with_changed_query`

输入 · La Oreja de Van Gogh - 20 de Enero.mp3 /  /  / 223.000s
清洗后 · 20 de Enero.mp3 / La Oreja de Van Gogh /  / 223.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 20 De Enero / Barbara Díaz Oficial · 225s · title_mismatch；20 De Enero / Pentagrama Fúnebre · 184s · title_mismatch；20 de Enero / Caradura · 182s · title_mismatch；20 de Enero / KeikoRH · 167s · title_mismatch；20 de Enero / NEGRZZ · 183s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | .MP3 / The Flashbulb · 214s · title_mismatch；.mp3 / Coupdekat · 183.428s · title_mismatch；.mp3 / Lemmy S · 135.455s · title_mismatch；.mp3 / Maeve Delia · 244.423s · title_mismatch；.mp3 / darnellsimon · 72.411s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | paused_host |  |  |

**itunes:6818204069 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. Marco Mengoni - Giornate perse.flac /  /  / 219.079s
清洗后 · Giornate perse.flac / 01. Marco Mengoni /  / 219.079s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Canto d’amore / Angelina Mango、Marco Mengoni · 194s · title_mismatch；Coming Home / Marco Mengoni · 177s · title_mismatch；Due Nuvole / Marco Mengoni、Ariete · 180s · title_mismatch；Due Vite / Marco Mengoni · 182s · title_mismatch；Due vite / MamaBaba、Marco Mengoni、Davide Petrella、Davide Simonetta · 222s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Due Vite / Marco Mengoni · 225.953s · title_mismatch；Esseri umani / Marco Mengoni · 212.453s · title_mismatch；Giornate perse / Marco Mengoni · 219.149s · title_mismatch；Hola (I Say) / Marco Mengoni/Tom Walker · 229.088s · title_mismatch；Io ti aspetto / Marco Mengoni · 227.346s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:982900728 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. Aizat Amdan - Langit Tetap Biru.flac /  /  / 255.382s
清洗后 · Langit Tetap Biru.flac / 01. Aizat Amdan /  / 255.382s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ajar Aku / Aizat Amdan、Sekumpulan Orang Gila · 233s · title_mismatch；Fasa Pelik Aizat / Aizat Amdan · 28s · title_mismatch；Hanya Kau Yang Mampu (Live) / Aizat Amdan · 274s · title_mismatch；Jerrypah (Live) / Aizat Amdan · 175s · title_mismatch；Jika Kau Ada Seseorang / Aizat Amdan · 223s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Langit Tetap Biru / Aizat Amdan · 255.381s · title_mismatch |  |
| QQ | empty | Cinta yang Tak Terucap / Amara Calloway · 156s · title_mismatch；Cintaku Terbang Di Langit Biru / Anie Carera · 273s · title_mismatch；Cintaku Terbang Di Langit Biru / Anie Carera/Deddy Dores · 273s · title_mismatch；Dalam Diam Ku Tatap Langit Biru / Muslih Al-Affasy · 199s · title_mismatch；Kopi HItam Pagi Ini / Natura Magica · 292s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:6773197762 · foobar2000** · `canonical_hit_with_changed_query`

输入 · Rossa - Lupakan Cinta.mp3 /  /  / 228.400s
清洗后 · Lupakan Cinta.mp3 / Rossa /  / 228.400s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | DJ LUPAKAN CINTA ROSSA / DJ VAIN · 268.426s · title_mismatch；DJ LUPAKAN CINTA ROSSA BREAKBEAT / BANG PATUR · 186.87s · title_mismatch；Lupakan Cinta / Rossa · 228.4s · title_mismatch；Lupakan Dua Cinta / DD Group · 312.957s · title_mismatch；Lupakan cinta / 3HUNDRED · 201.4s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:966805806 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - 匆匆那年.m4a / 王菲 /  / 241.000s
清洗后 · 03 - 匆匆那年.m4a / 王菲 /  / 241.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 《爱笑的天使》20周年合唱版 / 李嫣、窦靖童、王菲 · 215s · title_mismatch；世界赠予我的 / 王菲 · 244s · title_mismatch；主角 / 王菲 · 300s · title_mismatch；人间 / 王菲 · 285s · title_mismatch；人间 / 王菲 · 287s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一朵 / 白敬亭 · 202.161s · title_mismatch；信仰 (Live) / 张信哲 · 255.317s · title_mismatch；匆匆那年 / 王菲 · 240.991s · title_mismatch；匆匆那年 (Live) / 古巨基 · 258.508s · title_mismatch；匆匆那年 (纯音乐) / 梁翘柏 · 241s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:977068454 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. Red Velvet - Automatic.flac /  /  / 210.160s
清洗后 · Automatic.flac / 01. Red Velvet /  / 210.160s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 7월 7일 (One Of These Nights) / Red Velvet · 261s · title_mismatch；Bad Boy / Red Velvet · 210s · title_mismatch；Beautiful Christmas / Red Velvet、aespa · 209s · title_mismatch；Birthday / Red Velvet · 216s · title_mismatch；Celebrate / Red Velvet · 164s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | AUTOMATIC / Chancellor/Babylon/twlv/Moon Sujin/BIBI/Jiselle · 268.293s · title_mismatch；Automatic / Red Velvet · 210.16s · title_mismatch；Automatic / 宇多田ヒカル · 312.066s · title_mismatch；Automatic (Radio Live) / Red Velvet · 217.704s · title_mismatch；Bad Boy / Red Velvet · 210.817s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:6797407954 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - So Honey.m4a / King & Prince /  / 186.467s
清洗后 · 03 - So Honey.m4a / King & Prince /  / 186.467s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Dream in / King & Prince · 296s · title_mismatch；HEART / King & Prince · 228s · title_mismatch；HEART / King & Prince · 229s · title_mismatch；I promise / King & Prince · 272s · title_mismatch；Kiss & Cry / King & Prince · 237s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Drop The Beat (From "Mtv Hustle 03 Represent Episode 4") / Badshah/EPR Iyer/Dino James/Dee MC/100RBH/Badal/BasSick/Bob.B Randhawa/Burrah/Gaush/Kayden Sharma/Mrunal Shankar/Poet Shaf/Prince/Rap ID/Shady Mellow/Shen B/Uday Pandhi/vijay dada/Vish · 488.407s · title_mismatch；The Love for Three Oranges Suite, Op. 33bis: V. The Prince and Princess (Live) / BBC Symphony Orchestra/Геннадий Рождественский · 189.973s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:944321440 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. 周杰倫 - 算什麼男人.flac /  /  / 288.488s
清洗后 · 算什麼男人.flac / 01. 周杰倫 /  / 288.488s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 《算什么男人》周杰伦 / 黛嫣 · 301s · title_mismatch；搁浅 (周杰伦)(那些年超神Live现场) / 算什么男人 · 59s · title_mismatch；算什么男人 / 周杰伦 · 181s · title_mismatch；算什么男人 / 周杰伦 · 289s · title_mismatch；算什么男人 (2017地表最强世界巡回演唱会杭州站) / 周杰伦 · 231s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 你算什么男人（R&B版） / 刘好听 · 227.413s · title_mismatch；刀马旦 / 周杰伦/李玟 · 192s · title_mismatch；刀马旦 / 李玟/周杰伦 · 192.075s · title_mismatch；周杰伦“白色风车”Rock Beat / 何洛林 · 188.424s · title_mismatch；周杰伦即兴三键 / 酷少年-_- · 44.472s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

### 450 首分层实弹 样本 · provider_response_error

下列 1 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1440942184 · VLC** · `NetEase=invalid_response`

输入 · 03 - Flugzeuge im Bauch (Remastered 1999).m4a / Herbert Grönemeyer /  / 234.400s
清洗后 · 03 - Flugzeuge im Bauch (Remastered 1999).m4a / Herbert Grönemeyer /  / 234.400s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | Flugzeuge im Bauch / Herbert Grönemeyer · 231s · title_mismatch |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

### 450 首分层实弹 样本 · unclassified

下列 15 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1443318163 · YouTube Music** · `artist_mismatch`

输入 · 合久必婚 / 李克勤 & 陳苑淇 - Topic / 復克II / 208.773s
清洗后 · 合久必婚 / 李克勤 & 陳苑淇 / 復克II / 208.773s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 合久必婚 / 李克勤 · 192s · eligible；合久必婚 / 李克勤 · 192.653s · eligible；合久必婚 / 李克勤 · 193s · eligible；合久必婚 / 李克勤 · 193.503s · eligible；合久必婚 / 陈苑淇 · 188s · eligible | lower_rank |
| LRCLIB | empty | 合久必婚 / 李克勤 & 陳苑淇 · 194s · eligible；合久必婚 / 李克勤 / 陳苑淇 · 194s · eligible；合久必婚 / 李克勤, 陳苑淇 · 194s · eligible；合久必婚 / 李克勤.陳苑淇 · 196s · eligible；合久必婚 ? / 李克勤/陳苑淇 · 193s · eligible |  |
| LRCMux | candidate | 合久必婚 / 李克勤 · 193s · eligible |  |
| NetEase | empty | 合久必婚 / 李克勤/陈苑淇 · 193.373s · ambiguous_gap；合久必婚 / 李克勤 · 192.679s · ambiguous_gap；合久必婚 / 李克勤 · 193.373s · ambiguous_gap；合久必婚 (Live In Hong Kong / 2015) / 容祖儿/李克勤 · 251.448s · version_mismatch；合久必婚 (Live) / 李克勤 · 180.499s · version_mismatch |  |
| QQ | candidate | 合久必婚 / 李克勤 · 208.773s · selected；合久必婚 / 李克勤 · 193s · selected；合久必婚 / 左麟右李 · 208.773s · artist_mismatch；合久必婚 / 李克勤/陈逸璇 · 208.773s · artist_mismatch；合久必婚 / 谭咏麟/李克勤 · 208.773s · artist_mismatch | lower_rank |
| Soda | geo_or_empty_blocked |  |  |

**itunes:723749025 · YouTube Music** · `duration_over`

输入 · Wir Sind Helden - Aurélie (MV) /  /  / 228.160s
清洗后 · Aurélie / Wir Sind Helden /  / 228.160s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Aurélie / Wir Sind Helden · 213s · eligible；Aurélie / Wir Sind Helden · 214s · eligible；Aurélie (Die Deutschen Swingen Sehr Subtil)(Christoph Van Hal & The Double High C Big Band Version) / Wir Sind Helden · 177s · title_mismatch；Aurélie (Die Deutschen Tröten Sehr Subtil) / Wir Sind Helden · 204s · title_mismatch；Aurélie (FM4 Akustik Version) / Wir Sind Helden · 265s · title_mismatch |  |
| LRCLIB | candidate | Aurelie / Wir sind Helden · 224.711s · selected；Aurelie / Wir Sind Helden · 213s · eligible；Aurelie / Wir Sind Helden · 213.216s · eligible；Aurélie / Wir Sind Helden · 213s · eligible；Aurélie / Wir Sind Helden · 214.658s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Aurélie / Wir Sind Helden · 213.16s · ambiguous_gap；Aurélie / Wir Sind Helden · 214.186s · ambiguous_gap；Aurélie / Wir sind Helden · 214.186s · ambiguous_gap；Aurélie (C'est Pas Paris) / Wir Sind Helden · 205.386s · title_mismatch；Aurélie (Die Deutschen Swingen Sehr Subtil) (Christoph Van Hal & The Double High C Big Band Version) / Wir Sind Helden · 177.926s · title_mismatch |  |
| QQ | empty | Aurélie / Wir Sind Helden · 213s · ambiguous_gap；Aurélie / Wir Sind Helden · 219s · ambiguous_gap；Alles / Wir Sind Helden · 258s · title_mismatch；Aurélie / Colonel Reyel · 203s · duration_over_8s；Aurélie / ForeverSongs · 332s · duration_over_8s |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1229073401 · YouTube Music** · `duration_over`

输入 · Ending Scene (Lyrics) / IU - Topic /  / 264.242s
清洗后 · Ending Scene / IU /  / 264.242s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Blueming / IU · 217s · title_mismatch；Celebrity / IU · 195s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；Ending Scene Iu / Gentle Harmonics · 315s · title_mismatch；Love wins all / IU · 271s · title_mismatch |  |
| LRCLIB | candidate | Ending Scene / IU · 268s · selected；Ending Scene / IU · 269s · eligible；Ending Scene / IU · 249s · eligible；Ending Scene / IU · 251.24s · eligible；Ending Scene / IU · 4s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | empty | Blueming / IU · 217.053s · title_mismatch；Celebrity / IU · 195.546s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；Ending Scene Iu / Gentle Harmonics · 315.048s · title_mismatch；Last Scene (Feat. 원슈타인) / IU/Wonstein · 243s · title_mismatch |  |
| QQ | empty | Ending Scene / 珉豪 · 264.242s · artist_mismatch；Blueming / IU · 217s · title_mismatch；Celebrity / IU · 195s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；Ending Scene / TSS · 165s · duration_over_8s |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1440942184 · Soda Music** · `no_candidates`

输入 · Flugzeuge im Bauch (Remastered 1999) / Herbert Grönemeyer / 4630 Bochum (Remastered 1999) / 234.400s
清洗后 · Flugzeuge im Bauch (Remastered 1999) / Herbert Grönemeyer / 4630 Bochum (Remastered 1999) / 234.400s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Demo / Herbert Grönemeyer · 209s · title_mismatch；Flugzeuge I'm Bauch / Herbert Grönemeyer · 252s · version_mismatch；Flugzeuge I'm Bauch (Live) / Herbert Grönemeyer · 263s · version_mismatch；Flugzeuge im Bauch / Dagobert Schlager、Herbert Grönemeyer · 215s · version_mismatch；Flugzeuge im Bauch / HIT-Bande、Herbert Grönemeyer · 217s · version_mismatch |  |
| LRCLIB | empty | Flugzeuge im Bauch (Remastered 1999) / Grönemeyer, Herbert · 234s · artist_mismatch |  |
| LRCMux | empty | Flugzeuge im Bauch (Remastered 2016) / Herbert Grönemeyer · 234s · version_mismatch |  |
| NetEase | empty | Flugzeuge Im Bauch / Herbert Grönemeyer · 233.72s · version_mismatch；Flugzeuge Im Bauch / Herbert Grönemeyer · 349.373s · version_mismatch；Flugzeuge im Bauch / Herbert Grönemeyer · 234.382s · version_mismatch；Flugzeuge im Bauch / Herbert Grönemeyer/Rundfunkchor Berlin · 261.472s · version_mismatch；Flugzeuge im Bauch / Lisa Bund · 179.699s · version_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1576350174 · Soda Music** · `no_candidates`

输入 · My Universe / Coldplay X BTS /  / 226.198s
清洗后 · My Universe / Coldplay X BTS /  / 226.198s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | My Universe / Coldplay、BTS (防弹少年团) · 226s · artist_mismatch；My Universe / Coldplay、BTS (防弹少年团) · 228s · artist_mismatch；Dimple / BTS (防弹少年团) · 196s · title_mismatch；Dynamite / BTS (防弹少年团) · 199s · title_mismatch；FAKE LOVE / BTS (防弹少年团) · 242s · title_mismatch |  |
| LRCLIB | empty | My Universe / Coldplay X BTS · 226s · eligible；My Universe / Coldplay X BTS · 228s · eligible；My Universe / Coldplay X Bts · 226s · eligible；My Universe / Coldplay X Bts · 228s · eligible；My Universe / Coldplay x BTS · 225s · eligible |  |
| LRCMux | empty | My Universe / Coldplay · 226s · artist_mismatch |  |
| NetEase | empty | My Universe / Coldplay/BTS (防弹少年团) · 226.198s · artist_mismatch；My Universe / Coldplay/BTS (防弹少年团) · 228s · artist_mismatch；My Universe (Acoustic Version) / Coldplay/BTS (防弹少年团) · 223.268s · version_mismatch；My Universe (Galantis Remix) / Coldplay/BTS (防弹少年团)/Galantis · 224.908s · version_mismatch；My Universe (Instrumental) / Coldplay/BTS (防弹少年团) · 228s · version_mismatch |  |
| QQ | empty | My Universe / Advanced/PLZY/Celine · 226.198s · artist_mismatch；My Universe / Coldplay/BTS · 226.198s · artist_mismatch；My Universe / 如果吃东西不能让你快乐 · 226.198s · artist_mismatch；My Universe (승민, 아이엔 Feat. 창빈) / Stray Kids · 226.198s · artist_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1779704235 · NetEase Cloud Music** · `no_candidates`

输入 · Indahnya Cinta / Nidji / Liberty Victory / 231.120s
清洗后 · Indahnya Cinta / Nidji / Liberty Victory / 231.120s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Indahnya Cinta / Nidji · 231s · eligible |  |
| LRCLIB | empty | Indahnya Cinta / Nidji · 231s · eligible；Indahnya Cinta / Nidji · 233.926s · eligible；Indahnya Cinta / Nidji - lagubebass.blogspot.com · 233s · artist_mismatch；Indahnya Cinta / Nidji - lagubebass.blogspot.com · 234s · artist_mismatch；Indahnya Cinta / Nidji · 244.947s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | empty | Indahnya Cinta / Nidji · 231.084s · selected |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1148682014 · NetEase Cloud Music** · `no_candidates`

输入 · 夜咄ディセイブ (feat. メイリア & LiSA) / じん feat. LiSA & メイリア from GARNiDELiA / MEKAKUCITY M’s 2 ~メカクシティアクターズ・ヴォーカル&サウンド コレクション~ / 201.426s
清洗后 · 夜咄ディセイブ (feat. メイリア & LiSA) / じん feat. LiSA & メイリア from GARNiDELiA / MEKAKUCITY M’s 2 ~メカクシティアクターズ・ヴォーカル&サウンド コレクション~ / 201.426s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 夜咄ディセイブ / じん、LiSA、美依礼芽MARiA · 201s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Dream / LISA · 223.716s · title_mismatch；Error / GARNiDELiA · 300.627s · title_mismatch；LALISA / LISA · 200.689s · title_mismatch；crossing field / LiSA · 250.946s · title_mismatch；桃源恋歌 / GARNiDELiA · 229.92s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1848810450 · NetEase Cloud Music** · `no_candidates`

输入 · Kesuma / Siti Nurhaliza / Gema Bumantara / 231.339s
清洗后 · Kesuma / Siti Nurhaliza / Gema Bumantara / 231.339s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Kesuma / Dato Siti Nurhaliza · 231s · artist_mismatch；Amboo / Siti Nurhaliza · 145s · title_mismatch；Bukan Cinta Biasa / Siti Nurhaliza · 266s · title_mismatch；Cari negri lain / Siti Nurhaliza · 133s · title_mismatch；Cinta tak Berganti / Siti Nurhaliza · 285s · title_mismatch |  |
| LRCLIB | empty | Kesuma / Dato' Sri Siti Nurhaliza · 231s · artist_mismatch；Kesuma / Dato' Sri Siti Nurhaliza · 231.34s · artist_mismatch；Kesuma / Dato' Sri Siti Nurhaliza · 232s · artist_mismatch |  |
| LRCMux | empty | Kesuma / Dato' Sri Siti Nurhaliza · 231s · artist_mismatch |  |
| NetEase | empty | Kesuma / Dato' Sri Siti Nurhaliza · 231.339s · artist_mismatch；Aku Cinta Padamu / Siti Nurhaliza · 328.045s · title_mismatch；Biarlah Rahsia / Siti Nurhaliza · 249.786s · title_mismatch；Bukan Cinta Biasa / Siti Nurhaliza · 266.92s · title_mismatch；Cinta Tak Berganti / Siti Nurhaliza · 285.92s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:201570865 · Kugou Music** · `no_candidates`

输入 · 長城 / Beyond /  / 290.160s
清洗后 · 長城 / Beyond /  / 290.160s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Amani / BEYOND · 288s · title_mismatch；Amani / BEYOND · 289s · title_mismatch；不再犹豫 / BEYOND · 249s · title_mismatch；不再犹豫 / BEYOND · 250s · title_mismatch；不再犹豫 / BEYOND · 251s · title_mismatch |  |
| LRCLIB | empty | 長城 / Beyond · 289.213s · eligible；長城 / Beyond · 290s · eligible；長城 / Beyond · 290.226s · eligible；長城 / Beyond · 290.664s · eligible；長城 / Beyond · 291s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Amani / Beyond · 289.36s · title_mismatch；冷雨夜 / Beyond · 299.8s · title_mismatch；可否冲破 / Beyond · 285.506s · title_mismatch；大地 / Beyond · 260.52s · title_mismatch；灰色轨迹 / Beyond · 324.986s · title_mismatch |  |
| QQ | empty | 长城 / DJ大乔 · 290.16s · artist_mismatch；长城 / 马思唯 · 290.16s · artist_mismatch；缘分一道桥 / 王力宏/谭维维 · 290.16s · title_mismatch；饕餮 / 南征北战NZBZ · 290.16s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1533958035 · YouTube Music** · `rejected`

输入 · Zu spät【動態歌詞】 / Die Ärzte - Topic /  / 180.280s
清洗后 · Zu spät / Die Ärzte /  / 180.280s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Zu spät / Die Arzte · 165s · eligible；Zu Spät / Mr.Poetik、H1 · 185s · artist_mismatch；Zu Spät / Nixallein · 183s · artist_mismatch；Zu spät / TAIVERO · 176s · artist_mismatch；Zu spät / KIYARA · 187s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | Zu Spät / Die Ärzte · 194s · eligible | album_version_mismatch |
| NetEase | empty | Zu Spät / Die Ärzte · 165.28s · ambiguous_gap；Zu spät / Die Ärzte · 165.041s · ambiguous_gap；Zu spät / Die Ärzte · 165.28s · ambiguous_gap；Zu Spät / Die Ärzte · 221.72s · duration_over_8s；Zu Spät (Single Remix '85 Live) / Die Ärzte · 195.134s · version_mismatch |  |
| QQ | empty |  |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1394013614 · YouTube Music** · `rejected`

输入 · Official髭男dism - 115万キロのフィルム (Official Video) / Official髭男dism /  / 339.633s
清洗后 · 115万キロのフィルム / Official髭男dism /  / 339.633s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 115万キロのフィルム / Official髭男dism · 337s · eligible；115万キロのフィルム / Official髭男dism · 324s · eligible；115万キロのフィルム / Official髭男dism (OFFICIAL HIGE DANDISM) · 337.293s · artist_mismatch；115万キロのフィルム / Official髭男dism · 30s · duration_over_8s；115万キロのフィルム / Official髭男dism · 377s · duration_over_8s |  |
| LRCLIB | candidate | 115万キロのフィルム / Official髭男dism · 337.266s · selected；115万キロのフィルム / Official髭男dism · 324s · eligible；115万キロのフィルム / Official髭男dism · 324.64s · eligible；115万キロのフィルム / Official髭男dism · 325s · eligible；115万キロのフィルム / Official髭男dism · 326s · eligible | identity_ambiguous |
| LRCMux | empty | 115万キロのフィルム (OFFICIAL HIGE DANDISM LIVE at STADIUM 2025) / Official髭男dism · 393s · version_mismatch |  |
| NetEase | candidate | 115万キロのフィルム / Official髭男dism · 337.266s · selected；115万キロのフィルム / Official髭男dism · 324.633s · duration_over_8s；115万キロのフィルム / Official髭男dism · 377.946s · duration_over_8s；115万キロのフィルム (Live) / Official髭男dism · 387.973s · version_mismatch；115万キロのフィルム (OFFICIAL HIGE DANDISM LIVE at STADIUM 2025) / Official髭男dism · 392.973s · version_mismatch | identity_ambiguous |
| QQ | empty | 115万キロのフィルム / Official髭男dism · 339.633s · selected；115万キロのフィルム / Lefty hand cream · 339.633s · artist_mismatch；115万キロのフィルム / SEOK MATTHEW (ZEROBASEONE) · 339.633s · artist_mismatch；115万キロのフィルム / 茶泡饭/春茶 · 339.633s · artist_mismatch；115万キロのフィルム (115万千米的胶片) / Official髭男dism · 324s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1820264153 · YouTube Music** · `rejected`

输入 · Strategy【動態歌詞】 / TWICE - Topic /  / 183.646s
清洗后 · Strategy / TWICE /  / 183.646s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Strategy / TWICE · 166s · eligible；Strategy / TWICE · 168s · eligible；Strategy (2025 THIS IS FOR巡演布拉坎站) / TWICE · 168s · eligible；Strategy (feat. Megan Thee Stallion) / TWICE、Megan Thee Stallion · 201s · eligible；Feel Special / TWICE · 206s · title_mismatch |  |
| LRCLIB | empty | Strategy / TWICE · 166s · eligible；Strategy / TWICE · 167s · eligible；Strategy / TWICE · 169s · eligible；Strategy / TWICE · 201.76s · eligible；Strategy / Twice · 169s · eligible |  |
| LRCMux | candidate | Strategy (feat. Megan Thee Stallion) / TWICE · 201s · eligible | resolver_metadata_unverified |
| NetEase | empty | Strategy / TWICE · 166.773s · ambiguous_gap；Strategy / TWICE · 168.645s · ambiguous_gap；Strategy (feat. Megan Thee Stallion) / TWICE/Megan Thee Stallion · 201.76s · ambiguous_gap；Strategy (House) / TWICE · 180.158s · title_mismatch；Strategy (Instrumental) / TWICE · 166.773s · version_mismatch |  |
| QQ | empty | Strategy / TWICE · 183.646s · ambiguous_gap；Strategy / TWICE/李泳知 · 183.646s · ambiguous_gap；Strategy (feat. Megan Thee Stallion) / TWICE/Megan Thee Stallion · 183.646s · ambiguous_gap；Strategy / TWICE · 166s · ambiguous_gap；Strategy / TWICE · 168s · ambiguous_gap |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:6781081109 · YouTube Music** · `duration_over`

输入 · Queen - I Want It All (MV) /  /  / 256.560s
清洗后 · I Want It All / Queen /  / 256.560s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | I Want It All / Queen · 258s · eligible；I Want It All / Queen · 258.664s · eligible；I Want It All / Queen · 250s · eligible；I Want It All / Queen · 241s · eligible；I Want It All / Queen · 271s · eligible |  |
| LRCLIB | empty | I Want It All / Queen · 242s · eligible；I want it all / Queen · 242s · eligible；I Want It All / Queen · 375s · duration_over_8s；I Want It All -  I Want It All (EP) / Queen · 242s · title_mismatch；I want it all (i want it all single) / Queen · 240.901s · title_mismatch |  |
| LRCMux | empty | I Want It All / Queen · 281s · duration_over_8s |  |
| NetEase | empty | I Want It All / Queen · 241.253s · ambiguous_gap；I Want It All / Queen · 241.293s · ambiguous_gap；I Want It All / Queen · 241.301s · ambiguous_gap；I Want It All / Queen · 241.528s · ambiguous_gap；I Want It All / Queen · 270.866s · ambiguous_gap |  |
| QQ | candidate | I Want It All / Queen · 256.56s · ambiguous_gap；I Want It All / Queen · 258s · selected；I Want it All / Queen · 256.56s · ambiguous_gap；I Want it All / Queen · 270s · duration_over_8s；Bohemian Rhapsody (Live Aid) / Queen · 147s · title_mismatch | lower_rank |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1667204616 · YouTube Music** · `duration_over`

输入 · Bawa Dia Kembali (Official Audio) / Mahalini / fábula / 241.774s
清洗后 · Bawa Dia Kembali / Mahalini / fábula / 241.774s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Bawa Dia Kembali / Mahalini · 226s · eligible；Bawa Dia Kembali / Mahalini · 251s · eligible；Bawa Dia Kembali / Mahalini、Nuca · 251s · eligible；Bawa Dia Kembali / Anindhita Febri · 259s · duration_over_8s；Bawa Dia Kembali / Clarryna · 261s · duration_over_8s |  |
| LRCLIB | candidate | Bawa Dia Kembali / Mahalini · 242s · selected |  |
| LRCMux | candidate | Bawa Dia Kembali / Mahalini · 251s · eligible | resolver_metadata_unverified |
| NetEase | empty | Bawa Dia Kembali / Mahalini · 226.752s · ambiguous_gap；Bawa Dia Kembali / Mahalini · 251.942s · ambiguous_gap；Bawa Dia Kembali / Arumaya · 241.302s · artist_mismatch；Bawa Dia Kembali / Nabila Maharani · 261.05s · duration_over_8s；BAWA DIA KEMBALI / Tunes ID RMX · 218.615s · duration_over_8s |  |
| QQ | empty | Bawa Dia Kembali / Mahalini · 226s · ambiguous_gap；Bawa Dia Kembali / Mahalini · 251s · ambiguous_gap；Bawa Dia Kembali / Mahalini/Nuca · 251s · ambiguous_gap；Bawa Dia Kembali / Clarryna · 261s · duration_over_8s；Bawa Dia Kembali / For Your Night · 228s · duration_over_8s |  |
| Soda | geo_or_empty_blocked |  |  |

**itunes:1628261505 · YouTube Music** · `duration_over`

输入 · Official髭男dism - ミックスナッツ (Official Video) / Official髭男dism /  / 228.987s
清洗后 · ミックスナッツ / Official髭男dism /  / 228.987s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | ミックスナッツ / Official髭男dism · 230s · eligible；ミックスナッツ / Official髭男dism · 231s · eligible；ミックスナッツ / Official髭男dism · 211s · eligible；ミックスナッツ / Official髭男dism · 213s · eligible；Cry Baby / Official髭男dism · 240s · title_mismatch |  |
| LRCLIB | candidate | ミックスナッツ / Official髭男dism · 229s · eligible；ミックスナッツ / Official髭男dism · 230s · selected；ミックスナッツ / Official髭男dism · 211s · eligible；ミックスナッツ / Official髭男dism · 213s · eligible；ミックスナッツ / Official髭男dism · 214s · eligible | lower_rank |
| LRCMux | empty | ミックスナッツ (OFFICIAL HIGE DANDISM LIVE at STADIUM 2025) / Official髭男dism · 231s · version_mismatch |  |
| NetEase | empty | ミックスナッツ / Official髭男dism · 211.348s · ambiguous_gap；ミックスナッツ / Official髭男dism · 213.438s · ambiguous_gap；ミックスナッツ / Official髭男dism · 213.986s · ambiguous_gap；Anarchy / Official髭男dism · 269.72s · title_mismatch；Choral A / Official髭男dism · 239.2s · title_mismatch |  |
| QQ | empty | ミックスナッツ / Official髭男dism · 228.987s · selected；ミックスナッツ (MIXED NUTS) / Official髭男dism · 213s · title_mismatch |  |
| Soda | geo_or_empty_blocked |  |  |
