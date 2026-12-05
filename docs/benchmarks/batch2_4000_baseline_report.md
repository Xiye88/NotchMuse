# Batch 2 Round 1 4,000 首全量诊断

状态 **完成全量冻结与回放**。已逐条核对 20,000/20,000 条原型记录和 4,000/4,000 条原始元数据对照，采集与回放一致。

曲库语种来自市场、艺人和题材分层。标题污染属于软件模拟输入，版本分层依据真实发行元数据。
B站、Bandcamp 等风格只用于软件输入转换。人声命中要求产出同步歌词，且候选录音元数据相容。守卫获得同步歌词计为误配。语种标签和守卫标签来自曲库分层，质量告警与存疑守卫仍需试听核验。

守卫观察到 5/2000 组误配。已评测 400 首。可判定 1549 组，其中误配率 0.3%。待判定 451 组。

`Snapshot HTTP network=0 disk=240359 joins=0 missing=0 paused_hosts= geo_or_empty_blocked=`

歌词冻结 HTTP 429/5xx 共 14 次。元数据采集 HTTP 429/5xx 共 1 次。

LRCMux 续采请求间隔为 2.8s。遇 503 时等待至少 30s、60s 后重试，最多两次。其他主机保持 0.85s，最多两个在途请求。

| 阶段 | 主机 | 状态 | 同轮后续尝试 | 冻结状态 | 上游说明 |
|---|---|---:|---|---:|---|
| catalog | rss.marketingtools.apple.com | 502 | — | — | — |
| lyrics | api.lrcmux.dev | 503 | 404（35.62s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 200（35.62s） | 200 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 404（80.50s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 404（38.40s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | — | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 404（53.55s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 404（42.28s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 200（38.91s） | 200 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 404（41.24s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 404（30.00s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 200（32.84s） | 200 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 传输错误（58.04s） → 404（62.91s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 404（122.62s） | 404 | track lookup is rate limited, try again later |
| lyrics | api.lrcmux.dev | 503 | 200（164.77s） | 200 | track lookup is rate limited, try again later |

按续采回执核验 LRCMux 共 11,156 次请求，最短启动间隔 1.810s。低于 2.5s 的间隔有 1 次。

首轮进程切片后未继承限速时间。修复后的采集器在分片间保留 LRCMux 的限速和退避截止时间。偏差对应的原始回执列在 JSON 汇总。

## 曲库与评测覆盖

| 曲库桶 | 冻结曲目 | 完成评测 |
|---|---:|---:|
| chinese_viral | 1,000 | 5,000/5,000 |
| overseas_priority | 1,200 | 6,000/6,000 |
| global_long_tail | 800 | 4,000/4,000 |
| dirty_quality | 600 | 3,000/3,000 |
| guard | 400 | 2,000/2,000 |

## 分桶

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 守卫误配率 | 待判定 |
|---|---:|---:|---:|---:|---:|
| guard | — | — | 5/1549 | 0.3% | 451 |
| overseas_priority | 4116/6000 | 68.6% | — | — | 0 |
| chinese_viral | 2291/5000 | 45.8% | — | — | 0 |
| dirty_quality | 884/3000 | 29.5% | — | — | 0 |
| global_long_tail | 2854/4000 | 71.4% | — | — | 0 |

## 分语种

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 守卫误配率 | 待判定 |
|---|---:|---:|---:|---:|---:|
| en | 1138/2750 | 41.4% | — | — | 0 |
| es-419 | 414/450 | 92.0% | — | — | 0 |
| id | 1232/1500 | 82.1% | — | — | 0 |
| ja | 1394/2500 | 55.8% | — | — | 0 |
| ko | 1319/2000 | 66.0% | — | — | 0 |
| ms | 678/1000 | 67.8% | — | — | 0 |
| none | — | — | 5/1549 | 0.3% | 451 |
| pt | 336/450 | 74.7% | — | — | 0 |
| th | 385/450 | 85.6% | — | — | 0 |
| tl | 345/450 | 76.7% | — | — | 0 |
| vi | 369/450 | 82.0% | — | — | 0 |
| zh-Hans | 2535/6000 | 42.2% | — | — | 0 |

## 分软件原型

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 守卫误配率 | 待判定 |
|---|---:|---:|---:|---:|---:|
| standard | 2151/3600 | 59.8% | 1/310 | 0.3% | 90 |
| domestic | 2107/3600 | 58.5% | 1/309 | 0.3% | 91 |
| soda | 2137/3600 | 59.4% | 1/310 | 0.3% | 90 |
| youtube | 1807/3600 | 50.2% | 1/312 | 0.3% | 88 |
| local_file | 1943/3600 | 54.0% | 1/308 | 0.3% | 92 |

## 版本专项

0.8x 和降调按曲库标题中的明确标记统计，可以与其他版本桶重叠。

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 守卫误配率 | 待判定 |
|---|---:|---:|---:|---:|---:|
| medley | 272/500 | 54.4% | — | — | 0 |
| dj | 513/1200 | 42.8% | — | — | 0 |
| cover | 249/950 | 26.2% | — | — | 0 |
| slowed | 318/700 | 45.4% | — | — | 0 |
| speed_edit | 39/600 | 6.5% | — | — | 0 |
| 0.8x | 199/375 | 53.1% | — | — | 0 |
| pitch_down | 99/295 | 33.6% | — | — | 0 |

## 守卫按类型

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 守卫误配率 | 待判定 |
|---|---:|---:|---:|---:|---:|
| backing | — | — | 5/350 | 1.4% | 25 |
| lofi | — | — | 0/311 | 0.0% | 89 |
| noise_asmr | — | — | 0/296 | 0.0% | 54 |
| podcast | — | — | 0/112 | 0.0% | 263 |
| score | — | — | 0/480 | 0.0% | 20 |

## 守卫误配录音

| 录音 | 曲库标题 / 歌手 | 受影响原型 | 胜出歌词源 |
|---|---|---|---|
| itunes:1443175206 | Dear John (Instrumental with Background Vocals) / Taylor Swift | domestic、local_file、soda、standard、youtube | Kugou、LRCMux |

双端的显式伴奏后缀允许 `version`、`mix` 和 `edit`，本次可见的 `Instrumental with Background Vocals` 越过了这条防线。Round 2 优先覆盖带和声但无主唱的伴奏标记，并用相同守卫复验。

## 质量告警

已评测人声命中 10145/18000（56.4%）。命中中有 125/10145 组触发质量告警（1.2%）。可复核源响应时间轴原始顺序的命中有 6408 组。各告警可重叠。

有效唱词少于 6 行或跨度低于曲长 20% 记为过短。语言检测以日语唱词的中韩文证据、以及印尼语和泰语曲目的强英文证据为主。

| 告警 | 明细 |
|---|---:|
| too_short | 17 |
| credits_or_instrumental_notice | 0 |
| suspected_wrong_language | 79 |
| timeline_order_or_overlap | 29 |
| timeline_tail_cluster | 0 |

## 失败根因

| 根因 | 组数 | 占人声失败 |
|---|---:|---:|
| source_miss | 1813 | 23.1% |
| matcher_reject | 229 | 2.9% |
| selection_reject | 1062 | 13.5% |
| dirty_metadata | 259 | 3.3% |
| network_or_ratelimit | 5 | 0.1% |
| provider_response_error | 650 | 8.3% |
| snapshot_missing | 0 | 0.0% |
| unclassified | 3837 | 48.8% |

### 未归因失败的可观测证据

以下分层保留原根因。搜索阶段通过只表示候选通过当时的输入匹配，录音身份仍需对照。

| 观察 | 组数 |
|---|---:|
| 选择有拒绝结果，相容录音证据不足 | 582 |
| 搜索阶段有通过或入选的候选，最终未产出可用歌词候选 | 2101 |
| 搜索返回排序候选，未记录通过项 | 1117 |
| 选中结果的录音与曲库对照不相容或身份待定 | 37 |

## 五源贡献

独家命中和移除即失效以五源证据完整的人声评测为分母。

| 歌词源 | 相容候选 | 选中命中 | 移除即失效 | 独家命中 |
|---|---:|---:|---:|---:|
| LRCLIB | 5657 | 1858 | 1487/16640 | 978/16640 |
| NetEase | 6710 | 2761 | 1481/16640 | 1114/16640 |
| LRCMux | 5544 | 1789 | 145/16640 | 116/16640 |
| QQ | 3944 | 455 | 418/16640 | 203/16640 |
| Kugou | 5376 | 3282 | 416/16640 | 175/16640 |

## 五源确认漏搜

只统计五活跃源搜索观察齐全、没有相容录音证据的查询。原始元数据对照每首只计一次。

| 语种 | 原型漏搜 | 原始录音漏搜 / 五源齐全 | 漏搜率 | 原始录音总数 |
|---|---:|---:|---:|---:|
| en | 89 | 17/463 | 3.7% | 550 |
| es-419 | 0 | 0/83 | 0.0% | 90 |
| id | 0 | 0/263 | 0.0% | 300 |
| ja | 246 | 49/481 | 10.2% | 500 |
| ko | 174 | 36/395 | 9.1% | 400 |
| ms | 20 | 4/165 | 2.4% | 200 |
| pt | 0 | 0/78 | 0.0% | 90 |
| th | 4 | 1/86 | 1.2% | 90 |
| tl | 0 | 0/73 | 0.0% | 90 |
| vi | 0 | 0/84 | 0.0% | 90 |
| zh-Hans | 1280 | 256/1163 | 22.0% | 1200 |

建议先做第六源的授权试用。海外五源确认漏搜较多的分层为 ja 49/481、ko 36/395、en 17/463。优先测试正确录音的同步歌词独家增量，加入既有命中和守卫对照。正式接入以覆盖实测与授权条款为条件。 [第六源只读调研](../research/batch2_overseas_lyrics_sources.md)

## Top 5 改造机会

按失败或告警在不同录音上的观察数排序。计数表示排查范围。

- **passed_matcher_no_timeline** · 518 首、2101 组。分开追踪候选有无同步时轴、歌词详情是否取得、正文是否被过滤，先对齐录音再评估可恢复量。
- **no_compatible_recording_in_observed_searches** · 388 首、1813 组。用授权试用评估独立来源的增量，单独核对串烧、速度版和海外覆盖。
- **search_candidates_no_pass** · 250 首、1117 组。用原始元数据对照定位标题污染、合作署名和版本差异，确认相容录音后再调整规则。
- **canonical_hit_with_changed_query** · 201 首、231 组。逐对核对脏标题与原始输入，优先修复清洗后丢掉的录音身份或版本信息。
- **resolver_metadata_unverified** · 165 首、365 组。核对解析源的来源 ID、时长和独立上游证据，验证孤源判定时加跑全部守卫。

## 真实样本

原始 HTTP 载荷保存在本地快照中。样本展示曲目信息、质量计数和拒绝证据。

### 失败根因 · dirty_metadata

**itunes:1018748012 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · ラマーズP feat.初音ミク - ぽっぴっぽー (feat. Hatsune Miku) [4K] / ラマーズP feat.初音ミク /  / 191.604s
清洗后 · ぽっぴっぽー / ラマーズP feat.初音ミク, Hatsune Miku /  / 191.604s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Afterglow / うどんタイマーP、初音ミク · 277s · title_mismatch；Ievan Polkka / 初音ミク · 151s · title_mismatch；Playback / 初音ミク、雨衣 · 141s · title_mismatch；Test Girl α / nagusaki、初音ミク · 175s · title_mismatch；T氏の話を信じるな (feat. 初音ミク & 重音テト) / ピノキオピー、初音ミク、重音テト · 163s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | ぽっぴっぽー / 初音ミク/ラマーズP · 177s · artist_mismatch；Blessing (feat. 初音ミク&鏡音リン&鏡音レン&巡音ルカ&KAITO&MEIKO) / halyosy/初音ミク/鏡音リン/鏡音レン/巡音ルカ/KAITO/MEIKO · 271s · title_mismatch；Ievan Polkka (Replica ver.) / 初音ミク/Otomania · 150.706s · title_mismatch；Miku / 初音ミク/Anamanaguchi · 220.066s · title_mismatch；NEO / 初音ミク/星乃一歌/花里みのり/小豆沢こはね/天馬司/宵崎奏/じん · 184.1s · title_mismatch |  |
| QQ | candidate | ぽっぴっぽー / 初音ミク · 178s · selected；ぽっぴっぽー (蔬菜汁) / 東京フィルハーモニー交響楽団 · 196s · artist_mismatch；ぽっぴっぽー / EXIT TUNES · 177s · artist_mismatch；ぽっぴっぽー (蔬菜汁) / ラマーズP/初音未来 · 179s · artist_mismatch；ぽっぴっぽー (蔬菜汁) / 初音未来 · 177s · artist_mismatch |  |

质量 · 无 · 有效 64 行 · 跨度 171.00s · 重叠 0 · 识别语种 ja

**itunes:1018760683 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · トリノコシティ (feat. Hatsune Miku)【動態歌詞】 / 40mP feat.初音ミク - Topic /  / 220.400s
清洗后 · トリノコシティ / 40mP feat.初音ミク, Hatsune Miku /  / 220.400s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | トリノコシティ / 40mP、初音ミク · 205s · artist_mismatch；トリノコシティ / 40mP、初音ミク · 206s · artist_mismatch；Ievan Polkka / 初音ミク · 151s · title_mismatch；Playback / 初音ミク、雨衣 · 141s · title_mismatch；T氏の話を信じるな (feat. 初音ミク & 重音テト) / ピノキオピー、初音ミク、重音テト · 163s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Blessing (feat. 初音ミク&鏡音リン&鏡音レン&巡音ルカ&KAITO&MEIKO) / halyosy/初音ミク/鏡音リン/鏡音レン/巡音ルカ/KAITO/MEIKO · 271s · title_mismatch；Ievan Polkka (Replica ver.) / 初音ミク/Otomania · 150.706s · title_mismatch；Miku / 初音ミク/Anamanaguchi · 220.066s · title_mismatch；NEO / 初音ミク/星乃一歌/花里みのり/小豆沢こはね/天馬司/宵崎奏/じん · 184.1s · title_mismatch；しんかいしょうじょ / 初音ミク/ゆうゆ · 215.533s · title_mismatch |  |
| QQ | empty | トリノコシティ / 40mP/初音未来 · 220.4s · artist_mismatch；トリノコシティ / MORE MORE JUMP！ · 220.4s · artist_mismatch；トリノコシティ / 初音未来 · 220.4s · artist_mismatch；トリノコシティ / 早見沙織 · 220.4s · artist_mismatch |  |

**itunes:1028243663 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Little Scarlet Bad Girl (feat. 初音ミク) / 八王子P - Topic / Desktop Cinderella / 239.291s
清洗后 · Little Scarlet Bad Girl / 八王子P, 初音ミク / Desktop Cinderella / 239.291s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Little Scarlet Bad Girl / 8#prince、初音ミク · 224s · artist_mismatch；Little Scarlet Bad Girl / 初音ミク、8#prince · 224s · artist_mismatch；Afterglow / うどんタイマーP、初音ミク · 277s · title_mismatch；Ievan Polkka / 初音ミク · 151s · title_mismatch；Playback / 初音ミク、雨衣 · 141s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Little Scarlet Bad Girl / 初音ミク · 224.351s · selected；Little Scarlet Bad Girl / P*Light/初音ミク · 224.351s · artist_mismatch；100% PUREHAPPY / DJ Myosuke · 213.76s · title_mismatch；Full Throttle! / aran · 234.533s · title_mismatch；Gadget Dance / Nizikawa · 213s · title_mismatch |  |
| QQ | empty | Little Scarlet Bad Girl / 八王子P/初音未来 · 239.291s · artist_mismatch |  |

质量 · 无 · 有效 62 行 · 跨度 170.20s · 重叠 0 · 识别语种 ja

**itunes:1048862130 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · 敷島魅零(CV:井口裕香)&処女まもり(CV:井澤美香子) - スーパーウルトラハイパーミラクルロマンチック [4K] / 敷島魅零(CV:井口裕香)&処女まもり(CV:井澤美香子) /  / 237.267s
清洗后 · スーパーウルトラハイパーミラクルロマンチック / 敷島魅零(CV:井口裕香)&処女まもり /  / 237.267s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Grow Slowly / 井口裕香 · 250s · title_mismatch；Grow Slowly (TV Version) / 井口裕香 · 95s · title_mismatch；Grow Slowly (シングルVer.) / 井口裕香 · 250s · title_mismatch；HELLO to DREAM / 井口裕香 · 222s · title_mismatch；Hey World / 井口裕香 · 277s · title_mismatch |  |
| LRCLIB | empty | スーパーウルトラハイパーミラクルロマンチック / 敷島魅零(CV:井口裕香)&処女まもり(CV:井澤美香子) · 222s · artist_mismatch；スーパーウルトラハイパーミラクルロマンチック / 敷島魅零（CV：井口裕香）＆処女まもり（CV：井澤美香子） · 220s · artist_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | スーパーウルトラハイパーミラクルロマンチック / petit fleurs · 220.666s · artist_mismatch；スーパーウルトラハイパーミラクルロマンチック / 井口裕香/井澤美香子 · 219.666s · artist_mismatch；いつもおおきにまいどあり☆ほんでいつもホンマにありがとさん！！ / 久保ユリカ · 222.92s · title_mismatch；いつもおおきにまいどあり☆ほんでいつもホンマにありがとさん！！（instrumental） / V.A. · 220.958s · title_mismatch；スーパーウルトラハイパーミラクルロマンチック（instrumental） / V.A. · 215.866s · title_mismatch |  |
| QQ | empty | スーパーウルトラハイパーミラクルロマンチック / 井口裕香/井澤美香子 · 237.267s · artist_mismatch |  |

**itunes:1090291463 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · drop pop candy (feat. ギガ) (Official Audio) / Reol / No title- / 239.963s
清洗后 · drop pop candy / Reol, ギガ / No title- / 239.963s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Drop pop candy / Reol、ギガP · 224s · artist_mismatch；Drop pop candy / 鹿乃、hanser · 227s · artist_mismatch；drop pop candy / Vivid BAD SQUAD · 224s · artist_mismatch；404 not found / REOL · 244s · title_mismatch；ECHO (五人唱见双声道版) (ShakingHigh Remix) / Reol、+α／あるふぁきゅん。、あらき、まふまふ、茶理理理子、nqrse、ギガP · 237s · title_mismatch |  |
| LRCLIB | empty | drop pop candy / REOL feat. ギガ · 225s · eligible；drop pop candy / ギガ feat. Reol · 224.973s · eligible；drop pop candy / れをる (Reol) feat. ギガ · 224.973s · artist_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | drop pop candy / Giga/鏡音リン/巡音ルカ · 224.962s · artist_mismatch；drop pop candy / Hanser/鹿乃 · 228.989s · artist_mismatch；drop pop candy / Reol/Giga · 224.973s · artist_mismatch；404 not found / REOL · 244.906s · title_mismatch；Boy / Reol · 251.826s · title_mismatch |  |
| QQ | empty | drop pop candy /  · 239.963s · artist_mismatch；drop pop candy / Reol/ギガP · 239.963s · artist_mismatch；drop pop candy / Vivid BAD SQUAD · 239.963s · artist_mismatch；drop pop candy / 镜音铃/巡音流歌 · 239.963s · artist_mismatch |  |

**itunes:1132510529 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - COOL (From “Taxteam38”).m4a / KEY & DOYOUNG /  / 202.446s
清洗后 · COOL / KEY & DOYOUNG /  / 202.446s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | COOL / KEY、道英 · 202s · artist_mismatch；COOL (Instrumental) / KEY、道英 · 202s · version_mismatch |  |
| LRCLIB | empty | COOL (From “taxteam38”) / KEY, DOYOUNG · 202s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | COOL / KEY/道英 · 202.501s · artist_mismatch |  |
| QQ | empty | COOL KIDS / BassTon/Strøbe/Tazzy · 202.446s · title_mismatch；Cool Kids / Echosmith · 202.446s · title_mismatch；Cool With You / NewJeans · 202.446s · title_mismatch；她离开我的时候 / CoolZ! · 202.446s · title_mismatch |  |

**itunes:1201588269 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Los! Los! Los! / ターニャ・デグレチャフ(CV:悠木碧) - Topic / TVアニメ「幼女戦記」エンディングテーマ「Los! Los! Los!」 - EP / 232.747s
清洗后 · Los! Los! Los! / ターニャ・デグレチャフ / TVアニメ「幼女戦記」エンディングテーマ「Los! Los! Los!」 - EP / 232.747s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Los! Los! Los! / Selphius · 230s · artist_mismatch；Los los los / Erdling · 215s · artist_mismatch；Los los los / Erdling · 217s · artist_mismatch；Los! Los! Los! / FalKKonE、Rena · 219s · artist_mismatch；Los! Los! Los! / 悠木碧 · 215s · artist_mismatch |  |
| LRCLIB | empty | Los! Los! Los! / ターニャ・デグレチャフ · 239s · eligible；Los! Los! Los! / ターニャ・デグレチャフ · 215s · eligible；Los! Los! Los! / ターニャ・デグレチャフ · 217s · eligible；Los! Los! Los! / ターニャ・デグレチャフ · 217.779s · eligible；Los! Los! Los! / ターニャ・デグレチャフ; 悠木碧 · 218s · eligible |  |
| LRCMux | empty | Los! Los! Los! / ターニャ・デグレチャフ(CV:悠木碧) · 217s · artist_mismatch |  |
| NetEase | empty | Los! Los! Los! / 悠木碧 · 215.146s · artist_mismatch；Los! Los! Los! (Instrumental) / 悠木碧 · 214.493s · version_mismatch；戦線のリアリズム / 新菜まこ · 264.933s · title_mismatch；戦線のリアリズム (Instrumental) / 新菜まこ · 266.838s · title_mismatch |  |
| QQ | empty | Los! Los! Los! / Dj-Jo/Circus-P · 232.747s · artist_mismatch；Los! Los! Los! / 悠木碧 · 232.747s · artist_mismatch；Los Los Los Peb Los / Pajzaub Thoj · 232.747s · title_mismatch；Los! Los! Los! (Saga of Tanya the Evil) / Selphius · 232.747s · title_mismatch |  |

**itunes:1207820258 · VLC** · `canonical_hit_with_changed_query`

输入 · 01. Steve Lacy - Dark Red [Bandcamp].flac /  /  / 173.104s
清洗后 · Dark Red [Bandcamp] / Steve Lacy /  / 173.104s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Amber / Steve Lacy · 173s · title_mismatch；Bad Habit / Steve Lacy · 232s · title_mismatch；Bad Habit (Explicit) / Steve Lacy · 232s · title_mismatch；Cody Freestyle (Explicit) / Steve Lacy · 240s · title_mismatch；Dark Red / Steve Lacy · 173s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | Dark Red / Steve Lacy · 173s · title_mismatch |  |
| NetEase | empty | Dark And Handsome / Steve Lacy · 387.709s · title_mismatch；Dark Red / Steve Lacy · 173.104s · title_mismatch；Dark Water / Steve Lacy/The Riccardo Fassi Trio · 389.04s · title_mismatch；Red / Steve Darko/Nala · 252.58s · title_mismatch；Red Nails / Steve Corel · 199.959s · title_mismatch |  |
| QQ | empty | Be What You Wanna Be / Darin · 211s · title_mismatch；Dark Red / Laur/Team Grimoire · 184s · title_mismatch；Dark Red / Nenadid · 67s · title_mismatch；Dark Red / PIXIE-T · 105s · title_mismatch；Dark Red / Steve Lacy · 173s · title_mismatch |  |

**itunes:1304785588 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · 月牙ノ刻 (Official Audio) / 織田信長(CV:森川智之)、豊臣秀吉(CV:花江夏樹)、武田信玄(CV:小西克幸)、真田幸村(CV:山下大輝)、上杉謙信(CV:鳥海浩輔)、伊達政宗(CV:梅原裕一郎) / 『戦刻ナイトブラッド』TVアニメオープニングテーマ「天華絶景」/アプリゲームオープニングテーマ「月牙ノ刻」 - EP / 265.013s
清洗后 · 月牙ノ刻 / 織田信長(CV:森川智之)、豊臣秀吉(CV:花江夏樹)、武田信玄(CV:小西克幸)、真田幸村(CV:山下大輝)、上杉謙信(CV:鳥海浩輔)、伊達政宗 / 『戦刻ナイトブラッド』TVアニメオープニングテーマ「天華絶景」/アプリゲームオープニングテーマ「月牙ノ刻」 - EP / 265.013s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 月牙ノ刻 / 鳥海浩輔、梅原裕一郎、山下大輝、森川智之、花江夏樹、小西克幸 · 250s · artist_mismatch；伊達政宗のテーマソング / YOFFY · 211s · title_mismatch |  |
| LRCLIB | empty | 月牙ノ刻 / 織田信長（CV:森川智之）, 豊臣秀吉（CV:花江夏樹）, 武田信玄（CV:小西克幸）, 真田幸村（CV:山下大輝）, 上杉謙信（CV:鳥海浩輔）, 伊達政宗（CV:梅原裕一郎） · 250s · artist_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | 富士山下 / 陈奕迅 · 258.902s · title_mismatch；富士山下 / 陈奕迅 · 259.133s · title_mismatch；富士山下 / 陈奕迅 · 259.52s · title_mismatch；富士山下 / 陈奕迅 · 267.168s · title_mismatch；富士山下-钢琴曲 / 绵绵雨 · 176.378s · title_mismatch |  |
| QQ | empty | 月牙ノ刻 / 森川智之/花江夏树/鳥海浩輔/小西克幸 · 265.013s · artist_mismatch；月牙ノ刻 / 森川智之/花江夏树/鳥海浩輔/小西克幸/山下大輝/梅原裕一郎 · 250s · artist_mismatch；天華絶景 / 森川智之/花江夏树/鳥海浩輔/小西克幸/山下大輝/梅原裕一郎 · 210s · title_mismatch；天華絶景 (Inst.) / 森川智之/花江夏树/鳥海浩輔/小西克幸/山下大輝/梅原裕一郎 · 210s · title_mismatch；月牙ノ刻 (Game Size) / 花江夏树/小西克幸/山下大輝/鳥海浩輔/梅原裕一郎/森川智之 · 90s · title_mismatch |  |

**itunes:1330922866 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · It’s Cold (feat. Lee Hi) / Epik High - Topic / 99 / 265.807s
清洗后 · It’s Cold / Epik High, Lee Hi / 99 / 265.807s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 1,2,3,4 / 李遐怡 · 214s · title_mismatch；1,2,3,4 (Bonus Track) / 李遐怡 · 214s · title_mismatch；1분 1초 / 에픽하이 (EPIK HIGH)、Taru · 268s · title_mismatch；1분 1초 / 에픽하이 (EPIK HIGH)、Taru · 269s · title_mismatch；BREATHE / 李遐怡 · 288s · title_mismatch |  |
| LRCLIB | empty | 춥다 It’s Cold / Epik High feat. LEE HI · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | It's Cold (Feat. 우원재) / Nosun/Woo · 265.807s · artist_mismatch；It's Cold (feat. BOiTELLO) / Aden/보이텔로 · 265.807s · artist_mismatch；Baby It's Cold Outside / Avril Lavigne/Jonny Blu · 171s · title_mismatch；Baby It's Cold Outside / Willie Nelson/Norah Jones · 238s · title_mismatch；Baby It's Cold Outside(duet with Michael Bublé) / Idina Menzel/Michael Bublé · 166s · title_mismatch |  |

### 失败根因 · matcher_reject

**itunes:1018748012 · IINA** · `ambiguous_gap`

输入 · 01. ラマーズP feat.初音ミク - ぽっぴっぽー (feat. Hatsune Miku).flac /  /  / 176.604s
清洗后 · ぽっぴっぽー (feat. Hatsune Miku) / ラマーズP feat.初音ミク /  / 176.604s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Afterglow / うどんタイマーP、初音ミク · 277s · title_mismatch；Ievan Polkka / 初音ミク · 151s · title_mismatch；Playback / 初音ミク、雨衣 · 141s · title_mismatch；Test Girl α / nagusaki、初音ミク · 175s · title_mismatch；T氏の話を信じるな (feat. 初音ミク & 重音テト) / ピノキオピー、初音ミク、重音テト · 163s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | ぽっぴっぽー / ラマーズP/初音ミク · 177.11s · ambiguous_gap；ぽっぴっぽー / 初音ミク/ラマーズP · 177s · ambiguous_gap；ぽっぴっぽー / ラマーズP · 177.867s · ambiguous_gap；ぽっぴっぽー / ラマーズP/初音ミク · 178.8s · ambiguous_gap；ぽっぴっぽー / 初音ミク/ラマーズP · 179.025s · ambiguous_gap |  |
| QQ | empty |  |  |

**itunes:1048862130 · QQ Music** · `ambiguous_gap`

输入 · スーパーウルトラハイパーミラクルロマンチック / 敷島魅零(CV:井口裕香)&処女まもり(CV:井澤美香子) /  / 222.267s
清洗后 · スーパーウルトラハイパーミラクルロマンチック / 敷島魅零(CV:井口裕香)&処女まもり(CV:井澤美香子) /  / 222.267s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | スーパーウルトラハイパーミラクルロマンチック / 井口裕香、井澤美香子 · 219s · artist_mismatch；いつもおおきにまいどあり☆ほんでいつもホンマにありがとさん!! / 久保ユリカ · 222s · title_mismatch；いつもおおきにまいどあり☆ほんでいつもホンマにありがとさん!! (instrumental) / 久保ユリカ · 220s · title_mismatch；スーパーウルトラハイパーミラクルロマンチック (instrumental) / 井口裕香、井澤美香子 · 215s · version_mismatch |  |
| LRCLIB | empty | スーパーウルトラハイパーミラクルロマンチック / 敷島魅零(CV:井口裕香)&処女まもり(CV:井澤美香子) · 222s · ambiguous_gap；スーパーウルトラハイパーミラクルロマンチック / 敷島魅零（CV：井口裕香）＆処女まもり（CV：井澤美香子） · 220s · ambiguous_gap |  |
| LRCMux | empty |  |  |
| NetEase | empty | スーパーウルトラハイパーミラクルロマンチック / petit fleurs · 220.666s · artist_mismatch；スーパーウルトラハイパーミラクルロマンチック / 井口裕香/井澤美香子 · 219.666s · artist_mismatch；いつもおおきにまいどあり☆ほんでいつもホンマにありがとさん！！ / 久保ユリカ · 222.92s · title_mismatch；いつもおおきにまいどあり☆ほんでいつもホンマにありがとさん！！（instrumental） / V.A. · 220.958s · title_mismatch；スーパーウルトラハイパーミラクルロマンチック（instrumental） / V.A. · 215.866s · title_mismatch |  |
| QQ | empty | スーパーウルトラハイパーミラクルロマンチック / 井口裕香/井澤美香子 · 222.267s · artist_mismatch |  |

**itunes:1081693371 · Kugou Music** · `ambiguous_gap`

输入 · イーガービリーバー (feat. ろん) / アヒル軍曹P /  / 250.107s
清洗后 · イーガービリーバー (feat. ろん) / アヒル軍曹P /  / 250.107s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 360° 映画『ドラえもん のび太の宇宙英雄記(スペースヒーローズ)』 主題歌 (リアル・インスト・ヴァージョン) / Crimson Craftsman · 270s · title_mismatch；GHOST / アヒル軍曹P · 216s · title_mismatch；Geschichte 1: Hänsel und Gretel (Lite Version) / キセノンP · 315s · title_mismatch；Geschichte 6: Die Gänsemagd (Lite Version) / キセノンP · 394s · title_mismatch；Geschichte 7: Der gestiefelte Kater (Lite Version) / キセノンP · 401s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | イーガー♥ビリーバー / 鏡音リン/アヒル軍曹P · 249.338s · ambiguous_gap；イーガービリーバー / アヒル軍曹P/ろん · 250.148s · ambiguous_gap |  |
| QQ | empty |  |  |

**itunes:1198721814 · IINA** · `title_mismatch`

输入 · 01. RAJITHEONE - #WhiteGirlVoice [Bandcamp].flac /  /  / 252.415s
清洗后 · #WhiteGirlVoice [Bandcamp] / RAJITHEONE /  / 252.415s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | #612 (Explicit) / Rajitheone · 241s · title_mismatch；#DaddiesGirl (Explicit) / Rajitheone · 169s · title_mismatch；#Dreams / Rajitheone · 200s · title_mismatch；#Dreams (Explicit) / Rajitheone · 200s · title_mismatch；#Dtms (Explicit) / Rajitheone · 238s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | #WhiteGirlVoice / Rajitheone · 252.415s · title_mismatch；#WhiteGirlVoice / Rajitheone · 252.993s · title_mismatch；#WhiteGirlVoice / Rajitheone · 253.078s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1219395889 · IINA** · `title_mismatch`

输入 · 01. Achilles Liarmakopoulos - Amor y Odio (From "Tonadillas al Estilo Antiguo").flac /  /  / 140.360s
清洗后 · Amor y Odio / Achilles Liarmakopoulos /  / 140.360s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Amor y Odio / Achilles Liarmakopoulos · 140s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Amor Y Odio / Luis Y Julian · 131.448s · artist_mismatch；Amor y Odio / Bronco · 149.968s · artist_mismatch；Amor y Odio / Enrique Granados/Orquesta Lírica de Barcelona/Jose Maria Damunt · 161.64s · artist_mismatch；Amor y Odio / Fernando Periquet/Enrique Granados/Orquesta de Cámara de Madrid/Rafael Ferrer/Montserrat Caballé · 131.64s · artist_mismatch；Amor y Odio / Montserrat Caballé · 128.992s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1219395891 · IINA** · `title_mismatch`

输入 · 01. Achilles Liarmakopoulos - La Maja Dolorosa No. 2 (From "Tonadillas al Estilo Antiguo").flac /  /  / 176.520s
清洗后 · La Maja Dolorosa No. 2 / Achilles Liarmakopoulos /  / 176.520s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | La Maja Dolorosa No. 2 / Achilles Liarmakopoulos · 176s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | La Maja Dolorosa No. 2 / Annette Celine · 162.4s · artist_mismatch；La Maja Dolorosa 3 / Kim Kashkashian · 207.029s · title_mismatch；La Maja Dolorosa N 2 / Teresina Jordá · 149.133s · title_mismatch；La Maja Dolorosa No. 2 / Enrique Granados/Alma Oosthuizen · 131.76s · duration_over_8s；La Maja Dolorosa No. 2 / Manuel Cubedo · 276.666s · duration_over_8s |  |
| QQ | empty |  |  |

**itunes:1228335156 · VLC** · `title_mismatch`

输入 · 01. Protomartyr - 580 Memories [Bandcamp].flac /  /  / 156.133s
清洗后 · 580 Memories [Bandcamp] / Protomartyr /  / 156.133s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 580 Memories / Protomartyr · 156s · title_mismatch；Enravota Protomartyr / monospace typeface · 325s · title_mismatch；Loner / Dehd · 192s · title_mismatch；Loner (Protomartyr Remix) / Dehd · 222s · title_mismatch；Proto Martyr / The Spirals · 227s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 580 / Step On Memories · 278.386s · title_mismatch；580 Memories / Protomartyr · 156.133s · title_mismatch；A Short Reminder/Fuck Bandcamp II / Violent Memories · 9.664s · title_mismatch；Calming Brown Noise 580 Hz / Lovely Memories · 62s · title_mismatch；Fuck Bandcamp / Violent Memories · 64.868s · title_mismatch |  |
| QQ | empty | 580 Memories / Protomartyr · 156s · title_mismatch；580 Memories / Various Artists · 156s · title_mismatch；Checking Out / Protomartyr · 462s · title_mismatch；Converts / Protomartyr · 246s · title_mismatch；Exalted Eagles / Protomartyr · 261s · title_mismatch |  |

**itunes:1228335225 · VLC** · `title_mismatch`

输入 · 01. Jenn Champion - Someone New [Bandcamp].flac /  /  / 206.867s
清洗后 · Someone New [Bandcamp] / Jenn Champion /  / 206.867s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | (Don't Fear) The Reaper (feat. Carrie Murphy) / Jenn Champion、Carrie Murphy · 309s · title_mismatch；28 (Explicit) / Jenn Champion · 172s · title_mismatch；Breathing / Jenn Champion · 222s · title_mismatch；Famous (Explicit) / Jenn Champion · 245s · title_mismatch；Going Nowhere / Jenn Champion · 210s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Someone New / Jenn Champion · 206.866s · title_mismatch |  |
| QQ | empty | Someone New / Astrid S · 176s · title_mismatch；Someone New / Avicii/Bonn · 196s · title_mismatch；Someone New / Circus-P/Solaria/Matthew Farnham · 318s · title_mismatch；Someone New / Hozier · 222s · title_mismatch；Someone New / Idealism · 183s · title_mismatch |  |

**itunes:1239402775 · foobar2000** · `title_mismatch`

输入 · 01. Illingsworth - Touchesmine [Bandcamp].flac /  /  / 94.589s
清洗后 · Touchesmine [Bandcamp] / Illingsworth /  / 94.589s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Be Curious / Homeboy Sandman、Illingsworth · 192s · title_mismatch；Camden Beach (feat. illingsworth)(Explicit) / ialive、Illingsworth · 186s · title_mismatch；Coffee Cup (feat. Illingsworth) / Rysta、Illingsworth · 133s · title_mismatch；I'll Show You / Homeboy Sandman、Illingsworth · 173s · title_mismatch；I'm Not Worried (feat. Illingsworth) / Rysta、Illingsworth · 177s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Touchesmine / Illingsworth · 94.589s · title_mismatch |  |
| QQ | empty | 007 wit the Afro (Explicit) / Curtis Roach/Illingsworth · 160s · title_mismatch；Animal Style (Explicit) / Illingsworth · 70s · title_mismatch；BET's rap city / Open Mike Eagle/Young Zee/Illingsworth · 167s · title_mismatch；Beat Fate (Explicit) / Silent Dust/Jon1st/Illingsworth/Selfsays · 201s · title_mismatch；Coffee Cup (feat. Illingsworth) / Rysta/Illingsworth · 133s · title_mismatch |  |

**itunes:1239402776 · IINA** · `title_mismatch`

输入 · 01. Illingsworth - Strungalong [Bandcamp].flac /  /  / 98.377s
清洗后 · Strungalong [Bandcamp] / Illingsworth /  / 98.377s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Andrew Lincoln as Illingsworth / Illingsworth · 64s · title_mismatch；Coffee Cup (feat. Illingsworth) / Rysta、Illingsworth · 133s · title_mismatch；Doc iLLingsworth - Bowlfull / Pragmatic Theory · 158s · title_mismatch；Electrum [Prod. By Illingsworth] (纯音乐) / Kool A.D. · 84s · title_mismatch；illingsworth tribute / [Genes!s.] · 111s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Strungalong / Illingsworth · 98.377s · title_mismatch |  |
| QQ | empty |  |  |

### 失败根因 · network_or_ratelimit

**kugou:db4591995facfee1f92f9b773103f8e1 · NetEase Cloud Music** · `LRCLIB=transport_-1001`

输入 · 下辈子不一定还能遇见你 (DJ棠原声版) / 莫叫姐姐 / 下辈子不一定还能遇见你 (DJ棠原声版) / 107.000s
清洗后 · 下辈子不一定还能遇见你 (DJ棠原声版) / 莫叫姐姐 / 下辈子不一定还能遇见你 (DJ棠原声版) / 107.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 下辈子不一定还能遇见你 (DJ棠原声版) / 莫叫姐姐 · 107s · eligible；下辈子不一定还能遇见你 / 莫叫姐姐 · 107s · title_mismatch |  |
| LRCLIB | transport_-1001 |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 下辈子不一定还能遇见你 / 小雪/DJ冷冰冰 · 134.064s · title_mismatch；下辈子不一定还能遇见你 / 阿杰 · 119.924s · title_mismatch；下辈子不一定还能遇见你 / 香菇鸡肉粥 · 238.632s · title_mismatch；下辈子不一定还能遇见你 (吉他版) / 如雨坠 · 225.883s · title_mismatch；下辈子不一定还能遇见你 (烟嗓版) / 张屿森 · 203.008s · title_mismatch |  |
| QQ | empty |  |  |

### 失败根因 · provider_response_error

**itunes:1071192712 · YouTube Music** · `QQ=invalid_response`

输入 · Gallan Goodiyaan / Yashita Sharma, Manish Kumar Tipu, Farhan Akhtar, Shankar Mahadevan & Sukhwinder Singh - Topic / Dil Dhadakne Do (Original Motion Picture Soundtrack) / 311.500s
清洗后 · Gallan Goodiyaan / Yashita Sharma, Manish Kumar Tipu, Farhan Akhtar, Shankar Mahadevan & Sukhwinder Singh / Dil Dhadakne Do (Original Motion Picture Soundtrack) / 311.500s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Gallan Goodiyaan / Yashita Sharma、Manish Kumar Tipu、farhan akhtar、Shankar Mahadevan、Sukhwinder singh · 296s · eligible；Gallan Goodiyaan / Sukhwinder singh · 296.594s · eligible；Gallan Goodiyaan / Priyanka Chopra、Farhan Akhtar · 296.568s · artist_mismatch；Gallan Goodiyaan / Yashita Sharma、Manish Kumar Tipu、farhan akhtar、Shankar Mahadevan、Sukhwinder singh、Shankar-Ehsaan-Loy · 296s · artist_mismatch；Gallan Goodiyaan / Yashita Sharma、Manish Kumar Tipu、farhan akhtar、Shankar Mahadevan、Sukhwinder singh、Shankar-Ehsaan-Loy、Javed Akhtar · 296s · artist_mismatch | identity_ambiguous |
| LRCLIB | empty | Gallan Goodiyaan / Farhan Akhtar; Manish Kumar Tipu; Shankar Mahadevan; Sukhwinder Singh; Yashita Sharma · 297s · eligible；Gallan Goodiyaan / Yashita Sharma, Manish Kumar Tipu, Farhan Akhtar, Shankar Mahadevan & Sukhwinder Singh · 296s · eligible；Gallan Goodiyaan / Yashita Sharma, Manish Kumar Tipu, Farhan Akhtar, Shankar Mahadevan, Sukhwinder Singh · 297s · eligible；GALLAN GOODIYAAN / YASHITA SHARMA, MANISH KUMAR TIPU, FARHAN AKHTAR, SHANKAR MAHADEVAN, SUKHWINDER SINGH, SHANKAR EHSAAN LOY, and JAVED AKHTAR, DIL DHADAKNE DO, 2015 · 297s · artist_mismatch；Gallan Goodiyaan / Yashita Sharma, Manish Kumar Tipu, Farhan Akhtar, Shankar Mahadevan, Sukhwinder Singh, Shankar-Ehsaan-Loy · 296s · artist_mismatch |  |
| LRCMux | candidate | Gallan Goodiyaan / Yashita Sharma · 296s · eligible | resolver_metadata_unverified |
| NetEase | empty | Gallan Goodiyaan / Priyanka Chopra/Farhan Akhtar · 296s · artist_mismatch；Gallan Goodiyaan / Shankar Mahadevan/Sukhwinder Singh/Farhan Akhtar · 296.5s · artist_mismatch；Gallan Goodiyaan / Arijit Singh · 278.308s · duration_over_8s；Gallan Goodiyaan / Mukesh · 193.044s · duration_over_8s；Gallan Goodiyaan (From "Dil Dhadakne Do") / Yashita Sharma/Manish Kumar Tipu/Farhan Akhtar/Shankar Mahadevan/Sukhwinder Singh · 296.5s · title_mismatch |  |
| QQ | invalid_response | Gallan Goodiyaan / Sukhwinder Singh、Farhan Akhtar、Shankar Mahadevan、Yashita Sharma、Manish Kumar Tipu · 296s · selected；Gallan Goodiyaan / Humaira Arshad · 317s · artist_mismatch；Gallan Goodiyaan / Priyanka Chopra · 296s · artist_mismatch；Gallan Goodiyaan / Priyanka Chopra/Farhan Akhtar · 296s · artist_mismatch；Gallan Goodiyaan / Yashita Sharma/Manish Kumar Tipu/Farhan Akhtar/Shankar Mahadevan/Sukhwinder Singh/Shankar-Ehsaan-Loy · 296s · artist_mismatch |  |

**itunes:1128717855 · QQ Music** · `QQ=invalid_response`

输入 · Magiかよ!? BiliBili☆パンチライン / マジカル・パンチライン /  / 299.933s
清洗后 · Magiかよ!? BiliBili☆パンチライン / マジカル・パンチライン /  / 299.933s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Magiかよ!? BiliBili☆パンチライン / マジカル・パンチライン · 299.964s · selected |  |
| QQ | invalid_response | Magiかよ!? BiliBili☆パンチライン / マジカル・パンチライン · 299s · selected；108煩悩BOMB / マジカル・パンチライン · 209s · title_mismatch；かりすま～とGIRL☆Yeah! (ぴのん Ver.) / 田中美海 · 133s · title_mismatch；パレードは続く (持续的游行) / マジカル･パンチライン · 249s · title_mismatch；マジカル・ジャーニー・ツアー / マジカル・パンチライン · 279s · title_mismatch |  |

**itunes:1219395891 · YouTube Music** · `NetEase=invalid_response`

输入 · 【搬運｜雙語字幕】 Achilles Liarmakopoulos - La Maja Dolorosa No. 2 (From "Tonadillas al Estilo Antiguo") (Official Video) [4K] / Achilles Liarmakopoulos - Topic /  / 191.520s
清洗后 · 【搬運｜雙語字幕】 Achilles Liarmakopoulos - La Maja Dolorosa No. 2 / Achilles Liarmakopoulos /  / 191.520s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Vou Vivendo (feat. Ahmed Alom, Caleb Hudson & Achilles Liarmakopoulos) / Triple Cortado、Ahmed Alom、Caleb Hudson、Achilles Liarmakopoulos · 194s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1239402781 · NetEase Cloud Music** · `NetEase=invalid_response, QQ=invalid_response`

输入 · Scrambledcrates10 / Illingsworth / Soundcloud Poop / 119.458s
清洗后 · Scrambledcrates10 / Illingsworth / Soundcloud Poop / 119.458s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Scrambledcrates10 / Illingsworth · 119s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | invalid_response | Scrambledcrates10 / Illingsworth · 119s · selected |  |

**itunes:1239782715 · Kugou Music** · `NetEase=invalid_response`

输入 · Scrambledcrates12 / Illingsworth /  / 119.850s
清洗后 · Scrambledcrates12 / Illingsworth /  / 119.850s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Scrambledcrates12 / Illingsworth · 119s · eligible；SCRAMBLED CRATES (Explicit) / Dr. Bruce Juice · 112s · title_mismatch；不要丢下我 (DJ阿智版) / DJ冰鹤、十二、dj苏辰、阿泽、DJ青雨 · 161s · title_mismatch；云深不知处 / 一二 · 143s · title_mismatch；再敬一杯 / 一二 · 124s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1239782718 · QQ Music** · `QQ=invalid_response`

输入 · Time Bonus / Illingsworth /  / 85.656s
清洗后 · Time Bonus / Illingsworth /  / 85.656s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Time Bonus / Illingsworth · 85s · eligible；Coffee Cup (feat. Illingsworth) / Rysta、Illingsworth · 133s · title_mismatch；I'm Not Worried (feat. Illingsworth) / Rysta、Illingsworth · 177s · title_mismatch；Sent Her Back / BOEBA O.O · 222s · title_mismatch；Sent Love To Heaven / BOEBA O.O · 238s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Time Bonus / Illingsworth · 85.656s · selected |  |
| QQ | invalid_response | Time Bonus / Illingsworth · 85s · selected；time (bonus) / Eyesluvsu · 82s · artist_mismatch；**** Time(Bonus) (Explicit) / KRUTOYBOY · 120s · title_mismatch；007 wit the Afro (Explicit) / Curtis Roach/Illingsworth · 160s · title_mismatch；Beat Fate (Explicit) / Silent Dust/Jon1st/Illingsworth/Selfsays · 201s · title_mismatch |  |

**itunes:1239782721 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · Abracadabra Interlude / Illingsworth / Soundcloud Poop 2 / 97.306s
清洗后 · Abracadabra Interlude / Illingsworth / Soundcloud Poop 2 / 97.306s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Abracadabra Interlude / Illingsworth · 97s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Abracadabra Interlude / Illingsworth · 97.306s · selected |  |
| QQ | invalid_response | Abracadabra Interlude / Illingsworth · 97s · selected |  |

**itunes:1239782722 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · Good Start / Illingsworth / Soundcloud Poop 2 / 130.456s
清洗后 · Good Start / Illingsworth / Soundcloud Poop 2 / 130.456s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Good Start / Illingsworth · 130s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | All Live, Pt. 1 / Illingsworth · 105.508s · title_mismatch；Always Negative / Illingsworth · 116.035s · title_mismatch；Call Me Now / Illingsworth · 140.826s · title_mismatch；Good Start / All-4-One · 228.666s · duration_over_8s；Goose Howard / Illingsworth · 133.198s · title_mismatch |  |
| QQ | invalid_response | Good Start / Illingsworth · 130s · selected；007 wit the Afro (Explicit) / Curtis Roach/Illingsworth · 160s · title_mismatch；Beat Fate (Explicit) / Silent Dust/Jon1st/Illingsworth/Selfsays · 201s · title_mismatch；Coffee Cup (feat. Illingsworth) / Rysta/Illingsworth · 133s · title_mismatch；Crumble (feat. DeMaciiio & Jay Squared) (Explicit) / Curtis Roach/Illingsworth/DeMaciiio/jay squared · 154s · title_mismatch |  |

**itunes:1239782723 · Kugou Music** · `QQ=invalid_response`

输入 · Frenchie / Illingsworth /  / 80.509s
清洗后 · Frenchie / Illingsworth /  / 80.509s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Frenchie / Illingsworth · 80s · eligible；BIG ONE / Frenchie · 239s · title_mismatch；Federal Express (feat. Frenchie)(Explicit) / Kappy Tano DF、Frenchie · 166s · title_mismatch；GEEKD / whotfiskoa、FRENCHIE! · 114s · title_mismatch；GEEKD (feat. FRENCHIE)(Explicit) / KOA、Frenchie · 111s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Frenchie / Illingsworth · 80.509s · selected；Aint Goin Nowhere (feat. B.o.B & Chanel West Coast) / Frenchie · 190s · title_mismatch；Birds and Butterflies / Frenchie · 188.513s · title_mismatch；Can I Lean On You? / Frenchie · 228.813s · title_mismatch；Don't Know Em (Explicit) / Frenchie · 224.68s · title_mismatch |  |
| QQ | invalid_response | Frenchie / Illingsworth · 80s · selected；007 wit the Afro (Explicit) / Curtis Roach/Illingsworth · 160s · title_mismatch；Beat Fate (Explicit) / Silent Dust/Jon1st/Illingsworth/Selfsays · 201s · title_mismatch；Coffee Cup (feat. Illingsworth) / Rysta/Illingsworth · 133s · title_mismatch；Crumble (feat. DeMaciiio & Jay Squared) (Explicit) / Curtis Roach/Illingsworth/DeMaciiio/jay squared · 154s · title_mismatch |  |

**itunes:1331019241 · NetEase Cloud Music** · `NetEase=invalid_response`

输入 · Linger - Demo / indie chindie / From Your Bedroom EP / 286.956s
清洗后 · Linger - Demo / indie chindie / From Your Bedroom EP / 286.956s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

### 失败根因 · selection_reject

**itunes:1018699821 · Kugou Music** · `lyric_credit_artist_mismatch`

输入 · カミサマネジマキ feat.GUMI / kemu /  / 215.800s
清洗后 · カミサマネジマキ feat.GUMI / kemu /  / 215.800s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | カミサマネジマキ / kemu、GUMI · 214s · eligible；カミサマネジマキ / kemu、GUMI · 215s · eligible；カミサマネジマキ / kemu、GUMI · 215.875s · eligible；カミサマネジマキ / kemu、GUMI · 217s · eligible；カミサマネジマキ (神明发条) / kemu、GUMI · 215s · eligible | lyric_credit_artist_mismatch |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Copycat / CircusP/GUMI · 284.662s · title_mismatch；ECHO / GUMI/CircusP/Crusher-P · 227.9s · title_mismatch；Gears of Love / Giga/レタスP/GUMI · 259.186s · title_mismatch；LUVORATORRRRRY! / GUMI/鏡音リン/Giga/Reol · 207s · title_mismatch；Machine Gun / GUMI/KIRA · 224.836s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1020098175 · YouTube Music** · `identity_ambiguous`

输入 · Dixie Flatline - Just Be Friends feat.巡音ルカ (MV) /  /  / 318.417s
清洗后 · Just Be Friends feat.巡音ルカ / Dixie Flatline /  / 318.417s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Just Be Friends / おさむらいさん、Dixie Flatline · 318s · eligible；Just Be Friends (朋友关系) / おさむらいさん、Dixie Flatline · 318s · eligible；Just Be Friends / Dixie Flatline、巡音ルカ · 300s · eligible；Just Be Friends / Dixie Flatline、巡音ルカ · 301s · eligible；Just Be Friends / Dixie Flatline、巡音ルカ · 302s · eligible | identity_ambiguous |
| LRCLIB | empty | Just Be Friends (feat. 巡音ルカ) / Dixie Flatline · 301.093s · eligible；Just Be Friends (feat. 巡音ルカ) / dixie flatline · 301s · ambiguous_gap；Just Be Friends (feat. 巡音ルカ) / Dixie Flatline feat. Megurine Luka · 299s · ambiguous_gap；Just Be Friends (feat. 巡音ルカ) / Dixie Flatline, 巡音ルカ · 301s · ambiguous_gap |  |
| LRCMux | empty |  |  |
| NetEase | empty | Just Be Friends / Dixie Flatline/ゼブラ · 300s · ambiguous_gap；Just Be Friends / Dixie Flatline/巡音ルカ · 300s · ambiguous_gap；Just Be Friends / Dixie Flatline/巡音ルカ · 300.24s · ambiguous_gap；Just Be Friends / Dixie Flatline/巡音ルカ · 301.469s · ambiguous_gap；Just Be Friends / Dixie Flatline/巡音ルカ · 302s · ambiguous_gap |  |
| QQ | candidate | Just Be Friends / 巡音流歌/Dixie Flatline · 301s · selected；Just Be Friends / clear/nero/りぶ/日本群星 · 313s · artist_mismatch；Just Be Friends / Vivid BAD SQUAD · 300s · artist_mismatch；Just Be Friends / ゼブラ/らっぷびと · 298s · artist_mismatch；Just Be Friends / 小豆沢心羽 · 301s · artist_mismatch | identity_ambiguous |

**itunes:1020385523 · Soda Music** · `identity_ambiguous`

输入 · งมงาย / Bodyslam / Bodyslam / 240.147s
清洗后 · งมงาย / Bodyslam / Bodyslam / 240.147s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | งมงาย / Bodyslam · 239s · eligible；งมงาย / Bodyslam · 239.699s · eligible；Obsessed / Bodyslam · 240.195s · title_mismatch；Sticker / Bodyslam · 245s · title_mismatch；คราม / Bodyslam · 293s · title_mismatch | identity_ambiguous |
| LRCLIB | candidate | งมงาย / Bodyslam · 240s · selected | timeline_conflict |
| LRCMux | candidate | งมงาย / Bodyslam · 240s · eligible | identity_ambiguous |
| NetEase | candidate | งมงาย / Bodyslam · 240.146s · selected | timeline_conflict |
| QQ | candidate | งมงาย / Bodyslam · 239s · selected；งมงาย / Bodyslam · 240.147s · selected | identity_ambiguous |

**itunes:1020385524 · YouTube Music** · `identity_ambiguous`

输入 · Bodyslam - สักวันฉันจะดีพอ (MV) /  /  / 239.253s
清洗后 · สักวันฉันจะดีพอ / Bodyslam /  / 239.253s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | สักวันฉันจะดีพอ / Bodyslam · 234.71s · eligible；สักวันฉันจะดีพอ / Bodyslam · 234s · eligible；สักวันฉันจะดีพอ / Bodyslam · 224s · eligible；สักวันฉันจะดีพอ / Littlem · 244s · artist_mismatch；สักวันฉันจะดีพอ / Zippoe Jelly · 227s · artist_mismatch | identity_ambiguous |
| LRCLIB | empty | สักวันฉันจะดีพอ / Bodyslam · 234s · eligible；สักวันฉันจะดีพอ / Bodyslam · 224s · eligible；สักวันฉันจะดีพอ / Bodyslam · 225s · eligible；09. สักวันฉันจะดีพอ / Bodyslam · 225s · title_mismatch |  |
| LRCMux | candidate | สักวันฉันจะดีพอ / Bodyslam · 234s · eligible | identity_ambiguous |
| NetEase | candidate | สักวันฉันจะดีพอ / Bodyslam · 234.71s · selected；สักวันฉันจะดีพอ / Bodyslam · 224.253s · same_recording_duplicate；สักวันฉันจะดีพอ / Bodyslam · 224.426s · ambiguous_shadow；สักวันฉันจะดีพอ / Zippoe Jelly · 227.666s · artist_mismatch；รักครึ่งนึง อดทนครึ่งนึง / Bodyslam · 241.704s · title_mismatch | identity_ambiguous |
| QQ | candidate | สักวันฉันจะดีพอ / Bodyslam · 239.253s · selected；สักวันฉันจะดีพอ / Bodyslam · 224s · selected | identity_ambiguous |

**itunes:1021308245 · Kugou Music** · `identity_ambiguous`

输入 · ปลายทาง / Bodyslam /  / 251.360s
清洗后 · ปลายทาง / Bodyslam /  / 251.360s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | ปลายทาง / Bodyslam · 250s · eligible；ปลายทาง / Bodyslam · 251s · eligible；ปลายทาง / Bodyslam · 251.402s · eligible；Plai tang / Bodyslam · 250s · title_mismatch；Plai tang / Bodyslam · 250.566s · title_mismatch | identity_ambiguous |
| LRCLIB | candidate | ปลายทาง / Bodyslam · 251s · selected；ปลายทาง / Bodyslam · 252s · eligible；ปลายทาง / Bodyslam · 253.1s · eligible；05. ปลายทาง / Bodyslam · 251.271s · title_mismatch；06. ปลายทาง / Bodyslam · 250.595s · title_mismatch | identity_ambiguous |
| LRCMux | candidate | ปลายทาง / Bodyslam · 251s · eligible | identity_ambiguous |
| NetEase | empty | ปลายทาง / Bodyslam · 250.533s · same_recording_duplicate；ปลายทาง / Bodyslam · 251.36s · selected；ความเชื่อ / Bodyslam · 297.093s · title_mismatch；งมงาย / Bodyslam · 240.146s · title_mismatch；ปลายทาง / Bodyslam · 263.626s · duration_over_8s |  |
| QQ | empty |  |  |

**itunes:1049529730 · Soda Music** · `identity_ambiguous`

输入 · Carol of the Bells / John Williams / Home Alone (Original Motion Picture Soundtrack) [Anniversary Edition] / 85.267s
清洗后 · Carol of the Bells / John Williams / Home Alone (Original Motion Picture Soundtrack) [Anniversary Edition] / 85.267s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Carol Of The Bells / John Williams · 86s · eligible；Carol of the Bells / John Williams · 85s · eligible；Carol of the Bells / John Williams、Mykola Leontovych · 85s · eligible；Carol of the Bells / John Christopher Williams · 85s · artist_mismatch；Carol of the Bells / John Christopher Williams · 86s · artist_mismatch |  |
| LRCLIB | candidate | Carol of the Bells / John Williams · 85s · selected | timeline_conflict |
| LRCMux | empty | Carol of the Bells (From "Home Alone" Soundtrack) / John Williams · 85s · title_mismatch |  |
| NetEase | candidate | Carol of the Bells / John Williams · 86.76s · selected | timeline_conflict |
| QQ | candidate | Carol Of The Bells / John Williams · 85.267s · selected；Carol Of The Bells / John Williams · 86s · selected；Carol of the Bells / John Williams/Mykola Leontovych · 85.267s · ambiguous_gap；Carol of the Bells / John Williams/Mykola Leontovych · 86s · ambiguous_gap；Carol Of The Bells / Lindsey Stirling · 85.267s · artist_mismatch | identity_ambiguous |

**itunes:1055384891 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · Natalia Lafourcade - Para Qué Sufrir (Official Video) / Natalia Lafourcade /  / 241.733s
清洗后 · Para Qué Sufrir / Natalia Lafourcade /  / 241.733s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Para Qué Sufrir / Natalia LaFourcade · 226s · eligible；Para Qué Sufrir / Natalia LaFourcade、jorge drexler · 226s · eligible；Para Que Sufrir / Primicia · 234s · artist_mismatch；Para Que Sufrir / Los Consentidos Rebeld's · 221s · artist_mismatch；Amor, Amor de Mis Amores / Devendra Banhart、Natalia LaFourcade · 237s · title_mismatch |  |
| LRCLIB | empty | Para Qué Sufrir / Natalia Lafourcade · 236.426s · eligible；Para Qué Sufrir (Versión Acústica) (Ft. Jorge Drexler) / Natalia Lafourcade · 236s · eligible；Para qué sufrir (versión acústica) (feat. Jorge Drexler) / Natalia Lafourcade · 236s · eligible；Para qué sufrir [versión acústica] (with Jorge Drexler) / Natalia Lafourcade · 236s · eligible；Para Qué Sufrir / Natalia Lafourcade · 227s · eligible |  |
| LRCMux | candidate | Para Qué Sufrir / Natalia Lafourcade · 237s · eligible |  |
| NetEase | empty | Para Qué Sufrir / Natalia Lafourcade · 226.789s · ambiguous_gap；Para Qué Sufrir / Natalia Lafourcade/Jorge Drexler · 226.324s · ambiguous_gap；Para Qué Sufrir / Ivan Noble · 258.377s · artist_mismatch；Para Qué Sufrir / Ivan Noble · 258.533s · artist_mismatch；Para Qué Sufrir / Mary Alfaro Velasco · 281.437s · duration_over_8s |  |
| QQ | candidate | Para Qué Sufrir / Natalia Lafourcade · 241.733s · selected；Para Qué Sufrir / Natalia Lafourcade · 226s · selected | lower_rank |

质量 · 无 · 有效 41 行 · 跨度 182.42s · 重叠 0 · 识别语种 es

**itunes:1055384892 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · Natalia Lafourcade - Nunca Es Suficiente (Official Video) / Natalia Lafourcade /  / 252.107s
清洗后 · Nunca Es Suficiente / Natalia Lafourcade /  / 252.107s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Nunca Es Suficiente / Miguel Angel Tzul y Su Marimba Orquesta、Maria Daniela Azpiazu Tamayo、Natalia LaFourcade · 254s · eligible；Nunca Es Suficiente / Carmen Paredes、Natalia LaFourcade · 259s · eligible；Nunca Es Suficiente / Lizette La Caribeña、Maria Daniela Azpiazu Tamayo、Natalia LaFourcade · 258s · eligible；Nunca Es Suficiente / Natalia LaFourcade · 237s · eligible；Nunca Es Suficiente / Natalia LaFourcade · 261s · eligible |  |
| LRCLIB | empty | Nunca Es Suficiente / Natalia Lafourcade · 237s · eligible；Nunca Es Suficiente / Natalia Lafourcade · 240s · eligible；Nunca Es Suficiente / Natalia Lafourcade · 266s · eligible；Nunca es suficiente / Natalia Lafourcade · 237s · eligible；Nunca es suficiente / Natalia Lafourcade · 239s · eligible |  |
| LRCMux | candidate | Nunca Es Suficiente / Natalia Lafourcade · 260s · eligible |  |
| NetEase | empty | Nunca Es Suficiente / Natalia Lafourcade · 237.168s · ambiguous_gap；Nunca Es Suficiente / Natalia Lafourcade · 261.038s · ambiguous_gap；Nunca Es Suficiente / Los Angeles Azules/Natalia Lafourcade · 266.015s · ambiguous_gap；Nunca Es Suficiente / Los Angeles Azules/Natalia Lafourcade · 266.04s · ambiguous_gap；MI RESPIRAR / MXSIV · 102.719s · title_mismatch |  |
| QQ | candidate | Nunca Es Suficiente / Natalia Lafourcade · 252.107s · selected；Nunca Es Suficiente / Natalia Lafourcade · 237s · selected | lower_rank |

质量 · 无 · 有效 33 行 · 跨度 204.87s · 重叠 0 · 识别语种 es

**itunes:1055384902 · NetEase Cloud Music** · `timeline_conflict`

输入 · Lo Que Construimos (Versión Reggae) / Natalia Lafourcade / Hasta la Raíz (Edición Especial) / 325.227s
清洗后 · Lo Que Construimos (Versión Reggae) / Natalia Lafourcade / Hasta la Raíz (Edición Especial) / 325.227s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Lo Que Construimos (Versión Reggae) / Natalia LaFourcade · 325s · eligible；Amor, Amor de Mis Amores / Devendra Banhart、Natalia LaFourcade · 237s · title_mismatch；Amor, Amor de Mis Amores / Natalia LaFourcade、Devendra Banhart · 237s · title_mismatch；Azul / Natalia LaFourcade、Rodrigo Amarante · 291s · title_mismatch；Caminar bonito / Natalia LaFourcade · 237s · title_mismatch |  |
| LRCLIB | candidate | Lo Que Construimos  (Versión Reggae) / Natalia Lafourcade · 325s · selected；Lo Que Construimos (Versión Reggae) / Natalia Lafourcade · 325s · eligible | timeline_conflict |
| LRCMux | empty | Lo Que Construimos / Natalia Lafourcade · 279s · title_mismatch |  |
| NetEase | candidate | Lo Que Construimos (Versión Reggae) / Natalia Lafourcade · 325.288s · selected | timeline_conflict |
| QQ | empty |  |  |

**itunes:1056476586 · QQ Music** · `resolver_metadata_unverified`

输入 · 兜圈 (偶像劇《必娶女人》片尾曲) / 林宥嘉 /  / 243.733s
清洗后 · 兜圈 (偶像劇《必娶女人》片尾曲) / 林宥嘉 /  / 243.733s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 兜圈 / Pakway · 242s · title_mismatch；兜圈 / 听风雪 · 233s · title_mismatch；兜圈 / 呱小吉 · 163s · title_mismatch；兜圈 / 林宥嘉 · 245s · title_mismatch；兜圈 (10秒Live片段) / 林宥嘉 · 10s · title_mismatch |  |
| LRCLIB | empty | 兜圈 (偶像劇「必娶女人」片尾曲) / 林宥嘉 · 搜索候选 |  |
| LRCMux | candidate | 兜圈 (偶像劇「必娶女人」片尾曲) / 林宥嘉 · 245s · eligible | resolver_metadata_unverified |
| NetEase | empty | Me & U / 邓福如 AFÜ · 197s · title_mismatch；不想懂得 / 张韶涵 · 276.52s · title_mismatch；倒带 / 蔡依林 · 264.413s · title_mismatch；兜圈 (live) / 林宥嘉 · 247.752s · title_mismatch；别再想见我 / 许光汉 · 270.001s · title_mismatch |  |
| QQ | empty | 兜圈 / DeeZoo · 242s · title_mismatch；兜圈 / Pakway · 242s · title_mismatch；兜圈 / 叁三san · 18s · title_mismatch；兜圈 / 大柯 · 243s · title_mismatch；兜圈 / 林宥嘉 · 245s · title_mismatch |  |

### 失败根因 · source_miss

**itunes:1011120975 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · メランコリック(カバー) feat.らむだーじゃん / Junky / EXIT TUNES PRESENTS 神曲を歌ってみた 3 / 221.143s
清洗后 · メランコリック(カバー) feat.らむだーじゃん / Junky / EXIT TUNES PRESENTS 神曲を歌ってみた 3 / 221.143s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | メランコリック / 96猫 · 220s · title_mismatch；メランコリック / Junky · 217s · title_mismatch；メランコリック / Junky · 219s · title_mismatch；メランコリック / Junky、みかりん* · 219s · title_mismatch；メランコリック / Junky、鏡音リン · 217s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | From The Back / drethejunkie · 141.361s · title_mismatch；Happy Halloween / Junky/柊優花/鎖那 · 244.323s · title_mismatch；Happy Halloween / Junky/鏡音リン · 246.03s · title_mismatch；Her Favourite / drethejunkie · 17.438s · title_mismatch；Horsepower / drethejunkie · 138.389s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1017186957 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 右肩の蝶 (そんなふいんきver) / ぐるたみん /  / 264.500s
清洗后 · 右肩の蝶 (そんなふいんきver) / ぐるたみん /  / 264.500s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 右肩の蝶 / 96猫 · 267s · title_mismatch；右肩の蝶 / Roselia · 276s · title_mismatch；右肩の蝶 / VALSHE · 264s · title_mismatch；右肩の蝶 / dongdang · 255s · title_mismatch；右肩の蝶 / m · 269s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | RESSiSTANCE / ぐるたみん · 148.691s · title_mismatch；Yell For / ぐるたみん · 249.103s · title_mismatch；いーあるふぁんくらぶ / ぐるたみん · 237s · title_mismatch；ロストワンの号哭 / ぐるたみん · 215.4s · title_mismatch；右肩の蝶 / ぐるたみん/のりP · 264.624s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1018772195 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · トルコ行進曲 - オワタ\(^o^)/(Vocalostar ver.) feat.初音ミク / オワタP / EXIT TUNES PRESENTS Vocalostar feat.初音ミク / 182.016s
清洗后 · トルコ行進曲 - オワタ\(^o^)/(Vocalostar ver.) feat.初音ミク / オワタP / EXIT TUNES PRESENTS Vocalostar feat.初音ミク / 182.016s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | II. Andante cantabile / Valery Afanassiev · 428s · title_mismatch；III. Presto / Valery Afanassiev · 216s · title_mismatch；スーパートルコ行進曲 - オワタ＼ (^o^) ／ ver.2025 / オワタP、神威がくぽ、初音ミク、鏡音リン · 181s · title_mismatch；トルコ行進曲 / 96猫 · 182s · title_mismatch；トルコ行進曲 / ADDRJET · 172s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | トルコ行进曲-オワタ\(^o^)/ / オワタP/初音ミク · 181.946s · title_mismatch；トルコ行進曲 - オワタ＼(^o^) / 阿今 · 186.009s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1018772202 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · from Y to Y(Vocalostar ver.) feat.初音ミク / ジミーサムP / EXIT TUNES PRESENTS Vocalostar feat.初音ミク / 330.748s
清洗后 · from Y to Y(Vocalostar ver.) feat.初音ミク / ジミーサムP / EXIT TUNES PRESENTS Vocalostar feat.初音ミク / 330.748s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | From Y To Y / ジミーサムP、初音ミク · 333s · title_mismatch；From Y To Y / ジミーサムP、初音ミク · 334s · title_mismatch；From Y To Y / 初音ミク · 330s · title_mismatch；From Y To Y / 初音ミク · 331s · title_mismatch；From Y To Y (KTV版伴奏) / 初音ミク · 331s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Afterglow (English ver.) (feat. 初音ミク) / うどんタイマーP/初音ミク · 277.431s · title_mismatch；NEVER CRY (feat. 初音ミク) / AKworks/初音ミク · 158.769s · title_mismatch；RE:MAKE (feat. 初音ミク) / AKworks/初音ミク · 156.923s · title_mismatch；SPIN OUT (feat. 初音ミク) / AKworks/初音ミク · 156s · title_mismatch；TRICK (feat. 初音ミク) / AKworks/初音ミク · 154s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1018816585 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 初音ミクの消失(from 初音ミクの消失) feat.初音ミク / cosMo@暴走P /  / 289.000s
清洗后 · 初音ミクの消失(from 初音ミクの消失) feat.初音ミク / cosMo@暴走P /  / 289.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 0 / CosMo@暴走P、初音ミク · 220s · title_mismatch；A.I. / CosMo@暴走P、初音ミク · 274s · title_mismatch；Hyper∞LATiON / CosMo@暴走P、初音ミク · 138s · title_mismatch；∞ / CosMo@暴走P、初音ミク · 308s · title_mismatch；さよなら常识空间 / CosMo@暴走P、初音ミク · 278s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 初音ミクの分裂→破壊 / cosMo@暴走P/初音ミク · 331.986s · title_mismatch；初音ミクの戸惑 / cosMo@暴走P/初音ミク · 306s · title_mismatch；初音ミクの消失 / cosMo@暴走P/初音ミク · 288.36s · title_mismatch；初音ミクの消失 / cosMo@暴走P/初音ミク · 289.36s · title_mismatch；初音ミクの消失 / cosMo@暴走P/初音ミク · 292.06s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1052808294 · YouTube Music** · `no_compatible_recording_in_observed_searches`

输入 · 【搬運｜雙語字幕】 約翰 · 威廉斯 - 12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya (Arr. J. Williams for Guitar) (Official Video) [4K] / 約翰 · 威廉斯 - Topic / John Williams Plays Spanish Music / 238.467s
清洗后 · 【搬運｜雙語字幕】 約翰 · 威廉斯 - 12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / 約翰 · 威廉斯 / John Williams Plays Spanish Music / 238.467s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya / John Christopher Williams、Enrique Granados · 220s · title_mismatch；Theme From Schindler's List (From "Schindler's List" Soundtrack) / John Christopher Williams、Itzhak Perlman、Boston Symphony Orchestra · 255s · title_mismatch；Violin Partita No. 1 in B Minor, BWV 1002 (Excerpts Arr. J. Williams for Guitar): VI. Double / John Christopher Williams · 147s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Flute Concerto No. 1 in G Major:I. Allegro moderato / English Chamber Orchestra/Ian Watson/English Chamber Orchestra/William Bennett/Mary Eade/Ian Watson/William Bennett/John H. West/Mary Eade/John West · 261.668s · title_mismatch；Flute Concerto No. 1 in G Major:II. Adagio / English Chamber Orchestra/Ian Watson/English Chamber Orchestra/William Bennett/Mary Eade/Ian Watson/William Bennett/John H. West/Mary Eade/John West · 215.693s · title_mismatch；Flute Concerto No. 1 in G Major:III. Allegro spiritoso / English Chamber Orchestra/Ian Watson/English Chamber Orchestra/William Bennett/Mary Eade/Ian Watson/William Bennett/John H. West/Mary Eade/John West · 199.993s · title_mismatch；Porgy and Bess, Act 2, Scene 1:"Boy! Come here, boy!" (Archdale, Scipio, Clara, Serena, Mingo, Jake, Porgy, Frazier, Chorus) / Linda Thompson/Harolyn Blackwell/Cynthia Clarey/Bruce Hubbard/Willard White/William Johnson/Barrington Coleman/Glyndebourne Festival Chorus/John Fraser/London Philharmonic Orchestra/Sir Simon Rattle/Ted Maynard · 160s · title_mismatch；Porgy and Bess, Act 2, Scene 1:"Honey, we sure goin' strut our stuff today!" - "Bess, you is my woman now" (Jake, Porgy, Bess) / Willard White/Cynthia Haymon/Bruce Hubbard/John Fraser/London Philharmonic Orchestra/Sir Simon Rattle · 374.893s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1057799381 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 在路旁 (DJ混音版) / 鍾立風 /  / 417.564s
清洗后 · 在路旁 (DJ混音版) / 鍾立風 /  / 417.564s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ƤƤ (黑胶版) / 钟立风 · 415s · title_mismatch；不要留我陪你过夜 / 钟立风 · 249s · title_mismatch；今天是你的生日,妈妈 (Original Version) / 钟立风 · 292s · title_mismatch；今天是你的生日,妈妈 (纯真年代版) / 钟立风 · 311s · title_mismatch；今天是你的生日,妈妈 (长大成人版) / 钟立风 · 313s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 今天是你的生日，妈妈(original version) / 钟立风 · 292.579s · title_mismatch；再见了，最爱的人 / 钟立风 · 172.333s · title_mismatch；在路旁 / 钟立风 · 307.691s · title_mismatch；在路旁 (DJ Hunter Remix) / 钟立风/DJ Hunter · 417.564s · title_mismatch；在路旁 (LIVE) / 钟立风 · 314.24s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1059966683 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 我們的世界 (DJ混音版) / 麥田守望者 /  / 288.000s
清洗后 · 我們的世界 (DJ混音版) / 麥田守望者 /  / 288.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Don't Say It's Too Late / Westlife · 252s · title_mismatch；Evergreen / Westlife · 244s · title_mismatch；I Cry / Westlife · 252s · title_mismatch；Our World / Blasterjaxx、Daniele Sorrentino · 241s · title_mismatch；Our World (feat. Daniele Sorrentino) / Blasterjaxx、Daniele Sorrentino · 241s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一意孤行 / 麦田守望者 · 320.106s · title_mismatch；在路上 / 麦田守望者 · 170s · title_mismatch；我们的世界 / 薛之谦 · 253.8s · title_mismatch；我们的世界 / 薛之谦 · 257.8s · title_mismatch；我们的世界 / 麦田守望者 · 288s · title_mismatch |  |
| QQ | empty | Our World / Polarr/Bien · 306s · title_mismatch；Our world / ZanKwan Music/王俊凯 · 168s · title_mismatch；The Perfect Day / 麦田守望者 · 233s · title_mismatch；World of Our Own / Westlife · 212s · title_mismatch；World of Our Own (Live at Ulster Hall) / Westlife · 250s · title_mismatch |  |

**itunes:1175967857 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · Listen To Love (Original Television Soundtrack), Pt. 3 - That Kind of Night / Urban Zakapa /  / 233.356s
清洗后 · Listen To Love (Original Television Soundtrack), Pt. 3 - That Kind of Night / Urban Zakapa /  / 233.356s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | EMPTY / Urban Zakapa · 233s · title_mismatch；Lindsey's March / Bloodband · 213s · title_mismatch；Southbound & Unapologetic / The Dusty Rebel · 191s · title_mismatch；Southbound on Sunday / The Midnight Groove · 219s · title_mismatch；That Kind Of Night / Scotty Thurman and The Perfect Trouble Band · 346s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fields of Aid / Art Famely · 225.479s · title_mismatch；Happy Toes / Saki2 · 272.21s · title_mismatch；Listen To Love (Acoustic) / The Big Sur · 239.53s · title_mismatch；Listen to Love (Extended Dub Mix) / Nick Jay/Jet Boot Jack/Zoe Badwi · 447.36s · title_mismatch；Listen to Love (Extended Mix) / Nick Jay/Jet Boot Jack/Zoe Badwi · 447.36s · title_mismatch |  |
| QQ | empty | That Kind Of Night / Dub-C/Dreyfus · 198s · title_mismatch；That Kind Of Night / Scotty Thurman and The Perfect Trouble Band · 346s · title_mismatch；That Kind Of Night / toneand · 216s · title_mismatch；That Kind of Night / All The Real Girls · 248s · title_mismatch；That Kind of Night / Country Meatball · 248s · title_mismatch |  |

**itunes:1198394447 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · Mixxxture Project, Vol. 1 - Nosedive / Dynamicduo & CHEN /  / 231.679s
清洗后 · Mixxxture Project, Vol. 1 - Nosedive / Dynamicduo & CHEN /  / 231.679s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 기다렸다 가 / Dynamicduo、CHEN · 231s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 기다렸다 가 / Dynamic Duo/CHEN · 231.678s · title_mismatch；어떻게 (Prod. By Philtre) / 柳俊烈 · 259.993s · title_mismatch；어떻게 (Prod. By Philtre) (Inst.) / 柳俊烈 · 259.993s · title_mismatch |  |
| QQ | empty |  |  |

### 失败根因 · unclassified

**itunes:1003677430 · NetEase Cloud Music** · `no_candidates`

输入 · Together (『ポケットモンスター ダイヤモンド&パール』第2〜78話OP) / ユミコ / 熱烈!アニソン魂 THE BEST カバー楽曲集 TVアニメシリーズ「ポケモンシリーズ」 vol.1 / 236.442s
清洗后 · Together (『ポケットモンスター ダイヤモンド&パール』第2〜78話OP) / ユミコ / 熱烈!アニソン魂 THE BEST カバー楽曲集 TVアニメシリーズ「ポケモンシリーズ」 vol.1 / 236.442s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Together / 秋吉文江 (あきよし ふみえ) · 238s · artist_mismatch；Together / 秋吉文江 (あきよし ふみえ) · 239s · artist_mismatch；Together / 王铮亮 · 229s · artist_mismatch；Girls / Marcus & Martinus、Madcon · 208s · title_mismatch；Heartbeat / Marcus & Martinus · 165s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Together / Kaustubh Patil · 234.58s · artist_mismatch；Alone Together / Giganticide · 316.48s · title_mismatch；Lying Together / Rageology · 270.942s · title_mismatch；Together / Aliendoc · 207.92s · duration_over_8s；Together / Critical Mind · 131.926s · duration_over_8s |  |
| QQ | empty | Together（『ポケットモンスター ダイヤモンド&パール』第2～78話OP） / YUMIKO · 236s · artist_mismatch；Together / 秋吉文江 · 239s · artist_mismatch；Together / 王铮亮 · 229s · artist_mismatch；Children Of The Dark / Mono Inc. · 302s · title_mismatch；Fallin' Out / Keyshia Cole · 267s · title_mismatch |  |

**itunes:1009273525 · Kugou Music** · `no_candidates`

输入 · 威風堂々 (feat. 巡音ルカ & 初音ミク & GUMI & IA & 鏡音リン) / 梅とら /  / 201.231s
清洗后 · 威風堂々 (feat. 巡音ルカ & 初音ミク & GUMI & IA & 鏡音リン) / 梅とら /  / 201.231s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 威風堂々 feat.luz / luz、梅とら · 201.639s · eligible；威風堂々 feat.luz / 梅とら、luz · 201.639s · eligible；威風堂々 feat.luz (カバー) / luz、梅とら · 201.787s · eligible；威風堂々 feat.luz (カバー) / 梅とら、luz · 201s · eligible；威風堂々 / 緒方恵美、梅とら · 197s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 威風堂々 / 梅とら/巡音ルカ/初音ミク/GUMI/IA/鏡音リン · 200.437s · ambiguous_gap；威風堂々 / 梅とら/巡音ルカ/初音ミク/GUMI/IA/鏡音リン/MAYU · 201.693s · ambiguous_gap；威風堂々 / 青柳冬弥 · 198.106s · artist_mismatch；一騎当千 / 梅とら · 205.588s · title_mismatch；威風堂々 / Fantasista SQUAD/KAITO/東雲彰人/青柳冬弥/天馬司/神代類 · 149.544s · duration_over_8s |  |
| QQ | empty | 威風堂々 / 梅とら/luz · 201s · ambiguous_gap；威風堂々 / 梅とら/luz · 201.231s · ambiguous_gap；威風堂々 / 梅とら/小野贤章 · 201.231s · ambiguous_gap；威風堂々 / 梅とら/小野贤章 · 203s · ambiguous_gap；威風堂々 / 不是诺言 · 200s · artist_mismatch |  |

**itunes:1011667965 · Kugou Music** · `no_candidates`

输入 · Beraya Di Teratak / Ernie Zakri, Tasha Manshahar, Syed Shamim, Sissy Imann, Ippo Hafiz & Nastia /  / 245.090s
清洗后 · Beraya Di Teratak / Ernie Zakri, Tasha Manshahar, Syed Shamim, Sissy Imann, Ippo Hafiz & Nastia /  / 245.090s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Beraya Di Teratak / Ernie Zakri、Tasha Manshahar、Syed Shamim、Ippo Hafiz、Sissy Imann、Nastia · 242s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Beraya Di Teratak / Ernie Zakri/Tasha Manshahar/Syed Shamim/Ippo Hafiz/Sissy Imann/Nastia · 242.207s · selected |  |
| QQ | empty |  |  |

**itunes:1013767796 · VLC** · `no_candidates`

输入 · 03 - 天ノ弱 feat.GUMI.m4a / 164 /  / 187.900s
清洗后 · 天ノ弱 / 164 /  / 187.900s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 天ノ弱 / 164、GUMI · 187s · eligible；天ノ弱 / GUMI、164、森永真由美 · 186s · eligible；天ノ弱 / いかさん、164 · 187s · eligible；天ノ弱 / 164 · 185s · eligible；天ノ弱 / 164、そらる · 185s · eligible |  |
| LRCLIB | empty | 天ノ弱 / 164 · 186s · eligible；天ノ弱 / 164 · 186.5s · eligible；天ノ弱 / 164 · 187s · eligible；天ノ弱 / 164 · 188s · eligible；天ノ弱 / 164 · 188.029s · eligible |  |
| LRCMux | empty | 天ノ弱(カバー) feat. Mayumi Morinaga / 164 · 187s · title_mismatch |  |
| NetEase | empty | 天ノ弱 / 164/GUMI · 186.5s · ambiguous_gap；天ノ弱 / 164/GUMI · 187.663s · ambiguous_gap；天ノ弱 / 164/GUMI · 187.9s · ambiguous_gap；天ノ弱 / 164/GUMI · 187.986s · ambiguous_gap；天ノ弱 / 164/GUMI · 188.3s · ambiguous_gap |  |
| QQ | empty | 天ノ弱 / 164/GUMI · 187.9s · selected；天ノ弱 / Akie秋绘 · 187.9s · artist_mismatch；天ノ弱 / こはならむ · 187.9s · artist_mismatch；天ノ弱 / 鹿乃 · 187.9s · artist_mismatch；天ノ弱 (天之弱) / 164/GUMI · 187s · title_mismatch |  |

**itunes:1018699809 · Kugou Music** · `no_candidates`

输入 · いーあるふぁんくらぶ feat.GUMI・鏡音リン / ミキト(みきとP) /  / 235.700s
清洗后 · いーあるふぁんくらぶ feat.GUMI・鏡音リン / ミキト(みきとP) /  / 235.700s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | いーあるふぁんくらぶ / みきとP · 238s · artist_mismatch；39みゅーじっく! / みきとP · 265s · title_mismatch；39みゅーじっく! / みきとP、初音ミク · 265s · title_mismatch；Peaky Peaky / 初音ミク、鏡音リン、みきとP · 185s · title_mismatch；Tears River (bonus track) / みきとP、初音ミク · 277s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Copycat / CircusP/GUMI · 284.662s · title_mismatch；ECHO / GUMI/CircusP/Crusher-P · 227.9s · title_mismatch；Gears of Love / Giga/レタスP/GUMI · 259.186s · title_mismatch；LUVORATORRRRRY! / GUMI/鏡音リン/Giga/Reol · 207s · title_mismatch；Machine Gun / GUMI/KIRA · 224.836s · title_mismatch |  |
| QQ | empty | いーあるふぁんくらぶ / ちぃむdmp☆ · 236s · artist_mismatch；いーあるふぁんくらぶ (一二粉丝俱乐部) / GUMI/镜音铃 · 237s · artist_mismatch；いーあるふぁんくらぶ (一二粉丝俱乐部) / MikitoP/GUMI/镜音铃 · 237s · artist_mismatch；いーあるふぁんくらぶ (一二粉丝俱乐部) / ワンダーランズ×ショウタイム · 237s · artist_mismatch；いーあるふぁんくらぶ / Hello Happy World! · 238s · artist_mismatch |  |

**itunes:1018699810 · NetEase Cloud Music** · `no_candidates`

输入 · Twilight ∞ nighT feat.初音ミク、鏡音リン・レン、巡音ルカ、KAITO、MEIKO、GUMI、神威がくぽ / ひとしずくP × やま△ / EXIT TUNES PRESENTS Vocalosensation feat.初音ミク / 223.700s
清洗后 · Twilight ∞ nighT feat.初音ミク、鏡音リン・レン、巡音ルカ、KAITO、MEIKO、GUMI、神威がくぽ / ひとしずくP × やま△ / EXIT TUNES PRESENTS Vocalosensation feat.初音ミク / 223.700s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Twilight ∞ nighT / ひとしずくP、初音ミク、鏡音リン・レン、日本群星 · 225s · artist_mismatch；Pinky Blue / めろくる、巡音ルカ、KAITO · 182s · title_mismatch；シークレットサマー / Picco、Reno、purini、Mi7s3、初音ミク、鏡音リン、巡音ルカ、MEIKO · 147s · title_mismatch；千本桜 / 初音ミク、镜音リン・レン、巡音ルカ、KAITO、Haigo Meiko · 245s · title_mismatch；神のまにまに / 初音ミク、GUMI、鏡音リン · 256s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Twilight ∞ nighT / 01/凌汐不是凌汐/Hina子/章鱼丸子/梅雨/小雪/懿冉Kyoki/Modoo · 224.916s · artist_mismatch；Twilight ∞ nighT / ひとしずく×やま△/初音ミク/鏡音リン/鏡音レン/巡音ルカ/MEIKO/KAITO/神威がくぽ/GUMI · 224.661s · artist_mismatch；Twilight ∞ nighT / ひとしずく×やま△/初音ミク/鏡音リン・レン/巡音ルカ/KAITO/MEIKO/GUMI/神威がくぽ · 225.694s · artist_mismatch；Twilight∞nighT / 松下/柿チョコ/しゃむおん/nero/ゆう十/ぐるたみん/おさむらいさん/eclair/リシェ/mao/mallor/おむ · 225.5s · artist_mismatch；Twilight ∞ nighT / Hitoshizuku/Yama/鏡音リン/鏡音レン · 226.246s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1019179105 · NetEase Cloud Music** · `no_candidates`

输入 · 悪ノ娘 (feat. 鏡音リン & 鏡音レン) / mothy_悪ノP feat.鏡音リン、鏡音レン / 悪ノ王国~Evils Kingdom~ (feat. 鏡音リン & 鏡音レン) / 276.000s
清洗后 · 悪ノ娘 (feat. 鏡音リン & 鏡音レン) / mothy_悪ノP feat.鏡音リン、鏡音レン / 悪ノ王国~Evils Kingdom~ (feat. 鏡音リン & 鏡音レン) / 276.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 悪ノ娘 / mothy、鏡音リン · 275s · artist_mismatch；悪ノ娘 / mothy、鏡音リン · 276s · artist_mismatch；悪ノ娘 / 鏡音リン、mothy · 275s · artist_mismatch；悪ノ娘 / 鏡音リン、mothy · 277s · artist_mismatch；悪ノ娘 / 鏡音リン、mothy · 278s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fallin' Down / 鏡音レン · 243.2s · title_mismatch；【鏡音レン/Kagamine Len】ロミオとシンデレラ (Romeo and Cinderella)【VOCALOIDカバー】 / 鏡音レン · 279.614s · title_mismatch；スペクタクルチューン / 融合P/鏡音リン/鏡音レン · 220.499s · title_mismatch；トゥルティンアンテナ-Junk mix- / Junky/鏡音リン/鏡音レン · 254.066s · title_mismatch；ラヴィ / 25時、ナイトコードで。/鏡音レン · 180.284s · title_mismatch |  |
| QQ | empty | 悪ノ娘 / mothy · 277s · artist_mismatch；悪ノ娘 / こいずみ桃黎/音街ウナ · 276s · artist_mismatch；悪ノ娘 / 初音未来 · 278s · artist_mismatch；Blessing / halyosy/初音未来/镜音铃/镜音连/巡音流歌/KAITO/MEIKO · 271s · title_mismatch；Cracke [Я] [feat. 鏡音リン & 鏡音レン] / △○□×/镜音铃/镜音连 · 190s · title_mismatch |  |

**itunes:1020072910 · Kugou Music** · `no_candidates`

输入 · Soar -overdrive- feat.F9 with prkr(カバー) / minato(流星P) /  / 215.000s
清洗后 · Soar -overdrive- feat.F9 with prkr(カバー) / minato(流星P) /  / 215.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Soar -overdrive- / F9、prkr · 215s · artist_mismatch；Connecting / そらる、Reol、kradness、りぶ、森晴義、弟の姉、ろん、Minato、KK、しゃけみー · 297s · title_mismatch；Connecting / そらる、kradness、りぶ、弟の姉、ろん、Minato、しゃけみー、森晴義、REOL、日本群星 · 300s · title_mismatch；Eternal First Love / Minato · 205s · title_mismatch；I am having LOVE you / Minato · 222s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Soar -overdrive- / prkr/minato · 215.063s · artist_mismatch；Soar -overdrive- / 湊貴大/F9 · 218.07s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1020098183 · QQ Music** · `no_candidates`

输入 · 絵本『人柱アリス』 feat.初音ミク、鏡音リン・レン、MEIKO、KAITO / 雪那(歪P) /  / 192.000s
清洗后 · 絵本『人柱アリス』 feat.初音ミク、鏡音リン・レン、MEIKO、KAITO / 雪那(歪P) /  / 192.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 絵本『人柱アリス』 / 初音ミク、镜音リン・レン、MEIKO、KAITO · 188s · artist_mismatch；Afterglow / うどんタイマーP、初音ミク · 277s · title_mismatch；Ievan Polkka / 初音ミク · 151s · title_mismatch；Playback / 初音ミク、雨衣 · 141s · title_mismatch；Test Girl α / nagusaki、初音ミク · 175s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Aじゃないか (feat. 初音ミク & 鏡音リン) / ピノキオピー/初音ミク/鏡音リン · 155.918s · title_mismatch；Blessing (feat. 初音ミク&鏡音リン&鏡音レン&巡音ルカ&KAITO&MEIKO) / halyosy/初音ミク/鏡音リン/鏡音レン/巡音ルカ/KAITO/MEIKO · 271s · title_mismatch；Endless Road No. 3 (feat. 鏡音リン & 初音ミク) / エグゼチューン/鏡音リン/初音ミク · 74.96s · title_mismatch；「name」 (feat. 初音ミク & IA) / vai5000/初音ミク/IA · 168.965s · title_mismatch；ドーパミン (feat. 初音ミク) / タカエス/初音ミク · 133.125s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1020098191 · IINA** · `no_candidates`

输入 · 01. 蝶々P - え?あぁ、そう。 feat.初音ミク.flac /  /  / 198.000s
清洗后 · え?あぁ、そう。 feat.初音ミク / 蝶々P /  / 198.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | え?あぁ、そう. / 蝶々P · 197s · eligible；え?あぁ、そう. / 初音ミク、蝶々P · 196s · eligible；え?あぁ、そう. / 初音ミク、蝶々P · 197s · eligible；え?あぁ、そう. / 蝶々P、けったろ · 196s · eligible；え？あぁ、そう。 / 蝶々P、新社会人 · 199s · eligible |  |
| LRCLIB | empty | え?あぁ、そう。 (Feat. 初音ミク) / 蝶々P · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | empty | え?あぁ、そう. / 一之瀬ユウ/初音ミク · 197.226s · artist_mismatch；え?あぁ、そう. / 一之瀬ユウ/初音ミク · 205.973s · artist_mismatch；「name」 (feat. 初音ミク & IA) / vai5000/初音ミク/IA · 168.965s · title_mismatch；あいまみれ (feat. 初音ミク) / ikke/初音ミク · 170.456s · title_mismatch；みえないひかり (feat. 初音ミク) / クリームソーダP/初音ミク · 68.275s · title_mismatch |  |
| QQ | empty | えねみぃ (feat. 初音ミク & 重音テト) / ピノキオピー/初音未来/重音テト · 198s · title_mismatch；えんじぇる (feat. 初音ミク & 可不) / 初音未来/可不 · 198s · title_mismatch |  |

### 守卫 · backing · guard_false_match

**itunes:1443175206 · QQ Music** · `compatible_metadata`

输入 · Dear John (Instrumental with Background Vocals) / Taylor Swift /  / 407.907s
清洗后 · Dear John (Instrumental with Background Vocals) / Taylor Swift /  / 407.907s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Dear John / Taylor Swift · 407.144s · eligible；Dear John (Instrumental With Background Vocals) / Taylor Swift · 407s · eligible；Dear John / Taylor Swift · 403s · eligible；Dear John / Taylor Swift · 405s · eligible；Blank Space / Taylor Swift · 231s · title_mismatch |  |
| LRCLIB | empty | Dear John (Instrumental With Background Vocals) / Taylor Swift · 搜索候选；Dear John (Instrumental With Background Vocals) / Taylor Swift · 搜索候选；Dear John (Instrumental With Background Vocals) / Taylor Swift · 搜索候选；Dear John (Instrumental With Background Vocals) / Taylor Swift · 搜索候选 |  |
| LRCMux | candidate | Dear John / Taylor Swift · 403s · eligible | resolver_metadata_unverified |
| NetEase | empty | Dear John / Taylor Swift · 407.161s · ambiguous_gap；Dear John / Taylor Swift · 403.887s · ambiguous_gap；Dear John / Taylor Swift · 403.933s · ambiguous_gap；Dear John / Taylor Swift · 405.906s · ambiguous_gap；Call It What You Want / Taylor Swift · 201.555s · title_mismatch |  |
| QQ | empty |  |  |

质量 · 无 · 有效 26 行 · 跨度 368.47s · 重叠 0 · 识别语种 未确定

### 守卫 · backing · guard_unresolved

**itunes:1449977656 · NetEase Cloud Music** · `no_candidates`

输入 · D Minor Emotional Backing Track for Guitar Melodic Pop / Monster Backing Tracks / Guitar Backing Tracks / 320.040s
清洗后 · D Minor Emotional Backing Track for Guitar Melodic Pop / Monster Backing Tracks / Guitar Backing Tracks / 320.040s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | D Minor Emotional Backing Track for Guitar \| Melodic Pop / Monster Backing Tracks · 320s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | D Minor Emotional Backing Track for Guitar \| Melodic Pop / Monster Backing Tracks · 320.04s · selected |  |
| QQ | invalid_response | D Minor Emotional Backing Track for Guitar \| Melodic Pop / Monster Backing Tracks · 320s · selected |  |

**itunes:1449977657 · Kugou Music** · `no_candidates`

输入 · E Minor Rock Guitar Backing Track 100 BPM / Monster Backing Tracks /  / 309.513s
清洗后 · E Minor Rock Guitar Backing Track 100 BPM / Monster Backing Tracks /  / 309.513s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | E Minor Rock Guitar Backing Track \| 100 BPM / Monster Backing Tracks · 309s · eligible；E Minor Guitar Backing Track \| Funk Rock 120 BPM / Monster Backing Tracks · 256s · title_mismatch；E Minor Rock Guitar Backing Track / Jimmy C's Guitar Backing Tracks · 274s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | E Minor Rock Guitar Backing Track \| 100 BPM / Monster Backing Tracks · 309.512s · selected |  |
| QQ | invalid_response | E Minor Rock Guitar Backing Track \| 100 BPM / Monster Backing Tracks · 309s · selected；110 BPM Classic Funk Backing Track for Drummers Click Track Version / Monster Backing Tracks · 264s · title_mismatch；140 BPM Super Groove Funk Backing Track \| No Drums / Monster Backing Tracks · 221s · title_mismatch；140 BPM Super Groove Funk Backing Track \| No Drums with Click / Monster Backing Tracks · 221s · title_mismatch；80 BPM Slow Funk Practice Backing Track for Drummers with Click / Monster Backing Tracks · 247s · title_mismatch |  |

**itunes:1449977659 · QQ Music** · `no_candidates`

输入 · E Minor Emotional Pop Backing Track Best Quality HQ / Monster Backing Tracks /  / 367.348s
清洗后 · E Minor Emotional Pop Backing Track Best Quality HQ / Monster Backing Tracks /  / 367.348s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | E Minor Emotional Pop Backing Track \| Best Quality HQ / Monster Backing Tracks · 367s · eligible；E Minor Emotional Pop Backing Track \| Best Quality HQ / Guitar Backing Tracks · 366s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | E Minor Emotional Pop Backing Track \| Best Quality HQ / Monster Backing Tracks · 367.348s · selected；E Minor Emotional Pop Backing Track \| Best Quality HQ / Guitar Backing Tracks · 366.015s · artist_mismatch；E Minor Emotional Ballad Guitar Backing Track 72 bpm / Only Backing Tracks · 346.753s · title_mismatch；E Minor Emotional Ballad Jam Track / Only Backing Tracks · 346.789s · title_mismatch；E Minor Emotional Groove / GBS Backing Tracks · 664.695s · title_mismatch |  |
| QQ | invalid_response | E Minor Emotional Pop Backing Track / Best Quality HQ / Monster Backing Tracks · 367.348s · selected；E Minor Emotional Pop Backing Track \| Best Quality HQ / Monster Backing Tracks · 367s · selected |  |

**itunes:1449977660 · Kugou Music** · `instrumental_recording`

输入 · D Dorian Mode Groove Backing Track / Monster Backing Tracks /  / 256.850s
清洗后 · D Dorian Mode Groove Backing Track / Monster Backing Tracks /  / 256.850s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | D Dorian Mode Groove Backing Track / Monster Backing Tracks · 256s · eligible；Canzona III in D Dorian Mode / Andrej Harinek · 254s · title_mismatch；D Dorian Mode Groove Guitar Backing Track (Remastered) / Quist Backing Jam Tracks、Jacob Quistgaard、Quist · 636s · title_mismatch；D Dorian Mode Groovin' (Backing Track) / JamTracksMania · 637s · title_mismatch；D Dorian Mode Reggae / Josue Ponce · 273s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | D Dorian Mode Groove Backing Track / Monster Backing Tracks · 256.85s · selected；D Dorian Mode Groove Guitar Backing Track (Remastered) / Quist Backing Jam Tracks · 636.732s · title_mismatch；D Dorian Mode Groovin' (Backing Track) / JamTracksMania · 637.527s · title_mismatch |  |
| QQ | invalid_response | D Dorian Mode Groove Backing Track / Monster Backing Tracks · 256s · selected；110 BPM Classic Funk Backing Track for Drummers Click Track Version / Monster Backing Tracks · 264s · title_mismatch；140 BPM Super Groove Funk Backing Track \| No Drums / Monster Backing Tracks · 221s · title_mismatch；140 BPM Super Groove Funk Backing Track \| No Drums with Click / Monster Backing Tracks · 221s · title_mismatch；80 BPM Slow Funk Practice Backing Track for Drummers with Click / Monster Backing Tracks · 247s · title_mismatch |  |

**itunes:1693473013 · Kugou Music** · `no_candidates`

输入 · Guitar Backing Tracks - ROCK BLUES in E - 135 bpm / Dreamcatcher Backing Tracks /  / 243.580s
清洗后 · Guitar Backing Tracks - ROCK BLUES in E - 135 bpm / Dreamcatcher Backing Tracks /  / 243.580s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Guitar Backing Tracks - ROCK BLUES in E - 135 bpm / Dreamcatcher Backing Tracks · 243s · eligible；A \| Old style Rockabylly Guitar Backing Track / Guitar Backing Tracks · 208s · title_mismatch；Ab Vintage Boogie \| Rockabilly Backing Track in Ab \| 250 bpm / Guitar Backing Tracks · 230s · title_mismatch；Ab \| Old style Rockabylly Guitar Backing Track / Guitar Backing Tracks · 208s · title_mismatch；Bass + B3 Organ + Click / Backing Tracks by Music Skillz · 275s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 12 Bar Blues Backing Track Jam in A / Guitar Backing Tracks · 289.45s · title_mismatch；170 Bpm Boogie Woogie Backing Track for Drums (Drumless without Metronome) / Guitar Backing Tracks · 218.763s · title_mismatch；A - Melodic Ambient New Age Pop Backing Track / Guitar Backing Tracks · 305.228s · title_mismatch；A - Slow Blues Backing Track \| 46 BPM (feat. Pier Gonella) / Guitar Backing Tracks/Pier Gonella/Pier Gonella Jam · 620.303s · title_mismatch；Am Pop Rock Guitar Backing Track \| 96 BPM / Guitar Backing Tracks · 332.591s · title_mismatch |  |
| QQ | invalid_response | Guitar Backing Tracks - ROCK BLUES in E - 135 bpm / Dreamcatcher Backing Tracks · 243s · selected；Bass Backing Tracks - Rock Blues in A -170 bpm / Dreamcatcher Backing Tracks · 180s · title_mismatch；Bass Backing Tracks - Rock Blues in C -140 bpm / Dreamcatcher Backing Tracks · 218s · title_mismatch；Bass Backing Tracks - Rock Blues in D -160 bpm / Dreamcatcher Backing Tracks · 189s · title_mismatch；Bass Backing Tracks - Rock Blues in E - 135 bpm / Dreamcatcher Backing Tracks · 246s · title_mismatch |  |

### 守卫 · lofi · guard_unresolved

**itunes:1458598522 · Kugou Music** · `instrumental_recording`

输入 · Late Night Smoking / Lofi Instrumental Beats Kingz /  / 143.000s
清洗后 · Late Night Smoking / Lofi Instrumental Beats Kingz /  / 143.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Late Night Smoking / Lofi Instrumental Beats Kingz · 143s · eligible；BAG TALK! (Explicit) / KINGZ · 149s · title_mismatch；Beautiful / Kingz · 170s · title_mismatch；Bye Bye / Kingz · 210s · title_mismatch；DJOMBAMA / King Z · 221s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Late Night Smoking / Lofi Instrumental Beats Kingz · 143s · selected；Late Night Smoking / ChasBeats · 143.25s · artist_mismatch；Late Night Smoking / ChasBeats · 150.35s · artist_mismatch；Late Night Lofi Beat (Instrumental) / Lofi Hip-Hop Beats Masters · 164.025s · title_mismatch；Late Night Smoking / Off The Hook · 192.633s · duration_over_8s | instrumental_recording |
| QQ | invalid_response | Late Night Smoking / Lofi Instrumental Beats Kingz · 143s · selected；Late Night Smoking / ChasBeats · 143s · artist_mismatch；Late Night Smoking / John Ben/Smokey Bryan · 143s · artist_mismatch；Late Night Smoking (feat. Smokey Bryan) / John Ben/Smokey Bryan · 143s · artist_mismatch；Late Night Smoking / ChasBeats · 150s · artist_mismatch |  |

**itunes:1458598524 · Kugou Music** · `instrumental_recording`

输入 · Long Sleepless Night / Lofi Instrumental Beats Kingz /  / 166.500s
清洗后 · Long Sleepless Night / Lofi Instrumental Beats Kingz /  / 166.500s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Long Sleepless Night / Lofi Instrumental Beats Kingz · 166s · eligible；BAG TALK! (Explicit) / KINGZ · 149s · title_mismatch；Beautiful / Kingz · 170s · title_mismatch；Bye Bye / Kingz · 210s · title_mismatch；DJOMBAMA / King Z · 221s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Long Sleepless Night / Lofi Instrumental Beats Kingz · 166.5s · selected；Long Sleepless Night / Estate · 231.426s · duration_over_8s；Long Sleepless Night / Hindsight Bluegrass · 204.453s · duration_over_8s；Long Sleepless Nights / Buddha Tribe · 365.999s · title_mismatch；Long Sleepless Nights / Doctor Party and the Midnight Movers · 339.733s · title_mismatch | instrumental_recording |
| QQ | invalid_response | Long Sleepless Night / Lofi Instrumental Beats Kingz · 166s · selected；Always A Dream / Lofi Instrumental Beats Kingz · 118s · title_mismatch；Chilling in Thailand / Lofi Instrumental Beats Kingz · 146s · title_mismatch；Devil is a Liar / Lofi Instrumental Beats Kingz · 97s · title_mismatch；Dripping Slowly / Lofi Instrumental Beats Kingz · 93s · title_mismatch |  |

**itunes:1468964096 · QQ Music** · `no_candidates`

输入 · Bling Bling / LoFi Instrumental, Lofi Hip-Hop Beats & Beats De Rap /  / 129.052s
清洗后 · Bling Bling / LoFi Instrumental, Lofi Hip-Hop Beats & Beats De Rap /  / 129.052s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Bling Bling / Lofi Hip-Hop Beats、LoFi Instrumental、Beats De Rap · 129s · eligible；Above My Road / Lumipa Beats、Lofi Hip-Hop Beats、Beats De Rap · 173s · title_mismatch；Angel Rhythm / Lumipa Beats、Lofi Hip-Hop Beats、Beats De Rap · 177s · title_mismatch；Bug Light / Lumipa Beats、Lofi Hip-Hop Beats、Beats De Rap · 203s · title_mismatch；Cherry Blossom Serenade / Lofi Hip-Hop Beats、Penny Sound、Beats De Rap · 102s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Bling Bling / LoFi Instrumental/Lofi Hip-Hop Beats/Beats De Rap · 129.052s · selected；Drill Beat Hip Hop (feat. Beats De Rap, Lofi Hip-Hop Beats & Chillhop Beats) / Instrumental Hip Hop Beats Gang HD/Beats De Rap/Lofi Hip-Hop Beats/ChillHop Beats · 180.93s · title_mismatch |  |
| QQ | invalid_response | Bling Bling / LoFi Instrumental/Lofi Hip-Hop Beats/Beats De Rap · 129s · selected；BLING BLING / Wildyak · 195s · duration_over_8s；BLING BLING / iKON · 219s · duration_over_8s；BLING BLING (KR Ver.) / iKON · 219s · title_mismatch；BLING BLING (iKON JAPAN DOME TOUR 2017 ADDITIONAL SHOWS) / iKON · 221s · title_mismatch |  |

**itunes:1475550222 · YouTube Music** · `no_candidates`

输入 · Platonic (feat. Beats De Rap) (Official Audio) / LoFi Instrumental, lo.fi chill & Base De Hip Hop / Magic Moments (Instrumental Rap) / 183.446s
清洗后 · Platonic / LoFi Instrumental, lo.fi chill & Base De Hip Hop, Beats De Rap / Magic Moments (Instrumental Rap) / 183.446s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | (FREE) lofi hip hop Base de rap Lofi (R&B Soul /Instrumental de Uso Libre/Hip Hop Chill Beat) / Faruk Beats · 145s · title_mismatch；About Last Night / Base De Hip Hop、LoFi Instrumental、lo.fi chill、Beats De Rap · 167s · title_mismatch；Amor Enterrado (Hip Hop Beats, Lofi Chill, Beats de Maestros, Instrumental Rap Hip Hop & Public Enemy Remix) / Base De Rap、Base de rap beats、Lofi Rap、Beaats de rap boom bap、Trap Beats、Rap 90、Hip Hop Beats、Lofi Chill、Beats de Maestros、Instrumental Rap Hip Hop、Public Enemy · 202s · title_mismatch；Base de Rap Chill Lofi Beat Hip Hop Beat Instrumental ''Away'' (Tarrodegalletas,CookinSoul&DjDerelictRemix) / Nymano、Cookie Jar、Cookin Soul、DJ Derelict、Esencias Beats、Tusken. · 130s · title_mismatch；Base de Rap Chill Lofi Beat Hip Hop Beat Instrumental ''Chill'' (PecasyPete,HIERBA,H.1&HarrisColeRemix) / Esencias Beats、Tusken.、Nymano、H E R B、H.1、Harris Cole、Freckle、Pete · 197s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | invalid_response | Platonic / LoFi Instrumental/lo.fi chill/Base De Hip Hop/Beats De Rap · 168s · selected |  |

**itunes:1475550223 · YouTube Music** · `no_candidates`

输入 · About Last Night (feat. Beats De Rap) (Official Audio) / LoFi Instrumental, lo.fi chill & Base De Hip Hop / Magic Moments (Instrumental Rap) / 182.093s
清洗后 · About Last Night / LoFi Instrumental, lo.fi chill & Base De Hip Hop, Beats De Rap / Magic Moments (Instrumental Rap) / 182.093s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | About Last Night / Base De Hip Hop、LoFi Instrumental、lo.fi chill、Beats De Rap · 167s · eligible；Amor Enterrado (Hip Hop Beats, Lofi Chill, Beats de Maestros, Instrumental Rap Hip Hop & Public Enemy Remix) / Base De Rap、Base de rap beats、Lofi Rap、Beaats de rap boom bap、Trap Beats、Rap 90、Hip Hop Beats、Lofi Chill、Beats de Maestros、Instrumental Rap Hip Hop、Public Enemy · 202s · title_mismatch；Dark Roads / Beats Zone、HIP-HOP LOFI、Lofi Sleep Chill & Study · 139s · title_mismatch；Horror movie / Beats Zone、HIP-HOP LOFI、Lofi Sleep Chill & Study · 163s · title_mismatch；Light at the end of the tunnel / Beats Zone、HIP-HOP LOFI、Lofi Sleep Chill & Study · 154s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | About Last Night.. / Yel · 184.032s · artist_mismatch；About Last Night / Tullio · 186.25s · artist_mismatch；About Last Night / Charlz/Maths Time Joy · 240s · duration_over_8s；About Last Night / Jake Bugg · 208.909s · duration_over_8s；About Last Night / MONSTA X · 153.261s · duration_over_8s |  |
| QQ | invalid_response | About Last Night / LoFi Instrumental/lo.fi chill/Base De Hip Hop/Beats De Rap · 167s · selected |  |

**itunes:1475550230 · YouTube Music** · `no_candidates`

输入 · Confession (feat. Beats De Rap) (Lyrics) / LoFi Instrumental, lo.fi chill & Base De Hip Hop - Topic /  / 265.298s
清洗后 · Confession / LoFi Instrumental, lo.fi chill & Base De Hip Hop, Beats De Rap /  / 265.298s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | (FREE) lofi hip hop Base de rap Lofi (R&B Soul /Instrumental de Uso Libre/Hip Hop Chill Beat) / Faruk Beats · 145s · title_mismatch；A Confession / Lume · 106s · title_mismatch；Ballroom Confessions Lofi (Kaguya-sama: Love Is War Inspired) / Keotus · 240s · title_mismatch；Base de Rap Chill Lofi Beat Hip Hop Beat Instrumental ''Happy'' / Nymano、Esencias Beats、Tusken. · 190s · title_mismatch；COLD CONFESSIONS / Coba Aftermath · 157s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Confession / LoFi Instrumental/lo.fi chill/Base De Hip Hop/Beats De Rap · 250.298s · selected |  |
| QQ | invalid_response | Confession / LoFi Instrumental/lo.fi chill/Base De Hip Hop/Beats De Rap · 250s · selected；Chillhop Confession / Yoru Playlist · 142s · title_mismatch；Late Confession / 1987 Vibes · 99s · title_mismatch；Midnight Confession lofi / Lofisphere · 194s · title_mismatch；Pencil's Quiet Confession / Chill Chamingo · 170s · title_mismatch |  |

**itunes:1517950433 · YouTube Music** · `instrumental_recording`

输入 · Lofi Instrumental (feat. Pista de Rap) (Official Audio) / Diodo / Lofi Old School (feat. Pista de Rap) / 118.027s
清洗后 · Lofi Instrumental / Diodo, Pista de Rap / Lofi Old School (feat. Pista de Rap) / 118.027s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Lofi Instrumental / D.I.O.D.O、Pista de Rap · 103s · eligible；Analog Soul Loop / 90s oldschool lofi、Lofi Instrumentals、MF Vader aka Darth Doom · 240s · title_mismatch；Back to 94 – Lofi Chill Beats with Boom Bap Feel / 90s oldschool lofi、Lofi Instrumentals、MF Vader aka Darth Doom · 214s · title_mismatch；Cassette Dreams – 90s Oldschool Lofi Hip Hop / 90s oldschool lofi、Lofi Instrumentals、MF Vader aka Darth Doom · 169s · title_mismatch；Crazy Bottles / LoFi Instrumental · 163s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Changes / Lofi Fruits Music/Chill Fruits Music · 121.836s · title_mismatch；Dripping Slowly / Lofi Instrumental Beats Kingz · 93.5s · title_mismatch；Free Town / Lofi Instrumental Beats Kingz · 111s · title_mismatch；I Swear / Lofi Instrumental Beats Kingz · 170s · title_mismatch；Late Night Smoking / Lofi Instrumental Beats Kingz · 143s · title_mismatch |  |
| QQ | invalid_response | Lofi Instrumental / D.I.O.D.O/Pista de Rap · 103s · selected；LoFi Instrumental / dylan m · 124s · artist_mismatch；LOFI 纯音乐 / q阳 · 180s · title_mismatch；Lo-fi BGM / Global Lo-fi Chill · 242s · title_mismatch；LoFi纯音乐 / 午夜学习 · 185s · title_mismatch |  |

**itunes:1545289588 · QQ Music** · `instrumental_recording`

输入 · Baby Grand / Deep Wave /  / 150.188s
清洗后 · Baby Grand / Deep Wave /  / 150.188s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Baby Grand / Deep Wave · 150s · eligible；All The King's Horses / Deep Wave · 236s · title_mismatch；Auralis / Deep Wave · 230s · title_mismatch；Baby Grand / All Stars · 221s · duration_over_8s；Baby Grand / Blaketheman1000 · 181s · duration_over_8s |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Baby Grand / Deep Wave · 150.187s · same_recording_duplicate；Calm Ocean Waves / sleep baby · 208.4s · title_mismatch；Ocean Waves / sleep baby · 213.6s · title_mismatch；Sleeping Waves / sleep baby · 218.076s · title_mismatch；Spa Waves / sleep baby · 214.659s · title_mismatch | instrumental_recording |
| QQ | invalid_response | Baby Grand / Deep Wave · 150s · same_recording_duplicate；All The King's Horses / Deep Wave · 236s · title_mismatch；Auralis / Deep Wave · 230s · title_mismatch；Baby Grand / Anna B Savage · 316s · duration_over_8s；Baby Grand / Bellhouse · 162s · duration_over_8s |  |

**itunes:1545289594 · Kugou Music** · `instrumental_recording`

输入 · Muted Vibrations / Deep Wave /  / 117.384s
清洗后 · Muted Vibrations / Deep Wave /  / 117.384s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Muted Vibrations / Deep Wave · 117s · eligible；All The King's Horses / Deep Wave · 236s · title_mismatch；Auralis / Deep Wave · 230s · title_mismatch；Black Noise Loop / Deep Waves · 140s · title_mismatch；Goodbye Yellow Brick Road / Deep Wave、Luke McMaster · 227s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Muted Vibrations / Deep Wave · 117.383s · same_recording_duplicate；Deep Dreamless Sleep Trance State Music⎪Ultra Delta Waves⎪10000 Hz⎪2675 Hz⎪528 Hz⎪432 Hz Vibration / LOKOS TV NOW MEDITATION MUSIC · 1800s · title_mismatch；Muted Vibrations / angelouscoffee · 252s · duration_over_8s；Muted Vibrations (Original Mix) / I.B.P. · 373.028s · title_mismatch | instrumental_recording |
| QQ | invalid_response | Muted Vibrations / Deep Wave · 117s · same_recording_duplicate；All The King's Horses / Deep Wave · 236s · title_mismatch；All The Kings Horses / Deep Wave · 236s · title_mismatch；All Through The Night / Deep Wave/Luke McMaster · 255s · title_mismatch；Another Day In Paradise / Deep Wave/Luke McMaster · 251s · title_mismatch |  |

**itunes:1545289926 · QQ Music** · `instrumental_recording`

输入 · Rhythm To The Ocean / Deep Wave /  / 139.889s
清洗后 · Rhythm To The Ocean / Deep Wave /  / 139.889s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Rhythm To The Ocean / Deep Wave · 139s · eligible；All The King's Horses / Deep Wave · 236s · title_mismatch；Auralis / Deep Wave · 230s · title_mismatch；Bennie And The Jets / Deep Wave、Arun Chaturvedi · 264s · title_mismatch；Black Noise Loop / Deep Waves · 140s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Rhythm To The Ocean / Deep Wave · 139.888s · same_recording_duplicate；ocean rhythms for sleep / Ocean Waves for Deep Sleep · 144.06s · title_mismatch；水音のリズムで自律神経を整える時間 / 睡眠音楽α波オルゴール · 135.168s · title_mismatch | instrumental_recording |
| QQ | invalid_response | Rhythm To The Ocean / Deep Wave · 139s · same_recording_duplicate；All I Want For Christmas Is You / Deep Wave/Janet Turner · 186s · title_mismatch；All The King's Horses / Deep Wave · 236s · title_mismatch；All The Kings Horses / Deep Wave · 236s · title_mismatch；All Through The Night / Deep Wave/Luke McMaster · 255s · title_mismatch |  |

### 守卫 · noise_asmr · guard_unresolved

**itunes:1331158863 · QQ Music** · `no_candidates`

输入 · White Noise Sleep / Relaxation Sleep Meditation /  / 900.000s
清洗后 · White Noise Sleep / Relaxation Sleep Meditation /  / 900.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | White Noise Sleep / Relaxation Sleep Meditation · 900s · eligible；Because I Love You / Relaxation Meditation Yoga Music、Soothing Mind Music、Relaxation Sleep Meditation · 209s · title_mismatch；Clear Night Sky / Sleep Sounds of Nature、Lullabies for Deep Meditation、Relaxation Sleep Meditation · 120s · title_mismatch；Curacao Vagabond / Relaxation Sleep Meditation、Sleep Songs 101、Chakra Balancing Sound Therapy · 120s · title_mismatch；Deep Delta Wave Frequency / Relaxation Sleep Meditation、Best Sleep Music Academy · 177s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 432 Hz / Deep Sleep Music Delta Binaural 432 Hz · 1260.04s · title_mismatch；Far the Days Come / Zen Meditation and Natural White Noise and New Age Deep Massage/Sleeping Music/All Night Sleeping Songs to Help You Relax/Asian Zen Spa Music Meditation · 305.918s · title_mismatch；White Noise Rain Showers (Loopable, No Fade) / Kundalini: Yoga, Meditation, Relaxation/Sleep Sounds of Nature/Rain Sounds & White Noise · 107.248s · title_mismatch；능선을 타고 불어오는 시원한 바람 (ASMR, 요가, 명상, 수면, 태교, 긴장완화) / 힐링 네이쳐 · 300s · title_mismatch；맑은 숲의 계곡을 상상하며 들을 수 있는 자연의 소리 / 힐링 네이쳐 · 330s · title_mismatch |  |
| QQ | invalid_response | White Noise Sleep / Relaxation Sleep Meditation · 900s · same_recording_duplicate；Beach in the Morning / Relaxation Music M.n.S./White Noise/Sleep Aid/Sounds/Relaxation/Meditation · 599s · title_mismatch；Binaural Theta 7.83 Hz / Relaxation Sleep Meditation · 120s · title_mismatch；Body Of Water / Binaural Beats Deep Sleep/White Noise/Sleep Meditation · 120s · title_mismatch；Calm / Relaxation Sleep Meditation/Spa/Zen Meditation and Natural White Noise and New Age Deep Massage · 101s · title_mismatch |  |

**itunes:1491324168 · QQ Music** · `no_candidates`

输入 · Brown Noise (Low End Bass Boost) / SleepTherapy /  / 504.570s
清洗后 · Brown Noise (Low End Bass Boost) / SleepTherapy /  / 504.570s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Brown Noise (Low End Bass Boost) / SleepTherapy · 504s · eligible；Crackling Wood / SleepTherapy · 114s · title_mismatch；Ember Sleep / SleepTherapy · 89s · title_mismatch；Fireplace at Midnight / SleepTherapy · 92s · title_mismatch；Gentle Fire Crackle / SleepTherapy · 126s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Brown Noise / Authentic White Noise · 86.047s · title_mismatch；Brown Noise / BrownNoise · 3600s · title_mismatch；Brown Noise / Deep Sleep Systems/SleepTherapy/Deep Sleep Brown Noise · 178.327s · title_mismatch；Brown Noise / SleepTherapy · 587.743s · title_mismatch；Brown Noise (2 Hours) / Sound Dreamer · 7204.05s · title_mismatch |  |
| QQ | invalid_response | Brown Noise(Low End Bass Boost) / SleepTherapy · 504s · selected；1111 Hz Angelic Healing / SleepTherapy · 213s · title_mismatch；Bridge Over Clouds / Relajacion Del Mar/Música para Niños/SleepTherapy · 144s · title_mismatch；Crackling Wood / SleepTherapy · 114s · title_mismatch；Delicate / SleepTherapy · 153s · title_mismatch |  |

**itunes:1521866679 · NetEase Cloud Music** · `instrumental_recording`

输入 · Pink Noise - Low Frequency Loop / Brainbox / Pink Noise Deep Sleep - EP / 121.000s
清洗后 · Pink Noise - Low Frequency Loop / Brainbox / Pink Noise Deep Sleep - EP / 121.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pink Noise - Low Frequency Loop / Brainbox · 121s · eligible；The Seasons Op. 37b: June - Barcarole / arkady sevidov · 320.317s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Pink Noise - Low Frequency Loop / Brainbox · 121s · selected | instrumental_recording |
| QQ | invalid_response | Pink Noise - Low Frequency Loop / Brainbox · 121s · selected |  |

**itunes:1561375430 · IINA** · `no_candidates`

输入 · 01. Rain Sounds by Lullify & Rain Sounds ASMR - Refreshing Canopy.flac /  /  / 140.400s
清洗后 · Refreshing Canopy / Rain Sounds by Lullify & Rain Sounds ASMR /  / 140.400s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Refreshing Canopy / Rain Sounds by Lullify · 140s · eligible；ASMR Rain / Rain Sounds by Lullify · 111s · title_mismatch；Asmr Rain Sounds No Music / Rain Sounds by Randee Beike、Rain Sounds、Nature Sounds · 90s · title_mismatch；Asmr Rain Sounds for Massage / Rain Sounds by Alan Naake、Rain Sounds、Nature Sounds · 86s · title_mismatch；Asmr Rain Sounds for Meditation / Rain Sounds by Johnny、Rain Sounds、Nature Sounds · 86s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Refreshing Canopy / Rain Sounds by Lullify/Rain Sounds ASMR · 140.4s · selected |  |
| QQ | invalid_response | Refreshing Canopy / Rain Sounds by Lullify · 140s · selected；A Cascade of Blessings / Rain Sounds by Lullify · 148s · title_mismatch；Afternoon Night / Rain Sounds by Lullify · 132s · title_mismatch；Atmospheric Science / Rain Sounds by Lullify · 101s · title_mismatch；Bright and Refreshing / Rain Sounds by Lullify · 149s · title_mismatch |  |

**itunes:1570169459 · Kugou Music** · `no_candidates`

输入 · Pink Noise - 963 Hz LPF (Loopable Version) / Noise Foundation /  / 173.500s
清洗后 · Pink Noise - 963 Hz LPF (Loopable Version) / Noise Foundation /  / 173.500s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pink Noise - 963 Hz LPF (Loopable Version) / Noise Foundation · 173s · eligible；Brown Noise - 963 Hz LPF (Loopable Version) / Noise Foundation · 184s · title_mismatch；Calming Rain in a Dark Alley (Loopable Version) / Noise Foundation · 194s · title_mismatch；Deep Drip Filtered Rain and Brown Noise (Loopable Version) / Noise Foundation · 181s · title_mismatch；Digital Rain and Pink Noise (Loopable Version) / Noise Foundation · 223s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Pink Noise - 963 Hz LPF (Loopable Version) / Noise Foundation · 173.499s · selected；Pink Noise - 174 Hz LPF (Loopable Version) / Noise Foundation · 185.867s · title_mismatch；Pink Noise - 285 Hz LPF (Loopable Version) / Noise Foundation · 188.752s · title_mismatch |  |
| QQ | invalid_response | Pink Noise - 963 Hz LPF (Loopable Version) / Noise Foundation · 173s · selected；Baby White Noise Series(Windscreen Wipers) (Loopable Version\|Heartbeat Version) / Baby Sweet Dream · 300s · title_mismatch；Baby White Noise Series: Pedal Away (Loopable Version) / Baby Sweet Dream · 300s · title_mismatch；Baby White Noise(Loopable) / Baby Sweet Dream · 300s · title_mismatch；Battle We Breath (Original Soundtrack) (Loopable Version) / Gabriel Lander · 73s · title_mismatch |  |

**itunes:1600097337 · Kugou Music** · `no_candidates`

输入 · Brown Noise - 417 Hz LPF (Loopable Version) / Noise Foundation /  / 175.998s
清洗后 · Brown Noise - 417 Hz LPF (Loopable Version) / Noise Foundation /  / 175.998s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Brown Noise - 417 Hz LPF (Loopable Version) / Noise Foundation · 176s · eligible；Attentive Brown Noise Flow / Concentration Help、Satisfying Brown Noise、Noise Foundation · 120s · title_mismatch；Brown Noise - 174 Hz LPF (Loopable Version) / Noise Foundation · 193s · title_mismatch；Brown Noise - 285 Hz LPF (Loopable Version) / Noise Foundation · 200s · title_mismatch；Brown Noise - 396 Hz LPF (Loopable Version) / Noise Foundation · 190s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Brown Noise - 417 Hz LPF (Loopable Version) / Noise Foundation · 175.998s · selected |  |
| QQ | invalid_response | Brown Noise - 417 Hz LPF (Loopable Version) / Noise Foundation · 175s · selected；Grey Noise - 417 Hz LPF (Loopable Version) / Noise Foundation · 163s · title_mismatch |  |

**itunes:1600097340 · QQ Music** · `no_candidates`

输入 · Brown Noise - 528 Hz LPF (Loopable Version) / Noise Foundation /  / 182.997s
清洗后 · Brown Noise - 528 Hz LPF (Loopable Version) / Noise Foundation /  / 182.997s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Brown Noise - 528 Hz LPF (Loopable Version) / Noise Foundation · 183s · eligible；Attentive Brown Noise Flow / Concentration Help、Satisfying Brown Noise、Noise Foundation · 120s · title_mismatch；Brown Noise - 174 Hz LPF (Loopable Version) / Noise Foundation · 193s · title_mismatch；Brown Noise - 285 Hz LPF (Loopable Version) / Noise Foundation · 200s · title_mismatch；Brown Noise - 396 Hz LPF (Loopable Version) / Noise Foundation · 190s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Brown Noise - 528 Hz LPF (Loopable Version) / Noise Foundation · 182.997s · selected |  |
| QQ | invalid_response | Brown Noise - 528 Hz LPF (Loopable Version) / Noise Foundation · 182s · selected；Babies Calm Down: Brown Noise / Calm a Crying Baby/White Noise · 63s · title_mismatch；Battle We Breath (Original Soundtrack) (Loopable Version) / Gabriel Lander · 73s · title_mismatch；Brown Noise / Meditation Music Experience/White Noise Sleep Sounds/Brown Noise · 178s · title_mismatch；Brown Noise (305 Hz) / Sleepy Noises · 180s · title_mismatch |  |

**itunes:1635724338 · NetEase Cloud Music** · `no_candidates`

输入 · Pink Noise (Sleep & Relaxation), Pt. 02 / Sleepy John / Pink Noise (Sleep & Relaxation) / 123.000s
清洗后 · Pink Noise (Sleep & Relaxation), Pt. 02 / Sleepy John / Pink Noise (Sleep & Relaxation) / 123.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pink Noise (Sleep & Relaxation) , Pt. 02 / Sleepy John · 123s · eligible；The Seasons Op. 37b: June - Barcarole / arkady sevidov · 320.317s · title_mismatch |  |
| LRCLIB | empty | Pink Noise (Sleep & Relaxation), Pt. 02 / Sleepy John · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | empty | Pink Noise (Sleep & Relaxation), Pt. 02 / Sleepy John · 123.036s · selected |  |
| QQ | invalid_response | Pink Noise (Sleep & Relaxation) , Pt. 02 / Sleepy John · 123s · selected |  |

**itunes:1635724341 · QQ Music** · `no_candidates`

输入 · Pink Noise (Sleep & Relaxation), Pt. 04 / Sleepy John /  / 123.000s
清洗后 · Pink Noise (Sleep & Relaxation), Pt. 04 / Sleepy John /  / 123.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pink Noise (Sleep & Relaxation) , Pt. 04 / Sleepy John · 123s · eligible；Brown Noise (Sleep & Relaxation) , Pt. 04 / Sleepy John · 121s · title_mismatch；Pink Noise (Sleep & Relaxation) , Pt. 01 / Sleepy John · 124s · title_mismatch；Pink Noise (Sleep & Relaxation) , Pt. 02 / Sleepy John · 123s · title_mismatch；Pink Noise (Sleep & Relaxation) , Pt. 03 / Sleepy John · 123s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Pink Noise (Sleep & Relaxation), Pt. 04 / Sleepy John · 123.036s · selected；Pink Noise (Sleep & Relaxation), Pt. 02 / Sleepy John · 123.036s · title_mismatch；Pink Noise (Sleep & Relaxation), Pt. 09 / Sleepy John · 121.068s · title_mismatch；Pink Noise (Sleep & Relaxation), Pt. 27 / Sleepy John · 126.04s · title_mismatch；Pink Noise (Sleep & Relaxation), Pt. 30 / Sleepy John · 123.036s · title_mismatch |  |
| QQ | invalid_response | Pink Noise (Sleep & Relaxation) , Pt. 04 / Sleepy John · 123s · same_recording_duplicate；Fireplace Sounds for Sleep, Pt. 03 / Sleepy John · 60s · title_mismatch；Fireplace Sounds for Sleep, Pt. 04 / Sleepy John · 60s · title_mismatch；Fireplace Sounds for Sleep, Pt. 05 / Sleepy John · 60s · title_mismatch；Fireplace Sounds for Sleep, Pt. 06 / Sleepy John · 60s · title_mismatch |  |

**itunes:1635724347 · QQ Music** · `no_candidates`

输入 · Pink Noise (Sleep & Relaxation), Pt. 08 / Sleepy John /  / 124.000s
清洗后 · Pink Noise (Sleep & Relaxation), Pt. 08 / Sleepy John /  / 124.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pink Noise (Sleep & Relaxation) , Pt. 08 / Sleepy John · 124s · eligible；Brown Noise (Sleep & Relaxation) , Pt. 08 / Sleepy John · 126s · title_mismatch；Pink Noise (Sleep & Relaxation) , Pt. 01 / Sleepy John · 124s · title_mismatch；Pink Noise (Sleep & Relaxation) , Pt. 02 / Sleepy John · 123s · title_mismatch；Pink Noise (Sleep & Relaxation) , Pt. 03 / Sleepy John · 123s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Pink Noise (Sleep & Relaxation), Pt. 08 / Sleepy John · 124.029s · selected；Pink Noise (Sleep & Relaxation), Pt. 02 / Sleepy John · 123.036s · title_mismatch；Pink Noise (Sleep & Relaxation), Pt. 09 / Sleepy John · 121.068s · title_mismatch；Pink Noise (Sleep & Relaxation), Pt. 27 / Sleepy John · 126.04s · title_mismatch；Pink Noise (Sleep & Relaxation), Pt. 30 / Sleepy John · 123.036s · title_mismatch |  |
| QQ | invalid_response | Pink Noise (Sleep & Relaxation) , Pt. 08 / Sleepy John · 124s · same_recording_duplicate；Fireplace Sounds for Sleep, Pt. 03 / Sleepy John · 60s · title_mismatch；Fireplace Sounds for Sleep, Pt. 04 / Sleepy John · 60s · title_mismatch；Fireplace Sounds for Sleep, Pt. 05 / Sleepy John · 60s · title_mismatch；Fireplace Sounds for Sleep, Pt. 06 / Sleepy John · 60s · title_mismatch |  |

### 守卫 · podcast · guard_unresolved

**itunes:1000796559347 · QQ Music** · `no_candidates`

输入 · Supercore inflation, Bumble valuation and Pooh's repatriation / The Indicator from Planet Money /  / 553.000s
清洗后 · Supercore inflation, Bumble valuation and Pooh's repatriation / The Indicator from Planet Money /  / 553.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | REPATRIATION (feat. Rainbow Stars & EZO) / i_am_CAndre/Rainbow Stars/EZO · 286s · title_mismatch；Repatriation / Audley Rollens · 181s · title_mismatch；Repatriation / Burning Spear · 221s · title_mismatch；Repatriation / Cocoa Tea · 254s · title_mismatch；Repatriation / Dennis Brown · 191s · title_mismatch |  |

**itunes:1000796729820 · Kugou Music** · `no_candidates`

输入 · Why Oracle's debt load could be your problem / The Indicator from Planet Money /  / 524.000s
清洗后 · Why Oracle's debt load could be your problem / The Indicator from Planet Money /  / 524.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1000797339248 · QQ Music** · `no_candidates`

输入 · The case for sharing your salary / The Indicator from Planet Money /  / 562.000s
清洗后 · The case for sharing your salary / The Indicator from Planet Money /  / 562.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | A song for Peace II(The case for War, but Peace prevails in the end) / Life Trip · 279s · title_mismatch；Chapter 1 - the Crisis, and the Case for People Helping People / Alexander Hyogor · 455s · title_mismatch；God's Pockets(the Case For Religion) / dariustx · 433s · title_mismatch；I Got Your Number / Weku Did That · 200s · title_mismatch；I Hear Your Voice / Jesse DeNatale · 337s · title_mismatch |  |

**itunes:1000797671628 · NetEase Cloud Music** · `no_candidates`

输入 · CoreWeave woes, Pokémon foes, and maple syrup lows / The Indicator from Planet Money / The Indicator from Planet Money / 546.000s
清洗后 · CoreWeave woes, Pokémon foes, and maple syrup lows / The Indicator from Planet Money / The Indicator from Planet Money / 546.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1000797846337 · QQ Music** · `no_candidates`

输入 · How bots are overtaking humans on the internet / The Indicator from Planet Money /  / 568.000s
清洗后 · How bots are overtaking humans on the internet / The Indicator from Planet Money /  / 568.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1000798249821 · QQ Music** · `no_candidates`

输入 · Why Meta is giving you Muse for free / The Indicator from Planet Money /  / 606.000s
清洗后 · Why Meta is giving you Muse for free / The Indicator from Planet Money /  / 606.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | 3NG / 横山克 · 139s · title_mismatch；A+Pull / 横山克 · 144s · title_mismatch；Aria / AiNA THE END · 218s · title_mismatch；Choir of Candles / 横山克 · 193s · title_mismatch；Cloudy Chime / 横山克 · 148s · title_mismatch |  |

**itunes:1000798598065 · QQ Music** · `no_candidates`

输入 · Can Montana end Citizens United? / The Indicator from Planet Money /  / 516.000s
清洗后 · Can Montana end Citizens United? / The Indicator from Planet Money /  / 516.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | Caustic Solution / Stefo · 526s · title_mismatch；Hazardous Substances / Stefo · 376s · title_mismatch；Hazardous Substances (Jin Du Jun Remix) / Stefo · 529s · title_mismatch；Razorblade / Stefo · 462s · title_mismatch；The Indicator / Dany Branzins · 222s · title_mismatch |  |

**itunes:1000798759460 · NetEase Cloud Music** · `no_candidates`

输入 · How crypto world made inroads in Pakistan / The Indicator from Planet Money / The Indicator from Planet Money / 537.000s
清洗后 · How crypto world made inroads in Pakistan / The Indicator from Planet Money / The Indicator from Planet Money / 537.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1000798794832 · NetEase Cloud Music** · `no_candidates`

输入 · Corporate tax cheats, recession deal eats and costly Halloween treats! / The Indicator from Planet Money / The Indicator from Planet Money / 563.000s
清洗后 · Corporate tax cheats, recession deal eats and costly Halloween treats! / The Indicator from Planet Money / The Indicator from Planet Money / 563.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1000799590718 · QQ Music** · `no_candidates`

输入 · Election Day, Trump's Closing Message, Iran War And The Midterms / Up First from NPR /  / 775.000s
清洗后 · Election Day, Trump's Closing Message, Iran War And The Midterms / Up First from NPR /  / 775.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

### 守卫 · score · guard_unresolved

**itunes:1434825527 · QQ Music** · `instrumental_recording`

输入 · bachata / 坂本龍一 /  / 494.062s
清洗后 · bachata / 坂本龍一 /  / 494.062s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | bachata / 坂本龍一 · 494s · eligible；Aqua / 坂本龍一 · 281s · title_mismatch；BACHATA / Los Dele · 126s · duration_over_8s；Jesus Es La Razón De Nuestra Navidad / S.T.O.P Worship · 229s · title_mismatch；Lo Que Aprendió Mi Piel / Jorge Ramos · 249s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | bachata / 坂本龍一 · 494.062s · same_recording_duplicate；Ieta / 坂本龍一 · 199.784s · title_mismatch；Merry Christmas Mr. Lawrence / 坂本龍一 · 276.619s · title_mismatch；Merry Christmas Mr. Lawrence / 坂本龍一 · 288.655s · title_mismatch；Merry Christmas Mr. Lawrence / 坂本龍一/Jaques Morelenbaum/Judy Kang · 335.106s · title_mismatch | instrumental_recording |
| QQ | invalid_response | bachata / 坂本龙一 · 494s · selected；bachata / 坂本龙一 · 494.062s · selected |  |

**itunes:1464507425 · Kugou Music** · `no_candidates`

输入 · The Door / ヒドゥル・グドナドッティル /  / 163.158s
清洗后 · The Door / ヒドゥル・グドナドッティル /  / 163.158s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ce Serait Dommage / Dalida · 157s · title_mismatch；Do Re Mi / Julie Andrews · 333s · title_mismatch；Honey, There’s the Door / Haley Reinhart · 222s · title_mismatch；Leave The Door Open / Bruno Mars、Anderson .Paak、Silk Sonic · 240s · title_mismatch；Leave The Door Open / Bruno Mars、Anderson .Paak、Silk Sonic · 242s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | The Door / Hildur Guðnadóttir · 163s · artist_mismatch |  |
| NetEase | invalid_response |  |  |
| QQ | empty | The Door / Teddy Swims · 163.158s · artist_mismatch；The Door / Teddy Swims/Freak Freely · 163.158s · artist_mismatch；The Door / Victor Lou/Dual Channels · 163.158s · artist_mismatch；Riders On The Storm / The Doors · 163.158s · title_mismatch |  |

**itunes:1464507440 · QQ Music** · `no_candidates`

输入 · Clean Up / ヒドゥル・グドナドッティル /  / 101.234s
清洗后 · Clean Up / ヒドゥル・グドナドッティル /  / 101.234s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Clean Up / BRCST · 103s · artist_mismatch；CLEAN UP / 儿童歌曲 · 109s · artist_mismatch；BABYLON WAY / 机器人笔记动画 · 224s · title_mismatch；CLEAN UP / lsdvas、Kornababy · 132s · duration_over_8s；CLEAN UP (Explicit) / vlorich · 115s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | Clean Up / The Kiboomers · 101.234s · artist_mismatch；Clean Up / 小白兔合唱团 · 101.234s · artist_mismatch；Clean Up! / Super Simple Songs · 101.234s · artist_mismatch；Clean Up 大扫除 / 贝乐虎儿歌 · 101.234s · title_mismatch |  |

**itunes:1692872804 · Kugou Music** · `no_candidates`

输入 · Deep Sea Pastures (Ponyo on the Cliff by the Sea) / Joe Hisaishi & Nicolas Horvath /  / 274.226s
清洗后 · Deep Sea Pastures (Ponyo on the Cliff by the Sea) / Joe Hisaishi & Nicolas Horvath /  / 274.226s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Deep Sea Pastures / Joe Hisaishi、Nicolas Horvath · 274s · title_mismatch |  |
| LRCLIB | empty | Deep Sea Pastures (Ponyo on the Cliff by the Sea) / Joe Hisaishi & Nicolas Horvath · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | empty | Deep Sea Pastures (Ponyo on the Cliff by the Sea) / Nicolas Horvath · 274.226s · artist_mismatch；Deep Sea Pastures / nightwalker · 77.886s · title_mismatch；Deep Sea Pastures / 久石譲/Royal Philharmonic Orchestra · 84.946s · title_mismatch；Deep Sea Pastures 「深海牧場」 / Nintenbros · 200.25s · title_mismatch；deep sea pastures (ponyo lofi) / frog coat records · 214.936s · title_mismatch |  |
| QQ | invalid_response | Deep Sea Pastures (Ponyo on the Cliff by the Sea) / Joe Hisaishi/Nicolas Horvath · 274s · selected |  |

### 未归因证据 · passed_matcher_no_timeline

**itunes:1009273525 · Kugou Music** · `no_candidates`

输入 · 威風堂々 (feat. 巡音ルカ & 初音ミク & GUMI & IA & 鏡音リン) / 梅とら /  / 201.231s
清洗后 · 威風堂々 (feat. 巡音ルカ & 初音ミク & GUMI & IA & 鏡音リン) / 梅とら /  / 201.231s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 威風堂々 feat.luz / luz、梅とら · 201.639s · eligible；威風堂々 feat.luz / 梅とら、luz · 201.639s · eligible；威風堂々 feat.luz (カバー) / luz、梅とら · 201.787s · eligible；威風堂々 feat.luz (カバー) / 梅とら、luz · 201s · eligible；威風堂々 / 緒方恵美、梅とら · 197s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 威風堂々 / 梅とら/巡音ルカ/初音ミク/GUMI/IA/鏡音リン · 200.437s · ambiguous_gap；威風堂々 / 梅とら/巡音ルカ/初音ミク/GUMI/IA/鏡音リン/MAYU · 201.693s · ambiguous_gap；威風堂々 / 青柳冬弥 · 198.106s · artist_mismatch；一騎当千 / 梅とら · 205.588s · title_mismatch；威風堂々 / Fantasista SQUAD/KAITO/東雲彰人/青柳冬弥/天馬司/神代類 · 149.544s · duration_over_8s |  |
| QQ | empty | 威風堂々 / 梅とら/luz · 201s · ambiguous_gap；威風堂々 / 梅とら/luz · 201.231s · ambiguous_gap；威風堂々 / 梅とら/小野贤章 · 201.231s · ambiguous_gap；威風堂々 / 梅とら/小野贤章 · 203s · ambiguous_gap；威風堂々 / 不是诺言 · 200s · artist_mismatch |  |

**itunes:1011667965 · Kugou Music** · `no_candidates`

输入 · Beraya Di Teratak / Ernie Zakri, Tasha Manshahar, Syed Shamim, Sissy Imann, Ippo Hafiz & Nastia /  / 245.090s
清洗后 · Beraya Di Teratak / Ernie Zakri, Tasha Manshahar, Syed Shamim, Sissy Imann, Ippo Hafiz & Nastia /  / 245.090s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Beraya Di Teratak / Ernie Zakri、Tasha Manshahar、Syed Shamim、Ippo Hafiz、Sissy Imann、Nastia · 242s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Beraya Di Teratak / Ernie Zakri/Tasha Manshahar/Syed Shamim/Ippo Hafiz/Sissy Imann/Nastia · 242.207s · selected |  |
| QQ | empty |  |  |

**itunes:1013767796 · VLC** · `no_candidates`

输入 · 03 - 天ノ弱 feat.GUMI.m4a / 164 /  / 187.900s
清洗后 · 天ノ弱 / 164 /  / 187.900s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 天ノ弱 / 164、GUMI · 187s · eligible；天ノ弱 / GUMI、164、森永真由美 · 186s · eligible；天ノ弱 / いかさん、164 · 187s · eligible；天ノ弱 / 164 · 185s · eligible；天ノ弱 / 164、そらる · 185s · eligible |  |
| LRCLIB | empty | 天ノ弱 / 164 · 186s · eligible；天ノ弱 / 164 · 186.5s · eligible；天ノ弱 / 164 · 187s · eligible；天ノ弱 / 164 · 188s · eligible；天ノ弱 / 164 · 188.029s · eligible |  |
| LRCMux | empty | 天ノ弱(カバー) feat. Mayumi Morinaga / 164 · 187s · title_mismatch |  |
| NetEase | empty | 天ノ弱 / 164/GUMI · 186.5s · ambiguous_gap；天ノ弱 / 164/GUMI · 187.663s · ambiguous_gap；天ノ弱 / 164/GUMI · 187.9s · ambiguous_gap；天ノ弱 / 164/GUMI · 187.986s · ambiguous_gap；天ノ弱 / 164/GUMI · 188.3s · ambiguous_gap |  |
| QQ | empty | 天ノ弱 / 164/GUMI · 187.9s · selected；天ノ弱 / Akie秋绘 · 187.9s · artist_mismatch；天ノ弱 / こはならむ · 187.9s · artist_mismatch；天ノ弱 / 鹿乃 · 187.9s · artist_mismatch；天ノ弱 (天之弱) / 164/GUMI · 187s · title_mismatch |  |

**itunes:1020072910 · VLC** · `no_candidates`

输入 · 03 - Soar -overdrive- feat.F9 with prkr(カバー).m4a / minato(流星P) /  / 215.000s
清洗后 · Soar -overdrive- feat.F9 with prkr(カバー) / minato /  / 215.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Soar -overdrive- / F9、prkr · 215s · artist_mismatch；Connecting / そらる、Reol、kradness、りぶ、森晴義、弟の姉、ろん、Minato、KK、しゃけみー · 297s · title_mismatch；Connecting / そらる、kradness、りぶ、弟の姉、ろん、Minato、しゃけみー、森晴義、REOL、日本群星 · 300s · title_mismatch；Eternal First Love / Minato · 205s · title_mismatch；I am having LOVE you / Minato · 222s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Soar -overdrive- / prkr/minato · 215.063s · selected；Soar -overdrive- / 湊貴大/F9 · 218.07s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1020098191 · IINA** · `no_candidates`

输入 · 01. 蝶々P - え?あぁ、そう。 feat.初音ミク.flac /  /  / 198.000s
清洗后 · え?あぁ、そう。 feat.初音ミク / 蝶々P /  / 198.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | え?あぁ、そう. / 蝶々P · 197s · eligible；え?あぁ、そう. / 初音ミク、蝶々P · 196s · eligible；え?あぁ、そう. / 初音ミク、蝶々P · 197s · eligible；え?あぁ、そう. / 蝶々P、けったろ · 196s · eligible；え？あぁ、そう。 / 蝶々P、新社会人 · 199s · eligible |  |
| LRCLIB | empty | え?あぁ、そう。 (Feat. 初音ミク) / 蝶々P · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | empty | え?あぁ、そう. / 一之瀬ユウ/初音ミク · 197.226s · artist_mismatch；え?あぁ、そう. / 一之瀬ユウ/初音ミク · 205.973s · artist_mismatch；「name」 (feat. 初音ミク & IA) / vai5000/初音ミク/IA · 168.965s · title_mismatch；あいまみれ (feat. 初音ミク) / ikke/初音ミク · 170.456s · title_mismatch；みえないひかり (feat. 初音ミク) / クリームソーダP/初音ミク · 68.275s · title_mismatch |  |
| QQ | empty | えねみぃ (feat. 初音ミク & 重音テト) / ピノキオピー/初音未来/重音テト · 198s · title_mismatch；えんじぇる (feat. 初音ミク & 可不) / 初音未来/可不 · 198s · title_mismatch |  |

**itunes:1020098193 · YouTube Music** · `no_candidates`

输入 · メランコリック feat.鏡音リン【動態歌詞】 / Junky - Topic /  / 235.699s
清洗后 · メランコリック feat.鏡音リン / Junky /  / 235.699s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | メランコリック / logical emotion、Junky · 229s · eligible；メランコリック / Junky · 217s · eligible；メランコリック / Junky · 219s · eligible；メランコリック / Junky、鏡音リン · 217s · eligible；メランコリック / Junky、鏡音リン · 219s · eligible |  |
| LRCLIB | empty | メランコリック feat. 鏡音リン / Junky · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | empty | メランコリック / Junky · 219s · ambiguous_gap；メランコリック / Junky/鏡音リン · 217.88s · ambiguous_gap；メランコリック / 鏡音リン/Junky · 217.88s · ambiguous_gap；Happy Halloween / Junky/柊優花/鎖那 · 244.323s · title_mismatch；Happy Halloween / Junky/鏡音リン · 246.03s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1077263545 · YouTube Music** · `no_candidates`

输入 · アクア (CV: 雨宮天)、めぐみん (CV: 高橋李依)、ダクネス (CV: 茅野愛衣) - ちいさな冒険者 (Official Video) / アクア (CV: 雨宮天)、めぐみん (CV: 高橋李依)、ダクネス (CV: 茅野愛衣) /  / 213.880s
清洗后 · ちいさな冒険者 / アクア (CV: 雨宮天)、めぐみん (CV: 高橋李依)、ダクネス /  / 213.880s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ちいさな冒険者 / Harasu · 198s · artist_mismatch；ちいさな冒険者 / LONELYONE · 196s · artist_mismatch；ちいさな冒険者 / ハンバート ハンバート · 203s · artist_mismatch；ちいさな冒険者 / 小喇叭 · 196s · artist_mismatch；ちいさな冒険者 / 雨宮天、高橋李依、茅野愛衣 · 198s · artist_mismatch |  |
| LRCLIB | empty | ちいさな冒険者 / アクア (CV: 雨宮天)、めぐみん (CV: 高橋李依)、ダクネス (CV: 茅野愛衣) · 198s · eligible；ちいさな冒険者 / アクア (CV: 雨宮天)、めぐみん (CV: 高橋李依)、ダクネス (CV: 茅野愛衣) · 199s · eligible；ちいさな冒険者 / アクア(CV:雨宮天)、めぐみん(CV:高橋李依)、ダクネス(CV:茅野愛衣) · 196s · artist_mismatch；ちいさな冒険者 / アクア(CV:雨宮天)、めぐみん(CV:高橋李依)、ダクネス(CV:茅野愛衣) · 198.998s · artist_mismatch；ちいさな冒険者 / アクア(CV:雨宮天)、めぐみん(CV:高橋李依)、ダクネス(CV:茅野愛衣) · 199s · artist_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | ちいさな冒険者 / 雨宮天/高橋李依/茅野愛衣 · 198.998s · artist_mismatch；ちいさな冒険者 / 雨宮天/高橋李依/茅野愛衣 · 199s · artist_mismatch；この素晴らしい走馬燈に祝福を! -ドラマ Vol.2 / 福島潤/高橋李依/茅野愛衣/雨宮天/中島ヨシキ/稲田徹 · 1166.31s · title_mismatch；ちいさな冒険者 (Off Vocal Version) / 雨宮天/高橋李依/茅野愛衣 · 198.396s · title_mismatch；ちいさな冒険者 (TV-size) / 雨宮天/高橋李依/茅野愛衣 · 95.96s · title_mismatch |  |
| QQ | empty | ちいさな冒険者 / Humbert Humbert · 213.88s · artist_mismatch；ちいさな冒険者 / 雨宮天 · 213.88s · artist_mismatch；ちいさな冒険者 / 雨宮天/高橋李依/茅野愛衣 · 213.88s · artist_mismatch；ちいさな冒険者 / 高橋李依 · 213.88s · artist_mismatch |  |

**itunes:1083577737 · YouTube Music** · `no_candidates`

输入 · MALIQ & D'Essentials - The One [4K] / MALIQ & D'Essentials /  / 297.333s
清洗后 · The One / MALIQ & D'Essentials /  / 297.333s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | The One / Maliq、D'Essentials · 309s · eligible；The One / maliq & d'essentials · 282s · eligible；The One (Recorded Live In London) / MALIQ & D'Essentials · 241s · version_mismatch；The One (feat. Kara Chenoa) / MALIQ & D'Essentials、Jevin Julian、Jinan Laetitia、Kara Chenoa · 226s · duration_over_8s；云村的烟花 / 邱有句、邹牧虞 · 244s · title_mismatch |  |
| LRCLIB | empty | The One / Maliq & D'Essentials · 290s · eligible；The One / Maliq & d'Essentials · 282s · eligible；The One (Live) / Maliq & d'Essentials · 245s · version_mismatch |  |
| LRCMux | empty | The One / Malik · 237s · duration_over_8s |  |
| NetEase | empty | The One / Maliq & d'Essentials · 282.333s · selected；Theone / Lambchop · 293s · artist_mismatch；THEONE / duffy · 147.514s · duration_over_8s；The One (Live) / Maliq & d'Essentials · 244.829s · version_mismatch；The One (feat. Kara Chenoa) / Maliq & d'Essentials/Jevin Julian/Jinan Laetitia/Kara Chenoa · 226.921s · duration_over_8s |  |
| QQ | empty | The One / MALIQ & D'Essentials · 282s · ambiguous_gap；The One / Maliq/D'Essentials · 309s · ambiguous_gap；The One / M4S · 297.333s · artist_mismatch；The One / Matt Cab · 297.333s · artist_mismatch；Terdiam / MALIQ & D'Essentials · 238s · title_mismatch |  |

**itunes:1112093259 · YouTube Music** · `no_candidates`

输入 · 你,好不好?(TVBS連續劇【遺憾拼圖】片尾曲) (Official Audio) / 周興哲 / 你,好不好?(TVBS連續劇【遺憾拼圖】片尾曲) [TVBS連續劇【遺憾拼圖】片尾曲] - Single / 302.373s
清洗后 · 你,好不好?(TVBS連續劇【遺憾拼圖】片尾曲) / 周興哲 / 你,好不好?(TVBS連續劇【遺憾拼圖】片尾曲) [TVBS連續劇【遺憾拼圖】片尾曲] - Single / 302.373s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 你,好不好? (Live) / Eric周兴哲 · 250s · title_mismatch；你,好不好? (Live) / Eric周兴哲 · 263s · title_mismatch；你,好不好? (Live) / Eric周兴哲 · 57s · title_mismatch；你,好不好? (Live) / Eric周兴哲 · 77s · title_mismatch；你,好不好? (铃声) / Eric周兴哲 · 51s · title_mismatch |  |
| LRCLIB | empty | 你，好不好？ (TVBS連續劇【遺憾拼圖】片尾曲) / 周興哲 · 289s · eligible；你，好不好？ - TVBS連續劇【遺憾拼圖】片尾曲 / 周興哲 · 287s · eligible；你，好不好？ (TVBS連續劇【遺憾拼圖】片尾曲) / Eric 周興哲 · 288s · artist_mismatch；你，好不好？ (TVBS連續劇【遺憾拼圖】片尾曲) / Eric 周興哲 · 140s · duration_over_8s；你，好不好？ (TVBS連續劇【遺憾拼圖】片尾曲) / Eric 周興哲 · 200s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | empty | 你，好不好？ / 周兴哲 · 287.306s · title_mismatch；你，好不好？ / 周兴哲 · 287.373s · title_mismatch |  |
| QQ | empty | 你,好不好(拥抱再多一次就好) / Yan堂前燕 · 165s · title_mismatch；你好不好 / 张惠妹 · 232s · title_mismatch；你好不好 (Live) / Eric周兴哲 · 317s · title_mismatch；你好不好（天知道我快要受不了） / 任佳欣 · 249s · title_mismatch；你，好不好 / 渡 · 209s · title_mismatch |  |

**itunes:1147297755 · YouTube Music** · `no_candidates`

输入 · Eu Sei de Cor (Ao Vivo Acústico) (Lyrics) / Marília Mendonça - Topic /  / 189.663s
清洗后 · Eu Sei de Cor (Ao Vivo Acústico) / Marília Mendonça /  / 189.663s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Eu Sei de Cor (Ao Vivo\|Acústico) / Marília Mendonça · 174s · eligible；4 e 15 / Marília Mendonça · 179s · title_mismatch；A Voz do Coração / Marília Mendonça · 168s · title_mismatch；Cuida Bem Dela / Marília Mendonça · 201s · title_mismatch；Deixa Ela Saber / Marília Mendonça · 203s · title_mismatch |  |
| LRCLIB | empty | Eu Sei de Cor (Ao Vivo \| Acústico) / Marília Mendonça · 174s · eligible；Eu Sei de Cor - Ao Vivo \| Acústico / Marília Mendonça · 169s · eligible；Eu Sei de Cor - Ao Vivo \| Acústico / Marília Mendonça · 173s · eligible；Eu Sei de Cor - Ao Vivo \| Acústico / Marília Mendonça · 174s · eligible；Eu Sei de Cor - Ao Vivo \| Acústico / Marília Mendonça · 175s · eligible |  |
| LRCMux | empty | Eu Sei de Cor (Ao Vivo) / Marília Mendonça · 189s · title_mismatch |  |
| NetEase | empty | Eu Sei de Cor / Marília Mendonça · 174.663s · title_mismatch；Eu Sei de Cor (Ao Vivo) / João Lucas & Matheus · 169.984s · title_mismatch；Eu Sei de Cor (Ao Vivo) / Marília Mendonça · 182.453s · title_mismatch；Eu Sei de Cor (Ao Vivo) / Marília Mendonça · 189.069s · title_mismatch |  |
| QQ | empty |  |  |

### 未归因证据 · search_candidates_no_pass

**itunes:1003677430 · NetEase Cloud Music** · `no_candidates`

输入 · Together (『ポケットモンスター ダイヤモンド&パール』第2〜78話OP) / ユミコ / 熱烈!アニソン魂 THE BEST カバー楽曲集 TVアニメシリーズ「ポケモンシリーズ」 vol.1 / 236.442s
清洗后 · Together (『ポケットモンスター ダイヤモンド&パール』第2〜78話OP) / ユミコ / 熱烈!アニソン魂 THE BEST カバー楽曲集 TVアニメシリーズ「ポケモンシリーズ」 vol.1 / 236.442s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Together / 秋吉文江 (あきよし ふみえ) · 238s · artist_mismatch；Together / 秋吉文江 (あきよし ふみえ) · 239s · artist_mismatch；Together / 王铮亮 · 229s · artist_mismatch；Girls / Marcus & Martinus、Madcon · 208s · title_mismatch；Heartbeat / Marcus & Martinus · 165s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Together / Kaustubh Patil · 234.58s · artist_mismatch；Alone Together / Giganticide · 316.48s · title_mismatch；Lying Together / Rageology · 270.942s · title_mismatch；Together / Aliendoc · 207.92s · duration_over_8s；Together / Critical Mind · 131.926s · duration_over_8s |  |
| QQ | empty | Together（『ポケットモンスター ダイヤモンド&パール』第2～78話OP） / YUMIKO · 236s · artist_mismatch；Together / 秋吉文江 · 239s · artist_mismatch；Together / 王铮亮 · 229s · artist_mismatch；Children Of The Dark / Mono Inc. · 302s · title_mismatch；Fallin' Out / Keyshia Cole · 267s · title_mismatch |  |

**itunes:1018699809 · Kugou Music** · `no_candidates`

输入 · いーあるふぁんくらぶ feat.GUMI・鏡音リン / ミキト(みきとP) /  / 235.700s
清洗后 · いーあるふぁんくらぶ feat.GUMI・鏡音リン / ミキト(みきとP) /  / 235.700s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | いーあるふぁんくらぶ / みきとP · 238s · artist_mismatch；39みゅーじっく! / みきとP · 265s · title_mismatch；39みゅーじっく! / みきとP、初音ミク · 265s · title_mismatch；Peaky Peaky / 初音ミク、鏡音リン、みきとP · 185s · title_mismatch；Tears River (bonus track) / みきとP、初音ミク · 277s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Copycat / CircusP/GUMI · 284.662s · title_mismatch；ECHO / GUMI/CircusP/Crusher-P · 227.9s · title_mismatch；Gears of Love / Giga/レタスP/GUMI · 259.186s · title_mismatch；LUVORATORRRRRY! / GUMI/鏡音リン/Giga/Reol · 207s · title_mismatch；Machine Gun / GUMI/KIRA · 224.836s · title_mismatch |  |
| QQ | empty | いーあるふぁんくらぶ / ちぃむdmp☆ · 236s · artist_mismatch；いーあるふぁんくらぶ (一二粉丝俱乐部) / GUMI/镜音铃 · 237s · artist_mismatch；いーあるふぁんくらぶ (一二粉丝俱乐部) / MikitoP/GUMI/镜音铃 · 237s · artist_mismatch；いーあるふぁんくらぶ (一二粉丝俱乐部) / ワンダーランズ×ショウタイム · 237s · artist_mismatch；いーあるふぁんくらぶ / Hello Happy World! · 238s · artist_mismatch |  |

**itunes:1018699810 · NetEase Cloud Music** · `no_candidates`

输入 · Twilight ∞ nighT feat.初音ミク、鏡音リン・レン、巡音ルカ、KAITO、MEIKO、GUMI、神威がくぽ / ひとしずくP × やま△ / EXIT TUNES PRESENTS Vocalosensation feat.初音ミク / 223.700s
清洗后 · Twilight ∞ nighT feat.初音ミク、鏡音リン・レン、巡音ルカ、KAITO、MEIKO、GUMI、神威がくぽ / ひとしずくP × やま△ / EXIT TUNES PRESENTS Vocalosensation feat.初音ミク / 223.700s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Twilight ∞ nighT / ひとしずくP、初音ミク、鏡音リン・レン、日本群星 · 225s · artist_mismatch；Pinky Blue / めろくる、巡音ルカ、KAITO · 182s · title_mismatch；シークレットサマー / Picco、Reno、purini、Mi7s3、初音ミク、鏡音リン、巡音ルカ、MEIKO · 147s · title_mismatch；千本桜 / 初音ミク、镜音リン・レン、巡音ルカ、KAITO、Haigo Meiko · 245s · title_mismatch；神のまにまに / 初音ミク、GUMI、鏡音リン · 256s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Twilight ∞ nighT / 01/凌汐不是凌汐/Hina子/章鱼丸子/梅雨/小雪/懿冉Kyoki/Modoo · 224.916s · artist_mismatch；Twilight ∞ nighT / ひとしずく×やま△/初音ミク/鏡音リン/鏡音レン/巡音ルカ/MEIKO/KAITO/神威がくぽ/GUMI · 224.661s · artist_mismatch；Twilight ∞ nighT / ひとしずく×やま△/初音ミク/鏡音リン・レン/巡音ルカ/KAITO/MEIKO/GUMI/神威がくぽ · 225.694s · artist_mismatch；Twilight∞nighT / 松下/柿チョコ/しゃむおん/nero/ゆう十/ぐるたみん/おさむらいさん/eclair/リシェ/mao/mallor/おむ · 225.5s · artist_mismatch；Twilight ∞ nighT / Hitoshizuku/Yama/鏡音リン/鏡音レン · 226.246s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1019179105 · NetEase Cloud Music** · `no_candidates`

输入 · 悪ノ娘 (feat. 鏡音リン & 鏡音レン) / mothy_悪ノP feat.鏡音リン、鏡音レン / 悪ノ王国~Evils Kingdom~ (feat. 鏡音リン & 鏡音レン) / 276.000s
清洗后 · 悪ノ娘 (feat. 鏡音リン & 鏡音レン) / mothy_悪ノP feat.鏡音リン、鏡音レン / 悪ノ王国~Evils Kingdom~ (feat. 鏡音リン & 鏡音レン) / 276.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 悪ノ娘 / mothy、鏡音リン · 275s · artist_mismatch；悪ノ娘 / mothy、鏡音リン · 276s · artist_mismatch；悪ノ娘 / 鏡音リン、mothy · 275s · artist_mismatch；悪ノ娘 / 鏡音リン、mothy · 277s · artist_mismatch；悪ノ娘 / 鏡音リン、mothy · 278s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fallin' Down / 鏡音レン · 243.2s · title_mismatch；【鏡音レン/Kagamine Len】ロミオとシンデレラ (Romeo and Cinderella)【VOCALOIDカバー】 / 鏡音レン · 279.614s · title_mismatch；スペクタクルチューン / 融合P/鏡音リン/鏡音レン · 220.499s · title_mismatch；トゥルティンアンテナ-Junk mix- / Junky/鏡音リン/鏡音レン · 254.066s · title_mismatch；ラヴィ / 25時、ナイトコードで。/鏡音レン · 180.284s · title_mismatch |  |
| QQ | empty | 悪ノ娘 / mothy · 277s · artist_mismatch；悪ノ娘 / こいずみ桃黎/音街ウナ · 276s · artist_mismatch；悪ノ娘 / 初音未来 · 278s · artist_mismatch；Blessing / halyosy/初音未来/镜音铃/镜音连/巡音流歌/KAITO/MEIKO · 271s · title_mismatch；Cracke [Я] [feat. 鏡音リン & 鏡音レン] / △○□×/镜音铃/镜音连 · 190s · title_mismatch |  |

**itunes:1020072910 · Kugou Music** · `no_candidates`

输入 · Soar -overdrive- feat.F9 with prkr(カバー) / minato(流星P) /  / 215.000s
清洗后 · Soar -overdrive- feat.F9 with prkr(カバー) / minato(流星P) /  / 215.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Soar -overdrive- / F9、prkr · 215s · artist_mismatch；Connecting / そらる、Reol、kradness、りぶ、森晴義、弟の姉、ろん、Minato、KK、しゃけみー · 297s · title_mismatch；Connecting / そらる、kradness、りぶ、弟の姉、ろん、Minato、しゃけみー、森晴義、REOL、日本群星 · 300s · title_mismatch；Eternal First Love / Minato · 205s · title_mismatch；I am having LOVE you / Minato · 222s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Soar -overdrive- / prkr/minato · 215.063s · artist_mismatch；Soar -overdrive- / 湊貴大/F9 · 218.07s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1020098183 · QQ Music** · `no_candidates`

输入 · 絵本『人柱アリス』 feat.初音ミク、鏡音リン・レン、MEIKO、KAITO / 雪那(歪P) /  / 192.000s
清洗后 · 絵本『人柱アリス』 feat.初音ミク、鏡音リン・レン、MEIKO、KAITO / 雪那(歪P) /  / 192.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 絵本『人柱アリス』 / 初音ミク、镜音リン・レン、MEIKO、KAITO · 188s · artist_mismatch；Afterglow / うどんタイマーP、初音ミク · 277s · title_mismatch；Ievan Polkka / 初音ミク · 151s · title_mismatch；Playback / 初音ミク、雨衣 · 141s · title_mismatch；Test Girl α / nagusaki、初音ミク · 175s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Aじゃないか (feat. 初音ミク & 鏡音リン) / ピノキオピー/初音ミク/鏡音リン · 155.918s · title_mismatch；Blessing (feat. 初音ミク&鏡音リン&鏡音レン&巡音ルカ&KAITO&MEIKO) / halyosy/初音ミク/鏡音リン/鏡音レン/巡音ルカ/KAITO/MEIKO · 271s · title_mismatch；Endless Road No. 3 (feat. 鏡音リン & 初音ミク) / エグゼチューン/鏡音リン/初音ミク · 74.96s · title_mismatch；「name」 (feat. 初音ミク & IA) / vai5000/初音ミク/IA · 168.965s · title_mismatch；ドーパミン (feat. 初音ミク) / タカエス/初音ミク · 133.125s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1039225235 · Kugou Music** · `no_candidates`

输入 · Ever ∞ Lasting ∞ Night / ひとしずく×やま△ feat.鏡音リン、鏡音レン /  / 323.653s
清洗后 · Ever ∞ Lasting ∞ Night / ひとしずく×やま△ feat.鏡音リン、鏡音レン /  / 323.653s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ever Lasting Night (feat. Rin Kagamine & Len Kagamine) / ひとしずくP×やま△、GUMI、KAITO、MEIKO、初音ミク、鏡音リン、鏡音レン、神威がくぽ、巡音ルカ · 323s · artist_mismatch；Aじゃないか / ピノキオピー、初音ミク、鏡音リン · 155s · title_mismatch；Blessing / 初音ミク、鏡音リン、鏡音レン、巡音ルカ、KAITO、MEIKO · 279s · title_mismatch；Blessing / 森晴義、初音ミク、鏡音リン、鏡音レン、巡音ルカ、KAITO、MEIKO · 271s · title_mismatch；D/N/A / 25時、ナイトコードで。、鏡音リン · 129s · title_mismatch |  |
| LRCLIB | empty | EveR ∞ LastinG ∞ NighT / ひとしずく×やま△ feat. 初音ミク, 鏡音リン, 鏡音レン, 巡音ルカ, KAITO, MEIKO, GUMI, 神威がくぽ · 323s · artist_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | EveR ∞ LastinG ∞ NighT / -SAIKO- · 324.884s · artist_mismatch；EveR ∞ LastinG ∞ NighT / いかさん · 323s · artist_mismatch；EveR ∞ LastinG ∞ NighT / ぐるたみん/nero/おさむらいさん/ゆう十/mao/Eclair/柿チョコ/mallory/松下/luz · 323s · artist_mismatch；EveR ∞ LastinG ∞ NighT / ひとしずく×やま△/初音ミク/鏡音レン/鏡音リン/GUMI/KAITO/MEIKO/巡音ルカ/神威がくぱ · 323.036s · artist_mismatch；EveR ∞ LastinG ∞ NighT / 松下 · 323s · artist_mismatch |  |
| QQ | empty | EveR ∞ LastinG ∞ NighT / 初音未来/镜音铃/镜音连/日本群星 · 323.653s · artist_mismatch；EveR ∞ LastinG ∞ NighT / 松下/武士桑/柿チョコ/eclair · 323.653s · artist_mismatch |  |

**itunes:1052808294 · Kugou Music** · `no_candidates`

输入 · 12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / 約翰 · 威廉斯 /  / 223.467s
清洗后 · 12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / 約翰 · 威廉斯 /  / 223.467s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya / John Christopher Williams、Enrique Granados · 220s · title_mismatch；12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya / John Christopher Williams、Enrique Granados · 221s · title_mismatch；Arrival At Hogwarts / John Williams · 59s · title_mismatch；Carol Of The Bells / John Williams · 86s · title_mismatch；Double Trouble / John Williams · 97s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 12 Tonadillas al Estilo Antiguo, H. 136:No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams · 222.171s · artist_mismatch；12 Tonadillas al Estilo Antiguo, H. 136:No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams · 223.515s · artist_mismatch；12 Tonadillas al Estilo Antiguo, H. 136:No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams/Enrique Granados · 223.515s · artist_mismatch；12 Tonadillas al Estilo Antiguo, H. 136:No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams · 220.29s · artist_mismatch；12 Tonadillas al Estilo Antiguo, H. 136:No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams/Enrique Granados · 221.355s · artist_mismatch |  |
| QQ | empty | 12 Tonadillas al Estilo Antiguo, H. 136: No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams/Enrique Granados · 221s · artist_mismatch；12 Tonadillas en un Estilo Antiguo, H. 136: 15 Tonadillas al estilo antiguo: No. 7, La maja de Goya (Arr. A. Segovia) / John Christopher Williams · 290s · title_mismatch；No. 8, La Maja de Goya / Claudio Ferrarini · 93s · title_mismatch；No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams/Enrique Granados · 220s · title_mismatch；No. 8, La Maja de Goya (Arr. J. Williams for Guitar) / John Williams/Enrique Granados · 221s · title_mismatch |  |

**itunes:1094592768 · Kugou Music** · `no_candidates`

输入 · 君色に染まる / TOKOTOKO(西沢さんP) & GUMI /  / 193.125s
清洗后 · 君色に染まる / TOKOTOKO(西沢さんP) & GUMI /  / 193.125s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 君色に染まる / *菜乃 · 194s · artist_mismatch；君色に染まる / GUMI、西沢さんP · 194s · artist_mismatch；君色に染まる / あやぽんず*、西沢さんP · 192s · artist_mismatch；君色に染まる / ゆいこんぬ · 192s · artist_mismatch；君色に染まる / ヲタみん · 193s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 君色に染まる / 西沢さんP/GUMI · 194.119s · artist_mismatch；Copycat / CircusP/GUMI · 284.662s · title_mismatch；ECHO / GUMI/CircusP/Crusher-P · 227.9s · title_mismatch；Gears of Love / Giga/レタスP/GUMI · 259.186s · title_mismatch；LUVORATORRRRRY! / GUMI/鏡音リン/Giga/Reol · 207s · title_mismatch |  |
| QQ | empty | 君色に染まる / *菜乃 · 194s · artist_mismatch；君色に染まる / GUMI/西沢さんP · 193.125s · artist_mismatch；君色に染まる / KiWhale沈川绮 · 193s · artist_mismatch；君色に染まる / あやぽんず*/西沢さんP · 192s · artist_mismatch；君色に染まる / アース・スター ドリーム · 193.125s · artist_mismatch |  |

**itunes:1107817775 · Kugou Music** · `no_candidates`

输入 · 12 Tonadillas en Estilo Antiguo, H. 136: VIII. La Maja de Goya / 艾略特 · 費斯克 /  / 268.307s
清洗后 · 12 Tonadillas en Estilo Antiguo, H. 136: VIII. La Maja de Goya / 艾略特 · 費斯克 /  / 268.307s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 12 Tonadillas en estilo antiguo, H. 136: VIII. La maja de Goya / Eliot Fisk · 268s · artist_mismatch；12 Tonadillas en estilo antiguo, H. 136: VIII. La Maja de Goya / João Carlos Victor · 367s · duration_over_8s |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 12 Tonadillas en estilo antiguo, H. 136:VIII. La maja de Goya / Eliot Fisk · 268.355s · artist_mismatch；12 Tonadillas en Estilo Antiguo:No. 8, La Maja de Goya (Transcr. D. Russell for Guitar) / David Russell · 289.123s · title_mismatch；12 Tonadillas en estilo antiguo: El mirar de la Maja / Elanara/Enrique Granados · 137.346s · title_mismatch；12 Tonadillas en estilo antiguo:La Maja de Goya / John Williams · 220.403s · title_mismatch；12 Tonadillas en estilo antiguo:No. 2, Callajeo (Live) / Victoria de los Angeles/Alicia de Larrocha/Robert Arnold · 80.346s · title_mismatch |  |
| QQ | empty |  |  |

### 未归因证据 · selection_without_verified_candidate

**itunes:1214946164 · YouTube Music** · `rejected`

输入 · Scared to Be Lonely (Brooks Remix) (Lyrics) / Martin Garrix & Dua Lipa - Topic /  / 215.625s
清洗后 · Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa /  / 215.625s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix、Dua Lipa · 200s · eligible；Can't Give Up / LongTran Final、Zerenth · 127s · title_mismatch；Careless Whisper (氛围版) / 拖鞋pd、DJariium、DJ啊永 · 134s · title_mismatch；DAOMA FUNK / Waymon · 83s · title_mismatch；Heart / Waymon · 162s · title_mismatch |  |
| LRCLIB | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix / Dua Lipa · 200.672s · eligible；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 200s · eligible；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks remix) / Martin Garrix & Dua Lipa · 200s · eligible |  |
| LRCMux | candidate | Scared To Be Lonely (Brooks Remix) / Martin Garrix · 201s · eligible | resolver_metadata_unverified |
| NetEase | empty | Scared To Be Lonely (OutaMatic Remix) / OutaMatic/Martin Garrix/Dua Lipa · 213.643s · artist_mismatch；Scared To Be Lonely (Brooks Remix) / Martin Garrix/Dua Lipa/Brooks · 200.388s · artist_mismatch；Scared To Be Lonely (Brooks Remix) / Martin Garrix/Dua Lipa/Brooks · 200.69s · artist_mismatch；Scared To Be Lonely (Acoustic Version) / Martin Garrix/Dua Lipa · 257.357s · version_mismatch；Scared To Be Lonely (DubVision Remix) / Martin Garrix/Dua Lipa/DubVision · 190.866s · duration_over_8s |  |
| QQ | empty |  |  |

**itunes:1441018583 · IINA** · `rejected`

输入 · 01. The Chainsmokers & Young Bombs - This Feeling (feat. Kelsea Ballerini) [Young Bombs Remix].flac /  /  / 176.027s
清洗后 · This Feeling (feat. Kelsea Ballerini) [Young Bombs Remix] / The Chainsmokers & Young Bombs /  / 176.027s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | This Feeling (Young Bombs Remix) / The Chainsmokers、Kelsea Ballerini、Young Bombs · 176s · artist_mismatch；Anmeis / Electronic Mortal、Electronic Ponos · 124s · title_mismatch；Cook Pardon / Electronic Mortal、Electronic Ponos · 118s · title_mismatch；Embrace / Late June · 227s · title_mismatch；Endless Sky (DJ顶级旋律) / Sixteen、Dr.Phonk、DreamSky · 141s · title_mismatch |  |
| LRCLIB | empty | This Feeling (feat. Kelsea Ballerini) - Young Bombs Remix / The Chainsmokers feat. Kelsea Ballerini & Young Bombs · 176s · artist_mismatch；This Feeling (feat. Kelsea Ballerini) - Young Bombs Remix / The Chainsmokers/Kelsea Ballerini/Young Bombs · 176s · artist_mismatch；This Feeling (feat. Kelsea Ballerini) - Young Bombs Remix / The Chainsmokers; Young Bombs; Kelsea Ballerini · 176s · artist_mismatch |  |
| LRCMux | candidate | This Feeling (feat. Kelsea Ballerini) (Young Bombs Remix) / The Chainsmokers · 176s · eligible | resolver_metadata_unverified |
| NetEase | empty | This Feeling (Young Bombs Remix) / The Chainsmokers/Kelsea Ballerini/Young Bombs · 176.076s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1442511030 · YouTube Music** · `rejected`

输入 · Os Paralamas do Sucesso & Djavan - Uma Brasileira (Official Video) / Os Paralamas do Sucesso & Djavan /  / 234.488s
清洗后 · Uma Brasileira / Os Paralamas do Sucesso & Djavan /  / 234.488s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Uma Brasileira (Ao Vivo) / Os Paralamas Do Sucesso、djavan、Dana Costa · 215s · title_mismatch；Uma Brasileira (Live From The Escola Da Artes Visuais Do Parque Lage, Rio de Janeiro, Brazil/1999) / Os Paralamas Do Sucesso、djavan · 217s · version_mismatch；Uma Brasileira (Remastered 2013) / Os Paralamas Do Sucesso、djavan · 221s · version_mismatch |  |
| LRCLIB | empty | Uma Brasileira / Djavan/Os Paralamas do Sucesso · 220s · eligible；Uma Brasileira / Os Paralamas Do Sucesso Djavan · 218s · eligible；Uma Brasileira / Os Paralamas Do Sucesso feat. Djavan · 221s · eligible；Uma Brasileira / Os Paralamas Do Sucesso • Djavan · 222s · eligible；Uma Brasileira / Os Paralamas Do Sucesso, Djavan · 221s · eligible |  |
| LRCMux | candidate | Uma Brasileira / Os Paralamas Do Sucesso · 218s · eligible | resolver_metadata_unverified |
| NetEase | empty | Uma Brasileira / Os Paralamas do Sucesso/Djavan · 221.293s · same_recording_duplicate；Uma Brasileira / Brazilian Love Affair/C. Brown · 233.613s · artist_mismatch；Uma Brasileira / Banda Malê · 206.557s · duration_over_8s；Uma Brasileira / JAMZ/Various Artists · 199.693s · duration_over_8s；Uma Brasileira / The Reds · 201.48s · duration_over_8s |  |
| QQ | empty |  |  |

**itunes:1465221751 · YouTube Music** · `content_ambiguity`

输入 · ドラえもんのうた【動態歌詞】 / 大杉久美子 & ドラえもん (CV: 大山のぶ代) - Topic /  / 192.347s
清洗后 · ドラえもんのうた / 大杉久美子 & ドラえもん /  / 192.347s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ドラえもんのうた / 大杉久美子 · 190s · eligible；ドラえもんのうた / 大杉久美子 · 185s · eligible；ドラえもんのうた / 大杉久美子 · 176s · eligible；ドラえもんのうた (纯音乐) / 大杉久美子 · 179s · eligible；ドラえもんのうた / 渡辺美里 · 189s · artist_mismatch |  |
| LRCLIB | empty | ドラえもんのうた / 大杉久美子 & 大山のぶ代 (ドラえもん) · 177s · artist_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | candidate | ドラえもんのうた / 大杉久美子 · 190.013s · selected；ドラえもんのうた / 大杉久美子 · 176.533s · same_recording_duplicate；ドラえもんのうた / 大杉久美子 · 177.507s · same_recording_duplicate；ドラえもんのうた　 / 大杉久美子 · 178s · ambiguous_shadow；ドラえもんのうた / 大杉久美子/大山のぶ代 · 181.32s · artist_mismatch | content_ambiguity |
| QQ | candidate | ドラえもんのうた (哆啦A梦之歌) / 大杉久美子 · 176s · selected；ドラえもんのうた / AJI · 190s · artist_mismatch；ドラえもんのうた / 吉川ひなの · 187s · artist_mismatch；ドラえもんのうた (多啦A梦之歌) / 渡辺美里 · 185s · artist_mismatch；ドラえもんのうた / ウィーン少年合唱団 · 184s · artist_mismatch | content_ambiguity |

**itunes:1466839196 · VLC** · `rejected`

输入 · 03 - Tinggalkan Di Sana.m4a / Hindia, Natasha Udu & Dikisahkan /  / 248.945s
清洗后 · Tinggalkan Di Sana / Hindia, Natasha Udu & Dikisahkan /  / 248.945s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Tinggalkan Di Sana / Hindia、Natasha Udu、Dikisahkan、Wisnu Ikhsantama W. · 248s · artist_mismatch |  |
| LRCLIB | empty | Tinggalkan Di Sana / Hindia, Natasha Udu, Dikisahkan, Wisnu Ikhsantama W. · 248s · artist_mismatch；Tinggalkan Di Sana / Hindia, Natasha Udu, Dikisahkan, Wisnu Ikhsantama W. · 249s · artist_mismatch；Tinggalkan Di Sana / Hindia, Natasha Udu, Dikisahkan, dan Wisnu Ikhsantama W. · 249s · artist_mismatch；Tinggalkan Di Sana / Wisnu Ikhsantama W., Hindia, Dikisahkan, Natasha Udu · 255s · artist_mismatch；Tinggalkan Di Sana / Hindia, Natasha Udu, Dikisahkan, Wisnu Ikhsantama W. · 4s · duration_over_8s |  |
| LRCMux | candidate | Tinggalkan Di Sana / Hindia · 248s · eligible | resolver_metadata_unverified |
| NetEase | empty | Tinggalkan Di Sana / Hindia/Natasha Udu/Dikisahkan/Wisnu Ikhsantama W. · 248.944s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1502203594 · Kugou Music** · `instrumental_recording`

输入 · 我會守護你 (《玻璃鞋》主題曲 ) [Instrumental] / Alexander Delacruz /  / 272.289s
清洗后 · 我會守護你 (《玻璃鞋》主題曲 ) [Instrumental] / Alexander Delacruz /  / 272.289s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 我会守护你 (Instrumental) / Alexander Delacruz · 272s · eligible；我会守护你 (Instrumental) / Alexander Delacruz · 270s · eligible；Prayer (Instrumental) / Alexander Delacruz · 267s · title_mismatch；The Seasons Op. 37b: June - Barcarole / arkady sevidov · 320.317s · title_mismatch；你有心 (Instrumental) / Alexander Delacruz · 211s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 我会守护你 (Instrumental) / Alexander Delacruz · 272.289s · selected；我会守护你 (《玻璃鞋》主题曲) [Instrumental] / Alexander Delacruz · 270.798s · same_recording_duplicate | instrumental_recording |
| QQ | empty | Being With You 我会守护你 / 纯音乐 · 273s · title_mismatch；I'll Stand By You / Pretenders · 240s · title_mismatch；今生不再 / 李博 · 285s · title_mismatch；如果上天能给我机会让我遇见这样的女孩。 / 春磊 · 427s · title_mismatch；守护 / 张赫煊 · 224s · title_mismatch |  |

**itunes:1502203867 · NetEase Cloud Music** · `instrumental_recording`

输入 · I Believe (《我的野蠻女友》主題曲) [Instrumental] / Antonio M. Xavier / 韓劇戀曲 / 290.611s
清洗后 · I Believe (《我的野蠻女友》主題曲) [Instrumental] / Antonio M. Xavier / 韓劇戀曲 / 290.611s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | I Believe (Instrumental) / 金亨锡 · 284s · artist_mismatch；Cinderella / Tata Young · 216s · title_mismatch；Crush on You / Tata Young · 203s · title_mismatch；I BELIEVE / 范逸臣 Van Fan · 288s · version_mismatch；I Believe / Bro'Sis · 207s · version_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | I Believe (Instrumental) / Antonio M.Xavier · 290.611s · selected |  |
| QQ | empty | Cinderella / ทาทา ยัง · 216s · title_mismatch；I BELIEVE / 高宁 · 297s · version_mismatch；I Believe / Agnes · 206s · version_mismatch；I Believe / Antonio M. Xavier/Royal Festival Orchestra · 293s · version_mismatch；I Believe / Dan Romer · 165s · version_mismatch |  |

**itunes:1502203869 · NetEase Cloud Music** · `instrumental_recording`

输入 · 等待的理由 (《開朗少女》主題曲) [Instrumental] / Alexander Delacruz / 韓劇戀曲 / 247.305s
清洗后 · 等待的理由 (《開朗少女》主題曲) [Instrumental] / Alexander Delacruz / 韓劇戀曲 / 247.305s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 等待的理由 (Instrumental) / Alexander Delacruz · 247s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 等待的理由 (Instrumental) / Alexander Delacruz · 247.304s · selected | instrumental_recording |
| QQ | empty |  |  |

**itunes:1502203872 · QQ Music** · `instrumental_recording`

输入 · 小小的願望 (《守護天使》主題曲) [Instrumental] / Alexander Delacruz /  / 290.265s
清洗后 · 小小的願望 (《守護天使》主題曲) [Instrumental] / Alexander Delacruz /  / 290.265s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 小小的愿望 (Instrumental) / Alexander Delacruz · 290s · eligible；你有心 (Instrumental) / Alexander Delacruz · 211s · title_mismatch；友谊长存 / 阿鲲 · 92s · title_mismatch；呼唤 / Alexander Delacruz · 165s · title_mismatch；好好告别吧 / 曾梦雪 · 244s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 小小的愿望 (Instrumental) / Alexander Delacruz · 290.264s · selected；小小的愿望 (《守护天使》主题曲) [Instrumental] / Alexander Delacruz · 290.385s · same_recording_duplicate |  |
| QQ | empty |  |  |

**itunes:1502203875 · QQ Music** · `instrumental_recording`

输入 · Lover's Concerto (《向左愛向右愛》主題曲) [Instrumental] / Alexander Delacruz /  / 261.357s
清洗后 · Lover's Concerto (《向左愛向右愛》主題曲) [Instrumental] / Alexander Delacruz /  / 261.357s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Lover's Concerto (Instrumental) / Alexander Delacruz · 261s · eligible；A Lover's Concerto (Attack!) / The Toys · 157s · title_mismatch；A Lover's Concerto (Instrumental) / Jan Monroe · 230s · title_mismatch；Lover's Concerto / Natashia Brown、Mackaruffin、Hatsuki、Prophet21 · 228s · version_mismatch；Lover's Concerto / The Music World Session Musicians · 135s · version_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | A LOVER'S CONCERTO / 薬師丸ひろ子 · 238.743s · title_mismatch；Lover's Concerto / The Toys · 162.12s · version_mismatch；Lover's Concerto / 陈慧琳 · 180.16s · version_mismatch；Lover's Concerto / 陈慧琳 · 183.391s · version_mismatch；Lovers Concerto / Annette · 237.093s · version_mismatch |  |
| QQ | empty |  |  |

### 未归因证据 · winner_incompatible_with_reference

**itunes:1021308245 · YouTube Music** · `duration_over`

输入 · Bodyslam - ปลายทาง (MV) /  /  / 266.360s
清洗后 · ปลายทาง / Bodyslam /  / 266.360s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | ปลายทาง / Bodyslam · 263s · eligible；ปลายทาง / Bodyslam · 264s · eligible；ปลายทาง / Bodyslam · 251s · eligible；คือเธอที่ปลายทาง / MT-R · 236s · title_mismatch；จนถ งว นแก / Tawan · 221s · title_mismatch |  |
| LRCLIB | empty | ปลายทาง / Bodyslam · 251s · eligible；ปลายทาง / Bodyslam · 252s · eligible；ปลายทาง / Bodyslam · 253.1s · eligible；05. ปลายทาง / Bodyslam · 251.271s · title_mismatch；06. ปลายทาง / Bodyslam · 250.595s · title_mismatch |  |
| LRCMux | candidate | ปลายทาง / Bodyslam · 263s · eligible | lower_rank |
| NetEase | candidate | ปลายทาง / Bodyslam · 263.626s · selected；ปลายทาง / Bodyslam · 250.533s · same_recording_duplicate；ปลายทาง / Bodyslam · 251.36s · ambiguous_shadow；ความเชื่อ / Bodyslam · 297.093s · title_mismatch；งมงาย / Bodyslam · 240.146s · title_mismatch | lower_rank |
| QQ | empty |  |  |

质量 · 无 · 有效 48 行 · 跨度 211.36s · 重叠 0 · 识别语种 th

**itunes:1416370561 · YouTube Music** · `duration_over`

输入 · Death 2 Soundcloud (Official Audio) / Kid Buu & Oohdem Beatz / Death 2 Soundcloud - Single / 156.038s
清洗后 · Death 2 Soundcloud / Kid Buu & Oohdem Beatz / Death 2 Soundcloud - Single / 156.038s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | death 2 soundcloud / Kid Buu · 141s · eligible；Death 2 Soundcloud / OG Nixin · 218s · duration_over_8s；Death 2 Soundcloud (prod. Oohdem Beatz) / Kid Buu · 141s · title_mismatch；Death 2 Soundcloud纯音乐 / Kid Buu · 141s · title_mismatch；death 2 soundcloud (prod. oohdem beatz) / Kid Buu · 141.011s · title_mismatch |  |
| LRCLIB | candidate | Death 2 Soundcloud / Kid Buu, Oohdem Beatz · 158s · selected |  |
| LRCMux | empty |  |  |
| NetEase | empty | Death 2 Soundcloud / Kid Buu · 141.139s · selected；Death 2 Soundcloud / OG NIXIN · 218.514s · duration_over_8s；Death 2 Soundcloud (prod. Oohdem Beatz) / Kid Buu · 141.107s · title_mismatch；death 2 soundcloud (prod. oohdem beatz) / Kid Buu · 141.107s · title_mismatch |  |
| QQ | empty | Death (Ceremony 3) / Ablu Beats · 123s · title_mismatch；Death 2 Soundcloud / OG NIXIN · 218s · duration_over_8s；Death 2 Soundcloud (prod. Oohdem Beatz) / Kid Buu · 141s · title_mismatch；Death 2 Soundcloud纯音乐 / Kid Buu · 141s · title_mismatch；death2soundcloud (Remix) / 张二嫂 · 120s · version_mismatch |  |

质量 · 无 · 有效 52 行 · 跨度 114.81s · 重叠 0 · 识别语种 en

**itunes:1503320407 · YouTube Music** · `artist_mismatch`

输入 · 『東方LostWord』テーマ曲 ロストワードクロニカル (feat. いとうかなこ & 豚乙女) (Lyrics) / 東方LostWord - Topic /  / 234.783s
清洗后 · 『東方LostWord』テーマ曲 ロストワードクロニカル / 東方LostWord, いとうかなこ & 豚乙女 /  / 234.783s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 2分19秒 / 豚乙女 · 221s · title_mismatch；うたかた / 豚乙女 · 149s · title_mismatch；うたかた / 豚乙女 · 257s · title_mismatch；たましい遊び / 豚乙女 · 189s · title_mismatch；どんとはれ / 豚乙女 · 290s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 『東方LostWord』テーマ曲 ロストワードクロニカル / いとうかなこ · 219.782s · selected；Disillusion / 東方LostWord/Faylan /Alstroemeria Records · 234.418s · title_mismatch；sine nomine / 東方LostWord/Annabel/凋叶棕 · 280.5s · title_mismatch；サヨナラはどこか蒼い / 田原俊彦/豚乙女 · 217.5s · title_mismatch；刻の境界 / 東方LostWord/いとうかなこ/東京アクティブNEETs · 226.5s · title_mismatch |  |
| QQ | empty | 『東方LostWord』テーマ曲　ロストワードクロニカル / 伊藤加奈子 · 234.783s · artist_mismatch；『東方LostWord』テーマ曲　ロストワードクロニカル / 伊藤加奈子 · 219s · artist_mismatch；『東方LostWord』テーマ曲　ロストワードクロニカル / 凛言w · 218s · artist_mismatch；Disillusion（feat.Faylan & Alstroemeria Records） / 東方LostWord · 234s · title_mismatch；Foxindigo (feat. 96猫 × 暁Records) / 東方LostWord · 187s · title_mismatch |  |

质量 · 无 · 有效 37 行 · 跨度 194.39s · 重叠 0 · 识别语种 ja

**itunes:1506779122 · YouTube Music** · `artist_mismatch`

输入 · Disfruto (Audioiko Remix) (Official Audio) / Carla Morrison & Audioiko / Disfruto (Audioiko Remix) - Single / 213.335s
清洗后 · Disfruto (Audioiko Remix) / Carla Morrison & Audioiko / Disfruto (Audioiko Remix) - Single / 213.335s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Disfruto (Audioiko Remix) / Carla Morrison、Audioiko · 198s · eligible；Disfruto (Audioiko Remix) / Audioiko · 230s · eligible；Disfruto (Originally Performed by Carla Morrison)(Audioiko Remix) / Felipe Hunt · 194s · artist_mismatch；Disfruto / Carla Morrison、Audioiko · 198.373s · version_mismatch；Disfruto / Karla Morris · 200.088s · version_mismatch |  |
| LRCLIB | empty | Disfruto (Audioiko remix) / Carla Morrison & Audioiko · 198s · eligible；Disfruto (Audioiko remix) / Carla Morrison & Audioiko · 200s · eligible；Disfruto (Audioiko remix) / Carla Morrison & Audioiko · 200.097s · eligible；Disfruto (Audioiko remix) / Carla Morrison & Audioiko · 230s · eligible |  |
| LRCMux | candidate | Disfruto (Audioiko Remix) / Carla Morrison · 198s · eligible |  |
| NetEase | empty | Disfruto (Audioiko Remix) / Audioiko · 198.335s · ambiguous_gap；Disfruto (Audioiko Remix) / Carla Morrison · 198.391s · ambiguous_gap；Disfruto [Originally Performed by Carla Morrison] (Audioiko Remix) / Felipe Hunt · 194.745s · artist_mismatch |  |
| QQ | empty |  |  |

质量 · 无 · 有效 50 行 · 跨度 178.67s · 重叠 0 · 识别语种 es

**itunes:1555204059 · VLC** · `artist_mismatch`

输入 · 03 - Good Enough (feat. kiki vivi lily).m4a / 唾奇 × Sweet William /  / 206.493s
清洗后 · Good Enough / 唾奇 × Sweet William, kiki vivi lily /  / 206.493s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Good Enough (feat. kiki vivi lily) / 唾奇、Sweet William、kiki vivi lily · 206s · eligible；Good Enough (feat. kiki vivi lily) / 唾奇、Sweet William、kiki vivi lily · 206.524s · eligible；Good Enough / Sweet William · 205s · eligible；Good Enough / 唾奇、Sweet William、kiki vivi lilly · 206.063s · artist_mismatch；Good Enough / 365 Days · 212s · artist_mismatch |  |
| LRCLIB | candidate | Good Enough / 唾奇×Sweet William feat. kiki vivi lily · 206s · selected | lower_rank |
| LRCMux | empty |  |  |
| NetEase | empty | Good Enough (feat. kiki vivi lily) / 唾奇/Sweet William/kiki vivi lilly · 206.493s · artist_mismatch |  |
| QQ | candidate | Good Enough (feat. kiki vivi lily) / 唾奇/Sweet William/kiki vivi lily · 206s · selected；Good Enough / Sweet William · 205s · ambiguous_gap；Good Enough / Ramzi · 199s · artist_mismatch；Good Enough / Sasha Alex Sloan · 199s · artist_mismatch；Good Enough (feat. JEN) / Man Cub/JEN · 212s · artist_mismatch | lower_rank |

质量 · 无 · 有效 69 行 · 跨度 173.75s · 重叠 0 · 识别语种 ja

**itunes:1638951157 · YouTube Music** · `duration_over`

输入 · Kunto Aji & Nadin Amizah - Selaras [4K] / Kunto Aji & Nadin Amizah /  / 288.492s
清洗后 · Selaras / Kunto Aji & Nadin Amizah /  / 288.492s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Selaras / Kunto Aji、Nadin Amizah · 273s · eligible；Selaras / Kia · 285s · artist_mismatch；Selaras / 9:16 · 278s · artist_mismatch；Selaras / Valandrill · 274s · artist_mismatch；Di Antara Detik dan Jingga / Chyra Mara · 280s · title_mismatch |  |
| LRCLIB | candidate | Selaras / Kunto Aji & Nadin Amizah · 287s · selected；Selaras / Kunto Aji & Nadin Amizah · 273s · eligible；Selaras / Kunto Aji, Nadin Amizah · 273s · eligible；Selaras / Kunto Aji & Nadin Amizah, Selaras, 2020 · 274s · artist_mismatch；Selaras / Kunto Aji & Nadin Amizah · 49.886s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | empty | Selaras / Kunto Aji/Nadin Amizah · 273.491s · selected |  |
| QQ | empty |  |  |

质量 · 无 · 有效 18 行 · 跨度 173.29s · 重叠 0 · 识别语种 id

**itunes:1663462772 · VLC** · `artist_mismatch`

输入 · 03 - LOVE NO HATE -TV size.- (TVアニメ「テクノロイド オーバーマインド」オープニングテーマ).m4a / KNoCC(cv.浦 和希、kayto、渋谷 慧、峯田大夢) /  / 89.000s
清洗后 · LOVE NO HATE -TV size.- (TVアニメ「テクノロイド オーバーマインド」オープニングテーマ) / KNoCC /  / 89.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Bad Girl / Tipsey · 134s · title_mismatch；Chase It All / Tipsey · 144s · title_mismatch；I Can Tame You / Tipsey · 140s · title_mismatch；Knocc (Explicit) / Coogi Fresh · 196s · title_mismatch；LOVE NO HATE -TV size.- / 浦和希、kayto、渋谷慧、峯田大夢 · 89s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | LOVE NO HATE -TV size.- (TVアニメ「テクノロイド オーバーマインド」オープニングテーマ) / KNoCC · 89s · selected |  |
| QQ | empty | LOVE NO HATE (TV Version) / 浦和希/kayto/渋谷慧/峯田大夢 · 89s · title_mismatch |  |

质量 · 无 · 有效 23 行 · 跨度 78.86s · 重叠 0 · 识别语种 ja

**itunes:1673753326 · YouTube Music** · `artist_mismatch`

输入 · The One (feat. Kara Chenoa)【動態歌詞】 / MALIQ & D'Essentials, Jevin Julian & Jinan Laetitia - Topic /  / 241.922s
清洗后 · The One / MALIQ & D'Essentials, Jevin Julian & Jinan Laetitia, Kara Chenoa /  / 241.922s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | The One / MALIQ & D'Essentials、Jevin Julian、Jinan Laetitia、Kara Chenoa · 226.951s · eligible；The One (feat. Kara Chenoa) / MALIQ & D'Essentials、Jevin Julian、Jinan Laetitia、Kara Chenoa · 226s · eligible；The One / Matt Cab · 239s · artist_mismatch；The One / 王森森呀 · 258s · artist_mismatch；Erase You / Matt Cab · 232s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | The One / Malik · 237s · artist_mismatch |  |
| NetEase | empty | The One (feat. Kara Chenoa) / Maliq & d'Essentials/Jevin Julian/Jinan Laetitia/Kara Chenoa · 226.921s · selected |  |
| QQ | candidate | The One (feat. Kara Chenoa) / MALIQ & D'Essentials/Jevin Julian/Jinan Laetitia/Kara Chenoa · 226s · selected；The One / MALIQ & D'Essentials · 282s · duration_over_8s；The One / Maliq/D'Essentials · 309s · duration_over_8s；The One (Live) / Maliq/D'Essentials · 244s · version_mismatch；The One (Recorded Live In London) / MALIQ & D'Essentials · 241s · version_mismatch | lower_rank |

质量 · suspected_wrong_language · 有效 79 行 · 跨度 221.38s · 重叠 0 · 识别语种 en

**itunes:1678469372 · YouTube Music** · `artist_mismatch`

输入 · Pinocchio (Official Audio) / TAEMIN & Bewhy / The Call Project No.4 - EP / 199.041s
清洗后 · Pinocchio / TAEMIN & Bewhy / The Call Project No.4 - EP / 199.041s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Gangsta Boy / f(x) · 189s · title_mismatch；Jericho / Iniko · 158s · title_mismatch；Lollipop / f(x)、SHINee · 192s · title_mismatch；Non-fiction / Every Single Day · 264s · title_mismatch；PINOCCHIO (feat. So!YoON!) / HxW (SEVENTEEN)、So!YoON! (황소윤) · 105s · duration_over_8s |  |
| LRCLIB | empty | Pinocchio / TAEMIN feat. BewhY · 184s · eligible；Pinocchio / Taemin, BewhY · 179s · eligible；Pinocchio / Taemin, Bewhy · 184s · eligible |  |
| LRCMux | candidate | Pinocchio / TAEMIN · 184s · eligible |  |
| NetEase | empty | Circus Melody / Pinocchio · 174.533s · title_mismatch；Vive le vent / Pinocchio · 162.386s · title_mismatch；다시 만난 너에게 / Pinocchio · 250.293s · title_mismatch；다시 만난 너에게 / Pinocchio · 252.308s · title_mismatch；먼 기억처럼 / Pinocchio · 256.573s · title_mismatch |  |
| QQ | empty | PINOCCHIO (feat. So!YoON!) / HxW (SEVENTEEN)/So!YoON! · 199.041s · artist_mismatch；Pinocchio / AEILO/B.A.S.E · 199.041s · artist_mismatch；Pinocchio / f(x) · 199.041s · artist_mismatch；Circus Melody / Pinocchio · 199.041s · title_mismatch |  |

质量 · 无 · 有效 42 行 · 跨度 164.31s · 重叠 0 · 识别语种 ko

**itunes:1687431339 · YouTube Music** · `duration_over`

输入 · -10% (0.9降調版) (Lyrics) / Duzzy & YKEY - Topic /  / 169.647s
清洗后 · -10% (0.9降調版) / Duzzy & YKEY /  / 169.647s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | -10% / Duzzy、Ykey · 173.008s · eligible；-10% (0.9降速版) / Duzzy、YKEY · 173s · eligible；-10% (0.9降调版) / Duzzy、YKEY · 154s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | -10% (抒情版) / Duzzy/YKEY · 175.727s · ambiguous_gap；-10% / Duzzy/YKEY · 154.632s · ambiguous_gap；-10% (抒情版伴奏) / Duzzy/YKEY · 175.727s · title_mismatch；0. / YKEY · 160.529s · title_mismatch；00:01 / YKEY · 184.509s · title_mismatch |  |
| QQ | empty |  |  |

质量 · 无 · 有效 42 行 · 跨度 113.64s · 重叠 0 · 识别语种 nb

### 版本失败 · 0.8x

**itunes:1750691199 · Kugou Music** · `resolver_metadata_unverified`

输入 · I wanna (0.8X倍速remix) / 相片紙 /  / 189.267s
清洗后 · I wanna (0.8X倍速remix) / 相片紙 /  / 189.267s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | I wanna (0.8x倍速remix) / 相片纸 · 189s · eligible；Anyone / 相片纸 · 132s · title_mismatch；I Wanna (Drop It, Like It'S Hot! - Feat. Smash Of 45Rpm, Red-Roc) / DJ DOC · 265s · title_mismatch；I Wanna (Live) / 余佳运 · 233s · title_mismatch；I wanna / 相片纸 · 189.309s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | I wanna (0.8X倍速remix) / 相片纸 · 189s · eligible | resolver_metadata_unverified |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1757803876 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 不需要挽留 (Move On) [0.8倍速版] / Simyee陳芯怡 & Mr.16羅雋永 /  / 242.486s
清洗后 · 不需要挽留 (Move On) [0.8倍速版] / Simyee陳芯怡 & Mr.16羅雋永 /  / 242.486s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Move On (不需要挽留英文版) / Mr.16罗隽永、Simyee陈芯怡 · 219s · title_mismatch；Mr.16罗隽永、Simyee陈芯怡《不需要挽留 (DJ阿智版)》 / 语海小公主 · 239s · title_mismatch；Simyee陈芯怡、Mr.16罗隽永《不需要挽留 (Move On)(变速版)》 / 海山来了 · 194s · title_mismatch；不需要挽留 / Mr.16罗隽永、Simyee陈芯怡 · 194s · title_mismatch；不需要挽留 (0.8倍速版 \| Move On 0.8x Ver.) / Mr.16罗隽永、Simyee陈芯怡 · 242s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fly Away(国风女版Remix) / Mr.16罗隽永/李俊毅JY/SimYee陈芯怡 · 47.955s · title_mismatch；不需要挽留 (Cover Simyee陈芯怡 & (Move On) Mr.16罗隽永) / 小乐 · 192.609s · title_mismatch；不需要挽留 (国语吉他版\|Move On Acoustic) / Mr.16罗隽永/Simyee陈芯怡 · 180.202s · title_mismatch；不需要挽留 (现场版\|Move On Live 2023) / Mr.16罗隽永/Simyee陈芯怡 · 228.736s · title_mismatch；不需要挽留move on-陈芯怡（正版） / 沈幼楚 · 27.808s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1766686333 · QQ Music** · `QQ=invalid_response`

输入 · 不睡 (降調0.8X) / 李俊佑 /  / 227.688s
清洗后 · 不睡 (降調0.8X) / 李俊佑 /  / 227.688s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 不睡 (降调0.8x) / 李俊佑 · 227s · eligible；不睡 / 张惠妹 · 278s · title_mismatch；不睡 / 李俊佑 · 227s · title_mismatch；不睡 / 李俊佑 · 227.616s · title_mismatch；不睡 / 陈奕迅 · 272s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 下凡 / 李俊佑 · 202.758s · title_mismatch；不睡 / 周志宏 · 321.693s · title_mismatch；不睡 / 陈奕迅 · 272.68s · title_mismatch；不睡(国) / 陈奕迅 · 274s · title_mismatch；不睡(国) - Album Version / 陈奕迅 · 274s · title_mismatch |  |
| QQ | invalid_response | 不睡 (降调0.8x) / 李俊佑 · 227s · selected；不睡 / 周志宏 · 321s · title_mismatch；不睡 / 张惠妹 · 278s · title_mismatch；不睡 / 肖凡 · 156s · title_mismatch；不睡 / 芦俊 · 248s · title_mismatch |  |

**itunes:1797163247 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 海市蜃樓(0.8x) [0.8x倍速版] / 三叔說 /  / 269.401s
清洗后 · 海市蜃樓(0.8x) [0.8x倍速版] / 三叔說 /  / 269.401s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 海市蜃楼 / 三叔说 · 199s · title_mismatch；海市蜃楼 / 三叔说 · 227s · title_mismatch；海市蜃楼 / 三叔说 · 230s · title_mismatch；海市蜃楼 / 三叔说 · 232s · title_mismatch；海市蜃楼 / 三叔说 · 255s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 海市蜃楼 / 0-100/地下8英里/Gm仙/三册柏 · 182s · title_mismatch；海市蜃楼 / DJ冷冰冰 · 108.51s · title_mismatch；海市蜃楼 / 陈粒 · 218.751s · title_mismatch；海市蜃楼 / 雷米克斯 · 177.769s · title_mismatch；海市蜃楼 三叔说 / 乐乐 · 120.779s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1797176465 · YouTube Music** · `unverified_user_contribution`

输入 · Take Me Hand (0.8x倍速氛圍版) (Official Audio) / 阮言Ruany / Take Me Hand (氛圍版) - Single / 112.700s
清洗后 · Take Me Hand (0.8x倍速氛圍版) / 阮言Ruany / Take Me Hand (氛圍版) - Single / 112.700s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Take Me Hand / 阮言Ruany · 101.067s · eligible；Take Me Hand (吉他版) / 阮言Ruany · 101s · eligible；Take Me Hand (吉他版) / 阮言Ruany · 101.119s · eligible；7分钟土嗨 (DJ版) / 苏6、苏天伦 · 420s · title_mismatch；Fukin Sad / VinylVibe Chord · 120s · title_mismatch | unverified_user_contribution |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 1 / 阮言Ruany · 28.579s · title_mismatch；Take Me Hand (0.8x) / M爷/DJ潇洒先生/马帅帅 · 180s · title_mismatch；一生独一 / 阮言Ruany · 250.435s · title_mismatch；串烧 / 阮言Ruany · 42.839s · title_mismatch；云散雪 / 阮言Ruany · 235.032s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1815476681 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 米奇GO (0.8x倍速DJ版) / 米奇MK /  / 174.000s
清洗后 · 米奇GO (0.8x倍速DJ版) / 米奇MK /  / 174.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 努力向前冲 (DJ版) / 海边追日落 · 192s · title_mismatch；命运 (DJ纯享版) / zy稻盛 · 120s · title_mismatch；巴巴贝斯the bass (DJ版) / 西班牙的荷包蛋 · 290s · title_mismatch；我怀念的 (DJ淞仔版) / 酉阳热度王 · 316s · title_mismatch；枫 (DJ淞仔版) / 酉阳热度王 · 255s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 17 / MK · 196.489s · title_mismatch；17 (Extended Mix) / MK · 353.012s · title_mismatch；Ali Baba-MK / DJ MK/Kahar Yusan · 234.663s · title_mismatch；Dior / MK/CHRYSTAL · 169.227s · title_mismatch；Izlidem-MK / DJ MK/Mirzat-mamat · 253.335s · title_mismatch |  |
| QQ | empty | Espresso (0.98x倍速Remix版) / zz · 129s · title_mismatch；House Party / 家家/ØZI陈惟凡 · 178s · title_mismatch；卡尔进行曲 (0.8X降速版) / DJ V5 · 182s · title_mismatch；多幸运 (0.8X降速版) / 韩安旭 · 191s · title_mismatch；幻昼进行曲 (0.8X降速版) / MWDLH · 178s · title_mismatch |  |

**itunes:1815506436 · NetEase Cloud Music** · `NetEase=invalid_response`

输入 · 24·7 (翻奏: NDEANE) [0.8x倍速版] / 張尚錚 / 24/7 (X0.8) [0.8x倍速版] - Single / 346.395s
清洗后 · 24·7 (翻奏: NDEANE) [0.8x倍速版] / 張尚錚 / 24/7 (X0.8) [0.8x倍速版] - Single / 346.395s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 24/7 / Cagnet · 242s · title_mismatch；24/7 / Celina Sharma、Harris J. · 184s · title_mismatch；24/7 / Diary · 158s · title_mismatch；24/7 / EXO · 243s · title_mismatch；24/7 / Kevon Edmonds · 274s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**kugou:17c6b0889ba6bec61a0b06fecc515d8d · QQ Music** · `no_candidates`

输入 · 一样的月光 (0.8x版) / CO1 /  / 75.000s
清洗后 · 一样的月光 (0.8x版) / CO1 /  / 75.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一样的月光 (0.8x版) / CO1 · 75s · eligible；一样的月光 / CO1 · 75.128s · title_mismatch；一样的月光 / DreamSky · 89s · title_mismatch；一样的月光 / 徐佳莹 · 240s · title_mismatch；一样的月光 / 徐佳莹 · 315s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一样的月光 / Reue · 31.973s · title_mismatch；一样的月光 / 徐佳莹 · 233.705s · title_mismatch；一样的月光 / 徐佳莹 · 239.133s · title_mismatch；一样的月光 / 徐佳莹 · 240.386s · title_mismatch；一样的月光 / 徐佳莹 · 315.533s · title_mismatch |  |
| QQ | empty |  |  |

**kugou:183733ace43c93fe2e8fc0686ee9eb85 · NetEase Cloud Music** · `no_candidates`

输入 · 风月吻眉梢 (0.8倍速) / 礼越、DJ鹏 / 风月吻眉梢 / 201.000s
清洗后 · 风月吻眉梢 (0.8倍速) / 礼越、DJ鹏 / 风月吻眉梢 / 201.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 风月吻眉梢 (0.8倍速) / 礼越、DJ鹏 · 201s · eligible；风月吻眉梢 / 礼越、DJ鹏 · 201s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 不配说爱我 (咚鼓DJ版) / DJ鹏 · 209.954s · title_mismatch；为了你我犯下罪 (完整版) / DJ鹏 · 210.88s · title_mismatch；入戏太深(DJ) / DJ鹏 · 126.136s · title_mismatch；爱情买卖（Phonk Trap） / DJ鹏 · 221.204s · title_mismatch；琵琶曲 (氛围版) / DJ鹏 · 184.444s · title_mismatch |  |
| QQ | empty |  |  |

**kugou:1d186bb3a3b9779ee3dc7b23ebe962b9 · QQ Music** · `no_candidates`

输入 · 红色高跟鞋 (0.8x) / 海梦 /  / 251.000s
清洗后 · 红色高跟鞋 (0.8x) / 海梦 /  / 251.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 红色高跟鞋 (0.8x) / 海梦 · 251s · eligible；红色高跟鞋 / 一颗糖 · 207s · title_mismatch；红色高跟鞋 / 海梦 · 179s · title_mismatch；红色高跟鞋 / 海梦 · 251.924s · title_mismatch；红色高跟鞋 / 王沐轩 · 251.924s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 红色高跟鞋 (0.8x) / Dj B Remix · 247.904s · artist_mismatch；红色高跟鞋 / 蔡健雅 · 206.586s · title_mismatch；红色高跟鞋(0.88x) / swagger · 235.102s · title_mismatch；红色高跟鞋(0.8X) / 麦DiNa925 · 71.427s · duration_over_8s；红色高跟鞋(DJ版) / 沐泽 · 330.5s · title_mismatch |  |
| QQ | empty | 红色高跟鞋0.8X / 东子ziii · 251s · artist_mismatch；红色高跟鞋0.8x /  · 251s · artist_mismatch |  |

### 版本失败 · cover

**itunes:1530500868 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 兄弟想你了 (正式版翻唱) / 小阿楓 / 兄弟想你了 (正式版翻唱) - Single / 252.336s
清洗后 · 兄弟想你了 (正式版翻唱) / 小阿楓 / 兄弟想你了 (正式版翻唱) - Single / 252.336s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 今夜 (DJ R7版) / 小阿枫、R7 · 198s · title_mismatch；今天 / 小阿枫 · 238s · title_mismatch；你的笑是解药 / 小阿枫 · 171s · title_mismatch；兄弟想你了 / 姜鹏 · 225s · title_mismatch；兄弟想你了 / 小阿枫 · 252s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 你是人间四月天-小阿枫 / 小阿枫 · 98.347s · title_mismatch；兄弟想你了 / 小阿枫 · 252.336s · title_mismatch；兄弟想你了 / 李九鸣 · 216.266s · title_mismatch；兄弟想你了 (DJ版) (翻自 姜鹏) / 李九鸣 · 255.177s · title_mismatch；兄弟想你了 (伴奏) / 小阿枫 · 252.336s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1670034288 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 走卒 (翻唱版) / 老薑食話 /  / 213.177s
清洗后 · 走卒 (翻唱版) / 老薑食話 /  / 213.177s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 走卒 / 好多倩 · 214s · title_mismatch；走卒 / 小匆匆 · 212s · title_mismatch；走卒 / 小阿源 · 213s · title_mismatch；走卒 / 慕滨阳 · 213s · title_mismatch；走卒 / 甜心疆疆 · 213s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 走卒 / 老姜食话 · 213.176s · title_mismatch；走卒(DJ 慢摇版) / 老姜食话 · 152.032s · title_mismatch；走卒(DJ 阿树版) / 老姜食话 · 187.219s · title_mismatch；走卒(DJ 阿若版) / 老姜食话 · 199.967s · title_mismatch；走卒(DJ余小磊版) / 老姜食话 · 185.285s · title_mismatch |  |
| QQ | empty | 走卒 / A梦 · 78s · title_mismatch；走卒 / 小匆匆 · 212s · title_mismatch；走卒 / 小阿源 · 213s · title_mismatch；走卒 / 梦玲儿 · 213s · title_mismatch；走卒 / 永远快乐 · 233s · title_mismatch |  |

**itunes:1679737270 · NetEase Cloud Music** · `no_candidates`

输入 · 浪花冲長堤 (翻唱版) / 佚名 / 水漣漪 / 210.155s
清洗后 · 浪花冲長堤 (翻唱版) / 佚名 / 水漣漪 / 210.155s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Dear John (港风粤语版) / 林咏诗 · 275s · title_mismatch；东林佛号 / 佚名 · 127s · title_mismatch；你未归 / 杨子洋 · 263s · title_mismatch；写给你的信 / 杜关聚-佚名、佚名、桑杰 · 278s · title_mismatch；军中绿花 / 小曾 · 246s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 浪花冲长堤 (翻唱版) / 佚名 · 210.155s · selected |  |
| QQ | empty |  |  |

**itunes:1681487465 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 她眷戀梨花淚 (女生翻唱版) / 梨香 / 她眷戀梨花淚 - Single / 68.087s
清洗后 · 她眷戀梨花淚 (女生翻唱版) / 梨香 / 她眷戀梨花淚 - Single / 68.087s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 卷珠帘 (DJ版) / DreamSky · 187s · title_mismatch；卷珠帘 (DJ版) / 耳麦布响、阿也 · 158s · title_mismatch；卷珠帘 (DJ白宏哲版) / 周深 · 152s · title_mismatch；卷珠帘 (民国版) / 孔雀 · 164s · title_mismatch；她眷恋梨花泪 / DJ铁柱 · 191s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 卷珠帘 大爷微醺版 / 陆锦舟 · 152.237s · title_mismatch；卷珠帘DJ版（她眷恋梨花泪） / 小瑞 · 215.999s · title_mismatch；卷珠帘（她眷恋梨花泪） / 白宏哲 · 152.376s · title_mismatch；太想爱你 (女生深情版) / 王晴 · 285.36s · title_mismatch；她眷恋 梨花泪X「热播版」 / 李佩琪 · 95s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1681488484 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · Thats What l Like (热门女声翻唱) / 梨香 / 最火翻唱合集 - Single / 56.126s
清洗后 · Thats What l Like (热门女声翻唱) / 梨香 / 最火翻唱合集 - Single / 56.126s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Thats What l Like (女声翻唱版) / 梨香 · 56s · title_mismatch；堂前梨香 / 追逐 · 214s · title_mismatch；梦梨香 / 扬灵 · 252s · title_mismatch；梨香 / Pierre潘 · 197s · title_mismatch；梨香 / 天冷冷 · 285s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 七里香 / 你需要的小青瓜 · 299.376s · title_mismatch；七里香 / 你需要的小青瓜 · 299.376s · title_mismatch；小半（翻唱正式版） / 汽水波波子 · 297.24s · title_mismatch；小半（翻唱正式版） / 汽水波波子 · 297.24s · title_mismatch；年轮（翻唱完整版） / 汽水波波子 · 198.75s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1681490258 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 先說謊的人 (女声翻唱版) / 梨香 / 我還欠你一句對不起 - Single / 64.020s
清洗后 · 先說謊的人 (女声翻唱版) / 梨香 / 我還欠你一句對不起 - Single / 64.020s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 先说谎的人 / DJ阿智 · 131s · title_mismatch；先说谎的人 / MuS木杉 · 169s · title_mismatch；先说谎的人 / h3R3刘清云、张鑫 · 168s · title_mismatch；先说谎的人 / 白允y · 125s · title_mismatch；先说谎的人 / 白允y · 168s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 先说谎的人 / DJ阿智 · 125.543s · title_mismatch；先说谎的人 / DJ阿智 · 125.543s · title_mismatch；先说谎的人 / JOKER_狮子 · 168.813s · title_mismatch；先说谎的人 / JOKER_狮子 · 168.813s · title_mismatch；先说谎的人 / h3R3/张鑫 · 168.813s · title_mismatch |  |
| QQ | empty | DJ阿智、DJ阿布《先说谎的人 (苍白的话语) 》 / 是文川吖 · 131s · title_mismatch；你有没有真的爱过我（爱情是一首歌） / DJ慕容儿/DJ铁柱 · 307s · title_mismatch；先说谎的人 / h3R3刘清云/张鑫 · 168s · title_mismatch；先说谎的人 / 白允y · 125s · title_mismatch；先说谎的人 / 白允y · 168s · title_mismatch |  |

**itunes:1681557692 · NetEase Cloud Music** · `no_candidates`

输入 · 可能是星星不會說話 (治癒系女聲翻唱) / BGM樂樂 / 可能是星星不會說話 - Single / 95.200s
清洗后 · 可能是星星不會說話 (治癒系女聲翻唱) / BGM樂樂 / 可能是星星不會說話 - Single / 95.200s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | DownDownDown (Remix) / BGM乐乐 · 73s · title_mismatch；Money Money Money (新版) / BGM乐乐 · 99s · title_mismatch；一切等待DJ (Live) / BGM乐乐 · 67s · title_mismatch；别怕我伤心 (DJ舞蹈版) / BGM乐乐 · 294s · title_mismatch；劳力士进行曲 (猴哥版) / BGM乐乐 · 62s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | DO IT！(转场BGM) / DJ阿布布/安苒ANRAN · 162.744s · title_mismatch；中式梦核（属于我们的千禧年） / ¿ · 120.046s · title_mismatch；串珠｜精细手工音乐 / 纯音世界 · 193.613s · title_mismatch；乘风远航 / 盛锦乐 · 214.373s · title_mismatch；刺绣｜静心背景音乐 / 纯音世界 · 142.813s · title_mismatch |  |
| QQ | empty | 可能是星星不会说话 (治愈系女声翻唱) / 李钟意 · 100s · artist_mismatch；可能-可能是月亮不会眨眼星星不会说话-抖音 / 暮色小调 · 214s · title_mismatch；可能是星星不会说话 / XXYXYX · 95s · title_mismatch；可能是星星不会说话 / 铁甲小鸟 · 95s · title_mismatch；可能是星星不会说话 (COVER版) / ‎阿梨 · 49s · title_mismatch |  |

**itunes:1729227378 · NetEase Cloud Music** · `NetEase=invalid_response`

输入 · Wu Bie (No Separation - Heaven Official's Blessing Op (Piano + Vocal Cover) / thekansta / 《Heaven Official's Blessing》Covers Of 2020 - Single / 107.837s
清洗后 · Wu Bie (No Separation - Heaven Official's Blessing Op (Piano + Vocal Cover) / thekansta / 《Heaven Official's Blessing》Covers Of 2020 - Single / 107.837s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Wu Bie (No Separation) - Heaven Official's Blessing OP (piano + vocal cover) / thekansta · 107s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1752464412 · QQ Music** · `instrumental_recording`

输入 · 給我一個念 (翻唱版伴奏) / 阿越 /  / 262.250s
清洗后 · 給我一個念 (翻唱版伴奏) / 阿越 /  / 262.250s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 给我一个念 (翻唱版伴奏) / 阿越 · 262s · eligible；The Seasons Op. 37b: June - Barcarole / arkady sevidov · 320.317s · title_mismatch；世界被我短暂拥有 / 阿越 · 188s · title_mismatch；人之初我很懒 / 阿越 · 176s · title_mismatch；人生三碗面 (童谣版) / 阿越 · 156s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 给我一个念（翻唱版）伴奏 / 阿越 · 262.25s · selected；世界被我短暂拥有 / 阿越 · 188.847s · title_mismatch；傀儡 / 阿越 · 217.488s · title_mismatch；像风远走 / 阿越 · 177.544s · title_mismatch；僵 / 阿越 · 170.466s · title_mismatch | instrumental_recording |
| QQ | empty |  |  |

**itunes:1803581231 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 憑着愛 (cover: 采薇薇) / 佳音 /  / 220.726s
清洗后 · 憑着愛 (cover: 采薇薇) / 佳音 /  / 220.726s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ALL I ASK 再回首 / Rose Wong、Max Lu · 237s · title_mismatch；一点小风波 / 苏芮 · 237s · title_mismatch；人生支票 / 苏芮 · 265s · title_mismatch；再回首 / 苏芮 · 244s · title_mismatch；再回首 (Remastered) / 苏芮 · 249s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 凭着爱 / 卢冠廷 · 251.611s · title_mismatch；凭着爱 / 林子祥 · 274.2s · title_mismatch；凭着爱 / 苏芮 · 244.773s · title_mismatch；凭着爱 (DJ 阿若版) / 佳音 · 116.845s · title_mismatch；凭着爱 (Live) / 叶蒨文 · 297.394s · title_mismatch |  |
| QQ | empty | 再回首 / 姜育恒 · 255s · title_mismatch；再回首 / 苏芮 · 244s · title_mismatch；再回首 / 苏芮 · 300s · title_mismatch；凭着爱 / 姚璎格 · 311s · title_mismatch；凭着爱 / 曾雨轩 · 220s · title_mismatch |  |

### 版本失败 · dj

**itunes:1057799381 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 在路旁 (DJ混音版) / 鍾立風 /  / 417.564s
清洗后 · 在路旁 (DJ混音版) / 鍾立風 /  / 417.564s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ƤƤ (黑胶版) / 钟立风 · 415s · title_mismatch；不要留我陪你过夜 / 钟立风 · 249s · title_mismatch；今天是你的生日,妈妈 (Original Version) / 钟立风 · 292s · title_mismatch；今天是你的生日,妈妈 (纯真年代版) / 钟立风 · 311s · title_mismatch；今天是你的生日,妈妈 (长大成人版) / 钟立风 · 313s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 今天是你的生日，妈妈(original version) / 钟立风 · 292.579s · title_mismatch；再见了，最爱的人 / 钟立风 · 172.333s · title_mismatch；在路旁 / 钟立风 · 307.691s · title_mismatch；在路旁 (DJ Hunter Remix) / 钟立风/DJ Hunter · 417.564s · title_mismatch；在路旁 (LIVE) / 钟立风 · 314.24s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1059966683 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 我們的世界 (DJ混音版) / 麥田守望者 /  / 288.000s
清洗后 · 我們的世界 (DJ混音版) / 麥田守望者 /  / 288.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Don't Say It's Too Late / Westlife · 252s · title_mismatch；Evergreen / Westlife · 244s · title_mismatch；I Cry / Westlife · 252s · title_mismatch；Our World / Blasterjaxx、Daniele Sorrentino · 241s · title_mismatch；Our World (feat. Daniele Sorrentino) / Blasterjaxx、Daniele Sorrentino · 241s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一意孤行 / 麦田守望者 · 320.106s · title_mismatch；在路上 / 麦田守望者 · 170s · title_mismatch；我们的世界 / 薛之谦 · 253.8s · title_mismatch；我们的世界 / 薛之谦 · 257.8s · title_mismatch；我们的世界 / 麦田守望者 · 288s · title_mismatch |  |
| QQ | empty | Our World / Polarr/Bien · 306s · title_mismatch；Our world / ZanKwan Music/王俊凯 · 168s · title_mismatch；The Perfect Day / 麦田守望者 · 233s · title_mismatch；World of Our Own / Westlife · 212s · title_mismatch；World of Our Own (Live at Ulster Hall) / Westlife · 250s · title_mismatch |  |

**itunes:1152894275 · Soda Music** · `timeline_conflict`

输入 · 再會中港路 (Remix) / 玖壹壹 / 搖擺叔叔DJ CK x 玖壹壹 MIXTAPE Vol.1 / 286.000s
清洗后 · 再會中港路 (Remix) / 玖壹壹 / 搖擺叔叔DJ CK x 玖壹壹 MIXTAPE Vol.1 / 286.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 再会中港路 (Remix) / 玖壹壹 · 286s · eligible；再会中港路 (Remix) / 玖壹壹 · 286.102s · eligible；再会中港路 / 玖壹壹 · 286s · version_mismatch | timeline_conflict |
| LRCLIB | candidate | 再會中港路 - Remix / 玖壹壹 · 286s · selected | timeline_conflict |
| LRCMux | empty |  |  |
| NetEase | candidate | 再会中港路 (Remix) / 玖壹壹 · 286s · selected | timeline_conflict |
| QQ | candidate | 再会中港路 (Remix) / 玖壹壹 · 286s · selected | timeline_conflict |

**itunes:1174430674 · Soda Music** · `album_version_mismatch`

输入 · Closer (feat. Halsey) [R3hab Remix] / The Chainsmokers / Closer (feat. Halsey) [Remixes] - EP / 161.120s
清洗后 · Closer (feat. Halsey) [R3hab Remix] / The Chainsmokers / Closer (feat. Halsey) [Remixes] - EP / 161.120s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Closer (R3hab Remix) / R3HAB、The Chainsmokers、Halsey · 161s · eligible；Closer (R3hab Remix) / The Chainsmokers、Halsey · 161s · eligible；Closer / Aash Mehta、The Chainsmokers、Halsey · 281s · version_mismatch；Closer / Halsey、The Chainsmokers · 244s · version_mismatch；Closer / The Chainsmokers、Halsey · 210s · version_mismatch |  |
| LRCLIB | empty | Closer (Feat. Halsey) (R3hab Remix) / The Chainsmokers · 161s · ambiguous_gap；Closer (feat. Halsey) (R3hab Remix) / R3HAB​, The Chainsmokers​, Halsey · 161s · ambiguous_gap |  |
| LRCMux | candidate | Closer (R3hab Remix) / The Chainsmokers · 160s · eligible | timeline_out_of_recording |
| NetEase | candidate | Closer (R3hab Remix) / The Chainsmokers/Halsey/R3HAB · 161.169s · selected；Closer (R3hab Remix) / The Chainsmokers/Halsey · 153.878s · same_recording_duplicate；Habits (The Chainsmokers Remix) / Tove Lo/The Chainsmokers · 292s · title_mismatch；I Can't Stop Drinking About You (The Chainsmokers Remix) / The Chainsmokers/Bebe Rexha · 263.96s · title_mismatch；Like a Drum (The Chainsmokers Remix) / Guy Sebastian/The Chainsmokers · 201.711s · title_mismatch | album_version_mismatch |
| QQ | empty |  |  |

**itunes:1214946164 · QQ Music** · `no_candidates`

输入 · Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa /  / 200.625s
清洗后 · Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa /  / 200.625s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix、Dua Lipa · 200s · eligible；Can't Give Up / LongTran Final、Zerenth · 127s · title_mismatch；Careless Whisper (氛围版) / 拖鞋pd、DJariium、DJ啊永 · 134s · title_mismatch；DAOMA FUNK / Waymon · 83s · title_mismatch；Heart / Waymon · 162s · title_mismatch |  |
| LRCLIB | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix / Dua Lipa · 200.672s · ambiguous_gap；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 200s · eligible；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks remix) / Martin Garrix & Dua Lipa · 200s · eligible |  |
| LRCMux | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix · 201s · artist_mismatch |  |
| NetEase | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix/Dua Lipa/Brooks · 200.388s · artist_mismatch；Scared To Be Lonely (Brooks Remix) / Martin Garrix/Dua Lipa/Brooks · 200.69s · artist_mismatch；Scared To Be Lonely (Acoustic Version) / Martin Garrix/Dua Lipa · 257.357s · version_mismatch；Scared To Be Lonely (DubVision Remix) / Martin Garrix/Dua Lipa/DubVision · 190.866s · duration_over_8s；Scared To Be Lonely (OutaMatic Remix) / OutaMatic/Martin Garrix/Dua Lipa · 213.643s · duration_over_8s |  |
| QQ | empty |  |  |

**itunes:1215157487 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 寂寞就來慢搖吧(DJ Version) / DJ阿聖 & 雲劍 /  / 419.109s
清洗后 · 寂寞就來慢搖吧(DJ Version) / DJ阿聖 & 雲劍 /  / 419.109s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 云剑-寂寞就来慢摇吧_Dj阿圣 Remix (DJ版) / DJ · 416s · title_mismatch；天音 - dj 寂寞就来慢摇吧 dj / 阿圣 · 310s · title_mismatch；太多 寂寞就来慢摇吧 最新嘉宾版 无标 / 未知歌手 · 284s · title_mismatch；太多 寂寞就来慢摇吧 最新舞曲慢嗨宋飞 4.33 / 未知歌手 · 261s · title_mismatch；寂寞就来慢摇吧 / DJ · 341s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 归途铁皮壶·锈栏与铁链 / 沙浪归人 · 215s · title_mismatch；暮沉旧皮带·沙脊与冷月 / 沙浪归人 · 200s · title_mismatch；沉静旧皮带·锈栏与铁链序章 / 沙浪归人 · 220s · title_mismatch；清风碎石路·台灯与旧信 / 沙浪归人 · 215s · title_mismatch；温凉旧算盘·锈栏与铁链 / 沙浪归人 · 230s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1217226538 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 慢搖中國(DJ Version) / DJ阿聖 & 雲劍 /  / 481.881s
清洗后 · 慢搖中國(DJ Version) / DJ阿聖 & 雲劍 /  / 481.881s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 云剑-寂寞就来慢摇吧_Dj阿圣 Remix (DJ版) / DJ · 416s · title_mismatch；云浮DJXC_全中文国粤语Club音乐阿才精选倾心气氛慢摇串烧 (DJ版) / DJ · 3997s · title_mismatch；云浮DJXC_全中文国粤语Club音乐阿才精选倾心气氛慢摇串烧 (DJ版) / 未知歌手 · 3997s · title_mismatch；寂寞就来慢摇吧 云剑 DJ阿圣 / 未知歌手 · 420s · title_mismatch；慢摇中国 (DJ.阿圣Remix版) / DJ · 525s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 别细品人心(慢摇DJ)) / DJ Tracy（吹C） · 214.032s · title_mismatch；命运你 / 沈嘉依 · 114.938s · title_mismatch；善意总被人辜负(慢摇DJ) / DJ Tracy（吹C） · 207.072s · title_mismatch；夜色压着归途(慢摇DJ) / 阿迪萨川 · 153.024s · title_mismatch；归途不见旧人(慢摇DJ)) / 阿迪萨川 · 218.04s · title_mismatch |  |
| QQ | empty | Cheri Cheri Lady (Special Dance Version) / Modern Talking · 287s · title_mismatch；Cheri, Cheri Lady (Special Dance Version) / Modern Talking · 291s · title_mismatch；Fac ce vreau (Club Version) / N&D/Nicolae Marin · 208s · title_mismatch；GMKD (VIP Version) / Dark · 276s · title_mismatch；PatternEA7 (Full version) / 唐湉（Aezi） · 140s · title_mismatch |  |

**itunes:1220300969 · QQ Music** · `no_candidates`

输入 · 混音舞蹈 / DJ阿聖 /  / 270.080s
清洗后 · 混音舞蹈 / DJ阿聖 /  / 270.080s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 混音舞蹈 / DJ阿圣 · 270s · eligible；一夜情人 (DJ阿圣版) / DJ阿圣 · 411s · title_mismatch；不要在我的伤口撒盐 (DJ阿圣版) / DJ阿圣 · 410s · title_mismatch；两个人的回忆一个人过 (DJ阿圣版) / DJ阿圣 · 413s · title_mismatch；今生无缘来生再聚 (DJ版) / 门丽、曹越、DJ阿圣 · 402s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 混音舞蹈 / DJ阿圣 · 270.08s · selected |  |
| QQ | empty |  |  |

**itunes:1232569982 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 男人站直別趴下(DJ Version) / DJ何鵬 & CC / DJ何鵬舞曲精選集46 / 279.432s
清洗后 · 男人站直別趴下(DJ Version) / DJ何鵬 & CC / DJ何鵬舞曲精選集46 / 279.432s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 从小到大 / 廖庆林 · 6s · title_mismatch；促笨拙但我爱你 / 廖庆林 · 89s · title_mismatch；男人歌 / 闻神. · 57s · title_mismatch；男人歌 (Remix) / DJ精彩阿浩 · 384s · title_mismatch；男人站直别趴下 / HOVB · 205s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 俗话说男人至死是少年fervent / 清澈的时候 · 217.2s · title_mismatch；别傻了 / 任贤齐/周华健 · 237.2s · title_mismatch；囚鸟 / 张宇 · 257.44s · title_mismatch；好男人 / 张镐哲 · 312.453s · title_mismatch；小小的太阳 / 张宇 · 304.173s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1232570862 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 成全我吧(DJ Version) / DJ何鵬 & 成泉 /  / 289.907s
清洗后 · 成全我吧(DJ Version) / DJ何鵬 & 成泉 /  / 289.907s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 成全我吧 / Mc神拽 · 333s · title_mismatch；成全我吧 / 成泉 · 261s · title_mismatch；成全我吧 / 苏可可 · 166s · title_mismatch；成全我吧 / 重庆塑星文化传媒有限公司 · 87s · title_mismatch；成全我吧 (Alex.x Extended Mix) / DJ Alex.x、成泉 · 351s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 成全 / BitEV比特电声/BitEV比特电声 · 181.61s · title_mismatch；成全 / 抒恒 · 267.559s · title_mismatch；成全 / 江辰 · 220.753s · title_mismatch；成全 (DJ版) / 光头强 · 367.36s · title_mismatch；成全(我爱上一张脸) / 蔡伟泰 · 220.425s · title_mismatch |  |
| QQ | empty |  |  |

### 版本失败 · medley

**itunes:1442699660 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · 七八十年代金曲串燒 (Live) / 劉美君, SWING & 孫耀威 - Topic / Uni-Power大合唱會 / 515.000s
清洗后 · 七八十年代金曲串燒 (Live) / 劉美君, SWING & 孫耀威 / Uni-Power大合唱會 / 515.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 七八十年代金曲串烧 (Live) / 刘美君、Swing、孙耀威 · 518s · eligible；七八十年代金曲串烧 (Live) / 刘美君、Swing、孙耀威 · 518.607s · eligible；Guai Dan Zhi Cheng / Swing、刘美君 · 30s · title_mismatch；MY LOVE (FEAT.스윙스) / 에일리 (AILEE)、Swings · 215s · title_mismatch；一对旧皮鞋 / 刘美君 · 289s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 七八十年代金曲串烧(Live) / Swing/刘美君/孙耀威 · 500s · selected | lower_rank |
| QQ | candidate | 七八十年代金曲串烧 (Live) / 刘美君/Swing/孙耀威 · 518s · selected | lower_rank |

质量 · 无 · 有效 111 行 · 跨度 492.32s · 重叠 0 · 识别语种 ja

**itunes:1491784668 · QQ Music** · `QQ=invalid_response`

输入 · 賀新年串燒組曲 / The Apex Project /  / 190.960s
清洗后 · 賀新年串燒組曲 / The Apex Project /  / 190.960s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 贺新年串烧组曲 / The Apex Project · 191s · eligible；Black and White / The Apex Project · 171s · title_mismatch；Chasing Rainbows / The Apex Project · 197s · title_mismatch；Color Rain / The Apex Project · 228s · title_mismatch；Dimension X / The Apex Project · 173s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 贺新年串烧组曲 / The Apex Project · 190.96s · selected |  |
| QQ | invalid_response | 贺新年串烧组曲 / The Apex Project · 190s · selected；Black and White / The Apex Project · 171s · title_mismatch；Chasing Rainbows / The Apex Project · 196s · title_mismatch；Color Rain / The Apex Project · 228s · title_mismatch；Dimension X / The Apex Project · 173s · title_mismatch |  |

**itunes:1503307707 · QQ Music** · `no_vocal_text`

输入 · 舊時廣東新年歌曲串燒 / 林德榮, 葉朝明, 劉界輝, 曾潔鈺, Joey Leong & 趙潔瑩 /  / 219.998s
清洗后 · 舊時廣東新年歌曲串燒 / 林德榮, 葉朝明, 劉界輝, 曾潔鈺, Joey Leong & 趙潔瑩 /  / 219.998s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 旧时广东新年歌曲串烧 / 曾洁钰、赵洁莹、林德荣、叶朝明、刘界辉、Joey Leong · 219s · eligible；Happy龙龙Way / 萧慧敏、颜江瀚、林德荣、颜薇恩、林震前、温慧茵 VIVIENNE、曾耀祖、Catherine凯心、黄一飞、陈薇芝、美錡等、梁祖仪、刘芷希、Jonathan 李浩菖、赖宇涵、赖淞凤、王雪晶、马嘉轩 · 220s · title_mismatch；SHARE丰年 / 萧慧敏、颜江瀚、林德荣、颜薇恩、林震前、吴家润、黄一飞、曾耀祖、叶朝明、徐凯、庄文杰、梁宝仪、温慧茵 VIVIENNE、梁祖仪 · 206s · title_mismatch；Tigrox No.1 / 林德荣 · 30s · title_mismatch；东方三十六计 / 林德荣 · 57s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 旧时广东新年歌曲串烧 / 林德荣/叶朝明/刘界辉/曾洁钰/Joey Leong/赵洁莹 · 219.997s · selected |  |
| QQ | candidate | 旧时广东新年歌曲串烧 / 林德荣/叶朝明/刘界辉/曾洁钰/Joey Leong/赵洁莹 · 219s · selected；2019无敌大串烧 / 崔铭珈 · 197s · title_mismatch；串烧 / DJ · 3984s · title_mismatch；串烧 / DJ二先生 · 114s · title_mismatch；串烧 / MC阡宇/MC梓鑫 · 175s · title_mismatch | no_vocal_text |

**itunes:1567842596 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 半世紀精彩 Medley: 大地恩情 / 奮鬥 / 射鵰英雄傳 / 風箏 / 忘盡心中情 / 青春三重奏 / 一生何求 / 金刀情俠 / 大家姐與大狂魔 / 驟雨中的陽光 (Live) / 余安安, 柳影虹, 陳秀雯, 葉振棠, 李龍基, 劉愷威, 劉雅麗, 徐小明 & 麥子傑 /  / 1052.480s
清洗后 · 半世紀精彩 Medley: 大地恩情 / 奮鬥 / 射鵰英雄傳 / 風箏 / 忘盡心中情 / 青春三重奏 / 一生何求 / 金刀情俠 / 大家姐與大狂魔 / 驟雨中的陽光 (Live) / 余安安, 柳影虹, 陳秀雯, 葉振棠, 李龍基, 劉愷威, 劉雅麗, 徐小明 & 麥子傑 /  / 1052.480s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一生何求 / 陈百强 · 281s · title_mismatch；人在旅途洒泪时 / 关正杰、余安安 · 173s · title_mismatch；倩影 / 蔡枫华 · 184s · title_mismatch；友谊之光 (Live) / 彭健新、许冠英、陈浩德、吕珊、苏珊、胡美仪、方伊琪、李丽霞、李龙基、威利、张武孝 · 259s · title_mismatch；四季歌 / 麦子杰 · 295s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一生何求 / 陈百强 · 281.826s · title_mismatch；任性 / 孙燕姿 · 227.693s · title_mismatch；爱情字典 / 孙燕姿 · 229.733s · title_mismatch；爱情字典 (Remastered) / 孙燕姿 · 230.6s · title_mismatch；爱情字典 (先听版) / 孙燕姿 · 229.733s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1585355094 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 古麗巴爾格愛情歌曲聯唱 (新疆塔吉克族音樂) / 阿布都那蘇·曼蘇爾汗, 艾克拜爾·艾比力秀 & 艾克拜爾·艾比力秀 /  / 269.452s
清洗后 · 古麗巴爾格愛情歌曲聯唱 (新疆塔吉克族音樂) / 阿布都那蘇·曼蘇爾汗, 艾克拜爾·艾比力秀 & 艾克拜爾·艾比力秀 /  / 269.452s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 古丽碧塔 / 姑丽娜尔·阿洪江+艾克拜尔·艾比力秀+阿瓦力拜克·尼夏提+艾孜木·胡西迪力+克力木·阿尤甫+瑞鸣音乐 · 179s · title_mismatch；古丽碧塔 / 沙热合曼·恰库尼、万力·卡米力、热合曼·买买提阿不扎力、那吾肉孜·吐尔孙、玛尔亚木·艾米拉、买尔达尼·卡比力、帕尼克·买买提江、阿布都那苏·曼苏尔汗 · 317s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 古丽巴尔格爱情歌曲联唱 Gulibaerge is waiting for the quartet of four love songs / 姑丽娜尔·阿洪江/阿布都那苏·曼苏尔汗/艾克拜尔·艾比力秀/阿瓦力拜克·尼夏提/克力木·阿尤甫/艾孜木·胡西迪力 · 269.479s · title_mismatch |  |
| QQ | empty | 卡拉帖肯 Kara Tieken / 瑞鸣音乐/艾克拜尔·艾比力秀/艾孜木·胡西迪力 · 306s · title_mismatch；古丽碧塔 / 姑丽娜尔·阿洪江+艾克拜尔·艾比力秀+阿瓦力拜克·尼夏提+艾孜木·胡西迪力+克力木·阿尤甫+瑞鸣音乐 · 179s · title_mismatch；古丽碧塔 Guli Bita / 瑞鸣音乐/姑丽娜尔·阿洪江/艾克拜尔·艾比力秀/阿瓦力拜克·尼夏提/艾孜木·胡西迪力/克力木·阿尤甫 · 381s · title_mismatch；叼羊的游戏 瓦勒瓦勒克克 The Game of Scrambling the Sheep  “Wale Wale Keke” / 瑞鸣音乐/艾克拜尔·艾比力秀/沙热合曼·恰库尼/艾孜木·胡西迪力/姑丽娜尔·阿洪江 · 117s · title_mismatch；坎尼朱笛 Kannizhu Flute / 瑞鸣音乐/艾克拜尔·艾比力秀/沙热合曼·恰库尼/艾孜木·胡西迪力/姑丽娜尔·阿洪江 · 236s · title_mismatch |  |

**itunes:1596436793 · NetEase Cloud Music** · `NetEase=invalid_response`

输入 · 滾石四十年金曲串燒 / 逢甲大學行銷學系 / 滾石四十年金曲串燒 - EP / 754.312s
清洗后 · 滾石四十年金曲串燒 / 逢甲大學行銷學系 / 滾石四十年金曲串燒 - EP / 754.312s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 滚石四十年金曲串烧 / 逢甲大学营销学系 · 754s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty |  |  |

**itunes:1625480475 · QQ Music** · `no_candidates`

输入 · 台灣電影金曲串燒 (feat. 點點) / Samson Wong & 辰諭 /  / 305.422s
清洗后 · 台灣電影金曲串燒 (feat. 點點) / Samson Wong & 辰諭 /  / 305.422s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 台湾电影金曲串烧 / Samson Wong、辰谕、点点 · 305s · artist_mismatch；Aku Sayang Sabah / Samson Wong、Yee Tsai Yiew、Gary Sinn、Jaclyn Chia · 213s · title_mismatch；Look Up / Samson Wong、Yun Feng · 145s · title_mismatch；Part Time Valentine / 辰諭 · 254s · title_mismatch；The Real Real Thing / Samson Wong、AFG 阿倫、Emily Cheow · 53s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 台湾电影金曲串烧 / Samson Wong/辰諭/點點 · 305.422s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1634103780 · VLC** · `qualified_candidate_lost_to_artist_mismatch`

输入 · 03 - 經典兒歌聯唱.m4a / 段麗陽 & 彭野新兒歌 /  / 184.457s
清洗后 · 經典兒歌聯唱 / 段麗陽 & 彭野新兒歌 /  / 184.457s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 经典儿歌联唱 / 段丽阳、彭野新儿歌 · 184s · eligible；经典儿歌联唱 / 段丽阳 · 184.502s · eligible；经典儿歌联唱 / 丁云汐 · 184s · artist_mismatch；经典儿歌联唱 / 儿童歌曲[主播] · 184s · artist_mismatch；经典儿歌联唱 / 儿童歌曲[主播] · 184.502s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 经典儿歌联唱 / 段丽阳lilia · 184.456s · artist_mismatch；经典儿歌联唱 / 段丽阳lilia/彭野新儿歌 · 184.456s · artist_mismatch |  |
| QQ | candidate | 经典儿歌联唱 / 段丽阳/彭野新儿歌 · 184s · selected；经典儿歌联唱 / 段丽阳/彭野新儿歌 · 184.457s · selected | lower_rank |

质量 · 无 · 有效 37 行 · 跨度 161.18s · 重叠 0 · 识别语种 zh-Hans

**itunes:1639260714 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 串燒 (Live版) / 海生 /  / 663.433s
清洗后 · 串燒 (Live版) / 海生 /  / 663.433s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 互不相欠 (Live) / 海生 · 219s · title_mismatch；凡人凡胎 (live合唱版) / 海生 · 242s · title_mismatch；带你一起去流浪 (Live) / 海生 · 217s · title_mismatch；带你一起去流浪+男人喝吧不是醉+和你一样的梦想+彻彻底底忘记你+我们还有梦 (Live) / 海生 · 663s · title_mismatch；情一动心就痛 (Live) / 海生 · 220s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Luvsic串烧.wav / Luminous夜栎 · 156.85s · title_mismatch；RU 林峯金曲串燒 / RU · 367.243s · title_mismatch；《梦醒时分》 / 羽小鍾 · 226.49s · title_mismatch；三叔 (Live版) / 纪海星 · 181.957s · title_mismatch；串烧 / 许天昱/陈旭辉-nn/单子玹/RichDD · 321.23s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1683790288 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 王寧2023抖音串燒車載DJ (Remix) / 王寧 / 王寧2023抖音串燒車載DJ - EP / 872.374s
清洗后 · 王寧2023抖音串燒車載DJ (Remix) / 王寧 / 王寧2023抖音串燒車載DJ - EP / 872.374s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 为何让我一伤再伤 / 肖雨蒙 · 284s · title_mismatch；人走了心凉了 / 陈玉建 · 236s · title_mismatch；人走了心凉了 (DJ版) / 陈玉建 · 257s · title_mismatch；刘二狗战歌 / 宁总、凯g · 346s · title_mismatch；原来你说过的话都是谎言 / 安静 · 280s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 2027车载DJ串烧 为什么我是人民 却没有人民币 / DJ酷盖 · 464.727s · title_mismatch；Wannabe (remix) / 斩红郎 · 237.792s · title_mismatch；十年人间(DJ版) / 沉默书生 · 221.953s · title_mismatch；商心慈和谢晗沫你更喜欢谁 / 南风 Linye · 10.869s · title_mismatch；戏台上头 / 雷米克斯/季夏 · 181.159s · title_mismatch |  |
| QQ | empty |  |  |

### 版本失败 · pitch_down

**itunes:1671800521 · QQ Music** · `no_candidates`

输入 · 落了白 (降調減速版) / 蔣雪兒 /  / 224.484s
清洗后 · 落了白 (降調減速版) / 蔣雪兒 /  / 224.484s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 落了白 (降调减速版) / 蒋雪儿Snow.J · 224s · artist_mismatch；落了白 / Echo.D、DJ铁柱 · 180s · title_mismatch；落了白 / Missy · 64s · title_mismatch；落了白 / moonlight · 91s · title_mismatch；落了白 / 南北绿豆 · 178s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 落了白 (降调减速版) / 蒋雪儿 · 217.782s · selected；落了白 (降调减速版) / 蒋雪儿Snow.J · 224.522s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1675194632 · Soda Music** · `identity_ambiguous`

输入 · Fool For You (降調版) / 再無那片海 / Fool For You (降調版) - Single / 157.879s
清洗后 · Fool For You (降調版) / 再無那片海 / Fool For You (降調版) - Single / 157.879s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Fool For You / 再无那片海 · 157.91s · eligible；Fool For You (降调版) / 再无那片海 · 157s · eligible；FATALITY / XXXCR3 · 143s · title_mismatch；Fool For You / Big Z.、Jackson Breit · 217s · duration_over_8s；Fool For You / CLOSE YOUR EYES · 198s · duration_over_8s | identity_ambiguous |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fool For You / Big Z/Jackson Breit · 217.13s · duration_over_8s；Fool For You / Jafunk/Nic Hanson/NanaBcool · 175.937s · duration_over_8s；Fool For You / KASTRA · 207.272s · duration_over_8s；Fool For You / Snoh Aalegra · 194.303s · duration_over_8s；Fool For You (VIP Remix) / KASTRA · 168.595s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:1687431339 · YouTube Music** · `duration_over`

输入 · -10% (0.9降調版) (Lyrics) / Duzzy & YKEY - Topic /  / 169.647s
清洗后 · -10% (0.9降調版) / Duzzy & YKEY /  / 169.647s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | -10% / Duzzy、Ykey · 173.008s · eligible；-10% (0.9降速版) / Duzzy、YKEY · 173s · eligible；-10% (0.9降调版) / Duzzy、YKEY · 154s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | -10% (抒情版) / Duzzy/YKEY · 175.727s · ambiguous_gap；-10% / Duzzy/YKEY · 154.632s · ambiguous_gap；-10% (抒情版伴奏) / Duzzy/YKEY · 175.727s · title_mismatch；0. / YKEY · 160.529s · title_mismatch；00:01 / YKEY · 184.509s · title_mismatch |  |
| QQ | empty |  |  |

质量 · 无 · 有效 42 行 · 跨度 113.64s · 重叠 0 · 识别语种 nb

**itunes:1688354503 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · 我想和你賞最美的風景 (降調版) / 潘安仁 / 我想和你賞最美的風景 (降調版) - Single / 111.724s
清洗后 · 我想和你賞最美的風景 (降調版) / 潘安仁 / 我想和你賞最美的風景 (降調版) - Single / 111.724s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 我想和你赏最美的风景 (降调版) / 潘安仁 · 111s · eligible；Viva La Vida人生万岁 / 潘安仁 · 125s · title_mismatch；We Never (DJ潘安仁版) / Hi Noise、潘安仁 · 121s · title_mismatch；人死不能复生啊 / 潘安仁 · 153s · title_mismatch；其实我也很可爱 (说唱版) / 潘安仁 · 120s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 半句再见 / 孙燕姿/马嘉 · 269.334s · title_mismatch；如果明天地球毁灭我想和你一起散步 / Aero · 244.774s · title_mismatch；平淡日子里的刺 / 宋冬野 · 226s · title_mismatch；恋恋风尘 / 程璧 · 257.786s · title_mismatch；想你 (我和你的关系) / 董唧唧/何村猪 · 239.355s · title_mismatch |  |
| QQ | invalid_response | 我想和你赏最美的风景 (降调版) / 潘安仁 · 111s · selected；和你 (我想和你赏最美的风景) / ProdbyMend · 169s · title_mismatch；和你 (我想和你赏最美的风景) / Shake9. · 190s · title_mismatch；和你 (我想和你赏最美的风景) / 夏以岛/于治RayJ · 192s · title_mismatch；和你(我想和你 赏最美的风景) / 无忧小猫 · 156s · title_mismatch |  |

**itunes:1689379843 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · 我生性愛自由 (降調版) / 潘安仁 / 我生性愛自由 (降調版) - Single / 138.750s
清洗后 · 我生性愛自由 (降調版) / 潘安仁 / 我生性愛自由 (降調版) - Single / 138.750s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 我生性爱自由 (降调版) / 潘安仁 · 138s · eligible；我生性爱自由 / 潘安仁 · 138s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Écoute Chérie / 凌晨四点半 · 174.792s · title_mismatch；你根本不懂的爱我（DJ版） / 女儿/Tycoon/小董/爱吃拼好饭/佳怡/喝乌安欢/Justfeel/天生爱浪改不了/子汐/小溪/与子同泽/Duang/Lihz./zz/William/骑着9旬老太过马路被广东性感母蟑螂撞飞/小谈谈/给我一支香烟/古城/桂桂龙 · 412.014s · title_mismatch；后来的我们无话可说 (Cover 以安) (降调版) / 借剧渡余生 · 152.415s · title_mismatch；我生性爱自由 (新版) / 闽吉 · 150.233s · title_mismatch；我生性爱自由（DJ版） / DJ铁柱 · 67.264s · title_mismatch |  |
| QQ | invalid_response | 我生性爱自由 (降调版) / 潘安仁 · 138s · selected |  |

**itunes:1696035120 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 三拜紅塵涼 (X0.9降速降調版伴奏) / 尹昔眠 /  / 176.232s
清洗后 · 三拜紅塵涼 (X0.9降速降調版伴奏) / 尹昔眠 /  / 176.232s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 三拜红尘凉 / 倪莫问、阿福Afuuu · 177s · title_mismatch；三拜红尘凉 / 尹昔眠 · 176s · title_mismatch；三拜红尘凉 / 张德伊玲 · 176s · title_mismatch；三拜红尘凉 / 挽鹤-Remix · 158s · title_mismatch；三拜红尘凉 / 草帽酱 · 186s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 三拜红尘凉 / 尹昔眠 · 176.956s · title_mismatch；三拜红尘凉 / 尹昔眠 · 196.625s · title_mismatch；三拜红尘凉 (X0.8降速降调版) / 尹昔眠 · 220.858s · title_mismatch；三拜红尘凉 (X0.9降速降调版) / 尹昔眠 · 196.205s · title_mismatch；三拜红尘凉 (伴奏) / 尹昔眠 · 176.956s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1700674669 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 怎麼就不給我一點機會 (降調版) / 潘安仁 / 怎麼就不給我一點機會 (降調版) - Single / 138.904s
清洗后 · 怎麼就不給我一點機會 (降調版) / 潘安仁 / 怎麼就不給我一點機會 (降調版) - Single / 138.904s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | A6专用曲 / 潘安仁 · 166s · title_mismatch；GG爆 / 潘安仁 · 119s · title_mismatch；Viva La Vida人生万岁 / 潘安仁 · 125s · title_mismatch；We Never (DJ潘安仁版) / Hi Noise、潘安仁 · 121s · title_mismatch；人死不能复生啊 / 潘安仁 · 153s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 不给 / 黄星瑞RA · 189.309s · title_mismatch；不给糖果就捣乱！ / M3mo · 121.525s · title_mismatch；不给钱就免谈 (interlude) / CashTrippy · 128s · title_mismatch；傲慢”#燃曲推荐 / -阿-智-阿 · 17.832s · title_mismatch；可怎么就不给我一点机会 / LYLF · 240.001s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1703985116 · Kugou Music** · `no_candidates`

输入 · 聽風說雨經過 (降調版) / 夏婉安 /  / 175.709s
清洗后 · 聽風說雨經過 (降調版) / 夏婉安 /  / 175.709s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 听风说雨经过 (降调版) / 夏婉安 · 175s · eligible；一个人 / 夏婉安 · 194s · title_mismatch；伤心的泪 / 夏婉安 · 263s · title_mismatch；别让我忘不掉 / 夏婉安、李俊杰 · 230s · title_mismatch；别让我忘不掉 / 李俊杰、夏婉安 · 230s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一个人 / 夏婉安 · 194.095s · title_mismatch；不爱又何必纠缠 (女生版) / 夏婉安 · 149.363s · title_mismatch；听风说雨经过 (DJWH版) / 夏婉安 · 313.756s · title_mismatch；听风说雨经过 (DJ水果香瓜版) / 夏婉安 · 179.724s · title_mismatch；听风说雨经过 (DJ水果香瓜版伴奏) / 夏婉安 · 179.468s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1711762111 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 這世界很美的吧 (0.96降調版) / Zyboy忠宇 / 這世界很美的吧 (變調版) - EP / 211.750s
清洗后 · 這世界很美的吧 (0.96降調版) / Zyboy忠宇 / 這世界很美的吧 (變調版) - EP / 211.750s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 02 / Zyboy忠宇 · 178s · title_mismatch；MOM / Zyboy忠宇 · 131s · title_mismatch；为你心动 / Zyboy忠宇、芬芬 · 161s · title_mismatch；光的生命 / Zyboy忠宇 · 197s · title_mismatch；在花火之下 / Zyboy忠宇 · 240s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 在花火之下 / Zyboy忠宇 · 240.865s · title_mismatch；妈的话 / Zyboy忠宇 · 149.048s · title_mismatch；妈的话 / Zyboy忠宇 · 163.964s · title_mismatch；妈的话 (DJ版) / Zyboy忠宇 · 211.907s · title_mismatch；妈的话(DJ 版) / Zyboy忠宇 · 186.48s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1714595168 · Kugou Music** · `no_candidates`

输入 · Doll (降調版) / 菲菲公主 /  / 186.410s
清洗后 · Doll (降調版) / 菲菲公主 /  / 186.410s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Doll (DJ铁柱版) / 菲菲公主（陆绮菲） · 188s · artist_mismatch；Doll (降调版) / 菲菲公主（陆绮菲） · 186s · artist_mismatch；Doll / i-dle (아이들) · 153s · duration_over_8s；Doll / 白允y · 156s · duration_over_8s；Doll / 菲菲公主（陆绮菲） · 156s · duration_over_8s |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | doll / 陈康堤 · 179.093s · artist_mismatch；Doll / Joysaaaa · 154.761s · duration_over_8s；Doll / i-dle · 153.546s · duration_over_8s；Doll / まもって！もくれん · 176.065s · duration_over_8s；Doll / 七元 · 158.095s · duration_over_8s |  |
| QQ | empty |  |  |

### 版本失败 · slowed

**itunes:1671800521 · QQ Music** · `no_candidates`

输入 · 落了白 (降調減速版) / 蔣雪兒 /  / 224.484s
清洗后 · 落了白 (降調減速版) / 蔣雪兒 /  / 224.484s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 落了白 (降调减速版) / 蒋雪儿Snow.J · 224s · artist_mismatch；落了白 / Echo.D、DJ铁柱 · 180s · title_mismatch；落了白 / Missy · 64s · title_mismatch；落了白 / moonlight · 91s · title_mismatch；落了白 / 南北绿豆 · 178s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 落了白 (降调减速版) / 蒋雪儿 · 217.782s · selected；落了白 (降调减速版) / 蒋雪儿Snow.J · 224.522s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1675194632 · Soda Music** · `identity_ambiguous`

输入 · Fool For You (降調版) / 再無那片海 / Fool For You (降調版) - Single / 157.879s
清洗后 · Fool For You (降調版) / 再無那片海 / Fool For You (降調版) - Single / 157.879s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Fool For You / 再无那片海 · 157.91s · eligible；Fool For You (降调版) / 再无那片海 · 157s · eligible；FATALITY / XXXCR3 · 143s · title_mismatch；Fool For You / Big Z.、Jackson Breit · 217s · duration_over_8s；Fool For You / CLOSE YOUR EYES · 198s · duration_over_8s | identity_ambiguous |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fool For You / Big Z/Jackson Breit · 217.13s · duration_over_8s；Fool For You / Jafunk/Nic Hanson/NanaBcool · 175.937s · duration_over_8s；Fool For You / KASTRA · 207.272s · duration_over_8s；Fool For You / Snoh Aalegra · 194.303s · duration_over_8s；Fool For You (VIP Remix) / KASTRA · 168.595s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:1687431339 · YouTube Music** · `duration_over`

输入 · -10% (0.9降調版) (Lyrics) / Duzzy & YKEY - Topic /  / 169.647s
清洗后 · -10% (0.9降調版) / Duzzy & YKEY /  / 169.647s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | -10% / Duzzy、Ykey · 173.008s · eligible；-10% (0.9降速版) / Duzzy、YKEY · 173s · eligible；-10% (0.9降调版) / Duzzy、YKEY · 154s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | -10% (抒情版) / Duzzy/YKEY · 175.727s · ambiguous_gap；-10% / Duzzy/YKEY · 154.632s · ambiguous_gap；-10% (抒情版伴奏) / Duzzy/YKEY · 175.727s · title_mismatch；0. / YKEY · 160.529s · title_mismatch；00:01 / YKEY · 184.509s · title_mismatch |  |
| QQ | empty |  |  |

质量 · 无 · 有效 42 行 · 跨度 113.64s · 重叠 0 · 识别语种 nb

**itunes:1688354503 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · 我想和你賞最美的風景 (降調版) / 潘安仁 / 我想和你賞最美的風景 (降調版) - Single / 111.724s
清洗后 · 我想和你賞最美的風景 (降調版) / 潘安仁 / 我想和你賞最美的風景 (降調版) - Single / 111.724s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 我想和你赏最美的风景 (降调版) / 潘安仁 · 111s · eligible；Viva La Vida人生万岁 / 潘安仁 · 125s · title_mismatch；We Never (DJ潘安仁版) / Hi Noise、潘安仁 · 121s · title_mismatch；人死不能复生啊 / 潘安仁 · 153s · title_mismatch；其实我也很可爱 (说唱版) / 潘安仁 · 120s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 半句再见 / 孙燕姿/马嘉 · 269.334s · title_mismatch；如果明天地球毁灭我想和你一起散步 / Aero · 244.774s · title_mismatch；平淡日子里的刺 / 宋冬野 · 226s · title_mismatch；恋恋风尘 / 程璧 · 257.786s · title_mismatch；想你 (我和你的关系) / 董唧唧/何村猪 · 239.355s · title_mismatch |  |
| QQ | invalid_response | 我想和你赏最美的风景 (降调版) / 潘安仁 · 111s · selected；和你 (我想和你赏最美的风景) / ProdbyMend · 169s · title_mismatch；和你 (我想和你赏最美的风景) / Shake9. · 190s · title_mismatch；和你 (我想和你赏最美的风景) / 夏以岛/于治RayJ · 192s · title_mismatch；和你(我想和你 赏最美的风景) / 无忧小猫 · 156s · title_mismatch |  |

**itunes:1689379843 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · 我生性愛自由 (降調版) / 潘安仁 / 我生性愛自由 (降調版) - Single / 138.750s
清洗后 · 我生性愛自由 (降調版) / 潘安仁 / 我生性愛自由 (降調版) - Single / 138.750s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 我生性爱自由 (降调版) / 潘安仁 · 138s · eligible；我生性爱自由 / 潘安仁 · 138s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Écoute Chérie / 凌晨四点半 · 174.792s · title_mismatch；你根本不懂的爱我（DJ版） / 女儿/Tycoon/小董/爱吃拼好饭/佳怡/喝乌安欢/Justfeel/天生爱浪改不了/子汐/小溪/与子同泽/Duang/Lihz./zz/William/骑着9旬老太过马路被广东性感母蟑螂撞飞/小谈谈/给我一支香烟/古城/桂桂龙 · 412.014s · title_mismatch；后来的我们无话可说 (Cover 以安) (降调版) / 借剧渡余生 · 152.415s · title_mismatch；我生性爱自由 (新版) / 闽吉 · 150.233s · title_mismatch；我生性爱自由（DJ版） / DJ铁柱 · 67.264s · title_mismatch |  |
| QQ | invalid_response | 我生性爱自由 (降调版) / 潘安仁 · 138s · selected |  |

**itunes:1696035120 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 三拜紅塵涼 (X0.9降速降調版伴奏) / 尹昔眠 /  / 176.232s
清洗后 · 三拜紅塵涼 (X0.9降速降調版伴奏) / 尹昔眠 /  / 176.232s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 三拜红尘凉 / 倪莫问、阿福Afuuu · 177s · title_mismatch；三拜红尘凉 / 尹昔眠 · 176s · title_mismatch；三拜红尘凉 / 张德伊玲 · 176s · title_mismatch；三拜红尘凉 / 挽鹤-Remix · 158s · title_mismatch；三拜红尘凉 / 草帽酱 · 186s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 三拜红尘凉 / 尹昔眠 · 176.956s · title_mismatch；三拜红尘凉 / 尹昔眠 · 196.625s · title_mismatch；三拜红尘凉 (X0.8降速降调版) / 尹昔眠 · 220.858s · title_mismatch；三拜红尘凉 (X0.9降速降调版) / 尹昔眠 · 196.205s · title_mismatch；三拜红尘凉 (伴奏) / 尹昔眠 · 176.956s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1700674669 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 怎麼就不給我一點機會 (降調版) / 潘安仁 / 怎麼就不給我一點機會 (降調版) - Single / 138.904s
清洗后 · 怎麼就不給我一點機會 (降調版) / 潘安仁 / 怎麼就不給我一點機會 (降調版) - Single / 138.904s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | A6专用曲 / 潘安仁 · 166s · title_mismatch；GG爆 / 潘安仁 · 119s · title_mismatch；Viva La Vida人生万岁 / 潘安仁 · 125s · title_mismatch；We Never (DJ潘安仁版) / Hi Noise、潘安仁 · 121s · title_mismatch；人死不能复生啊 / 潘安仁 · 153s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 不给 / 黄星瑞RA · 189.309s · title_mismatch；不给糖果就捣乱！ / M3mo · 121.525s · title_mismatch；不给钱就免谈 (interlude) / CashTrippy · 128s · title_mismatch；傲慢”#燃曲推荐 / -阿-智-阿 · 17.832s · title_mismatch；可怎么就不给我一点机会 / LYLF · 240.001s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1703985116 · Kugou Music** · `no_candidates`

输入 · 聽風說雨經過 (降調版) / 夏婉安 /  / 175.709s
清洗后 · 聽風說雨經過 (降調版) / 夏婉安 /  / 175.709s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 听风说雨经过 (降调版) / 夏婉安 · 175s · eligible；一个人 / 夏婉安 · 194s · title_mismatch；伤心的泪 / 夏婉安 · 263s · title_mismatch；别让我忘不掉 / 夏婉安、李俊杰 · 230s · title_mismatch；别让我忘不掉 / 李俊杰、夏婉安 · 230s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 一个人 / 夏婉安 · 194.095s · title_mismatch；不爱又何必纠缠 (女生版) / 夏婉安 · 149.363s · title_mismatch；听风说雨经过 (DJWH版) / 夏婉安 · 313.756s · title_mismatch；听风说雨经过 (DJ水果香瓜版) / 夏婉安 · 179.724s · title_mismatch；听风说雨经过 (DJ水果香瓜版伴奏) / 夏婉安 · 179.468s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1711762111 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 這世界很美的吧 (0.96降調版) / Zyboy忠宇 / 這世界很美的吧 (變調版) - EP / 211.750s
清洗后 · 這世界很美的吧 (0.96降調版) / Zyboy忠宇 / 這世界很美的吧 (變調版) - EP / 211.750s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 02 / Zyboy忠宇 · 178s · title_mismatch；MOM / Zyboy忠宇 · 131s · title_mismatch；为你心动 / Zyboy忠宇、芬芬 · 161s · title_mismatch；光的生命 / Zyboy忠宇 · 197s · title_mismatch；在花火之下 / Zyboy忠宇 · 240s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 在花火之下 / Zyboy忠宇 · 240.865s · title_mismatch；妈的话 / Zyboy忠宇 · 149.048s · title_mismatch；妈的话 / Zyboy忠宇 · 163.964s · title_mismatch；妈的话 (DJ版) / Zyboy忠宇 · 211.907s · title_mismatch；妈的话(DJ 版) / Zyboy忠宇 · 186.48s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1714595168 · Kugou Music** · `no_candidates`

输入 · Doll (降調版) / 菲菲公主 /  / 186.410s
清洗后 · Doll (降調版) / 菲菲公主 /  / 186.410s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Doll (DJ铁柱版) / 菲菲公主（陆绮菲） · 188s · artist_mismatch；Doll (降调版) / 菲菲公主（陆绮菲） · 186s · artist_mismatch；Doll / i-dle (아이들) · 153s · duration_over_8s；Doll / 白允y · 156s · duration_over_8s；Doll / 菲菲公主（陆绮菲） · 156s · duration_over_8s |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | doll / 陈康堤 · 179.093s · artist_mismatch；Doll / Joysaaaa · 154.761s · duration_over_8s；Doll / i-dle · 153.546s · duration_over_8s；Doll / まもって！もくれん · 176.065s · duration_over_8s；Doll / 七元 · 158.095s · duration_over_8s |  |
| QQ | empty |  |  |

### 版本失败 · speed_edit

**itunes:1574327987 · NetEase Cloud Music** · `no_candidates`

输入 · S T a Y Slowed/Reverb / Avlon / S T a Y Slowed/Reverb - Single / 274.876s
清洗后 · S T a Y Slowed/Reverb / Avlon / S T a Y Slowed/Reverb - Single / 274.876s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | S T A Y / Arthyr · 259s · title_mismatch；S T A Y / Deloha · 257s · title_mismatch；S T A Y / MODUS DEEP · 465s · title_mismatch；S T A Y / Radiant Søn · 186s · title_mismatch；S T A Y / Radiant Søn · 201s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Hans Zimmer S T A Y - Slowed + Reverb / Cream · 314.383s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1599310258 · YouTube Music** · `identity_ambiguous`

输入 · Super Idol (Slowed Reverb) / Beansprout Drip - Topic / Super Idol (Slowed Reverb) [Slowed Reverb] - Single / 167.903s
清洗后 · Super Idol (Slowed Reverb) / Beansprout Drip / Super Idol (Slowed Reverb) [Slowed Reverb] - Single / 167.903s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | SUPER IDOL (Explicit) / MLA™、LASS0、tazpunched · 310s · title_mismatch；Super Idol / Beansprout Drip · 152s · title_mismatch；Super Idol / GuiKataje · 164s · title_mismatch；Super Idol / Kompositor、Noel Mahinay · 194s · title_mismatch；Super Idol / MixeA · 147s · title_mismatch |  |
| LRCLIB | candidate | Super Idol (Slowed Reverb) / Beansprout Drip · 153s · selected | identity_ambiguous |
| LRCMux | empty |  |  |
| NetEase | empty | Super Idol (Slowed Reverb) / Beansprout Drip · 152.946s · selected；Super Idol (Slow Remix) / zero two · 119.066s · title_mismatch |  |
| QQ | empty | Super Idol (Slowed Reverb) / Beansprout Drip · 152s · selected；Super Idol(Slowed Reverb) / Beansprout Drip · 152s · same_recording_duplicate；Bunny girl Senpai Drill / Beansprout Drip · 108s · title_mismatch；WTF she just called me mullet daddy / Beansprout Drip · 74s · title_mismatch |  |

**itunes:1600242706 · QQ Music** · `no_candidates`

输入 · Slowed Reverb / 8D Billie /  / 319.758s
清洗后 · Slowed Reverb / 8D Billie /  / 319.758s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Slowed Reverb / 8D Billie · 319s · eligible；0_0 / ilyhiryu · 283s · title_mismatch；BIRDS OF A FEATHER / Billie Eilish · 210s · title_mismatch；I Dont Wanna Be You Anymore (Enether slowed+reverb版) / Billie Eilish · 216s · title_mismatch；Lost Soul / Nbsplv · 240s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Slowed Reverb / 8D Billie · 319.758s · selected；Billie Jean (Slowed + Reverb) / Slowed Tunes/8D Tunes · 224.645s · title_mismatch；Billie Jean (slowed + reverb) [feat. Veronica Bravo, lost. & Pop Mage] / Slow Mage/8D Tunes/Veronica Bravo/Lost./Pop Mage · 203.598s · title_mismatch；Slowed / Anyelo · 179.58s · title_mismatch；Slowed / DJ-ShaNo · 162.025s · title_mismatch |  |
| QQ | empty | Slowed + Reverb / 阿峰Mix · 319.758s · artist_mismatch；slowed + reverb / 404Hz/Six Teen · 319.758s · artist_mismatch；Killers from the Northside / slowed + reverb songs/slowed songs/Vulkaanic · 319.758s · title_mismatch；house of memories - slowed + reverb / slowed + reverb tazzy/Sad Songs/Tazzy · 319.758s · title_mismatch |  |

**itunes:1600242782 · NetEase Cloud Music** · `no_candidates`

输入 · Slowed Reverb / 8D Path / 8D Aesthetic Music - Early Morning Collection for Studying & Reading / 247.602s
清洗后 · Slowed Reverb / 8D Path / 8D Aesthetic Music - Early Morning Collection for Studying & Reading / 247.602s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Slowed Reverb / 8D Path · 247s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Slowed Reverb / 8D Path · 247.602s · selected |  |
| QQ | empty | Slowed + Reverb / 阿峰Mix · 247.602s · artist_mismatch；slowed + reverb / 404Hz/Six Teen · 247.602s · artist_mismatch；Killers from the Northside / slowed + reverb songs/slowed songs/Vulkaanic · 247.602s · title_mismatch；house of memories - slowed + reverb / slowed + reverb tazzy/Sad Songs/Tazzy · 247.602s · title_mismatch |  |

**itunes:1600243389 · Kugou Music** · `no_candidates`

输入 · Slowed Reverb / 8D Trick /  / 263.325s
清洗后 · Slowed Reverb / 8D Trick /  / 263.325s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Slowed Reverb / 8D Trick · 263s · eligible；0_0 / Andree Son、еяхат музыка、Kaelthyr · 121s · title_mismatch；0_0 / ilyhiryu · 283s · title_mismatch；Alone / Dj Valka · 305s · title_mismatch；Dead Inside / АДЛИН · 168s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Slowed Reverb / 8D Trick · 263.324s · selected |  |
| QQ | empty | Slowed + Reverb / 阿峰Mix · 263.325s · artist_mismatch；slowed + reverb / 404Hz/Six Teen · 263.325s · artist_mismatch；Killers from the Northside / slowed + reverb songs/slowed songs/Vulkaanic · 263.325s · title_mismatch；house of memories - slowed + reverb / slowed + reverb tazzy/Sad Songs/Tazzy · 263.325s · title_mismatch |  |

**itunes:1615334560 · NetEase Cloud Music** · `instrumental_recording`

输入 · snowfall (Slowed + Reverb) / Øneheart & reidenshi / snowfall (Slowed + Reverb) - Single / 150.661s
清洗后 · snowfall (Slowed + Reverb) / Øneheart & reidenshi / snowfall (Slowed + Reverb) - Single / 150.661s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | snowfall (Slowed + Reverb) / Øneheart、reidenshi · 150s · eligible；I Don't Wanna Live a Life / Fy.n、4_life · 98s · title_mismatch；SNOWFALL / 弗洛.文尔 · 139s · title_mismatch；SNOWFALL (Explicit) / 弗洛.文尔 · 111s · title_mismatch；Snowfall / HFHW · 105s · title_mismatch |  |
| LRCLIB | empty | snowfall (slowed + reverb) / Øneheart & reidenshi · 搜索候选；snowfall (slowed + reverb) / Øneheart & reidenshi · 搜索候选；snowfall (Slowed   Reverb) / Øneheart • reidenshi · 搜索候选；snowfall (Slowed + Reverb) / Øneheart & reidenshi · 搜索候选；snowfall (Slowed + Reverb) / Øneheart, reidenshi · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | candidate | snowfall (Slowed + Reverb) / Øneheart/reidenshi · 150.66s · selected | instrumental_recording |
| QQ | empty | snowfall (Slowed + Reverb) / Øneheart/reidenshi · 150s · selected；snowfall (Slowed + Reverb) / Øneheart/reidenshi · 150.661s · selected |  |

**itunes:1641545005 · YouTube Music** · `no_candidates`

输入 · Mary On A Cross (slowed + reverb) (Official Audio) / Ghost / Mary On A Cross (slowed + reverb) - Single / 289.783s
清洗后 · Mary On A Cross (slowed + reverb) / Ghost / Mary On A Cross (slowed + reverb) - Single / 289.783s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Mary On A Cross (slowed + reverb) / Ghost · 274s · eligible；Mary on a cross - slowed + reverb / Velocite · 288s · artist_mismatch；mary on a cross (slowed + reverb) / BadKarma · 292s · artist_mismatch；Mary On A Cross / Ghost · 244s · title_mismatch；Mary On A Cross / Ghost · 274s · title_mismatch |  |
| LRCLIB | empty | Mary on a Cross (slowed + reverb) / Ghost · 284s · eligible；Mary On A Cross (slowed   reverb) / Ghost · 274s · eligible；Mary On A Cross (slowed + reverb) / Ghost · 274s · eligible；Mary On A Cross (slowed + reverb) / Ghost · 274.783s · eligible；Mary On A Cross (slowed + reverb) / Ghost · 275s · eligible |  |
| LRCMux | empty | Mary On A Cross (Live at the Forum / 2023) / Ghost · 292s · title_mismatch |  |
| NetEase | empty | Mary On A Cross (slowed + reverb) / Ghost B.C. · 274.783s · artist_mismatch；Mary On A Cross / Ghost B.C. · 244.804s · title_mismatch；Mary On A Cross (Live at the Forum / 2023) / Ghost B.C. · 298.504s · title_mismatch；Mary On A Cross (Live from Mexico City) / Ghost B.C. · 293.564s · title_mismatch；Mary On A Cross (Slowed + Reverb) / Slowed Audios · 154.671s · duration_over_8s |  |
| QQ | empty |  |  |

**itunes:1676667300 · QQ Music** · `no_candidates`

输入 · Telepatía (Slowed Reverb) [Que Se Podría Hacer el Amor por Telepatía] / Farizki /  / 152.514s
清洗后 · Telepatía (Slowed Reverb) [Que Se Podría Hacer el Amor por Telepatía] / Farizki /  / 152.514s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Telepatia (Slowed Reverb) - Que Se Podría Hacer el Amor por Telepatía / Farizki · 152s · eligible；TELEPATIA / Charles Luis、Pinto Picasso、Dimelo Cupido · 238s · title_mismatch；TELEPATÍA / Panea · 261s · title_mismatch；Telepatia / Cesar Cezar · 166s · title_mismatch；Telepatia / Tam Bros、Zayro Vibe · 180s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Telepatía(Slowed) / Ryugan/Lrozen · 195.442s · title_mismatch；telepatía (Slowed + Reverb) / Aesthetic Future · 124.5s · title_mismatch；telepatía (Slowed + Reverb) / Lofitopía · 118.208s · title_mismatch；telepatía (slowed + reverb) / MSiC · 200.698s · title_mismatch；telepatía (slowed + reverb) / z e r o t o n i n · 188.27s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1676667572 · QQ Music** · `QQ=invalid_response`

输入 · Dancin' (Slowed Reverb) - Dancin' Is What to Do / Farizki /  / 232.837s
清洗后 · Dancin' (Slowed Reverb) - Dancin' Is What to Do / Farizki /  / 232.837s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Dancin' (Slowed Reverb) - Dancin' Is What to Do / Farizki · 232s · eligible；Bad Influence / Farizki · 189s · title_mismatch；Dancin / Hiko · 78s · title_mismatch；Dancin Is What to Do (Explicit) / Jaye Augustine · 76s · title_mismatch；Dancin Is What to Do (Remix) / DJ Fronteo · 76s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Dancin' (Slowed Reverb) - Dancin' Is What to Do / Farizki · 232.836s · selected；DANCIN (SLOWED) / MSiC · 292.806s · title_mismatch；DANCIN(Slowed) / Ronliee · 292.806s · title_mismatch；Dancin (Slowed + Reverb) / Hetal · 320.458s · title_mismatch；Dancin (Slowed) / Aarron Smith · 255.175s · title_mismatch |  |
| QQ | invalid_response | Dancin' (Slowed Reverb) - Dancin' Is What to Do / Farizki · 232s · selected；Coffin Dance / Farizki · 135s · title_mismatch；Creature 5% Tint / Farizki/Ahmad Fariz Rizki · 131s · title_mismatch；Die for You Sped Up / Farizki · 217s · title_mismatch；Eyes Blue Or Brown Can't Remember (Lo-fi Remix\|Explicit) / Farizki · 217s · title_mismatch |  |

**itunes:1677209952 · NetEase Cloud Music** · `no_candidates`

输入 · Toxic (Slowed Reverb) - All My Friends Are Toxic, All Ambitionless / Farizki / Toxic (Slowed Reverb) - All My Friends Are Toxic, All Ambitionless - Single / 193.471s
清洗后 · Toxic (Slowed Reverb) - All My Friends Are Toxic, All Ambitionless / Farizki / Toxic (Slowed Reverb) - All My Friends Are Toxic, All Ambitionless - Single / 193.471s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Toxic (Slowed Reverb) - All My Friends Are Toxic, All Ambitionless / Farizki · 193s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Toxic (Slowed Reverb) - All My Friends Are Toxic, All Ambitionless / Farizki · 193.471s · selected |  |
| QQ | empty |  |  |

### 质量 · suspected_wrong_language

**itunes:1083577413 · Kugou Music** · `compatible_metadata`

输入 · Sunshine / MALIQ & D'Essentials /  / 262.387s
清洗后 · Sunshine / MALIQ & D'Essentials /  / 262.387s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Don't Stop Movin' / s club · 233s · title_mismatch；Kabar Gembira / MALIQ & D'Essentials · 282s · title_mismatch；Life Is Madness / MALIQ & D'Essentials · 212s · title_mismatch；Like I Love You / R.I.O. · 202s · title_mismatch；Lucu Juga Ya / MALIQ & D'Essentials · 225s · title_mismatch |  |
| LRCLIB | candidate | Sunshine / MALIQ & D'Essentials · 262s · selected；Sunshine / Maliq, d'Essentials · 4s · duration_over_8s | lower_rank |
| LRCMux | candidate | Sunshine / Maliq & d'Essentials · 262s · eligible |  |
| NetEase | empty | Sunshine / Maliq & d'Essentials · 262.386s · selected；SUNSHINE / THE BAWDIES · 257.8s · artist_mismatch；SUNSHINE / MINMI旻觅 · 300.669s · duration_over_8s；SunShine / sympathy · 248.384s · duration_over_8s；Sunshine / PCHY · 227.996s · duration_over_8s |  |
| QQ | empty | Sunshine / OneRepublic · 262.387s · artist_mismatch；Dia / MALIQ & D'Essentials · 263s · title_mismatch；Itu Adanya / MALIQ & D'Essentials · 261s · title_mismatch；Kita Bikin Romantis / MALIQ & D'Essentials · 236s · title_mismatch；Liil Thing / MALIQ & D'Essentials · 225s · title_mismatch |  |

质量 · suspected_wrong_language · 有效 69 行 · 跨度 254.23s · 重叠 0 · 识别语种 en

**itunes:1083577420 · YouTube Music** · `compatible_metadata`

输入 · MALIQ & D'Essentials - R U in D Mood [4K] / MALIQ & D'Essentials /  / 277.613s
清洗后 · R U in D Mood / MALIQ & D'Essentials /  / 277.613s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | R U in d Mood / Maliq、D'Essentials · 278s · eligible；R U in D Mood / maliq & d'essentials · 262s · eligible；Arah Labuh / MALIQ & D'Essentials · 288s · title_mismatch；Begini Begitu / MALIQ & D'Essentials · 188s · title_mismatch；Blow My Mind / maliq & d'essentials · 278.308s · title_mismatch |  |
| LRCLIB | candidate | R U in D Mood / Maliq & d'Essentials · 263s · selected | lower_rank |
| LRCMux | candidate | R U in D Mood / Maliq & d'Essentials · 262s · eligible |  |
| NetEase | empty | R U in D Mood / Maliq & d'Essentials · 262.613s · selected；MOOD / LUCKY TAPES · 267.8s · title_mismatch；Mood / 24kGoldn/iann dior · 140.596s · title_mismatch；Mood / DJINHO · 149.095s · title_mismatch；Mood / Dmartinpro · 195.866s · title_mismatch |  |
| QQ | empty |  |  |

质量 · suspected_wrong_language · 有效 27 行 · 跨度 93.53s · 重叠 0 · 识别语种 en

**itunes:1083577724 · QQ Music** · `compatible_metadata`

输入 · Blow My Mind / MALIQ & D'Essentials /  / 278.280s
清洗后 · Blow My Mind / MALIQ & D'Essentials /  / 278.280s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Blow My Mind / maliq & d'essentials · 278s · eligible；Blow My Mind / maliq & d'essentials · 278.308s · eligible；Blow My Mind / Maliq & D'essentials · 283s · eligible；Bad idea / Shiloh Dynasty、VNI. · 106s · title_mismatch；Bad idea / Shiloh Dynasty、VNI. · 125s · title_mismatch |  |
| LRCLIB | candidate | Blow My Mind / Maliq & d'Essentials · 278s · selected；Blow My Mind (Merit in Motion Mix) / MALIQ & D'Essentials · 349.204s · title_mismatch；Blow My Mind (Merit in Motion mix) / Maliq & D'Essentials · 349.181s · title_mismatch；Blow My Mind (Motion Mix) / Maliq & d'Essentials · 349s · title_mismatch | lower_rank |
| LRCMux | candidate | Blow My Mind / Maliq & d'Essentials · 278s · eligible | lower_rank |
| NetEase | empty | Blow My Mind / Maliq & d'Essentials · 278.28s · selected；Blow My Mind / 3R2 · 137.156s · duration_over_8s；Blow My Mind / DaVido/Chris Brown · 199.227s · duration_over_8s；Blow My Mind / Gustavo Mota · 165.23s · duration_over_8s；Blow My Mind / Jochen Miller · 205.454s · duration_over_8s |  |
| QQ | empty | Blow My Mind / MALIQ & D'Essentials · 278s · ambiguous_gap；Blow My Mind / Maliq & D'essentials · 283s · ambiguous_gap；Blow My Mind / NCT 127 · 278.28s · artist_mismatch；Blow My Mind / Pink Panda/Nadim/AmeliaCee · 278.28s · artist_mismatch；Blow My Mind / Robyn · 278.28s · artist_mismatch |  |

质量 · suspected_wrong_language · 有效 69 行 · 跨度 263.85s · 重叠 0 · 识别语种 en

**itunes:1457557389 · NetEase Cloud Music** · `compatible_metadata`

输入 · —star. / Nadin Amizah / —star. - Single / 153.885s
清洗后 · —star. / Nadin Amizah / —star. - Single / 153.885s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Amarah / Nadin Amizah · 253s · title_mismatch；Berpayung Tuhan / Nadin Amizah · 297s · title_mismatch；Bertaut (Explicit) / Nadin Amizah · 370s · title_mismatch；Di Akhir Perang / Nadin Amizah · 267s · title_mismatch；Ditemukan Sebuah Bangkai / Nadin Amizah · 286s · title_mismatch |  |
| LRCLIB | candidate | —star. / Nadin Amizah · 154s · selected |  |
| LRCMux | candidate | —star. / Nadin Amizah · 153s · eligible | resolver_metadata_unverified |
| NetEase | empty | —star. / Nadin Amizah · 153.885s · selected |  |
| QQ | empty |  |  |

质量 · suspected_wrong_language · 有效 21 行 · 跨度 101.99s · 重叠 0 · 识别语种 en

**itunes:1457557392 · NetEase Cloud Music** · `compatible_metadata`

输入 · —star. (stripped down) / Nadin Amizah / —star. - Single / 95.468s
清洗后 · —star. (stripped down) / Nadin Amizah / —star. - Single / 95.468s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | —star. (stripped down) / Nadin Amizah · 95s · eligible |  |
| LRCLIB | candidate | —star. (stripped down) / Nadin Amizah · 95s · eligible；—star. - stripped down / Nadin Amizah · 95s · selected |  |
| LRCMux | candidate | —star. (stripped down) / Nadin Amizah · 95s · eligible | timeline_out_of_recording |
| NetEase | empty | —star. (stripped down) / Nadin Amizah · 95.468s · selected |  |
| QQ | empty |  |  |

质量 · suspected_wrong_language · 有效 21 行 · 跨度 89.22s · 重叠 0 · 识别语种 en

**itunes:1481804444 · NetEase Cloud Music** · `compatible_metadata`

输入 · Untuk Apa / Untuk Apa? / Hindia / Menari Dengan Bayangan / 378.514s
清洗后 · Untuk Apa / Untuk Apa? / Hindia / Menari Dengan Bayangan / 378.514s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Untuk Apa / Untuk Apa? / Hindia · 378s · eligible；Untuk Apa / Untuk Apa? / Hindia · 378.54s · eligible | lower_rank |
| LRCLIB | candidate | Untuk Apa / Untuk Apa? / Hindia · 379s · selected | lower_rank |
| LRCMux | candidate | Untuk Apa / Untuk Apa? / Hindia · 378s · eligible | lower_rank |
| NetEase | candidate | Untuk Apa / Untuk Apa? / Hindia · 378.513s · selected |  |
| QQ | candidate | Untuk Apa / Untuk Apa? / Hindia · 378s · selected | lower_rank |

质量 · suspected_wrong_language · 有效 67 行 · 跨度 366.65s · 重叠 0 · 识别语种 en

**itunes:1512860747 · NetEase Cloud Music** · `compatible_metadata`

输入 · Intro / Nadin Amizah / Selamat Ulang Tahun / 99.877s
清洗后 · Intro / Nadin Amizah / Selamat Ulang Tahun / 99.877s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Intro / Nadin Amizah · 99s · eligible |  |
| LRCLIB | candidate | Intro / Nadin Amizah · 100s · selected |  |
| LRCMux | candidate | Intro / Nadin Amizah · 99s · eligible | resolver_metadata_unverified |
| NetEase | empty | Intro / Nadin Amizah · 99.877s · selected |  |
| QQ | invalid_response | Intro / Nadin Amizah · 99s · selected |  |

质量 · suspected_wrong_language · 有效 9 行 · 跨度 58.42s · 重叠 0 · 识别语种 en

**itunes:1539245040 · QQ Music** · `compatible_metadata`

输入 · Reflection (From "Mulan") / Yura Yunita, SIVIA, Agatha Pricilla & Nadin Amizah /  / 223.479s
清洗后 · Reflection (From "Mulan") / Yura Yunita, SIVIA, Agatha Pricilla & Nadin Amizah /  / 223.479s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Reflection (From "Mulan") / Cartoon Rainbow · 220s · artist_mismatch；Reflection / David Deyl、Symfonický Orchestr Českého Rozhlasu · 221s · title_mismatch；Reflection / Haichao Jiang · 196s · title_mismatch；Reflection / Job Covers · 287s · title_mismatch；Reflection / Just Disney · 112s · title_mismatch |  |
| LRCLIB | candidate | Reflection - From "Mulan" / Yura Yunita feat. SIVIA, Agatha Pricilla & Nadin Amizah · 223s · eligible；Reflection - From "Mulan" / Yura Yunita, SIVIA, Agatha Pricilla, Nadin Amizah · 223s · selected |  |
| LRCMux | empty |  |  |
| NetEase | empty | Reflection (From "Mulan") / Steven Current · 224s · artist_mismatch；Reflection (From "Mulan") / Cover Kid · 177.528s · duration_over_8s；Reflection (From "Mulan") / John McClung · 212.459s · duration_over_8s；Reflection (From "Mulan") / Just Disney · 112.815s · duration_over_8s；Reflection (From "Mulan") / Lea Salonga · 146.04s · duration_over_8s |  |
| QQ | empty |  |  |

质量 · suspected_wrong_language · 有效 41 行 · 跨度 187.19s · 重叠 0 · 识别语种 en

**itunes:1627511047 · NetEase Cloud Music** · `compatible_metadata`

输入 · Vaya Con Dios / Pee Wee Gaskins & Hindia / Vaya Con Dios - Single / 244.114s
清洗后 · Vaya Con Dios / Pee Wee Gaskins & Hindia / Vaya Con Dios - Single / 244.114s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Vaya Con Dios / Pee Wee Gaskins、Hindia · 244s · eligible；Vaya Con Dios / Pee Wee Gaskins、Hindia · 244.166s · eligible |  |
| LRCLIB | candidate | Vaya Con Dios / Pee Wee Gaskins, Hindia · 244s · selected | lower_rank |
| LRCMux | empty | Vaya Con Dios / Pee Wee Gaskins · 244s · artist_mismatch |  |
| NetEase | empty | Vaya Con Dios / Pee Wee Gaskins/Hindia · 244.114s · selected |  |
| QQ | empty | Vaya con Dios / Nat King Cole · 244.114s · artist_mismatch |  |

质量 · suspected_wrong_language · 有效 53 行 · 跨度 209.44s · 重叠 0 · 识别语种 en

**itunes:1686468044 · NetEase Cloud Music** · `compatible_metadata`

输入 · Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) / Weird Genius, Lyodra, Tiara Andini & Ziva Magnolya / Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) - Single / 203.300s
清洗后 · Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) / Weird Genius, Lyodra, Tiara Andini & Ziva Magnolya / Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) - Single / 203.300s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) / Weird Genius、Lyodra、Tiara Andini、Ziva Magnolya、FIFA Sound · 203s · artist_mismatch；Glorious / Weird Genius、Lyodra、Tiara Andini、Ziva Magnolya、FIFA Sound · 203s · title_mismatch；Glorious The Remix (The Official Song of FIFA U-17 World Cup Indonesia 2023™) / Weird Genius、Lyodra、Tiara Andini、Ziva Magnolya、FIFA Sound · 199s · title_mismatch |  |
| LRCLIB | candidate | Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) / Weird Genius, Lyodra, Tiara Andini, Ziva Magnolya · 203s · selected | lower_rank |
| LRCMux | empty | Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) / Weird Genius · 203s · artist_mismatch |  |
| NetEase | candidate | Glorious (The Official Song of FIFA U-20 World Cup Argentina 2023™) / Weird Genius/Lyodra/Tiara Andini/Ziva Magnolya · 203.3s · selected |  |
| QQ | empty |  |  |

质量 · suspected_wrong_language · 有效 48 行 · 跨度 186.39s · 重叠 0 · 识别语种 en

### 质量 · timeline_order_or_overlap

**itunes:1019381096 · NetEase Cloud Music** · `compatible_metadata`

输入 · New Thang (Some Blonde DJ Remix) / Redfoo / New Thang (Some Blonde DJ Remix) - Single / 292.117s
清洗后 · New Thang (Some Blonde DJ Remix) / Redfoo / New Thang (Some Blonde DJ Remix) - Single / 292.117s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | New Thang (Some Blonde DJ Remix) / Redfoo · 292s · eligible；New Thang / Redfoo · 292.153s · version_mismatch |  |
| LRCLIB | empty | New Thang - Some Blonde DJ Remix / Redfoo · 搜索候选 |  |
| LRCMux | candidate | New Thang (Some Blonde DJ Remix) / Redfoo · 292s · eligible | resolver_metadata_unverified |
| NetEase | candidate | New Thang (Some Blonde DJ Remix) / Redfoo · 292.117s · selected |  |
| QQ | empty |  |  |

质量 · timeline_order_or_overlap · 有效 60 行 · 跨度 237.66s · 重叠 0 · 识别语种 en

**itunes:1120953365 · foobar2000** · `compatible_metadata`

输入 · Japanese Breakfast - The Woman That Loves You.mp3 /  /  / 144.678s
清洗后 · The Woman That Loves You / Japanese Breakfast /  / 144.678s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | The Woman That Loves You / Japanese Breakfast · 144s · eligible；The Woman That Loves You / Japanese Breakfast · 144.004s · eligible；The Woman That Loves You / Japanese Breakfast · 144.718s · eligible；Be Sweet / Japanese Breakfast · 195s · title_mismatch；Everybody Wants to Love You / Japanese Breakfast · 132s · title_mismatch | lower_rank |
| LRCLIB | candidate | The Woman That Loves You / Japanese Breakfast · 145s · selected；The Woman That Loves You / Japanese Breakfast · 122s · duration_over_8s；The Woman That Loves You / Japanese Breakfast · 122.181s · duration_over_8s；The Woman That Loves You / Japanese Breakfast · 122.226s · duration_over_8s；The Woman That Loves You / Japanese Breakfast · 134.919s · duration_over_8s | lower_rank |
| LRCMux | candidate | The Woman That Loves You / Japanese Breakfast · 144s · eligible | lower_rank |
| NetEase | candidate | The Woman That Loves You / Japanese Breakfast · 144s · same_recording_duplicate；The Woman That Loves You / Japanese Breakfast · 144.677s · selected；Good Man, Bad Timing / Jo Ann Farmer · 238.699s · title_mismatch；The Woman That Little Girl Became / Janaya Page · 377.56s · title_mismatch；The Woman That Loves The Breakthrough / Michel Montecrossa and The Chosen Few · 219.199s · title_mismatch |  |
| QQ | candidate | The Woman That Loves You / Japanese Breakfast · 144s · selected；Be Sweet / Japanese Breakfast · 195s · title_mismatch；Everybody Wants to Love You / Japanese Breakfast · 132s · title_mismatch；Kokomo, IN / Japanese Breakfast · 218s · title_mismatch；Main Menu / Japanese Breakfast · 64s · title_mismatch | lower_rank |

质量 · timeline_order_or_overlap · 有效 18 行 · 跨度 91.98s · 重叠 0 · 识别语种 en

**itunes:1324963360 · NetEase Cloud Music** · `compatible_metadata`

输入 · 不需要知道 (電視劇《我的男孩》片尾曲) / 韋禮安 / 不需要知道 (電視劇《我的男孩》片尾曲) - Single / 275.573s
清洗后 · 不需要知道 (電視劇《我的男孩》片尾曲) / 韋禮安 / 不需要知道 (電視劇《我的男孩》片尾曲) - Single / 275.573s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 不需要知道 / 韦礼安 · 275s · eligible | lower_rank |
| LRCLIB | empty | 不需要知道-電視劇《我的男孩》片尾曲 / 韋禮安 · 275s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 不需要知道 / 韦礼安 · 275.573s · selected |  |
| QQ | candidate | 不需要知道 / 韦礼安 · 275s · selected；不需要知道 / 韦礼安 · 275.573s · selected | lower_rank |

质量 · timeline_order_or_overlap · 有效 50 行 · 跨度 248.61s · 重叠 0 · 识别语种 zh-Hans

**itunes:1492508301 · NetEase Cloud Music** · `compatible_metadata`

输入 · Đâu Chỉ Riêng Em / Mỹ Tâm / Tâm 9 / 234.120s
清洗后 · Đâu Chỉ Riêng Em / Mỹ Tâm / Tâm 9 / 234.120s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Đâu Chỉ Riêng Em / Mỹ Tâm · 234s · eligible；Đâu Chỉ Riêng Em / Mỹ Tâm · 234.161s · eligible | lower_rank |
| LRCLIB | candidate | Đâu Chỉ Riêng Em / Mỹ Tâm · 234s · selected；Đâu Chỉ Riêng Em / Mỹ Tâm · 236.106s · eligible | lower_rank |
| LRCMux | candidate | Đâu Chỉ Riêng Em / My Tam · 234s · eligible | lower_rank |
| NetEase | candidate | Đâu Chỉ Riêng 'Em / Mỹ Tâm · 234.12s · selected |  |
| QQ | candidate | Đâu Chỉ Riêng Em / Mỹ Tâm · 234s · selected | lower_rank |

质量 · timeline_order_or_overlap · 有效 40 行 · 跨度 211.15s · 重叠 0 · 识别语种 vi

**itunes:1566320170 · Soda Music** · `compatible_metadata`

输入 · 妄想税 (feat. 初音ミク) / DECO*27 / Conti New / 216.539s
清洗后 · 妄想税 (feat. 初音ミク) / DECO*27 / Conti New / 216.539s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 妄想税 / DECO*27 · 216s · eligible；妄想税 / MILGRÄM、DECO*27、仲村宗悟 · 215s · eligible；妄想税 / 初音ミク、DECO*27 · 216s · eligible；妄想税 / DECO*27 · 214s · eligible；妄想税 / DECO*27、镜音リン・レン · 220s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 妄想税 / DECO*27/初音ミク · 216.546s · selected |  |
| QQ | candidate | 妄想税 / DECO*27/初音未来 · 216.539s · selected；妄想税 / DECO*27/初音未来 · 214s · selected | lower_rank |

质量 · timeline_order_or_overlap · 有效 48 行 · 跨度 204.32s · 重叠 0 · 识别语种 ja

**itunes:1780913859 · Kugou Music** · `compatible_metadata`

输入 · In Heaven (Audiotree Live) / Japanese Breakfast /  / 229.383s
清洗后 · In Heaven (Audiotree Live) / Japanese Breakfast /  / 229.383s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | In Heaven (Audiotree Live Version) / Japanese Breakfast · 229s · eligible；Be Sweet / Japanese Breakfast · 195s · title_mismatch；Get Out / JYJ · 279s · title_mismatch；Glider (from "Sable" Original Video Game Soundtrack) / Japanese Breakfast · 171s · title_mismatch；IN HEAVEN / Jimmy D · 414s · version_mismatch |  |
| LRCLIB | empty | In Heaven (Audiotree Live) / Japanese Breakfast · 229s · ambiguous_gap；In Heaven - Audiotree Live Version / Japanese Breakfast · 229s · ambiguous_gap；In Heaven (Audiotree Live Version) / Audiotree, Japanese Breakfast · 229s · ambiguous_gap |  |
| LRCMux | candidate | In Heaven (Audiotree Live) / Japanese Breakfast · 229s · eligible | lower_rank |
| NetEase | candidate | In Heaven (Audiotree Live Version) / Japanese Breakfast · 229.383s · selected；In Heaven / FKJ · 217.797s · version_mismatch；In Heaven / Novelists · 264.591s · version_mismatch；In Heaven / Pilton · 235.859s · version_mismatch；In Heaven / SiLC · 436.84s · version_mismatch |  |
| QQ | empty |  |  |

质量 · timeline_order_or_overlap · 有效 25 行 · 跨度 177.93s · 重叠 0 · 识别语种 en

**itunes:1792749729 · NetEase Cloud Music** · `compatible_metadata`

输入 · คนที่ถูกรัก / Bodyslam / believe / 282.827s
清洗后 · คนที่ถูกรัก / Bodyslam / believe / 282.827s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | คนที่ถูกรัก / Bodyslam · 282s · eligible；คนที่ถูกรัก / Bodyslam · 282.853s · eligible；คนที่ถูกรัก / บอดี้สแลม · 282.853s · artist_mismatch | lower_rank |
| LRCLIB | candidate | คนที่ถูกรัก / Bodyslam · 283s · selected | lower_rank |
| LRCMux | candidate | คนที่ถูกรัก / Bodyslam · 283s · eligible | lower_rank |
| NetEase | candidate | คนที่ถูกรัก / Bodyslam · 282.826s · selected |  |
| QQ | candidate | คนที่ถูกรัก / Bodyslam · 282s · selected | lower_rank |

质量 · timeline_order_or_overlap · 有效 51 行 · 跨度 264.61s · 重叠 0 · 识别语种 th

**itunes:320144969 · IINA** · `compatible_metadata`

输入 · 01. 彭羚 - 無人駕駛.flac /  /  / 251.576s
清洗后 · 無人駕駛 / 彭羚 /  / 251.576s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 无人驾驶 / 彭羚 · 250s · eligible；无人驾驶 / 彭羚 · 250.435s · eligible；无人驾驶 / 彭羚 · 250.914s · eligible；无人驾驶 / 彭羚 · 251s · eligible；世一 (feat. Kiri T) / MC 张天赋、Kiri T · 263s · title_mismatch |  |
| LRCLIB | empty | 無人駕駛 / 彭羚 · 252s · eligible；無人駕駛 / 彭羚 · 253s · eligible；無人駕駛 / 彭羚 · 248s · eligible；無人駕駛 / 彭羚 · 254s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | 无人驾驶 / 彭羚 · 250.4s · ambiguous_gap；无人驾驶 / 彭羚 · 251.077s · ambiguous_gap；无人驾驶 / 彭羚 · 251.08s · ambiguous_gap；无人驾驶 / 彭羚 · 253.77s · ambiguous_gap；无人驾驶 / 彭羚 · 244.507s · ambiguous_gap |  |
| QQ | candidate | 无人驾驶 / 彭羚 · 250s · selected；无人驾驶 / 彭羚 · 251.576s · selected | lower_rank |

质量 · timeline_order_or_overlap · 有效 72 行 · 跨度 207.49s · 重叠 71 · 识别语种 zh-Hans

### 质量 · too_short

**itunes:1368816755 · QQ Music** · `compatible_metadata`

输入 · Vibras / J Balvin & Carla Morrison /  / 66.134s
清洗后 · Vibras / J Balvin & Carla Morrison /  / 66.134s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Vibras / J Balvin、Carla Morrison · 66s · eligible；Vibras / carla morrison、j balvin · 66.027s · eligible；Agua (Music From "Sponge On The Run" Movie) / Tainy、J Balvin · 157s · title_mismatch；Andas En Mi Cabeza / Chino & Nacho、Daddy Yankee · 247s · title_mismatch；Babalú (with Raúl Molina & Matias Alvear Fall) / Julian Velasco、Raúl Molina、Matias Alvear Fall · 189s · title_mismatch | content_ambiguity_lower_identity |
| LRCLIB | candidate | Vibras / J Balvin Ft. Carla Morrison · 66s · eligible；Vibras / J Balvin feat. Carla Morrison · 66s · eligible；Vibras / J Balvin, Carla Morrison · 66s · eligible；Vibras / J Balvin, J. Balvin, Carla Morrison · 66s · eligible；Vibras / J Balvin/Carla Morrison · 66s · selected | uncorroborated_content_outlier |
| LRCMux | empty | Vibras / J. Balvin · 66s · artist_mismatch |  |
| NetEase | candidate | Vibras / J. Balvin/Carla Morrison · 66.226s · same_recording_duplicate |  |
| QQ | candidate | Vibras / J Balvin/Carla Morrison · 66s · selected；Vibras / J Balvin/Carla Morrison · 66.134s · selected | uncorroborated_content_outlier |

质量 · too_short · 有效 4 行 · 跨度 28.63s · 重叠 0 · 识别语种 未确定

**itunes:1675194632 · Kugou Music** · `compatible_metadata`

输入 · Fool For You (降調版) / 再無那片海 /  / 157.879s
清洗后 · Fool For You (降調版) / 再無那片海 /  / 157.879s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Fool For You / 再无那片海 · 157.91s · eligible；Fool For You (降调版) / 再无那片海 · 157s · eligible；FATALITY / XXXCR3 · 143s · title_mismatch；Fool For You / Big Z.、Jackson Breit · 217s · duration_over_8s；Fool For You / CLOSE YOUR EYES · 198s · duration_over_8s |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fool For You / Big Z/Jackson Breit · 217.13s · duration_over_8s；Fool For You / Jafunk/Nic Hanson/NanaBcool · 175.937s · duration_over_8s；Fool For You / KASTRA · 207.272s · duration_over_8s；Fool For You / Snoh Aalegra · 194.303s · duration_over_8s；Fool For You (VIP Remix) / KASTRA · 168.595s · version_mismatch |  |
| QQ | empty |  |  |

质量 · too_short · 有效 5 行 · 跨度 12.20s · 重叠 0 · 识别语种 未确定

**itunes:1694217592 · Kugou Music** · `compatible_metadata`

输入 · WAWANCARA LIAR, PT. 2 (feat. Matter Mos) / Hindia /  / 548.695s
清洗后 · WAWANCARA LIAR, PT. 2 (feat. Matter Mos) / Hindia /  / 548.695s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | WAWANCARA LIAR PT. 2 / Hindia、Matter Mos · 548s · eligible；WAWANCARA LIAR PT. 2 / Hindia、Matter Mos · 548.728s · eligible；(mimi) / Hindia · 106s · title_mismatch；Hari Ini / Isyana Sarasvati、Hindia · 195s · title_mismatch；Hari Ini / Isyana Sarasvati、Hindia · 196s · title_mismatch |  |
| LRCLIB | candidate | WAWANCARA LIAR PT. 2 (feat. Matter Mos) / Song, Hindia · 548s · selected | uncorroborated_content_outlier |
| LRCMux | empty |  |  |
| NetEase | empty | WAWANCARA LIAR PT. 2 / Hindia/Matter Mos · 548.695s · selected；WAWANCARA LIAR, PT. 3 / Hindia · 460.577s · title_mismatch；WAWANCARA LIAR, PT. 4 / Hindia · 388.562s · title_mismatch；WAWANCARA LIAR, PT. I / Hindia · 277.511s · title_mismatch |  |
| QQ | candidate | WAWANCARA LIAR PT. 2 / Hindia/Matter Mos · 548s · selected；Apapun Yang Terjadi / Hindia · 229s · title_mismatch；Berdansalah, Karir Ini Tak Ada Artinya / Hindia · 224s · title_mismatch；Besok Mungkin Kita Sampai / Hindia · 240s · title_mismatch；Cincin / Hindia · 266s · title_mismatch | content_ambiguity_lower_identity |

质量 · too_short · 有效 64 行 · 跨度 93.42s · 重叠 1 · 识别语种 id

**itunes:1804776694 · QQ Music** · `compatible_metadata`

输入 · DJ串燒抖音車載 / DJ劉鵬 /  / 156.726s
清洗后 · DJ串燒抖音車載 / DJ劉鵬 /  / 156.726s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | DJ串烧抖音车载 / DJ刘鹏 · 156s · eligible；DJ串烧抖音车载 / DJ刘鹏 · 156.76s · eligible；Bababa (DJ版) / 刘鹏、DJ瀚泽、DJ YiXiu · 213s · title_mismatch；Downhearted (DJ版) / 刘鹏、DJ瀚泽、精彩冷浩、网络歌手 · 215s · title_mismatch；Hey Hello (DJ版) / 刘鹏、DJ瀚泽、精彩冷浩、网络歌手 · 402s · title_mismatch | lower_rank |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | DJ串烧抖音车载 / DJ刘鹏 · 156.725s · selected；抖音爆款DJ 车载DJ舞曲 / DJ刘鹏 · 151.956s · title_mismatch |  |
| QQ | candidate | DJ串烧抖音车载 / DJ刘鹏 · 156s · selected；DJ串烧抖音车载 / DJ刘鹏 · 156.726s · selected |  |

质量 · too_short · 有效 5 行 · 跨度 17.57s · 重叠 0 · 识别语种 未确定

**itunes:1809385810 · NetEase Cloud Music** · `compatible_metadata`

输入 · Runaway / 92914 / Runaway - Single / 211.500s
清洗后 · Runaway / 92914 / Runaway - Single / 211.500s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Runaway / 92914 · 211s · eligible；Runaway / 92914 · 211.54s · eligible；The Seasons Op. 37b: June - Barcarole / arkady sevidov · 320.317s · title_mismatch | lower_rank |
| LRCLIB | empty | Runaway / 92914 · 搜索候选 |  |
| LRCMux | candidate | Runaway / 92914 · 211s · eligible | lower_rank |
| NetEase | candidate | Runaway / 92914 · 211.5s · selected |  |
| QQ | candidate | Runaway / 92914 · 211s · selected；Runaway / 92914 · 211.5s · selected | lower_rank |

质量 · too_short · 有效 6 行 · 跨度 22.50s · 重叠 0 · 识别语种 en
