# NotchMuse v0.9.1 (macOS Build 111 · Windows 0.9.1)

> English first · 中文说明在下方

**A quality, reliability, and Windows packaging upgrade — 0/2,549 guard false positives across Batch 1 + Batch 2, slimmed Windows Installer + Portable `.zip`, global download CDN, and privacy-safe opt-out crash reporting.**

## Highlights

### 1. Lyrics Engine Precision & Guard Fixes (4,000-Track Batch 2 Stress Test)
- **0 / 2,549 Instrumental & Non-Vocal False Positives**: Closed the remaining `Instrumental with Background Vocals` / `BGV` edge case across both macOS and Windows — **0 false positives** across all 1,000 Batch 1 guards and 1,549 decidable Batch 2 guards (instrumentals, Lo-Fi, white noise/ASMR, podcasts, and soundtracks).
- **Zero Regression Across 18,000 Batch 1 Replays**: Retained **15,423 / 17,000 (90.72%)** Batch 1 vocal matches and all **103** live-recording hits bit-for-bit, while recovering additional Batch 2 tracks via preserved CV/featured-artist search attribution and stricter same-recording LRCLIB fallbacks.
- **Timeline Reversal Protection**: Reduced timeline reversal/overlap quality alerts (`29 → 25`) by preferring clean same-recording lyric timelines over broken timestamps.

### 2. Windows Installer, Slimmed Build & Global CDN (`dl.notchmuse.com`)
- **Dual Windows Packaging (`~11 MB` smaller)**: Removed the legacy WinForms runtime dependency via native Win32 desktop interop and stripped unused symbols/satellites, shipping both a standard **`NotchMuse-Windows-Setup.exe`** installer and a zero-install **`NotchMuse-Windows-win-x64-portable.zip`** (~64–65 MB) that avoids raw naked-`.exe` browser blocks.
- **Global Download CDN (`dl.notchmuse.com`)**: Cloudflare-cached edge mirror in front of our primary origin with full HTTP `Range` resume support for fast, reliable downloads alongside GitHub Releases.
- **Windows In-App Updater**: Updated release asset resolution to prefer `NotchMuse-Windows-Setup.exe` and cleanly support both portable `.zip` and `.exe` packages.

### 3. Privacy-First Reliability & Opt-Out Diagnostics
- **SDK-Free Crash Reporting (Mac & Windows)**: Captures fatal signals/unhandled exceptions locally with automatic user home-directory path redaction and sends crash stacks strictly through NotchMuse's first-party `/t/crash/` relay (toggle off anytime in **Settings → General → Anonymous Usage Analytics**).
- **Windows Usage Analytics Parity**: Added the same lightweight, SDK-free anonymous telemetry & **General** opt-out switch already available on macOS (never collects song titles, artists, or audio).

## Downloads & Verification

- **macOS 14+ (Apple Silicon)**: `NotchMuse.dmg` (`6.9 MB`, SHA-256: `b0bb1c5fc3d5fe19d7caeeaff6891399aee61d9c85d1f29aab4a3801c659fad7`; existing Mac users on v0.8.2–v0.9.0 receive this update automatically via Sparkle)
- **Windows 11/10 (x64 Installer — Recommended)**: `NotchMuse-Windows-Setup.exe` (`65 MB`, SHA-256: `234560fac60ec1de5c37e40bc8b07ee3fb24dc8c1b5015f2b2ef1b09a6d21d15`)
- **Windows 11/10 (x64 Portable)**: `NotchMuse-Windows-win-x64-portable.zip` (`64 MB`, SHA-256: `a52458c52652e84ffea08c8133865b05a444158dd21f49eeb4f73b04a1dde058`)
- **CDN Mirror**: [`https://dl.notchmuse.com/latest/`](https://dl.notchmuse.com/latest/SHA256SUMS.txt) (`SHA256SUMS.txt` published alongside every asset)

---

# NotchMuse v0.9.1 中文更新说明（macOS Build 111 · Windows 0.9.1）

**一次面向精准度、稳定性与 Windows 分发体验的全面升级 —— Batch 1 + Batch 2 合计 2,549 条守卫曲目实现 `0` 误配，Windows 同步提供瘦身安装版与 `.zip` 便携包，上线全球加速下载镜像，并补齐可随时关闭的双端零 SDK 崩溃收集。**

## 核心更新内容

### 1. 歌词引擎 4,000 首极端曲库质检与守卫加固
- **2,549 条守卫曲目 0 误配**：Mac 与 Windows 双端同步修补了 `Instrumental with Background Vocals` / `BGV` 伴奏含和声版拦截规则——Batch 1（1,000 首）与 Batch 2（1,549 首可判定守卫，涵盖伴奏、Lo-Fi、白噪音/ASMR、播客与影视原声配乐）实现 **0 误配**。
- **18,000 组 Batch 1 基线零回退**：完整保留 **15,423 / 17,000（90.72%）** 人声命中与全部 **103** 条 Live 录音正配；同时修复 CV/客演发行署名检索与更严格的同录音 LRCLIB 回退，恢复更多复杂曲目。
- **坏时轴保护**：在同层级、同录音候选中自动优先完整正常时轴、避开时间戳倒退或重叠的歌词源，质量告警由 **29 → 25**。

### 2. Windows 安装版、体积极简瘦身与全球 CDN 下载镜像（`dl.notchmuse.com`）
- **双形态分发 + 体积缩小约 11 MB**：移除遗留 WinForms 运行时依赖改用原生 Win32 桌面调用，并剔除冗余调试符号与无关语言包；现同时提供标准安装版 **`NotchMuse-Windows-Setup.exe`** 与免安装 **`NotchMuse-Windows-win-x64-portable.zip`**（约 64–65 MB），避免裸 `.exe` 在浏览器下载时被误拦。
- **全球 CDN 加速下载**：上线由 Cloudflare 边缘节点缓存的 `dl.notchmuse.com` 镜像并支持完整 HTTP `Range` 断点续传，与 GitHub Releases 互为备份。
- **Windows 应用内更新适配**：更新器现优先匹配 `NotchMuse-Windows-Setup.exe`，并同步兼容 `.zip` 与 `.exe` 便携包。

### 3. 隐私优先的稳定性保障与可控统计
- **双端零 SDK 崩溃收集**：Mac 与 Windows 均本地捕获致命崩溃信号与未处理异常，自动脱敏本机用户目录路径后仅经由 NotchMuse 自有一方中继 `/t/crash/` 上报；在 **设置 → 通用 → 匿名使用统计** 关闭后立即停止一切事件与崩溃上报。
- **Windows 端匿名统计对齐**：为 Windows 补齐与 macOS 一致的轻量匿名活跃与功能使用统计（同样配备通用总开关，绝不收集歌名、歌手或音频内容）。

## 下载与 SHA-256 校验

- **macOS 14+（Apple 芯片）**：`NotchMuse.dmg`（`6.9 MB`，SHA-256：`b0bb1c5fc3d5fe19d7caeeaff6891399aee61d9c85d1f29aab4a3801c659fad7`；v0.8.2–v0.9.0 老用户可通过应用内 Sparkle 自动更新升级）
- **Windows 11/10（x64 标准安装版，推荐）**：`NotchMuse-Windows-Setup.exe`（`65 MB`，SHA-256：`234560fac60ec1de5c37e40bc8b07ee3fb24dc8c1b5015f2b2ef1b09a6d21d15`）
- **Windows 11/10（x64 绿色便携压缩包）**：`NotchMuse-Windows-win-x64-portable.zip`（`64 MB`，SHA-256：`a52458c52652e84ffea08c8133865b05a444158dd21f49eeb4f73b04a1dde058`）
- **CDN 镜像与校验清单**：[`https://dl.notchmuse.com/latest/SHA256SUMS.txt`](https://dl.notchmuse.com/latest/SHA256SUMS.txt)

## 社区交流与反馈 · Community & Contact

- **QQ 用户交流群 / QQ User Group**：`1137981671`（[点击加入 / Join Group](https://qm.qq.com/q/J6W0oSPtu0)）
- **反馈与合作 / Feedback & Collaboration**：[support@notchmuse.com](mailto:support@notchmuse.com)
- **官方网站 / Website**：[https://notchmuse.com/](https://notchmuse.com/)
