# Changelog

## 0.9.4 — macOS Build 114 / Windows 0.9.4

**Released 2026-12-24; Windows NetEase 3.x matching breakthrough & resilient HTTP networking, bilingual in-app Feedback on macOS & Windows, and VPN-free Windows updates.**

- Windows NetEase 3.x breakthrough: added read-only `.idx`/`.uc` cache & `webdb.dat` SQLite track resolution to recover real song IDs and durations when SMTC reports `00:00`, plus IPv4-first resilient direct/proxy HTTP routing to eliminate proxy timeouts.
- Windows playback polish: loaded SMTC artwork asynchronously, removed startup lead overshoot, added startup grace period before idle SMTC banners, and locked NetEase progress bar to read-only with a clear dismissible notice while keeping full two-way sync for Soda Music, Spotify, and QQ Music.
- In-app Feedback (macOS & Windows): added a prominent bilingual **Send Feedback** entry above the bottom-left version banner on both platforms with categorized issue reporting and optional version/player diagnostics.
- Direct Windows updates: switched update checks to `notchmuse.com/announcements.json` and direct installer downloads via `dl.notchmuse.com/latest/NotchMuse-Windows-Setup.exe` (GitHub fallback retained).
- [Bilingual release notes](docs/releases/v0.9.4/RELEASE_NOTES.en.md).

## 0.9.3 — macOS Build 113 / Windows 0.9.3

**Released 2026-12-20; Studio dual-column UI & 60 FPS word sweep, Manual Lyrics Match & per-track offset, instant Soda Music official KRC, and AMLL word-timed catalog.**

- Studio UI & 60 FPS sweep (macOS & Windows): upgraded to centered dual-column Studio layout with reliable track-switch artwork refresh, compact responsive transport dock, and fixed sustained long-note sweep redraw starvation.
- Manual Lyrics Match & timing offset (macOS & Windows): added multi-source search with live synced preview, per-track offset tuning (`±0.1s` / `±0.5s`), local `.lrc` import, and opt-out anonymous mapping contribution.
- Soda Music deep integration: added official word-timed KRC support on both macOS and Windows with sub-second track-switch fast path, plus single-click progress bar seeking on Windows.
- AMLL word-timed catalog & stability: integrated the CC0-licensed `amll-ttml-db` lyrics source on both platforms, merged Batch 3 Stage 2 quality refinements, reduced Windows idle CPU usage, and localized lyric source labels in Chinese UI.
- [Bilingual release notes](docs/releases/v0.9.3/RELEASE_NOTES.en.md).

## 0.9.2 — macOS Build 112 / Windows 0.9.2

**Released 2026-12-12; Batch 3 (+391) cross-platform lyrics precision upgrade, Windows NetEase & Soda Music compatibility overhaul, and built-in SMTC onboarding & diagnostics.**

- Cross-platform lyrics precision (macOS & Windows): recovered **+391** vocal hits on the 4,000-track Batch 3 benchmark via trailing artist-credit trimming without regressions on Batch 1 or Batch 2, expanded explicit `Minus One` title/album instrumental guards (`127 → 118` flagged items), and added corroborated clean-timeline fallback.
- Windows lyrics & player compatibility: aligned 9 core matcher/sanitizer/parser/ranking rules with macOS (verified via cross-platform differential tests), fixed multi-line reading-order sweep highlighting, added controlled unknown-duration matching and zero-duration slider lock, added NetEase multi-endpoint search fallback (`search/get` → `cloudsearch/pc` → `search/get/web`), added NetEase SMTC setup guide across Display & Lyrics stages, and added Soda Music plain-lyrics & UIA live-lyric fallback (filtering `Chrome Legacy Window` host labels).
- Windows diagnostics: added 30-second event recording and one-click diagnostic copy under Settings.
- [Bilingual release notes](docs/releases/v0.9.2/RELEASE_NOTES.en.md).

## 0.9.1 — macOS Build 111 / Windows 0.9.1

**Released 2026-12-05; Batch 2 4,000-track guard & timeline fixes, slimmed Windows Setup/Portable `.zip`, global CDN, and opt-out crash reporting.**

- Lyrics precision & guard fixes across macOS & Windows: blocked `Instrumental with Background Vocals` false positives (`0/1,549` Batch 2 guards, `0/2,549` combined), preserved CV/featured attribution, added strict same-recording LRCLIB fallbacks, reduced timeline quality alerts (`29 → 25`), and maintained 100% Batch 1 baseline (`15,423/17,000`).
- Windows upgrades: removed WinForms dependency via native Win32 interop (~11 MB smaller), shipping `NotchMuse-Windows-Setup.exe` and `NotchMuse-Windows-win-x64-portable.zip`, plus updater asset preference and SDK-free anonymous analytics with General opt-out.
- Reliability & web platform: added SDK-free, path-redacted crash reporting relayed via first-party `/t/crash/`, Cloudflare-cached `dl.notchmuse.com` download mirror, and bilingual Lyrics Translator + Song Finder web tools (`notchmuse.com/tools/`).
- [Bilingual release notes](docs/releases/v0.9.1/RELEASE_NOTES.en.md).

## 0.9.0 — macOS Build 110 / Windows 0.9.0

**Released 2026-11-28; Vinyl Studio UI, official Windows 11/10 release, and 800-song × 7-platform lyrics precision upgrade.**

- Added Vinyl Studio rotating album-cover workbench, immersive full-song lyrics stage with single-click seek, 3-template Lyrics Share Cards, and official Windows 11/10 companion edition.
- Crushed instrumental false positives across 7 platforms (`32.5% → 0.0%`, `0/280`) and lifted core studio accuracy above 95%–96%.
- Added English and Simplified Chinese online web tools (Lyrics Downloader, Lyrics Card Generator, Lyrics Translator, Song Finder) and privacy-safe opt-out anonymous macOS usage analytics. [English release notes](docs/releases/v0.9.0/RELEASE_NOTES.en.md).

## 0.8.3 — Build 81

**Released 2026-11-20; major lyrics stability upgrade, startup auto-updates, and in-app release announcements.**

- Major lyrics matching upgrade: 4-platform 100-track benchmark hit rate improved to 90% across Apple Music (43% → 90%), Spotify (58% → 90%), NetEase generic pipeline (43% → 90%), and Soda Music (43% → 90%).
- Restored Kugou word-by-word KRC & QQ Music Smartbox search pipelines; parsed Enhanced LRC (`<mm:ss.xxx>`) inline word timestamps cleanly; fixed Traditional/Simplified Chinese, bilingual/K-pop artist aliases, `(with ...)` duets, parenthetical/OST subtitles, numeral albums, and QQ empty-album same-platform matching.
- Added quiet startup update checks with an independent Auto-Install Updates toggle in Settings.
- Added dismissible in-app release announcement banner in Settings & unread menu bar notification item, plus Notch frosted-glass vibrancy and Free Floating pill toolbar readability polish.
- Interactive language-aware Sparkle release notes (EN/ZH toggle) & WeChat user feedback group QR. [Release notes (EN & ZH)](docs/releases/v0.8.3/NotchMuse.md).

## 0.8.2 — Build70

**Released 2026-11-10; in-app update delivery enabled.**

- Add a draggable lyric frame with saved positions, screen-bound recovery, horizontal/vertical layouts and accessible lock, click-through and toolbar controls.
- Follow genuine word/line endings and hold completed highlighting until the next line; show the whole line statically when genuine timing is unavailable.
- Preserve valid NetEase timing across malformed rows and mixed-quality documents without relaxing recording identity checks.
- Clarify update status and connection-error retry feedback.
- macOS 14+ / Apple Silicon; ad-hoc signed, without Developer ID signing or notarization. The official signed Sparkle feed offers Build70. Actual47/61→70 installation/relaunch and automatic notification were verified; installation requires user confirmation. [English release notes](docs/releases/v0.8.2/RELEASE_NOTES.en.md) · [中文发布说明](docs/releases/v0.8.2/RELEASE_NOTES.zh-CN.md).

## 0.8.1 — Build61

- Improve Spotify lyric recall with public recording identity, complete artist evidence and bounded request recovery; no Premium or user API key required.
- Preserve wrong-song/version and timeline protections while normalizing multi-artist metadata and retaining identity provenance.
- Validate NetEase native identity against fresh playback ownership and resume state; prevent stale lyrics after track/player changes.
- Distinguish Searching, Timeout, network failure and No Lyrics. Production includes the validated lyric capabilities; Preview diagnostics and shadow service stay disabled.
- Distribute an ad-hoc signed, non-notarized Apple silicon package for macOS14+. This release requires manual installation; the official Sparkle feed stays at Build47 pending real updater install/recovery validation.
- Independent clean-Mac first installation has not been verified. [Release notes (English)](docs/releases/v0.8.1/RELEASE_NOTES.en.md) · [中文发布说明](docs/releases/v0.8.1/RELEASE_NOTES.zh-CN.md).


## 0.8.0 - 2026-10-04

- In-app Sparkle updates with signed packages, release notes, installation and relaunch; manual checks work independently of automatic checking.
- Persisted System/Light/Dark appearance for Settings and Support, stable Settings window frame, and compact Support cards.
- Launch at Login preserves existing preferences; new stable installs default ON. Dock/menu bar visibility and Settings reopening controls.
- Five supported players, Status Bar lyrics, four overlay positions, custom width, solid/gradient colors and background controls.
- English and Simplified Chinese; historical release notes and completed handoffs archived without deleting history.
- Users of Beta 3 or earlier need a one-time manual installation. Ad-hoc signing remains separate from release status; Apple notarization is not configured.

## Historical Candidate Checkpoints

The following checkpoints record development history, not the current public status.

### Final Preview Corrections - 2026-10-03

- Add persisted System/Light/Dark app appearance, including Support and adaptive Settings surfaces, without changing lyric colors or backgrounds.
- Enable Preview Launch at Login, preserve existing choices, and apply the Stable fresh-install default before other startup preferences are written.
- Fix document sizing that changed the Settings window width; preserve manual frame on page switches and restore it across launches.
- Keep the local-only staged appcast available through a loopback launchd service; add update lifecycle diagnostics and idle hiding after programmatic scrolling.
- Build 48 is prepared locally; running Preview is Build 46 awaiting staged 47 final install/relaunch. These changes are not publicly released. Accepted WeChat QR and stable Build 38 remain unchanged.

### v0.8.0 Final Preview Gate - 2026-10-03

- Build 45 Preview standardizes Settings scrolling, shortens the Dock label, keeps manual Sparkle checks available when automatic checks are off, and displays a pixel-preserving cropped WeChat payment QR alongside aligned USDT cards. No stable installation or public release changed.

### v0.8.0 Productization Candidate - 2026-10-03

- Preview Build 43 adds Dock/menu visibility controls and recovery, Cmd+Q handling, compact Support cards, Sidebar B polish and the selected bilingual slogan. The stable public installation is unchanged.
- Prepared formal v0.8.0 README and website copy on the development branch; archived historical release notes and completed handoffs. No public documentation or release was changed.
- Local signed Sparkle staged update passed discovery, release notes, download, install and signature verification, but automatic relaunch was not observed; full update E2E remains open. NetEase short playback metadata passed; five-player visible-lyrics smoke and final Product Owner acceptance remain open.

### v0.8.0 Preview Candidate - 2026-10-02

- Local Build 40 added an isolated Preview app, Settings-on-launch/Dock activation, clickable Live Preview cards, optional Sparkle update checks, and a Support page with verified payment QR payloads. Build 41 restores the four Product Owner-confirmed EVM networks, sharpens QR rendering, and shortens two clipped Settings labels.
- Debug/Release builds and local self-tests passed before the Build 41 edit. Build 40 main-window/Support GUI smoke passed; five-player smoke, signed staged updater, Build 41 GUI, and Product Owner acceptance remain open. No public release or website/feed switch has occurred; Beta 3 remains current.

## Beta 3 Release Approval - 2026-09-27

- Product Owner accepted Candidate Build 38 and authorized GitHub sync/publication.
- Target: v0.8.0-beta.3, Build 38; implementation commit `1b2d191`.
- Added four anchored lyric positions, 12 solid and 10 gradient presets, labeled custom colors; fixed Notch solid-color rendering and background opacity controls.
- Debug/Release builds, full self-tests and Settings interaction checks passed; user GUI acceptance PASS.
- GitHub main source SHA `149e75f001e8fbe70a489a0e0fc0d797877c0c5e`; CI run `36328894758` PASS. Beta 3 prerelease: https://github.com/Xiye88/NotchMuse/releases/tag/v0.8.0-beta.3
- Public DMG: https://github.com/Xiye88/NotchMuse/releases/download/v0.8.0-beta.3/NotchMuse.dmg; SHA-256 `5f8e8c2a487d31bae69bc230a22bf17c3fe0f8c05a515732ce20e51117397cee`. Public download matches locally verified DMG.
- Website: https://notchmuse.com and https://www.notchmuse.com each verified with three Beta 3 download links. The former Beta 2 index is backed up on the origin. Earlier candidate/Beta 2 sections below are historical.
- Ad-hoc signing remains; no notarization. Stable local installation remains untouched.


## Historical Public Beta 2 — 2026-09-26

- Public Beta: **v0.8.0-beta.2**, build **31**; published as a prerelease with Product Owner approval.
- Release tag / binary source: `v0.8.0-beta.2` / `c606f185efb114a3d7a1fac78eafc5e925bc9b01`.
- Release: https://github.com/Xiye88/NotchMuse/releases/tag/v0.8.0-beta.2
- Download: https://github.com/Xiye88/NotchMuse/releases/download/v0.8.0-beta.2/NotchMuse.dmg
- DMG SHA-256: `1017d81bc80d15244fef3f3ff1d1988d8430c619ce8394cd4ec3e480c00d3e68`.
- Changes: music-themed installer layout, bilingual first-open guide, Privacy & Security navigation shortcut, pinned CI packaging tooling.
- App runtime source is unchanged from Beta 1; no player, Matcher, or provider priority changes.
- Architecture / signing: arm64, ad-hoc, not notarized; macOS 14+. Shortcut does not bypass Gatekeeper or approve the app.
- Release build, packaged full self-test, signature, DMG integrity, mounted files, public download checksum and attachment filename: PASS.
- Source CI: `36245300979`, PASS. Beta 1 assets preserved.
- Five-player/Settings short smoke and NetEase 7–8 hour stability remain prior Product Owner MANUAL PASS; not newly repeated for this packaging-only release.
- Website: VERIFIED, deployment `20260926-08`; apex/www serve three fixed Beta 2 download links, bilingual first-open guidance, and HTML no-cache headers.
- Remaining risks: cross-macOS/download-quarantine shortcut behavior and clean-device onboarding need broader beta feedback; latest Finder visual capture unavailable through CUA.
- Local installed app was not replaced in this release task; Product Owner controls the download/install test.
- Further sync/publication requires a new explicit approval. Freeze feature/Matcher/provider expansion.

All older candidate/build/pending-release sections below are historical and are superseded by this block.


## 0.8.0 - Unreleased

### Added

- Redesigned Settings with native section navigation, live display previews,
  appearance presets, and per-section defaults
- Added NetEase Cloud Music through the bundled MediaRemote bridge
- Added Auto Detect as the recommended default for Spotify, Apple Music, and
  NetEase, while retaining explicit player selection
- Added configurable stopped-player behavior: hide lyrics by default or keep
  the final lyric paused
- Added a Notch background toggle with Orange, Black, White, Soft Gray, Blue,
  and Custom colors, plus the Hide on Hover toggle
- Added safe-clamped Status Bar horizontal offset and connected custom width to
  both the live preview and runtime lyric lanes
- Added a persistent custom lyric color alongside the existing color presets

### Fixed

- Reduced Settings window sizing constraints and made cards resize with the window
- Localized preview samples in English and Simplified Chinese and aligned
  previews with transparent notch lyrics, background options, and display mode

- Restored and regression-tested the complete four-item player Settings list
- Stopped lyric progress and marquee movement while playback is paused
- Cleared old lyrics when the active player or native track identity changes
- Prevented an older asynchronous lyrics response from replacing a newer track
- Selected Auto players from fresh playback evidence instead of app-open state
- Rejected stale NetEase bridge results and out-of-order metadata events
- Handled NetEase track changes that reuse a native media identifier
- Expired frozen NetEase playback when bridge refreshes stop succeeding
- Refreshed NetEase playback position every second so lyric timing follows seeks sooner
- Made font size, animation speed, opacity, and Custom Width directly editable
  with bounded numeric input
- Applied Custom Width down to the documented 180-point minimum

### Validation

- Local `0.8.0` build `21` passes Debug/Release self-tests, deep code-signature
  verification, localization parity, and DMG verification
- Installed `/Applications/NotchMuse.app` was updated from build 18 to 21;
  its executable checksum matches the verified main build. NetEase playback,
  transport, seek, Auto Detect, and visible lyrics passed a short smoke check
- Product Owner opened installed build 21 and confirmed the redesigned
  Settings sidebar, Live Preview, card layout, and presets: GUI PASS
- Redesigned Settings passed real-window English and Simplified Chinese GUI
  smoke, section navigation, preview isolation, and branch CI `36213755351`
- Product Owner confirms build 18 seek forward/back and final GUI gates PASS; the
  60-minute continuous-playback soak passed with one app/watchdog/Perl helper
  each and no crash/restart/orphan
- Real Apple Music, Spotify, simultaneous-player Auto handoff, four-player
  Settings, numeric Enter, and all five width modes passed focused QA
- Six lyric-color choices, Blue/Custom selection, and native macOS color panel
  opening passed direct Settings QA
- Candidate is FROZEN / READY FOR RELEASE REVIEW. Ad-hoc signing/Gatekeeper and
  clean-new-user distribution risks remain for review; no v0.8 public release
  has been made
- Final Engineering established Swift package tests and macOS CI, organized
  source responsibilities, refreshed bilingual documentation, and standardized
  build 19 artifact metadata/checksums without changing player, Matcher,
  Provider ordering, or Settings behavior

### Notes

- Production Matcher behavior and Provider order are unchanged
- The current candidate is an ad-hoc signed arm64 beta; Developer ID signing,
  notarization, and stapling are absent

## 0.6.1 - 2026-08-30

### Fixed

- Prevented a transient Apple Music track change from being reported as an
  Automation permission error

### Validation

- Passed Apple Music and Spotify network recovery checks without stale lyrics
- Passed Apple Music and Spotify sleep/wake recovery checks in Status Bar and
  Notch modes

### Notes

- Production Matcher behavior and Provider order are unchanged
- This remains an ad-hoc signed Apple Silicon beta for macOS 14 or later

## 0.6.0 - 2026-08-17

### Added

- Added Apple Music as a selectable music player alongside Spotify
- Added bilingual player status, permission recovery guidance, and lyrics issue reporting

### Changed

- Routed Spotify and Apple Music through a shared player adapter without changing lyrics matching
- Kept Spotify as the default player for existing users

### Fixed

- Cleared stale lyrics when the selected player stops, exits, or loses Automation permission
- Isolated English self-test assertions from the selected app language

### Notes

- Production Matcher scores, thresholds, Provider order, retry, and normalization are unchanged
- The release remains an unsigned Apple Silicon beta for macOS 14 or later

## 0.3.1 - 2026-07-26

### Added

- Added DEBUG-only matcher decision logging for local failure analysis
- Added official Status Bar Mode and Notch Mode demo videos

### Changed

- Long lyrics now scroll left once, stop at the maximum offset, and reset for
  the next line
- Replaced Pause Lyrics with clearer Hide Lyrics and Show Lyrics actions
- Kept Spotify polling active while lyrics are hidden so showing lyrics resumes
  at the current song position

### Fixed

- Made the Notch and overlay lyrics window click-through during normal use
- Removed the incompatible Hide on Hover setting

### Notes

- Production matching scores, thresholds, provider order, and retry behavior
  are unchanged
- The release remains an unsigned Apple Silicon beta for macOS 14 or later

## 0.3.0-beta - 2026-07-18

### Changed

- Prepared the app for a GitHub Beta Release Candidate
- Updated release build defaults to version `0.3.0-beta`
- Expanded README installation, Gatekeeper, platform, and screenshot guidance
- Tightened the release checklist for DMG, signing, notarization, and manual UX validation

## 0.2.2-beta - 2026-07-16

### Added

- Soda Music lyrics provider
- English and Simplified Chinese app localization

### Changed

- Accessibility permission prompts now run only when Left is explicitly selected
- Accessibility checks and prompts are centralized in `AccessibilityManager`
- Bundle identifier is fixed to `app.notchmuse.mac`
- First-launch guidance now explains Spotify, display modes, appearance settings, and Left-only Accessibility permission
- Settings now labels the width control as Lyrics Width
- Added a clean build, package, and verification release script
- Cached foreground menu geometry to reduce CPU use in the Left status bar layout

## 0.2.1 - In Development

### Added

- Status Bar 和 Notch Mode 共用的宽度档位与 Custom Width
- Auto Detect、Built-in Display 和 External Display 显示目标
- Notch Mode 的 Hide on Hover

### Changed

- 重做三种 Notch 样式为更紧凑的原生 HUD 浮层
- 字体范围扩展为 10–26 pt
- 外接无刘海屏根据真实菜单栏可用区域布局
- Settings 根据当前显示模式隐藏无关选项

### Fixed

- 防止辅助功能授权在设置切换时重复弹出
- 移除歌词进度绘制产生的彩色背景矩形

## 0.2 - In Development

### Added

- Notch Mode 顶部中央歌词显示
- Lyric Only、Song + Lyric 和 Expanded 三种 Notch 样式
- Orange、White、Blue、Purple 和 Green 歌词颜色预设
- 共用的歌词透明度设置

### Changed

- Settings 重新分为 Display、Appearance 和 General
- Left 和 Right 布局归入 Status Bar 模式
- 使用屏幕可见区域自动定位 Notch Mode，避开菜单栏图标

## 0.1.1 Beta - 2026-07-14

### Added

- 原生首次启动引导和 Settings 窗口
- Spotify、歌词状态以及当前歌曲信息
- 登录启动、字体大小和动画速度设置
- Debug 模式的 Spotify 与歌词错误日志
- 可拖入 Applications 安装的 DMG 构建脚本

### Changed

- 优化菜单栏入口、歌词布局和垂直居中
- 优化歌词切换动画与长歌词滚动
- 降低后台 Timer 刷新频率和资源占用
- 改进无歌词、网络失败和 Spotify 不可用提示

### Fixed

- 防止重复启动产生多个 NotchMuse 进程
- 退出时释放 Timer、异步任务和 Overlay 窗口
- 防止切歌后旧歌词结果覆盖当前歌曲## [0.8.5] - 2026-11-20 (Build 83)

### Added & Improved
- Display current version and build number in Settings → General and at the bottom of the Menu Bar dropdown.
- Show an informational status notice when clicking Check for Updates while a background download is already in progress instead of silently ignoring the click.
- Updated bundled `FeedbackEmail` in `Info.plist` to `support@notchmuse.com` and added explicit `xml:lang="en"` on localized Sparkle appcast release notes links.

## [0.8.4] - 2026-11-20 (Build 82)

### Added
- Native in-app **Updates & Announcements** window (`AnnouncementWindowController`) showing announcements and release history instead of opening a browser tab.
- Subtle unread orange dot on the pinned Settings announcement banner (clears on view while keeping the banner permanently visible) and quiet periodic background refresh (every 6 hours + when reopening Settings).
- Localized zero-JS pure-CSS EN/ZH Sparkle release notes (`NotchMuse.html` + `NotchMuse.zh.html`) defaulting to the user's macOS language.
- Unified support email `support@notchmuse.com` with a direct feedback footer inside the Updates & Announcements window.


