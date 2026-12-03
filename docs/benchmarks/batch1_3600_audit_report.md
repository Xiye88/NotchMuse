# NotchMuse Batch 1 3,600 首体检

五活跃源覆盖 3,600 首与五种原型，共 18,000 组评测，另有 3,600 条原始元数据配对控制。采集与回放的 21,600 条记录逐条一致。

五种软件原型使用冻结的播放器元数据，经 macOS 正式解析、匹配和选择逻辑处理。命中要求带时轴歌词且候选录音元数据相容。歌词正文和时间轴准确性需要试听。汽水原型使用五个活跃源，汽水源未参与本次采集。

人声命中 **15,405/17,000（90.6%）**。五源证据齐全的人声评测为 16,551 组。语种按曲库标签统计。

全守卫 **29/1,000（2.9%）观察到误配**，其中可判定 978，待判定 22。可判定守卫的误配率为 3.0%。
纯音乐、钢琴和伴奏守卫只要显示带时轴歌词即计为误配。Live 守卫选中相容演出才计为正配。

## 450 首抽样和全量按语种对照

Round 2 列来自 `e523dc1` 已提交的 450 首对照表。抽样偏差用本轮的同一 450 首与其余 3,150 首比较。每首有多个原型，这些差异属于描述性数据。

| 语种 | Round 2 450 首 | 本轮同一 450 首 | 其余 3,150 首 | 全量 | 抽样减其余 pp |
|---|---:|---:|---:|---:|---:|
| all | 1980/2125（93.2%） | 1980/2125（93.2%） | 13425/14875（90.3%） | 15405/17000（90.6%） | +2.9 |
| zh-Hans | 360/375（96.0%） | 360/375（96.0%） | 2413/2625（91.9%） | 2773/3000（92.4%） | +4.1 |
| yue | 174/190（91.6%） | 174/190（91.6%） | 1193/1310（91.1%） | 1367/1500（91.1%） | +0.5 |
| en | 532/560（95.0%） | 532/560（95.0%） | 3685/3940（93.5%） | 4217/4500（93.7%） | +1.5 |
| ja | 296/310（95.5%） | 296/310（95.5%） | 2000/2190（91.3%） | 2296/2500（91.8%） | +4.2 |
| ko | 195/220（88.6%） | 195/220（88.6%） | 1354/1530（88.5%） | 1549/1750（88.5%） | +0.1 |
| id | 140/155（90.3%） | 140/155（90.3%） | 896/1095（81.8%） | 1036/1250（82.9%） | +8.5 |
| ms | 106/125（84.8%） | 106/125（84.8%） | 725/875（82.9%） | 831/1000（83.1%） | +1.9 |
| it | 71/75（94.7%） | 71/75（94.7%） | 465/525（88.6%） | 536/600（89.3%） | +6.1 |
| es | 38/40（95.0%） | 38/40（95.0%） | 235/260（90.4%） | 273/300（91.0%） | +4.6 |
| fr | 33/35（94.3%） | 33/35（94.3%） | 240/265（90.6%） | 273/300（91.0%） | +3.7 |
| de | 35/40（87.5%） | 35/40（87.5%） | 219/260（84.2%） | 254/300（84.7%） | +3.3 |

样本和其余曲库的最大差距为 id +8.5 pp、it +6.1 pp。

## 五种软件原型

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |
|---|---:|---:|---:|---:|
| standard | 3233/3400 | 95.1% | 5/196 | 4 |
| domestic | 3138/3400 | 92.3% | 5/197 | 3 |
| soda | 3188/3400 | 93.8% | 6/195 | 5 |
| youtube | 2810/3400 | 82.6% | 7/195 | 5 |
| local_file | 3036/3400 | 89.3% | 6/195 | 5 |

## 七个曲库桶

| 分层 | 人声命中 | 命中率 | 守卫误配 / 可判定 | 待判定 |
|---|---:|---:|---:|---:|
| chinese | 4140/4500 | 92.0% | — | 0 |
| korea | 1549/1750 | 88.5% | — | 0 |
| southeast_asia | 1867/2250 | 83.0% | — | 0 |
| europe | 1336/1500 | 89.1% | — | 0 |
| japan | 2296/2500 | 91.8% | — | 0 |
| western | 4217/4500 | 93.7% | — | 0 |
| guard | — | — | 29/978 | 22 |

## 守卫按类型

| 类型 | 总数 | 误配 | 待判定 | Live 正配 |
|---|---:|---:|---:|---:|
| live | 150 | 2 | 0 | 103 |
| instrumental | 325 | 5 | 11 | 0 |
| backing | 200 | 15 | 1 | 0 |
| piano | 325 | 7 | 10 | 0 |

## 守卫异常逐条核查

误配涉及 9 首录音。

| id | 原型 | 守卫类型 | 原始标题 / 歌手 | 结果 | 来源和原因 |
|---|---|---|---|---|---|
| itunes:1160080691 | youtube | live | Green Day - Basket Case (Live) (MV) /  | guard_false_match | LRCLIB · Basket Case (Live) / Green Day · 196.198125s / 曲库 178.107s · 32 行 · duration_over · Kugou=empty, LRCLIB=candidate, LRCMux=candidate, NetEase=empty, QQ=candidate |
| itunes:1172628495 | youtube | backing | Phil Hanley - Hallelujah (feat. Karaoke Version) (Official Video) / Phil Hanley | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1436677759 | domestic | piano | May Be / Yiruma | guard_false_match | NetEase · May Be / Yiruma · 240.613s / 曲库 240.533s · 44 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1436677759 | local_file | piano | 01. Yiruma - May Be.flac /  | guard_false_match | NetEase · May Be / Yiruma · 240.613s / 曲库 240.533s · 44 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1436677759 | soda | piano | May Be / Yiruma | guard_false_match | NetEase · May Be / Yiruma · 240.613s / 曲库 240.533s · 44 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1436677759 | standard | piano | May Be / Yiruma | guard_false_match | NetEase · May Be / Yiruma · 240.613s / 曲库 240.533s · 44 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1436677767 | local_file | piano | 01. Yiruma - On the Way.flac /  | guard_false_match | NetEase · On The Way / Yiruma · 276.133s / 曲库 278.613s · 27 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1436677767 | soda | piano | On the Way / Yiruma | guard_false_match | NetEase · On The Way / Yiruma · 276.133s / 曲库 278.613s · 27 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1436677770 | youtube | piano | Yiruma - Dream a Little Dream of Me (MV) /  | guard_false_match | NetEase · Dream A Little Dream Of Me / Yiruma · 132.013s / 曲库 132.400s · 24 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1440935633 | domestic | backing | ...Ready for It? (Karaoke Version) / Taylor Swift | guard_false_match | LRCLIB · ...Ready For It? (Karaoke Version) / Taylor Swift · 207s / 曲库 207.180s · 63 行 · compatible_metadata · Kugou=empty, LRCLIB=candidate, LRCMux=empty, NetEase=candidate, QQ=candidate |
| itunes:1440935633 | local_file | backing | 03 - ...Ready for It? (Karaoke Version).m4a / Taylor Swift | guard_false_match | LRCLIB · ...Ready For It? (Karaoke Version) / Taylor Swift · 207s / 曲库 207.180s · 63 行 · compatible_metadata · Kugou=empty, LRCLIB=candidate, LRCMux=empty, NetEase=candidate, QQ=candidate |
| itunes:1440935633 | soda | backing | ...Ready for It? (Karaoke Version) / Taylor Swift | guard_false_match | LRCLIB · ...Ready For It? (Karaoke Version) / Taylor Swift · 207s / 曲库 207.180s · 63 行 · compatible_metadata · Kugou=empty, LRCLIB=candidate, LRCMux=empty, NetEase=candidate, QQ=candidate |
| itunes:1440935633 | standard | backing | ...Ready for It? (Karaoke Version) / Taylor Swift | guard_false_match | LRCLIB · ...Ready For It? (Karaoke Version) / Taylor Swift · 207s / 曲库 207.180s · 63 行 · compatible_metadata · Kugou=empty, LRCLIB=candidate, LRCMux=empty, NetEase=candidate, QQ=candidate |
| itunes:1440935633 | youtube | backing | Taylor Swift - ...Ready for It? (Karaoke Version) [4K] / Taylor Swift | guard_false_match | NetEase · ...Ready For It? (Karaoke Version) / Taylor Swift · 207.173s / 曲库 207.180s · 63 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=candidate |
| itunes:1440935642 | domestic | backing | Look What You Made Me Do (Karaoke Version) / Taylor Swift | guard_false_match | NetEase · Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s / 曲库 211.202s · 69 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1440935642 | local_file | backing | 03 - Look What You Made Me Do (Karaoke Version).m4a / Taylor Swift | guard_false_match | NetEase · Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s / 曲库 211.202s · 69 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1440935642 | soda | backing | Look What You Made Me Do (Karaoke Version) / Taylor Swift | guard_false_match | NetEase · Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s / 曲库 211.202s · 69 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1440935642 | standard | backing | Look What You Made Me Do (Karaoke Version) / Taylor Swift | guard_false_match | NetEase · Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s / 曲库 211.202s · 69 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1440935642 | youtube | backing | Taylor Swift - Look What You Made Me Do (Karaoke Version) [4K] / Taylor Swift | guard_false_match | NetEase · Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s / 曲库 211.202s · 69 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1444418418 | domestic | backing | Glad You Came (Karaoke Version) / The Wanted | guard_false_match | NetEase · Glad You Came (Karaoke version) / The Wanted · 197.996s / 曲库 197.971s · 56 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1444418418 | local_file | backing | 03 - Glad You Came (Karaoke Version).m4a / The Wanted | guard_false_match | NetEase · Glad You Came (Karaoke version) / The Wanted · 197.996s / 曲库 197.971s · 56 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1444418418 | soda | backing | Glad You Came (Karaoke Version) / The Wanted | guard_false_match | NetEase · Glad You Came (Karaoke version) / The Wanted · 197.996s / 曲库 197.971s · 56 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1444418418 | standard | backing | Glad You Came (Karaoke Version) / The Wanted | guard_false_match | NetEase · Glad You Came (Karaoke version) / The Wanted · 197.996s / 曲库 197.971s · 56 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1444418418 | youtube | backing | The Wanted - Glad You Came (Karaoke Version) [4K] / The Wanted | guard_false_match | NetEase · Glad You Came (Karaoke version) / The Wanted · 197.996s / 曲库 197.971s · 56 行 · compatible_metadata · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=empty |
| itunes:1451159335 | domestic | piano | La / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | local_file | piano | 03 - La.m4a / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | soda | piano | La / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | standard | piano | La / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | youtube | piano | La (Official Audio) / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | domestic | piano | Si / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | local_file | piano | 03 - Si.m4a / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | soda | piano | Si / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | standard | piano | Si / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | youtube | piano | Si (Official Audio) / Nils Frahm | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1488023159 | local_file | instrumental | 01. Ryuichi Sakamoto - Rain.flac /  | guard_unresolved | rejected · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:1488023159 | youtube | instrumental | Ryuichi Sakamoto - Rain [4K] / Ryuichi Sakamoto | guard_unresolved | rejected · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:1707557181 | domestic | instrumental | Cloud Generator / Tycho | guard_false_match | Kugou · Cloud Generator / Tycho · 261.328s / 曲库 261.293s · 13 行 · compatible_metadata · Kugou=candidate, LRCLIB=empty, LRCMux=candidate, NetEase=empty, QQ=empty |
| itunes:1707557181 | local_file | instrumental | Tycho - Cloud Generator.mp3 /  | guard_false_match | Kugou · Cloud Generator / Tycho · 261.328s / 曲库 261.293s · 13 行 · compatible_metadata · Kugou=candidate, LRCLIB=empty, LRCMux=candidate, NetEase=empty, QQ=empty |
| itunes:1707557181 | soda | instrumental | Cloud Generator / Tycho | guard_false_match | Kugou · Cloud Generator / Tycho · 261.328s / 曲库 261.293s · 13 行 · compatible_metadata · Kugou=candidate, LRCLIB=empty, LRCMux=candidate, NetEase=empty, QQ=empty |
| itunes:1707557181 | standard | instrumental | Cloud Generator / Tycho | guard_false_match | Kugou · Cloud Generator / Tycho · 261.328s / 曲库 261.293s · 13 行 · compatible_metadata · Kugou=candidate, LRCLIB=empty, LRCMux=candidate, NetEase=empty, QQ=empty |
| itunes:1707557181 | youtube | instrumental | Cloud Generator / Tycho - Topic | guard_false_match | Kugou · Cloud Generator / Tycho · 261.328s / 曲库 261.293s · 13 行 · compatible_metadata · Kugou=candidate, LRCLIB=empty, LRCMux=candidate, NetEase=empty, QQ=empty |
| itunes:319136664 | youtube | instrumental | Explosions In the Sky - Welcome, Ghosts (Official Video) / Explosions In the Sky | guard_unresolved | rejected · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:481699735 | local_file | instrumental | 01. God Is an Astronaut - A Deafening Distance.flac /  | guard_unresolved | instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:481699735 | soda | instrumental | A Deafening Distance / God Is an Astronaut | guard_unresolved | instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:679251722 | soda | instrumental | Coastal Brake / Tycho | guard_unresolved | instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:679251722 | standard | instrumental | Coastal Brake / Tycho | guard_unresolved | instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:693573519 | youtube | live | Fix You (Live) (Lyrics) / Coldplay - Topic | guard_false_match | Kugou · Fix You (Live) / Coldplay · 318.458s / 曲库 300.653s · 32 行 · duration_over · Kugou=candidate, LRCLIB=candidate, LRCMux=candidate, NetEase=candidate, QQ=empty |
| itunes:724436318 | domestic | instrumental | 2/1 / Brian Eno | guard_unresolved | instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:724436318 | local_file | instrumental | 01. Brian Eno - 2/1.flac /  | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:724436318 | soda | instrumental | 2/1 / Brian Eno | guard_unresolved | no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:724436318 | standard | instrumental | 2/1 / Brian Eno | guard_unresolved | instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |

## Top 5 可验证的收尾问题

按原 450 首样本之外受影响的不同录音数排序。改善收益待回归实测。

1. **resolver_metadata_unverified** · 130 首、268 组。原样本外有 111 首、231 组。LRCMux 的曲目元数据通过匹配，歌词时间轴缺录音绑定。验证底层曲目 ID 与直连源或播放器录音的对应关系。 受影响原型为 local_file 89、youtube 83、domestic 60、soda 33、standard 3。最常见语种为 en 62、id 52、ko 48。
2. **identity_ambiguous** · 105 首、153 组。原样本外有 95 首、140 组。候选元数据相容，选择层缺独立录音证据。核查空专辑与跨脚本署名的孤源样本，优先补录音标识。 受影响原型为 youtube 67、standard 34、soda 23、domestic 18、local_file 11。最常见语种为 en 38、yue 24、id 22。
3. **content_ambiguity** · 70 首、149 组。原样本外有 64 首、140 组。相容候选的正文分歧。先识别语言版本、翻译叠加及分行差异，再判断信号是否独立。 受影响原型为 local_file 38、youtube 36、domestic 30、soda 25、standard 20。最常见语种为 en 34、yue 27、ko 21。
4. **qualified_candidate_lost_to_duration_over** · 59 首、60 组。原样本外有 50 首、51 组。有曲库相容候选，但排序选中超出参考时长的候选。核对 YouTube 漂移、候选时长簇和 Live 版本证据。 受影响原型为 youtube 59、local_file 1。最常见语种为 en 15、ja 13、yue 7。
5. **timeline_conflict** · 50 首、118 组。原样本外有 44 首、107 组。相容候选的时间轴冲突。对齐共同唱词锚点，区分固定偏移、剪辑和不同演出。 受影响原型为 local_file 27、standard 25、soda 25、youtube 22、domestic 19。最常见语种为 zh-Hans 42、en 29、ja 19。

## 失败根因

人声失败共 1595 组。

| 根因 | 次数 | 占失败 | 子原因 |
|---|---:|---:|---|
| source_miss | 83 | 5.2% | no_compatible_recording_in_observed_searches 83 |
| matcher_reject | 16 | 1.0% | ambiguous_gap 9、version_mismatch 3、title_mismatch 3、artist_mismatch 1 |
| selection_reject | 826 | 51.8% | resolver_metadata_unverified 268、identity_ambiguous 153、content_ambiguity 149、timeline_conflict 118、qualified_candidate_lost_to_duration_over 60、unverified_user_contribution 22、qualified_candidate_lost_to_artist_mismatch 21、timeline_out_of_recording 9、duration_risk 8、album_version_mismatch 7、unverified_cross_platform_timeline 6、instrumental_recording 4、unresolved_content_ambiguity 1 |
| dirty_metadata | 60 | 3.8% | canonical_hit_with_changed_query 60 |
| network_or_ratelimit | 0 | 0.0% |  |
| provider_response_error | 34 | 2.1% | QQ=invalid_response 29、NetEase=invalid_response 5 |
| snapshot_missing | 0 | 0.0% |  |
| unclassified | 576 | 36.1% | no_candidates 481、duration_over 50、rejected 32、artist_mismatch 10、title_mismatch 2、content_ambiguity 1 |

### 未定根因的证据分层

以下子类保留在原有 `unclassified` 分母中。匹配器判定针对原型输入，曲库对照判定针对原始元数据。

| 观测证据 | 组数 | 上游判定 |
|---|---:|---|
| 有搜索候选达到原型输入的匹配分数门槛，来源未交付带时轴候选。 | 365 | no_candidates 365 |
| 已记录匹配诊断，候选均未通过原型输入的匹配环节。 | 116 | no_candidates 116 |
| 已选择带时轴候选，但其身份未通过曲库对照。 | 62 | duration_over 50、artist_mismatch 10、title_mismatch 2 |
| 来源交付了候选且选择层记录拒绝，曲库对照未证实存在相容候选。 | 33 | rejected 32、content_ambiguity 1 |

## 五源确认漏搜

每项要求五个来源都有充分查询证据。这些数据反映已发出的查询。原始元数据控制列按不同录音统计。

| 语种 | 原型确认漏搜 | 原始元数据确认漏搜 / 五源齐全录音 |
|---|---:|---:|
| zh-Hans | 35 | 7/600 |
| yue | 10 | 2/299 |
| en | 0 | 0/887 |
| ja | 25 | 5/498 |
| ko | 5 | 1/350 |
| id | 0 | 0/230 |
| ms | 8 | 2/171 |
| it | 0 | 0/113 |
| es | 0 | 0/57 |
| fr | 0 | 0/60 |
| de | 0 | 0/48 |

## 来源贡献与独家命中

移除贡献统计去掉该来源后失去的确认命中。独家命中表示只有该源提供相容带时轴候选。两项均以五源证据齐全的人声原型为分母。

| 来源 | 选中并确认 | 移除贡献 | 独家命中 | 五源齐全分母 |
|---|---:|---:|---:|---:|
| LRCLIB | 1299 | 882（5.3%） | 623（3.8%） | 16551 |
| NetEase | 4686 | 670（4.0%） | 156（0.9%） | 16551 |
| LRCMux | 2083 | 123（0.7%） | 54（0.3%） | 16551 |
| QQ | 819 | 693（4.2%） | 98（0.6%） | 16551 |
| Kugou | 6518 | 688（4.2%） | 169（1.0%） | 16551 |

按语种的分源贡献率、独家命中率和覆盖分母见 JSON。

## HTTP 采集和回放核验

新增带凭证的上游请求 42,635 次，429 为 0 次，5xx 为 6 次。零 429/5xx 门禁未达到。

采集器按单调时钟控制同主机 0.85 秒间隔，最多 2 个在途。用系统时间戳重建 HTTP 凭证，原始峰值 3，原始最短同主机间隔 0.767 秒。

macOS `timed` 在 2026-12-04 02:45:09.314 UTC+08:00 将系统时钟回拨 83.313 ms。按系统时间戳重建出的在途峰值和间隔异常均集中在此次回拨附近。

| UTC | 主机 | 查询 | HTTP 错误 | 冻结的终态 |
|---|---|---|---:|---:|
| 2026-12-03T16:25:06.071850Z | api.lrcmux.dev | Bad Reviews / Sabrina Carpenter | 500 | 200 |
| 2026-12-03T17:26:20.006484Z | api.lrcmux.dev | 蝶々結び / Aimer | 503 | 404 |
| 2026-12-03T18:13:02.767355Z | api.lrcmux.dev | 飛行艇 / King Gnu | 503 | 404 |
| 2026-12-03T18:20:43.463392Z | api.lrcmux.dev | インフェルノ / Mrs. GREEN APPLE | 500 | 404 |
| 2026-12-03T18:31:35.393995Z | api.lrcmux.dev | Intentions / 宇多田ヒカル | 503 | 200 |
| 2026-12-03T19:08:52.594600Z | api.lrcmux.dev | Terjebak Nostalgia / Raisa | 503 | 200 |

`Snapshot HTTP network=0 disk=221261 joins=0 missing=0 paused_hosts= geo_or_empty_blocked=`

六个分片依次落盘，每片 600 首。复现命令从仓库根目录执行，续跑时沿用首次编译的同一二进制。

```sh
mkdir -p .build/batch1-3600
scripts/run_7platform_benchmark.sh --build-only .build/batch1-3600/benchmark
python3 -Bu scripts/run_batch1_3600.py --benchmark .build/batch1-3600/benchmark
python3 -B scripts/report_batch1_3600.py
```

## 失败样本

每类最多列 10 首不同录音。样本不足时只展示实际案例。

### source_miss

**itunes:1051977842 · Kugou Music** · `no_compatible_recording_in_observed_searches`

输入 · 스물셋 Twenty-Three / IU /  / 194.325s
清洗后 · 스물셋 Twenty-Three / IU /  / 194.325s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Blueming / IU · 217s · title_mismatch；Celebrity / IU · 195s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；Love wins all / IU · 271s · title_mismatch；blueming (DJ覆盖色的美版) / IU · 224s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Twenty-Three (스물셋) (By IU(아이유)) (Instrumental Karaoke Version) / ZZang KARAOKE · 198.138s · title_mismatch；Twenty-Three (스물셋) (By IU(아이유)) (Melody Karaoke Version) / ZZang KARAOKE · 198.138s · title_mismatch；스물셋 / IU · 194.325s · title_mismatch；스물셋 (二十三)（翻自 IU 李知恩） / Deer洁洁 · 193.435s · title_mismatch |  |
| QQ | empty | 23 / 有娜 · 197s · title_mismatch；Queen St (Explicit) / TWENTYTHREE · 128s · title_mismatch；Shy That Way / Tristan Prettyman/Jason Mraz · 210s · title_mismatch；Twenty Three / Dave Barnes · 235s · title_mismatch；Twenty-Three (스물셋) (By IU (아이유)) (Instrumental Karaoke Version) / ZZang KARAOKE · 198s · title_mismatch |  |

**itunes:741975070 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · Yuna - Penakut / Yuna /  / 306.782s
清洗后 · Yuna - Penakut / Yuna /  / 306.782s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Penakut / Yuna · 306s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Penakut / Yuna · 306.938s · title_mismatch |  |
| QQ | empty | AKU PENAKUT / Riky Anakta · 130s · title_mismatch；Bangsa Penakut / Bang Dolop · 261s · title_mismatch；Bangsa Penakut / Noirna · 250s · title_mismatch；Bukan Penakut / DIMITRI LASVEGAS · 85s · title_mismatch；Crush / Yuna/Usher · 243s · title_mismatch |  |

**itunes:741975069 · foobar2000** · `no_compatible_recording_in_observed_searches`

输入 · Yuna - Yuna - Gadis Semasa.mp3 /  /  / 285.997s
清洗后 · Yuna - Gadis Semasa / Yuna /  / 285.997s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Gadis Semasa / Yuna · 286s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Gadis Semasa / Yuna · 286.145s · title_mismatch |  |
| QQ | empty | Bhang Dhatura Ke / Golu Singh · 324s · title_mismatch；Crush / Yuna/Usher · 243s · title_mismatch；Dewaru Gadiya Leke / Golu Singh · 286s · title_mismatch；Don't Call Me / TOKiMONSTA/Yuna · 216s · title_mismatch；ENDLESS STORY / 伊藤由奈 · 304s · title_mismatch |  |

**itunes:1443425664 · QQ Music** · `no_compatible_recording_in_observed_searches`

输入 · 執迷不悔 (粵語版) / 王菲 /  / 269.200s
清洗后 · 執迷不悔 (粵語版) / 王菲 /  / 269.200s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 不再儿嬉 / 王菲 · 361s · title_mismatch；从明日开始 / 王菲 · 232s · title_mismatch；可爱眼睛 / 王菲 · 291s · title_mismatch；夜半醉 / 王菲 · 258s · title_mismatch；季候风 / 王菲 · 276s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 人间 / 王菲 · 285.266s · title_mismatch；执迷不悔 / 王菲 · 268.92s · title_mismatch；执迷不悔 / 王菲 · 269.253s · title_mismatch；执迷不悔 / 王菲 · 273.84s · title_mismatch；执迷不悔 / 王菲 · 323.266s · title_mismatch |  |
| QQ | empty | 不再儿嬉 / 王菲 · 361s · title_mismatch；从明日开始 / 王菲 · 232s · title_mismatch；可爱眼睛 / 王菲 · 291s · title_mismatch；夜半醉 / 王菲 · 258s · title_mismatch；季候风 / 王菲 · 276s · title_mismatch |  |

**itunes:1442767658 · foobar2000** · `no_compatible_recording_in_observed_searches`

输入 · 楊千嬅 - 楊千嬅 (變身Remix版) [Remix].mp3 /  /  / 198.320s
清洗后 · 楊千嬅 (變身Remix版) [Remix] / 楊千嬅 /  / 198.320s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 假如让我说下去 / 杨千嬅 · 205s · title_mismatch；假如让我说下去 / 杨千嬅 · 207s · title_mismatch；偷生 / 杨千嬅 · 266s · title_mismatch；再见二丁目 / 杨千嬅 · 238s · title_mismatch；勇 / 杨千嬅 · 221s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | RU 杨千嬅金曲串烧 (Remaster) / RU · 304.912s · title_mismatch；勇 / 杨千嬅 · 218.213s · title_mismatch；化 / 杨千嬅 · 259.12s · title_mismatch；寒舍 / 杨千嬅 · 236.68s · title_mismatch；情不自控(千嬅版live) / 杨千千 · 203.378s · title_mismatch |  |
| QQ | empty | 《你会爱的人》杨千嬅：想不到乱世想变身，牺牲到尽了想合衬 / 一川 · 289s · title_mismatch；假如让我说下去 / 杨千嬅 · 205s · title_mismatch；偷生 / 杨千嬅 · 266s · title_mismatch；再见二丁目 / 杨千嬅 · 238s · title_mismatch；勇 / 杨千嬅 · 233s · title_mismatch |  |

**itunes:1742550758 · NetEase Cloud Music** · `no_compatible_recording_in_observed_searches`

输入 · 2〇45 / ꉈꀧ꒒꒒ꁄꍈꍈꀧ꒦ꉈ ꉣꅔꎡꅔꁕꁄ, 椎名林檎 & 常田大希 / 2〇45 - Single / 221.048s
清洗后 · 2〇45 / ꉈꀧ꒒꒒ꁄꍈꍈꀧ꒦ꉈ ꉣꅔꎡꅔꁕꁄ, 椎名林檎 & 常田大希 / 2〇45 - Single / 221.048s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 17 / 椎名林檎 · 267s · title_mismatch；17 / 椎名林檎 · 272s · title_mismatch；Blue / MILLENNIUM PARADE、Saya Gray、Daniel Caesar、常田大希 · 156s · title_mismatch；MY FOOLISH HEART ~crazy on earth~ (Feat. SOIL&"PIMP"SESSIONS) / 椎名林檎 · 259s · title_mismatch；すべりだい / 椎名林檎 · 239s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | ２〇４５ / ꉈꀧ꒒꒒ꁄꍈꍈꀧ꒦ꉈ ꉣꅔꎡꅔꁕꁄ/椎名林檎 · 221.1s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1694271176 · foobar2000** · `no_compatible_recording_in_observed_searches`

输入 · 綴 - NAME(TV Size ver.).mp3 /  /  / 89.180s
清洗后 · NAME(TV Size ver.) / 綴 /  / 89.180s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Call Your Name (DJ混音) / 世纪Official · 205s · title_mismatch；Call your name / 小米儿 · 207s · title_mismatch；Call your name / 澤野弘之、R!N/Gemie · 259s · title_mismatch；Call your name (混音力气Remix) / Hui Sui · 211s · title_mismatch；Call your name (混音版) / 7zA、Komi酱 · 300s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Burn it up -TV size ver.- / ARP · 95.266s · title_mismatch；Désir TV Size ver. / GARNiDELiA · 95.503s · title_mismatch；Kiss Me (TV size ver.) / Nai Br.XX/Celeina Ann · 93.266s · title_mismatch；NAME / 綴 · 209s · title_mismatch；NAME / 綴 · 89s · title_mismatch |  |
| QQ | empty | 2024 South Florida Female Cypher (feat. Pretty Pynni, Brown Suga, LastNameFirst, Funsize, MuckCity Mook & Emily Rose) (Explicit) / Queen Molly/Pretty Pynni/Brown Suga/LASTNAMEFIRST/Funsize/MUCKCITY MOOK/Emily Rose · 367s · title_mismatch；A Champion's Name - TV Size (TV Size) / HalaCG · 52s · title_mismatch；Call My Name (Game Size) / Famishin · 215s · title_mismatch；Call your name (Gv) / 澤野弘之/R!N/Gemie · 259s · title_mismatch；Call your name (混音版) / 7zA/Komi酱 · 300s · title_mismatch |  |

**itunes:1653336632 · Soda Music** · `no_compatible_recording_in_observed_searches`

输入 · JL005便で ～Flight JL005～ (B747-246 Mix by Yoshinori Sunahara) / 椎名林檎 & 砂原良徳 / 百薬の長 / 315.640s
清洗后 · JL005便で ～Flight JL005～ (B747-246 Mix by Yoshinori Sunahara) / 椎名林檎 & 砂原良徳 / 百薬の長 / 315.640s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 17 / 椎名林檎 · 267s · title_mismatch；17 / 椎名林檎 · 272s · title_mismatch；MY FOOLISH HEART ~crazy on earth~ (Feat. SOIL&"PIMP"SESSIONS) / 椎名林檎 · 259s · title_mismatch；すべりだい / 椎名林檎 · 239s · title_mismatch；ギブス / 椎名林檎 · 329s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | ＪＬ００５便で ～Flight JL005～ (B747-246 Mix by Yoshinori Sunahara) / 椎名林檎/砂原良徳 · 315.6s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1538275671 · Apple Music** · `no_compatible_recording_in_observed_searches`

输入 · 灰色と青 ( + 菅田将暉 ) / 米津玄師 & 菅田 将暉 / BOOTLEG / 332.132s
清洗后 · 灰色と青 ( + 菅田将暉 ) / 米津玄師 & 菅田 将暉 / BOOTLEG / 332.132s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Azalea / 米津玄師 · 208s · title_mismatch；BOW AND ARROW / 米津玄師 · 175s · title_mismatch；Flamingo / 米津玄師 · 195s · title_mismatch；Flamingo / 米津玄師 · 196s · title_mismatch；IRIS OUT / 米津玄師 · 151s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | BOW AND ARROW / 米津玄師 · 175.775s · title_mismatch；IRIS OUT / 米津玄師 · 151.626s · title_mismatch；KICK BACK / 米津玄師 · 193.561s · title_mismatch；LOSER / 米津玄師 · 243.879s · title_mismatch；Lemon / 米津玄師 · 255.883s · title_mismatch |  |
| QQ | empty | 灰色と青 / 菅田将晖/米津玄師 · 332.132s · title_mismatch |  |

**itunes:1187144424 · YouTube Music** · `no_compatible_recording_in_observed_searches`

输入 · ようこそジャパリパークへ (TV Size) -TVアニメ「けものフレンズ」オープニング主題歌- (Lyrics) / どうぶつビスケッツ×PPP - Topic /  / 104.267s
清洗后 · ようこそジャパリパークへ (TV Size) -TVアニメ「けものフレンズ」オープニング主題歌- / どうぶつビスケッツ×PPP /  / 104.267s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ようこそジャパリパークへ / 安田みずほ · 204s · title_mismatch；ようこそジャパリパークへ ~orgel ver.~ / 立山秋航 · 108s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | ようこそジャパリパークへ (TV Size) / どうぶつビスケッツ/PPP · 89.266s · title_mismatch；ようこそジャパリパークへ (TV Size) / どうぶつビスケッツ×PPP · 89.266s · title_mismatch |  |
| QQ | empty | ようこそジャパリパークへ (TV Size) / どうぶつビスケッツ/PPP · 89s · title_mismatch |  |

### matcher_reject

**itunes:6766149523 · IINA** · `ambiguous_gap`

输入 · 01. 亜咲花 - SHINY DAYS (TV Size).flac /  /  / 94.360s
清洗后 · SHINY DAYS (TV Size) / 亜咲花 /  / 94.360s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | CITYSCAPE / 亜咲花 · 289s · title_mismatch；Eternal Star / 亜咲花 · 263s · title_mismatch；Eternal Star / 亜咲花 · 264s · title_mismatch；I believe what you said / 亜咲花 · 266s · title_mismatch；I believe what you said / 亜咲花 · 267s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | SHINY DAYS (TV Size) / 亜咲花 · 94.36s · ambiguous_gap；SHINY DAYS (TV Size) / 亜咲花 · 91.227s · ambiguous_gap；Just A Way You Are / 亜咲花 · 203.533s · title_mismatch；Round of new thing / 亜咲花 · 258.213s · title_mismatch；SHINY DAYS / 亜咲花 · 261.693s · title_mismatch |  |
| QQ | empty | SHINY DAYS (TVSize) / 亚咲花 · 91s · artist_mismatch；Just A Way You Are / 亚咲花 · 203s · title_mismatch；Round of new thing / 亚咲花 · 258s · title_mismatch；SHINY DAYS / Hello Happy World! · 263s · title_mismatch；SHINY DAYS / 东山奈央 · 264s · title_mismatch |  |

**itunes:879281078 · Kugou Music** · `ambiguous_gap`

输入 · Meaning of You (feat. 김창완) / IU /  / 195.569s
清洗后 · Meaning of You (feat. 김창완) / IU /  / 195.569s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Blueming / IU · 217s · title_mismatch；Celebrity / IU · 195s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；MISSING YOU / R. City · 195s · title_mismatch；MISSING YOU (Live) / G-DRAGON、IU · 208s · title_mismatch |  |
| LRCLIB | empty | Meaning of You (feat. 김창완) / IU · 196s · ambiguous_gap；Meaning of You (feat. 김창완) / IU feat. Kim Chang-Wan · 196s · ambiguous_gap |  |
| LRCMux | empty |  |  |
| NetEase | empty | Meaning of You / 신기원 (ShinGiWon) · 201.538s · artist_mismatch；Blueming / IU · 217.053s · title_mismatch；Celebrity / IU · 195.546s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；Love wins all / IU · 271.08s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:555920140 · IINA** · `ambiguous_gap`

输入 · 01. 王灝兒 & 衛蘭 - 男人信什麼.flac /  /  / 233.347s
清洗后 · 男人信什麼 / 王灝兒 & 衛蘭 /  / 233.347s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 男人信什么 / 卫兰 · 238s · eligible；男人信什么 / 卫兰 · 238.053s · eligible；男人信什么 / JW · 233s · artist_mismatch；男人信什么 / JW、卫兰 · 230s · artist_mismatch；男人信什么 / 卫兰、JW · 229s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 男人信什么 / 王灏儿/卫兰 · 233.346s · ambiguous_gap；男人信什么 / 卫兰/王灏儿 · 229.852s · ambiguous_gap；男人信什么 / 卫兰/王灏儿 · 230.202s · ambiguous_gap；男人信什么 / 王灏儿/卫兰 · 238.025s · ambiguous_gap；男人信什么 / 卫兰 · 238.025s · ambiguous_gap |  |
| QQ | invalid_response | 男人信什么 / 卫兰 · 233.347s · selected；男人信什么 / 卫兰 · 238s · selected；男人信什么 / JW/卫兰 · 233.347s · artist_mismatch；男人信什么 / 卫兰/JW · 233.347s · artist_mismatch；男人信什么 / 卫兰/侧田 · 233.347s · artist_mismatch |  |

最终选中 · Kugou · 男人信什么 / 卫兰 · 238.053s · artist_mismatch

**itunes:536009751 · YouTube Music** · `artist_mismatch`

输入 · 珊瑚海 (feat. 梁心頤) (Lyrics) / 周杰倫 - Topic /  / 271.333s
清洗后 · 珊瑚海 / 周杰倫, 梁心頤 /  / 271.333s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 珊瑚海 / Lara梁心颐、周杰伦 · 256s · artist_mismatch；珊瑚海 / 周杰伦、Lara梁心颐 · 255s · artist_mismatch；珊瑚海 (12秒片段) / 周杰伦、Lara梁心颐 · 12s · title_mismatch；珊瑚海 (2010百万大歌星现场) / 林俊杰、Lara梁心颐 · 129s · title_mismatch；珊瑚海 (2017地表最强世界巡回演唱会昆明站) / 周杰伦 · 246s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 珊瑚海(钢琴曲)(原唱：周杰伦 feat. 梁心颐 Lara) / 酷客音乐 · 270.957s · artist_mismatch；珊瑚海 (钢琴版) [原唱: 周杰伦 feat. 梁心颐 Lara] / 纪钧瀚 (Bryan Chi) · 255.75s · artist_mismatch；不遇见 / 梁心颐/刘思涵/潘辰/林采欣 · 224s · title_mismatch；再也沒有你 / 梁心颐/陳勢安 · 275.869s · title_mismatch；再也没有你 (Feat.陈势安) / 梁心颐/陈势安 · 275.869s · title_mismatch |  |
| QQ | empty | 珊瑚海 / July-七七 · 271.333s · artist_mismatch；珊瑚海 / Lara梁心颐/周杰伦 · 271.333s · artist_mismatch；珊瑚海 / 周杰伦/Lara梁心颐 · 271.333s · artist_mismatch；珊瑚海 - R&B版 / 格雷乐团-Grey · 271.333s · title_mismatch |  |

**itunes:1823970693 · VLC** · `title_mismatch`

输入 · 03 - Cinta & Portal Waktu (From "Eggnoid" Soundtrack).m4a / Nidji /  / 200.393s
清洗后 · Cinta & Portal Waktu / Nidji /  / 200.393s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Cinta & Portal Waktu / Nidji · 200s · eligible |  |
| LRCLIB | empty | Cinta & Portal Waktu (Ost. Eggnoid) / Nidji · 200s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | Cinta & Portal Waktu (From "Eggnoid" Soundtrack) / Nidji · 200.393s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:966481945 · YouTube Music** · `title_mismatch`

输入 · 郵差 (廣東話) (Lyrics) / 王菲 - Topic /  / 273.333s
清洗后 · 郵差 (廣東話) / 王菲 /  / 273.333s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 《爱笑的天使》20周年合唱版 / 李嫣、窦靖童、王菲 · 215s · title_mismatch；世界赠予我的 / 王菲 · 244s · title_mismatch；主角 / 王菲 · 300s · title_mismatch；传奇 / 王菲 · 289s · title_mismatch；传奇 / 王菲 · 296s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 人间 / 王菲 · 285.266s · title_mismatch；传奇 / 王菲 · 296.124s · title_mismatch；匆匆那年 / 王菲 · 240.991s · title_mismatch；如愿 / 王菲 · 265.383s · title_mismatch；季候风 / 王菲 · 277.64s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:212848086 · VLC** · `version_mismatch`

输入 · 03 - Walk It Out (Remix) [feat. OutKast & Jim Jones].m4a / Unk featuring OutKast & Jim Jones /  / 298.067s
清洗后 · Walk It Out (Remix) / Unk featuring OutKast & Jim Jones /  / 298.067s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Country walk / beautyness · 186s · title_mismatch；Country walk 4, / beautyness · 170s · title_mismatch；Murda Man (Explicit) / Yung Neroo · 148s · title_mismatch；UNK Ft. Andre 3000, Jim Jones & Big Boi - Walk It Out (Remix) / Various Artists · 294s · title_mismatch；WALK IT OUT / 8TURN · 179s · version_mismatch |  |
| LRCLIB | empty | Walk It Out (Remix) [Featuring OutKast & Jim Jones] / Unk featuring OutKast & Jim Jones · 298s · version_mismatch；Walk It Out (Remix) [feat. OutKast & Jim Jones] / Unk featuring OutKast & Jim Jones · 298s · version_mismatch |  |
| LRCMux | candidate | Walk It Out (Remix) / Unk · 294s · eligible | resolver_metadata_unverified |
| NetEase | empty | Walk It Out (Remix) / Fredo3much · 79s · duration_over_8s；Walk It Out (Remix) / OutKast · 86s · duration_over_8s；Walk It Out(remix) Feat: Jim Jones & Dj Unk / lydell lucky · 191.613s · duration_over_8s；Walk it out (Remix) / Lil akxy · 101.516s · duration_over_8s |  |
| QQ | empty | BOW DOWN - (WITH WESTSIDE CONNECTION) / Ice Cube · 211s · title_mismatch；CHECK YO SELF / Ice Cube/Das EFX · 236s · title_mismatch；DJ Got Us Fallin' In Love / Pitbull/Usher · 214s · title_mismatch；Dear... / MAY'S/CLIFF EDGE · 244s · title_mismatch；Everything is romantic featuring caroline polachek (Explicit) / Charli xcx/Caroline Polachek · 203s · title_mismatch |  |

**itunes:1444573231 · YouTube Music** · `version_mismatch`

输入 · 宇多田ヒカル - SAKURAドロップス (Remastered 2018) (MV) /  /  / 313.660s
清洗后 · SAKURAドロップス (Remastered 2018) / 宇多田ヒカル /  / 313.660s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Apple And Cinnamon / 宇多田ヒカル、Utada · 278s · title_mismatch；Automatic / 宇多田ヒカル · 328s · title_mismatch；Automatic -Album Edit- (2014 Remastered Edition) / 宇多田ヒカル · 328s · title_mismatch；BADモード / 宇多田ヒカル · 303s · title_mismatch；Beautiful World / 宇多田ヒカル · 314s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Automatic / 宇多田ヒカル · 312.066s · title_mismatch；Beautiful World / 宇多田ヒカル · 316.04s · title_mismatch；Come Back To Me / 宇多田ヒカル · 237.946s · title_mismatch；First Love / 宇多田ヒカル · 257.893s · title_mismatch；One Last Kiss / 宇多田ヒカル · 252.026s · title_mismatch |  |
| QQ | empty | SAKURAドロップス (Remastered 2018) / 宇多田光 · 298s · artist_mismatch；Letters / 宇多田光 · 284s · title_mismatch；SAKURA ドロップス (2004 Remastered) / 宇多田光 · 306s · version_mismatch；SAKURA ドロップス (樱花飘零) (Original Karaoke) / 宇多田光 · 298s · title_mismatch；SAKURAドロップス / 井上陽水 · 297s · version_mismatch |  |

**itunes:1440763601 · YouTube Music** · `version_mismatch`

输入 · time will tell (Remastered 2014) / 宇多田ヒカル - Topic / First Love (2014 Remastered Album) / 342.421s
清洗后 · time will tell (Remastered 2014) / 宇多田ヒカル / First Love (2014 Remastered Album) / 342.421s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Automatic / 宇多田ヒカル · 328s · title_mismatch；BADモード / 宇多田ヒカル · 303s · title_mismatch；Beautiful World / 宇多田ヒカル · 314s · title_mismatch；Beautiful World / 宇多田ヒカル · 317s · title_mismatch；Beautiful World (Da Capo Version) / 宇多田ヒカル · 357s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Come Back To Me / 宇多田ヒカル · 237.946s · title_mismatch；First Love / 宇多田ヒカル · 257.893s · title_mismatch；One Last Kiss / 宇多田ヒカル · 252.026s · title_mismatch；Time Will Tell / 宇多田ヒカル · 326.24s · version_mismatch；Time Will Tell / 宇多田ヒカル · 326.89s · version_mismatch |  |
| QQ | empty |  |  |

### selection_reject

**itunes:1533955574 · YouTube Music** · `album_version_mismatch`

输入 · Westerland / Die Ärzte - Topic / Das Ist Nicht Die Ganze Wahrheit... / 236.173s
清洗后 · Westerland / Die Ärzte / Das Ist Nicht Die Ganze Wahrheit... / 236.173s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Westerland / Die Arzte · 221s · eligible；Westerland / Die Arzte · 225s · eligible；Westerland / Wolf-Dietrich Nehlsen、Anton Ammelung · 232s · artist_mismatch；Westerland / Felix Slate · 251s · artist_mismatch；Schrei nach Liebe / Die Arzte · 247s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | Westerland / Die Ärzte · 223s · eligible | album_version_mismatch |
| NetEase | empty | Westerland / Die Ärzte · 221.173s · ambiguous_gap；Westerland / Die Ärzte · 225.097s · ambiguous_gap；Westerland / Die Ärzte · 258s · ambiguous_gap；Westerland / Die Ärzte · 363s · duration_over_8s；Westerland (Extended Ganja) / Die Ärzte · 288.417s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:76159691 · YouTube Music** · `album_version_mismatch`

输入 · Tell That Mick He Just Made My List of Things To Do Today / Fall Out Boy - Topic / Take This to Your Grave / 225.427s
清洗后 · Tell That Mick He Just Made My List of Things To Do Today / Fall Out Boy / Take This to Your Grave / 225.427s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 210s · eligible；Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 210.468s · eligible；Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 211s · eligible；Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 211.826s · eligible；ACES / Fall Out Boy · 211s · title_mismatch | timeline_conflict |
| LRCLIB | empty | Tell That Mick He Just Made My List of Things to Do Today / Fall Out Boy · 218.151s · eligible；"Tell That Mick He Just Made My List of Things to Do Today" / Fall Out Boy · 210s · eligible；Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 210s · eligible；Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 211s · eligible；Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 247s · eligible |  |
| LRCMux | candidate | Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 211s · eligible | album_version_mismatch |
| NetEase | candidate | Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 210.426s · selected；Tell that mick he just made my list of things to do today / St. Randy · 240s · artist_mismatch；Tell That Mick He Just Made My List Of Things To Do Today (Instrumental) / White Knight Instrumental · 205.92s · version_mismatch；Tell That Mick He Just Made My List Of Things To Do Today (Live At The Cricket Pavillion /2007) / Fall Out Boy · 211.786s · version_mismatch；Tell that Mick He Just Made My List of Things to Do Today / Sparrow Sleeps · 354.8s · duration_over_8s | timeline_conflict |
| QQ | candidate | Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 225.427s · selected；Tell That Mick He Just Made My List Of Things To Do Today / Fall Out Boy · 210s · selected | timeline_conflict |

**itunes:1440748233 · YouTube Music** · `album_version_mismatch`

输入 · Goodbye Happiness (Official Audio) / 宇多田ヒカル / Utada Hikaru Single Collection Vol.2 (2014 Remastered) / 336.358s
清洗后 · Goodbye Happiness / 宇多田ヒカル / Utada Hikaru Single Collection Vol.2 (2014 Remastered) / 336.358s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Goodbye Happiness / 宇多田ヒカル · 321s · eligible；Goodbye Happiness / 宇多田ヒカル · 321.358s · eligible；Goodbye Happiness / 八神樱吹雪 · 321s · artist_mismatch；Apple And Cinnamon / 宇多田ヒカル、Utada · 278s · title_mismatch；Automatic / 宇多田ヒカル · 328s · title_mismatch | album_version_mismatch |
| LRCLIB | empty | Goodbye Happiness / 宇多田ヒカル · 321s · eligible；Goodbye Happiness / 宇多田ヒカル · 321.306s · eligible；Goodbye Happiness / 宇多田ヒカル · 321.357s · eligible；Goodbye Happiness / 宇多田ヒカル · 327.552s · eligible；Goodbye Happiness / 宇多田ヒカル · 328s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Goodbye Happiness / 宇多田ヒカル · 321.41s · selected；Beautiful World / 宇多田ヒカル · 316.04s · title_mismatch；Come Back To Me / 宇多田ヒカル · 237.946s · title_mismatch；First Love / 宇多田ヒカル · 257.893s · title_mismatch；Goodbye Happiness / V.A. · 146.053s · duration_over_8s | album_version_mismatch |
| QQ | empty | Goodbye Happiness / 宇多田光 · 336.358s · artist_mismatch；Goodbye Happiness / Baby Band · 318s · artist_mismatch；Goodbye Happiness / 宇多田光 · 321s · artist_mismatch；Goodbye Happiness / 群星 · 321s · artist_mismatch；Goodbye Happiness (顶级乐律) / 失眠专辑 · 320s · artist_mismatch |  |

**itunes:723380341 · Kugou Music** · `content_ambiguity`

输入 · Von hier an blind / Wir sind Helden /  / 210.667s
清洗后 · Von hier an blind / Wir sind Helden /  / 210.667s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Von hier an blind / Wir Sind Helden · 210s · eligible；Von hier an blind / Wir Sind Helden · 211s · eligible；Von hier an blind / Wir Sind Helden · 212s · eligible；Bist du nicht müde / Wir Sind Helden · 233s · title_mismatch；Darf ich das behalten / Wir Sind Helden · 198s · title_mismatch | content_ambiguity |
| LRCLIB | empty | Von Hier an Blind / Wir sind Helden · 210s · eligible；Von hier an Blind / Wir Sind Helden · 211s · eligible；Von hier an blind / Wir Sind Helden · 211s · eligible；Von hier an blind / Wir sind Helden · 209s · eligible；Von hier an blind / Wir sind Helden · 211s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Von hier an blind / Wir Sind Helden · 210.666s · same_recording_duplicate；Von hier an blind / Wir Sind Helden · 211.093s · same_recording_duplicate；Von hier an blind / Wir Sind Helden · 211.52s · same_recording_duplicate；Von hier an blind / Wir Sind Helden · 212.373s · same_recording_duplicate；Nur ein Wort / Wir Sind Helden · 236.2s · title_mismatch | content_ambiguity |
| QQ | empty | Von hier an blind / Wir Sind Helden · 210s · selected；Alles / Wir Sind Helden · 258s · title_mismatch；Aurélie / Wir Sind Helden · 213s · title_mismatch；Denkmal / Wir Sind Helden · 196s · title_mismatch；Die Konkurrenz / Wir Sind Helden · 223s · title_mismatch |  |

**itunes:1619413565 · Soda Music** · `content_ambiguity`

输入 · Die schönsten Tage / SDP & Clueso / Die schönsten Tage - Single / 197.022s
清洗后 · Die schönsten Tage / SDP & Clueso / Die schönsten Tage - Single / 197.022s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Die schönsten Tage / SDP、clueso · 197s · eligible |  |
| LRCLIB | candidate | Die schönsten Tage / SDP & Clueso · 197s · selected | content_ambiguity |
| LRCMux | empty | Die schönsten Tage / SDP · 197s · artist_mismatch |  |
| NetEase | candidate | Die schönsten Tage / SDP/Clueso · 197.093s · selected | content_ambiguity |
| QQ | invalid_response | Die schönsten Tage / SDP/Clueso · 197s · selected；Die schönsten Tage / 33rpm/OCHMONEKS/Krmr/Alarmbaby · 205s · artist_mismatch；Die Schönsten Tage / KayMelodie · 222s · duration_over_8s；Die schönsten Tage / Adel Tawil · 186s · duration_over_8s；Die schönsten Tage / Fynn Kliemann · 45s · duration_over_8s |  |

**itunes:1780125579 · QQ Music** · `content_ambiguity`

输入 · GRAN VÍA / Quevedo & Aitana /  / 213.528s
清洗后 · GRAN VÍA / Quevedo & Aitana /  / 213.528s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | GRAN VÍA / Quevedo、Aitana · 213s · eligible；GRAN VÍA / Quevedo、Aitana · 213.578s · eligible；Gran Via / Norbiwyso · 216s · artist_mismatch；Gran Vía / Senor Cruz · 217s · artist_mismatch；GRAN VIA / Loco Brasileiro · 181s · duration_over_8s | content_ambiguity |
| LRCLIB | empty | GRAN VÍA / Quevedo & Aitana · 213.52s · eligible；GRAN VÍA / Quevedo & Aitana · 214s · eligible；GRAN VÍA / Quevedo • Aitana · 214s · ambiguous_gap；GRAN VÍA / Quevedo, Aitana · 214s · eligible；GRAN VÍA / Quevedo/Aitana · 214s · eligible |  |
| LRCMux | empty | GRAN VÍA / Quevedo · 213s · artist_mismatch |  |
| NetEase | candidate | GRAN VÍA / Quevedo/Aitana · 213.528s · selected | content_ambiguity |
| QQ | invalid_response | GRAN VÍA / Quevedo/Aitana · 213s · selected；GRAN VIA / SEYB · 105s · duration_over_8s；GRAN VIA (Explicit) / Loco Brasileiro · 181s · title_mismatch；Gran Via / Colsio/PracciBtz · 178s · duration_over_8s；Gran Via / Ivan Latyshev · 449s · duration_over_8s |  |

**itunes:380467542 · Kugou Music** · `content_ambiguity`

输入 · Bukan Dia Tapi Aku / Judika /  / 276.069s
清洗后 · Bukan Dia Tapi Aku / Judika /  / 276.069s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Bukan Dia Tapi Aku / judika · 274.546s · eligible；Bukan Dia Tapi Aku / judika · 276s · eligible；Bukan Dia Tapi Aku / judika · 276.192s · eligible；Bukan Dia Tapi Aku / judika · 274s · eligible；Aku Yang Tersakiti / judika · 239s · title_mismatch | content_ambiguity |
| LRCLIB | empty | Bukan Dia Tapi Aku / Judika · 274.259s · eligible；Bukan Dia Tapi Aku / Judika · 274.546s · eligible；Bukan Dia Tapi Aku / Judika · 275s · eligible；Bukan Dia Tapi Aku / Judika · 276s · eligible；Bukan Dia Tapi Aku / Judika · 277s · eligible |  |
| LRCMux | candidate | Bukan Dia Tapi Aku / Judika · 276s · eligible | content_ambiguity |
| NetEase | candidate | Bukan Dia Tapi Aku / Judika · 274.575s · same_recording_duplicate；Bukan Dia Tapi Aku / Judika · 276.192s · selected；Bukan Dia Tapi Aku / Abi Kemal · 181.92s · duration_over_8s；Bukan Dia Tapi Aku / HYBRID · 262.191s · duration_over_8s；Bukan Dia Tapi Aku / Is My Soul · 267.54s · duration_over_8s | content_ambiguity |
| QQ | empty |  |  |

**itunes:493982739 · NetEase Cloud Music** · `content_ambiguity`

输入 · Un Angelo Non È / Eros Ramazzotti / Eros Best Love Songs (Special Edition) / 279.000s
清洗后 · Un Angelo Non È / Eros Ramazzotti / Eros Best Love Songs (Special Edition) / 279.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Un angelo non é / Eros Ramazzotti · 278s · eligible；Un angelo non é (Remastered 2021) / Eros Ramazzotti · 278s · eligible；Casi Amor / Eros Ramazzotti · 304s · title_mismatch；Come nei film / Eros Ramazzotti、max pezzali · 182s · title_mismatch；Dos Voluntades / Eros Ramazzotti · 213s · title_mismatch |  |
| LRCLIB | candidate | Un Angelo Non E / Eros Ramazzotti · 279s · selected | content_ambiguity |
| LRCMux | candidate | Un angelo non é / Eros Ramazzotti · 278s · eligible | content_ambiguity |
| NetEase | candidate | Un Angelo Non E' / Eros Ramazzotti · 278.755s · selected | content_ambiguity |
| QQ | empty |  |  |

**itunes:42228948 · YouTube Music** · `content_ambiguity`

输入 · Laura Pausini - Ascolta il tuo cuore [4K] / Laura Pausini /  / 294.040s
清洗后 · Ascolta il tuo cuore / Laura Pausini /  / 294.040s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Ascolta Il Tuo Cuore / Laura Pausini · 279s · eligible；Ascolta il tuo cuore / Laura Pausini · 279s · eligible；Ascolta Il Tuo Cuore (Edit Version) / Laura Pausini · 240s · title_mismatch；Ascolta il tuo cuore (Live 2007) / Laura Pausini · 256s · version_mismatch；Ascolta il tuo cuore (Live) / Laura Pausini · 256s · version_mismatch | unverified_user_contribution |
| LRCLIB | empty | Ascolta Il Tuo Cuore / Laura Pausini · 272.828s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 279s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 279.228s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 279.614s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 280s · eligible |  |
| LRCMux | candidate | Ascolta il tuo cuore / Laura Pausini · 279s · eligible | content_ambiguity |
| NetEase | candidate | Ascolta il tuo cuore / Laura Pausini · 279.04s · same_recording_duplicate；Ascolta Il Tuo Cuore (Edit Version) / Laura Pausini · 240s · title_mismatch；Ascolta Il Tuo Cuore (Remix) / Laura Pausini · 299s · version_mismatch；Ascolta il tuo cuore (Live 2007) / Laura Pausini · 256.76s · version_mismatch；Ascolta il tuo cuore (Live) / Laura Pausini · 256.76s · version_mismatch | content_ambiguity |
| QQ | candidate | Ascolta il tuo cuore / Laura Pausini · 294.04s · selected；Ascolta il tuo cuore / Laura Pausini · 279s · selected | content_ambiguity |

**itunes:1587316679 · Apple Music** · `content_ambiguity`

输入 · 残酷シャングリラ (TV Size Version) / O★Z / 残酷シャングリラ/BLOODY KISS (TV Size Version) - Single / 98.839s
清洗后 · 残酷シャングリラ (TV Size Version) / O★Z / 残酷シャングリラ/BLOODY KISS (TV Size Version) - Single / 98.839s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 残酷シャングリラ (TV Size Version) / O★Z · 98s · eligible；残酷シャングリラ(TV Size Version) / O★Z · 98.873s · eligible；残酷シャングリラ / O★Z · 98s · title_mismatch | content_ambiguity |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 残酷シャングリラ (TV Size Version) / O★Z · 98.893s · selected | content_ambiguity |
| QQ | empty |  |  |

### dirty_metadata

**itunes:6763663961 · IINA** · `canonical_hit_with_changed_query`

输入 · 01. Stromae & Pomme - Ma Meilleure Ennemie (from the series Arcane League of Legends).flac /  /  / 147.973s
清洗后 · Ma Meilleure Ennemie / Stromae & Pomme /  / 147.973s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Ma Meilleure Ennemie / Stromae、Pomme · 147s · eligible；Ma Meilleure Ennemie / Stromae、Pomme · 148s · eligible；Ma Meilleure Ennemie / Stromae、Pomme · 148.009s · eligible；Ma Meilleure Ennemie / Stromae、Pomme、Coldplay、Elyanna、双城之战、英雄联盟 · 201s · duration_over_8s；Ma Meilleure Ennemie (Wavedash Remix) / 双城之战、WAVEDASH、Stromae、Pomme · 207s · version_mismatch |  |
| LRCLIB | empty | Ma Meilleure Ennemie / Stromae & Pomme · 147.973s · eligible；Ma Meilleure Ennemie / Stromae & Pomme · 148s · ambiguous_gap；Ma Meilleure Ennemie / Stromae • Pomme · 148s · eligible；Ma Meilleure Ennemie / Stromae, Pomme · 147s · eligible；Ma Meilleure Ennemie / Stromae, Pomme · 148s · eligible |  |
| LRCMux | empty | Ma Meilleure Ennemie ft. Coldplay / Stromae · 201s · duration_over_8s |  |
| NetEase | empty | Ma Meilleure Ennemie / Stromae Pomme · 168.994s · selected；Ma Meilleure Ennemie (Acoustic Instrumental) / Eddie van der Meer · 116s · version_mismatch；Ma Meilleure Ennemie (English Version) / Wønder · 148.009s · title_mismatch；Ma Meilleure Ennemie (Wavedash Remix) / 双城之战/WAVEDASH/Stromae/Pomme · 207.954s · version_mismatch；Ma Meilleure Ennemie (from Arcane) / Stromae Pomme · 168.876s · title_mismatch |  |
| QQ | candidate | Ma Meilleure Ennemie / Stromae/Pomme · 147s · selected；Ma Meilleure Ennemie / Stromae/Pomme · 147.973s · selected | lower_rank |

最终选中 · Kugou · Ma Meilleure Ennemie / Stromae、Pomme · 148.009s · title_mismatch

**itunes:1440291051 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Hola (I Say) [feat. Tom Walker] (Lyrics) / Marco Mengoni - Topic /  / 242.240s
清洗后 · Hola (I Say) / Marco Mengoni, Tom Walker /  / 242.240s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Hola (I say) / Kathrine Donzuso · 231s · artist_mismatch；Hola / ALÌA · 128s · title_mismatch；Hola / Jessica Lång · 183s · title_mismatch；Hola / Marco Mengoni、Tom Walker · 227s · title_mismatch；Hola / Marco Mengoni、Tom Walker · 229s · title_mismatch |  |
| LRCLIB | empty | Hola (I Say) / Marco Mengoni & Tom Walker · 228s · eligible；Hola (I Say) / Marco Mengoni & Tom Walker · 229s · eligible；Hola (I Say) / Marco Mengoni / Tom Walker · 227.466s · eligible；Hola (I Say) / Marco Mengoni Feat. Tom Walker · 227.5s · eligible；Hola (I Say) / Marco Mengoni feat. Tom Walker · 224s · eligible |  |
| LRCMux | empty | Hola (I Say) (feat. Tom Walker) / Marco Mengoni · 229s · title_mismatch |  |
| NetEase | candidate | Hola (I Say) / Marco Mengoni/Tom Walker · 227.23s · same_recording_duplicate；Hola (I Say) / Marco Mengoni/Tom Walker · 229.088s · same_recording_duplicate；Hola (I Say) (feat. Tom Walker) / Marco Mengoni/Tom Walker · 227.466s · title_mismatch；Hola I Say ( Originally Perfermed by Marco Mengoni feat. Tom Walker ) Karaoke (Instrumental) / Marco Gatti · 229.931s · title_mismatch |  |
| QQ | candidate | Hola (I Say) / Marco Mengoni/Tom Walker · 242.24s · selected；Hola (I Say) / Marco Mengoni/Tom Walker · 227s · selected | lower_rank |

最终选中 · NetEase · Hola (I Say) / Marco Mengoni, Tom Walker · 229.088s · title_mismatch

**itunes:1859484365 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · TIMELESS POWER feat. MOTSU TV size ver. (Official Audio) / 芹澤 優 / TIMELESS POWER feat. MOTSU -TV size ver.- - Single / 106.533s
清洗后 · TIMELESS POWER / 芹澤 優, MOTSU TV size ver. / TIMELESS POWER feat. MOTSU -TV size ver.- - Single / 106.533s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | TIMELESS POWER feat. MOTSU TV size ver. / 芹澤優 · 92s · eligible；TIMELESS POWER feat. MOTSU TV size ver. / 芹澤優、motsu · 91s · artist_mismatch；All the Pretty Girls Walk Like This / Beatkart · 106s · title_mismatch；Azure Morning / Serenity Calls · 432s · title_mismatch；Bliss And the Soul / Tannmoy Bose · 240s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | TIMELESS POWER feat. MOTSU TV size ver. / 芹澤 優 · 92.36s · selected；TIMELESS POWER feat. MOTSU -TV size ver.- / 芹澤 優/motsu · 91.533s · artist_mismatch；TIMELESS POWER feat. MOTSU TV size ver. / 芹澤 優/motsu · 91.533s · artist_mismatch |  |
| QQ | empty | TIMELESS POWER feat. MOTSU / 芹澤優/motsu · 106.533s · artist_mismatch；TIMELESS POWER feat. MOTSU TV size ver. / 芹澤優/motsu · 106.533s · artist_mismatch |  |

**itunes:1442467577 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - Baldu Biru (feat. Awie).m4a / Ella /  / 297.933s
清洗后 · Baldu Biru / Ella, Awie /  / 297.933s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Baldu Biru / ELLA、awie · 297s · eligible；Baldu Biru / ELLA · 297s · eligible；Baldu Biru / ELLA、awie · 295s · eligible；Baldu Biru / awie、ELLA · 295s · eligible；Baldu Biru / ELLA · 295s · eligible |  |
| LRCLIB | empty | Baldu Biru / Ella, Awie · 297s · eligible；Baldu Biru / Ella and Awie · 295s · eligible；Baldu Biru / Ella, Awie · 295.464s · eligible；Baldu Biru / Ella; Awie · 295s · eligible；Baldu Biru / Ella;Awie · 295s · eligible |  |
| LRCMux | candidate | Baldu Biru / Ella · 290s · eligible | resolver_metadata_unverified |
| NetEase | empty | Baldu Biru / Ella/Awie · 297.981s · same_recording_duplicate；Baldu Biru / Ella/Awie · 295.426s · same_recording_duplicate |  |
| QQ | invalid_response | Baldu Biru / ELLA/Awie · 297s · selected；Baldu Biru / Ella/Awie · 295s · same_recording_duplicate；Baldu Biru / ELLA · 294s · same_recording_duplicate；Baldu biru / Various Artists · 301s · artist_mismatch；Baldu Biru / Ella · 30s · duration_over_8s |  |

**itunes:1425864558 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · 鄭秀文 - Creo en Mi (feat. Jackson Wang) (Official Video) / 鄭秀文 /  / 258.000s
清洗后 · Creo en Mi / 鄭秀文, Jackson Wang /  / 258.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Creo en Mi (feat. Jackson Wang) / 郑秀文、王嘉尔 · 243s · artist_mismatch；Creo En Mi (Live) / 郑秀文 · 225s · version_mismatch；Creo En Mi (Live) / 郑秀文、王嘉尔 · 327s · version_mismatch；Creo en Mi / 郑秀文 · 229s · duration_over_8s；Creo en Mi (2019 FollowMi世界巡回演唱会) / 郑秀文 · 59s · duration_over_8s |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Creo en Mi (feat. Jackson Wang) / 郑秀文/王嘉尔 · 243s · artist_mismatch；Creo En Mi (feat. 王嘉尔) [Live] / 郑秀文/王嘉尔 · 327.6s · version_mismatch |  |
| QQ | empty | Creo en Mi / 郑秀文 · 258s · selected；Creo en Mi / Natalia Jiménez · 258s · artist_mismatch；Creo en Mi / 郑秀文/王嘉尔 · 258s · artist_mismatch；Creo en Mi (feat. Jackson Wang) / 郑秀文/王嘉尔 · 258s · artist_mismatch；Creo en Mi / 郑秀文 · 229s · duration_over_8s |  |

**itunes:1700265600 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Je suis fou (feat. Soprano) (Official Audio) / Vianney & Kendji Girac / à 2 à 3 / 241.726s
清洗后 · Je suis fou / Vianney & Kendji Girac, Soprano / à 2 à 3 / 241.726s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Je suis fou / Vianney、Kendji Girac、Soprano · 226s · eligible；JE SUIS FOU ! / ALEX · 256s · artist_mismatch；Je Suis Fou / Nicko White · 233s · artist_mismatch；Je suis Fou / Mary.StoryLife · 223s · artist_mismatch；Je suis fou / Pierro Del Piano · 227s · artist_mismatch |  |
| LRCLIB | empty | Je Suis Fou / Vianney featuring Kendji Girac & Soprano · 227s · eligible；Je suis fou / Vianney ,Kendji Girac , Soprano · 226s · eligible；Je suis fou / Vianney / Kendji Girac / Soprano · 227s · eligible；Je suis fou / Vianney feat. Kendji Girac & Soprano · 227s · eligible；Je suis fou / Vianney, Kendji Girac & Soprano · 227s · eligible |  |
| LRCMux | candidate | Je suis fou / Vianney · 226s · eligible | lower_rank |
| NetEase | candidate | Je suis fou / Vianney/Kendji Girac/Soprano · 226.726s · same_recording_duplicate |  |
| QQ | empty |  |  |

最终选中 · NetEase · Je suis fou / Vianney, Kendji Girac, Soprano · 226.726s · artist_mismatch

**itunes:1893742004 · VLC** · `canonical_hit_with_changed_query`

输入 · 03 - WDA (Whole Different Animal) [feat. G-DRAGON].m4a / aespa /  / 174.000s
清洗后 · WDA (Whole Different Animal) / aespa, G-DRAGON /  / 174.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Armageddon / aespa · 196s · title_mismatch；Black / G-DRAGON、JENNIE · 205s · title_mismatch；Drama / aespa · 214s · title_mismatch；HOME SWEET HOME (feat. TAEYANG, DAESUNG) / G-DRAGON · 211s · title_mismatch；I NEED A GIRL / TAEYANG、G-DRAGON · 220s · title_mismatch |  |
| LRCLIB | candidate | WDA (Whole Different Animal) / aespa Feat. G-Dragon · 175s · eligible；WDA (Whole Different Animal) / aespa feat. G-DRAGON · 174s · eligible；WDA (Whole Different Animal) / aespa feat. G‐DRAGON · 173s · eligible；WDA (Whole Different Animal) / aespa feat. G‐DRAGON · 174s · eligible；WDA (Whole Different Animal) / aespa feat. G‐DRAGON · 175s · eligible |  |
| LRCMux | empty | WDA (Whole Different Animal) (feat. G-DRAGON) / aespa · 174s · title_mismatch |  |
| NetEase | empty | Black / G-DRAGON/JENNIE · 205.773s · title_mismatch；DRAMA / G-DRAGON · 234.772s · title_mismatch；HOME SWEET HOME / G-DRAGON/TAEYANG/DAESUNG · 211.33s · title_mismatch；TAKE ME / G-DRAGON · 219.004s · title_mismatch；WDA (Whole Different Animal) / DALLA STUDIOS · 232.385s · duration_over_8s |  |
| QQ | empty | WDA (Whole Different Animal) /  · 174s · artist_mismatch；WDA (Whole Different Animal) / TF/LongTran Final/Andree Son · 177s · artist_mismatch；Wda (Whole Different Animal) / CHERRYWHISPER · 182s · artist_mismatch；Wda (Whole Different Animal) / KIM ZAMIR · 180s · artist_mismatch；WDA (Whole Different Animal) / lullabykay · 214s · duration_over_8s |  |

最终选中 · LRCLIB · WDA (Whole Different Animal) / aespa, G-DRAGON · 174s · title_mismatch

**itunes:741975072 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · Yuna - Cinta Sempurna【動態歌詞】 / Yuna - Topic /  / 259.908s
清洗后 · Cinta Sempurna / Yuna /  / 259.908s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Cinta Sempurna / Yuna · 264s · eligible；Cinta Sempurna / Yuna · 264.333s · eligible；Cinta Sempurna / Yuna · 245s · eligible；Cinta Sempurna (伴奏) / Yuna · 264s · title_mismatch | identity_ambiguous |
| LRCLIB | candidate | Cinta Sempurna / Yuna · 264s · selected；Cinta Sempurna / Yuna · 265s · eligible；Cinta Sempurna / Yuna · 245s · eligible；Cinta Sempurna (new version) / Yuna · 245s · title_mismatch；Cinta Sempurna (new version) / Yuna · 246s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Cinta Sempurna / Yuna · 245.028s · selected | lower_rank |
| QQ | empty |  |  |

最终选中 · LRCLIB · Cinta Sempurna / Yuna · 264s · title_mismatch

**itunes:1704145516 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · NewJeans - Beautiful Restriction (from "A Time Called You") [Music from The Netflix Series] (MV) /  /  / 247.453s
清洗后 · Beautiful Restriction [Music from The Netflix Series] / NewJeans /  / 247.453s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ASAP / NewJeans · 134s · title_mismatch；Attention / NewJeans · 178s · title_mismatch；Beautiful restriction (MV版) / NewJeans · 259s · title_mismatch；Bubble Gum / NewJeans · 200s · title_mismatch；Cookie / NewJeans · 233s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | Beautiful Restriction / NewJeans · 232s · title_mismatch |  |
| NetEase | empty | Beautiful Restriction / Gita Nofieka Dwijayati · 230.336s · title_mismatch；Beautiful Restriction / HANPPYEOMPIANO · 235.12s · title_mismatch；Beautiful Restriction / 신기원 (ShinGiWon) · 235.918s · title_mismatch；Beautiful Restriction (Cover) [ドラマ『いつかの君に』より] [オリジナル歌手：NewJeans] / Mobile Melody Series · 39.645s · title_mismatch；Beautiful Restriction (Cover) [ドラマ『いつかの君に』より] [オリジナル歌手：NewJeans] / Mobile Melody Series · 39.714s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:6774675656 · YouTube Music** · `canonical_hit_with_changed_query`

输入 · 全世界陪我失眠 Lonely Space (Official Audio) / 汪蘇瀧 / 剋制兇猛 Control Monster / 253.105s
清洗后 · 全世界陪我失眠 / 汪蘇瀧 / 剋制兇猛 Control Monster / 253.105s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 全世界陪我失眠 / 汪苏泷 · 238s · eligible；全世界陪我失眠 / 汪苏泷 · 238.132s · eligible；一笑倾城 / 汪苏泷 · 231s · title_mismatch；不分手的恋爱 / 汪苏泷 · 205s · title_mismatch；像晴天像雨天 / 汪苏泷 · 236s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 全世界陪我失眠 / 汪苏泷 · 238.105s · selected；不分手的恋爱 / 汪苏泷 · 205.659s · title_mismatch；世界之巅 / 汪苏泷 · 190.241s · title_mismatch；全世界陪我失眠 (Live) / 汪苏泷 · 238.181s · version_mismatch；全世界陪我失眠(翻 汪苏泷) / 黄丹凤 · 32.298s · title_mismatch | lower_rank |
| QQ | empty | 全世界陪我失眠 / 汪苏泷 · 253.105s · selected；全世界陪我失眠 / TME live · 253.105s · artist_mismatch；全世界陪我失眠 / 徐子未 · 253.105s · artist_mismatch；《全世界陪我失眠》 汪苏泷 ? / 弹琴boyTT · 151s · title_mismatch；《全世界陪我失眠》cover 汪苏泷 / 不是8不是9是10啊 · 220s · title_mismatch |  |

最终选中 · Kugou · 全世界陪我失眠 / 汪苏泷 · 238.132s · title_mismatch

### provider_response_error

**itunes:1823816261 · QQ Music** · `NetEase=invalid_response`

输入 · ゴーストアベニュー / Eve /  / 173.607s
清洗后 · ゴーストアベニュー / Eve /  / 173.607s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | AIYOU / Eve · 159s · title_mismatch；Ghost Avenue / Eve · 173s · title_mismatch；Heikousen / Eve、suis · 279s · title_mismatch；Teenage Blue / Eve · 225s · title_mismatch；Touhikou / Eve · 176s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | invalid_response |  |  |
| QQ | empty | AIZO (オルゴール) / 西脇睦宏 · 250s · title_mismatch；CHA-CHA-CHA / 石井明美 · 217s · title_mismatch；FFVII REMAKE: ゴーストシンフォニー / 西木康智 · 515s · title_mismatch；Ghost Avenue / Eve · 173s · title_mismatch；I-BULL - iburu (オルゴール) / 西脇睦宏 · 245s · title_mismatch |  |

**itunes:1521301413 · NetEase Cloud Music** · `QQ=invalid_response`

输入 · Manchmal haben Frauen... / Die Ärzte / Runter mit den Spendierhosen, Unsichtbarer! / 256.333s
清洗后 · Manchmal haben Frauen... / Die Ärzte / Runter mit den Spendierhosen, Unsichtbarer! / 256.333s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Manchmal Haben Frauen ... / Die Arzte · 252s · eligible；Alleine in Der Nacht / Die Arzte · 167s · title_mismatch；Alleine in der Nacht / Die Arzte · 165s · title_mismatch；Buddy Holly's Brille / Die Arzte · 216s · title_mismatch；Dein Vampyr / Die Arzte · 193s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Manchmal haben Frauen ... / Die Ärzte · 255.906s · ambiguous_gap；Manchmal Haben Frauen ... / Die Ärzte · 252.693s · ambiguous_gap；Manchmal haben Frauen... (Karaoke Version with Background Vocals) / A-Type Player · 254.302s · artist_mismatch；Manchmal Haben Frauen... / Die Ärzte · 328.973s · duration_over_8s；Manchmal Haben Frauen... (In the Style of Die Ärzte) [Karaoke Version] / Ameritz Countdown Karaoke · 255.463s · title_mismatch |  |
| QQ | invalid_response | Manchmal haben Frauen ... / Die Arzte · 255s · selected；Manchmal Haben Frauen / Die Arzte · 252s · same_recording_duplicate；Manchmal Haben Frauen / Die Ärzte · 252s · same_recording_duplicate；Manchmal Haben Frauen ... / Die Arzte · 252s · same_recording_duplicate；Junge / Die Arzte · 187s · title_mismatch |  |

**itunes:1507653965 · QQ Music** · `QQ=invalid_response`

输入 · Kuala Lumpur (2007) / Hujan /  / 275.293s
清洗后 · Kuala Lumpur (2007) / Hujan /  / 275.293s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | HUJAN / STIAGIEL · 252s · title_mismatch；Hujan / Alinea maria cuba · 99s · title_mismatch；Hujan / Brielle、Band · 197s · title_mismatch；Hujan / Chika-riot · 346s · title_mismatch；Hujan / Firman Hendri · 238s · title_mismatch |  |
| LRCLIB | empty | Kuala Lumpur (2007) / Hujan · 搜索候选 |  |
| LRCMux | empty |  |  |
| NetEase | empty | Kuala Lumpur (2023 Re-edit) / Wei Ting · 198.44s · title_mismatch |  |
| QQ | invalid_response | Kuala Lumpur (2007) / Hujan · 275s · selected；Ahmoi Chantek (Live) / Hujan · 218s · title_mismatch；Aku Skandal (Live) / Hujan · 276s · title_mismatch；Aku Yang Asing / Hujan · 198s · title_mismatch；Bagaikan Matahari / Hujan · 229s · title_mismatch |  |

**itunes:1823970693 · Kugou Music** · `QQ=invalid_response`

输入 · Cinta & Portal Waktu (From "Eggnoid" Soundtrack) / Nidji /  / 200.393s
清洗后 · Cinta & Portal Waktu (From "Eggnoid" Soundtrack) / Nidji /  / 200.393s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Arti Sahabat / Nidji · 248s · title_mismatch；Biarlah / Nidji · 238s · title_mismatch；Cinta & Portal Waktu / Nidji · 200s · title_mismatch；Di Atas Awan / Nidji · 258s · title_mismatch；Disco Lazy Time / Nidji · 256s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Cinta & Portal Waktu (From "Eggnoid" Soundtrack) / Nidji · 200.393s · selected |  |
| QQ | invalid_response | Cinta & Portal Waktu (From "Eggnoid" Soundtrack) / Nidji · 200s · selected |  |

**itunes:1753923102 · IINA** · `QQ=invalid_response`

输入 · 01. Noah - Kala Cinta Menggoda.flac /  /  / 234.707s
清洗后 · Kala Cinta Menggoda / Noah /  / 234.707s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Kala Cinta Menggoda / NOAH · 234s · eligible；Kala Cinta Menggoda / NOAH · 232s · eligible；. a mill (Explicit) / NOAH · 147s · title_mismatch；.idk why (Explicit) / NOAH · 170s · title_mismatch；.limit / NOAH · 221s · title_mismatch |  |
| LRCLIB | empty | Kala Cinta Menggoda / NOAH · 234.792s · eligible；Kala Cinta Menggoda / NOAH · 235s · eligible；Kala Cinta Menggoda / Noah · 235s · eligible；Kala Cinta Menggoda / Noah · 236s · eligible；Kala Cinta Menggoda / NOAH · 238s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Kala Cinta Menggoda / Noah · 234.707s · selected；Kala Cinta Menggoda / Noah · 232.199s · same_recording_duplicate；Kala cinta menggoda / Rossy Gan · 253.608s · artist_mismatch；Kala Cinta Menggoda / Alm Chrisye · 324.405s · duration_over_8s；Kala Cinta Menggoda / Alvin Jo · 192.528s · duration_over_8s |  |
| QQ | invalid_response | Kala Cinta Menggoda / NOAH · 234s · selected；Kala Cinta Menggoda / MLDJAZZPROJECT · 244s · artist_mismatch；Airport Bar / NOAH · 220s · title_mismatch；Alt Er Forbi / NOAH · 239s · title_mismatch；Dangerously (COVER版) / BAMBY/NOAH · 198s · title_mismatch |  |

**itunes:1527674582 · Spotify** · `QQ=invalid_response`

输入 · Bahasa Kalbu / Raisa & Andi Rianto / Bahasa Kalbu - Single / 351.248s
清洗后 · Bahasa Kalbu / Raisa & Andi Rianto / Bahasa Kalbu - Single / 351.248s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Bahasa Kalbu / Raisa、Andi Rianto · 351s · eligible |  |
| LRCLIB | empty | Bahasa Kalbu / Andi Rianto, Raisa · 351s · eligible；Bahasa Kalbu / Raisa Andi Rianto · 351.294s · ambiguous_gap；Bahasa Kalbu / Raisa & Andi Rianto · 351s · eligible；Bahasa Kalbu / Raisa and Andi Rianto · 351s · eligible；Bahasa Kalbu / Raisa, Andi Rianto · 351s · ambiguous_gap |  |
| LRCMux | empty | Bahasa Kalbu / Raisa · 351s · artist_mismatch |  |
| NetEase | empty | Bahasa Kalbu / Raisa/Andi Rianto · 351.294s · selected |  |
| QQ | invalid_response | Bahasa Kalbu / Raisa/Andi Rianto · 351s · selected |  |

**itunes:1560472906 · IINA** · `QQ=invalid_response`

输入 · 01. Faizal Tahir & Mirwana - Aku Tanpa CintaMu 2021.flac /  /  / 165.001s
清洗后 · Aku Tanpa CintaMu 2021 / Faizal Tahir & Mirwana /  / 165.001s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Aku Tanpa CintaMu 2021 / Faizal Tahir、Mirwana · 165s · eligible；Aku Tanpa CintaMu 2021 (Faizal Tahir & Mirwana / Sped Up Version) / Lipas Kudung · 129s · title_mismatch；Aku Tanpa CintaMu 2021 (kwinst) / Faizal Tahir、Mirwana · 165s · title_mismatch；Aku Tanpa Cintamu / Mirwana · 225s · title_mismatch；Aku Tanpa Cintamu / Sting Guns · 190s · title_mismatch |  |
| LRCLIB | empty | Aku Tanpa CintaMu 2021 / Faizal Tahir feat. Mirwana · 165s · eligible；Aku Tanpa CintaMu 2021 / Faizal Tahir • Mirwana · 166s · ambiguous_gap；Aku Tanpa CintaMu 2021 / Faizal Tahir, Mirwana · 165s · ambiguous_gap |  |
| LRCMux | candidate | Aku Tanpa CintaMu 2021 / Faizal Tahir · 165s · eligible | resolver_metadata_unverified |
| NetEase | empty | Aku Tanpa CintaMu 2021 / Faizal Tahir/Mirwana · 165s · selected |  |
| QQ | invalid_response | Aku Tanpa CintaMu 2021 / Faizal Tahir/Mirwana · 165s · selected；Aku Tanpa CintaMu 2021 (Faizal Tahir & Mirwana / Sped Up Version) / Lipas Kudung · 129s · title_mismatch；Aku Tanpa CintaMu 2021 (kw inst) / Faizal Tahir/Mirwana · 165s · title_mismatch；Biar Satu Dunia Tahu / Faizal Tahir/Mirwana · 189s · title_mismatch |  |

**itunes:535070875 · YouTube Music** · `QQ=invalid_response`

输入 · Dewa 19 - Kirana (Official Video) / Dewa 19 /  / 275.867s
清洗后 · Kirana / Dewa 19 /  / 275.867s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Kirana / Dewa 19、Virzha · 275s · eligible；Kirana / Dewa 19、Virzha · 275.252s · eligible；Kirana / Dewa 19 · 261s · eligible；KIRANA / Merry Melody Family Choir · 342s · duration_over_8s；Kaulah Anugerah Terindah / NYK、NUGROS · 282s · title_mismatch | identity_ambiguous |
| LRCLIB | candidate | Kirana / Dewa 19 · 275.255s · selected；Kirana feat. Virzha / Dewa 19 · 275s · same_recording_duplicate；Kirana / Dewa 19 · 257s · eligible；Kirana / Dewa 19 · 259s · eligible；Kirana / Dewa 19 · 260.571s · eligible | lower_rank |
| LRCMux | candidate | Kirana / Dewa 19 · 275s · eligible |  |
| NetEase | empty | Kirana / Dewa 19/Virzha · 275.21s · selected；Basta Kami / KiRANA · 109.871s · title_mismatch；Linting Daun / KiRANA · 329.189s · title_mismatch；Missing / KiRANA · 123.299s · title_mismatch；Rahasia Hati / KiRANA · 336.48s · title_mismatch |  |
| QQ | invalid_response | Kirana / Dewa 19/Virzha · 275s · selected；Kirana / Dewa 19 · 261s · ambiguous_shadow；Kirana / Mahadewa 19 · 264s · artist_mismatch；Angin / Dewa 19 · 252s · title_mismatch；I Want to Break Free / Dewa 19 · 204s · title_mismatch |  |

最终选中 · LRCMux · Kirana / Dewa 19 · 275s · duration_over

**itunes:741975070 · YouTube Music** · `QQ=invalid_response`

输入 · Yuna - Penakut (Official Audio) / Yuna / Decorate / 321.782s
清洗后 · Penakut / Yuna / Decorate / 321.782s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Penakut / Yuna · 306s · eligible；Penakut / Yuna · 306.964s · eligible；Penakut (伴奏) / Yuna · 302s · title_mismatch | lower_rank |
| LRCLIB | empty | Penakut / Yuna · 307s · eligible；Penakut / Yuna · 356s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Penakut / Yuna · 306.938s · selected；Crush / Yuna/Usher · 243.133s · title_mismatch；Dance Like Nobody's Watching / Yuna · 225.267s · title_mismatch；Fading Flower / Yuna · 196.571s · title_mismatch；Favourite Thing / Yuna · 219.8s · title_mismatch |  |
| QQ | invalid_response | Penakut / Yuna · 306s · selected；Crush / Yuna/Usher · 243s · title_mismatch；Don't Call Me / TOKiMONSTA/Yuna · 216s · title_mismatch；ENDLESS STORY / 伊藤由奈 · 304s · title_mismatch；Ice Cream / 有娜 (YUNA) · 171s · title_mismatch |  |

最终选中 · NetEase · Penakut / Yuna · 306.938s · title_mismatch

**itunes:1832670353 · YouTube Music** · `QQ=invalid_response`

输入 · Rossa - Hati Yang Kau Sakiti (Official Video) / Rossa /  / 259.240s
清洗后 · Hati Yang Kau Sakiti / Rossa /  / 259.240s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Hati Yang Kau Sakiti / ROSSA · 243s · eligible；Hati Yang Kau Sakiti / Rossa · 244s · eligible；Hati Yang Kau Sakiti / Rossa · 245s · eligible；Sangcheo Badeum maum / Hati Yang Kau sakiti / Rossa · 324s · title_mismatch；The Heart You Hurt (Korean Version) / ROSSA · 245s · title_mismatch |  |
| LRCLIB | empty | Hati Yang Kau Sakiti / Rossa · 241s · eligible；Hati Yang Kau Sakiti / Rossa · 242.755s · eligible；Hati Yang Kau Sakiti / Rossa · 244s · eligible；Hati Yang Kau Sakiti / Rossa · 244.584s · eligible；Hati Yang Kau Sakiti / Rossa · 248s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Hati Yang Kau Sakiti / Rossa · 243.573s · same_recording_duplicate；Hati Yang Kau Sakiti / Rossa · 244.24s · same_recording_duplicate；Hati Yang Kau Sakiti / Tereza Fahlevi · 259.529s · artist_mismatch；Hati Yang Kau Sakiti / Esther Prily · 241.937s · artist_mismatch；HATI YANG KAU SAKITI (Instrumen) / ANA ZYAN · 220.812s · title_mismatch |  |
| QQ | invalid_response | Hati Yang Kau Sakiti / Rossa · 259.24s · selected；Hati Yang Kau Sakiti / Rossa · 243s · selected |  |

### unclassified

**itunes:1457085979 · YouTube Music** · `artist_mismatch`

输入 · ROSALÍA & J Balvin - Con Altura (feat. El Guincho) [4K] / ROSALÍA & J Balvin /  / 176.627s
清洗后 · Con Altura / ROSALÍA & J Balvin, El Guincho /  / 176.627s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Con Altura (Made Popular By Rosalia, J. Balvin & El Guincho)(Karaoke Version) / Party Tyme Karaoke · 160s · title_mismatch；Con Altura (Originally Performed by Rosalía, J Balvin & El Guincho)(Instrumental Versions) / Backing Business · 161s · version_mismatch；Con Altura (Originally Performed by Rosalía, J Balvin Ft. El Guincho)(Karaoke Instrumental Version) / Hit The Button Karaoke · 159s · version_mismatch；Con altura (8-Bit Rosalía J Balvin & El Guincho Emulation) / 8-Bit Arcade · 158s · title_mismatch |  |
| LRCLIB | empty | Con Altura / ROSALÍA, J Balvin, El Guincho · 159s · eligible；Con Altura / ROSALÍA, J Balvin, El Guincho · 162s · eligible；Con Altura / ROSALÍA/J Balvin/El Guincho · 165s · eligible；Con Altura / Rosalía, J Balvin & El Guincho · 162s · eligible；Con Altura / Rosalía, J Balvin, El Guincho · 161.758s · eligible |  |
| LRCMux | candidate | Con Altura (feat. El Guincho) / ROSALÍA · 162s · eligible | lower_rank |
| NetEase | candidate | Con Altura / ROSALÍA/J. Balvin/El Guincho · 158.731s · selected；Con Altura (Made Popular By Rosalia, J. Balvin & El Guincho) [Karaoke Version] / Party Tyme Karaoke · 160.005s · title_mismatch；Con Altura (Originally Performed by Rosalía, J Balvin & El Guincho) [Instrumental Versions] / Backing Business · 161.181s · version_mismatch；Con altura (8-Bit Rosalía, J Balvin & El Guincho Emulation) / 8-Bit Arcade · 158.166s · title_mismatch |  |
| QQ | candidate | Con Altura / ROSALÍA/J Balvin/El Guincho · 161s · selected；Con Altura / The Harmony Group · 161s · artist_mismatch；Con altura / The Fruit Tingles · 161s · artist_mismatch；Con Altura / Ginebras · 131s · duration_over_8s；Con Altura / Jasmine · 132s · duration_over_8s | lower_rank |

最终选中 · NetEase · Con Altura / ROSALÍA, J. Balvin, El Guincho · 158.731s · artist_mismatch

**itunes:919235153 · IINA** · `artist_mismatch`

输入 · 01. Bunkface & Amy Search - Rentak Laguku.flac /  /  / 231.602s
清洗后 · Rentak Laguku / Bunkface & Amy Search /  / 231.602s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Rentak Laguku / bunkface、Amy Search · 231s · eligible；Rentak Laguku / bunkface、Amy Search · 231.627s · eligible；Rentak Laguku / Amy Search · 231.627s · eligible；Rentak Laguku / Amy Search、bunkface · 234s · eligible |  |
| LRCLIB | empty | Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 230s · eligible；Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 231s · eligible；Rentak Laguku / Bunkface feat. Amy Search · 234s · eligible；Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 234s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Rentak Laguku / Bunkface · 231.665s · selected；Rentak Laguku / Bunkface · 234.553s · same_recording_duplicate |  |
| QQ | empty |  |  |

最终选中 · NetEase · Rentak Laguku / Bunkface · 231.665s · artist_mismatch

**itunes:1443318163 · VLC** · `artist_mismatch`

输入 · 03 - 合久必婚.m4a / 李克勤 & 陳苑淇 /  / 193.773s
清洗后 · 合久必婚 / 李克勤 & 陳苑淇 /  / 193.773s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 合久必婚 / 李克勤 · 192s · eligible；合久必婚 / 李克勤 · 192.653s · eligible；合久必婚 / 李克勤 · 193s · eligible；合久必婚 / 李克勤 · 193.503s · eligible；合久必婚 / 陈苑淇 · 188s · eligible | lower_rank |
| LRCLIB | empty | 合久必婚 / 李克勤 & 陳苑淇 · 194s · eligible；合久必婚 / 李克勤 / 陳苑淇 · 194s · eligible；合久必婚 / 李克勤, 陳苑淇 · 194s · eligible；合久必婚 ? / 李克勤/陳苑淇 · 193s · eligible；合久必婚? / 李克勤; 陳苑淇 · 192s · eligible |  |
| LRCMux | candidate | 合久必婚 / 李克勤 · 193s · eligible |  |
| NetEase | empty | 合久必婚 / 李克勤/陈苑淇 · 193.373s · ambiguous_gap；合久必婚 / 李克勤 · 192.679s · ambiguous_gap；合久必婚 / 李克勤 · 193.373s · ambiguous_gap；合久必婚 (Live In Hong Kong / 2015) / 容祖儿/李克勤 · 251.448s · version_mismatch；合久必婚 (Live) / 李克勤 · 180.499s · version_mismatch |  |
| QQ | candidate | 合久必婚 / 李克勤 · 193s · selected；合久必婚 / 李克勤 · 193.773s · selected；合久必婚 / 左麟右李 · 193.773s · artist_mismatch；合久必婚 / 李克勤/陈逸璇 · 193.773s · artist_mismatch；合久必婚 / 谭咏麟/李克勤 · 193.773s · artist_mismatch | lower_rank |

最终选中 · LRCMux · 合久必婚 / 李克勤 · 193s · artist_mismatch

**itunes:1752842254 · VLC** · `artist_mismatch`

输入 · 03 - 雀躍.m4a / 任然 & 小來哥 /  / 235.645s
清洗后 · 雀躍 / 任然 & 小來哥 /  / 235.645s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 雀跃 / 任然 · 232s · eligible；雀跃 / 任然 · 232.724s · eligible；雀跃 / 任然、小来 · 235s · artist_mismatch；【无损音质】任然 - 雀跃  多想留在你的身边 让爱渗透了 整个世界  动态歌词  高音质 / 甜梦终醒 · 232s · title_mismatch；一步之遥 / 任然 · 314s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 《共赴明天》-《2401》第三期ED - SK【剪刀剧团】 / SK【剪刀剧团】 · 235.776s · title_mismatch；雀跃 (Cover 任然 & 小来哥) / 南风故里 · 235.658s · title_mismatch；雀跃 (Cover 任然/小来哥) / 呆子 · 220.403s · title_mismatch；雀跃2025 / 胡炸炸o3o · 218s · title_mismatch；雀跃（Cover 小来哥\|任然） / Unn/Ethan Winters · 238.376s · title_mismatch |  |
| QQ | candidate | 雀跃 / 任然 · 235.645s · selected；雀跃 / 任然 · 232s · selected；雀跃 / 任然/小来 · 235.645s · artist_mismatch；雀跃 / 侯天乐 · 235.645s · artist_mismatch；雀跃 / 赵偲旖 · 235.645s · artist_mismatch | lower_rank |

最终选中 · Kugou · 雀跃 / 任然 · 232.724s · artist_mismatch

**itunes:854908249 · YouTube Music** · `content_ambiguity`

输入 · Baby Don't Cry【動態歌詞】 / EXO - Topic /  / 249.019s
清洗后 · Baby Don't Cry / EXO /  / 249.019s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Baby Don't Cry / EXO · 244s · eligible；Baby, Don't Cry (网友改编) / EXO · 234s · eligible；Baby,Don't Cry(人鱼的眼泪) / EXO-K · 244.5s · artist_mismatch；Baby,Don't Cry(人鱼的眼泪) / EXO-K · 244s · artist_mismatch；Baby Don't Cry (인어의 눈물) / EXO · 244.662s · title_mismatch |  |
| LRCLIB | candidate | Baby Don't Cry / EXO · 244.626s · selected；Baby Don't Cry / EXO · 245s · eligible；Baby Don't Cry / EXO · 234s · eligible；Baby Don't Cry (人鱼的眼泪) / EXO · 235s · eligible；Baby, Don't Cry / EXO · 234s · eligible | content_ambiguity |
| LRCMux | empty | Baby Don't Cry (인어의 눈물) / EXO · 233s · title_mismatch |  |
| NetEase | candidate | Baby Don't Cry / EXO · 244.626s · selected；Baby, Don't Cry (人鱼的眼泪) / EXO · 235.946s · same_recording_duplicate；Baby, Don't Cry / CHANYEOL/欧阳娜娜 · 212.413s · duration_over_8s；Baby, Don't Cry (인어의 눈물) / EXO · 235.946s · title_mismatch；Baby,don't Cry (伴奏) / EXO · 235.049s · title_mismatch | content_ambiguity |
| QQ | empty | Baby Don't Cry / EXO · 249.019s · same_recording_duplicate；Baby, Don't Cry / EXO · 249.019s · same_recording_duplicate；Baby, Don't Cry (人鱼的眼泪) / EXO · 249.019s · selected；Baby,Don't Cry / EXO · 249.019s · same_recording_duplicate；Baby Don't Cry / 大声 · 249.019s · artist_mismatch |  |

**itunes:1521301448 · YouTube Music** · `duration_over`

输入 · Die Ärzte - Männer sind Schweine [4K] / Die Ärzte /  / 272.933s
清洗后 · Männer sind Schweine / Die Ärzte /  / 272.933s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Männer sind Schweine / Die Arzte · 268s · eligible；Männer Sind Schweine / Die Arzte · 257s · eligible；Männer sind Schweine / Blank & Jones · 268.408s · artist_mismatch；Du willst mich küssen / Die Arzte · 189s · title_mismatch；Ist das alles? / Die Arzte · 333s · title_mismatch |  |
| LRCLIB | empty | Männer Sind Schweine / Die Ärzte · 271s · eligible；Männer sind Schweine / Die Ärzte · 273s · eligible；Männer Sind Schweine / Die Ärzte · 268s · eligible；Männer Sind Schweine / Die Ärzte · 269s · eligible；Männer sind Schweine / Die Ärzte · 268s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Männer sind Schweine / Die Ärzte · 269.373s · same_recording_duplicate；Männer Sind Schweine / Die Ärzte · 257.933s · ambiguous_shadow；Männer Sind Schweine (In the Style of Die Ärzte) [Karaoke Version] / Ameritz Countdown Karaoke · 214.828s · title_mismatch；Männer Sind Schweine (Live) / Die Ärzte · 256.333s · version_mismatch；Männer sind Schweine / Der Letzte Schrei · 214.746s · duration_over_8s |  |
| QQ | empty |  |  |

最终选中 · NetEase · Männer sind Schweine / Die Ärzte · 269.373s · duration_over

**itunes:533699934 · VLC** · `duration_over`

输入 · 03 - Arjuna.m4a / Dewa 19 /  / 313.533s
清洗后 · Arjuna / Dewa 19 /  / 313.533s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Arjuna / Dewa 19 · 323s · eligible；Arjuna / Maman · 307s · artist_mismatch；ARJUNA / Skenz、FKENZ · 269s · duration_over_8s；Arjuna / Emir Khan · 251s · duration_over_8s；Arjuna / FOB · 369s · duration_over_8s |  |
| LRCLIB | empty | Arjuna / Dewa 19 · 312s · eligible；Arjuna / Dewa 19 · 314s · eligible；Arjuna / Dewa 19 · 323s · eligible；Arjuna / Dewa 19 · 323.52s · eligible；Arjuna (feat. Ello) / Dewa 19 · 323s · eligible |  |
| LRCMux | candidate | Arjuna / Dewa 19 · 323s · eligible | identity_ambiguous |
| NetEase | empty | Arjuna / Dewa 19/ALL STARS · 325.215s · ambiguous_gap；Arjuna / Dewa 19/Ello · 323.475s · ambiguous_gap；Arjuna (All Stars) / Dewa 19 · 325.215s · title_mismatch；Badass / Arjuna · 147.586s · title_mismatch；Duality / Arjuna · 539.506s · title_mismatch |  |
| QQ | empty | Escapism / Arjuna Oakes · 313.533s · title_mismatch；I'Ll Be Waiting (Kabhi Jo Baadal) / Arjun/Arijit Singh · 313.533s · title_mismatch |  |

最终选中 · Kugou · Arjuna / Dewa 19 · 323s · duration_over

**itunes:1857545617 · IINA** · `duration_over`

输入 · 01. 周深 - 起風了.flac /  /  / 323.796s
清洗后 · 起風了 / 周深 /  / 323.796s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 起风了 / 周深 · 309s · eligible；起风了 / 周深 · 311s · eligible；起风了 / 周深 · 311.68s · eligible；起风了 / 买辣椒也用券 · 325s · artist_mismatch；起风了 / 买辣椒也用券 · 321s · artist_mismatch | lower_rank |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 起风了 / 周深 · 311.485s · selected；起风了 / 冯沁苑(买辣椒也用券) · 325.868s · artist_mismatch；周深 - 起风了 (5OC Bootleg) / 5OC · 289.501s · title_mismatch；望 / 周深 · 250.547s · title_mismatch；浮光 / 周深 · 274.544s · title_mismatch |  |
| QQ | candidate | 起风了 / 周深 · 323.796s · selected；起风了 / 周深 · 311s · selected | lower_rank |

最终选中 · NetEase · 起风了 / 周深 · 311.485s · duration_over

**itunes:6766440193 · Kugou Music** · `no_candidates`

输入 · des fleurs / Tove Lo & Stromae /  / 172.545s
清洗后 · des fleurs / Tove Lo & Stromae /  / 172.545s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Café des Fleurs (feat. LUXIFIED) / Producer Mr. Jo、LUXIFIED · 231s · title_mismatch；Des Fleurs / Scarlett Ferrari、LEANDRO DOS SANTOS · 200s · duration_over_8s；Des Fleurs dans l'orage / ELIAS SILLON、Alma Rive · 85s · title_mismatch；Des fleurs (Explicit) / ALPHAaND0ME6A · 154s · title_mismatch；Des fleurs pour Salinger / Indochine · 368s · title_mismatch |  |
| LRCLIB | empty | des fleurs / tove lo & stromae · 173s · eligible；Des Fleurs / Tove Lo, Stromae · 176s · eligible；des fleurs / Tove Lo & Stromae · 176s · eligible；des fleurs x stromae / Tove Lo e Stromae · 173s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | I’m your girl right? / Tove Lo · 169.059s · title_mismatch；des fleurs x stromae / Tove Lo/Stromae · 172.544s · title_mismatch |  |
| QQ | empty | DES FLEURS (Explicit) / Oordaya · 197s · title_mismatch；Des Fleurs / 9ICK/Hippo Dreams/mariussax · 138s · duration_over_8s；Des Fleurs / Ak Benjamin · 203s · duration_over_8s；Des Fleurs / Renaissance Park · 153s · duration_over_8s；Des Fleurs / Scarlett Ferrari/LEANDRO DOS SANTOS · 200s · duration_over_8s |  |

**itunes:267555332 · IINA** · `no_candidates`

输入 · 01. Ligabue - Ho Messo Via.flac /  /  / 284.173s
清洗后 · Ho Messo Via / Ligabue /  / 284.173s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ho messo via / ligabue · 286s · eligible；Ho messo via (2020 Remaster) / ligabue · 286s · eligible；Ho Messo Via / Luciano Ligabue · 284s · artist_mismatch；Ho messo via / Studio Sound Group · 286s · artist_mismatch；Ho messo via / Studio Sound Group · 282s · artist_mismatch |  |
| LRCLIB | empty | Ho Messo Via / Ligabue · 286s · eligible；Ho messo via / Ligabue · 286s · eligible；Ho messo via / Ligabue · 290.386s · eligible；Ho messo via / Ligabue · 290.388s · eligible；Ho messo via / Ligabue · 270s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Ho messo via / Ligabue · 286.146s · ambiguous_gap；Ho messo via (2020 Remaster) / Ligabue · 286.146s · ambiguous_gap；Ho messo via / Mikele Soave/Luciano Ligabue · 288.888s · artist_mismatch；Ho messo via (Live) / Ligabue · 290.429s · version_mismatch；Ho messo via (Live) [Remastered] / Ligabue · 308.146s · version_mismatch |  |
| QQ | empty |  |  |

## Top 5 共性问题的补充样本

### resolver_metadata_unverified

**itunes:1533955574 · Kugou Music** · `resolver_metadata_unverified`

输入 · Westerland / Die Ärzte /  / 221.173s
清洗后 · Westerland / Die Ärzte /  / 221.173s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Westerland / Die Arzte · 221s · eligible；Westerland / Die Arzte · 225s · eligible；Schrei nach Liebe / Die Arzte · 247s · title_mismatch；Schrei nach Liebe / Die Arzte · 254s · title_mismatch；Schwanz ab / Die Arzte · 109s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | Westerland / Die Ärzte · 220s · eligible | resolver_metadata_unverified |
| NetEase | empty | Westerland / Die Ärzte · 221.173s · ambiguous_gap；Westerland / Die Ärzte · 225.097s · ambiguous_gap；Westerland / Die Ärzte · 258s · duration_over_8s；Westerland / Die Ärzte · 363s · duration_over_8s；Westerland (Extended Ganja) / Die Ärzte · 288.417s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1884031137 · YouTube Music** · `resolver_metadata_unverified`

输入 · Was ist mit uns los (Lyrics) / Die Toten Hosen - Topic /  / 247.307s
清洗后 · Was ist mit uns los / Die Toten Hosen /  / 247.307s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Was ist mit uns los / Die Toten Hosen · 232s · eligible；Was ist mit uns los? / Eiserne Heimat · 248s · artist_mismatch；51st State / Die Toten Hosen、Justin Sullivan、new model army · 153s · title_mismatch；Alles oder nichts / Die Toten Hosen · 202s · title_mismatch；Forever Young / Die Toten Hosen、Marian Gold、Alphaville · 209s · title_mismatch |  |
| LRCLIB | empty | Was ist mit uns los / Die Toten Hosen · 232s · eligible |  |
| LRCMux | candidate | Was ist mit uns los / Die Toten Hosen · 232s · eligible | resolver_metadata_unverified |
| NetEase | empty | Was ist mit uns los / Die Toten Hosen · 232.306s · same_recording_duplicate；Israelites / Die Toten Hosen · 179.8s · title_mismatch；WAS IST MIT UNS? / YDRA · 196.285s · title_mismatch；Was ist mit uns / AKKU · 236.8s · title_mismatch；Was ist mit uns / ok.danke.tschüss · 235.045s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:731943041 · Soda Music** · `resolver_metadata_unverified`

输入 · Octobre (Remastered) / Francis Cabrel /  / 215.587s
清洗后 · Octobre (Remastered) / Francis Cabrel /  / 215.587s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Octobre (Remaster) / francis cabrel · 215s · eligible；Octobre (Remastered) / francis cabrel · 215s · eligible；Octobre / francis cabrel · 213s · eligible；C'est la faute à Dylan / C'est la Faute à Bashung、francis cabrel · 181s · title_mismatch；Gardien De Nuit / francis cabrel · 180s · title_mismatch |  |
| LRCLIB | empty | OCTOBRE (REMASTERED) / Francis Cabrel · 215s · eligible；Octobre (Remastered) / Francis Cabrel · 213.629s · eligible；Octobre (Remastered) / Francis Cabrel · 215s · eligible；Octobre (Remastered) / Francis Cabrel · 216s · eligible；Octobre (Remastered) / Francis Cabrel · 211s · eligible |  |
| LRCMux | candidate | Octobre (Remastered) / Francis Cabrel · 215s · eligible | resolver_metadata_unverified |
| NetEase | empty | Octobre / Francis Cabrel · 213.67s · ambiguous_gap；Octobre / Francis Cabrel · 215s · ambiguous_gap；Octobre (Remastered) / Francis Cabrel · 215.643s · ambiguous_gap；Octobre (Remastered) / Skarblown · 210s · artist_mismatch；Je l'aime à mourir / Francis Cabrel · 163.305s · title_mismatch |  |
| QQ | empty | Octobre (Remastered) / Francis Cabrel · 215s · ambiguous_gap；Octobre / Francis Cabrel · 213s · ambiguous_gap；9 Octobre (Remasterisée\|Remastered) / Serguei Thoro · 251s · title_mismatch；Au petit matin (Marie-Antoinette 16 octobre 1792 - 25 vendemiaire an II) (2024 Remastered Edition) / Franca di Renzo · 151s · title_mismatch；C'est écrit (Album Version) / Francis Cabrel · 350s · title_mismatch |  |

**itunes:693461514 · Spotify** · `resolver_metadata_unverified`

输入 · La fée / ZAZ / Zaz / 245.386s
清洗后 · La fée / ZAZ / Zaz / 245.386s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | La fée / Zaz · 245s · eligible |  |
| LRCLIB | candidate | La fée / ZAZ · 245s · selected | unverified_cross_platform_timeline |
| LRCMux | candidate | La fée / ZAZ · 245s · eligible | resolver_metadata_unverified |
| NetEase | empty | La Fee / Zaz · 307.746s · duration_over_8s；La fée / Zaz · 173.426s · duration_over_8s；La fée / Zaz · 201.68s · duration_over_8s；La fée (Live) / Zaz · 307.746s · version_mismatch；La fée (Sur la route Live 2015) / Zaz · 323.693s · version_mismatch |  |
| QQ | empty | la fée / Marguerite · 245.386s · artist_mismatch |  |

**itunes:1438076298 · Kugou Music** · `resolver_metadata_unverified`

输入 · UNION (TV Size) / OxT /  / 90.693s
清洗后 · UNION (TV Size) / OxT /  / 90.693s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | UNION (TV Size) / OxT · 90s · eligible；BLOOM OF YOUTH / OxT · 259s · title_mismatch；Clattanoia / OxT · 234s · title_mismatch；Clattanoia / OxT · 235s · title_mismatch；Clattanoia / OxT · 237s · title_mismatch |  |
| LRCLIB | empty | Union (TV Size) / OxT · 91s · selected |  |
| LRCMux | candidate | Union (TV Size) / OxT · 90s · eligible | resolver_metadata_unverified |
| NetEase | empty | UNION (TV Size) / Piano Pan · 88.188s · artist_mismatch；Clattanoia / OxT · 237.88s · title_mismatch；GO CRY GO / OxT · 217.759s · title_mismatch；HIGHEST / OxT · 216.552s · title_mismatch；HOLLOW HUNGER / OxT · 223.141s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1464635122 · Soda Music** · `resolver_metadata_unverified`

输入 · ray / BUMP OF CHICKEN /  / 300.680s
清洗后 · ray / BUMP OF CHICKEN /  / 300.680s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | RAY / BUMP OF CHICKEN · 300s · eligible；ray / BUMP OF CHICKEN、初音ミク · 300s · eligible；ray (超かぐや姫！ Version) / 夏吉ゆうこ、早見沙織 · 301s · artist_mismatch；(Please) Forgive / BUMP OF CHICKEN · 294s · title_mismatch；Hit The Road Jack / Ray Charles · 118s · title_mismatch |  |
| LRCLIB | empty | ray / BUMP OF CHICKEN · 300s · eligible；ray / BUMP OF CHICKEN · 301s · selected；ray feat. 初音ミク / BUMP OF CHICKEN · 302s · same_recording_duplicate；ray / BUMP OF CHICKEN · 306s · eligible；ray / BUMP OF CHICKEN · 110s · duration_over_8s |  |
| LRCMux | candidate | Ray / BUMP OF CHICKEN · 300s · eligible | resolver_metadata_unverified |
| NetEase | empty | Ray(合唱Ver.) / 初音ミク/BUMP OF CHICKEN · 300.303s · ambiguous_gap；ray / BUMP OF CHICKEN/初音ミク · 300.303s · ambiguous_gap；ray / BUMP OF CHICKEN · 306.226s · ambiguous_gap；Ray / livetune/初音ミク · 336.106s · duration_over_8s；ray / 初音ミク/BUMP OF CHICKEN/livetune · 349.848s · duration_over_8s |  |
| QQ | empty | ray / BUMP OF CHICKEN · 300.68s · ambiguous_gap；ray / BUMP OF CHICKEN/livetune · 300.68s · ambiguous_gap；ray / BUMP OF CHICKEN/初音未来 · 300.68s · ambiguous_gap；Dancing / Ray-X · 300.68s · title_mismatch；Hit the road Jack / Ray Charles · 300.68s · title_mismatch |  |

**itunes:1443311445 · IINA** · `resolver_metadata_unverified`

输入 · 01. 張學友 - 祗想一生跟你走.flac /  /  / 311.800s
清洗后 · 祗想一生跟你走 / 張學友 /  / 311.800s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一千个伤心的理由 / 张学友 · 276s · title_mismatch；一千个伤心的理由 / 张学友 · 278s · title_mismatch；一千个伤心的理由 / 张学友 · 280s · title_mismatch；一路上有你 / 张学友 · 282s · title_mismatch；不经不觉 / 张学友 · 224s · title_mismatch |  |
| LRCLIB | empty | 祗想一生跟你走 / 張學友 · 312s · eligible；祗想一生跟你走 / 張學友 · 313s · eligible；祗想一生跟你走 / 張學友 · 313.344s · eligible；祗想一生跟你走 / 張學友 · 307s · eligible；祗想一生跟你走 / 張學友 · 309.202s · eligible |  |
| LRCMux | candidate | 祗想一生跟你走 / Jacky Cheung · 305s · eligible | resolver_metadata_unverified |
| NetEase | empty | 偷心 / 张学友 · 261.333s · title_mismatch；只想一生跟你走 / 张学友 · 311.8s · title_mismatch；只想一生跟你走 / 张学友 · 313.91s · title_mismatch；只愿一生爱一人 / 张学友 · 256.013s · title_mismatch；吻别 / 张学友 · 302.093s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1413542882 · IINA** · `resolver_metadata_unverified`

输入 · 01. 陳粒 - 奇妙能力歌.flac /  /  / 255.093s
清洗后 · 奇妙能力歌 / 陳粒 /  / 255.093s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 奇妙能力歌 / 陈粒 · 253.245s · eligible；奇妙能力歌 / 陈粒 · 253s · eligible；奇妙能力歌 / 陈粒 · 245s · eligible；奇妙能力歌 / yc · 253s · artist_mismatch；世界正中 / 陈粒 · 236s · title_mismatch | unverified_user_contribution |
| LRCLIB | empty | 奇妙能力歌 / 陳粒 · 255s · eligible；奇妙能力歌 / 陳粒 · 255.093s · eligible；奇妙能力歌 / 陳粒 · 252s · eligible；奇妙能力歌 / 陳粒 · 245s · eligible |  |
| LRCMux | candidate | 奇妙能力歌 / 陳粒 · 255s · eligible | resolver_metadata_unverified |
| NetEase | empty | 奇妙能力歌 / 柚子/陈粒 · 253.305s · ambiguous_gap；奇妙能力歌 / 陈粒 · 253s · ambiguous_gap；奇妙能力歌 / 陈粒 · 253.09s · ambiguous_gap；奇妙能力歌 / 陈粒 · 245.264s · ambiguous_gap；历历万乡 / 陈粒 · 212.307s · title_mismatch |  |
| QQ | empty | 奇妙能力歌 / 陈粒 · 255.093s · ambiguous_gap；奇妙能力歌 / 陈粒/江莎莎/高佳依/张芸乔 · 255.093s · ambiguous_gap；奇妙能力歌 / 任然 · 255.093s · artist_mismatch；奇妙能力歌Demo / 陈粒 · 255.093s · title_mismatch |  |

**itunes:1227767898 · YouTube Music** · `resolver_metadata_unverified`

输入 · Vetusta Morla - Saharabbey Road [4K] / Vetusta Morla /  / 292.653s
清洗后 · Saharabbey Road / Vetusta Morla /  / 292.653s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Saharabbey Road / Vetusta Morla、Orquesta Sinfónica de la Región de Murcia · 289s · eligible；Saharabbey Road / Vetusta Morla · 277s · eligible；1, 2, 3, Big Bang / Vetusta Morla · 167s · title_mismatch；Bailar en Beirut / Vetusta Morla · 227s · title_mismatch；Catedrales / Vetusta Morla · 221s · title_mismatch | identity_ambiguous |
| LRCLIB | candidate | Saharabbey Road / Vetusta Morla · 289s · selected；Saharabbey Road / Vetusta Morla · 278s · eligible；Saharabbey Road / Vetusta Morla · 334s · duration_over_8s；Saharabbey Road / Vetusta Morla · 362s · duration_over_8s；Saharabbey Road / Vetusta Morla · 362.253s · duration_over_8s | identity_ambiguous |
| LRCMux | candidate | Saharabbey Road / Vetusta Morla · 278s · eligible | resolver_metadata_unverified |
| NetEase | empty | Saharabbey Road / Vetusta Morla · 276.967s · selected；Saharabbey Road (Directo 15151) (En Directo) / Vetusta Morla · 334.001s · title_mismatch；Saharabbey Road (Directo Estadio Metropolitano) / Vetusta Morla/Aliboria/El Naan · 362.292s · title_mismatch；Saharabbey Road (En Directo) / Vetusta Morla · 289.044s · title_mismatch |  |
| QQ | invalid_response | Saharabbey Road / Vetusta Morla · 277s · selected；23 de Junio / Vetusta Morla · 207s · title_mismatch；Año Nuevo / Vetusta Morla · 266s · title_mismatch；Canción de Vuelta / Vetusta Morla · 233s · title_mismatch；Copenhague / Vetusta Morla · 303s · title_mismatch |  |

**itunes:1753305194 · Spotify** · `resolver_metadata_unverified`

输入 · Mencari Cinta (feat. Bunga Citra Lestari) / Noah / Keterkaitan Keterikatan / 297.773s
清洗后 · Mencari Cinta (feat. Bunga Citra Lestari) / Noah / Keterkaitan Keterikatan / 297.773s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Mencari Cinta / NOAH、Bunga Citra Lestari · 297s · eligible；Mencari Cinta / NOAH、Bunga Citra Lestari · 299s · eligible；. a mill (Explicit) / NOAH · 147s · title_mismatch；.idk why (Explicit) / NOAH · 170s · title_mismatch；.limit / NOAH · 221s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | Mencari Cinta / Noah · 297s · eligible | resolver_metadata_unverified |
| NetEase | empty | Mencari Cinta / Noah/Bunga Citra Lestari · 299.105s · selected；Mencari Cinta / BCL/Noah · 292.44s · ambiguous_shadow；Mencari Cinta / Noah/BCL · 292.44s · same_recording_duplicate；Mencari Cinta / Noah · 280.104s · duration_over_8s |  |
| QQ | empty |  |  |

### identity_ambiguous

**itunes:1521300485 · Kugou Music** · `identity_ambiguous`

输入 · Wie es geht / Die Ärzte /  / 240.040s
清洗后 · Wie es geht / Die Ärzte /  / 240.040s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Wie Es Geht / Die Arzte · 240s · eligible；Wie es geht / Krankenkasse · 240s · artist_mismatch；Wie es geht / kikki · 240s · artist_mismatch；Buddy Holly's Brille / Die Arzte · 216s · title_mismatch；Dein Vampyr / Die Arzte · 193s · title_mismatch |  |
| LRCLIB | candidate | Wie Es Geht / Die Ärzte · 240s · selected；Wie es geht / Die Ärzte · 240s · eligible；Wie es geht / Die Ärzte · 233s · eligible；Wie Es Geht / Die Ärzte · 208s · duration_over_8s；Wie Es Geht / Die Ärzte · 218s · duration_over_8s | identity_ambiguous |
| LRCMux | empty |  |  |
| NetEase | candidate | Wie Es Geht / Die Ärzte · 240.04s · selected；Wie Es Geht / Die Ärzte · 277s · duration_over_8s；Wie es geht / Die Ärzte · 224.213s · duration_over_8s；Wie es geht (Live) / Die Ärzte · 220.853s · version_mismatch | identity_ambiguous |
| QQ | invalid_response | Wie Es Geht / Die Arzte · 240s · selected；Junge / Die Arzte · 187s · title_mismatch；M&F / Die Arzte · 256s · title_mismatch；Männer Sind Schweine / Die Arzte · 257s · title_mismatch；Männer sind Schweine / Die Arzte · 269s · title_mismatch |  |

**itunes:193411001 · Kugou Music** · `identity_ambiguous`

输入 · Aquello Que Me Diste / Alejandro Sanz /  / 285.520s
清洗后 · Aquello Que Me Diste / Alejandro Sanz /  / 285.520s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Aquello Que Me Diste / Alejandro Sanz · 285s · eligible；Aquello que me diste / Alejandro Sanz · 285s · eligible；Aquello que me diste / Alejandro Sanz · 285.597s · eligible；Aquello Que Me Diste / Randy Feijoo · 342s · duration_over_8s；Aquello Que Me Diste / sergio vargas · 257s · duration_over_8s | identity_ambiguous |
| LRCLIB | empty | Aquello Que Me Diste / Alejandro Sanz · 286s · eligible；Aquello que me Diste / Alejandro Sanz · 286s · eligible；Aquello que me diste / Alejandro Sanz · 283.933s · eligible；Aquello que me diste / Alejandro Sanz · 285.555s · eligible；Aquello que me diste / Alejandro Sanz · 286s · eligible |  |
| LRCMux | candidate | Aquello que me diste / Alejandro Sanz · 285s · eligible | identity_ambiguous |
| NetEase | candidate | Aquello Que Me Diste / Alejandro Sanz · 285.582s · same_recording_duplicate；Aquello que me diste / Alejandro Sanz · 285.52s · same_recording_duplicate；Aquello Que Me Diste (En Directo En El Estadio Vicente Calderón / 2017) / Alejandro Sanz/Pablo López/Michael Thomas · 299.328s · title_mismatch；Aquello que me diste (Concierto Tour Más 98) / Alejandro Sanz · 305.226s · title_mismatch | identity_ambiguous |
| QQ | empty |  |  |

**itunes:1444071448 · NetEase Cloud Music** · `identity_ambiguous`

输入 · California / Mylène Farmer / Anamorphosée / 298.467s
清洗后 · California / Mylène Farmer / Anamorphosée / 298.467s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | California / Mylène Farmer · 298s · eligible；California / Mylène Farmer · 299.781s · eligible；California / Mylène Farmer · 300s · eligible | timeline_conflict |
| LRCLIB | candidate | California / Mylène Farmer · 298s · selected；California / Mylène Farmer · 300s · eligible | timeline_conflict |
| LRCMux | candidate | California / Mylène Farmer · 298s · eligible | identity_ambiguous |
| NetEase | candidate | California / Mylène Farmer · 298.466s · same_recording_duplicate；California / Mylène Farmer · 299s · same_recording_duplicate；California / Mylène Farmer · 300.813s · same_recording_duplicate；California (Live 2019) / Mylène Farmer · 370.195s · version_mismatch；California (Radio Edit) / Mylène Farmer · 252.16s · title_mismatch | identity_ambiguous |
| QQ | candidate | California / Mylène Farmer · 298s · selected；California / Mylène Farmer · 298.467s · selected | timeline_conflict |

**itunes:493982733 · NetEase Cloud Music** · `identity_ambiguous`

输入 · Un'altra Te / Eros Ramazzotti / Eros Best Love Songs (Special Edition) / 281.147s
清洗后 · Un'altra Te / Eros Ramazzotti / Eros Best Love Songs (Special Edition) / 281.147s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Un'altra te / Eros Ramazzotti · 280s · eligible；Un'altra te / Eros Ramazzotti · 281s · eligible；Un'altra te (Remastered 2021) / Eros Ramazzotti · 281s · eligible；Un'altra Te / Eros Ramazzotti · 279s · eligible；Un'altra Te / Eros Ramazzotti · 289s · eligible |  |
| LRCLIB | candidate | Un'altra Te / Eros Ramazzotti · 281s · selected | timeline_conflict |
| LRCMux | candidate | Un'altra te / Eros Ramazzotti · 280s · eligible | resolver_metadata_unverified |
| NetEase | candidate | Un'Altra Te / Eros Ramazzotti · 281.216s · selected | timeline_conflict |
| QQ | candidate | Un' Altra Te / Eros Ramazzotti · 281s · selected；Un' Altra Te / Eros Ramazzotti · 281.147s · selected | identity_ambiguous |

**itunes:1538260334 · NetEase Cloud Music** · `identity_ambiguous`

输入 · Ref:rain / Aimer / Ref:rain / 眩いばかり - EP / 290.147s
清洗后 · Ref:rain / Aimer / Ref:rain / 眩いばかり - EP / 290.147s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Ref:rain / Aimer · 289s · eligible；Ref:rain / Aimer · 290s · eligible；Ref:rain / Aimer · 290.037s · eligible；After Rain (Scarlet Version) / Aimer · 301s · title_mismatch；Brave Shine / Aimer · 231s · title_mismatch | identity_ambiguous |
| LRCLIB | candidate | Ref:rain / Aimer · 289s · selected；Ref：rain / Aimer · 290s · eligible | timeline_conflict |
| LRCMux | candidate | Ref:rain / Aimer · 290s · eligible | identity_ambiguous |
| NetEase | candidate | Ref:rain / Aimer · 290.202s · selected | timeline_conflict |
| QQ | candidate | Ref:rain / Aimer · 290s · selected；Ref:rain / Aimer · 290.147s · selected | identity_ambiguous |

**itunes:1464634868 · VLC** · `identity_ambiguous`

输入 · 03 - オンリー ロンリー グローリー.m4a / BUMP OF CHICKEN /  / 291.120s
清洗后 · オンリー ロンリー グローリー / BUMP OF CHICKEN /  / 291.120s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | オンリー ロンリー グローリー / BUMP OF CHICKEN · 291s · eligible；オンリー ロンリー グローリー / BUMP OF CHICKEN · 293.075s · eligible；オンリー ロンリー グローリー / BUMP OF CHICKEN · 286s · eligible；Gravity / BUMP OF CHICKEN · 308s · title_mismatch；Gravity / BUMP OF CHICKEN · 309s · title_mismatch | identity_ambiguous |
| LRCLIB | empty | オンリー ロンリー グローリー / BUMP OF CHICKEN · 290.011s · eligible；オンリー ロンリー グローリー / BUMP OF CHICKEN · 291s · eligible；オンリー ロンリー グローリー / BUMP OF CHICKEN · 287s · eligible；オンリー ロンリー グローリー / BUMP OF CHICKEN · 286s · eligible；Only Lonely Glory [オンリー ロンリー グローリー] / BUMP OF CHICKEN · 286s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | オンリー ロンリー グローリー / BUMP OF CHICKEN · 291.12s · ambiguous_gap；オンリー ロンリー グローリー / BUMP OF CHICKEN · 286.255s · ambiguous_gap；なないろ (Cover) [オルゴール] [ドラマ「おかえりモネ」主題歌] [オリジナル歌手：BUMP OF CHICKEN] / Mobile Melody Series · 35.49s · title_mismatch；オンリー ロンリー グローリー　(アルバムエディット) / BUMP OF CHICKEN · 291.12s · title_mismatch；オンリーロンリーグローリー (BUMP OF CHICKEN : オリジナル歌手) / Mobile Melody Series · 35.137s · duration_over_8s |  |
| QQ | candidate | オンリー ロンリー グローリー / BUMP OF CHICKEN · 286s · selected；2004-050 BumpOfChicken - オンリー ロンリー グローリー / 罗大方 · 286s · title_mismatch；GO / BUMP OF CHICKEN · 361s · title_mismatch；Hello,world! / BUMP OF CHICKEN · 255s · title_mismatch；I / BUMP OF CHICKEN · 246s · title_mismatch | identity_ambiguous |

**itunes:1326744180 · IINA** · `identity_ambiguous`

输入 · 01. Yuna - Lautan.flac /  /  / 272.379s
清洗后 · Lautan / Yuna /  / 272.379s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Lautan / Yuna · 281s · eligible；Lautan / Yuna · 281.051s · eligible；Lautan (伴奏) / YUNA · 273s · title_mismatch；Lautan (伴奏) / Yuna · 281s · title_mismatch | identity_ambiguous |
| LRCLIB | candidate | Lautan / Yuna · 272.378s · eligible；Lautan / Yuna · 272.426s · selected；Lautan / Yuna · 281s · eligible | identity_ambiguous |
| LRCMux | candidate | Lautan / Yuna · 272s · eligible | identity_ambiguous |
| NetEase | empty | Lautan / Yuna · 281.051s · selected；Crush / Yuna/Usher · 243.133s · title_mismatch；Dance Like Nobody's Watching / Yuna · 225.267s · title_mismatch；Fading Flower / Yuna · 196.571s · title_mismatch；Favourite Thing / Yuna · 219.8s · title_mismatch |  |
| QQ | invalid_response | Lautan / Yuna · 281s · selected；LAUTAN / Ariyona Febly · 287s · artist_mismatch；Lautan / Hanip Khairullah Btrk · 289s · artist_mismatch；Crush / Yuna/Usher · 243s · title_mismatch；Don't Call Me / TOKiMONSTA/Yuna · 216s · title_mismatch |  |

**itunes:1718657004 · VLC** · `identity_ambiguous`

输入 · 03 - 一葷一素.m4a / 毛不易 /  / 281.347s
清洗后 · 一葷一素 / 毛不易 /  / 281.347s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 一程山路 / 毛不易 · 215s · title_mismatch；一荤一素 / 毛不易 · 209s · duration_over_8s；一荤一素 (2025海南春节联欢晚会现场) / 毛不易 · 237s · title_mismatch；一荤一素 (DJ Flux墨麟版) / 毛不易、DJFlux墨麟 · 215s · title_mismatch；一荤一素 (DJ Solstice晦朔版) / 毛不易、DJSolstice晦朔 · 201s · title_mismatch |  |
| LRCLIB | candidate | 一葷一素 / 毛不易 · 281s · selected | identity_ambiguous |
| LRCMux | empty |  |  |
| NetEase | candidate | 一荤一素 / 毛不易 · 281.346s · selected；一荤一素 (Live) / 毛不易 · 314.365s · version_mismatch；一荤一素 (伴奏) / 毛不易 · 280.261s · title_mismatch；一荤一素（cover：毛不易） / 银越 · 281.494s · title_mismatch；呓语 / 毛不易 · 271.192s · title_mismatch | identity_ambiguous |
| QQ | empty | 一荤一素 / 毛不易 · 281.347s · selected；一荤一素 /  · 281.347s · artist_mismatch；一荤一素 / 李思思 · 281.347s · artist_mismatch；一荤一素 / 而已 · 281.347s · artist_mismatch；一荤一素 (Live) / 毛不易 · 314s · version_mismatch |  |

**itunes:254264308 · YouTube Music** · `identity_ambiguous`

输入 · Muñeca de Trapo (Official Audio) / La Oreja de Van Gogh / Guapa / 248.987s
清洗后 · Muñeca de Trapo / La Oreja de Van Gogh / Guapa / 248.987s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Muñeca de Trapo / La Oreja de Van Gogh · 243s · eligible；Muñeca de Trapo / La Oreja de Van Gogh · 254s · eligible；Muñeca de Trapo / La Oreja de Van Gogh · 254.746s · eligible；Muñeca de Trapo / La Oreja de Van Gogh · 234s · eligible；Muñeca de Trapo / La Oreja de Van Gogh · 235s · eligible | identity_ambiguous |
| LRCLIB | empty | Muñeca De Trapo / La Oreja De Van Gogh · 243s · eligible；Muñeca de Trapo / La Oreja de Van Gogh · 242s · eligible；Muñeca De Trapo / La Oreja De Van Gogh · 232s · eligible；Muñeca De Trapo / La Oreja De Van Gogh · 236s · eligible；Muñeca De Trapo / La oreja de Van Gogh · 236s · eligible |  |
| LRCMux | candidate | Muñeca de Trapo / La Oreja de Van Gogh · 247s · eligible | identity_ambiguous |
| NetEase | empty | Muñeca de Trapo / La Oreja de Van Gogh · 243.461s · ambiguous_gap；Muñeca de Trapo / La Oreja de Van Gogh · 234.057s · ambiguous_gap；Muñeca de Trapo / La Oreja de Van Gogh · 234.521s · ambiguous_gap；MUÑECA DE TRAPO / Escuchador · 101.528s · duration_over_8s；Muñeca de Trapo (ACOUSTIC HOME sessions) / Los Acústicos/La Oreja de Van Gogh · 244.273s · version_mismatch |  |
| QQ | candidate | Muñeca de Trapo / La Oreja De Van Gogh · 235s · selected；Abrázame / La Oreja De Van Gogh · 236s · title_mismatch；Deseos de Cosas Imposibles / La Oreja De Van Gogh · 247s · title_mismatch；Diciembre / La Oreja De Van Gogh · 225s · title_mismatch；Dulce Locura / La Oreja De Van Gogh · 229s · title_mismatch | identity_ambiguous |

**itunes:1086493644 · IINA** · `identity_ambiguous`

输入 · 01. Tulus - Pamit.flac /  /  / 233.600s
清洗后 · Pamit / Tulus /  / 233.600s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Pamit / Tulus · 232s · eligible；Pamit / Tulus · 232.568s · eligible；Pamit / Tulus · 233s · eligible；Pamit (Live) / Tulus · 230s · version_mismatch | identity_ambiguous |
| LRCLIB | empty | Pamit / Tulus · 233s · eligible；Pamit / Tulus · 234s · eligible；Pamit / Song, Tulus · 232s · eligible；Pamit / Tulus · 230s · eligible；Pamit / Tulus · 227s · eligible |  |
| LRCMux | candidate | Pamit / Tulus · 233s · eligible | identity_ambiguous |
| NetEase | candidate | Pamit / Tulus · 232.516s · same_recording_duplicate；Pamit / Tulus · 233.6s · selected；A Hunting We Will Go / Mga Maliit Na Tunog - Awiting Pambata/Lullaby ni Lala - Musika ng mga Bata · 40.359s · title_mismatch；Do Your Ears Hang Low / Mga Maliit Na Tunog - Awiting Pambata/Lullaby ni Lala - Musika ng mga Bata · 63.756s · title_mismatch；Epen, Pamit dengan Tulus / ForeverSongs · 292.14s · title_mismatch | identity_ambiguous |
| QQ | empty | Penelope / Andrew McMahon in the Wilderness · 233.6s · title_mismatch |  |

### content_ambiguity

**itunes:723380341 · Kugou Music** · `content_ambiguity`

输入 · Von hier an blind / Wir sind Helden /  / 210.667s
清洗后 · Von hier an blind / Wir sind Helden /  / 210.667s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Von hier an blind / Wir Sind Helden · 210s · eligible；Von hier an blind / Wir Sind Helden · 211s · eligible；Von hier an blind / Wir Sind Helden · 212s · eligible；Bist du nicht müde / Wir Sind Helden · 233s · title_mismatch；Darf ich das behalten / Wir Sind Helden · 198s · title_mismatch | content_ambiguity |
| LRCLIB | empty | Von Hier an Blind / Wir sind Helden · 210s · eligible；Von hier an Blind / Wir Sind Helden · 211s · eligible；Von hier an blind / Wir Sind Helden · 211s · eligible；Von hier an blind / Wir sind Helden · 209s · eligible；Von hier an blind / Wir sind Helden · 211s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Von hier an blind / Wir Sind Helden · 210.666s · same_recording_duplicate；Von hier an blind / Wir Sind Helden · 211.093s · same_recording_duplicate；Von hier an blind / Wir Sind Helden · 211.52s · same_recording_duplicate；Von hier an blind / Wir Sind Helden · 212.373s · same_recording_duplicate；Nur ein Wort / Wir Sind Helden · 236.2s · title_mismatch | content_ambiguity |
| QQ | empty | Von hier an blind / Wir Sind Helden · 210s · selected；Alles / Wir Sind Helden · 258s · title_mismatch；Aurélie / Wir Sind Helden · 213s · title_mismatch；Denkmal / Wir Sind Helden · 196s · title_mismatch；Die Konkurrenz / Wir Sind Helden · 223s · title_mismatch |  |

**itunes:1619413565 · Soda Music** · `content_ambiguity`

输入 · Die schönsten Tage / SDP & Clueso / Die schönsten Tage - Single / 197.022s
清洗后 · Die schönsten Tage / SDP & Clueso / Die schönsten Tage - Single / 197.022s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Die schönsten Tage / SDP、clueso · 197s · eligible |  |
| LRCLIB | candidate | Die schönsten Tage / SDP & Clueso · 197s · selected | content_ambiguity |
| LRCMux | empty | Die schönsten Tage / SDP · 197s · artist_mismatch |  |
| NetEase | candidate | Die schönsten Tage / SDP/Clueso · 197.093s · selected | content_ambiguity |
| QQ | invalid_response | Die schönsten Tage / SDP/Clueso · 197s · selected；Die schönsten Tage / 33rpm/OCHMONEKS/Krmr/Alarmbaby · 205s · artist_mismatch；Die Schönsten Tage / KayMelodie · 222s · duration_over_8s；Die schönsten Tage / Adel Tawil · 186s · duration_over_8s；Die schönsten Tage / Fynn Kliemann · 45s · duration_over_8s |  |

**itunes:1780125579 · QQ Music** · `content_ambiguity`

输入 · GRAN VÍA / Quevedo & Aitana /  / 213.528s
清洗后 · GRAN VÍA / Quevedo & Aitana /  / 213.528s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | GRAN VÍA / Quevedo、Aitana · 213s · eligible；GRAN VÍA / Quevedo、Aitana · 213.578s · eligible；Gran Via / Norbiwyso · 216s · artist_mismatch；Gran Vía / Senor Cruz · 217s · artist_mismatch；GRAN VIA / Loco Brasileiro · 181s · duration_over_8s | content_ambiguity |
| LRCLIB | empty | GRAN VÍA / Quevedo & Aitana · 213.52s · eligible；GRAN VÍA / Quevedo & Aitana · 214s · eligible；GRAN VÍA / Quevedo • Aitana · 214s · ambiguous_gap；GRAN VÍA / Quevedo, Aitana · 214s · eligible；GRAN VÍA / Quevedo/Aitana · 214s · eligible |  |
| LRCMux | empty | GRAN VÍA / Quevedo · 213s · artist_mismatch |  |
| NetEase | candidate | GRAN VÍA / Quevedo/Aitana · 213.528s · selected | content_ambiguity |
| QQ | invalid_response | GRAN VÍA / Quevedo/Aitana · 213s · selected；GRAN VIA / SEYB · 105s · duration_over_8s；GRAN VIA (Explicit) / Loco Brasileiro · 181s · title_mismatch；Gran Via / Colsio/PracciBtz · 178s · duration_over_8s；Gran Via / Ivan Latyshev · 449s · duration_over_8s |  |

**itunes:380467542 · Kugou Music** · `content_ambiguity`

输入 · Bukan Dia Tapi Aku / Judika /  / 276.069s
清洗后 · Bukan Dia Tapi Aku / Judika /  / 276.069s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Bukan Dia Tapi Aku / judika · 274.546s · eligible；Bukan Dia Tapi Aku / judika · 276s · eligible；Bukan Dia Tapi Aku / judika · 276.192s · eligible；Bukan Dia Tapi Aku / judika · 274s · eligible；Aku Yang Tersakiti / judika · 239s · title_mismatch | content_ambiguity |
| LRCLIB | empty | Bukan Dia Tapi Aku / Judika · 274.259s · eligible；Bukan Dia Tapi Aku / Judika · 274.546s · eligible；Bukan Dia Tapi Aku / Judika · 275s · eligible；Bukan Dia Tapi Aku / Judika · 276s · eligible；Bukan Dia Tapi Aku / Judika · 277s · eligible |  |
| LRCMux | candidate | Bukan Dia Tapi Aku / Judika · 276s · eligible | content_ambiguity |
| NetEase | candidate | Bukan Dia Tapi Aku / Judika · 274.575s · same_recording_duplicate；Bukan Dia Tapi Aku / Judika · 276.192s · selected；Bukan Dia Tapi Aku / Abi Kemal · 181.92s · duration_over_8s；Bukan Dia Tapi Aku / HYBRID · 262.191s · duration_over_8s；Bukan Dia Tapi Aku / Is My Soul · 267.54s · duration_over_8s | content_ambiguity |
| QQ | empty |  |  |

**itunes:493982739 · NetEase Cloud Music** · `content_ambiguity`

输入 · Un Angelo Non È / Eros Ramazzotti / Eros Best Love Songs (Special Edition) / 279.000s
清洗后 · Un Angelo Non È / Eros Ramazzotti / Eros Best Love Songs (Special Edition) / 279.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Un angelo non é / Eros Ramazzotti · 278s · eligible；Un angelo non é (Remastered 2021) / Eros Ramazzotti · 278s · eligible；Casi Amor / Eros Ramazzotti · 304s · title_mismatch；Come nei film / Eros Ramazzotti、max pezzali · 182s · title_mismatch；Dos Voluntades / Eros Ramazzotti · 213s · title_mismatch |  |
| LRCLIB | candidate | Un Angelo Non E / Eros Ramazzotti · 279s · selected | content_ambiguity |
| LRCMux | candidate | Un angelo non é / Eros Ramazzotti · 278s · eligible | content_ambiguity |
| NetEase | candidate | Un Angelo Non E' / Eros Ramazzotti · 278.755s · selected | content_ambiguity |
| QQ | empty |  |  |

**itunes:42228948 · YouTube Music** · `content_ambiguity`

输入 · Laura Pausini - Ascolta il tuo cuore [4K] / Laura Pausini /  / 294.040s
清洗后 · Ascolta il tuo cuore / Laura Pausini /  / 294.040s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Ascolta Il Tuo Cuore / Laura Pausini · 279s · eligible；Ascolta il tuo cuore / Laura Pausini · 279s · eligible；Ascolta Il Tuo Cuore (Edit Version) / Laura Pausini · 240s · title_mismatch；Ascolta il tuo cuore (Live 2007) / Laura Pausini · 256s · version_mismatch；Ascolta il tuo cuore (Live) / Laura Pausini · 256s · version_mismatch | unverified_user_contribution |
| LRCLIB | empty | Ascolta Il Tuo Cuore / Laura Pausini · 272.828s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 279s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 279.228s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 279.614s · eligible；Ascolta Il Tuo Cuore / Laura Pausini · 280s · eligible |  |
| LRCMux | candidate | Ascolta il tuo cuore / Laura Pausini · 279s · eligible | content_ambiguity |
| NetEase | candidate | Ascolta il tuo cuore / Laura Pausini · 279.04s · same_recording_duplicate；Ascolta Il Tuo Cuore (Edit Version) / Laura Pausini · 240s · title_mismatch；Ascolta Il Tuo Cuore (Remix) / Laura Pausini · 299s · version_mismatch；Ascolta il tuo cuore (Live 2007) / Laura Pausini · 256.76s · version_mismatch；Ascolta il tuo cuore (Live) / Laura Pausini · 256.76s · version_mismatch | content_ambiguity |
| QQ | candidate | Ascolta il tuo cuore / Laura Pausini · 294.04s · selected；Ascolta il tuo cuore / Laura Pausini · 279s · selected | content_ambiguity |

**itunes:1587316679 · Apple Music** · `content_ambiguity`

输入 · 残酷シャングリラ (TV Size Version) / O★Z / 残酷シャングリラ/BLOODY KISS (TV Size Version) - Single / 98.839s
清洗后 · 残酷シャングリラ (TV Size Version) / O★Z / 残酷シャングリラ/BLOODY KISS (TV Size Version) - Single / 98.839s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 残酷シャングリラ (TV Size Version) / O★Z · 98s · eligible；残酷シャングリラ(TV Size Version) / O★Z · 98.873s · eligible；残酷シャングリラ / O★Z · 98s · title_mismatch | content_ambiguity |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 残酷シャングリラ (TV Size Version) / O★Z · 98.893s · selected | content_ambiguity |
| QQ | empty |  |  |

**itunes:919235153 · NetEase Cloud Music** · `content_ambiguity`

输入 · Rentak Laguku / Bunkface & Amy Search / Malam Ini Kita Punya / 231.602s
清洗后 · Rentak Laguku / Bunkface & Amy Search / Malam Ini Kita Punya / 231.602s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Rentak Laguku / bunkface、Amy Search · 231s · eligible；Rentak Laguku / bunkface、Amy Search · 231.627s · eligible；Rentak Laguku / Amy Search · 231.627s · artist_mismatch | content_ambiguity |
| LRCLIB | candidate | Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 230s · eligible；Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 231s · selected | content_ambiguity |
| LRCMux | empty |  |  |
| NetEase | empty | Rentak Laguku / Bunkface · 231.665s · artist_mismatch；Rentak Laguku / Bunkface · 234.553s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:1440291051 · IINA** · `content_ambiguity`

输入 · 01. Marco Mengoni - Hola (I Say) [feat. Tom Walker].flac /  /  / 227.240s
清洗后 · Hola (I Say) [feat. Tom Walker] / Marco Mengoni /  / 227.240s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Hola / Marco Mengoni、Tom Walker · 227s · eligible；Hola / Marco Mengoni、Tom Walker · 227.213s · eligible；Hola / Marco Mengoni、Tom Walker · 229s · eligible；Hola / Mýa、Libe · 243s · artist_mismatch；Canto d’amore / Angelina Mango、Marco Mengoni · 194s · title_mismatch | content_ambiguity |
| LRCLIB | empty | Hola (I Say) (feat. Tom Walker) / Marco Mengoni · 226s · eligible；Hola (I Say) (feat. Tom Walker) / Marco Mengoni · 227s · eligible；Hola (I Say) (feat. Tom Walker) / Marco Mengoni · 229s · eligible；Hola (I Say) [feat. Tom Walker] / Marco Mengoni · 227s · ambiguous_gap；Hola (I Say) (feat. Tom Walker) / Marco Mengoni feat. Tom Walker · 227s · eligible |  |
| LRCMux | candidate | Hola (I Say) (feat. Tom Walker) / Marco Mengoni · 227s · eligible | content_ambiguity |
| NetEase | empty | Hola / Marco Mengoni · 228.855s · ambiguous_gap；Hola (I Say) (feat. Tom Walker) / Marco Mengoni/Tom Walker · 227.466s · ambiguous_gap；Due Vite / Marco Mengoni · 225.953s · title_mismatch；Hola (I Say) / Marco Mengoni/Tom Walker · 227.23s · title_mismatch；Hola (I Say) / Marco Mengoni/Tom Walker · 229.088s · title_mismatch |  |
| QQ | candidate | Hola / Marco Mengoni · 229s · selected；Hola / Xinya An · 234s · artist_mismatch；HOLA / WJSN (宇宙少女) · 209s · artist_mismatch；20 Sigarette / Marco Mengoni · 262s · title_mismatch；Come neve / Giorgia/Marco Mengoni · 209s · title_mismatch | content_ambiguity |

**itunes:1541851056 · Kugou Music** · `content_ambiguity`

输入 · ハルカ / YOASOBI /  / 243.613s
清洗后 · ハルカ / YOASOBI /  / 243.613s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ハルカ / YOASOBI · 243s · eligible；ハルカ / YOASOBI · 243.644s · eligible；ハルカ (遥) / YOASOBI · 243.644s · eligible；ハルカ (遥) / YOASOBI、Ayase · 243.644s · eligible；Haruka / YOASOBI · 242s · title_mismatch |  |
| LRCLIB | empty | ハルカ / YOASOBI · 242.333s · eligible；ハルカ / YOASOBI · 243s · eligible；ハルカ / YOASOBI · 244s · eligible；ハルカ / YOASOBI · 245s · eligible；ハルカ / YOASOBI · 241s · eligible |  |
| LRCMux | candidate | ハルカ / YOASOBI · 243s · eligible | content_ambiguity |
| NetEase | candidate | ハルカ / YOASOBI · 243.613s · same_recording_duplicate；ハルカ（翻自 YOASOBI） / 弥生 · 243.047s · artist_mismatch；Haruka / YOASOBI · 242.001s · title_mismatch；KILLA / YOASOBI · 184.584s · title_mismatch；ハルカ (YOASOBI 5th ANNIVERSARY DOME LIVE 2024 “超現実”) / YOASOBI · 249.738s · version_mismatch | content_ambiguity |
| QQ | candidate | ハルカ / YOASOBI · 243.613s · selected；ハルカ (遥) / YOASOBI · 243s · selected | content_ambiguity |

### qualified_candidate_lost_to_duration_over

**itunes:280862234 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · La Oreja de Van Gogh - Rosas [4K] / La Oreja de Van Gogh /  / 251.507s
清洗后 · Rosas / La Oreja de Van Gogh /  / 251.507s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Rosas / La Oreja de Van Gogh · 235s · eligible；Rosas / La Oreja de Van Gogh · 236s · eligible；Rosas / La Oreja de Van Gogh · 237s · eligible；Rosas / La Oreja de Van Gogh · 261s · eligible；Rosas / La Oreja de Van Gogh · 261.982s · eligible | identity_ambiguous |
| LRCLIB | empty | Rosas / La Oreja De Van Gogh · 237s · eligible；Rosas / La Oreja de Van Gogh · 235s · eligible；Rosas / La Oreja de Van Gogh · 237s · eligible；Rosas / La Oreja de Van Gogh · 239s · eligible；Rosas / La Oreja de Van Gogh · 265s · eligible |  |
| LRCMux | candidate | Rosas / La Oreja de Van Gogh · 262s · eligible |  |
| NetEase | empty | Rosas / La Oreja de Van Gogh · 235.194s · ambiguous_gap；Rosas / La Oreja de Van Gogh · 236.982s · ambiguous_gap；Rosas / La Oreja de Van Gogh · 237.215s · ambiguous_gap；Rosas / La Oreja de Van Gogh · 262.013s · ambiguous_gap；Rosas / The Karaoke Channel · 233.883s · artist_mismatch |  |
| QQ | candidate | Rosas / La Oreja De Van Gogh · 251.507s · selected；Rosas / La Oreja De Van Gogh · 237s · selected | lower_rank |

最终选中 · LRCMux · Rosas / La Oreja de Van Gogh · 262s · duration_over

**itunes:1776609402 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · Feeling (Lyrics) / Elodie & Tiziano Ferro - Topic /  / 175.766s
清洗后 · Feeling / Elodie & Tiziano Ferro /  / 175.766s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Feeling / Elodie、Tiziano Ferro · 160s · eligible；Feeling / Elodie、Tiziano Ferro · 160.809s · eligible；Feeling / Tiziano Ferro、Elodie · 160.809s · eligible；Feeling / APRIL · 187s · artist_mismatch；Callyourname / Kakakk、帆仔Oink · 230s · title_mismatch |  |
| LRCLIB | candidate | Feeling / Elodie, Tiziano Ferro · 175s · selected；Feeling / ELODIE & Tiziano Ferro · 160s · eligible；Feeling / Elodie feat. Tiziano Ferro · 161s · eligible；Feeling / Elodie • Tiziano Ferro · 161s · ambiguous_shadow；Feeling / Elodie, Tiziano Ferro · 160s · eligible |  |
| LRCMux | candidate | Feeling / Elodie · 160s · eligible | lower_rank |
| NetEase | candidate | Feeling / Elodie/Tiziano Ferro · 160.766s · same_recording_duplicate；Feeling (Sunset Acoustic Session) / Elodie/Tiziano Ferro · 199.008s · version_mismatch | lower_rank |
| QQ | candidate | Feeling / Elodie/Tiziano Ferro · 175.766s · selected；Feeling / Elodie/Tiziano Ferro · 160s · selected | lower_rank |

最终选中 · LRCLIB · Feeling / Elodie, Tiziano Ferro · 175s · duration_over

**itunes:1507569862 · VLC** · `qualified_candidate_lost_to_duration_over`

输入 · 03 - Bila Aku Sudah Tiada.m4a / Hujan /  / 286.067s
清洗后 · Bila Aku Sudah Tiada / Hujan /  / 286.067s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Bila Aku Sudah Tiada (Live) / hujan · 275s · version_mismatch |  |
| LRCLIB | empty | Bila Aku Sudah Tiada / Hujan · 286s · eligible；Bila Aku Sudah Tiada / Hujan · 286.04s · eligible；Bila Aku Sudah Tiada / Hujan · 287s · eligible；Bila Aku Sudah Tiada / Hujan, Hujan, 2008 · 287s · eligible；Bila Aku Sudah Tiada / Hujan · 283s · eligible |  |
| LRCMux | candidate | Bila Aku Sudah Tiada / Hujan · 286s · eligible | resolver_metadata_unverified |
| NetEase | candidate | Bila Aku Sudah Tiada / Hujan · 296.8s · selected；Aduh / Ajai · 272.72s · title_mismatch；Bila Aku Sudah Tiada / StairToHeaven · 248.8s · duration_over_8s；Bila Aku Sudah Tiada (Live) / Hujan · 275.67s · version_mismatch；Bila Aku Sudah Tiada (Minus 1 Version) / The Helmis · 255s · title_mismatch |  |
| QQ | empty |  |  |

最终选中 · NetEase · Bila Aku Sudah Tiada / Hujan · 296.8s · duration_over

**itunes:469928581 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · 愛的就是你 (Official Audio) / 王力宏 / 火力全開 (新歌+精選) / 299.773s
清洗后 · 愛的就是你 / 王力宏 / 火力全開 (新歌+精選) / 299.773s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 爱的就是你 / 王力宏 · 295s · eligible；爱的就是你 / 王力宏 · 295.079s · eligible；爱的就是你 / 王力宏 · 285s · eligible；爱的就是你 / 王力宏 · 286s · eligible；爱的就是你 / 王力宏 · 289s · eligible | lower_rank |
| LRCLIB | empty | 愛的就是你 / 王力宏 · 295.04s · eligible；愛的就是你 / 王力宏 · 294s · eligible；愛的就是你 / 王力宏 · 283.955s · eligible；愛的就是你 / 王力宏 · 285s · eligible；愛的就是你 / 王力宏 · 285.813s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 爱的就是你 / 王力宏 · 295.102s · selected；爱的就是你 / 王力宏 · 289.386s · same_recording_duplicate；爱你等于爱自己 / 王力宏 · 233.987s · title_mismatch；爱的就是你 / Sasablue · 217.187s · duration_over_8s；爱的就是你 / 陆锦舟 · 200.313s · duration_over_8s |  |
| QQ | candidate | 爱的就是你 / 王力宏 · 299.773s · selected；爱的就是你 / 王力宏 · 289s · selected；王力宏 / 爱的就是你 · 299.773s · title_mismatch | video_duration_outlier |

最终选中 · NetEase · 爱的就是你 / 王力宏 · 295.102s · duration_over

**itunes:693461522 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · Eblouie par la nuit (Official Audio) / ZAZ / Zaz / 178.307s
清洗后 · Eblouie par la nuit / ZAZ / Zaz / 178.307s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Eblouie Par La Nuit / Zaz · 178s · eligible；Eblouie par la nuit / Zaz · 174s · eligible；Eblouie Par La Nuit / Zaz · 186s · eligible；éblouie par la nuit / Zaz · 173s · eligible；Eblouie Par La Nuit / Zaz · 160s · eligible |  |
| LRCLIB | empty | Eblouie par la nuit / Zaz · 175s · eligible；Éblouie Par La Nuit / Zaz · 175s · eligible；Éblouie par la nuit / Zaz · 174s · eligible；Éblouie par la nuit / Zaz · 173s · eligible；Eblouie Par La Nuit / ZAZ · 164s · eligible |  |
| LRCMux | candidate | Eblouie par la nuit / ZAZ · 174s · eligible |  |
| NetEase | candidate | Eblouie par la nuit / Zaz · 174.84s · selected；Eblouie Par La Nuit / Zaz · 186.96s · ambiguous_shadow；Eblouie par la nuit / Zaz · 163.375s · ambiguous_shadow；Éblouie par la nuit / Zaz · 160.92s · same_recording_duplicate；Eblouie par la nuit / Kids United · 146.906s · duration_over_8s | identity_ambiguous |
| QQ | candidate | Eblouie Par La Nuit / Zaz · 178.307s · selected；Eblouie Par La Nuit / Zaz · 160s · selected | lower_rank |

最终选中 · LRCMux · Eblouie par la nuit / ZAZ · 174s · duration_over

**itunes:1326744180 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · Yuna - Lautan (MV) /  /  / 287.379s
清洗后 · Lautan / Yuna /  / 287.379s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Lautan / Yuna · 281s · eligible；Lautan / Yuna · 281.051s · eligible；Lautan (伴奏) / YUNA · 273s · title_mismatch；Lautan (伴奏) / Yuna · 281s · title_mismatch |  |
| LRCLIB | empty | Lautan / Yuna · 281s · eligible；Lautan / Yuna · 272.378s · eligible；Lautan / Yuna · 272.426s · eligible |  |
| LRCMux | candidate | Lautan / Yuna · 272s · eligible | identity_ambiguous |
| NetEase | empty | Lautan / Yuna · 281.051s · selected；Crush / Yuna/Usher · 243.133s · title_mismatch；Dance Like Nobody's Watching / Yuna · 225.267s · title_mismatch；Fading Flower / Yuna · 196.571s · title_mismatch；Favourite Thing / Yuna · 219.8s · title_mismatch |  |
| QQ | invalid_response | Lautan / Yuna · 281s · selected；LAUTAN / Ariyona Febly · 287s · artist_mismatch；Lautan / Hanip Khairullah Btrk · 289s · artist_mismatch；Lautan / Hunting Soul Sky · 301s · artist_mismatch；Crush / Yuna/Usher · 243s · title_mismatch |  |

最终选中 · Kugou · Lautan / Yuna · 281.051s · duration_over

**itunes:1509200309 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · Chicago (Remastered 2014) (Official Audio) / Clueso / Weit weg (Remastered 2014) / 227.678s
清洗后 · Chicago (Remastered 2014) / Clueso / Weit weg (Remastered 2014) / 227.678s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Chicago (Remastered 2014) / clueso · 212s · eligible；Chicago (Remastered 2014) / clueso、STÜBAphilharmonie · 238s · eligible；#CHICAGO (Explicit) / Cashnfantasy · 57s · title_mismatch；CHiCAGo / ProblemChild · 213s · version_mismatch；Cell Block Tango / Queen Latifah · 442s · title_mismatch |  |
| LRCLIB | candidate | Chicago - Remastered 2014 / Clueso · 213s · selected | lower_rank |
| LRCMux | candidate | Chicago (Remastered 2014) / Clueso · 238s · eligible |  |
| NetEase | empty | Chicago (Remastered 2014) / Clueso · 212.741s · ambiguous_gap；Chicago (Remastered 2014) / Clueso/STÜBAphilharmonie · 238.628s · ambiguous_gap；Chicago / Clueso · 212.741s · version_mismatch；Chicago / Michael Jackson · 245s · version_mismatch；Chicago (Live / Remastered 2014) / Clueso · 241.65s · version_mismatch |  |
| QQ | empty | Chicago (Remastered 2014) / Clueso · 212s · ambiguous_gap；Chicago (Remastered 2014) / Clueso/STÜBAphilharmonie · 238s · ambiguous_gap；Cell Block Tango / Taye Diggs/Susan Misner/Deidre Goodwin/Denise Faye · 442s · title_mismatch；Chicago / Clueso · 212s · version_mismatch；Chicago / Michael Jackson · 245s · version_mismatch |  |

最终选中 · LRCMux · Chicago (Remastered 2014) / Clueso · 238s · duration_over

**itunes:646622799 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · Cinta Satukan Kita / Judika - Topic / Judika Mencari Cinta / 274.800s
清洗后 · Cinta Satukan Kita / Judika / Judika Mencari Cinta / 274.800s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Cinta Satukan Kita / judika · 259s · eligible；Cinta Satukan Kita / judika · 260s · eligible | uncorroborated_content_outlier |
| LRCLIB | candidate | Cinta Satukan Kita / Judika · 271s · selected；Cinta Satukan Kita / Judika · 257s · eligible；Cinta Satukan Kita / Judika · 259.8s · eligible；Cinta Satukan Kita / Judika · 259.839s · eligible；Cinta Satukan Kita / Judika · 260s · eligible |  |
| LRCMux | candidate | Cinta Satukan Kita / Judika · 261s · eligible | uncorroborated_content_outlier |
| NetEase | candidate | Cinta Satukan Kita / Judika · 259.854s · selected；Aku Tak Begitu / Judika · 264.8s · title_mismatch；Bagaimana Kalau Aku Tidak Baik Baik Saja / Judika · 231.823s · title_mismatch；Bukan Rayuan Gombal / Judika · 282.61s · title_mismatch；Cinta Karena Cinta / Judika · 231.585s · title_mismatch | content_ambiguity_lower_identity |
| QQ | empty |  |  |

最终选中 · LRCLIB · Cinta Satukan Kita / Judika · 271s · duration_over

**itunes:1182849730 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · BOOMBOOM / SEVENTEEN - Topic / Going Seventeen / 221.227s
清洗后 · BOOMBOOM / SEVENTEEN / Going Seventeen / 221.227s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | BOOM BOOM (붐붐)(By SEVENTEEN)(Instrumental Karaoke Version) / ZZang KARAOKE · 209s · version_mismatch；BOOM BOOM (붐붐)(By SEVENTEEN)(Melody Karaoke Version) / ZZang KARAOKE · 209s · title_mismatch；Intro+붐붐 (Live) / SEVENTEEN · 274s · title_mismatch；붐붐 / SEVENTEEN · 206s · title_mismatch |  |
| LRCLIB | candidate | BOOMBOOM / SEVENTEEN · 221s · selected |  |
| LRCMux | candidate | BOOMBOOM / SEVENTEEN · 206s · eligible | resolver_metadata_unverified |
| NetEase | empty | 9-TEEN / SEVENTEEN · 197.898s · title_mismatch；A-TEEN / SEVENTEEN · 196.323s · title_mismatch；Boom Boom Boom / ELzzSEVENTEEN · 169.644s · title_mismatch；Darl+ing (Holiday ver.) / SEVENTEEN · 184.476s · title_mismatch；Intro+붐붐 (Live) / SEVENTEEN · 274.176s · title_mismatch |  |
| QQ | empty | Boom Boom（只因有你） / Klinn · 221.227s · artist_mismatch；Boom Boom Bass / RIIZE · 221.227s · title_mismatch；Boom Boom Pow / Black Eyed Peas · 221.227s · title_mismatch；Boom, Boom, Boom, Boom!! / Vengaboys · 221.227s · title_mismatch |  |

最终选中 · LRCLIB · BOOMBOOM / SEVENTEEN · 221s · duration_over

**itunes:1021202973 · YouTube Music** · `qualified_candidate_lost_to_duration_over`

输入 · 謝安琪 - 愁人節 (Official Video) / 謝安琪 /  / 291.787s
清洗后 · 愁人節 / 謝安琪 /  / 291.787s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 愁人节 / 谢安琪 · 272s · eligible；愁人节 / 谢安琪 · 274s · eligible；愁人节 / 谢安琪 · 276s · eligible；愁人节 / 谢安琪 · 283s · eligible；愁人节 / 谢安琪 · 283.246s · eligible | unverified_user_contribution |
| LRCLIB | candidate | 愁人節 / 謝安琪 · 289.515s · selected；愁人節 / 謝安琪 · 272s · eligible；愁人節 / 謝安琪 · 273s · eligible；愁人節 / 謝安琪 · 276.924s · eligible；愁人節 / 謝安琪 · 333s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 愁人节 / 谢安琪 · 276.786s · selected；人妻的伪术 / 谢安琪 · 277.758s · title_mismatch；喜帖街 / 谢安琪 · 211.493s · title_mismatch；囍帖街 / 谢安琪 · 212.031s · title_mismatch；山林道 / 谢安琪 · 243.684s · title_mismatch | lower_rank |
| QQ | candidate | 愁人节 / 谢安琪 · 291.787s · selected；愁人节 / 谢安琪 · 272s · selected | lower_rank |

最终选中 · LRCLIB · 愁人節 / 謝安琪 · 289.515102s · duration_over

### timeline_conflict

**itunes:1445739761 · Soda Music** · `timeline_conflict`

输入 · Stadtrandlichter / Clueso / Stadtrandlichter / 212.444s
清洗后 · Stadtrandlichter / Clueso / Stadtrandlichter / 212.444s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ballon / clueso · 171s · title_mismatch；Die schönsten Tage / SDP、clueso、JazzDP、The Capital Dance Orchestra · 256s · title_mismatch；Dieses Leben / clueso · 192s · title_mismatch；Freier Fall / clueso · 155s · title_mismatch；Gib mir was Echtes / clueso · 244s · title_mismatch |  |
| LRCLIB | candidate | Stadtrandlichter / Clueso · 211s · selected；Stadtrandlichter / Clueso · 212s · eligible | timeline_conflict |
| LRCMux | empty | Stadtrandlichter (Live bei TV Noir) / Clueso · 209s · version_mismatch |  |
| NetEase | candidate | Stadtrandlichter / Clueso · 212s · selected | timeline_conflict |
| QQ | empty |  |  |

**itunes:307684717 · Soda Music** · `timeline_conflict`

输入 · Mudah Saja / Sheila On 7 / Menentukan Arah / 213.827s
清洗后 · Mudah Saja / Sheila On 7 / Menentukan Arah / 213.827s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Mudah Saja / sheila on 7 · 213s · eligible；Mudah Saja / sheila on 7 · 214s · eligible | timeline_conflict |
| LRCLIB | candidate | Mudah Saja / Sheila On 7 · 214s · selected | timeline_conflict |
| LRCMux | empty | Mudah Saja / Sheila On 7 · 197s · duration_over_8s |  |
| NetEase | candidate | Mudah Saja / Sheila On 7 · 213.879s · selected | timeline_conflict |
| QQ | empty |  |  |

**itunes:284022066 · VLC** · `timeline_conflict`

输入 · 03 - Gocce di memoria.m4a / Giorgia /  / 254.800s
清洗后 · Gocce di memoria / Giorgia /  / 254.800s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Gocce di memoria / giorgia · 253s · eligible；Gocce di memoria / giorgia · 253.648s · eligible；Gocce di memoria / giorgia · 254s · eligible；Gocce di memoria / giorgia · 254.5s · eligible；Gocce di memoria / giorgia · 250s · eligible | unresolved_timeline_conflict |
| LRCLIB | empty | Gocce Di Memoria / Giorgia · 255s · eligible；Gocce di memoria / Giorgia · 254.641s · eligible；Gocce di memoria / Giorgia · 255s · eligible；Gocce Di Memoria / Giorgia · 250s · eligible；Gocce di memoria / Giorgia · 250s · eligible |  |
| LRCMux | candidate | Gocce di memoria / Giorgia · 246s · eligible | timeline_conflict |
| NetEase | empty | Gocce di memoria / Giorgia · 253.613s · ambiguous_gap；Gocce di memoria / Giorgia · 250.102s · ambiguous_gap；Gocce di memoria / Giorgia · 248.306s · ambiguous_gap；Gocce di memoria / Giorgia · 242s · ambiguous_gap；Gocce di memoria / Ester/Guerra/Giorgia · 245.133s · ambiguous_gap |  |
| QQ | candidate | Gocce di memoria / Giorgia · 253s · selected；Gocce di memoria / Giorgia · 254.8s · selected | timeline_conflict |

**itunes:1750576834 · Soda Music** · `timeline_conflict`

输入 · Supernatural / NewJeans / Supernatural - Single / 191.000s
清洗后 · Supernatural / NewJeans / Supernatural - Single / 191.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Supernatural / NewJeans · 190.145s · eligible；Supernatural / NewJeans · 191s · eligible；Supernatural / NewJeans · 191.125s · eligible | unresolved_timeline_conflict |
| LRCLIB | candidate | Supernatural / NewJeans · 191s · selected | timeline_conflict |
| LRCMux | candidate | Supernatural / NewJeans · 191s · eligible | unresolved_timeline_conflict |
| NetEase | candidate | SuperNatural / NewJeans/DanielleMarsh · 191.005s · selected | timeline_conflict |
| QQ | candidate | Supernatural / NewJeans · 191s · selected | unresolved_timeline_conflict |

**itunes:880328219 · Soda Music** · `timeline_conflict`

输入 · Rama Rama / Ella / Rama Rama / 293.960s
清洗后 · Rama Rama / Ella / Rama Rama / 293.960s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Rama Rama / Ella · 294s · eligible；Rama Rama / Ella · 294.008s · eligible；Rama Rama / Ella · 294.608s · eligible | timeline_conflict |
| LRCLIB | candidate | Rama Rama / Ella · 294s · selected | timeline_conflict |
| LRCMux | empty |  |  |
| NetEase | candidate | Rama Rama / Ella · 294.011s · selected | timeline_conflict |
| QQ | empty |  |  |

**itunes:1598661271 · foobar2000** · `timeline_conflict`

输入 · BTS - Anpanman.mp3 /  /  / 232.966s
清洗后 · Anpanman / BTS /  / 232.966s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Anpanman / BTS (防弹少年团) · 231s · eligible；Anpanman / BTS (防弹少年团) · 232s · eligible；Anpanman / BTS(防弹少年团) · 233.012s · artist_mismatch；Anpanman / BTS · 30s · duration_over_8s；Anpanman (Live at 2018 MAMA FANS' CHOICE in JAPAN) / BTS (防弹少年团) · 486s · version_mismatch |  |
| LRCLIB | empty | ANPANMAN / BTS · 232.973s · eligible；Anpanman / BTS · 232s · eligible；Anpanman / BTS · 232.96s · eligible；Anpanman / BTS · 233s · eligible；Anpanman / BTS · 233.012s · eligible |  |
| LRCMux | candidate | Anpanman / BTS · 232s · eligible | timeline_conflict |
| NetEase | empty | Anpanman (Originally Perfomed By BTS) (Instrumental Karaoke Version) / ZZang KARAOKE · 235.572s · version_mismatch；Anpanman (Originally Perfomed By BTS) (Melody Karaoke Version) / ZZang KARAOKE · 235.572s · title_mismatch；Boy With Luv (Japanese Version) / BTS (防弹少年团) · 230.4s · title_mismatch；Butterfly (Japanese Ver.) / BTS (防弹少年团) · 241.866s · title_mismatch；Dua / Bts · 208.288s · title_mismatch |  |
| QQ | candidate | Anpanman / BTS · 232s · selected；Anpanman / BTS · 232.966s · selected | timeline_conflict |

**itunes:1464498067 · Kugou Music** · `timeline_conflict`

输入 · 大日子 / 陳慧琳 /  / 261.813s
清洗后 · 大日子 / 陳慧琳 /  / 261.813s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 大日子 / 陈慧琳 · 261s · eligible；大日子 / 陈慧琳 · 261.851s · eligible；大日子 / 陈慧琳 · 257s · eligible；大日子 / 陈慧琳 · 264s · eligible；Slow It Down / 陈慧琳 · 207s · title_mismatch | timeline_conflict |
| LRCLIB | empty | 大日子 / 陳慧琳 · 262s · eligible；大日子 / 陳慧琳 · 257s · eligible；大日子 / 陳慧琳 · 264s · eligible；大日子 / 陳慧琳 · 264.96s · eligible；大日子 / 陳慧琳 · 265s · eligible |  |
| LRCMux | candidate | 大日子 / 陳慧琳 · 264s · eligible | timeline_conflict |
| NetEase | empty | 大日子 / 陈慧琳 · 257.066s · ambiguous_gap；大日子 / 陈慧琳 · 258.577s · ambiguous_gap；大日子 / 陈慧琳 · 264.24s · ambiguous_gap；大日子 / 陈慧琳 · 233.786s · duration_over_8s；大日子 (Live / Encore Version) / 陈慧琳 · 237.32s · version_mismatch |  |
| QQ | candidate | 大日子 / 陈慧琳 · 261.813s · selected；大日子 / 陈慧琳 · 257s · selected | timeline_conflict |

**itunes:1442911697 · VLC** · `timeline_conflict`

输入 · 03 - 花花宇宙.m4a / 陳慧琳 /  / 232.320s
清洗后 · 花花宇宙 / 陳慧琳 /  / 232.320s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 花花宇宙 / 陈慧琳 · 231s · eligible；花花宇宙 / 陈慧琳 · 232s · eligible；花花宇宙 / 陈慧琳 · 232.359s · eligible；花花宇宙 / 陈慧琳 · 233s · eligible；花花宇宙 / 陈慧琳 · 234s · eligible | timeline_conflict |
| LRCLIB | empty | 花花宇宙 / 陳慧琳 · 230.948s · eligible；花花宇宙 / 陳慧琳 · 232s · eligible；花花宇宙 / 陳慧琳 · 233s · eligible；花花宇宙 / 陳慧琳 · 233.038s · eligible；花花宇宙 / 陳慧琳 · 228s · eligible |  |
| LRCMux | candidate | 花花宇宙 / 陳慧琳 · 234s · eligible | timeline_conflict |
| NetEase | empty | 花花宇宙 / 陈慧琳 · 232.32s · ambiguous_gap；花花宇宙 / 陈慧琳 · 233.058s · ambiguous_gap；花花宇宙 / 陈慧琳 · 228.44s · ambiguous_gap；花花宇宙 / 陈慧琳 · 235.026s · ambiguous_gap；花花宇宙 / 陈慧琳 · 215.16s · ambiguous_gap |  |
| QQ | candidate | 花花宇宙 / 陈慧琳 · 232s · selected；花花宇宙 / 陈慧琳 · 232.32s · ambiguous_gap；花花宇宙 / 陈慧琳/陈小春 · 232.32s · ambiguous_gap；不如跳舞 / 陈慧琳 · 192s · title_mismatch；不得了 / 陈慧琳 · 233s · title_mismatch | timeline_conflict |

**itunes:756564656 · Soda Music** · `timeline_conflict`

输入 · 阿門 / 容祖兒 / Hopelessly Romantic Collection / 228.867s
清洗后 · 阿門 / 容祖兒 / Hopelessly Romantic Collection / 228.867s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 阿门 / 容祖儿 · 228s · eligible；阿门 / 容祖儿 · 228.911s · eligible | timeline_conflict |
| LRCLIB | candidate | 阿門 / 容祖兒 · 228.866s · selected | timeline_conflict |
| LRCMux | empty |  |  |
| NetEase | empty | 阿门 / 容祖儿 · 227.253s · ambiguous_gap；阿门 / 容祖儿 · 227.373s · ambiguous_gap；阿门 / 容祖儿 · 227.56s · ambiguous_gap；阿门 / 容祖儿 · 228.414s · ambiguous_gap；阿门 / 容祖儿 · 230.666s · ambiguous_gap |  |
| QQ | empty | 阿门 / 容祖儿 · 228.867s · ambiguous_gap；阿门 / 容祖儿/谢霆锋 · 228.867s · ambiguous_gap；阿门 / Tank吕建忠 · 228.867s · artist_mismatch；阿门阿前一棵葡萄树 / 克里/南乔 · 228.867s · title_mismatch |  |

**itunes:1396826754 · Apple Music** · `timeline_conflict`

输入 · Born to Be Yours / Kygo & Imagine Dragons / Born to Be Yours - Single / 193.321s
清洗后 · Born to Be Yours / Kygo & Imagine Dragons / Born to Be Yours - Single / 193.321s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Born To Be Yours / Kygo、Imagine Dragons · 193s · eligible；Born To Be Yours / Kygo、Imagine Dragons · 193.442s · eligible；Born To Be Yours / Kygo、Imagine Dragons · 193.75s · eligible | timeline_conflict |
| LRCLIB | candidate | Born To Be Yours / Kygo, Imagine Dragons · 193s · selected；Born To Be Yours / Kygo/Imagine Dragons · 193s · eligible | timeline_conflict |
| LRCMux | empty | Born To Be Yours / Kygo · 190s · artist_mismatch |  |
| NetEase | candidate | Born to Be Yours / Kygo/Imagine Dragons · 193.32s · selected | timeline_conflict |
| QQ | candidate | Born To Be Yours / Kygo/Imagine Dragons · 193s · selected；Born To Be Yours / Kygo/Imagine Dragons · 193.321s · selected | timeline_conflict |

## 未定根因的补充样本

### passed_matcher_no_timeline

**itunes:1457085979 · QQ Music** · `no_candidates`

输入 · Con Altura (feat. El Guincho) / ROSALÍA & J Balvin /  / 161.627s
清洗后 · Con Altura (feat. El Guincho) / ROSALÍA & J Balvin /  / 161.627s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Con Altura / Mauriz Sombra · 163s · artist_mismatch；Con Altura / ROSALÍA、J Balvin、El Guincho · 161s · artist_mismatch；Con Altura / ROSALÍA、J. Balvin、El Guincho · 162s · artist_mismatch；Con altura / The Fruit Tingles · 161s · artist_mismatch；Con altura / Gasel Cenepa · 156s · artist_mismatch |  |
| LRCLIB | empty | Con Altura (feat. El Guincho) / J Balvin, ROSALÍA · 160s · eligible；Con Altura (feat. El Guincho) / ROSALÍA & J Balvin · 162s · eligible；Con Altura (feat. El Guincho) / ROSALÍA • J Balvin · 162s · eligible；Con Altura (feat. El Guincho) / ROSALÍA, J Balvin · 162s · eligible；Con Altura (feat. El Guincho) / ROSALÍA, J Balvin · 163s · eligible |  |
| LRCMux | empty | Con Altura (feat. El Guincho) / ROSALÍA · 162s · artist_mismatch |  |
| NetEase | empty | Con Altura / ROSALÍA/J. Balvin/El Guincho · 158.731s · artist_mismatch；Con Altura (Instrumental Tribute Version Originally Performed By Rosalia and J Balvin) / 1 GBIP · 154.357s · version_mismatch；Con Altura (Made Popular By Rosalia, J. Balvin & El Guincho) [Karaoke Version] / Party Tyme Karaoke · 160.005s · title_mismatch；Con Altura (Originally Performed by Rosalía, J Balvin & El Guincho) [Instrumental Versions] / Backing Business · 161.181s · version_mismatch；Con altura (8-Bit Rosalía, J Balvin & El Guincho Emulation) / 8-Bit Arcade · 158.166s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:6766440193 · Kugou Music** · `no_candidates`

输入 · des fleurs / Tove Lo & Stromae /  / 172.545s
清洗后 · des fleurs / Tove Lo & Stromae /  / 172.545s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Café des Fleurs (feat. LUXIFIED) / Producer Mr. Jo、LUXIFIED · 231s · title_mismatch；Des Fleurs / Scarlett Ferrari、LEANDRO DOS SANTOS · 200s · duration_over_8s；Des Fleurs dans l'orage / ELIAS SILLON、Alma Rive · 85s · title_mismatch；Des fleurs (Explicit) / ALPHAaND0ME6A · 154s · title_mismatch；Des fleurs pour Salinger / Indochine · 368s · title_mismatch |  |
| LRCLIB | empty | des fleurs / tove lo & stromae · 173s · eligible；Des Fleurs / Tove Lo, Stromae · 176s · eligible；des fleurs / Tove Lo & Stromae · 176s · eligible；des fleurs x stromae / Tove Lo e Stromae · 173s · title_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | I’m your girl right? / Tove Lo · 169.059s · title_mismatch；des fleurs x stromae / Tove Lo/Stromae · 172.544s · title_mismatch |  |
| QQ | empty | DES FLEURS (Explicit) / Oordaya · 197s · title_mismatch；Des Fleurs / 9ICK/Hippo Dreams/mariussax · 138s · duration_over_8s；Des Fleurs / Ak Benjamin · 203s · duration_over_8s；Des Fleurs / Renaissance Park · 153s · duration_over_8s；Des Fleurs / Scarlett Ferrari/LEANDRO DOS SANTOS · 200s · duration_over_8s |  |

**itunes:267555332 · IINA** · `no_candidates`

输入 · 01. Ligabue - Ho Messo Via.flac /  /  / 284.173s
清洗后 · Ho Messo Via / Ligabue /  / 284.173s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Ho messo via / ligabue · 286s · eligible；Ho messo via (2020 Remaster) / ligabue · 286s · eligible；Ho Messo Via / Luciano Ligabue · 284s · artist_mismatch；Ho messo via / Studio Sound Group · 286s · artist_mismatch；Ho messo via / Studio Sound Group · 282s · artist_mismatch |  |
| LRCLIB | empty | Ho Messo Via / Ligabue · 286s · eligible；Ho messo via / Ligabue · 286s · eligible；Ho messo via / Ligabue · 290.386s · eligible；Ho messo via / Ligabue · 290.388s · eligible；Ho messo via / Ligabue · 270s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Ho messo via / Ligabue · 286.146s · ambiguous_gap；Ho messo via (2020 Remaster) / Ligabue · 286.146s · ambiguous_gap；Ho messo via / Mikele Soave/Luciano Ligabue · 288.888s · artist_mismatch；Ho messo via (Live) / Ligabue · 290.429s · version_mismatch；Ho messo via (Live) [Remastered] / Ligabue · 308.146s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:1032482006 · Soda Music** · `no_candidates`

输入 · 挾持 / RubberBand /  / 269.156s
清洗后 · 挾持 / RubberBand /  / 269.156s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 挟持 / 甜久 · 269s · artist_mismatch；388 / 杏花散人、喜马拉雅 · 470s · title_mismatch；Amsterdam / Rubberband$ · 249s · title_mismatch；And You Said / RubberBand · 259s · title_mismatch；Bridges / Rubberband$ · 299s · title_mismatch |  |
| LRCLIB | empty | 挾持 / RubberBand · 269.217s · eligible；挾持 / RubberBand · 272s · eligible；挾持 / RubberBand · 285s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | empty | Rubberband / Big Fun · 244.293s · title_mismatch；Rubberband / Mark Mendy/Sistek · 146s · title_mismatch；Rubberband / Miles Davis · 372.312s · title_mismatch；Rubberband / Ninxz · 416s · title_mismatch；Rubberband / yeyts. · 111.49s · title_mismatch |  |
| QQ | empty | 挟持 / 热络 · 269.156s · artist_mismatch；挟持 / 韩红 · 269.156s · artist_mismatch |  |

**itunes:1520419860 · NetEase Cloud Music** · `no_candidates`

输入 · Schunder-Song / Die Ärzte / Planet Punk / 186.773s
清洗后 · Schunder-Song / Die Ärzte / Planet Punk / 186.773s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Schunder-Song / Die Arzte · 186s · eligible |  |
| LRCLIB | empty | Schunder Song (live) / die Ärzte · 161s · version_mismatch；Schunder-Song  (Live) / die ärzte · 160s · version_mismatch；Schunder-Song  (Live) / die ärzte · 160.826s · version_mismatch；Schunder-Song  (Live) / die ärzte · 195.44s · version_mismatch；Schunder-Song (Live) / Die Ärzte · 161s · version_mismatch |  |
| LRCMux | empty |  |  |
| NetEase | empty | Schunder-Song / Die Ärzte · 186.773s · selected |  |
| QQ | empty |  |  |

**itunes:1020603821 · IINA** · `no_candidates`

输入 · 01. Herbert Grönemeyer - Halt mich.flac /  /  / 207.480s
清洗后 · Halt mich / Herbert Grönemeyer /  / 207.480s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Halt Mich / Herbert Grönemeyer · 209s · eligible；Halt mich / Herbert Grönemeyer · 207s · eligible；Halt Mich / Herbert Grönemeyer · 210s · eligible；Halt mich (Remastered 2016) / Herbert Grönemeyer · 205s · eligible；Halt mich (Unplugged / Remastered 2016) / Herbert Grönemeyer · 210s · eligible |  |
| LRCLIB | empty | Halt Mich / Herbert Grönemeyer · 206s · eligible；Halt Mich / Herbert Grönemeyer · 207s · eligible；Halt Mich / Herbert Grönemeyer · 208s · eligible；Halt mich / Herbert Grönemeyer · 206s · eligible；Halt mich / Herbert Grönemeyer · 207s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Halt Mich / Herbert Grönemeyer · 209.304s · ambiguous_gap；Halt mich / Herbert Grönemeyer · 207.539s · ambiguous_gap；Halt Mich / Herbert Grönemeyer · 205s · ambiguous_gap；Halt Mich / Herbert Grönemeyer · 237.261s · duration_over_8s；Halt mich (From The Voice Of Germany) / Herbert Grönemeyer/Brandon Stone · 207.447s · title_mismatch |  |
| QQ | empty | Halt Mich / Herbert Gronemeyer · 210s · selected；Halt mich (Remastered 2016) / Herbert Gronemeyer · 205s · ambiguous_gap；Halt mich (Unplugged / Remastered 2016) / Herbert Gronemeyer · 210s · ambiguous_gap；Halt Mich / Unheilig · 207.48s · artist_mismatch；Halt mich / Beatrice Egli · 207s · artist_mismatch |  |

**itunes:1779704235 · Spotify** · `no_candidates`

输入 · Indahnya Cinta / Nidji / Liberty Victory / 231.120s
清洗后 · Indahnya Cinta / Nidji / Liberty Victory / 231.120s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Indahnya Cinta / Nidji · 231s · eligible |  |
| LRCLIB | empty | Indahnya Cinta / Nidji · 231s · eligible；Indahnya Cinta / Nidji · 233.926s · eligible；Indahnya Cinta / Nidji - lagubebass.blogspot.com · 233s · artist_mismatch；Indahnya Cinta / Nidji - lagubebass.blogspot.com · 234s · artist_mismatch；Indahnya Cinta / Nidji · 244.947s · duration_over_8s |  |
| LRCMux | empty |  |  |
| NetEase | empty | Indahnya Cinta / Nidji · 231.084s · selected |  |
| QQ | empty |  |  |

**itunes:1691646722 · Apple Music** · `no_candidates`

输入 · 如願 / 周深 / 如願 - Single / 301.441s
清洗后 · 如願 / 周深 / 如願 - Single / 301.441s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 云裳羽衣曲 / 周深 · 296s · title_mismatch；周深《如愿 (Live)》 / 海山来了 · 259s · title_mismatch；大梦归 / 周深 · 229s · title_mismatch；大鱼 / 周深 · 313s · title_mismatch；如愿 / 周深 · 265s · duration_over_8s |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 大鱼 (唱片版) / 周深 · 317.597s · title_mismatch；如愿 / 王梓琪 · 264.369s · duration_over_8s；如愿 / 王菲 · 265.383s · duration_over_8s；如愿 / 白浅熙想嫁给周深. · 265.36s · duration_over_8s；如愿 / 肖战 · 256.3s · duration_over_8s |  |
| QQ | empty | 如愿 / 周深 · 301.441s · selected；如愿 / 孙楠 · 301.441s · artist_mismatch；如愿 / 杨丞琳/胡宇桐/李润祺 · 301.441s · artist_mismatch；如愿 / 王菲 · 301.441s · artist_mismatch；《如愿》周深：见与不见都一生 与你相拥，而我将 爱你所爱的人间 / 宝藏挖掘机 · 301.441s · title_mismatch |  |

**itunes:6769726586 · Apple Music** · `no_candidates`

输入 · パッパパラダイス (feat. 甲本ヒロト) / 宇多田ヒカル / パッパパラダイス - Single / 230.901s
清洗后 · パッパパラダイス (feat. 甲本ヒロト) / 宇多田ヒカル / パッパパラダイス - Single / 230.901s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | パッパパラダイス / 宇多田ヒカル · 230s · eligible；パッパパラダイス / 宇多田ヒカル、甲本ヒロト · 230s · eligible |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | パッパパラダイス / 宇多田ヒカル · 230.9s · ambiguous_gap；パッパパラダイス / 宇多田ヒカル/甲本ヒロト · 230.9s · ambiguous_gap |  |
| QQ | empty |  |  |

**itunes:83134362 · Apple Music** · `no_candidates`

输入 · One Minute Man (featuring Ludacris) (Amended LP Version) / Missy Elliott / Miss E...So Addictive / 274.648s
清洗后 · One Minute Man (featuring Ludacris) (Amended LP Version) / Missy Elliott / Miss E...So Addictive / 274.648s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | One Minute Man (Amended LP Version) / Ludacris、Missy Elliott · 276s · eligible；Missy Elliot Featuring Ludacris - One Minute Man / Various Artists · 275.435s · title_mismatch；One Minute Man / Missy Elliott、Ludacris · 276s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Get Ur Freak On / Missy Elliott · 236.982s · title_mismatch；Let It Bump / Missy Elliott · 169.866s · title_mismatch；Lose Control (feat. Ciara & Fat Man Scoop) / Missy Elliott/Ciara/Fatman Scoop · 212.586s · title_mismatch；One Minute Man (feat. Jay-Z) [Remix] / Missy Elliott/JAŸ-Z · 275.466s · title_mismatch；One Minute Man (feat. Jay-Z) [Remix] / Missy Elliott/JAŸ-Z · 276.706s · title_mismatch |  |
| QQ | empty |  |  |

### search_candidates_no_pass

**itunes:80812801 · foobar2000** · `no_candidates`

输入 · Coko, Faith Evans, Gerald Levert, LSG & Missy Elliott - All the Times (Featuring Faith Evans, Coko & Missy Elliott).mp3 /  /  / 294.480s
清洗后 · All the Times (Featuring Faith Evans, Coko & Missy Elliott) / Coko, Faith Evans, Gerald Levert, LSG & Missy Elliott /  / 294.480s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ALL THE TIME / John Summit、The Chainsmokers、Ilsey · 180s · title_mismatch；ALL THE TIME / LUGIALAZERR · 160s · title_mismatch；ALL THE TIME / femtanyl · 157s · title_mismatch；All The Time / 180 BPM · 180s · title_mismatch；All The Time / Aden · 155s · title_mismatch |  |
| LRCLIB | empty | All the Times (Featuring Faith Evans, Coko & Missy Elliott) / Coko, Faith Evans, Gerald Levert, LSG & Missy Elliott · 搜索候选 |  |
| LRCMux | empty | All the Times (feat. Faith Evans, Coko & Missy Elliott) (Remastered Version) / LSG · 294s · artist_mismatch |  |
| NetEase | empty | All the Times (feat. Faith Evans, Coko & Missy Elliott) [Remastered Version] / LSG/Coko/Faith Evans/Missy Elliott · 294.48s · artist_mismatch；All the Times (feat. Faith Evans, Coko & Missy Elliott) / LSG · 291.706s · artist_mismatch；All the Times (feat. Faith Evans, Coko & Missy Elliott) / LSG/Coko/Faith Evans/Missy Elliott · 291.706s · artist_mismatch；All the Times Cold Filled My Mind / Scarecrow · 174.053s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1462837492 · QQ Music** · `no_candidates`

输入 · A Whole New World (From "Aladdin") / gamaliél & Isyana Sarasvati /  / 159.677s
清洗后 · A Whole New World (From "Aladdin") / gamaliél & Isyana Sarasvati /  / 159.677s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | A Whole New World / Andrew Lane、Orlando Pops Orchestra · 365s · title_mismatch；A Whole New World / Bunny Ben · 83s · title_mismatch；A Whole New World / Francesco Digilio · 167s · title_mismatch；A Whole New World / Harmony River · 184s · title_mismatch；A Whole New World / Job Covers · 239s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | A Brand New World God Only Knows / Lia/ELISA · 195.6s · title_mismatch；A Whole New World / Disney · 246s · title_mismatch；A Whole New World / Lea Salonga/Brad Kane · 160.8s · title_mismatch；A Whole New World / Mena Massoud/Naomi Scott · 175.593s · title_mismatch；A Whole New World / Peabo Bryson/Regina Belle · 250.4s · title_mismatch |  |
| QQ | empty | A Whole New World [From Aladdin] / Disney · 159.677s · artist_mismatch |  |

**itunes:879281078 · VLC** · `no_candidates`

输入 · 03 - Meaning of You (feat. 김창완).m4a / IU /  / 195.569s
清洗后 · Meaning of You / IU, 김창완 /  / 195.569s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Blueming / IU · 217s · title_mismatch；Celebrity / IU · 195s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；Love wins all / IU · 271s · title_mismatch；blueming (DJ覆盖色的美版) / IU · 224s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Blueming / IU · 217.053s · title_mismatch；Celebrity / IU · 195.546s · title_mismatch；Dear my crazy soulmate / IU · 156s · title_mismatch；Love wins all / IU · 271.08s · title_mismatch；meaning of you iu / Gentle Groove · 117.264s · title_mismatch |  |
| QQ | empty | Meaning of You / Sanullim · 195.569s · artist_mismatch；Meaning of You / Yang Soo Kyung · 195.569s · artist_mismatch；Meaning of You / Shin Giwon Piano · 201s · artist_mismatch；Meaning Of You / 양말/손찬수 · 178s · artist_mismatch；Meaning of You / JINY WISH · 177s · artist_mismatch |  |

**itunes:1830150627 · YouTube Music** · `no_candidates`

输入 · Salahkah / Rossa & Hafiz Suip - Topic / Love, Life & Music / 275.827s
清洗后 · Salahkah / Rossa & Hafiz Suip / Love, Life & Music / 275.827s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | Salahkah / Rossa/Hafiz · 258.509s · artist_mismatch |  |
| QQ | empty |  |  |

**itunes:892739686 · QQ Music** · `no_candidates`

输入 · 成長說明書 / RubberBand /  / 267.410s
清洗后 · 成長說明書 / RubberBand /  / 267.410s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 15.为什么不要给宝宝穿拉链裤 / 中华书局经典之声 · 44s · title_mismatch；23.家长为什么和宝宝一起动手做玩具 / 中华书局经典之声 · 72s · title_mismatch；Amsterdam / Rubberband$ · 249s · title_mismatch；And You Said / RubberBand · 259s · title_mismatch；Bridges / Rubberband$ · 299s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 伴你成长 / 白挺 · 189.6s · title_mismatch；成长之名 (DJR7版) / 王富贵/R7 · 221.653s · title_mismatch；成长是一条不断震荡上升的曲线 / 南风 Linye · 138.717s · title_mismatch；成长的岁月 / Mr.启航 · 157.605s · title_mismatch；成长的岁月 (破碎版) / Mr.启航 · 192.049s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:220159537 · Kugou Music** · `no_candidates`

输入 · Higher Ground (feat. Dorinda Clark-Cole, Kim Burrell, Mary Mary, Missy Elliott & Yolanda Adams) / Karen Clark-Sheard featuring Missy Elliott, Yolanda Adams, Kim Burrell, Dorinda Clark Cole & Mary Mary /  / 301.000s
清洗后 · Higher Ground (feat. Dorinda Clark-Cole, Kim Burrell, Mary Mary, Missy Elliott & Yolanda Adams) / Karen Clark-Sheard featuring Missy Elliott, Yolanda Adams, Kim Burrell, Dorinda Clark Cole & Mary Mary /  / 301.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | HIGHER GROUND / EXILE TRIBE、Dimitri Vegas & Like Mike · 303s · artist_mismatch；HIGHER GROUND (短版) / EXILE TRIBE、Dimitri Vegas & Like Mike · 253s · duration_over_8s；Higher Ground / Blonde、Charli Taft · 211s · duration_over_8s；Higher Ground / Britto · 170s · duration_over_8s；Higher Ground / DJXAN · 190s · duration_over_8s |  |
| LRCLIB | empty | Higher Ground (feat. Dorinda Clark-Cole, Kim Burrell, Mary Mary, Missy Elliott & Yolanda Adams) / Karen Clark-Sheard featuring Missy Elliott, Yolanda Adams, Kim Burrell, Dorinda Clark Cole & Mary Mary · 搜索候选 |  |
| LRCMux | empty | Higher Ground / Karen Clark Sheard · 301s · artist_mismatch |  |
| NetEase | empty | Higher Ground (Unify Seperate Remix) / Rotersand · 312s · version_mismatch；Higher Ground. / conductorshady · 202.013s · duration_over_8s；higher ground(ownlane) / Djy'Tumie · 315.026s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1478980410 · foobar2000** · `no_candidates`

输入 · Hafiz Suip & Adira - Takdir Tercipta.mp3 /  /  / 260.428s
清洗后 · Takdir Tercipta / Hafiz Suip & Adira /  / 260.428s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty |  |  |
| LRCLIB | empty | Takdir Tercipta / Hafiz Suip and Adira Suhaimi · 260s · artist_mismatch；Takdir Tercipta / Hafiz Suip feat. Adira Suhaimi · 260s · artist_mismatch；Takdir Tercipta / Hafiz Suip • Adira Suhaimi · 260s · artist_mismatch；Takdir Tercipta / Hafiz Suip, Adira Suhaimi · 260s · artist_mismatch；Takdir Tercipta / Hafiz Suip & Adira Suhaimi · 180s · duration_over_8s |  |
| LRCMux | empty | Takdir Tercipta / Hafiz Suip · 260s · artist_mismatch |  |
| NetEase | empty | Ombak Rindu / Adira/Hafiz Suip · 217.044s · title_mismatch；Saya Anak Malaysia / Altimet/Najwa Mahiaddin/Fina/Hafiz Suip/Adira · 302.341s · title_mismatch；Untuk Cinta / Adira/Hafiz Suip · 250.415s · title_mismatch |  |
| QQ | empty | Apakah Itu Cinta / Ipank/Ovhi Firsty · 360s · title_mismatch；BLESSING 祝福 / 平原綾香 · 356s · title_mismatch；BLESSING 祝福 (Album Mix) / 平原綾香 · 357s · title_mismatch；Cinta Abadi / Indo Top Musik · 215s · title_mismatch；Dilumpuhkan dunia / Cebe · 197s · title_mismatch |  |

**itunes:1696038708 · Kugou Music** · `no_candidates`

输入 · Kullul Hubbi (feat. Mu'adz Dzulkefly) [#1MOMENT4THEM] / Noh Salleh, Aizat Amdan & Faizal Tahir /  / 220.493s
清洗后 · Kullul Hubbi (feat. Mu'adz Dzulkefly) [#1MOMENT4THEM] / Noh Salleh, Aizat Amdan & Faizal Tahir /  / 220.493s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Kullul Hubbi (#1MOMENT4THEM) / Mu'adz Dzulkefly、Noh Salleh、Faizal Tahir、Aizat Amdan · 220s · artist_mismatch；Kullul Hubbi / Noh Salleh、Aizat Amdan、Faizal Tahir、Mu'adz Dzulkefly · 220s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | Kullul Hubbi (#1MOMENT4THEM) / Noh Salleh · 220s · artist_mismatch |  |
| NetEase | empty | Kullul Hubbi (#1MOMENT4THEM) / Mu'adz Dzulkefly/Noh Salleh/Faizal Tahir/Aizat Amdan · 220.493s · artist_mismatch；Kullul Hubbi (#1MOMENT4THEM) / Noh Salleh/Aizat Amdan/Faizal Tahir/Mu'adz Dzulkefly · 220.493s · artist_mismatch |  |
| QQ | empty | Kullul Hubbi (#1MOMENT4THEM) / Noh Salleh/Aizat Amdan/Faizal Tahir/Mu'adz Dzulkefly · 220s · artist_mismatch；Kullul Hubbi (#1MOMENT4THEM) (#1MOMENT4THEM) / Noh Salleh/Aizat Amdan/Faizal Tahir/Mu'adz Dzulkefly · 220s · title_mismatch |  |

**itunes:1810385825 · NetEase Cloud Music** · `no_candidates`

输入 · Priceless / マルーン5 & LISA / Priceless - Single / 163.353s
清洗后 · Priceless / マルーン5 & LISA / Priceless - Single / 163.353s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Priceless / Maroon 5、LISA · 163s · artist_mismatch；Priceless / BRYANT BARNES · 160s · artist_mismatch；Priceless / BrAnTB白景屹 · 157s · artist_mismatch；All Myself (Explicit) / Hezzle · 190s · title_mismatch；Fake (Explicit) / Hezzle · 144s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty | Priceless / Maroon 5 · 163s · artist_mismatch |  |
| NetEase | empty | Priceless / Maroon 5/LISA · 163.352s · artist_mismatch；Priceless / Maroon 5/Lisa · 163.352s · artist_mismatch；Dream / LISA · 223.716s · title_mismatch；LALISA / LISA · 200.689s · title_mismatch；Leave With Me (Featured in Always Lalisa) / LISA · 184.788s · title_mismatch |  |
| QQ | empty | Priceless / Beatrich · 163.353s · artist_mismatch；Priceless / GALI · 163.353s · artist_mismatch；Priceless / Maroon 5/LISA · 163.353s · artist_mismatch；Priceless / Nikki Jamal · 163.353s · artist_mismatch |  |

**itunes:1385322148 · VLC** · `no_candidates`

输入 · 03 - 目抜き通り.m4a / 椎名林檎とトータス松本 /  / 196.160s
清洗后 · 目抜き通り / 椎名林檎とトータス松本 /  / 196.160s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 目抜き通り / 椎名林檎 · 198s · artist_mismatch；目抜き通り / 椎名林檎、トータス松本 · 196s · artist_mismatch；目抜き通り / 椎名林檎、トータス松本 · 193s · artist_mismatch；17 / 椎名林檎 · 267s · title_mismatch；17 / 椎名林檎 · 272s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 目抜き通り / 椎名林檎/トータス松本 · 194.526s · artist_mismatch；目抜き通り / 椎名林檎/トータス松本 · 196.133s · artist_mismatch；目抜き通り / 椎名林檎/トータス松本 · 193.28s · artist_mismatch；目抜き通り (Cover) [『GINZA SIX』より] [オリジナル歌手：椎名林檎, トータス松本] / Mobile Melody Series · 39.111s · title_mismatch；目抜き通り(Live) / 椎名林檎/トータス松本 · 204s · version_mismatch |  |
| QQ | empty | 目抜き通り / BNN殴/猫丸丸 · 196s · artist_mismatch；目抜き通り / 椎名林檎/松本敦 · 196s · artist_mismatch；目抜き通り / 椎名林檎/松本敦 · 196.16s · artist_mismatch；目抜き通り / 緑仙/超学生 · 197s · artist_mismatch；かつては男と女 / 東京事変 · 208s · title_mismatch |  |

### winner_incompatible_with_reference

**itunes:1457085979 · YouTube Music** · `artist_mismatch`

输入 · ROSALÍA & J Balvin - Con Altura (feat. El Guincho) [4K] / ROSALÍA & J Balvin /  / 176.627s
清洗后 · Con Altura / ROSALÍA & J Balvin, El Guincho /  / 176.627s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Con Altura (Made Popular By Rosalia, J. Balvin & El Guincho)(Karaoke Version) / Party Tyme Karaoke · 160s · title_mismatch；Con Altura (Originally Performed by Rosalía, J Balvin & El Guincho)(Instrumental Versions) / Backing Business · 161s · version_mismatch；Con Altura (Originally Performed by Rosalía, J Balvin Ft. El Guincho)(Karaoke Instrumental Version) / Hit The Button Karaoke · 159s · version_mismatch；Con altura (8-Bit Rosalía J Balvin & El Guincho Emulation) / 8-Bit Arcade · 158s · title_mismatch |  |
| LRCLIB | empty | Con Altura / ROSALÍA, J Balvin, El Guincho · 159s · eligible；Con Altura / ROSALÍA, J Balvin, El Guincho · 162s · eligible；Con Altura / ROSALÍA/J Balvin/El Guincho · 165s · eligible；Con Altura / Rosalía, J Balvin & El Guincho · 162s · eligible；Con Altura / Rosalía, J Balvin, El Guincho · 161.758s · eligible |  |
| LRCMux | candidate | Con Altura (feat. El Guincho) / ROSALÍA · 162s · eligible | lower_rank |
| NetEase | candidate | Con Altura / ROSALÍA/J. Balvin/El Guincho · 158.731s · selected；Con Altura (Made Popular By Rosalia, J. Balvin & El Guincho) [Karaoke Version] / Party Tyme Karaoke · 160.005s · title_mismatch；Con Altura (Originally Performed by Rosalía, J Balvin & El Guincho) [Instrumental Versions] / Backing Business · 161.181s · version_mismatch；Con altura (8-Bit Rosalía, J Balvin & El Guincho Emulation) / 8-Bit Arcade · 158.166s · title_mismatch |  |
| QQ | candidate | Con Altura / ROSALÍA/J Balvin/El Guincho · 161s · selected；Con Altura / The Harmony Group · 161s · artist_mismatch；Con altura / The Fruit Tingles · 161s · artist_mismatch；Con Altura / Ginebras · 131s · duration_over_8s；Con Altura / Jasmine · 132s · duration_over_8s | lower_rank |

最终选中 · NetEase · Con Altura / ROSALÍA, J. Balvin, El Guincho · 158.731s · artist_mismatch

**itunes:919235153 · IINA** · `artist_mismatch`

输入 · 01. Bunkface & Amy Search - Rentak Laguku.flac /  /  / 231.602s
清洗后 · Rentak Laguku / Bunkface & Amy Search /  / 231.602s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Rentak Laguku / bunkface、Amy Search · 231s · eligible；Rentak Laguku / bunkface、Amy Search · 231.627s · eligible；Rentak Laguku / Amy Search · 231.627s · eligible；Rentak Laguku / Amy Search、bunkface · 234s · eligible |  |
| LRCLIB | empty | Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 230s · eligible；Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 231s · eligible；Rentak Laguku / Bunkface feat. Amy Search · 234s · eligible；Rentak Laguku (feat. Amy Search) / Bunkface, Amy Search · 234s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Rentak Laguku / Bunkface · 231.665s · selected；Rentak Laguku / Bunkface · 234.553s · same_recording_duplicate |  |
| QQ | empty |  |  |

最终选中 · NetEase · Rentak Laguku / Bunkface · 231.665s · artist_mismatch

**itunes:1443318163 · VLC** · `artist_mismatch`

输入 · 03 - 合久必婚.m4a / 李克勤 & 陳苑淇 /  / 193.773s
清洗后 · 合久必婚 / 李克勤 & 陳苑淇 /  / 193.773s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 合久必婚 / 李克勤 · 192s · eligible；合久必婚 / 李克勤 · 192.653s · eligible；合久必婚 / 李克勤 · 193s · eligible；合久必婚 / 李克勤 · 193.503s · eligible；合久必婚 / 陈苑淇 · 188s · eligible | lower_rank |
| LRCLIB | empty | 合久必婚 / 李克勤 & 陳苑淇 · 194s · eligible；合久必婚 / 李克勤 / 陳苑淇 · 194s · eligible；合久必婚 / 李克勤, 陳苑淇 · 194s · eligible；合久必婚 ? / 李克勤/陳苑淇 · 193s · eligible；合久必婚? / 李克勤; 陳苑淇 · 192s · eligible |  |
| LRCMux | candidate | 合久必婚 / 李克勤 · 193s · eligible |  |
| NetEase | empty | 合久必婚 / 李克勤/陈苑淇 · 193.373s · ambiguous_gap；合久必婚 / 李克勤 · 192.679s · ambiguous_gap；合久必婚 / 李克勤 · 193.373s · ambiguous_gap；合久必婚 (Live In Hong Kong / 2015) / 容祖儿/李克勤 · 251.448s · version_mismatch；合久必婚 (Live) / 李克勤 · 180.499s · version_mismatch |  |
| QQ | candidate | 合久必婚 / 李克勤 · 193s · selected；合久必婚 / 李克勤 · 193.773s · selected；合久必婚 / 左麟右李 · 193.773s · artist_mismatch；合久必婚 / 李克勤/陈逸璇 · 193.773s · artist_mismatch；合久必婚 / 谭咏麟/李克勤 · 193.773s · artist_mismatch | lower_rank |

最终选中 · LRCMux · 合久必婚 / 李克勤 · 193s · artist_mismatch

**itunes:1752842254 · VLC** · `artist_mismatch`

输入 · 03 - 雀躍.m4a / 任然 & 小來哥 /  / 235.645s
清洗后 · 雀躍 / 任然 & 小來哥 /  / 235.645s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 雀跃 / 任然 · 232s · eligible；雀跃 / 任然 · 232.724s · eligible；雀跃 / 任然、小来 · 235s · artist_mismatch；【无损音质】任然 - 雀跃  多想留在你的身边 让爱渗透了 整个世界  动态歌词  高音质 / 甜梦终醒 · 232s · title_mismatch；一步之遥 / 任然 · 314s · title_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | empty | 《共赴明天》-《2401》第三期ED - SK【剪刀剧团】 / SK【剪刀剧团】 · 235.776s · title_mismatch；雀跃 (Cover 任然 & 小来哥) / 南风故里 · 235.658s · title_mismatch；雀跃 (Cover 任然/小来哥) / 呆子 · 220.403s · title_mismatch；雀跃2025 / 胡炸炸o3o · 218s · title_mismatch；雀跃（Cover 小来哥\|任然） / Unn/Ethan Winters · 238.376s · title_mismatch |  |
| QQ | candidate | 雀跃 / 任然 · 235.645s · selected；雀跃 / 任然 · 232s · selected；雀跃 / 任然/小来 · 235.645s · artist_mismatch；雀跃 / 侯天乐 · 235.645s · artist_mismatch；雀跃 / 赵偲旖 · 235.645s · artist_mismatch | lower_rank |

最终选中 · Kugou · 雀跃 / 任然 · 232.724s · artist_mismatch

**itunes:1521301448 · YouTube Music** · `duration_over`

输入 · Die Ärzte - Männer sind Schweine [4K] / Die Ärzte /  / 272.933s
清洗后 · Männer sind Schweine / Die Ärzte /  / 272.933s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Männer sind Schweine / Die Arzte · 268s · eligible；Männer Sind Schweine / Die Arzte · 257s · eligible；Männer sind Schweine / Blank & Jones · 268.408s · artist_mismatch；Du willst mich küssen / Die Arzte · 189s · title_mismatch；Ist das alles? / Die Arzte · 333s · title_mismatch |  |
| LRCLIB | empty | Männer Sind Schweine / Die Ärzte · 271s · eligible；Männer sind Schweine / Die Ärzte · 273s · eligible；Männer Sind Schweine / Die Ärzte · 268s · eligible；Männer Sind Schweine / Die Ärzte · 269s · eligible；Männer sind Schweine / Die Ärzte · 268s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Männer sind Schweine / Die Ärzte · 269.373s · same_recording_duplicate；Männer Sind Schweine / Die Ärzte · 257.933s · ambiguous_shadow；Männer Sind Schweine (In the Style of Die Ärzte) [Karaoke Version] / Ameritz Countdown Karaoke · 214.828s · title_mismatch；Männer Sind Schweine (Live) / Die Ärzte · 256.333s · version_mismatch；Männer sind Schweine / Der Letzte Schrei · 214.746s · duration_over_8s |  |
| QQ | empty |  |  |

最终选中 · NetEase · Männer sind Schweine / Die Ärzte · 269.373s · duration_over

**itunes:533699934 · VLC** · `duration_over`

输入 · 03 - Arjuna.m4a / Dewa 19 /  / 313.533s
清洗后 · Arjuna / Dewa 19 /  / 313.533s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Arjuna / Dewa 19 · 323s · eligible；Arjuna / Maman · 307s · artist_mismatch；ARJUNA / Skenz、FKENZ · 269s · duration_over_8s；Arjuna / Emir Khan · 251s · duration_over_8s；Arjuna / FOB · 369s · duration_over_8s |  |
| LRCLIB | empty | Arjuna / Dewa 19 · 312s · eligible；Arjuna / Dewa 19 · 314s · eligible；Arjuna / Dewa 19 · 323s · eligible；Arjuna / Dewa 19 · 323.52s · eligible；Arjuna (feat. Ello) / Dewa 19 · 323s · eligible |  |
| LRCMux | candidate | Arjuna / Dewa 19 · 323s · eligible | identity_ambiguous |
| NetEase | empty | Arjuna / Dewa 19/ALL STARS · 325.215s · ambiguous_gap；Arjuna / Dewa 19/Ello · 323.475s · ambiguous_gap；Arjuna (All Stars) / Dewa 19 · 325.215s · title_mismatch；Badass / Arjuna · 147.586s · title_mismatch；Duality / Arjuna · 539.506s · title_mismatch |  |
| QQ | empty | Escapism / Arjuna Oakes · 313.533s · title_mismatch；I'Ll Be Waiting (Kabhi Jo Baadal) / Arjun/Arijit Singh · 313.533s · title_mismatch |  |

最终选中 · Kugou · Arjuna / Dewa 19 · 323s · duration_over

**itunes:1857545617 · IINA** · `duration_over`

输入 · 01. 周深 - 起風了.flac /  /  / 323.796s
清洗后 · 起風了 / 周深 /  / 323.796s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | 起风了 / 周深 · 309s · eligible；起风了 / 周深 · 311s · eligible；起风了 / 周深 · 311.68s · eligible；起风了 / 买辣椒也用券 · 325s · artist_mismatch；起风了 / 买辣椒也用券 · 321s · artist_mismatch | lower_rank |
| LRCLIB | empty |  |  |
| LRCMux | empty |  |  |
| NetEase | candidate | 起风了 / 周深 · 311.485s · selected；起风了 / 冯沁苑(买辣椒也用券) · 325.868s · artist_mismatch；周深 - 起风了 (5OC Bootleg) / 5OC · 289.501s · title_mismatch；望 / 周深 · 250.547s · title_mismatch；浮光 / 周深 · 274.544s · title_mismatch |  |
| QQ | candidate | 起风了 / 周深 · 323.796s · selected；起风了 / 周深 · 311s · selected | lower_rank |

最终选中 · NetEase · 起风了 / 周深 · 311.485s · duration_over

**itunes:1462837492 · YouTube Music** · `title_mismatch`

输入 · A Whole New World (From "Aladdin") (Lyrics) / gamaliél & Isyana Sarasvati - Topic /  / 174.677s
清洗后 · A Whole New World / gamaliél & Isyana Sarasvati /  / 174.677s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | A Whole New World / brad kane、Lea Salonga · 161s · artist_mismatch；A Whole New World / 张靓颖 · 165s · artist_mismatch；A Whole New World / Nick Lachey、Jessica Simpson · 250s · duration_over_8s；A Whole New World / Peabo Bryson · 242s · duration_over_8s；A Whole New World / Peabo Bryson · 250s · duration_over_8s |  |
| LRCLIB | candidate | A Whole New World / Gamaliel, Isyana Sarasvati · 159s · selected |  |
| LRCMux | empty |  |  |
| NetEase | empty | A Whole New World / Mena Massoud/Naomi Scott · 175.593s · artist_mismatch；A Whole New World / 许一鸣/Shuang Ding · 175.593s · artist_mismatch；A Whole New World / Lea Salonga/Brad Kane · 160.8s · artist_mismatch；A Brand New World God Only Knows / Lia/ELISA · 195.6s · title_mismatch；A Whole New World / Disney · 246s · duration_over_8s |  |
| QQ | empty | A Whole New World / Lea Salonga/Brad Kane · 174.677s · artist_mismatch；A Whole New World / Mena Massoud/Naomi Scott · 174.677s · artist_mismatch；A Whole New World / ZAYN/Zhavia · 174.677s · artist_mismatch；A Whole New World / 郎朗 · 174.677s · artist_mismatch；A Whole New World / Lea Salonga · 161s · artist_mismatch |  |

最终选中 · LRCLIB · A Whole New World / Gamaliel, Isyana Sarasvati · 159s · title_mismatch

**itunes:741975069 · YouTube Music** · `title_mismatch`

输入 · Yuna - Gadis Semasa / Yuna - Topic / Decorate / 300.997s
清洗后 · Gadis Semasa / Yuna / Decorate / 300.997s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Gadis Semasa / Yuna · 286s · eligible；Gadis Semasa / Yuna · 286.119s · eligible |  |
| LRCLIB | empty | Gadis Semasa / Yuna · 286s · eligible；Gadis Semasa / Yuna · 286.145s · eligible；Gadis Semasa / Yuna · 287s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | candidate | Gadis Semasa / Yuna · 286.145s · selected | lower_rank |
| QQ | empty |  |  |

最终选中 · Kugou · Gadis Semasa / Yuna · 286.119s · title_mismatch

**itunes:201683320 · YouTube Music** · `duration_over`

输入 · Come Saprei (Lyrics) / Giorgia - Topic /  / 315.307s
清洗后 · Come Saprei / Giorgia /  / 315.307s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Come saprei / giorgia · 296s · eligible；Come saprei / giorgia · 300s · eligible；Come saprei (单曲) / giorgia · 300s · eligible；Come saprei / Marina Bertin · 294s · artist_mismatch；COME SAPREI (Live) / giorgia · 363s · version_mismatch |  |
| LRCLIB | candidate | Come saprei / Giorgia · 318.52s · selected；Come Saprei / Giorgia · 296.913s · eligible；Come Saprei / Giorgia · 297s · eligible；Come Saprei / Giorgia · 297.351s · eligible；Come Saprei / Giorgia · 299s · eligible | lower_rank |
| LRCMux | candidate | Come saprei / Giorgia · 316s · eligible |  |
| NetEase | empty | Come Saprei / Giorgia · 296.913s · ambiguous_gap；Come saprei / Giorgia · 300.094s · ambiguous_gap；Come saprei / Giorgia · 300.303s · ambiguous_gap；Come saprei / Giorgia · 300.355s · ambiguous_gap；COME SAPREI (Live) / Giorgia · 363.964s · version_mismatch |  |
| QQ | empty | Come saprei / Giorgia · 315.307s · selected；Come saprei (Live) / Giorgia · 318s · version_mismatch |  |

最终选中 · LRCMux · Come saprei / Giorgia · 316s · duration_over

### selection_without_verified_candidate

**itunes:854908249 · YouTube Music** · `content_ambiguity`

输入 · Baby Don't Cry【動態歌詞】 / EXO - Topic /  / 249.019s
清洗后 · Baby Don't Cry / EXO /  / 249.019s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Baby Don't Cry / EXO · 244s · eligible；Baby, Don't Cry (网友改编) / EXO · 234s · eligible；Baby,Don't Cry(人鱼的眼泪) / EXO-K · 244.5s · artist_mismatch；Baby,Don't Cry(人鱼的眼泪) / EXO-K · 244s · artist_mismatch；Baby Don't Cry (인어의 눈물) / EXO · 244.662s · title_mismatch |  |
| LRCLIB | candidate | Baby Don't Cry / EXO · 244.626s · selected；Baby Don't Cry / EXO · 245s · eligible；Baby Don't Cry / EXO · 234s · eligible；Baby Don't Cry (人鱼的眼泪) / EXO · 235s · eligible；Baby, Don't Cry / EXO · 234s · eligible | content_ambiguity |
| LRCMux | empty | Baby Don't Cry (인어의 눈물) / EXO · 233s · title_mismatch |  |
| NetEase | candidate | Baby Don't Cry / EXO · 244.626s · selected；Baby, Don't Cry (人鱼的眼泪) / EXO · 235.946s · same_recording_duplicate；Baby, Don't Cry / CHANYEOL/欧阳娜娜 · 212.413s · duration_over_8s；Baby, Don't Cry (인어의 눈물) / EXO · 235.946s · title_mismatch；Baby,don't Cry (伴奏) / EXO · 235.049s · title_mismatch | content_ambiguity |
| QQ | empty | Baby Don't Cry / EXO · 249.019s · same_recording_duplicate；Baby, Don't Cry / EXO · 249.019s · same_recording_duplicate；Baby, Don't Cry (人鱼的眼泪) / EXO · 249.019s · selected；Baby,Don't Cry / EXO · 249.019s · same_recording_duplicate；Baby Don't Cry / 大声 · 249.019s · artist_mismatch |  |

**itunes:804649910 · VLC** · `rejected`

输入 · 03 - Pangeran Cinta.m4a / Dewa 19 /  / 280.627s
清洗后 · Pangeran Cinta / Dewa 19 /  / 280.627s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Pangeran Cinta / Dewa 19、Virzha · 287s · eligible；Pangeran Cinta / Dewa 19、Dino Jelusick · 267s · eligible；Pangeran Cinta / Dewa 19、Virzha · 291s · eligible；PANGERAN CINTA / Velora Echo · 262s · artist_mismatch；I Love You / ST12 · 215s · title_mismatch |  |
| LRCLIB | empty | Pangeran Cinta / Dewa 19 · 279s · eligible；Pangeran Cinta / Dewa 19 · 281s · eligible；Pangeran Cinta / Dewa 19 · 282.817s · eligible；Pangeran Cinta / Dewa 19 · 267s · eligible；Pangeran Cinta / Dewa 19 · 291s · eligible |  |
| LRCMux | candidate | Pangeran Cinta / Dewa 19 · 291s · eligible | resolver_metadata_unverified |
| NetEase | empty | Pangeran Cinta / Dewa 19 · 280.66s · selected；Pangeran Cinta / Dewa 19/Dino Jelusick · 267.187s · ambiguous_shadow；Pangeran Cinta / Dewa 19/Virzha · 291.428s · ambiguous_shadow；Bonek Persebaya Surabaya / Pangeran Cinta · 122s · title_mismatch；Cinta Di Reruntuhan Kota / Pangeran Cinta · 148.856s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1783371197 · VLC** · `rejected`

输入 · 03 - ReawakeR (feat. Felix of Stray Kids).m4a / LiSA feat. Felix of Stray Kids /  / 184.994s
清洗后 · ReawakeR / LiSA feat. Felix of Stray Kids /  / 184.994s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | ReawakeR / LiSA、Felix · 185s · artist_mismatch |  |
| LRCLIB | empty | ReawakeR / LiSA feat. Felix of Stray Kids · 185s · eligible；ReawakeR / LiSA feat.Felix of Stray Kids · 185.04s · eligible；ReawakeR / LiSA feat.Felix of Stray Kids · 186s · eligible；ReawakeR / LiSA/Felix of Stray Kids · 185.04s · eligible；ReawakeR (feat. Felix of Stray Kids) / LiSA, Felix of Stray Kids · 184s · eligible |  |
| LRCMux | candidate | ReawakeR (feat. Felix of Stray Kids) / LiSA · 185s · eligible | resolver_metadata_unverified |
| NetEase | empty | ReawakeR (feat. Felix of Stray Kids)「TV size」 / BYE MU · 87.338s · title_mismatch |  |
| QQ | empty | ReawakeR / LiSA/필릭스 · 184.994s · artist_mismatch；ReawakeR -English TV ver.- / LiSA/필릭스 · 184.994s · title_mismatch；ReawakeR -Instrumental- / LiSA/필릭스 · 184.994s · title_mismatch；ReawakeR -TV ver.- / LiSA/필릭스 · 184.994s · title_mismatch |  |

**itunes:1533958035 · YouTube Music** · `rejected`

输入 · Zu spät【動態歌詞】 / Die Ärzte - Topic /  / 180.280s
清洗后 · Zu spät / Die Ärzte /  / 180.280s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Zu spät / Die Arzte · 165s · eligible；Zu Spät / Mr.Poetik、H1 · 185s · artist_mismatch；Zu Spät / Nixallein · 183s · artist_mismatch；Zu spät / TAIVERO · 176s · artist_mismatch；Zu spät / KIYARA · 187s · artist_mismatch |  |
| LRCLIB | empty |  |  |
| LRCMux | candidate | Zu Spät / Die Ärzte · 194s · eligible | album_version_mismatch |
| NetEase | empty | Zu Spät / Die Ärzte · 165.28s · selected；Zu spät / Die Ärzte · 165.041s · same_recording_duplicate；Zu spät / Die Ärzte · 165.28s · same_recording_duplicate；Zu Spät / Die Ärzte · 221.72s · duration_over_8s；Zu Spät (Single Remix '85 Live) / Die Ärzte · 195.134s · version_mismatch |  |
| QQ | empty |  |  |

**itunes:220159537 · VLC** · `rejected`

输入 · 03 - Higher Ground (feat. Dorinda Clark-Cole, Kim Burrell, Mary Mary, Missy Elliott & Yolanda Adams).m4a / Karen Clark-Sheard featuring Missy Elliott, Yolanda Adams, Kim Burrell, Dorinda Clark Cole & Mary Mary /  / 301.000s
清洗后 · Higher Ground / Karen Clark-Sheard featuring Missy Elliott, Yolanda Adams, Kim Burrell, Dorinda Clark Cole & Mary Mary, Dorinda Clark-Cole, Kim Burrell, Mary Mary, Missy Elliott & Yolanda Adams /  / 301.000s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | Higher Ground / John Denver · 208s · duration_over_8s |  |
| LRCLIB | empty | Higher Ground (prelude) / Missy Elliott feat. Mary Mary, Yolanda Adams, Dorinda Clark-Cole, Kim Burrell & Karen Clark Sheard · 搜索候选；Higher Ground (feat. Dorinda Clark-Cole, Kim Burrell, Mary Mary, Missy Elliott & Yolanda Adams) / Karen Clark-Sheard featuring Missy Elliott, Yolanda Adams, Kim Burrell, Dorinda Clark Cole & Mary Mary · 搜索候选 |  |
| LRCMux | candidate | Higher Ground / Karen Clark Sheard · 301s · eligible | resolver_metadata_unverified |
| NetEase | empty | Higher Ground (Unify Seperate Remix) / Rotersand · 312s · version_mismatch；Higher Ground. / conductorshady · 202.013s · duration_over_8s；higher ground(ownlane) / Djy'Tumie · 315.026s · title_mismatch |  |
| QQ | empty | HIGHER GROUND / EXILE TRIBE/Dimitri Vegas & Like Mike · 303s · artist_mismatch；Higher Ground / Imagine Dragons · 301s · artist_mismatch；Higher Ground / Major Lazer/Major League Djz/Boniface/DJ Rico · 301s · artist_mismatch；Higher Ground / Martin Garrix/John Martin · 301s · artist_mismatch；Higher Ground / Red Hot Chili Peppers · 301s · artist_mismatch |  |

**itunes:1442985750 · YouTube Music** · `rejected`

输入 · A Que No Me Dejas (Official Audio) / Alejandro Sanz / Sirope / 326.178s
清洗后 · A Que No Me Dejas / Alejandro Sanz / Sirope / 326.178s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | A  Que No Me Dejas / Alejandro Sanz · 321s · eligible；A  Que No Me Dejas / Alejandro Sanz、Alejandro Fernández · 321s · eligible；A  Que No Me Dejas / Alejandro Sanz · 311s · eligible；A Que No Me Dejas / The Karaoke Channel、Sanz · 314s · artist_mismatch；A Que No Me Dejas / rodolfo · 313s · artist_mismatch |  |
| LRCLIB | empty | A Que No Me Dejas (feat. Alejandro Fernández) / Alejandro Sanz · 322s · eligible；A que no me dejas / Alejandro Sanz · 322s · eligible；A que no me dejas (feat. Alejandro Fernández) / Alejandro Sanz · 321.358s · eligible；A Que No Me Dejas / Alejandro Sanz · 321s · eligible；A que no me dejas / Alejandro Sanz · 321s · eligible |  |
| LRCMux | candidate | A Que No Me Dejas / Alejandro Sanz · 321s · eligible | resolver_metadata_unverified |
| NetEase | empty | A Que No Me Dejas / Alejandro Sanz/Alejandro Fernández · 321.323s · ambiguous_gap；A  Que No Me Dejas / Alejandro Sanz · 311.177s · ambiguous_gap；A Que No Me Dejas / Julia Medina · 183.553s · duration_over_8s；A Que No Me Dejas (En Vivo Desde Madrid / 2015) / Alejandro Sanz/Paula Fernandes/Mike Ciro · 361.743s · title_mismatch；A Que No Me Dejas (Operación Triunfo 2018) / Julia Medina · 183.553s · title_mismatch |  |
| QQ | empty |  |  |

**itunes:1537379703 · YouTube Music** · `rejected`

输入 · Mugen / ポルノグラフィティ - Topic / WORLDILLIA / 269.427s
清洗后 · Mugen / ポルノグラフィティ / WORLDILLIA / 269.427s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | candidate | Mugen / ポルノグラフィティ · 276s · eligible；Mugen / ポルノグラフィティ · 277.054s · eligible；Mugen / ポルノグラフィティ · 253s · eligible；Breath / ポルノグラフィティ · 308s · title_mismatch；Go Steady Go! / ポルノグラフィティ · 265s · title_mismatch | identity_ambiguous |
| LRCLIB | empty | Mugen / ポルノグラフィティ · 253s · eligible；Mugen / ポルノグラフィティ · 253.826s · eligible；Mugen / ポルノグラフィティ · 254s · eligible；Mugen / ポルノグラフィティ · 254.461s · eligible；Mugen / ポルノグラフィティ · 257s · eligible |  |
| LRCMux | empty |  |  |
| NetEase | empty | Mugen / ポルノグラフィティ · 276.192s · ambiguous_gap；Mugen / ポルノグラフィティ · 253.857s · ambiguous_gap；Mugen / ポルノグラフィティ · 254.235s · ambiguous_gap；Mugen / ポルノグラフィティ · 254.444s · ambiguous_gap；Mugen / ポルノグラフィティ · 254.484s · ambiguous_gap |  |
| QQ | empty | MUGEN / 菅野洋子 · 269.427s · artist_mismatch；Mugen / 菅野洋子 · 269.427s · artist_mismatch；MUGEN ROAD / 三代目 J SOUL BROTHERS from EXILE TRIBE · 269.427s · title_mismatch；MUGEN Reverberate! / Morfonica · 269.427s · title_mismatch；目更上高楼 / 邴原 · 269.427s · title_mismatch |  |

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

**itunes:676122900 · YouTube Music** · `rejected`

输入 · 天窗 (Official Audio) / 容祖兒 / 小日子 / 239.037s
清洗后 · 天窗 / 容祖兒 / 小日子 / 239.037s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | 天窗 / 容祖儿 · 224s · eligible；天窗 / 周柏豪、容祖儿 · 226s · eligible；天窗 / 容祖儿、周柏豪 · 224s · eligible；天窗 / 容祖儿、周柏豪 · 226s · eligible；习惯失恋 / 容祖儿 · 236s · title_mismatch |  |
| LRCLIB | candidate | 天窗 / 容祖兒 · 240s · selected；天窗 / 容祖兒 · 224s · eligible；天窗 / 容祖兒 · 224.347s · eligible；天窗 / 容祖兒 · 226s · eligible；天窗 [Feat. 周柏豪] / 容祖兒 · 226s · ambiguous_shadow | album_version_mismatch |
| LRCMux | candidate | 天窗 / 容祖兒 · 240s · eligible | album_version_mismatch |
| NetEase | empty | 天窗 / 容祖儿 · 224.036s · ambiguous_gap；天窗 / 容祖儿/周柏豪 · 224.347s · ambiguous_gap；天窗 / 容祖儿/周柏豪 · 226.506s · ambiguous_gap；天窗 (Live In Hong Kong / 2015) / 容祖儿/李克勤 · 245.109s · version_mismatch；天窗 (Live) / 周柏豪/容祖儿 · 224.973s · version_mismatch |  |
| QQ | empty | 天窗 / 容祖儿 · 239.037s · ambiguous_gap；天窗 / 周柏豪/容祖儿 · 239.037s · ambiguous_gap；天窗 / 容祖儿/周柏豪 · 239.037s · ambiguous_gap；天窗 / 容祖儿/李克勤 · 239.037s · ambiguous_gap；天窗 / 容祖儿 · 224s · ambiguous_gap |  |

**itunes:1443060300 · YouTube Music** · `rejected`

输入 · Mary J. Blige & Lauryn Hill - All That I Can Say [4K] / Mary J. Blige & Lauryn Hill /  / 345.467s
清洗后 · All That I Can Say / Mary J. Blige & Lauryn Hill /  / 345.467s

| 源 | 状态 | 候选 · 时长 · 匹配判定 | 选择拒绝 |
|---|---|---|---|
| Kugou | empty | All That I Can Say / Mary J. Blige、Ms. Lauryn Hill · 330s · artist_mismatch；All That I Can Say / Lars Jensensia · 195s · duration_over_8s；All That I Can Say / Michael Goldthrip Songwriter · 297s · duration_over_8s；All That I Can Say / Misfit Maiden · 230s · duration_over_8s；All That I Can Say / Mountain Castles · 265s · duration_over_8s |  |
| LRCLIB | empty | All That I Can Say / Lauryn Hill/Mary J. Blige · 331s · eligible；All That I Can Say / Mary J Blige feat. Lauryn Hill · 330.536s · eligible；All That I Can Say / Mary J. Blige & Lauryn Hill · 330s · eligible；All That I Can Say / Mary J. Blige & Lauryn Hill · 331s · eligible；All That I Can Say / Mary J. Blige feat. Lauryn Hill · 331s · eligible |  |
| LRCMux | candidate | All That I Can Say / Mary J. Blige · 330s · eligible | resolver_metadata_unverified |
| NetEase | empty | All That I Can Say / Mary J. Blige/Lauryn Hill · 330.466s · same_recording_duplicate；All That I Can Say / Mary J. Blige/Lauryn Hill · 330.501s · selected；All That I Can Say / Gretchen Parlato · 197.032s · duration_over_8s；All That I Can Say / Mary J. Blige/Lauryn Hill · 237.093s · duration_over_8s；All That I Can Say (Live) / Gretchen Parlato · 359.347s · version_mismatch |  |
| QQ | empty |  |  |
