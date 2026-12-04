# Batch 2 Round 1 4,000 首阶段诊断

状态 **部分评测，完整冻结待完成**。已逐条核对 1,990/20,000 条原型记录和 398/4,000 条原始元数据对照，采集与回放一致。

曲库语种来自市场、艺人和题材分层。标题污染属于软件模拟输入，版本分层依据真实发行元数据。
B站、Bandcamp 等风格只用于软件输入转换。语种标签不证明原唱语言。质量告警需结合试听。

本次回放尚未覆盖守卫桶，其误配率缺少实测数据。

`Snapshot HTTP network=0 disk=24400 joins=0 missing=0 paused_hosts= geo_or_empty_blocked=`

歌词冻结 HTTP 429/5xx 共 1 次。元数据采集 HTTP 429/5xx 共 1 次。

本次仅覆盖采集中止前已落盘的完整录音组。子集按采集顺序形成，尚未覆盖的分层不计算命中率或五源漏搜率。

| 阶段 | 主机 | 状态 | 上游说明 |
|---|---|---:|---|
| catalog | rss.marketingtools.apple.com | 502 | — |
| lyrics | api.lrcmux.dev | 503 | track lookup is rate limited, try again later |

## 曲库与评测覆盖

| 曲库桶 | 冻结曲目 | 完成评测 |
|---|---:|---:|
| chinese_viral | 1,000 | 1,990/5,000 |
| overseas_priority | 1,200 | 0/6,000 |
| global_long_tail | 800 | 0/4,000 |
| dirty_quality | 600 | 0/3,000 |
| guard | 400 | 0/2,000 |

## 分桶

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |
|---|---:|---:|---:|---:|
| chinese_viral | 905/1990 | 45.5% | — | 0 |

## 分语种

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |
|---|---:|---:|---:|---:|
| zh-Hans | 905/1990 | 45.5% | — | 0 |

## 分软件原型

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |
|---|---:|---:|---:|---:|
| standard | 183/398 | 46.0% | — | 0 |
| domestic | 190/398 | 47.7% | — | 0 |
| soda | 184/398 | 46.2% | — | 0 |
| youtube | 172/398 | 43.2% | — | 0 |
| local_file | 176/398 | 44.2% | — | 0 |

## 版本专项

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |
|---|---:|---:|---:|---:|
| medley | 272/500 | 54.4% | — | 0 |
| dj | 513/1200 | 42.8% | — | 0 |
| cover | 120/290 | 41.4% | — | 0 |
| slowed | — | — | — | 0 |
| speed_edit | — | — | — | 0 |

## 质量告警

已评测人声命中 905/1990（45.5%）。命中中有 10/905 组触发质量告警（1.1%）。可复核源响应时间轴原始顺序的命中有 669 组。各告警可重叠。

| 告警 | 明细 |
|---|---:|
| too_short | 5 |
| credits_or_instrumental_notice | 0 |
| suspected_wrong_language | 0 |
| timeline_order_or_overlap | 5 |
| timeline_tail_cluster | 0 |

## 失败根因

| 根因 | 组数 | 占人声失败 |
|---|---:|---:|
| source_miss | 246 | 22.7% |
| matcher_reject | 18 | 1.7% |
| selection_reject | 120 | 11.1% |
| dirty_metadata | 12 | 1.1% |
| network_or_ratelimit | 0 | 0.0% |
| provider_response_error | 59 | 5.4% |
| snapshot_missing | 0 | 0.0% |
| unclassified | 630 | 58.1% |

## 五源确认漏搜

只统计五活跃源搜索观察齐全、没有相容录音证据的查询。原始元数据对照每首只计一次。

| 语种 | 原型漏搜 | 原始录音漏搜 / 五源齐全 |
|---|---:|---:|
| zh-Hans | 246 | 50/382 |

本阶段只有华语曲目进入回放，海外曲库覆盖待验证。 [第六源只读调研](../research/batch2_overseas_lyrics_sources.md)

## Top 5 改造机会

按失败或告警在不同录音上的观察数排序。计数表示排查范围。

- **no_compatible_recording_in_observed_searches** · 50 首、246 组。用授权试用评估独立海外来源的增量。
- **resolver_metadata_unverified** · 10 首、27 组。复查候选的独立录音证据与时间轴。
- **album_version_mismatch** · 8 首、16 组。复查候选的独立录音证据与时间轴。
- **canonical_hit_with_changed_query** · 8 首、11 组。复查清洗与原始输入的配对差异。
- **unverified_user_contribution** · 6 首、30 组。复查候选的独立录音证据与时间轴。

## 真实样本

原始 HTTP 载荷保存在本地快照中。样本展示曲目信息、质量计数和拒绝证据。

### 失败根因 · dirty_metadata

**itunes:1567842596 · YouTube Music** · `adapter_dropped`

输入 · 余安安, 柳影虹, 陳秀雯, 葉振棠, 李龍基, 劉愷威, 劉雅麗, 徐小明 & 麥子傑 - 半世紀精彩 Medley: 大地恩情 / 奮鬥 / 射鵰英雄傳 / 風箏 / 忘盡心中情 / 青春三重奏 / 一生何求 / 金刀情俠 / 大家姐與大狂魔 / 驟雨中的陽光 (Live) (MV) /  /  / 1067.480s

播放器适配器未产生曲目，未调用歌词来源。

**itunes:1621080152 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - 終究還是因為愛 (REMIX) [feat. G5SH, 李浩瑋, PIZZALI & 陳忻玥].m4a / TRASH /  / 322.440s
清洗后 · 終究還是因為愛 (REMIX) / TRASH, G5SH, 李浩瑋, PIZZALI & 陳忻玥 /  / 322.440s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 终究还是因为爱 (REMIX) / TRASH、李浩玮、PIZZALI、陈忻玥、G5SH · 322s · eligible；终究还是因为爱 / Bambique · 302s · version_mismatch；终究还是因为爱 / TRASH · 285s · version_mismatch；终究还是因为爱 / TRASH、李浩玮、PIZZALI、陈忻玥、G5SH · 322.481s · version_mismatch；终究还是因为爱 / 宇曦MD · 282s · version_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 终究还是因为爱 (REMIX) [feat. 李浩玮, PIZZALI, 陈忻玥, G5SH] / TRASH/李浩玮/PIZZALI/陈忻玥/G5SH · 322.44s · version_mismatch；终究还是因为爱 (Remix) / DJ墨韩 · 180.302s · duration_over_8s；终究还是因为爱 (Remix) / EC · 236.842s · duration_over_8s |  |
| QQ | candidate | 终究还是因为爱 [feat. 李浩玮, PIZZALI, 陈忻玥, G5SH] (Remix) / TRASH/李浩玮/PIZZALI/陈忻玥/G5SH · 322s · selected；终究还是因为爱 (李浩玮, PIZZALI, G5SH REMIX\|Live) / TRASH · 433s · version_mismatch |  |

质量 · 无 · 有效 78 行 · 跨度 310.31s · 重叠 0 · 识别语种 zh-Hans

**itunes:556170111 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Problem (From "Hotel Transylvania") [The Monster Remix] (feat. will.i.am.)【動態歌詞】 / Becky G - Topic /  / 216.347s
清洗后 · Problem [The Monster Remix] / Becky G, will.i.am. /  / 216.347s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Problem (The Monster Remix) / Becky G、will.i.am · 201s · eligible；Problem (The Monster Remix) / Becky G、will.i.am、The Monster · 201s · artist_mismatch；Problem / Becky G · 201s · version_mismatch；Problem / Becky G、will.i.am · 201.377s · version_mismatch；Problem (The Monster Remix) / Issac Ryan Brown · 256s · duration_over_8s |  |
| LRCLIB | empty | Problem (The Monster Remix) / Becky G Feat. Will.I.Am · 203s · eligible；Problem (The Monster Remix) / Becky G Feat. will.i.am · 204s · eligible；Problem (The Monster Remix) / Becky G feat. will.i.am · 201s · eligible；Problem (The Monster Remix) / Becky G, will.i.am · 201s · eligible；Problem (The Monster Remix) / Will.I.Am;Becky G · 202s · eligible |  |
| LRCMux | empty | Problem (The Monster Remix) (feat. will.i.am) / Becky G · 201s · version_mismatch |  |
| NetEase | empty | Problem (The Monster Remix) / Becky G/will.i.am/The Monster · 201.409s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:6821625894 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - 醒不來的夢+孤城+他他他+從前說+過活 (live串燒版).m4a / 7paste & 艾利(Ellie) /  / 216.000s
清洗后 · 醒不來的夢+孤城+他他他+從前說+過活 (live串燒版) / 7paste & 艾利 /  / 216.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 醒不来的梦+孤城+他他他+从前说+过活 (live串烧版) / 7paste、艾利（Ellie） · 216s · artist_mismatch；醒不来的梦+孤城+他他他 (DJ live 串烧版) / 艾利（Ellie）、7paste · 110s · title_mismatch；醒不来的梦+孤城+他他他 (live 串烧版) / 夏莉依、7paste · 108s · title_mismatch；醒不来的梦+孤城+他他他 (live串烧版) / 7paste · 114s · title_mismatch；醒不来的梦+孤城+他他他 (三人live串烧DJ合唱) / 7paste、艾利（Ellie）、甜妹日记 · 115s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 醒不来的梦+孤城+他他他+从前说+过活(live串烧版) / 7paste/艾利（Ellie） · 216s · artist_mismatch；醒不来的梦 孤城 他他他 从前说 过活 (Live版) / 和好如美 · 225.349s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:6821626242 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · 醒不來的夢+孤城+他他他+從前說+過活 (現場live串燒版) (Lyrics) / Sixyn & 艾利(Ellie) - Topic /  / 231.000s
清洗后 · 醒不來的夢+孤城+他他他+從前說+過活 (現場live串燒版) / Sixyn & 艾利 /  / 231.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 醒不来的梦+孤城+他他他+从前说+过活 (现场live串烧版) / Sixyn、艾利（Ellie） · 216s · artist_mismatch；醒不来的梦+孤城+他他他 (DJ live 串烧版) / 艾利（Ellie）、7paste · 110s · title_mismatch；醒不来的梦+孤城+他他他 (live 串烧版) / 夏莉依、7paste · 108s · title_mismatch；醒不来的梦+孤城+他他他 (live串烧版) / 7paste · 114s · title_mismatch；醒不来的梦+孤城+他他他 (三人live串烧DJ合唱) / 7paste、艾利（Ellie）、甜妹日记 · 115s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 醒不来的梦+孤城+他他他+从前说+过活(现场live串烧版) / Sixyn/艾利（Ellie） · 216s · artist_mismatch；醒不来的梦 孤城 他他他 从前说 过活 (Live版) / 和好如美 · 225.349s · title_mismatch |  |
| QQ | empty | 从前说 / 小阿七 · 251s · title_mismatch；他他他 / 艾辰 · 206s · title_mismatch；孤城 / 洛先生 · 247s · title_mismatch；抽离+醒不来的梦+孤城+他他他+就忘了吧+过活+不如+不甘+我会等+善变+从前说 (R&B创新版) / 瓦斯Man/贰十叁/萤火小星/霓虹酷盖/星火Man · 342s · title_mismatch；过活 / 高鱼 · 225s · title_mismatch |  |

**kugou:56b82ec9539708a94811c74bf07987da · IINA** · `canonical_hit_with_changed_query`

输入 · 01. 花开富贵的溯 - 蓝 (串烧纯享版).flac /  /  / 246.000s
清洗后 · 蓝 / 花开富贵的溯 /  / 246.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 蓝 / 于冬然 · 252s · artist_mismatch；蓝 / 李宇春 · 238s · artist_mismatch；蓝 / cici_ · 259s · artist_mismatch；偏爱+虹之间 (Live) / 花开富贵的溯 · 205s · title_mismatch；偏爱+虹之间 (Live) / 花开富贵的溯 · 212s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 无人之岛+蓝+水星记+有一种悲伤 / 7wiz · 280.058s · title_mismatch；蓝（串烧纯享版伴奏） / 花开富贵的溯 · 246.954s · title_mismatch；蓝（串烧纯享版） / 花开富贵的溯 · 246.954s · title_mismatch |  |
| QQ | empty | 蓝 / 花开富贵的溯 · 246s · selected；为证共此生 / 蓝鲸 · 246s · title_mismatch；寂寞烟火 / 蓝心羽 · 246s · title_mismatch；蓝 (串烧纯享版) / 花开富贵的溯 · 246s · title_mismatch；记忆停留 / 蓝心羽 · 246s · title_mismatch |  |

**kugou:928ecb3ce86c8f20d9cfb252cd856f96 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - 春庭雪 (0.9x版)(DJ Wave版).m4a / 邓寓君(等什么君) /  / 422.000s
清洗后 · 春庭雪 (0.9x版)(DJ Wave版) / 邓寓君 /  / 422.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 春庭雪 (0.9x版)(DJ Wave版) / 邓寓君(等什么君) · 422s · artist_mismatch；春庭雪 / 邓寓君(等什么君) · 240s · title_mismatch；春庭雪 / 邓寓君(等什么君)、沐泽 · 306s · title_mismatch；春庭雪 (0.85x) (DJ赵允哲版) / 邓寓君(等什么君) · 258s · title_mismatch；春庭雪 (0.8x版) (DJ赵允哲版) / 邓寓君(等什么君) · 398s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 春庭雪 / 小雪/池澜 · 184.685s · title_mismatch；春庭雪 / 落日微醺 · 224.234s · title_mismatch；春庭雪 (0.9x版)(DJ Wave版) / DJ波哥 · 201.923s · duration_over_8s；春庭雪 (0.9x版)(DJ Wave版) / 小可乐/小果粒 · 61.602s · duration_over_8s；春庭雪 (0.9x版)(DJ Wave版) / 田田 · 103.082s · duration_over_8s |  |
| QQ | empty |  |  |

**kugou:bd6b3154e8713254a30a02b531013516 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · 就忘了吧+我想要+不如+不甘+我会等 (DJ串烧合唱) (Lyrics) / 7paste、艾利（Ellie） - Topic /  / 203.000s
清洗后 · 就忘了吧+我想要+不如+不甘+我会等 (DJ串烧合唱) / 7paste、艾利 /  / 203.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 就忘了吧+我想要+不如+不甘+我会等 (DJ串烧合唱) / 7paste、甜妹日记 · 191s · artist_mismatch；就忘了吧+我想要+不如+不甘+我会等 (DJ串烧合唱) / 7paste、艾利（Ellie） · 188s · artist_mismatch；就忘了吧+我想要+不如+不甘+我会等 (DJ串烧live版) / 伍十六、柒十八、7paste、艾利（Ellie） · 191s · title_mismatch；就忘了吧+我想要+不如+不甘+我会等 (DJ串烧大型合唱) / 7paste、克里、甜妹日记、艾利（Ellie） · 198s · title_mismatch；就忘了吧+我想要+不如+不甘+我会等 (Reggae演唱会live串烧) / 丁诺安、柒十八、7paste、艾利（Ellie） · 238s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 就忘了吧+我想要+不如+不甘+我会等(DJ串烧合唱) / 7paste/艾利（Ellie） · 188.188s · artist_mismatch；就忘了吧+我想要+不如+不甘+我会等(DJ串烧大型合唱) / 7paste/克里/甜妹日记/艾利（Ellie） · 198.72s · title_mismatch；就忘了吧+我想要+不如+不甘+我会等(越南鼓DJ串烧大合唱) / 7paste/克里/越南鼓小雅/艾利（Ellie） · 199.392s · title_mismatch；就忘了吧+我想要+不如+不甘+我会等(越南鼓DJ串烧大合唱) / 7paste/忧郁卷毛/艾利（Ellie）/于喵喵 · 197.928s · title_mismatch；就忘了吧+我想要+不如+不甘+我会等(越南鼓DJ串烧大合唱) / 7paste/忧郁卷毛/艾利（Ellie）/甜妹日记 · 194.52s · title_mismatch |  |
| QQ | empty |  |  |

**kugou:fbff340c3f05fb1b5d91d5a8c7b388e9 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · 醒不来的梦+孤城+他他他 (双人live串烧DJ合唱) (Official Audio) / 7paste、艾利（Ellie） / 醒不来的梦+孤城+他他他(双人live串烧DJ合唱) / 132.000s
清洗后 · 醒不来的梦+孤城+他他他 (双人live串烧DJ合唱) / 7paste、艾利 / 醒不来的梦+孤城+他他他(双人live串烧DJ合唱) / 132.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 醒不来的梦+孤城+他他他 (双人live串烧DJ合唱) / 7paste、艾利（Ellie） · 117s · artist_mismatch；醒不来的梦 / 7paste、白水煮蛋 · 212s · title_mismatch；醒不来的梦 (DJ摇摆live版) / 7paste、艾利（Ellie） · 249s · title_mismatch；醒不来的梦 (DJ酒后清醒live大合唱版) / 7paste、艾利（Ellie） · 211s · title_mismatch；醒不来的梦 (live现场合唱版) / 艾利（Ellie）、7paste · 247s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 醒不来的梦+孤城+他他他(双人live串烧DJ合唱) / 7paste/艾利（Ellie） · 117.36s · artist_mismatch |  |
| QQ | empty | 他他他 / 艾辰 · 206s · title_mismatch；他他他+孤城+醒不来的梦 (Live) / 艾利（Ellie）/7paste/夏莉依 · 109s · title_mismatch；孤城 / 洛先生 · 247s · title_mismatch；孤城+醒不来的梦+他他他 (Live) / 艾利（Ellie）/7paste/夏莉依 · 118s · title_mismatch；抽离+醒不来的梦+孤城+他他他+就忘了吧+过活+不如 (北京演唱会现场即兴版) / 瓦斯Man/贰十叁/萤火小星/霓虹酷盖/星火Man · 306s · title_mismatch |  |

### 失败根因 · matcher_reject

**itunes:1445291059 · Kugou Music** · `ambiguous_gap`

输入 · Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / Dj Snake & Marshmello /  / 180.013s
清洗后 · Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / Dj Snake & Marshmello /  / 180.013s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Let Me Love You (Marshmello Remix) / DJ Snake、Marshmello、Justin Bieber · 180s · artist_mismatch；3D环绕 控制你的身体 (DJ版) / 9夏 · 237s · title_mismatch；Danger (重低音DJ) / DJ铁柱、Sixteen · 136s · title_mismatch；Halo Halo (DJ高燃版) / IVORY · 124s · title_mismatch；In The End (DJ硬曲旋律) / Sixteen、拖鞋pd、Ameriie · 153s · title_mismatch |  |
| LRCLIB | empty | Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / DJ Snake Marshmello · 180s · ambiguous_gap；Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / DJ Snake & Marshmello · 181s · ambiguous_gap；Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / DJ Snake & Marshmello · 205s · duration_over_8s |  |
| LRCMux | empty | Let Me Love You (Marshmello Remix) / DJ Snake · 180s · artist_mismatch |  |
| NetEase | empty | Let Me Love You (Marshmello Remix) / DJ Snake/Marshmello/Justin Bieber · 180.013s · artist_mismatch；Let Me Love You (Marshmello Remix) / DJ Snake/Justin Bieber/Marshmello · 185.248s · artist_mismatch；Let Me Love You / DJ Snake/Justin Bieber · 205.946s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:439611356 · QQ Music** · `ambiguous_gap`

输入 · Michael vs. Jackson (House Rulez vs. Swingbros Remix) / House Rulez /  / 223.320s
清洗后 · Michael vs. Jackson (House Rulez vs. Swingbros Remix) / House Rulez /  / 223.320s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Michael Vs Jackson (House Rulez Vs Swing Bros Remix) / 하우스 룰즈(House Rulez) · 223s · artist_mismatch；Michael Vs Jackson (Dj Stereo Remix) / 하우스 룰즈(House Rulez) · 219s · artist_mismatch；Do It! (DJBeejayRemix) / House Rulez · 342s · title_mismatch；Happy Dayz Part.2 / Crown J、House Rulez · 262s · title_mismatch；Michael VS Jackson SHOW SHOW SHOW 现场版 11/06/14 / 张佑赫 · 265s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Michael Vs Jackson (House Rulez Vs Swing Bros Remix) / House Rulez · 223.346s · ambiguous_gap；Michael Vs Jackson (Dj Stereo Remix) / House Rulez · 219.951s · ambiguous_gap；Michael vs Jackson / House Rulez/Saph-Fire · 235s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:6840927623 · YouTube Music** · `duration_over`

输入 · Sana Doğru (DJ Remix 2) / DJ Remix - Topic / Sana Doğru (DJ Remix) - Single / 247.320s
清洗后 · Sana Doğru (DJ Remix 2) / DJ Remix / Sana Doğru (DJ Remix) - Single / 247.320s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Canlar Cananı / Grup Vuslat · 139s · title_mismatch；Drama Köprüsü / Doğanay Su · 198s · title_mismatch；Gelemedim / Grup Vuslat · 612s · title_mismatch；Hep Düşündüm / Grup Vuslat · 940s · title_mismatch；Magusa Limanı / Doğanay Su · 202s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | DJ Gado Gado Remix #2 / DJ Abigail Fvnky · 356.519s · title_mismatch；Distances (Atrium Sun Remix) / DJ Noor, Stefan Addo · 541.96s · title_mismatch；LA TENGO / DJ Remix 2 · 113.883s · title_mismatch；SANGANO / DJ Remix 2 · 89.745s · title_mismatch；Sana Doğru (DJ Remix 1) / DJ Remix · 219.791s · duration_over_8s |  |
| QQ | empty |  |  |

**kugou:c4f584a3bb2283d06f520fc954a3901c · YouTube Music** · `artist_mismatch`

输入 · 李常超（Lao乾妈） - 典狱司 (翻唱版) [4K] / 李常超（Lao乾妈） /  / 255.000s
清洗后 · 典狱司 (翻唱版) / 李常超 /  / 255.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 典狱司 (翻唱版) / 李常超（Lao乾妈） · 240s · artist_mismatch；典狱司 / DYvine · 285s · title_mismatch；典狱司 / Mr.岑 · 255s · title_mismatch；典狱司 / 五音Jw · 239s · title_mismatch；典狱司 / 和汇慧 · 249s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 典狱司 / 一颗狼星 · 61.881s · title_mismatch；典狱司 / 五音Jw · 239.934s · title_mismatch；典狱司 / 抿抿甜 · 234.959s · title_mismatch；典狱司 (DJ版) / 海南DJ茂 · 201.428s · title_mismatch；典狱司(Live) / 音频怪物 · 240.24s · title_mismatch |  |
| QQ | empty |  |  |

**netease:1449107776 · IINA** · `ambiguous_gap`

输入 · 01. 段丽阳lilia - 经典儿歌联唱.flac /  /  / 184.456s
清洗后 · 经典儿歌联唱 / 段丽阳lilia /  / 184.456s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 经典儿歌联唱 / 段丽阳、彭野新儿歌 · 184s · artist_mismatch；Chocolate / 段丽阳lilia · 231s · title_mismatch；Chocolate inst. / 段丽阳lilia · 231s · title_mismatch；loving is easy / 段丽阳lilia · 150s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 经典儿歌联唱 / 段丽阳lilia · 184.456s · ambiguous_gap；经典儿歌联唱 / 段丽阳lilia/彭野新儿歌 · 184.456s · ambiguous_gap；经典儿歌联唱 / 彭野 · 184.456s · artist_mismatch；Hello Kitty / 段丽阳lilia · 170.154s · title_mismatch；外婆的澎湖湾-儿歌 / 段丽阳lilia/彭野新儿歌 · 206.669s · title_mismatch |  |
| QQ | empty | 经典儿歌联唱 / 兔小贝 · 184.456s · artist_mismatch；经典儿歌联唱 / 彭野 · 184s · artist_mismatch；经典儿歌联唱 / 彭野 · 184.456s · artist_mismatch；经典儿歌联唱 / 段丽阳/彭野新儿歌 · 184.456s · artist_mismatch；经典儿歌联唱 / 兔小贝 · 180s · artist_mismatch |  |

**netease:1449107792 · Kugou Music** · `ambiguous_gap`

输入 · 唐诗联唱 / 段丽阳lilia /  / 250.774s
清洗后 · 唐诗联唱 / 段丽阳lilia /  / 250.774s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 唐诗联唱 / 儿童歌曲 · 250s · artist_mismatch；唐诗联唱 / 彭野新儿歌 · 250s · artist_mismatch；唐诗联唱 / 月亮姐姐 · 251s · artist_mismatch；唐诗联唱 / 段丽阳 · 250s · artist_mismatch；唐诗联唱 / 段丽阳 · 252s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 唐诗联唱 / 段丽阳lilia · 250.774s · ambiguous_gap；唐诗联唱 / 段丽阳lilia/彭野新儿歌 · 250.774s · ambiguous_gap；Hello Kitty / 段丽阳lilia · 170.154s · title_mismatch；乡间的小路-童声 / 段丽阳lilia/彭野新儿歌 · 192s · title_mismatch；北极游戏 / 段丽阳lilia · 219.989s · title_mismatch |  |
| QQ | empty | 唐诗联唱 / 儿歌 · 250s · artist_mismatch；唐诗联唱 / 儿歌 · 250.774s · artist_mismatch；唐诗联唱 / 宝宝课堂 · 250s · artist_mismatch；唐诗联唱 / 彭野新儿歌 · 250s · artist_mismatch；唐诗联唱 / 彭野新儿歌/段丽阳 · 250s · artist_mismatch |  |

**netease:1473861410 · YouTube Music** · `title_mismatch`

输入 · 姑丽娜尔·阿洪江, 阿布都那苏·曼苏尔汗, 艾克拜尔·艾比力秀, 阿瓦力拜克·尼夏提, 克力木·阿尤甫, 艾孜木·胡西迪力 - 古丽巴尔格爱情歌曲联唱 Gulibaerge is waiting for the quartet of four love songs [4K] / 姑丽娜尔·阿洪江, 阿布都那苏·曼苏尔汗, 艾克拜尔·艾比力秀, 阿瓦力拜克·尼夏提, 克力木·阿尤甫, 艾孜木·胡西迪力 /  / 284.479s
清洗后 · 古丽巴尔格爱情歌曲联唱 / 姑丽娜尔·阿洪江, 阿布都那苏·曼苏尔汗, 艾克拜尔·艾比力秀, 阿瓦力拜克·尼夏提, 克力木·阿尤甫, 艾孜木·胡西迪力 /  / 284.479s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 古丽碧塔 / 姑丽娜尔·阿洪江+艾克拜尔·艾比力秀+阿瓦力拜克·尼夏提+艾孜木·胡西迪力+克力木·阿尤甫+瑞鸣音乐 · 179s · title_mismatch；古丽碧塔 / 沙热合曼·恰库尼、万力·卡米力、热合曼·买买提阿不扎力、那吾肉孜·吐尔孙、玛尔亚木·艾米拉、买尔达尼·卡比力、帕尼克·买买提江、阿布都那苏·曼苏尔汗 · 317s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 古丽巴尔格爱情歌曲联唱 Gulibaerge is waiting for the quartet of four love songs / 姑丽娜尔·阿洪江/阿布都那苏·曼苏尔汗/艾克拜尔·艾比力秀/阿瓦力拜克·尼夏提/克力木·阿尤甫/艾孜木·胡西迪力 · 269.479s · title_mismatch |  |
| QQ | empty |  |  |

**netease:2054206957 · IINA** · `ambiguous_gap`

输入 · 01. 段丽阳lilia, 彭野新儿歌 - 唐诗联唱.flac /  /  / 250.774s
清洗后 · 唐诗联唱 / 段丽阳lilia, 彭野新儿歌 /  / 250.774s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 唐诗联唱 / 儿童歌曲 · 250s · artist_mismatch；唐诗联唱 / 月亮姐姐 · 251s · artist_mismatch；唐诗联唱 / 段丽阳、彭野新儿歌 · 250s · artist_mismatch；唐诗联唱 / 儿童歌曲 · 254s · artist_mismatch；唐诗联唱 / 宝宝巴士 · 254s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 唐诗联唱 / 段丽阳lilia/彭野新儿歌 · 250.774s · ambiguous_gap；唐诗联唱 / 段丽阳lilia · 250.774s · ambiguous_gap；儿歌 / 张悬 · 183.2s · title_mismatch；太阳笑 / 临川晚 · 75s · title_mismatch；小老鼠上灯台 / 儿歌多多 · 64.23s · title_mismatch |  |
| QQ | candidate | 唐诗联唱 / 彭野新儿歌 · 250s · selected；唐诗联唱 / 儿歌 · 250s · artist_mismatch；唐诗联唱 / 儿歌 · 250.774s · artist_mismatch；唐诗联唱 / 宝宝课堂 · 250s · artist_mismatch；唐诗联唱 / 彭野新儿歌/段丽阳 · 250s · artist_mismatch |  |

质量 · 无 · 有效 38 行 · 跨度 218.16s · 重叠 0 · 识别语种 zh-Hans

### 失败根因 · provider_response_error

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

**itunes:1561087960 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · Yu Yi Zhi Xia (DJ Remix) / Nakedsins / Yu Yi Zhi Xia (DJ Remix) - Single / 397.301s
清洗后 · Yu Yi Zhi Xia (DJ Remix) / Nakedsins / Yu Yi Zhi Xia (DJ Remix) - Single / 397.301s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Yu Yi Zhi Xia (DJ Remix) / Nakedsins · 397s · eligible；酷狗音乐 / 酷狗音乐 · 341s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Yu Yi Zhi Xia (DJ Remix) / Nakedsins · 397.3s · selected |  |
| QQ | invalid_response | Yu Yi Zhi Xia (Dj Remix) / Nakedsins · 397s · selected |  |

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

**itunes:6774695541 · QQ Music** · `QQ=invalid_response`

输入 · 民歌聯唱(編花籃 四季歌 小黑馬 三十裏鋪 南飛大雁 虹彩妹妹 五指山歌) / 李娜 /  / 276.200s
清洗后 · 民歌聯唱(編花籃 四季歌 小黑馬 三十裏鋪 南飛大雁 虹彩妹妹 五指山歌) / 李娜 /  / 276.200s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一道道水来一道道山 / 王昆 · 211s · title_mismatch；三十里铺 / 万贝 · 210s · title_mismatch；三十里铺 / 中国宫廷乐社 · 238s · title_mismatch；三十里铺 / 唐彪、安李、秦蕾、蔡其平 · 37s · title_mismatch；三十里铺 / 巴桑 · 265s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 民歌联唱（编花篮+四季歌+小黑马+三十里铺+南飞大雁+虹彩妹妹+五指山歌） / 李娜 · 276.2s · same_recording_duplicate |  |
| QQ | invalid_response | 民歌联唱 (编花篮+四季歌+小黑马+三十里铺+南飞大雁+虹彩妹妹+五指山歌) / 李娜 · 276s · selected；Blue / 太妍 · 212s · title_mismatch；For フルーツバスケット (致水果篮子) / 冈崎律子 · 261s · title_mismatch；Gentleman / 戴爱玲/刘伟德 · 197s · title_mismatch；I Do / 陈奕迅 · 249s · title_mismatch |  |

**itunes:6840927349 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · Sana Doğru (DJ Remix 1) / DJ Remix / Sana Doğru (DJ Remix) - Single / 219.792s
清洗后 · Sana Doğru (DJ Remix 1) / DJ Remix / Sana Doğru (DJ Remix) - Single / 219.792s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Sana Doğru (DJ Remix 1) / DJ Remix · 219s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Sana Doğru (DJ Remix 1) / DJ Remix · 219.791s · selected |  |
| QQ | invalid_response | Sana Doğru (DJ Remix 1) / DJ Remix · 219s · selected |  |

**kugou:ec67819847b43f2362066efef210f34e · Kugou Music** · `QQ=invalid_response`

输入 · LOW LOW LOW (DJKID remix) / DJKID /  / 174.000s
清洗后 · LOW LOW LOW (DJKID remix) / DJKID /  / 174.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | LOW LOW LOW (DJKID remix) / DJKID · 174s · eligible；Good Vibe / 阿吉野马 · 345s · title_mismatch；LOW LOW LOW (DJ顶级旋律) / 沐坤 · 79s · version_mismatch；Low / The Seal Voices、Hamptonic · 217s · title_mismatch；Low Low Low / 白小阳 · 52s · version_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | I Wanna Be Your Master / Djkid · 114.88s · title_mismatch；Low Low Low / James · 172s · version_mismatch；Low Low Low / The Kindling · 313.333s · version_mismatch；Low Low Low (2k25) / 7Revive · 97.508s · title_mismatch；Low Low Low (LvSo7 remix) / LvSo7 · 223.035s · duration_over_8s |  |
| QQ | invalid_response | LOW LOW LOW (DJKID remix) / DJKID · 174s · selected；Asbonge (feat. Moskidd Jnr, Sheleza RSA) / Kay-Low/Moskidd Jnr/Sheleza RSA · 261s · title_mismatch；Hulle nje (los dai nje) (feat. Lukas dakid, Kfesslly, 7star chizza, Low low & Blow bustas) / GOLDEN BOYZ MUSIQ/lukas dakid/Kfesslly/7star chizza/Low Low/Blow bustas · 285s · title_mismatch；Low / Flo Rida/T-Pain · 229s · title_mismatch；Low / NORTKASH/BERSKIY · 127s · title_mismatch |  |

**netease:1824464866 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · Gopiya - New (Remix) / xj-RanGkos / DJ / 237.792s
清洗后 · Gopiya - New (Remix) / xj-RanGkos / DJ / 237.792s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | EA7 / xj-RanGkos · 261s · title_mismatch；GOPIYA / EXLAI · 84s · title_mismatch；GoPiya / ℐℒℋᎯℳ · 62s · title_mismatch；Gopiya / DJ ORYX · 212s · title_mismatch；Gopiya / Meena Majra · 151s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Gopiya - New (Remix) / xj-RanGkos · 237.792s · selected | instrumental_recording |
| QQ | invalid_response | Gopiya - New (Remix) / xj-RanGkos · 241s · selected；(na na nai) Ronela / xj-RanGkos · 136s · title_mismatch；2020 Vip# / xj-RanGkos · 53s · title_mismatch；EA7 / xj-RanGkos · 261s · title_mismatch；GopiYa New / AbduOffice · 118s · version_mismatch |  |

**netease:2005502307 · Kugou Music** · `QQ=invalid_response`

输入 · 毕底情歌联唱 / 象雄赤来 /  / 286.040s
清洗后 · 毕底情歌联唱 / 象雄赤来 /  / 286.040s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 毕底情歌联唱 / 象雄赤来 · 286s · eligible；象雄赤来经典联唱 / 象雄赤来 · 288s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 毕底情歌联唱 / 象雄赤来 · 286.04s · selected | instrumental_recording |
| QQ | invalid_response | 毕底情歌联唱 / 象雄赤来 · 286s · selected；Always Online / 林俊杰 · 225s · title_mismatch；会呼吸的痛 / 梁静茹 · 272s · title_mismatch；侧脸 / 于果 · 217s · title_mismatch；告白气球 / 周杰伦 · 215s · title_mismatch |  |

**netease:2623035411 · Kugou Music** · `QQ=invalid_response`

输入 · 民歌联唱（编花篮+四季歌+小黑马+三十里铺+南飞大雁+虹彩妹妹+五指山歌） / 李娜 /  / 276.200s
清洗后 · 民歌联唱（编花篮+四季歌+小黑马+三十里铺+南飞大雁+虹彩妹妹+五指山歌） / 李娜 /  / 276.200s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 共产 党来了苦变甜 / 东方明珠 · 215s · title_mismatch；小栗马 / 宝音得力格 · 157s · title_mismatch；小栗马 / 宝音得力格 · 159s · title_mismatch；小黑马 / 德德玛 · 106s · title_mismatch；小黑马 / 德德玛 · 109s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 民歌联唱（编花篮+四季歌+小黑马+三十里铺+南飞大雁+虹彩妹妹+五指山歌） / 李娜 · 276.2s · same_recording_duplicate |  |
| QQ | invalid_response | 民歌联唱 (编花篮+四季歌+小黑马+三十里铺+南飞大雁+虹彩妹妹+五指山歌) / 李娜 · 276s · selected；Right Here Waiting / Richard Marx · 262s · title_mismatch；九儿 / 韩红 · 152s · title_mismatch；你的眼神 / 蔡琴 · 230s · title_mismatch；吻别 / 张学友 · 300s · title_mismatch |  |

### 失败根因 · selection_reject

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

**itunes:1343759706 · QQ Music** · `resolver_metadata_unverified`

输入 · Find Me (Baba Stiltz & Samo DJ Remix) / Porches /  / 275.559s
清洗后 · Find Me (Baba Stiltz & Samo DJ Remix) / Porches /  / 275.559s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Find Me (Baba Stiltz & Samo DJ Remix) / Porches · 275s · eligible；All I Can Say Is / LOUIS of LNGSHOT · 169s · title_mismatch；END+ing / MINNIE · 221s · title_mismatch；FIND ME / Kouda · 126s · version_mismatch；FIND ME / w-inds. · 220s · version_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | Find Me (Baba Stiltz & Samo DJ Remix) / Porches · 275s · eligible | resolver_metadata_unverified |
| NetEase | empty | Find Me (Baba Stiltz & Samo DJ Remix) / Porches · 275.558s · selected；Be Apart / Porches · 185.853s · title_mismatch；Find Me / Porches · 227.651s · version_mismatch；Hour / Porches · 186.426s · title_mismatch；Itch / Porches · 144.599s · title_mismatch |  |
| QQ | empty |  |  |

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

**itunes:1571789893 · Kugou Music** · `unverified_partial_lyrics`

输入 · Ni Yi Ding Yao Xing Fu (DJ Remix) / Nakedsins /  / 378.799s
清洗后 · Ni Yi Ding Yao Xing Fu (DJ Remix) / Nakedsins /  / 378.799s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ni Yi Ding Yao Xing Fu (DJ Remix) / Nakedsins · 378s · eligible；Bei Ai (DJ Remix)(DJ Nakedsins版) / Nakedsins · 257s · title_mismatch；Duan Dian (Remix) / Nakedsins · 315s · title_mismatch；Fei Niao He Chan (Remix) / Nakedsins · 344s · title_mismatch；Hao Xin Fen Shou (Remix) / Nakedsins · 255s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | Ni Yi Ding Yao Xing Fu (DJ Remix) / Nakedsins · 379s · eligible | unverified_partial_lyrics |
| NetEase | empty | Ni Yi Ding Yao Xing Fu (DJ Remix) / Nakedsins · 378.799s · selected；Ni Yi Ding Yao Xing Fu / Eddie Chen · 400.213s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:1607510510 · NetEase Cloud Music** · `duration_risk`

输入 · 陪你到底 (光音坊 音樂DJ-Remix 2) / 廣東雨神 & 許華升 / 陪你到底 - EP / 265.930s
清洗后 · 陪你到底 (光音坊 音樂DJ-Remix 2) / 廣東雨神 & 許華升 / 陪你到底 - EP / 265.930s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 三年的赌注 / 广东雨神 · 254s · title_mismatch；不下雪的广东 / 广东雨神 · 232s · title_mismatch；与你同在 / 许华升、小美御姐 · 211s · title_mismatch；今升有你 / 许华升 · 232s · title_mismatch；华人心 / 广东雨神 · 298s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 陪你到底 (光音坊音乐dj remix) / 广东雨神/许华升 · 260.412s · selected；陪你到底 / 广东雨神 · 23.754s · version_mismatch；陪你到底 / 广东雨神/许华升 · 240.731s · version_mismatch；陪你到底 (DJ版) / 广东雨神/许华升 · 265.93s · title_mismatch；陪你到底 (《东斜西独》主题曲) / 广东雨神/许华升 · 240.731s · version_mismatch | duration_risk |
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

**itunes:1695697440 · NetEase Cloud Music** · `timeline_conflict`

输入 · 極致古風串燒 / 徐霞客 / 極致古風串燒 - Single / 116.062s
清洗后 · 極致古風串燒 / 徐霞客 / 極致古風串燒 - Single / 116.062s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 极致古风串烧 / 徐霞客 · 116s · eligible；极致古风串烧 / 徐霞客 · 116.088s · eligible | timeline_conflict |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 极致古风串烧 / 徐霞客 · 116.062s · selected | timeline_conflict |
| QQ | candidate | 极致古风串烧 / 徐霞客 · 116s · selected | timeline_conflict |

**itunes:1711581776 · IINA** · `resolver_metadata_unverified`

输入 · 01. 聞人聽書_ - 一笑江湖 (Remix).flac /  /  / 267.076s
清洗后 · 一笑江湖 (Remix) / 聞人聽書_ /  / 267.076s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一念一生叹 / 闻人听書_ · 251s · title_mismatch；一笑江湖 / 闻人听書_ · 208s · version_mismatch；一笑江湖 (DJHY、DJHY韩版) / 闻人听書_ · 142s · title_mismatch；一笑江湖 (DJ小瑞版) / 闻人听書_ · 165s · title_mismatch；一笑江湖 (DJ弹鼓版) / 闻人听書_ · 166s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | 一笑江湖 (Remix) / 闻人听書_ · 267s · eligible | resolver_metadata_unverified |
| NetEase | empty | 一笑江湖 (Remix) / 闻人听書_ · 267.158s · selected；一笑江湖 / 苏也莉 · 148.615s · version_mismatch；一笑江湖 / 闻人听書_ · 208.941s · version_mismatch；一笑江湖  (DJ小瑞版) / 闻人听書_ · 165.384s · title_mismatch；一笑江湖 (DJ小瑞版) / 闻人听書_ · 165.4s · title_mismatch |  |
| QQ | invalid_response | 一笑江湖 (Remix) / 闻人听書_ · 267s · selected；一笑江湖 / 七叔（叶泽浩） · 164s · version_mismatch；一笑江湖 / 姜姜 · 216s · version_mismatch；一笑江湖 / 闻人听書_ · 208s · version_mismatch；一笑江湖 (DJ小瑞版) / 闻人听書_ · 165s · title_mismatch |  |

### 失败根因 · source_miss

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

### 失败根因 · unclassified

**itunes:1214946164 · QQ Music** · `no_candidates`

输入 · Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa /  / 200.625s
清洗后 · Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa /  / 200.625s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix、Dua Lipa · 200s · eligible；Can't Give Up / LongTran Final、Zerenth · 127s · title_mismatch；Careless Whisper (氛围版) / 拖鞋pd、DJariium、DJ啊永 · 134s · title_mismatch；DAOMA FUNK / Waymon · 83s · title_mismatch；Heart / Waymon · 162s · title_mismatch |  |
| LRCLIB | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix Dua Lipa · 200.672s · ambiguous_gap；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 200s · eligible；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks remix) / Martin Garrix & Dua Lipa · 200s · eligible |  |
| LRCMux | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix · 201s · artist_mismatch |  |
| NetEase | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix/Dua Lipa/Brooks · 200.388s · artist_mismatch；Scared To Be Lonely (Brooks Remix) / Martin Garrix/Dua Lipa/Brooks · 200.69s · artist_mismatch；Scared To Be Lonely (Acoustic Version) / Martin Garrix/Dua Lipa · 257.357s · version_mismatch；Scared To Be Lonely (DubVision Remix) / Martin Garrix/Dua Lipa/DubVision · 190.866s · duration_over_8s；Scared To Be Lonely (OutaMatic Remix) / OutaMatic/Martin Garrix/Dua Lipa · 213.643s · duration_over_8s |  |
| QQ | empty |  |  |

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

**itunes:1430297566 · NetEase Cloud Music** · `no_candidates`

输入 · Medley da Gaiola (Dennis DJ Remix) / MC Kevin o Chris & DENNIS / Medley da Gaiola (Dennis DJ Remix) - Single / 240.000s
清洗后 · Medley da Gaiola (Dennis DJ Remix) / MC Kevin o Chris & DENNIS / Medley da Gaiola (Dennis DJ Remix) - Single / 240.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Medley da Gaiola (DENNIS Remix) / MC Kevin O Chris、DENNIS · 240s · eligible |  |
| LRCLIB | empty | Medley Da Gaiola - Dennis Dj Remix / Mc Kevin O Chris/Dennis Dj · 240s · artist_mismatch；Medley da Gaiola - Dennis DJ Remix / Dennis DJ feat. MC Kevin o Chris · 240s · artist_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | Medley da Gaiola (Dennis DJ Remix) / Dennis DJ/MC Kevin o Chris · 240.047s · artist_mismatch；Medley da Gaiola (Dennis DJ Remix) / MC Kevin o Chris/Dennis DJ · 240.039s · artist_mismatch；Medley da Gaiola (Dennis DJ Remix) / MC Kevin o Chris/Dennis DJ · 240.047s · artist_mismatch；Medley da Gaiola / Bonde da Chefia · 312.137s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:1441018583 · NetEase Cloud Music** · `no_candidates`

输入 · This Feeling (feat. Kelsea Ballerini) [Young Bombs Remix] / The Chainsmokers & Young Bombs / This Feeling (feat. Kelsea Ballerini) [Remixes] - EP / 176.027s
清洗后 · This Feeling (feat. Kelsea Ballerini) [Young Bombs Remix] / The Chainsmokers & Young Bombs / This Feeling (feat. Kelsea Ballerini) [Remixes] - EP / 176.027s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | This Feeling (Young Bombs Remix) / The Chainsmokers、Kelsea Ballerini、Young Bombs · 176s · artist_mismatch；Anmeis / Electronic Mortal、Electronic Ponos · 124s · title_mismatch；Cook Pardon / Electronic Mortal、Electronic Ponos · 118s · title_mismatch；Embrace / Late June · 227s · title_mismatch；Endless Sky (DJ顶级旋律) / Sixteen、Dr.Phonk、DreamSky · 141s · title_mismatch |  |
| LRCLIB | empty | This Feeling (feat. Kelsea Ballerini) - Young Bombs Remix / The Chainsmokers feat. Kelsea Ballerini & Young Bombs · 176s · artist_mismatch；This Feeling (feat. Kelsea Ballerini) - Young Bombs Remix / The Chainsmokers/Kelsea Ballerini/Young Bombs · 176s · artist_mismatch；This Feeling (feat. Kelsea Ballerini) - Young Bombs Remix / The Chainsmokers; Young Bombs; Kelsea Ballerini · 176s · artist_mismatch |  |
| LRCMux | empty | This Feeling (feat. Kelsea Ballerini) (Young Bombs Remix) / The Chainsmokers · 176s · artist_mismatch |  |
| NetEase | empty | This Feeling (Young Bombs Remix) / The Chainsmokers/Kelsea Ballerini/Young Bombs · 176.076s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1442269365 · NetEase Cloud Music** · `no_candidates`

输入 · Magical place (feat. IOVA) [Dj Dark & MD Dj Remix] / Dj Sava / Magical place (feat. IOVA) - Single / 188.000s
清洗后 · Magical place (feat. IOVA) [Dj Dark & MD Dj Remix] / Dj Sava / Magical place (feat. IOVA) - Single / 188.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Magical Place (Dj Dark & MD Dj Remix) / DJ Sava、IOVA、DJ Dark、MD DJ · 188s · eligible；Magical Place (Dj Dark & MD Dj Remix) / DJ Sava、IOVA、MD DJ、DJ Dark · 188s · eligible；Magical Place (MD Dj & Dj Dark Remix) / DJ Sava、IOVA、MD DJ、DJ Dark · 188s · eligible；Magical Place (Md Dj & Dj Dark Remix) / DJ Sava、IOVA · 188s · eligible；Magical Place (feat. Iova)(Dj Dark & MD Dj Remix Radio Edit) / DJ Sava、IOVA、DJ Dark、MD DJ · 188s · eligible |  |
| LRCLIB | empty | Magical place (feat. IOVA) [Dj Dark & MD Dj Remix] / Dj Sava feat. IOVA · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | empty | Magical Place (Dj Dark & MD Dj Remix) / DJ Sava · 188s · ambiguous_gap；Magical Place (feat. IOVA) (Dj Dark & MD Dj Remix) / DJ Sava · 187.53s · ambiguous_gap；Magical Place (feat. iova) (Dj Dark & MD Dj Remix) / DJ Sava · 188s · ambiguous_gap；Magical Place (MD Dj & Dj Dark Remix) / DJ Sava/IOVA · 188s · ambiguous_gap；Magical Place (feat. Iova) (Dj Dark & MD Dj Remix) / DJ Sava/IOVA/DJ Dark/MD DJ · 188s · ambiguous_gap |  |
| QQ | empty |  |  |

**itunes:1445291059 · YouTube Music** · `no_candidates`

输入 · Dj Snake & Marshmello - Let Me Love You (feat. Justin Bieber) [Marshmello Remix] [4K] / Dj Snake & Marshmello /  / 195.013s
清洗后 · Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / Dj Snake & Marshmello /  / 195.013s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Let Me Love You (Marshmello Remix) / DJ Snake、Marshmello、Justin Bieber · 180s · artist_mismatch；3D环绕 控制你的身体 (DJ版) / 9夏 · 237s · title_mismatch；Danger (重低音DJ) / DJ铁柱、Sixteen · 136s · title_mismatch；Halo Halo (DJ高燃版) / IVORY · 124s · title_mismatch；In The End (DJ硬曲旋律) / Sixteen、拖鞋pd、Ameriie · 153s · title_mismatch |  |
| LRCLIB | empty | Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / DJ Snake Marshmello · 180s · eligible；Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / DJ Snake & Marshmello · 181s · eligible；Let Me Love You (feat. Justin Bieber) [Marshmello Remix] / DJ Snake & Marshmello · 205s · eligible |  |
| LRCMux | empty | Let Me Love You / DJ Snake · 205s · version_mismatch |  |
| NetEase | empty | Let Me Love You (Marshmello Remix) / DJ Snake/Justin Bieber/Marshmello · 185.248s · artist_mismatch；Let Me Love You (Marshmello Remix) / DJ Snake/Marshmello/Justin Bieber · 180.013s · artist_mismatch；Let Me Love You / DJ Snake/Justin Bieber · 205.946s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:1445927701 · QQ Music** · `no_candidates`

输入 · Double Drums (DJ Dsl Mix) / Peace Orchestra /  / 329.400s
清洗后 · Double Drums (DJ Dsl Mix) / Peace Orchestra /  / 329.400s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Double Drums (DJ DSL Mix) / Peace Orchestra · 329s · eligible；Call Waiting (Original Mix) / Angel Guijarro · 387s · title_mismatch；Double Drum (Explicit) / Nesty · 208s · title_mismatch；Double Drum (Explicit) / Yrslilmari · 51s · title_mismatch；Double Drum (feat. Buck$)(Explicit) / Lil Rckless、Buck$ · 186s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | DOUBLE / ATM顶级玩家 · 239.865s · title_mismatch；DOUBLE / MAGIC OF LiFE · 235.508s · title_mismatch；Domination / Peace Orchestra · 515.413s · title_mismatch；Double / BoA · 206.843s · title_mismatch；Double / LITE · 246.914s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1506548163 · NetEase Cloud Music** · `no_candidates`

输入 · Dj Remix - Aamhi Maratha 24 Carate / Anand Shinde & Ganesh Limbhore / Dj Remix - Aamhi Maratha 24 Carate - Single / 185.585s
清洗后 · Dj Remix - Aamhi Maratha 24 Carate / Anand Shinde & Ganesh Limbhore / Dj Remix - Aamhi Maratha 24 Carate - Single / 185.585s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Dj Remix - Aamhi Maratha 24 Carate / Anand Shinde、Ganesh Limbhore · 185s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Dj Remix - Aamhi Maratha 24 Carate / Anand Shinde/Ganesh Limbhore · 185.585s · selected |  |
| QQ | empty |  |  |

**itunes:1541702508 · QQ Music** · `no_candidates`

输入 · Ji De (DJ Remix) / Nakedsins /  / 286.488s
清洗后 · Ji De (DJ Remix) / Nakedsins /  / 286.488s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ji De (DJ Remix) / Nakedsins · 286s · eligible；Bei Ai (DJ Remix)(DJ Nakedsins版) / Nakedsins · 257s · title_mismatch；Duan Dian (Remix) / Nakedsins · 315s · title_mismatch；Fei Niao He Chan (Remix) / Nakedsins · 344s · title_mismatch；Hao Xin Fen Shou (Remix) / Nakedsins · 255s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Ji De (DJ Remix) / Nakedsins · 286.487s · selected；Bei Ai (DJ Remix) / Nakedsins · 257.522s · title_mismatch；Bing Bian (DJ Remix) / Nakedsins · 268.656s · title_mismatch；Ce Lian (Remix) / Nakedsins · 314.769s · title_mismatch；Huang Hun (Remix) / Nakedsins · 316.627s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1548573273 · QQ Music** · `no_candidates`

输入 · Dj Remix / Tamborazo Mora Azul /  / 274.707s
清洗后 · Dj Remix / Tamborazo Mora Azul /  / 274.707s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Dj Remix / Tamborazo Mora Azul、Tradicional · 274s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Dj Remix / Tamborazo Mora Azul · 274.706s · selected |  |
| QQ | empty | Dj Remix Paling Santuy Bikin Tentram / DJ NICK PROJECT · 274.707s · title_mismatch；乱世巨星 / DJremix · 274.707s · title_mismatch；勉为其难DJ咚鼓版 / DJremix · 274.707s · title_mismatch；爱在有你的国度 / DJremix · 274.707s · title_mismatch |  |

### 版本失败 · cover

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

**itunes:1815467616 · Kugou Music** · `no_candidates`

输入 · 諾言 (cover: 李翊君) / 小賢 /  / 296.000s
清洗后 · 諾言 (cover: 李翊君) / 小賢 /  / 296.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 情陷红尘 / 李翊君 · 287s · title_mismatch；我爱你到底 / 李翊君 · 297s · title_mismatch；是否你真的不在乎 / 李翊君 · 276s · title_mismatch；爱像烛火 / 李翊君 · 269s · title_mismatch；爱得太深 / 李翊君 · 288s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 诺言 / 李翊君 · 298.8s · title_mismatch；诺言 / 李翊君 · 301.066s · title_mismatch；诺言 / 李翊君 · 301.107s · title_mismatch；诺言 (Cover 李翊君) / 黄靖轩 · 254.583s · duration_over_8s；诺言(Live) / 李翊君 · 318.229s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1815468495 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 下個路口見 (cover: MC豹兒) [2024新版] / 小馨飽飽 & 西罕 /  / 210.441s
清洗后 · 下個路口見 (cover: MC豹兒) [2024新版] / 小馨飽飽 & 西罕 /  / 210.441s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | UNO Y SOLO / Paiiint · 88s · title_mismatch；下个路口见 (DJ版) / MC豹儿 · 142s · title_mismatch；下个路口，见 / 稀 · 210s · title_mismatch；下个，路口，见 / Dr.Phonk · 223s · title_mismatch；下个，路口，见 / 李宇春 · 210s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 下个路口见 （甜御合唱） / 小馨饱饱/西罕 · 210.441s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1815481639 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 找一個字代替 (cover: 愛遇) / 郝琪力 / 流行翻唱 - Single / 203.611s
清洗后 · 找一個字代替 (cover: 愛遇) / 郝琪力 / 流行翻唱 - Single / 203.611s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 九百九十九朵玫瑰 / 邰正宵 · 255s · title_mismatch；再见亦是泪!? / 谭咏麟 · 266s · title_mismatch；再见亦是泪!? / 谭咏麟 · 267s · title_mismatch；再见亦是泪!? / 谭咏麟 · 269s · title_mismatch；再见亦是泪!? / 谭咏麟 · 270s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 人生如梦一场空 / 郝琪力 · 183.75s · title_mismatch；其实我们都有故事 (Live) / 郝琪力 · 172.501s · title_mismatch；我好喜欢你 / 郝琪力 · 254.16s · title_mismatch；我想成为你的人 / 郝琪力 · 195.51s · title_mismatch；找一个字代替 / 邰正宵 · 282s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1856844845 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 值得 (翻唱版) / 郝嘉璽 /  / 209.160s
清洗后 · 值得 (翻唱版) / 郝嘉璽 /  / 209.160s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Worth It / Kidz Bop Kids · 186s · title_mismatch；值得 / 付豪 · 244s · title_mismatch；值得 / 图钉姐 · 209s · title_mismatch；值得 / 大头针 · 226s · title_mismatch；值得 / 大头针 · 234s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Fangs of Future(翻唱版) / 一只伊 · 280s · title_mismatch；刺猬 / 朱麟懿 · 108.802s · title_mismatch；奥特曼之歌 (格斗之王)（柔昕 ） / 柔昕 · 118.536s · title_mismatch；奥特曼之歌 (翻唱版) / 节奏黑武士 · 133.332s · title_mismatch；徐陈義-只有我看得到 / ㅤ · 226.368s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1869949126 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 第一次 (溫柔女聲版) [翻唱版] / Milia /  / 240.259s
清洗后 · 第一次 (溫柔女聲版) [翻唱版] / Milia /  / 240.259s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Peter Pan / Kelsea Ballerini · 200s · title_mismatch；我等到花儿也谢了 / 彭小雨 · 120s · title_mismatch；烟幕 / 陈忻玥 · 247s · title_mismatch；第一次 / Anmi · 260s · title_mismatch；第一次 / 刘思思 · 257s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Nothing‘s New (温柔女声版) / Slow_777 · 79.255s · title_mismatch；别再说我们只是过客 / 林沫沫 · 249.645s · title_mismatch；后来（温柔女声版） / 西罕 · 335.395s · title_mismatch；敢爱敢做(大肥鱼女声版) / 小小大肥鱼 · 300.012s · title_mismatch；泪海（温柔女声版） / 七禾 · 299.008s · title_mismatch |  |
| QQ | empty | Legends Never Die 传奇永不熄 / 英雄联盟/Against the Current · 235s · title_mismatch；Prima Oară / Kamelia/Studio 66 · 220s · title_mismatch；The Day You Went Away / M2M · 222s · title_mismatch；一万次悲伤 / 逃跑计划 · 255s · title_mismatch；下一步，请微笑 / 夏欧 · 245s · title_mismatch |  |

**itunes:1869949129 · Kugou Music** · `no_candidates`

输入 · 未來的自己 (溫柔女聲R&B版) [翻唱版] / Milia /  / 230.946s
清洗后 · 未來的自己 (溫柔女聲R&B版) [翻唱版] / Milia /  / 230.946s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 未来的自己 (温柔女声R&B版)(翻唱版) / Milia · 230s · eligible；Bad Boy / 禹智智 · 112s · title_mismatch；一个像夏天一个像秋天 / 官绵（赵小臭） · 248s · title_mismatch；大叔不要跑 / 官绵（赵小臭） · 188s · title_mismatch；小幸运 / 官绵（赵小臭） · 288s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | La Unica Tropical / Milia · 182.759s · title_mismatch；你对我的了解 无声的告别 / Milia · 123.587s · title_mismatch；初めての約束 / Milia · 243s · title_mismatch；未来的自己 / BiuBiu · 192.319s · title_mismatch；未来的自己 / Vince渊 · 274.6s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1869949136 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 月牙灣 (R&B) [翻唱版] / Milia / 旋律記憶 / 121.254s
清洗后 · 月牙灣 (R&B) [翻唱版] / Milia / 旋律記憶 / 121.254s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 月牙湾 / 刘心 · 226s · title_mismatch；月牙湾 / 刘至佳 · 245s · title_mismatch；月牙湾 / 安崎 · 278s · title_mismatch；月牙湾 / 庄心妍 · 267s · title_mismatch；月牙湾 / 曹一阳 · 230s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 月牙湾 / F.I.R. · 305.991s · title_mismatch；月牙湾 / 大碗小面 · 249.479s · title_mismatch；月牙湾 / 微醺Susie · 241.512s · title_mismatch；月牙湾 / 等一下就回家 · 217.528s · title_mismatch；月牙湾 / 马丹妮丫蛋蛋/沈虫虫 · 233.714s · title_mismatch |  |
| QQ | empty | ZOO (伴奏) / Milia · 259s · title_mismatch；圣诞铃 / Milia · 167s · title_mismatch；失眠_(R&B) (翻唱版) / Milia · 224s · title_mismatch；尼克狐尼克 / JackyWu/Milia · 109s · title_mismatch；开始懂了(R&B) (翻唱版) / Milia · 262s · title_mismatch |  |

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
| LRCLIB | empty | Scared To Be Lonely (Brooks Remix) / Martin Garrix Dua Lipa · 200.672s · ambiguous_gap；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 200s · eligible；Scared To Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks Remix) / Martin Garrix & Dua Lipa · 201s · eligible；Scared to Be Lonely (Brooks remix) / Martin Garrix & Dua Lipa · 200s · eligible |  |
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

### 质量 · too_short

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
