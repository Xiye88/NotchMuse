# NotchMuse 歌词匹配 Round 1 基线

状态 **未完成全量基线**

- 基线分支基于 main 的 d05b8d1。七个非汽水桶合计 3,600 首，全部逐条对应已冻结的 iTunes 响应。韩语艺人用美区 storefront 取样，韩区 storefront 的同批搜索无结果。
- 18 首小样包含 15 首人声和 3 首守卫。前 10 首来自已有 800 首基准，其余 8 首来自本轮 450 首分层草案。小样覆盖 90 个软件原型评测和 18 个配对控制。
- 汽水专项关键词与已知歌手/曲名的搜索反复返回 HTTP 200、0 字节正文。真实汽水专项冻结 0/400 首，正式 500 首实弹和 4,000 首离线基线均未执行。汽水软件原型的小样命中由其他来源提供。
- 小样共冻结 411 次上游 HTTP 尝试。补测 159 次请求的起止时刻可核验，最大同时在途 2 个，同主机最短启动间隔 3.2006 秒。最后一次回放命中磁盘 1,138 次，联网 0 次，快照缺失 0 次。
- 原始响应保存在 .build/lyrics-4000/metadata 和 .build/lyrics-4000/http/v2。正式分层榜单、每类 10–20 个样本和六源完整贡献率需要全量采集与复核。

人声命中按产出带时轴歌词且候选与曲库标题、歌手、版本及时长相容，或汽水原生 ID 相同统计。元数据相容属于代理指标，仍需核验录音、歌词语言与时间轴。语种标签来自艺人或市场分层。

快照模式运行生产播放器解析、六个生产来源适配器、TrackMatcher 和 LyricsSelection。六源收集等待所有来源完成，播放时限与提前结束策略未纳入。Canonical 是未污染输入的配对控制，不计入五个原型分母。HTTP 快照路径使用 `v2/<key>.plist`，逐次尝试的原始正文、响应头和状态留在本地缓存。

纯音乐、钢琴和伴奏收到任何带时轴歌词均算误配。Live 守卫只有被替换成不相容录音时才算误配。守卫缺少充分证据时单独保留为待判定。缺包、解析异常和限流均占用评测分母，需结合六源完整列看待命中率。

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

## 复跑命令

曲库构建返回 0 后会生成 4,000 首主清单、500 首实弹清单和五个原型的输入。配额不足时返回 2 并写入本地缓存下的 partial-fixtures。运行同一条 capture 命令会复用已完成请求并接着冻结缓存缺失项。上游恢复后使用 `--retry-failures yes` 重新采集失败项。

```sh
python3 -B scripts/build_4000_fixtures.py && (
  set -e
  cache=.build/lyrics-4000/http-full
  profiles=scripts/fixtures/benchmark_profiles.tsv
  run=scripts/run_7platform_benchmark.sh
  live=scripts/fixtures/benchmark_500_live.tsv
  catalog=scripts/fixtures/benchmark_4000_catalog.tsv
  $run --round1 --mode capture --catalog $live --profiles $profiles --http-cache $cache --rows .build/lyrics-4000/live.jsonl
  $run --round1 --mode capture --catalog $catalog --profiles $profiles --http-cache $cache --rows .build/lyrics-4000/capture.jsonl
  $run --round1 --mode replay --catalog $catalog --profiles $profiles --http-cache $cache --rows .build/lyrics-4000/replay.jsonl
  python3 -B scripts/report_4000_benchmark.py --catalog $catalog --live-catalog $live \
    --live-rows .build/lyrics-4000/live.jsonl --replay-rows .build/lyrics-4000/replay.jsonl --output docs/benchmarks
)
```

## Round 2 候选方向

1. 优先处理本地文件名中的音轨前缀和扩展名，再按可识别的 Artist - Title 分割补齐空 artist。小样本地原型 0/15，15 个配对控制均命中。
2. 用配对原始时长验证 YouTube 的回退查询与选择时长边界。跳樓機发生 ambiguous_gap，Dance For You 在三个元数据相容候选间触发 content_ambiguity。
3. 复核空专辑时孤源的录音绑定。Pagi Yang Gelap 在国产原型和 YouTube 均只有候选 LRCMux 返回约 244 秒的相容歌词，两次触发 resolver_metadata_unverified。
4. 检查同名多版本的候选排序。20 de Enero 的 YouTube 输入 238 秒，选中 LRCLIB 的 237.34 秒候选。曲库为 223 秒，QQ 返回 223 秒候选，选择层将其排在后面。
5. 恢复汽水公开搜索的有效响应，再用真实串烧、DJ、翻唱、降调及无专辑样本校验该源的增益和误配。已有小样无法量化该源贡献。

## 500 首实弹 覆盖

观测 0 首、0 个原型评测。人声未命中或选择不相容共 0 个。守卫待判定 0 个。

## 500 首实弹 分桶

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| chinese | 0/0 | — | 0 | 0/0 | — | 0 |
| western | 0/0 | — | 0 | 0/0 | — | 0 |
| japan | 0/0 | — | 0 | 0/0 | — | 0 |
| korea | 0/0 | — | 0 | 0/0 | — | 0 |
| southeast_asia | 0/0 | — | 0 | 0/0 | — | 0 |
| europe | 0/0 | — | 0 | 0/0 | — | 0 |
| soda_special | 0/0 | — | 0 | 0/0 | — | 0 |
| guard | 0/0 | — | 0 | 0/0 | — | 0 |

## 500 首实弹 分语种

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|

## 500 首实弹 分软件原型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| standard | 0/0 | — | 0 | 0/0 | — | 0 |
| domestic | 0/0 | — | 0 | 0/0 | — | 0 |
| soda | 0/0 | — | 0 | 0/0 | — | 0 |
| youtube | 0/0 | — | 0 | 0/0 | — | 0 |
| local_file | 0/0 | — | 0 | 0/0 | — | 0 |

## 500 首实弹 汽水专项分原型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| standard | 0/0 | — | 0 | 0/0 | — | 0 |
| domestic | 0/0 | — | 0 | 0/0 | — | 0 |
| soda | 0/0 | — | 0 | 0/0 | — | 0 |
| youtube | 0/0 | — | 0 | 0/0 | — | 0 |
| local_file | 0/0 | — | 0 | 0/0 | — | 0 |

## 500 首实弹 守卫分类型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|

## 500 首实弹 失败根因

`source_miss` 要求六源完成且观测到的查询未提供相容候选。该结论仅针对本次查询。其他来源不可用时，任务仍可记录已观测到的匹配或选择拒绝。

| 根因 | 次数 | 占人声失败 | 子原因 |
|---|---:|---:|---|
| source_miss | 0 | — |  |
| matcher_reject | 0 | — |  |
| selection_reject | 0 | — |  |
| dirty_metadata | 0 | — |  |
| network_or_ratelimit | 0 | — |  |
| provider_response_error | 0 | — |  |
| snapshot_missing | 0 | — |  |
| unclassified | 0 | — |  |
| guard_false_match | 0 | — |  |

## 500 首实弹 来源贡献

候选数和选中数按已观测证据汇总。移除贡献按移除该源后失去确认命中计数。独家命中表示六源证据完整且只有该源提供相容带时轴候选。分语种明细和每次请求的快照键见 summary.json。

| 源 | 状态计数 | 相容候选 | 赢家 | 已观测移除贡献 | 六源完整移除贡献 | 六源完整独家命中 |
|---|---|---:|---:|---:|---:|---:|
| LRCLIB |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| NetEase |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| LRCMux |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| QQ |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| Kugou |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| Soda |  | 0 | 0 | 0 | 0 (—) | 0 (—) |

## 4000 首离线回放 覆盖

观测 0 首、0 个原型评测。人声未命中或选择不相容共 0 个。守卫待判定 0 个。

## 4000 首离线回放 分桶

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| chinese | 0/0 | — | 0 | 0/0 | — | 0 |
| western | 0/0 | — | 0 | 0/0 | — | 0 |
| japan | 0/0 | — | 0 | 0/0 | — | 0 |
| korea | 0/0 | — | 0 | 0/0 | — | 0 |
| southeast_asia | 0/0 | — | 0 | 0/0 | — | 0 |
| europe | 0/0 | — | 0 | 0/0 | — | 0 |
| soda_special | 0/0 | — | 0 | 0/0 | — | 0 |
| guard | 0/0 | — | 0 | 0/0 | — | 0 |

## 4000 首离线回放 分语种

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|

## 4000 首离线回放 分软件原型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| standard | 0/0 | — | 0 | 0/0 | — | 0 |
| domestic | 0/0 | — | 0 | 0/0 | — | 0 |
| soda | 0/0 | — | 0 | 0/0 | — | 0 |
| youtube | 0/0 | — | 0 | 0/0 | — | 0 |
| local_file | 0/0 | — | 0 | 0/0 | — | 0 |

## 4000 首离线回放 汽水专项分原型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| standard | 0/0 | — | 0 | 0/0 | — | 0 |
| domestic | 0/0 | — | 0 | 0/0 | — | 0 |
| soda | 0/0 | — | 0 | 0/0 | — | 0 |
| youtube | 0/0 | — | 0 | 0/0 | — | 0 |
| local_file | 0/0 | — | 0 | 0/0 | — | 0 |

## 4000 首离线回放 守卫分类型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|

## 4000 首离线回放 失败根因

`source_miss` 要求六源完成且观测到的查询未提供相容候选。该结论仅针对本次查询。其他来源不可用时，任务仍可记录已观测到的匹配或选择拒绝。

| 根因 | 次数 | 占人声失败 | 子原因 |
|---|---:|---:|---|
| source_miss | 0 | — |  |
| matcher_reject | 0 | — |  |
| selection_reject | 0 | — |  |
| dirty_metadata | 0 | — |  |
| network_or_ratelimit | 0 | — |  |
| provider_response_error | 0 | — |  |
| snapshot_missing | 0 | — |  |
| unclassified | 0 | — |  |
| guard_false_match | 0 | — |  |

## 4000 首离线回放 来源贡献

候选数和选中数按已观测证据汇总。移除贡献按移除该源后失去确认命中计数。独家命中表示六源证据完整且只有该源提供相容带时轴候选。分语种明细和每次请求的快照键见 summary.json。

| 源 | 状态计数 | 相容候选 | 赢家 | 已观测移除贡献 | 六源完整移除贡献 | 六源完整独家命中 |
|---|---|---:|---:|---:|---:|---:|
| LRCLIB |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| NetEase |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| LRCMux |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| QQ |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| Kugou |  | 0 | 0 | 0 | 0 (—) | 0 (—) |
| Soda |  | 0 | 0 | 0 | 0 (—) | 0 (—) |

## 小样验证 覆盖

观测 18 首、90 个原型评测。人声未命中或选择不相容共 20 个。守卫待判定 11 个。

## 小样验证 分桶

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| chinese | 0/0 | — | 0 | 0/0 | — | 0 |
| western | 0/0 | — | 0 | 0/0 | — | 0 |
| japan | 0/0 | — | 0 | 0/0 | — | 0 |
| korea | 0/0 | — | 0 | 0/0 | — | 0 |
| southeast_asia | 6/10 | 60.0% | 0 | 0/0 | — | 0 |
| europe | 15/20 | 75.0% | 0 | 0/0 | — | 0 |
| soda_special | 0/0 | — | 0 | 0/0 | — | 0 |
| guard | 0/0 | — | 0 | 0/4 | 0.0% | 2 |
| viral_chart_ost | 3/5 | 60.0% | 0 | 0/0 | — | 0 |
| mandopop | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| cantopop | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| mainland_online | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| western_pop | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| western_rock | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| rnb_hiphop | 3/5 | 60.0% | 0 | 0/0 | — | 0 |
| jpop_anime | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| kpop | 4/5 | 80.0% | 0 | 0/0 | — | 0 |

## 小样验证 分语种

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| de | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| en | 11/15 | 73.3% | 0 | 0/2 | 0.0% | 2 |
| es | 3/5 | 60.0% | 0 | 0/0 | — | 0 |
| fr | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| id | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| it | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| ja | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| ko | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| ms | 2/5 | 40.0% | 0 | 0/0 | — | 0 |
| none | 0/0 | — | 0 | 0/2 | 0.0% | 0 |
| und | 3/5 | 60.0% | 0 | 0/0 | — | 0 |
| yue | 4/5 | 80.0% | 0 | 0/0 | — | 0 |
| zh-Hans | 8/10 | 80.0% | 0 | 0/0 | — | 0 |

## 小样验证 分软件原型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| standard | 15/15 | 100.0% | 0 | 0/1 | 0.0% | 1 |
| domestic | 14/15 | 93.3% | 0 | 0/1 | 0.0% | 1 |
| soda | 15/15 | 100.0% | 0 | 0/0 | — | 0 |
| youtube | 11/15 | 73.3% | 0 | 0/1 | 0.0% | 0 |
| local_file | 0/15 | 0.0% | 0 | 0/1 | 0.0% | 0 |

## 小样验证 汽水专项分原型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| standard | 0/0 | — | 0 | 0/0 | — | 0 |
| domestic | 0/0 | — | 0 | 0/0 | — | 0 |
| soda | 0/0 | — | 0 | 0/0 | — | 0 |
| youtube | 0/0 | — | 0 | 0/0 | — | 0 |
| local_file | 0/0 | — | 0 | 0/0 | — | 0 |

## 小样验证 守卫分类型

| 分层 | 人声确认命中 / 已评测 | 命中率 | 人声六源完整 | 守卫误配 / 可判定 | 守卫误配率 | Live 正配 |
|---|---:|---:|---:|---:|---:|---:|
| piano | 0/0 | — | 0 | 0/0 | — | 0 |
| backing | 0/0 | — | 0 | 0/2 | 0.0% | 0 |
| live | 0/0 | — | 0 | 0/2 | 0.0% | 2 |

## 小样验证 失败根因

`source_miss` 要求六源完成且观测到的查询未提供相容候选。该结论仅针对本次查询。其他来源不可用时，任务仍可记录已观测到的匹配或选择拒绝。

| 根因 | 次数 | 占人声失败 | 子原因 |
|---|---:|---:|---|
| source_miss | 0 | 0.0% |  |
| matcher_reject | 1 | 5.0% | ambiguous_gap × 1 |
| selection_reject | 4 | 20.0% | resolver_metadata_unverified × 2, content_ambiguity × 1, qualified_candidate_lost_to_duration_over × 1 |
| dirty_metadata | 15 | 75.0% | canonical_hit_with_changed_query × 15 |
| network_or_ratelimit | 0 | 0.0% |  |
| provider_response_error | 0 | 0.0% |  |
| snapshot_missing | 0 | 0.0% |  |
| unclassified | 0 | 0.0% |  |
| guard_false_match | 0 | — |  |

## 小样验证 来源贡献

候选数和选中数按已观测证据汇总。移除贡献按移除该源后失去确认命中计数。独家命中表示六源证据完整且只有该源提供相容带时轴候选。分语种明细和每次请求的快照键见 summary.json。

| 源 | 状态计数 | 相容候选 | 赢家 | 已观测移除贡献 | 六源完整移除贡献 | 六源完整独家命中 |
|---|---|---:|---:|---:|---:|---:|
| LRCLIB | empty 57, candidate 31 | 28 | 5 | 5 | 0 (—) | 0 (—) |
| NetEase | empty 62, candidate 25, invalid_response 1 | 21 | 9 | 3 | 0 (—) | 0 (—) |
| LRCMux | candidate 45, empty 43 | 35 | 8 | 2 | 0 (—) | 0 (—) |
| QQ | empty 56, candidate 32 | 32 | 4 | 4 | 0 (—) | 0 (—) |
| Kugou | candidate 46, empty 42 | 41 | 29 | 2 | 0 (—) | 0 (—) |
| Soda | invalid_response 59, paused_host 29 | 0 | 0 | 0 | 0 (—) | 0 (—) |

### 小样验证 样本 · matcher_reject

下列 1 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1790602218 · YouTube Music** · `ambiguous_gap`

输入 · 跳樓機【動態歌詞】 / LBI利比 - Topic /  / 216.643s
清洗后 · 跳樓機 / LBI利比 /  / 216.643s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 跳楼机 / LBI利比（时柏尘） · 201s · duration_over_8s；跳楼机 (with Tyson Yoshi) / LBI利比（时柏尘）、Tyson Yoshi · 205s · duration_over_8s；可我只是海 / LBI利比（时柏尘） · 175s · title_mismatch；小城夏天 / LBI利比（时柏尘） · 173s · title_mismatch；情罪 / 陈瑞 · 285s · title_mismatch |  |
| LRCLIB | empty | Jumping Machine (跳樓機) / LBI利比 · 202s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | 跳楼机 / LBI利比 · 201.711s · ambiguous_gap；跳楼机 (with Tyson Yoshi) / LBI利比/Tyson Yoshi · 205.775s · ambiguous_gap；跳楼机 (1.1x) / LBI利比 · 183.484s · title_mismatch；跳楼机 (DJHZ版 1.1x) / LBI利比 · 172.175s · title_mismatch；跳楼机 (DJHZ版) / LBI利比 · 189.375s · title_mismatch |  |
| QQ | empty | 跳楼机 / LBI利比（时柏尘） · 216.643s · artist_mismatch；跳楼机 / LBI利比（时柏尘）/WUKONG悟空 · 216.643s · artist_mismatch；跳楼机 / en (王翊恩) · 216.643s · artist_mismatch；跳楼机 / 张靓颖/王以太 · 216.643s · artist_mismatch；跳楼机 (with Tyson Yoshi) / LBI利比（时柏尘）/Tyson Yoshi · 216.643s · artist_mismatch |  |
| Soda | invalid_response |  |  |

### 小样验证 样本 · selection_reject

下列 3 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:626205222 · YouTube Music** · `content_ambiguity`

输入 · Dance For You / Beyoncé - Topic / 4 (Expanded Edition) / 390.716s
清洗后 · Dance For You / Beyoncé / 4 (Expanded Edition) / 390.716s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Dance For You / Beyonce · 377.522s · eligible；Dance For You / Beyoncé · 375s · eligible；Dance For You / Beyoncé · 377s · eligible；Dance For You / Beyoncé · 377.495s · eligible；Dance For You (Feat. T.I.) / Beyoncé · 375s · eligible | content_ambiguity |
| LRCLIB | empty | Dance For You / Beyonce · 372s · eligible；Dance For You / Beyonce · 377s · eligible；Dance For You / Beyoncé · 377s · eligible；Dance for You / Beyonce · 377s · eligible；Dance for You / Beyoncé · 376s · eligible |  |
| LRCMux | candidate | Dance for You / Beyoncé · 375s · eligible | content_ambiguity |
| NetEase | empty | Dance For You / Beyoncé · 375.768s · ambiguous_gap；Dance for You / Beyoncé · 375.768s · ambiguous_gap；Dance For You / Beyoncé · 272s · duration_over_8s；Dance For You (Live) / Beyoncé · 217.129s · version_mismatch；Dance for You (A Tribute to Beyonce) / Ameritz Top Tracks · 379.031s · title_mismatch |  |
| QQ | candidate | Dance For You / Beyoncé · 390.716s · selected；Dance For You / Beyoncé · 377s · selected | content_ambiguity |
| Soda | invalid_response |  |  |

**itunes:1507569871 · Kugou Music** · `resolver_metadata_unverified`

输入 · Pagi Yang Gelap / Hujan /  / 244.747s
清洗后 · Pagi Yang Gelap / Hujan /  / 244.747s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pagi Yang Gelap (Live) / hujan · 195s · version_mismatch |  |
| LRCLIB | empty | Pagi Yang Gelap / Hujan · 245s · eligible；Pagi Yang Gelap / Hujan · 240s · eligible；Pagi Yang Gelap / Hujan · 195s · duration_over_8s；Pagi Yang Gelap / Hujan · 4s · duration_over_8s；Pagi Yang Gelap (2007) / Hujan · 190s · title_mismatch |  |
| LRCMux | candidate | Pagi Yang Gelap / Hujan · 244s · eligible | resolver_metadata_unverified |
| NetEase | empty | Pagi Yang Gelap (Live) / Hujan · 195.317s · version_mismatch |  |
| QQ | empty | 10.000 Reasons - Bless the Lord / Debbie Great · 309s · title_mismatch；Ahmoi Chantek (Live) / Hujan · 218s · title_mismatch；Aku Skandal (Live) / Hujan · 276s · title_mismatch；Aku Yang Asing / Hujan · 198s · title_mismatch；BAPA ENGKAU SUNGGUH BAIK / Debbie Great · 286s · title_mismatch |  |
| Soda | invalid_response |  |  |

**itunes:280862228 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · 20 de Enero (Official Audio) / La Oreja de Van Gogh / Lo Que Te Conté Mientras Te Hacías la Dormida / 238.000s
清洗后 · 20 de Enero / La Oreja de Van Gogh / Lo Que Te Conté Mientras Te Hacías la Dormida / 238.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 20 de Enero / La Oreja de Van Gogh · 216s · eligible；20 de Enero / La Oreja de Van Gogh · 222s · eligible；20 de Enero / La Oreja de Van Gogh · 223s · eligible；20 de Enero / La Oreja de Van Gogh · 247s · eligible；20 de Enero / La Oreja de Van Gogh · 247.588s · eligible | identity_ambiguous |
| LRCLIB | candidate | 20 de Enero / La Oreja de Van Gogh · 237.336s · selected |  |
| LRCMux | candidate | 20 de Enero / La Oreja de Van Gogh · 248s · eligible | identity_ambiguous |
| NetEase | empty | 20 de Enero / La Oreja de Van Gogh · 216.711s · ambiguous_gap；20 de Enero / La Oreja de Van Gogh · 222.911s · ambiguous_gap；20 de Enero / La Oreja de Van Gogh · 222.981s · ambiguous_gap；20 de Enero / La Oreja de Van Gogh · 223.956s · ambiguous_gap；20 de Enero / La Oreja de Van Gogh · 247.617s · ambiguous_gap |  |
| QQ | candidate | 20 de Enero / La Oreja De Van Gogh · 238s · selected；20 de Enero / La Oreja De Van Gogh · 223s · selected | lower_rank |
| Soda | paused_host |  |  |

### 小样验证 样本 · dirty_metadata

下列 15 首按录音去重。Markdown 每源显示前五个匹配候选，其余结构化证据见 summary.json 和本地 JSONL。

**itunes:1790602218 · foobar2000** · `canonical_hit_with_changed_query`

输入 · LBI利比 - 跳樓機.mp3 /  /  / 201.643s
清洗后 · 跳樓機.mp3 / LBI利比 /  / 201.643s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 可我只是海 / LBI利比（时柏尘） · 175s · title_mismatch；可我只是海 (DJ阿智版) / LBI利比（时柏尘） · 191s · title_mismatch；小城夏天 / LBI利比（时柏尘） · 173s · title_mismatch；小城夏天 (DJAh版) / LBI利比（时柏尘） · 153s · title_mismatch；或许 / LBI利比（时柏尘） · 221s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | .mp3 (feat. 花隈千冬) / イナナキ/花隈千冬 · 148.63s · title_mismatch；可我只是海 / LBI利比 · 175.474s · title_mismatch；小城夏天 / LBI利比 · 173.382s · title_mismatch；惯性想念 / LBI利比 · 195.389s · title_mismatch；或许 / LBI利比 · 221.518s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | invalid_response |  |  |

**itunes:536115199 · foobar2000** · `canonical_hit_with_changed_query`

输入 · 周杰倫 - 擱淺.mp3 /  /  / 238.133s
清洗后 · 擱淺.mp3 / 周杰倫 /  / 238.133s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 七里香 / 周杰伦 · 298s · title_mismatch；七里香 / 周杰伦 · 299s · title_mismatch；兰亭序 / 周杰伦 · 253s · title_mismatch；发如雪 / 周杰伦 · 299s · title_mismatch；夜曲 / 周杰伦 · 226s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 你好, 周杰伦 / 安又琪 · 219.906s · title_mismatch；刀马旦 / 周杰伦/李玟 · 192s · title_mismatch；刀马旦 / 李玟/周杰伦 · 192.075s · title_mismatch；周杰伦即兴三键 / 酷少年-_- · 44.472s · title_mismatch；夏天的风 / 雯岚 · 174.209s · title_mismatch |  |
| QQ | empty | 29.拯救搁浅小海豚.mp3 / 银白狐/喜马拉雅 · 208s · title_mismatch；【钢琴】搁浅 (钢琴版) / 昼夜 · 236s · title_mismatch；六零四次搁浅周杰伦 / 泷 · 239s · title_mismatch；听搁浅周杰伦七百余秒 / 落殇 · 173s · title_mismatch；周杰伦歌曲串烧大合唱 / 大飞 · 515s · title_mismatch |  |
| Soda | invalid_response |  |  |

**itunes:1443717750 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - 陀飛輪.m4a / 陳奕迅 /  / 278.133s
清洗后 · 03 - 陀飛輪.m4a / 陳奕迅 /  / 278.133s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | K歌之王 (粤语版) / 陈奕迅 · 222s · title_mismatch；K歌之王 (粤语版) / 陈奕迅 · 226s · title_mismatch；不要说话 / 陈奕迅 · 285s · title_mismatch；不要说话 / 陈奕迅 · 288s · title_mismatch；十年 / 陈奕迅 · 205s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Lonely Christmas / 陈奕迅 · 280.211s · title_mismatch；于心有愧 / 陈奕迅 · 238.143s · title_mismatch；兄妹 / 陈奕迅 · 210.141s · title_mismatch；无条件 / 陈奕迅 · 228.973s · title_mismatch；淘汰 / 陈奕迅 · 285s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | invalid_response |  |  |

**itunes:6810189174 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. 周深 - 大夢歸.flac /  /  / 229.001s
清洗后 · 大夢歸.flac / 01. 周深 /  / 229.001s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一念焚心 / 周深 · 265s · title_mismatch；云是天空写的信 (Live) / 周深 · 228s · title_mismatch；云裳羽衣曲 / 周深 · 296s · title_mismatch；光亮 / 周深 · 288s · title_mismatch；和光同尘 / 周深 · 248s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 大梦归 / 于奕 · 219.559s · title_mismatch；大梦归 / 夏知秋 · 222.772s · title_mismatch；大梦归 / 大头针MrLuo · 193.053s · title_mismatch；大梦归 / 福妖 · 229.001s · title_mismatch；大梦归 / 饼饼有礼 · 197.455s · title_mismatch |  |
| QQ | empty | .Flac / Spyder · 166s · title_mismatch；.flac / Norma Project · 564s · title_mismatch；F.L.a.C (Explicit) / Flac · 138s · title_mismatch；FLAC / 404SYSTEM · 115s · title_mismatch；FLAC / DJ N-WORD · 164s · title_mismatch |  |
| Soda | invalid_response |  |  |

**itunes:6814997425 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - Patient Zero.m4a / Taylor Swift /  / 225.868s
清洗后 · 03 - Patient Zero.m4a / Taylor Swift /  / 225.868s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | All Too Well (Ten Minute Version)(Taylor's Version)(From The Vault) / Taylor Swift · 613s · title_mismatch；Back To December / Taylor Swift · 293s · title_mismatch；Back To December / Taylor Swift · 295s · title_mismatch；Blank Space / Taylor Swift · 231s · title_mismatch；Call It What You Want / Taylor Swift · 203s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Back To December / Taylor Swift · 295.106s · title_mismatch；Call It What You Want / Taylor Swift · 201.555s · title_mismatch；Love Story / Taylor Swift · 236.266s · title_mismatch；Opalite / Taylor Swift · 235.356s · title_mismatch；Patient Zero / Taylor Swift · 225.868s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | invalid_response |  |  |

**itunes:1122782283 · foobar2000** · `canonical_hit_with_changed_query`

输入 · Coldplay - Yellow.mp3 /  /  / 269.208s
清洗后 · Yellow.mp3 / Coldplay /  / 269.208s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | A Sky Full Of Stars / Coldplay · 268s · title_mismatch；A Sky Full of Stars / Coldplay · 267s · title_mismatch；Adventure of a Lifetime / Coldplay · 263s · title_mismatch；Christmas Lights / Coldplay · 242s · title_mismatch；Christmas Lights / Coldplay · 243s · title_mismatch |  |
| LRCLIB | empty | Coldplay - Yellow(MP3_160K) / Coldplay · 267s · title_mismatch；Yellow(MP3_160K) / Coldplay · 267s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | Yellow (Coldplay Karaoke Tribute) / Poptastic Karaoke · 289.985s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | invalid_response |  |  |

**itunes:626205222 · foobar2000** · `canonical_hit_with_changed_query`

输入 · Beyoncé - Dance For You.mp3 /  /  / 375.716s
清洗后 · Dance For You.mp3 / Beyoncé /  / 375.716s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Crazy In Love / Beyoncé · 236s · title_mismatch；Crazy In Love (单曲) / Beyoncé · 236s · title_mismatch；Dance For You / Beyoncé · 272s · title_mismatch；Dance For You / Beyoncé · 375s · title_mismatch；Dance For You / Beyoncé · 377s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Dance For You / Beyoncé · 272s · title_mismatch；Dance For You / Beyoncé · 375.768s · title_mismatch；Dance For You (Live) / Beyoncé · 217.129s · title_mismatch；Dance for You / Beyoncé · 375.768s · title_mismatch；II HANDS II HEAVEN / Beyoncé · 341.312s · title_mismatch |  |
| QQ | empty | 3 Beyonce - Dance For You / 罗大方 · 377s · title_mismatch；DANCE FOR YOU / Brodan · 203s · title_mismatch；Dance For You / Baby Vex · 239s · title_mismatch；Dance For You / Beyoncé · 272s · title_mismatch；Dance For You / Beyoncé · 377s · title_mismatch |  |
| Soda | invalid_response |  |  |

**itunes:1440763351 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. 宇多田ヒカル - Automatic (Remastered 2014).flac /  /  / 328.208s
清洗后 · Automatic (Remastered 2014).flac / 01. 宇多田ヒカル /  / 328.208s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Apple And Cinnamon / 宇多田ヒカル、Utada · 278s · title_mismatch；Automatic / 宇多田ヒカル · 328s · title_mismatch；Automatic (2004 Remastered) / 宇多田ヒカル · 309s · title_mismatch；Automatic -Album Edit- (2014 Remastered Edition) / 宇多田ヒカル · 328s · title_mismatch；BADモード / 宇多田ヒカル · 303s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | AUTOMATIC (Remastered Version) / Quan the Don313/Ray Donald · 157.22s · title_mismatch；Automatic (Remastered 2021) / Syd Matters · 320.731s · title_mismatch；Automatic (Remastered) / Ron Maybach/White House · 277.9s · title_mismatch；Automatic (remastered) / Chuck Luciano · 99.893s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | invalid_response |  |  |

**itunes:1599172208 · foobar2000** · `canonical_hit_with_changed_query`

输入 · BTS - Boy With Luv (feat. Halsey).mp3 /  /  / 229.773s
清洗后 · Boy With Luv (feat. Halsey).mp3 / BTS /  / 229.773s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Boy With Luv / BTS (防弹少年团) · 230s · title_mismatch；Boy With Luv / BTS (防弹少年团) · 231s · title_mismatch；Boy With Luv / Workout Music、BTS · 270s · title_mismatch；Boy With Luv (Live) / BTS · 230s · title_mismatch；Boy With Luv (Live) / BTS (防弹少年团) · 266s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | BTS-Boy With Luv feat. Halsey-BTS（萱萱 remix）（萱萱 remix） / 萱萱 · 230.06s · title_mismatch；BTS-Boy with luv Orchestra.Ver / 焦虑又沉稳的麋鹿 · 230.968s · title_mismatch；Boy With Luv (Instrumental Tribute Version Originally Performed By BTS and Halsey) / 1 GBIP · 227.813s · title_mismatch；Boy With Luv (Originally Performed by BTS feat. Halsey) [Karaoke No Guide Melody Version] / EdKara · 229.416s · title_mismatch；Boy With Luv (Shortened & Lower Key) [Originally Performed by BTS & Halsey] (Piano Karaoke Version) / Sing2Piano · 160.754s · title_mismatch |  |
| QQ | empty | BTS-Boy With Luv feat. Halsey-BTS (萱萱 remix) / 萱萱（戴潆萱） · 230s · title_mismatch；Boy With Luv / BSST · 224s · title_mismatch；Boy With Luv / DooPiano · 240s · title_mismatch；Boy With Luv / Kidz Bop Kids · 206s · title_mismatch；Boy With Luv / NC.A · 237s · title_mismatch |  |
| Soda | invalid_response |  |  |

**itunes:1718513445 · foobar2000** · `canonical_hit_with_changed_query`

输入 · Raisa - Tak Berharap Lagi.mp3 /  /  / 237.769s
清洗后 · Tak Berharap Lagi.mp3 / Raisa /  / 237.769s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Cahaya dalam kegelapan / Kenzo Ramadhan · 156s · title_mismatch；Di dalam dada / Kenzo Ramadhan · 239s · title_mismatch；Jiwaku hampa / Kenzo Ramadhan · 202s · title_mismatch；Kau membalas cinta / Kenzo Ramadhan · 162s · title_mismatch；Menyadari kehadiranku / Kenzo Ramadhan · 240s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | TAK BERHARAP LAGI / Baby Sadness · 317.541s · title_mismatch；Tak Berharap Lagi / Lioraya Sera · 200.789s · title_mismatch；Tak Berharap Lagi / Nara Avelyn · 180.063s · title_mismatch；Tak Berharap Lagi / Naya Sinta · 225.81s · title_mismatch；Tak Berharap Lagi / Olga K H · 230.04s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | invalid_response |  |  |

**itunes:1507569871 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - Pagi Yang Gelap.m4a / Hujan /  / 244.747s
清洗后 · 03 - Pagi Yang Gelap.m4a / Hujan /  / 244.747s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 3 Strikes (Explicit) / Terror Jr · 175s · title_mismatch；Everywhere We Go / 陈冠希、MC仁、厨房仔、应采儿 · 259s · title_mismatch；III / Athletics · 370s · title_mismatch；一笑倾城 / 汪苏泷 · 231s · title_mismatch；三国恋 / Tank吕建忠 · 246s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | Aavda Lagin Jhala Na Bayko Raga Geli (feat. Sakshi Pagi) / Ashish Ganeshkar/Sakshi Pagi · 229s · title_mismatch；Berulang, itu-itu lagi / The Art Is Key · 201s · title_mismatch；Convien partir (La figlia del reggimento) / Lina Pagliughi/E.I.A.R. Symphony Orchestra Turin · 253s · title_mismatch；Doa Diujung / Bayu Malam · 284s · title_mismatch；Gede Roso (Dangdut Gedruk Version) / Various Artists/Abah Lala · 198s · title_mismatch |  |
| Soda | paused_host |  |  |

**itunes:1050230735 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. Marco Mengoni - Parole in circolo.flac /  /  / 231.333s
清洗后 · Parole in circolo.flac / 01. Marco Mengoni /  / 231.333s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Canto d’amore / Angelina Mango、Marco Mengoni · 194s · title_mismatch；Coming Home / Marco Mengoni · 177s · title_mismatch；Due Nuvole / Marco Mengoni、Ariete · 180s · title_mismatch；Due Vite / Marco Mengoni · 182s · title_mismatch；Due vite / MamaBaba、Marco Mengoni、Davide Petrella、Davide Simonetta · 222s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Come un attimo fa / Marco Mengoni · 204.219s · title_mismatch；Esseri umani / Marco Mengoni · 212.453s · title_mismatch；Guerriero / Marco Mengoni · 245.04s · title_mismatch；Invincibile / Marco Mengoni · 207.493s · title_mismatch；Io ti aspetto / Marco Mengoni · 227.346s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | paused_host |  |  |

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

**itunes:1874973639 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - What You Want.m4a / Angèle & Justice /  / 188.320s
清洗后 · 03 - What You Want.m4a / Angèle & Justice /  / 188.320s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Call It What You Want / Taylor Swift · 203s · title_mismatch；Give You What You Want (Explicit) / Lil Tjay · 159s · title_mismatch；Say What You Want / Kara Holt · 131s · title_mismatch；Take what you want / ONE OK ROCK、5 Seconds of Summer · 243s · title_mismatch；Tear Me Open / drunken night · 253s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Gawain, Act II (1994 Version): A Glimpse of the Future. Soon... What You Want, You'll Have (Live at the Royal Opera House, Covent Garden, London, 4/20/1994) / Anne Howells/John Tomlinson/Elgar Howarth/Orchestra of the Royal Opera House · 12.133s · title_mismatch；Mahi Veh Mahi / E=MC/Lehmber Hussainpuri/Manjit Rupowalia/Angrej Ali · 102.58s · title_mismatch |  |
| QQ | empty | Call It What You Want / Taylor Swift · 203s · title_mismatch；WHAT YOU WANT (0.9X版) / 白鴿77_ · 68s · title_mismatch；WHAT YOU WANT! (Explicit) / Asteria · 122s · title_mismatch；WHAT YOU WANT! (Remix\|Explicit) / Asteria/6arelyhuman/kets4eki · 134s · title_mismatch；What You Want / Annaleigh Ashford/DeQuina Moore/Kate Wetherhead · 487s · title_mismatch |  |
| Soda | paused_host |  |  |

**itunes:1440842648 · foobar2000** · `canonical_hit_with_changed_query`

输入 · AnnenMayKantereit - Barfuß am Klavier.mp3 /  /  / 195.372s
清洗后 · Barfuß am Klavier.mp3 / AnnenMayKantereit /  / 195.372s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 21, 22 ,23 / AnnenMayKantereit · 30s · title_mismatch；Als ich ein Kind war / AnnenMayKantereit · 273s · title_mismatch；Ausgehen / AnnenMayKantereit · 174s · title_mismatch；Barfuß am Klavier / AnnenMayKantereit · 21s · title_mismatch；Beautiful / AnnenMayKantereit · 182s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | Barfuß am Klavier / AnnenMayKantereit · 192s · title_mismatch |  |
| NetEase | empty | Barfuß Am Klavier / Zahlmeister · 187.142s · title_mismatch；Barfuß am Klavier / AnnenMayKantereit · 195.371s · title_mismatch；Barfuß am Klavier / Georg Domke · 192.026s · title_mismatch；Barfuß am Klavier / Julius Düren · 180.114s · title_mismatch；Barfuß am Klavier (Live in Berlin) / AnnenMayKantereit · 208.608s · title_mismatch |  |
| QQ | empty |  |  |
| Soda | paused_host |  |  |
