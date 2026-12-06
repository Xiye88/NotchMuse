# Changelog (NotchMuse for Windows)

> 本文件仅记录 Windows 客户端版本变更；macOS 端保持独立，不受下列改动影响。

## v0.9.2-test-r3 (2026-12-06) — 竞品架构对齐重写（未公开发布，内测构建）
### 播放时间轴与点击同步修复（解决网页版卡词 / 跳回 00:00）
- **新增 `PlaybackTimelineTracker`**（`NotchMuse.Core`）：
  - 清洗无效 `PlaybackRate`（如 Edge / 部分播放器上报 `0.0`），异常速率自动按 `1.0x` 推进，彻底解决「网页版识别到歌词但完全不流动」问题。
  - 引入 `LastUpdatedTime` 流逝补偿（`Position + (Now - LastUpdatedTime) * Rate`），对齐 `now-playing-service` 与 `TaskbarLyrics` 策略，并在 `1.2s` 阈值内防抖防回跳。
  - 识别冻结时间轴（如浏览器持续重复推送 `Position=0.02s`）并保护本地自推时钟不被覆盖回 `00:00`。
  - 统一点击歌词行逻辑为 `CommitProgressSeekAsync`；播放器不支持远端 seek（网页网易云 / 酷狗 / 兼容模式）时改为就地锚定本地时钟，立即从所点歌词处流畅向下滚动。
- **修复 SMTC 与桌面播放器仲裁**：不再让后台「已暂停」的浏览器 SMTC 会话阻塞前台「正在发声」的酷狗/网易云桌面端（`Playing SMTC > Playing 桌面端 > Paused SMTC > Paused 桌面端`）。

### 桌面端进度读取（UIA + 多设备 WASAPI）
- **新增 `DesktopProgressUiaProbe`**（`NotchMuse.Platform`）：后台 STA 线程轻量读取桌面播放器 UIA `ControlType.Text` 时间进度（支持 `MM:SS / MM:SS` 与分离双控件），为网易云桌面版免插件提供真实秒级进度与总时长。
- **增强 `WasapiAudioSessionProbe` & `DesktopWindowTitleParser`**：遍历全部活跃渲染音频设备（不再只盯默认设备），放宽子进程名匹配（`StartsWith`），并补齐酷狗跑马灯标题在 `"酷狗音乐"` 处所有循环拆分的还原。

### 国内歌词源与加权匹配兜底（对齐 `Lyricify` / `BetterLyrics`）
- **网易云音乐源 (`NetEaseSource` + `NetEaseEapiHelper`)**：新增 AES-128-ECB + MD5 `EAPI` (`interface.music.163.com/eapi/cloudsearch/pc`) 主通道，失败自动回退 `api/search/get/web`，并兼容 `ar`/`artists`、`dt`/`duration` 字段。
- **QQ 音乐源 (`QqSource`)**：优先切换至 `u6.y.qq.com` Mobile 接口（`ct=11`），清理 `<em>` 高亮标签并展开 `grp` 同曲版本，自动回退 Desktop 接口，支持 `trans` 双语翻译解析。
- **汽水音乐源 (`SodaSource`)**：从失效的 `/luna/pc/search/track` 迁移至 Android `/luna/search/track` + H5 `seo_track` 接口。
- **酷狗音乐源 (`KugouSource`)**：增加简繁/去歌手备用检索并保留官方推荐歌词优先。
- **新增 `BestEffortLyricsMatcher` & 候选词「换词」**：保留严格双源验证用于回归基准的同时，为 Windows 实际播放路径提供加权模糊兜底（支持单源/网页 `unknown` 平台直接出词，国内 3 源就绪后不死等海外源超时）；底部播放栏新增「换词 ▾」按钮，支持手动切换候选版本并按曲目记忆。

---

## v0.9.2-test-r2 (2026-12-05, `f4ad987`) — 实测诊断定向修复
- 修复网易云翻唱覆盖 `originSongSimpleData` 导致正版同归误杀。
- 补充酷狗滚动窗口标题在 `"酷狗音乐"` 中段截断场景的还原，多进程音频名按进程名兜底判定播放状态。
- 切歌时重置 `lastMatchedTrackDuration` 与清空旧歌词列表，防止酷狗切歌后旧歌词冻结残留。
- 允许 `auto` 模式下具备非空歌手的浏览器媒体会话直接识别；放宽无真实时长桌面端的多专辑经典曲目平局剔除与酷狗 `ugc` 排序。

---

## v0.9.2-test-r1 (2026-12-05, `3b45c7b`) — Windows 播放回退与诊断首轮
- 新增 Windows Store 版网易云 AUMID 与网页端平台/标题清洗规则。
- 新增 `WasapiAudioSessionProbe` 与 `DesktopWindowFallbackProbe`（支持网易云、酷狗、QQ、酷我桌面端窗口标题识别与无时长估算）。
- 新增「复制播放诊断」按钮与歌词加载中胶囊提示；支持严格校验下的无歌手歌名+时长安全匹配。

---

## v0.9.1 & v0.9.0
- v0.9.0 / v0.9.1：Vinyl Studio WPF 架构、Win11 任务栏嵌入 / 顶部悬浮岛 / 自由悬浮三模式、6 源歌词并发与严格双源校验。
