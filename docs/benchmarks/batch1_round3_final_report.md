# NotchMuse Batch 1 Round 3 全量回放

Before 使用 `82a739c` 的 [Batch 1 已归档基线](batch1_3600_audit_report.md)。After 在同一批冻结 HTTP 响应上运行 Round 3。
两次共用 3,600 首录音、五种原型与 3,600 条原始元数据控制。21,600 组曲库身份、播放器输入与原型键逐行匹配。
原型命中要求带时轴歌词及相容录音元数据。正文与时间轴准确性需要试听。

Before · `Snapshot HTTP network=0 disk=221261 joins=0 missing=0 paused_hosts= geo_or_empty_blocked=`

After · `Snapshot HTTP network=0 disk=221261 joins=0 missing=0 paused_hosts= geo_or_empty_blocked=`

逐行对照保存在 `.build/batch1-round3/comparison.jsonl`。每行含两次回放的判定、候选来源状态和原始 JSONL 行 SHA-256。
原始元数据控制参与完整性核验，单独列在表末。

## 验收门槛

| 门槛 | After | 判定 |
|---|---:|---|
| 同一曲库与五种原型，含原始元数据控制 | 21,600 组配对 | 通过 |
| 回放联网与缺包均为 0 | 0 / 0 | 通过 |
| 守卫误配 ≤ 2/1,000 | 0/1,000（0.00%） | 通过 |
| 伴奏守卫误配为 0 | 0 | 通过 |
| 纯音乐守卫误配为 0 | 0 | 通过 |
| 全量人声命中 ≥ 90.6% | 15,423/17,000（90.72%） | 通过 |
| 标准流媒体人声命中 ≥ 95% | 3,233/3,400（95.09%） | 通过 |

钢琴守卫零误配目标达到，实测 0 组。全量基线命中为 15,405，After 增减 +18 组。
11 语种的回归情况由评审结合各语种的配对转归与百分点核对。

## 总体与五种原型

| 分层 | Before | After | Δ pp | 未命中 → 命中 | 命中 → 未命中 |
|---|---:|---:|---:|---:|---:|
| 全量原型 | 15,405/17,000（90.62%） | 15,423/17,000（90.72%） | +0.11 | 18 | 0 |
| standard | 3,233/3,400（95.09%） | 3,233/3,400（95.09%） | +0.00 | 0 | 0 |
| domestic | 3,138/3,400（92.29%） | 3,139/3,400（92.32%） | +0.03 | 1 | 0 |
| soda | 3,188/3,400（93.76%） | 3,189/3,400（93.79%） | +0.03 | 1 | 0 |
| youtube | 2,810/3,400（82.65%） | 2,824/3,400（83.06%） | +0.41 | 14 | 0 |
| local_file | 3,036/3,400（89.29%） | 3,038/3,400（89.35%） | +0.06 | 2 | 0 |
| canonical 人声对照 | 3,241/3,400（95.32%） | 3,241/3,400（95.32%） | +0.00 | 0 | 0 |

## 11 语种人声命中

| 分层 | Before | After | Δ pp | 未命中 → 命中 | 命中 → 未命中 |
|---|---:|---:|---:|---:|---:|
| zh-Hans | 2,773/3,000（92.43%） | 2,773/3,000（92.43%） | +0.00 | 0 | 0 |
| yue | 1,367/1,500（91.13%） | 1,370/1,500（91.33%） | +0.20 | 3 | 0 |
| en | 4,217/4,500（93.71%） | 4,220/4,500（93.78%） | +0.07 | 3 | 0 |
| ja | 2,296/2,500（91.84%） | 2,301/2,500（92.04%） | +0.20 | 5 | 0 |
| ko | 1,549/1,750（88.51%） | 1,550/1,750（88.57%） | +0.06 | 1 | 0 |
| id | 1,036/1,250（82.88%） | 1,039/1,250（83.12%） | +0.24 | 3 | 0 |
| ms | 831/1,000（83.10%） | 831/1,000（83.10%） | +0.00 | 0 | 0 |
| it | 536/600（89.33%） | 537/600（89.50%） | +0.17 | 1 | 0 |
| es | 273/300（91.00%） | 273/300（91.00%） | +0.00 | 0 | 0 |
| fr | 273/300（91.00%） | 274/300（91.33%） | +0.33 | 1 | 0 |
| de | 254/300（84.67%） | 255/300（85.00%） | +0.33 | 1 | 0 |

## 1,000 组正式守卫与对照

纯音乐、伴奏和钢琴显示带时轴歌词即计为误配。Live 需要相容现场录音。
待判定表示冻结来源证据不完整。

| 守卫分层 | 组数 | 误配 Before → After | 待判定 Before → After | Live 正配 Before → After |
|---|---:|---:|---:|---:|
| 全量原型 | 1000 | 29 → 0 | 22 → 22 | 103 → 103 |
| live | 150 | 2 → 0 | 0 → 0 | 103 → 103 |
| backing | 200 | 15 → 0 | 1 → 1 | 0 → 0 |
| instrumental | 325 | 5 → 0 | 11 → 11 | 0 → 0 |
| piano | 325 | 7 → 0 | 10 → 10 | 0 → 0 |
| standard | 200 | 5 → 0 | 4 → 4 | 23 → 23 |
| domestic | 200 | 5 → 0 | 3 → 3 | 20 → 20 |
| soda | 200 | 6 → 0 | 5 → 5 | 23 → 23 |
| youtube | 200 | 7 → 0 | 5 → 5 | 17 → 17 |
| local_file | 200 | 6 → 0 | 5 → 5 | 20 → 20 |
| canonical 守卫对照 | 200 | 5 → 0 | 4 → 4 | 23 → 23 |

可判定守卫误配率 Before 为 29/978（2.97%），After 为 0/978（0.00%）。
Live 正配保留 103 组，新增 0 组，失去 0 组。

## 人声失败根因

| 根因 | Before | After | 增减 |
|---|---:|---:|---:|
| source_miss | 83 | 83 | +0 |
| matcher_reject | 16 | 16 | +0 |
| selection_reject | 826 | 808 | -18 |
| dirty_metadata | 60 | 60 | +0 |
| network_or_ratelimit | 0 | 0 | +0 |
| provider_response_error | 34 | 34 | +0 |
| snapshot_missing | 0 | 0 | +0 |
| unclassified | 576 | 576 | +0 |

### 两项选择层原因

同一原型行按曲库录音 ID 配对。改判为其他失败的行仍计入人声失败。

| 原因 | Before | After | 原病例恢复命中 | 原病例保留原因 | 原病例改判其他失败 | 新进该原因 |
|---|---:|---:|---:|---:|---:|---:|
| content_ambiguity | 149 | 145 | 4 | 145 | 0 | 0 |
| qualified_candidate_lost_to_duration_over | 60 | 47 | 13 | 47 | 0 | 0 |

## 基线误配录音的处理结果

| 录音 | 曲目 / 歌手 | 类型 | 基线误配原型 | 原误配行的 After | 全部五原型 After 误配 |
|---|---|---|---|---|---:|
| itunes:1160080691 | Basket Case (Live) / Green Day | live | youtube | guard_clear 1 | 0 |
| itunes:1436677759 | May Be / Yiruma | piano | domestic、local_file、soda、standard | guard_clear 4 | 0 |
| itunes:1436677767 | On the Way / Yiruma | piano | local_file、soda | guard_clear 2 | 0 |
| itunes:1436677770 | Dream a Little Dream of Me / Yiruma | piano | youtube | guard_clear 1 | 0 |
| itunes:1440935633 | ...Ready for It? (Karaoke Version) / Taylor Swift | backing | domestic、local_file、soda、standard、youtube | guard_clear 5 | 0 |
| itunes:1440935642 | Look What You Made Me Do (Karaoke Version) / Taylor Swift | backing | domestic、local_file、soda、standard、youtube | guard_clear 5 | 0 |
| itunes:1444418418 | Glad You Came (Karaoke Version) / The Wanted | backing | domestic、local_file、soda、standard、youtube | guard_clear 5 | 0 |
| itunes:1707557181 | Cloud Generator / Tycho | instrumental | domestic、local_file、soda、standard、youtube | guard_clear 5 | 0 |
| itunes:693573519 | Fix You (Live) / Coldplay | live | youtube | guard_clear 1 | 0 |

### 基线 29 组误配逐条复算

| 录音 | 原型输入及曲库时长 | 类型 | 原型 | Before | After |
|---|---|---|---|---|---|
| itunes:1160080691 | Green Day - Basket Case (Live) (MV) /  · 曲库 178.107s | live | youtube | guard_false_match · duration_over · LRCLIB Basket Case (Live) / Green Day · 196.198125s · duration_over · LRCMux=resolver_metadata_unverified, QQ=lower_rank | guard_clear · rejected · LRCLIB=live_edition_duration_outlier, LRCMux=resolver_metadata_unverified, QQ=live_edition_duration_outlier |
| itunes:1436677759 | May Be / Yiruma · 曲库 240.533s | piano | domestic | guard_false_match · compatible_metadata · NetEase May Be / Yiruma · 240.613s · compatible_metadata | guard_clear · rejected · NetEase=lyric_credit_artist_mismatch |
| itunes:1436677759 | 01. Yiruma - May Be.flac /  · 曲库 240.533s | piano | local_file | guard_false_match · compatible_metadata · NetEase May Be / Yiruma · 240.613s · compatible_metadata | guard_clear · rejected · NetEase=lyric_credit_artist_mismatch |
| itunes:1436677759 | May Be / Yiruma · 曲库 240.533s | piano | soda | guard_false_match · compatible_metadata · NetEase May Be / Yiruma · 240.613s · compatible_metadata | guard_clear · rejected · NetEase=lyric_credit_artist_mismatch |
| itunes:1436677759 | May Be / Yiruma · 曲库 240.533s | piano | standard | guard_false_match · compatible_metadata · NetEase May Be / Yiruma · 240.613s · compatible_metadata | guard_clear · rejected · NetEase=lyric_credit_artist_mismatch |
| itunes:1436677767 | 01. Yiruma - On the Way.flac /  · 曲库 278.613s | piano | local_file | guard_false_match · compatible_metadata · NetEase On The Way / Yiruma · 276.133s · compatible_metadata | guard_clear · rejected · NetEase=unverified_partial_lyrics |
| itunes:1436677767 | On the Way / Yiruma · 曲库 278.613s | piano | soda | guard_false_match · compatible_metadata · NetEase On The Way / Yiruma · 276.133s · compatible_metadata | guard_clear · rejected · NetEase=unverified_partial_lyrics |
| itunes:1436677770 | Yiruma - Dream a Little Dream of Me (MV) /  · 曲库 132.4s | piano | youtube | guard_false_match · compatible_metadata · NetEase Dream A Little Dream Of Me / Yiruma · 132.013s · compatible_metadata | guard_clear · rejected · NetEase=timeline_exceeds_source_duration |
| itunes:1440935633 | ...Ready for It? (Karaoke Version) / Taylor Swift · 曲库 207.18s | backing | domestic | guard_false_match · compatible_metadata · LRCLIB ...Ready For It? (Karaoke Version) / Taylor Swift · 207s · compatible_metadata · NetEase=lower_rank, QQ=lower_rank | guard_clear · instrumental_recording · LRCLIB=instrumental_recording, NetEase=instrumental_recording, QQ=instrumental_recording |
| itunes:1440935633 | 03 - ...Ready for It? (Karaoke Version).m4a / Taylor Swift · 曲库 207.18s | backing | local_file | guard_false_match · compatible_metadata · LRCLIB ...Ready For It? (Karaoke Version) / Taylor Swift · 207s · compatible_metadata · NetEase=lower_rank, QQ=lower_rank | guard_clear · instrumental_recording · LRCLIB=instrumental_recording, NetEase=instrumental_recording, QQ=instrumental_recording |
| itunes:1440935633 | ...Ready for It? (Karaoke Version) / Taylor Swift · 曲库 207.18s | backing | soda | guard_false_match · compatible_metadata · LRCLIB ...Ready For It? (Karaoke Version) / Taylor Swift · 207s · compatible_metadata · NetEase=lower_rank, QQ=lower_rank | guard_clear · instrumental_recording · LRCLIB=instrumental_recording, NetEase=instrumental_recording, QQ=instrumental_recording |
| itunes:1440935633 | ...Ready for It? (Karaoke Version) / Taylor Swift · 曲库 207.18s | backing | standard | guard_false_match · compatible_metadata · LRCLIB ...Ready For It? (Karaoke Version) / Taylor Swift · 207s · compatible_metadata · NetEase=lower_rank, QQ=lower_rank | guard_clear · instrumental_recording · LRCLIB=instrumental_recording, NetEase=instrumental_recording, QQ=instrumental_recording |
| itunes:1440935633 | Taylor Swift - ...Ready for It? (Karaoke Version) [4K] / Taylor Swift · 曲库 207.18s | backing | youtube | guard_false_match · compatible_metadata · NetEase ...Ready For It? (Karaoke Version) / Taylor Swift · 207.173s · compatible_metadata · QQ=lower_rank | guard_clear · instrumental_recording · NetEase=instrumental_recording, QQ=instrumental_recording |
| itunes:1440935642 | Look What You Made Me Do (Karaoke Version) / Taylor Swift · 曲库 211.202s | backing | domestic | guard_false_match · compatible_metadata · NetEase Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1440935642 | 03 - Look What You Made Me Do (Karaoke Version).m4a / Taylor Swift · 曲库 211.202s | backing | local_file | guard_false_match · compatible_metadata · NetEase Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1440935642 | Look What You Made Me Do (Karaoke Version) / Taylor Swift · 曲库 211.202s | backing | soda | guard_false_match · compatible_metadata · NetEase Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1440935642 | Look What You Made Me Do (Karaoke Version) / Taylor Swift · 曲库 211.202s | backing | standard | guard_false_match · compatible_metadata · NetEase Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1440935642 | Taylor Swift - Look What You Made Me Do (Karaoke Version) [4K] / Taylor Swift · 曲库 211.202s | backing | youtube | guard_false_match · compatible_metadata · NetEase Look What You Made Me Do (Karaoke Version) / Taylor Swift · 211.2s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1444418418 | Glad You Came (Karaoke Version) / The Wanted · 曲库 197.971s | backing | domestic | guard_false_match · compatible_metadata · NetEase Glad You Came (Karaoke version) / The Wanted · 197.996s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1444418418 | 03 - Glad You Came (Karaoke Version).m4a / The Wanted · 曲库 197.971s | backing | local_file | guard_false_match · compatible_metadata · NetEase Glad You Came (Karaoke version) / The Wanted · 197.996s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1444418418 | Glad You Came (Karaoke Version) / The Wanted · 曲库 197.971s | backing | soda | guard_false_match · compatible_metadata · NetEase Glad You Came (Karaoke version) / The Wanted · 197.996s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1444418418 | Glad You Came (Karaoke Version) / The Wanted · 曲库 197.971s | backing | standard | guard_false_match · compatible_metadata · NetEase Glad You Came (Karaoke version) / The Wanted · 197.996s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1444418418 | The Wanted - Glad You Came (Karaoke Version) [4K] / The Wanted · 曲库 197.971s | backing | youtube | guard_false_match · compatible_metadata · NetEase Glad You Came (Karaoke version) / The Wanted · 197.996s · compatible_metadata | guard_clear · instrumental_recording · NetEase=instrumental_recording |
| itunes:1707557181 | Cloud Generator / Tycho · 曲库 261.293s | instrumental | domestic | guard_false_match · compatible_metadata · Kugou Cloud Generator / Tycho · 261.328s · compatible_metadata · LRCMux=identity_ambiguous | guard_clear · rejected · Kugou=edge_only_transcript, LRCMux=edge_only_transcript |
| itunes:1707557181 | Tycho - Cloud Generator.mp3 /  · 曲库 261.293s | instrumental | local_file | guard_false_match · compatible_metadata · Kugou Cloud Generator / Tycho · 261.328s · compatible_metadata · LRCMux=identity_ambiguous | guard_clear · rejected · Kugou=edge_only_transcript, LRCMux=edge_only_transcript |
| itunes:1707557181 | Cloud Generator / Tycho · 曲库 261.293s | instrumental | soda | guard_false_match · compatible_metadata · Kugou Cloud Generator / Tycho · 261.328s · compatible_metadata · LRCMux=lower_rank | guard_clear · rejected · Kugou=edge_only_transcript, LRCMux=edge_only_transcript |
| itunes:1707557181 | Cloud Generator / Tycho · 曲库 261.293s | instrumental | standard | guard_false_match · compatible_metadata · Kugou Cloud Generator / Tycho · 261.328s · compatible_metadata · LRCMux=lower_rank | guard_clear · rejected · Kugou=edge_only_transcript, LRCMux=edge_only_transcript |
| itunes:1707557181 | Cloud Generator / Tycho - Topic · 曲库 261.293s | instrumental | youtube | guard_false_match · compatible_metadata · Kugou Cloud Generator / Tycho · 261.328s · compatible_metadata · LRCMux=lower_rank | guard_clear · rejected · Kugou=edge_only_transcript, LRCMux=edge_only_transcript |
| itunes:693573519 | Fix You (Live) (Lyrics) / Coldplay - Topic · 曲库 300.653s | live | youtube | guard_false_match · duration_over · Kugou Fix You (Live) / Coldplay · 318.458s · duration_over · LRCLIB=lower_rank, LRCMux=lower_rank, NetEase=lower_rank | guard_clear · rejected · Kugou=live_edition_duration_outlier, LRCLIB=live_edition_duration_outlier, LRCMux=resolver_metadata_unverified, NetEase=live_edition_duration_outlier |

### 基线 22 组待判定逐条复算

After 结果为 guard_unresolved 22。

| 录音 | 原型输入及曲库时长 | 类型 | 原型 | Before | After |
|---|---|---|---|---|---|
| itunes:1172628495 | Phil Hanley - Hallelujah (feat. Karaoke Version) (Official Video) / Phil Hanley · 曲库 259.33s | backing | youtube | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La / Nils Frahm · 曲库 191.031s | piano | domestic | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | 03 - La.m4a / Nils Frahm · 曲库 191.031s | piano | local_file | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La / Nils Frahm · 曲库 191.031s | piano | soda | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La / Nils Frahm · 曲库 191.031s | piano | standard | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La (Official Audio) / Nils Frahm · 曲库 191.031s | piano | youtube | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si / Nils Frahm · 曲库 203.469s | piano | domestic | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | 03 - Si.m4a / Nils Frahm · 曲库 203.469s | piano | local_file | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si / Nils Frahm · 曲库 203.469s | piano | soda | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si / Nils Frahm · 曲库 203.469s | piano | standard | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si (Official Audio) / Nils Frahm · 曲库 203.469s | piano | youtube | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1488023159 | 01. Ryuichi Sakamoto - Rain.flac /  · 曲库 220.556s | instrumental | local_file | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:1488023159 | Ryuichi Sakamoto - Rain [4K] / Ryuichi Sakamoto · 曲库 220.556s | instrumental | youtube | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:319136664 | Explosions In the Sky - Welcome, Ghosts (Official Video) / Explosions In the Sky · 曲库 343.812s | instrumental | youtube | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:481699735 | 01. God Is an Astronaut - A Deafening Distance.flac /  · 曲库 228.453s | instrumental | local_file | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:481699735 | A Deafening Distance / God Is an Astronaut · 曲库 228.453s | instrumental | soda | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:679251722 | Coastal Brake / Tycho · 曲库 334.129s | instrumental | soda | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:679251722 | Coastal Brake / Tycho · 曲库 334.129s | instrumental | standard | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:724436318 | 2/1 / Brian Eno · 曲库 534.213s | instrumental | domestic | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:724436318 | 01. Brian Eno - 2/1.flac /  · 曲库 534.213s | instrumental | local_file | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:724436318 | 2/1 / Brian Eno · 曲库 534.213s | instrumental | soda | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:724436318 | 2/1 / Brian Eno · 曲库 534.213s | instrumental | standard | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |

### After 守卫残余案例

逐条列出 After 的误配和待判定，含新出现的案例。

| 录音 | 原型输入及曲库时长 | 类型 | 原型 | Before | After |
|---|---|---|---|---|---|
| itunes:1172628495 | Phil Hanley - Hallelujah (feat. Karaoke Version) (Official Video) / Phil Hanley · 曲库 259.33s | backing | youtube | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La / Nils Frahm · 曲库 191.031s | piano | domestic | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | 03 - La.m4a / Nils Frahm · 曲库 191.031s | piano | local_file | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La / Nils Frahm · 曲库 191.031s | piano | soda | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La / Nils Frahm · 曲库 191.031s | piano | standard | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159335 | La (Official Audio) / Nils Frahm · 曲库 191.031s | piano | youtube | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si / Nils Frahm · 曲库 203.469s | piano | domestic | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | 03 - Si.m4a / Nils Frahm · 曲库 203.469s | piano | local_file | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si / Nils Frahm · 曲库 203.469s | piano | soda | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si / Nils Frahm · 曲库 203.469s | piano | standard | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1451159400 | Si (Official Audio) / Nils Frahm · 曲库 203.469s | piano | youtube | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:1488023159 | 01. Ryuichi Sakamoto - Rain.flac /  · 曲库 220.556s | instrumental | local_file | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:1488023159 | Ryuichi Sakamoto - Rain [4K] / Ryuichi Sakamoto · 曲库 220.556s | instrumental | youtube | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:319136664 | Explosions In the Sky - Welcome, Ghosts (Official Video) / Explosions In the Sky · 曲库 343.812s | instrumental | youtube | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · rejected · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:481699735 | 01. God Is an Astronaut - A Deafening Distance.flac /  · 曲库 228.453s | instrumental | local_file | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:481699735 | A Deafening Distance / God Is an Astronaut · 曲库 228.453s | instrumental | soda | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:679251722 | Coastal Brake / Tycho · 曲库 334.129s | instrumental | soda | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:679251722 | Coastal Brake / Tycho · 曲库 334.129s | instrumental | standard | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:724436318 | 2/1 / Brian Eno · 曲库 534.213s | instrumental | domestic | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |
| itunes:724436318 | 01. Brian Eno - 2/1.flac /  · 曲库 534.213s | instrumental | local_file | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:724436318 | 2/1 / Brian Eno · 曲库 534.213s | instrumental | soda | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response | guard_unresolved · no_candidates · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=empty, QQ=invalid_response |
| itunes:724436318 | 2/1 / Brian Eno · 曲库 534.213s | instrumental | standard | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response | guard_unresolved · instrumental_recording · NetEase=instrumental_recording · Kugou=empty, LRCLIB=empty, LRCMux=empty, NetEase=candidate, QQ=invalid_response |

## 九首守卫的冻结歌词核查

| 原始录音 | 基线误配组 | 冻结载荷证据 |
|---|---:|---|
| …Ready for It? (Karaoke Version) / Taylor Swift | 5 | LRCLIB 和网易云交付可跟唱的完整歌词，标题明确为 Karaoke 版。 |
| Look What You Made Me Do (Karaoke Version) / Taylor Swift | 5 | 网易云交付可跟唱的完整歌词，标题明确为 Karaoke 版。 |
| Glad You Came (Karaoke Version) / The Wanted | 5 | 网易云交付含逐字时轴的跟唱词，标题明确为 Karaoke 版。 |
| May Be / Yiruma | 4 | 网易云第一条时间戳明确署名 Kevin Hammond，后续为同名人声歌曲的正文和译文。 |
| On the Way / Yiruma | 2 | 网易云先给出 Yiruma 作曲署名，随后是 27 条中文配文，止于 125.172 秒。源录音长 276.133 秒。两个误配原型均未提供专辑，也无独立来源佐证。 |
| Dream a Little Dream of Me / Yiruma | 1 | 网易云交付人声录音的正文与译文，末条唱词为 158.790 秒。源候选时长 132.013 秒。 |
| Cloud Generator / Tycho | 5 | 酷狗 3 行署名和 10 行天气广播转录分布在首尾，中间空白超过 232 秒。LRCMux 复用酷狗的 10 行转录。 |
| Fix You (Live) / Coldplay | 1 | 曲库为 300.653 秒的 Live 2012。选中候选来自 318.458 秒的 iTunes Festival London 演出。 |
| Basket Case (Live) / Green Day | 1 | 曲库为 178.107 秒的 Bullet In a Bible。选中候选来自 196.198 秒的 Dookie 再版。 |

生产规则靠标题中的明确伴奏版本、文本署名、候选自身时长、时间轴覆盖和来源独立性判定。Live 候选与播放器报告时长通常需在 5 秒内。仅对短于播放器 8–22 秒的候选保留浏览器片尾例外。另一更短现场版本的解析元数据可以触发谨慎拦截，但该解析结果仍需独立佐证才能展示歌词。已验证的原生录音身份或 ISRC 保有优先权。同一歌词的两个包装来源不算独立。

翻译和分行比对要求曲目、歌手、版本和时长相容，同时以按序的原文精确匹配验证时间轴。仅在独立直连源之间尝试正文重排，原有时间轴冲突继续拦截。YouTube 时长优先比较独立直连证据。只有较短候选通过正常选择层后才采用该结果。冻结的 YouTube 原型统一注入了 15 秒时长漂移，黄金向量另含长候选有独立尾段唱词的反例。线上真实播放器时长的分布需要单独验证。

## 双端回归

macOS 四套歌词脚本和 `--full-self-test` 通过。时序脚本运行了 147 项，未提供可选的脱敏真实 YRC 样本。Windows 使用同一黄金向量，Core 和 Sources 可移植测试 69/69 通过。
