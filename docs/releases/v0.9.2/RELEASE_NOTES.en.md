# NotchMuse v0.9.2 (macOS Build 112 · Windows 0.9.2)

> English first · 中文说明在下方

**Cross-platform Batch 3 (+391 hits) lyrics precision upgrade, Windows multi-line sweep fix, NetEase multi-endpoint search & SMTC setup guidance, Soda Music live fallback, and 30-second event diagnostics.**

## Highlights

### 1. Cross-Platform Lyrics Precision Upgrade (macOS & Windows)
- **+391 Vocal Matches on 4,000-Track Batch 3 Benchmark**: Stripping trailing redundant artist suffixes when they duplicate the artist field recovered **391** additional vocal hits with zero regressions across all 36,000+ Batch 1 & Batch 2 replays.
- **Expanded Instrumental Guards & Timeline Protection**: Extended explicit `Minus One` guards across track titles and album names, and corroborated clean lyric timelines over damaged timestamps.

### 2. Windows Playback, Lyrics Alignment & Domestic Player Fixes
- **Core Parity & Cross-Platform Diff Suite**: Aligned 9 core matcher, sanitizer, parser, and ranking behaviors with macOS, locked in by a shared cross-platform differential test suite.
- **Reading-Order Multi-Line Sweep Fix**: Wrapped long lyric lines now sweep smoothly from the first visual line to the second in reading order instead of highlighting both lines together.
- **NetEase Cloud Music Support & Onboarding**: Added controlled unknown-duration matching, fixed zero-duration slider fill, added a 3-endpoint search fallback (`search/get` → `cloudsearch/pc` → `search/get/web`), added read-only timeline seek protection, and added an in-app **Enable SMTC** alert banner across both Display and Lyrics stages (`Settings → System → Enable SMTC`).
- **Soda Music Fallbacks & 30s Diagnostics**: Added static plain-lyrics fallback plus read-only taskbar live-lyric capture (filtering out Chromium host labels such as `Chrome Legacy Window`), alongside 30-second diagnostic event recording in Settings.

## Downloads & Verification

- **macOS 14+ (Apple Silicon)**: `NotchMuse.dmg` (`6.9 MB`, SHA-256: `e25fa385873b8d29f5ab4d31b6432ee436ec5c5525f6a4e6bd417e70e86bc46d`; existing Mac users on v0.8.2–v0.9.1 receive this update automatically via Sparkle)
- **Windows 11/10 (x64 Installer — Recommended)**: `NotchMuse-Windows-Setup.exe`
- **Windows 11/10 (x64 Portable)**: `NotchMuse-Windows-win-x64-portable.zip`
- **CDN Mirror**: [`https://dl.notchmuse.com/latest/`](https://dl.notchmuse.com/latest/SHA256SUMS.txt) (`SHA256SUMS` / `SHA256SUMS.txt` published alongside every asset)

---

# NotchMuse v0.9.2 中文更新说明（macOS Build 112 · Windows 0.9.2）

**Mac 与 Windows 双端同步合入 Batch 3（+391 首命中）词曲精准度优化，全面重修 Windows 多行扫词动画、网易云搜词回退与「开启 SMTC」引导，并加入汽水实时歌词兜底与 30 秒诊断录制。**

## 核心更新内容

### 1. Mac & Windows 双端词曲精准度同步升级
- **Batch 3 新增 +391 组人声命中**：在标题末尾剥离与独立歌手字段重复的冗余署名尾缀，在 Batch 1 与 Batch 2 零回退前提下追回 **391 组**有效人声歌词。
- **伴奏守卫与时轴保护扩展**：将 `Minus One` 显式伴奏守卫从曲名拓展至专辑字段，并在同录音候选中优先采用完整干净的多方时间轴。

### 2. Windows 端核心规则对齐与国产播放器专项修复
- **双端核心对齐与差分回归**：与 macOS 对齐 9 项核心搜词、清洗、解析、容差与排序逻辑，并纳入跨平台共享回归检验。
- **修复多行歌词同时高亮**：自动换行的长句改为按阅读顺序先扫第一行、再扫第二行，不再整段同步掠过。
- **网易云桌面端搜词与 SMTC 醒目引导**：新增无时长受控匹配与零时长进度条归零显示、升级网易云三端点回退搜词、锁定无进度控制授权时的误触跳转，并在检测到网易云运行但未连通 SMTC 时于「歌词」与「显示」页展示醒目红框引导（右上角「设置 → 系统 → 开启 SMTC」）。
- **汽水音乐兜底与 30 秒诊断**：加入完整纯文本歌词静态兜底与任务栏只读实时歌词兜底（拦截 `Chrome Legacy Window` 等内部宿主类名），并在设置页新增一键录制 30 秒事件诊断功能。

## 社区交流与反馈
- **QQ 用户交流群**：`1137981671`（[点击直达加群](https://qm.qq.com/q/J6W0oSPtu0)）
- **反馈邮箱**：[support@notchmuse.com](mailto:support@notchmuse.com)
