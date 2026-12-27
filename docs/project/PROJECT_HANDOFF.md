# NotchMuse Current Handoff

## Windows KuGou preview.63 follow-up · feat/batch1-foundation · aa42564 · 2026-12-27

In progress on the Windows-only KuGou real-device fixes. The candidate window selection must ignore hidden `kugou_ui` helpers for UI Automation timing, playback must combine UIA motion, all active WASAPI render endpoints, and marquee scrolling, and the local KRC cache must recover fallback directories, collaborator punctuation, file hashes, and unknown-duration playback. No macOS change, build-number change, commit, push, or public release is planned. Verification is pending Windows Release cross-build, targeted KuGou tests, and `git diff --check`.

## 0.9.4 · feat/batch1-foundation · 75b0cee · 2026-12-27

Windows KuGou adapter implemented locally. Playing SMTC sessions keep priority in automatic mode. The Windows-only bridge uses the marquee, UI Automation and WASAPI. Verified local KRC candidates reuse the existing recording checks. No macOS change or build number assigned. Release cross-build clean. Targeted portable checks 119/119. Full portable suite 384/388, same four Chinese conversion failures as HEAD (376/380). No implementation blocker. Next verify Windows playback, pause, minimization, seeking, delayed cache writes and SMTC switching on device.

## 0.9.4 · feat/batch1-foundation · a08b5ea · 2026-12-26

Local changes, no new build. Windows browser SMTC selection and labels, installer shutdown, notchmuse.com direct routing and bilingual feedback consent/429 handling implemented. Release cross-build clean, 145 portable checks and Swift vectors passed. Mac self-tests passed except skipped display focus. Two additional traditional Chinese vectors fail on macOS at HEAD too. Next: Windows ISCC, tray upgrade, live playback and feedback UI checks.

## 0.9.4-preview.57 · feat/batch1-foundation · b11bbe1

Local, no new build. Device pass except Windows feedback 403. In progress: request headers, Windows direct updates and Mac feedback. Pending cross-platform checks and native UI verification.

## Windows timeline and feedback — 2026-12-24

Local candidate on `feat/batch1-foundation` based on `0cc5497`, Windows preview.54, no new build assigned. Player seek capability gates slider and lyric clicks. NetEase has a dismissible read-only reminder. The sidebar opens bilingual in-app feedback with optional diagnostics. Windows UI only, no matching changes. Release cross-build passed. All eight new tests passed. Portable results 334/338 versus 326/330 on baseline with the same four failures. Native Windows suite, live player checks and end-to-end delivery pending.

## Windows NetEase sync — 2026-12-24

Local follow-up to preview.54 on feat/batch1-foundation, no build assigned. Artwork loads after notification. NetEase estimated playback starts with a one-time 1.6 s lead. Estimated clocks without seek support allow lyric-only calibration. Windows adapter only, shared matching unchanged. Release cross-build and 96 clock tests passed. Portable tests passed 326/330 with four known failures. Native Windows suite and live NetEase/Soda timing checks pending on Windows.

## Windows lyrics routing and NetEase web database — 2026-12-24

Local candidate complete on `feat/batch1-foundation` from Windows `0.9.4-preview.53`. The shared Windows HTTP client uses direct/proxy fallback, and the NetEase source tries a read-only SQLite exact-ID lookup before the audio cache. The lookup reuses the current recording identity checks and uses the verified metadata for the existing exact lyrics path. macOS binds its exact ID through its own playback adapter, so the PC database lookup is Windows-specific. No new build number is assigned.

- Windows Release cross-build passed with zero warnings. All 21 targeted offline cases passed on macOS. The portable suite passed 324 of 328 cases, with the same four failures on the unmodified branch baseline.
- Native Windows CI and real-device checks of proxy recovery, SQLite lookup and duration display remain pending.

## Windows NetEase 3.x audio cache — 2026-12-24

Local candidate complete on `feat/batch1-foundation`, based on Windows 0.9.3 and macOS Build 113. The portable CI package version is `0.9.4-preview.<run number>`. Windows NetEase 3.x reads cache filenames and write times, checks recent song IDs against the current track with one catalog request, and passes the verified duration to the progress bar. The Windows cache adapter is specific to the PC client. macOS verifies local NetEase identity through MediaRemote and its own playback cache.

- Windows solution cross-build passed with zero warnings. All three new xUnit tests passed on macOS. The portable suite passed 316 of 320 cases, with the same four failures on the unmodified branch baseline. Swift selection, provider, recall, and shared precision regressions passed.
- Native Windows CI, portable package generation, and real Windows NetEase playback verification remain open.

## Windows real-device lyric and seek regressions — 2026-12-20

Local candidate complete on `feat/batch1-foundation`, based on Windows 0.9.2 and macOS Build 112. Scope covers the confirmed Windows progress-slider click seek regression, unknown-duration NetEase consensus selection, NetEase local queue/history enrichment, and manual NetEase catalog search. No build number or public release is assigned.

- Completed: shared NetEase catalog search now preserves endpoint rotation, exact form content type, endpoint-specific headers, and simplified-title fallback. Unknown-duration selection chooses a unique mutually corroborated source cluster before global duration spread checks. Queue/history enrichment collapses repeated recordings and accepts a single SMTC artist against collaborator credits. Slider click and drag seeks retain a pending target through transient mouse-capture loss and commit on release.
- Verification: `swift build --disable-sandbox --package-path MenuBarLyrics`, `scripts/test_lyrics_selection.sh`, XAML XML parsing, brace/diff checks passed. Native Windows compilation and xUnit execution require Windows CI because this host has no .NET SDK and must not download one.
- Open issues: native Windows CI, real Windows player verification, and Product Owner release review remain pending.

## Windows NetEase playback and correction sharing — 2026-12-20

Local candidate on `feat/batch1-foundation` from Windows 0.9.2 and macOS Build 112. Windows reads the NetEase queue and history for recording metadata, uses the catalog ID for YRC/LRC, and retries a miss once after a cache write. Windows gets playback position from SMTC/UIA. macOS associates local NetEase identity with MediaRemote playback. Both rematch dialogs default to sharing eligible online choices and remember a manual opt-out within the dialog. The review service accepts Soda and AMLL as pending submissions, including reports timed by the selected candidate.

- Swift build, WP4 feedback loop (54 checks), manual lyric tests, shared Swift precision vectors, and Python correction service tests (4) passed locally.
- Pending native Windows CI, macOS CI, and real Windows playback verification. No new build number or release.

## Windows Soda and lyrics corrections — 2026-12-20

Work started on `feat/batch1-foundation` from Windows 0.9.2 and macOS Build 112. Port the Soda playback cache and WP1–WP4 using the existing WPF and lyrics pipelines. No new build number. Native compilation, tests and portable packaging are assigned to Windows CI. Real Soda playback requires a Windows machine.

## AMLL word-timed lyrics — 2026-12-20

Implementation started on `feat/batch1-foundation` from v0.9.2 / macOS Build 112 and Windows 0.9.2. The existing worktree will host the paired TTML parsers, anonymous lookup and recording-identity checks. Local builds and offline regressions are pending. No new build number is assigned.

## Soda Music entries title matching — 2026-12-20

Local fix complete on `feat/batch1-foundation` (v0.9.2 / macOS Build 112 baseline). After a QueueCache miss, the bounded `entries.db` index uses normalized titles and is rebuilt on file modification. It prefers the latest title-and-artist match. A unique title with no cache artist evidence still needs H5 artist confirmation.

- Swift build, selection (76), provider candidates (113), recall recovery (19), manual lyrics, and shared Swift precision vectors passed. The live cache file returned `7668140588072962058` with artist confirmation for both playback title spellings. Offline H5 fixtures returned Soda word timing.
- Windows uses its HTTP provider and has no equivalent local cache adapter. The shared title vectors are available to the Windows test consumer. Windows CI and end-to-end playback in host Preview remain pending.

## Soda Music active playback cache — 2026-12-20

Local candidate complete on `feat/batch1-foundation` (v0.9.2 / macOS Build 112 baseline). The Soda provider uses the existing QueueCache match first, then reads the bounded macOS active playback cache for the current title and artist. Both file timestamps feed the existing retry. A title-only hit requires artist confirmation from H5. Validated Soda word timing takes precedence within an identity tier during Soda playback.

- Verification passed for the Swift build, selection (76), provider candidates (103), recall recovery (19), timing (155), manual lyrics and shared Swift precision vectors.
- The Windows selector already favors a same-tier Soda candidate during Soda playback. The file lookup and handling of opaque MediaRemote playback IDs are macOS adapter behavior. Windows uses its HTTP provider and live lyric reader.
- Open for host Preview Build 117: verify official word timing and the rematch label with 《租购》 and 《有过涟漪就够了》 in actual playback.

## Real-device lyric regressions — 2026-12-20

Local candidate work on branch `feat/batch1-foundation` targets the next host Preview build (Build 116 verification). Scope is limited to immersive sweep redraw starvation during long notes and Soda Music QueueCache delayed-write retry. Build 112 remains the current released macOS baseline. No public release, deployment, or GitHub synchronization is authorized in this task.

- Completed: track the last sweep progress actually drawn, centralize redraw threshold logic with a 360-frame long-note regression, expose QueueCache modification dates, retry Soda once after a delayed cache write, and include Soda in manual candidate search.
- Platform scope: the retry observes the macOS Soda QueueCache. Windows obtains Soda lyrics through its HTTP provider and Windows live lyric service, so it has no corresponding file-write trigger.
- Verification: Swift build PASS, `scripts/test_lyrics_timing.sh` PASS (155), `scripts/test_lyrics_selection.sh` PASS (76/76), and `scripts/test_manual_lyrics.sh` PASS.
- Open after local verification: Product Owner host Preview Build 116 playback verification on a long note and Soda track switch.

## Soda Music QueueCache → H5 lyrics bridge — 2026-12-20

Local candidate is complete on `feat/batch1-foundation` (v0.9.2, macOS Build 112 baseline). `SodaMusicLyricsSource.swift` now reads only the Soda Music `QueueCache`, matches queue tracks with the shared matcher, and tries the public H5 `seo_track` KRC path before the unchanged PC fallback. Offline fixtures cover LUNA/GZip extraction, corruption and missing files, KRC parsing, and status `1000091`. `swift build --disable-sandbox --package-path MenuBarLyrics`, `scripts/test_lyrics_selection.sh`, `scripts/test_lyrics_timing.sh`, and `scripts/test_manual_lyrics.sh` pass. No account, cookie, token, release, deployment, or public source synchronization is part of this task. Host Preview Build 115 playback remains the final real-device verification step.

## Immersive lyric sweep timing fix — 2026-12-20

Local candidate on `feat/batch1-foundation` (v0.9.2, macOS Build 112 baseline). Immersive lyric lines now receive `LyricHighlight`, resolve sweep targets from real `NSLayoutManager` glyph widths, and lightly damp unusually large forward frame steps while immediately resetting on line changes, track changes, and backward seeks. Added mixed-script, wrapped-layout, zero-duration, and reset-state timing assertions. Swift build and the timing, bilingual, and manual lyric scripts pass. Host Preview Spotify/Soda playback remains the final real-device acceptance step. No release, deployment, or public source synchronization.

## WP3–WP5 lyrics corrections — 2026-12-19

Local candidate on `feat/batch1-foundation` (v0.9.2, macOS Build 112 baseline). The empty-state button now says “Manual Match” / “手动匹配”. Applying a manual selection writes locally first. A fresh, unchecked consent box permits one asynchronous metadata post after a successful save. Local imports and restoring automatic matching never submit. The ephemeral request bucket rotates on launch. Raw addresses and device identifiers stay out of the queue.

The macOS client resolves a local lock first, then a verified mapping, then the existing strict selector. The catalog GET carries no track query. Preview and stable caches are separate. The client normally checks for updates on lookup every five minutes or on forced refresh, applies revocations on receipt, rejects lower versions and falls back after failed revalidation. Snapshots expire after 24 hours. SHA-256 covers compact, sorted UTF-8 JSON without the digest field. Provider documents are fetched separately. WP3 results with only content IDs (including LRCMux) require a fresh result with the exact same hash.

For isolated operation set `NOTCHMUSE_CORRECTIONS_DB` to the same private SQLite file outside the web root for the handler and `python3 scripts/vps/lyrics_correction_cli.py`. Use `list-pending` and `cluster` for triage. Only `verify --id ID --evidence TEXT --reviewer NAME` promotes a submission. Use `reject --id ID --reason TEXT`, `revoke --key KEY --reason TEXT`, `rollback --version N` and `export-public` for review and recovery. Rollback restores previously reviewed IDs under a new, increasing catalog version. No votes promote records.

The Swift build passed. The final offline run of `scripts/run_wp5_regression_gate.sh` is in progress. The macOS rematch integration precedes automatic matching. The shared matcher, Windows consumer and common vectors remain unchanged. The Windows test project targets WPF and requires Windows CI before release. Host UI review and live provider checks remain open. No deployment, app release or live benchmark.

## WP2 source and WP3 manual lyrics — 2026-12-19

Local WP3 UI integration complete on `feat/batch1-foundation` (v0.9.2, macOS Build 112 baseline). Rematch uses the shared manual store, recording-scoped evidence, a player recheck before writes and reversible offset previews. Swift build and standalone manual, timing (147) and bilingual (23) checks passed. Optional real YRC fixture unavailable. No live provider or seven-platform benchmark run. Host Preview playback, track switching, offset cancellation and light/dark screenshots remain pending.

## WP2 Immersive Lyrics Studio polish — 2026-12-19

Local candidate on branch `feat/batch1-foundation`, current source v0.9.2 / macOS Build 112. The requested WP2 layout A pass is in progress. Scope is limited to the macOS immersive lyrics UI and live status propagation.

Current status: LOCAL CANDIDATE COMPLETE / no public release or deployment.
Completed: artwork retention on live updates, centered Studio layout, refined artwork/source styling, responsive transport controls, and a successful Swift package build. Free Lyrics geometry and policy self-test passed.
Open issues: real-device screenshot verification remains pending. Settings interaction self-test cannot run in this headless environment because its existing window-size precondition fails before the affected view is exercised. Packaged self-test also remains blocked by the existing packaged-configuration check.
Next step: host-side Preview build and real-device screenshot acceptance for WP2 layout A.

## Cloudflare Geo-Scoped Analytics Consent Banner — 2026-12-07

Updated `website/analytics.js`, `website/test-analytics.cjs`, `website/test-guides.cjs`, and `website/test-showcase.cjs` on branch `feat/geo-consent-banner` (branched from `origin/main` at `13df688`):

- Automatically shows `[data-analytics-consent]` ONLY when `/cdn-cgi/trace` reports `loc=` in the 32 EEA/UK/CH countries (`sessionStorage` key `notchmuse.geo-region`), keeping the UI clean without a bottom popup for non-EEA visitors while preserving the footer `[data-analytics-settings]` opt-out control worldwide.
- Updated `test-analytics.cjs`, `test-guides.cjs`, and `test-showcase.cjs` with explicit `loc=DE` (EEA) and `loc=US` (non-EEA) assertions.

## GA4 Consent Mode v2 Realtime Fix — 2026-12-07

Updated `website/analytics.js`, `website/test-analytics.cjs`, and `website/test-guides.cjs` on branch `feat/ga4-realtime-consent` (branched from `origin/main` at `00fbb40`):

- Set non-EEA/UK/CH default `analytics_storage: 'granted'` (keeping `ad_storage`, `ad_user_data`, and `ad_personalization` `'denied'`), while preserving `analytics_storage: 'denied'` default via `region` for EEA, UK, and Switzerland (`DE`, `FR`, `GB`, etc.).
- Fixed `clearAnalyticsCookies()` so `_ga*` cookies are only cleared when `choice === 'denied'`, preventing GA4 Realtime client IDs from being wiped on default-granted loads.

## Issue #1 Batch 1 Windows Taskbar Guide Publication — 2026-12-07

Published the 4th Batch 1 guide directly per user instruction ("不用录屏，直接上线") on branch `feat/seo-guides-batch1-win-taskbar` (branched from `origin/main` at `63b686e`, preserving live tool/PVUV fixes):

- Created `website/guides/spotify-taskbar-lyrics-windows/index.html` (source-grounded in `NotchMuseWindows` v0.9.1 and the Nov 28, 2026 Windows 11 Taskbar Mode demo capture; no fabricated Windows 10 recording date) and removed `docs/drafts/guides/spotify-taskbar-lyrics-windows.html`.
- Updated `website/guides/index.html` (`All (4)`, `Showing 4 of 4 published guides`, 4th guide card), `website/windows/index.html` (linked live taskbar guide in `.guide-meta-bar`, `#troubleshooting`, and `.guide-related`), `website/guides/how-to-keep-spotify-lyrics-on-screen/index.html`, `website/sitemap.xml` (43 URLs), `website/llms.txt`, and `website/test-guides.cjs`.
- Remaining unverified external hardware scope stays un-claimed (macOS external second monitor & full-screen App Space).

## Web tools translation, cooldown and PVUV follow-up — 2026-12-07

Implementation is in progress on branch `feat/seo-guides-batch1` at `79f2cfa` in `/Users/carlos/Documents/歌词/.worktrees/web-tools-phase1`. The candidate remains v0.9.1 / macOS Build 111. This bounded follow-up updates the VPS LLM translator for chunked requests and clean fallback parsing, adds 429 cooldown feedback to the two LLM-backed pages, and restores PVUV tags on the eight bilingual tool pages.

Current status: IN_PROGRESS / local candidate only.
Completed: project state review and target-file inspection.
Pending confirmation: backend unit tests, JavaScript syntax/language checks, and final diff review.
Key files: `scripts/vps/llm_tools.py`, `scripts/vps/test_llm_tools.py`, `website/tools/tools-common.js`, `website/lyrics-translator/lyrics-translator.js`, `website/song-finder-by-lyrics/song-finder-by-lyrics.js`, and eight tool `index.html` files.
Next step: implement the requested changes, run the listed verification commands, and report the local result. No public release or deployment is part of this task.
Do not repeat: prior Phase 2 verification before these new changes.

## Issue #1 & #2 Batch 1 SEO Release — 2026-12-07

Implemented on branch `feat/seo-guides-batch1` (branched from `main` at `3e1c0ba`) in `/Users/carlos/Documents/歌词/.worktrees/web-tools-phase1`, keeping `MenuBarLyrics/` and `NotchMuseWindows/` completely untouched.

- **Issue #1 Batch 1 (Guides Hub & First 3 Published Guides)**: Built `/guides/` (`website/guides/index.html` with Bencho category filters/count/empty state in `bencho-ux.css`/`bencho-ux.js` and `guides.css`), plus three published English guide articles (`/guides/how-to-see-lyrics-on-spotify-desktop/`, `/guides/spotify-lyrics-not-showing/`, `/guides/how-to-keep-spotify-lyrics-on-screen/`), stamped with verified `2026-12-07` `macOS 26.5.2` / `Spotify 1.3.11.2657` / `NotchMuse v0.9.1 (Build 111)` checks and `2026-11-28` Win11 capture scope (single-display regular multitasking only; external second monitor and full-screen app Spaces omitted pending hardware tests).
- **Held as Unpublished Draft**: `docs/drafts/guides/spotify-taskbar-lyrics-windows.html` is NOT published in `website/`, `sitemap.xml`, `llms.txt`, `/guides/`, or `/windows/` pending live Windows 10 left-aligned taskbar and fresh Win 10/11 v0.9.1 recovery screen recordings.
- **Issue #2 Batch 1 (5 Product Pages + Hub Wiring)**: Updated `/spotify-lyrics-mac/`, `/zh/spotify-lyrics-mac/` (strictly ZH links, zero `/guides/` exposure), `/windows/`, `/floating-lyrics-mac/`, `/menu-bar-lyrics/`, `website/index.html`, `website/sitemap.xml`, and `website/llms.txt` to v0.9.1 with comparison tables, verified metadata bars, bidirectional EN guide links, and extended `website/test-guides.cjs`.
- **Verification**: `test-language.cjs`, `test-guides.cjs` (11 EN/ZH product topics + Batch 1 guides & `/windows/` + 24 JS-disabled pages), `test-analytics.cjs`, `test-showcase.cjs`, and `git diff --check` all exited `0` against local Chrome with production CSP headers. Pending verification: external multi-monitor & full-screen macOS tests, live Windows 10/11 taskbar troubleshooting recordings, and Batch 2/3 items on Issues #1 & #2 (`Refs #1`, `Refs #2`; Issues remain open).

## VPS download compatibility — 2026-12-05

Local maintenance verified on `main` at `18dd978` for v0.9.1 / macOS Build 111. The VPS defaults to `/opt/notchmuse-site/current`, redirects the legacy Windows latest URL to Setup when the requested file is absent, and suppresses broken-pipe and connection-reset tracebacks. All 39 VPS unit tests passed. The crash-ingest tests emit the same Python 3.14 resource warnings at the base commit. No implementation blockers. Next phase is release-thread review.

## v0.9.1 website downloads — 2026-12-05

Website update in progress on `main` at `9762fe6` in the `web-tools-phase1` worktree. The release targets v0.9.1 / macOS Build 111. The preceding Windows work verified dual packaging in CI. This task updates local website download links and analytics for the installer and portable ZIP. The next step is local Node verification before returning the website changes to the release thread. No implementation blockers identified.

## Batch 2 Round 2 — 2026-12-05 (Merged for v0.9.1)

已从 `985bb15` 完成双端收尾候选并合入 `main`。Batch 2 人声命中 10,145 → 10,155，守卫误配 5 → 0（Batch 1+2 合计 `0/2,549`），时轴告警 29 → 25。Batch 1 18,000 组原型逐条判定一致，1,000 组守卫零误配。双端黄金向量通过。 [对比报告](../benchmarks/batch2_round2_comparison.md)

## Batch 2 Round 1 — 2026-12-04

`codex/lyrics-batch2-4000-v1` 基于 `bb2b310`。已冻结 4,000 首、20,000 条原型曲库和 400 首守卫，按 iTunes ID 及规范化标题和歌手核验与 Batch 1 零重叠。所有 Batch 2 HTTP 快照、回放和日志位于本地 `.build/lyrics-batch2/`。

五片共冻结 4,000 首。20,000 条原型与 4,000 条原始元数据对照逐条回放一致，联网和缺包均为 0。人声命中 10,145/18,000（56.4%），125 组命中触发质量告警。400 首守卫误配 5/2,000 组，451 组待判定。保留首轮 398 首检查点，歌词采集的 14 次 HTTP 5xx 均为 LRCMux 503。 [全量报告](../benchmarks/batch2_4000_baseline_report.md) · [机器可读汇总](../benchmarks/batch2_4000_summary.json)

## Crash reporting & Sentry relay — 2026-12-05

Implemented SDK-free, privacy-safe dual-platform Crash Reporting on `main` (version kept at `0.9.0`, macOS Build `110`) relayed via first-party `POST https://notchmuse.com/t/crash/`:
- **VPS backend** (`scripts/vps/crash_ingest.py`, `scripts/vps/crash_report.py`, `scripts/vps/site_server.py`, `scripts/vps/dau_report.py`): strict schema validation (`<= 32 KB`), Unix/Windows home-path PII redaction, per-IP rate limiting (hashed IP, 10/hr), deduplicated SQLite WAL grouping (`crashes.sqlite`), Sentry Cloud DSN live-wired in `/etc/notchmuse/sentry-config.json` & verified (`NOTCHMUSE-1` forwarded & resolved), and weekly WAU/retention/duration telemetry active via `/t/capture/`.
- **macOS** (`MenuBarLyrics/Sources/CrashSignalSupport/`, `CrashReporter.swift`, `AppDelegate.swift`, `SettingsWindowController.swift`): async-signal-safe C `sigaction` capture (`SIGABRT`/`SIGSEGV`/`SIGBUS`/`SIGILL`/`SIGTRAP`) + `NSSetUncaughtExceptionHandler` + startup flush + opt-out cleanup.
- **Windows** (`NotchMuseWindows/src/NotchMuse.Core/CrashReporter.cs`, `App.xaml.cs`, `MainWindow.xaml/.cs`, `CrashReporterTests.cs`): `AppDomain` / `Dispatcher` / `UnobservedTask` capture + startup flush + opt-out cleanup.

Verified locally and live: Python (`37/37 PASS`), macOS Swift build + `NotchMuse --full-self-test`, GitHub Actions `Windows CI` (`148/148 PASS`), and macOS `CI` PASS.

## Windows and web tools pre-release work — 2026-12-05

Local candidate on `main` at `64d91ef` in `/Users/carlos/Documents/歌词/.worktrees/web-tools-phase1`. Candidate version is 0.9.0 and the checked-in macOS appcast lists Build 110. Deliverable A is in place. The Windows overlay uses Win32 monitor work areas, the updater prefers Setup and supports both portable names, and the release workflow packages the Setup EXE and portable ZIP with SHA-256 checksums.

All six projects built in Release with 0 warnings and 0 errors. The two VPS unittest suites passed 25 tests, and 19 updater and analytics xUnit cases passed on macOS using a portable test host. The 67.160213 MB portable ZIP was built and checked locally, and the release workflow passed actionlint. Next verification on a Windows runner covers the full WPF suite and the actual Inno Setup installer, including launch and checksums for both packages.

## Download mirror — 2026-12-05

Deployed `https://dl.notchmuse.com` download mirror (Cloudflare Edge Cache 30d + HK VPS origin `/var/lib/notchmuse/downloads/v0.9.0/`) and switched all 38 website HTML pages in `/Users/carlos/Documents/歌词/.worktrees/web-tools-phase1` (`main`). Checked-in `appcast.xml` (v0.9.0 Build 110) and `llms.txt` remain unchanged.

- `scripts/vps/test_downloads.py` + `scripts/vps/test_llm_tools.py`: 22/22 passed (`SiteHandler` host routing on `dl.notchmuse.com`, `/health`, `/latest/` 302, `/v<ver>/` immutable caching, `Range` 206/416, `If-None-Match` 304, traversal 404, non-GET/HEAD 405).
- Website checks (`test-language.cjs`, `test-analytics.cjs`, `test-guides.cjs`, `test-showcase.cjs`, plus mirror download & API checks across all tool routes) passed on native macOS Chrome.

## Online web tools Phase 2 — 2026-12-04

Local website candidate on `feat/web-tools-phase2`, based on `6ee669a` in `/Users/carlos/Documents/歌词/.worktrees/web-tools-phase1`. The checked-in appcast lists v0.9.0 Build 110. Phase 2 changes website HTML, CSS, JS, and VPS server files. The candidate adds English and Chinese lyric translation and song discovery, session-local handoffs among the four tools and LRC Tools, and a hot-reloaded Gemini/OpenAI-compatible router with WAL caching, usage reporting and rate/budget controls.

- `python3 scripts/vps/test_llm_tools.py` passed all 12 tests, including Gemini and OpenAI-compatible responses, HTTP 429 fallback, Web/App cache vectors, lossless LRC tags, concurrent budget reservations, catalog verification, and privacy-safe logging.
- `website/test-tools.cjs` exited 0 on loopback port 8898. All eight pages passed at 1440×900 and 390×844 and remained readable with JS disabled. Live LRCLIB/iTunes powered the catalog paths. A local LLM fixture powered translation and recovery. Tests covered exports, handoffs, catalog-only and verified-lyrics labels, rejection of fabricated tracks, honest empty, analytics flags, and privacy.
- `website/test-guides.cjs` exited 0 for 22 bilingual guide URLs and both homepages, including sitemap, all five online-tool links, downloads, language pairing, and readability without JS.
- Logs and the 7-day usage report are in `.phase2-local/run.1u4CWi/`. The report recorded 7 calls, 4 mock LLM calls, 2 cache hits, 1 catalog-only call, US$0 estimated cost, and US$0.000126 reference cost. The tool access logs contained no lyric or search values. Both loopback servers were shut down.
- The six requested screenshots are in `.phase2-local/tools-phase2-screenshots/` inside the worktree. The requested external scratch directory was outside the authorized write scope.

Neon screenshot review and live Gemini key readiness are pending. When publication is authorized, the origin needs matching copies of `site_server.py`, `llm_tools.py`, and `llm-config.example.json`, a server-only runtime config and an SQLite directory writable by the service user. No app build, Git commit, merge, push, or deployment took place during this phase.

## Online web tools Phase 1 — 2026-12-04

Local website candidate on `feat/web-tools-phase1`, based on `bb2b310`. The checked-in appcast lists v0.9.0 Build 110. Phase 1 is website-only. Work resumed from the preserved stash in `/Users/carlos/Documents/歌词/.worktrees/web-tools-phase1` after the original worktree switched to Batch 2.

The EN/ZH Lyrics Downloader and Lyrics Card Generator include timed lyric and subtitle exports, six card templates, four PNG sizes and browser-local uploads. The VPS server connects LRCLIB and iTunes, limits API requests, caches lookups in memory and restricts artwork to Apple CDN hosts. LRC Tools accepts incoming lyrics. Homepage navigation, sitemap and tool metadata are updated. Tool analytics use an explicit metadata allowlist and disable PostHog autocapture and recording on the workspaces.

Both Playwright suites passed against the local server. Live upstream lookup, untainted canvas export, all downloads, handoffs, both analytics sinks under interception, no-JavaScript content, mobile and desktop layout, SSRF rejection and the concurrent 30-request limit passed. The guide suite covered 22 guide pages and both homepages. Review screenshots are in `/tmp/notchmuse-phase1-screens`. No app build, commit, merge, push or production deployment was performed.

Next phase is review. Apple's Search API terms limit artwork to promotional use. Review those terms for public export of Apple artwork before publication. [Apple Search API terms](https://performance-partners.apple.com/search-api)

## Batch 1 Round 3 — 2026-12-04

在 `codex/lyrics-round2-precision-fixes` 的 `82a739c` 上完成双端守卫和选择层修复。使用原冻结 HTTP 响应回放 3,600 首、18,000 组原型和 3,600 条原始元数据对照，联网与缺包均为 0。

守卫误配 29 → 0，22 组因冻结来源证据不足仍待判定，103 组 Live 正配全部保留。人声命中 15,405 → 15,423，18 组恢复、0 组回退。31 项共享 Round 3 向量、macOS 四套歌词脚本和完整自测通过，Windows 可移植测试 69/69。等待 Gemini 验收后快进合入 `main`。 [终局报告](../benchmarks/batch1_round3_final_report.md)

## Batch 1 全量体检 — 2026-12-04

在 `codex/lyrics-round2-precision-fixes` 的 `e523dc1` 上移除双端针对单一乐队的署名规则。macOS 歌词脚本与完整自测通过，Windows 可移植测试通过 68 项。完整 Windows 测试项目已编译，macOS 环境缺少 WindowsDesktop 运行时。

六片共冻结 3,600 首、18,000 组原型评测。全量回放零联网、零缺包，含原始元数据对照的 21,600 条记录逐条一致。人声 15,405/17,000（90.6%）。守卫有 29/1,000 组误配，22 组待判定。采集 0 次 429、6 次 LRCMux 5xx，六次均取得终态快照。

评审需决定是否先做 Round 3 守卫收尾再合入。伴奏、钢琴、纯音乐和 YouTube Live 都有误配，全量本地文件名 89.3%，YouTube 82.6%。 [全量报告](../benchmarks/batch1_3600_audit_report.md) · [机器可读汇总](../benchmarks/batch1_3600_summary.json)

## 歌词匹配 Round 2 — 2026-12-03

codex/lyrics-round2-precision-fixes 基于 a444b63 完成双端清洗、同录音候选去重、跨脚本歌手归一化、汽水会话熔断和只读本机调研。450 首快照回放 2,250 个原型结果逐行一致。总体命中从 71.9% 提到 93.2%，本地文件名从 0% 提到 93.2%，YouTube 从 76.0% 提到 83.8%。YouTube 的 85% 硬门禁尚未达到，守卫固定 123 组零误配。详见 Round 2 对比和汽水本机调研。

Current status: 双端精准修复完成，验收有一项硬门禁未通过。
Completed: Mac/Windows 共享回归向量，五源 450 首回放，汽水会话熔断，本机 Accessibility 调研。
Pending confirmation: YouTube 还差 6/425 达到 85%，Round 3 是否继续选择层修复。
Key files: MenuBarLyrics/Sources/MenuBarLyrics/Players/MediaRemotePlayerAdapter.swift, NotchMuseWindows/src/NotchMuse.Core/Players.cs, docs/benchmarks/lyrics_round2_comparison.md.
Next step: 总策划确认是否接受当前 83.8% 或追加 YouTube 精准样本修复。
Do not repeat: 已通过的本地文件名、标准流媒体、五源快照回放和守卫零误配验证。

## 歌词匹配 Round 2 — 2026-12-03

`codex/lyrics-round2-precision-fixes` 从 `a444b63` 开发，使用 Round 1 的 450 首和五活跃源快照。先通过双端共享向量验证清洗、候选去重、跨脚本匹配和熔断，再按离线结果评估选择层。验收需跑受控实弹补采、逐行回放和同守卫集对照。汽水桌面歌词仅收集可访问性证据。

## 歌词匹配基准 Round 1 — 2026-12-03

分支 `codex/lyrics-4000-benchmark-v1` 的 450 首五活跃源正式基线已完成，覆盖 2,250 个软件原型和 450 个原始元数据对照。离线回放逐条相符，联网和缺包均为零。共确认 1,527/2,125 个人声命中，123 个守卫评测可判定且误配为零，另有 2 个待判定。汽水五次 HTTP 200 空正文触发熔断，真实汽水专项留待上游可用时补测。详见 [Round 1 正式报告](../benchmarks/lyrics_4000_baseline_report.md)。

```text
Current status: 450 首正式基线已验收，等待 Gemini 审阅。
Completed: 五种原型、七个非汽水桶、五活跃源、2,700 条零联网回放及机器可读汇总。
Pending confirmation: Round 2 改造顺序，汽水真实专项的采集窗口。
Key files: /Users/carlos/Documents/歌词/.worktrees/v08-main-integration-20260926/docs/benchmarks/lyrics_4000_baseline_report.md
Next step: 按这次诊断和守卫结果评审 Round 2。
Do not repeat: 已冻结的上游响应和已验收的 450 首基线。
```

## macOS anonymous usage analytics — 2026-12-01

The analytics candidate is ready for Gemini audit in the local `main` worktree (base `5e67d74`). The checked-in v0.9.0 appcast lists Build 110. This task produced a local Debug executable. The default-on switch under Settings → General persists opt-out, and the capture client uses a local UUID and allowlisted event properties. Both READMEs and homepages describe the opt-out and the separate lyrics lookup.

```text
Current status: Local implementation ready for Gemini audit.
Completed: Debug build, full self-test with desktop focus case skipped, localization parity (262 keys), lyric-selection and updater checks.
Pending confirmation: Gemini audit. XCTest unavailable in Command Line Tools. Live ingestion and the 30-minute timer duration await runtime verification.
Key files: MenuBarLyrics/Sources/MenuBarLyrics/App/AppAnalytics.swift, MenuBarLyrics/Sources/MenuBarLyrics/SelfTests.swift, website/index.html, website/zh/index.html, README.md, README.zh-CN.md.
Next step: Review the local diff before any commit or push.
Do not repeat: Successful offline checks unless the review changes their inputs.
```

## v0.9.0 website and repository preview — 2026-11-28

Local v0.9.0 web and README candidate on `feat/website-v09-preview` at `ba089ee`. The bilingual homepages, Windows pages and READMEs use the seven supplied demo sets. The language and showcase tests passed, and all six deliverables passed local reference checks. A Chromium smoke test covered all four pages at 360–1440 px and played every demo. The guide sitemap and pre-consent analytics assertions also fail on the base commit. GitHub Latest serves the v0.8.5 DMG, and the Windows asset URL returns 404 until the portable build is published. Next phase is Gemini visual audit and code review. App build and distribution were outside this review. No commit, push or deployment.

## Website security headers — 2026-11-18

- Track A Apple Translation PoC: Translation.framework compiles on macOS26.5.2 arm64, but zh-Hans→en model is supported yet not installed/ready and canRequestDownloads=false in the current host. No download or permission was triggered; cold/warm speed, quality, CPU/RSS and offline translation remain untested. Report conclusion C (insufficient evidence to adopt): [APPLE_TRANSLATION_POC_REPORT](../reports/research/APPLE_TRANSLATION_POC_REPORT.md).
- Track B bilingual lyrics: local-only code changes now carry optional `LyricLine.translation`; NetEase tlyric is decoded and aligned by normalized timestamps within a unique450ms tolerance; ambiguity leaves translation empty, original timing/identity/cache remain authoritative. Notch/free overlays show original above Chinese when available; status bar remains single line; independent bilingual switch defaults off. Data fixtures RED8→GREEN23 and layout tests are local; no App build/pack/release. [BILINGUAL_LYRICS_MVP_REPORT](../reports/research/BILINGUAL_LYRICS_MVP_REPORT.md).
- Track C podcast: Alger still has no Transcript engine; no other PO project can be identified. Public Podnews RSS first item was verified to include podcast:transcript VTT with accessible 7293-byte file and valid 0.5–4.33s cue. No Swift parser/player integration, external-player identity or ASR was attempted. [PODCAST_TRANSCRIPT_FEASIBILITY_REPORT](../reports/research/PODCAST_TRANSCRIPT_FEASIBILITY_REPORT.md).
- Stable0.8.2/70, Release/Tag/public Sparkle are unchanged. Existing free drag was reused; no drag rewrite. Keep all Track work local until PM reviews reports.

## Active — bilingual lyrics and Transcript tracks, 2026-11-12

Owner authorizes TrackA independent Apple Translation PoC (real Mac, three cold/warm batches, no cloud/product integration), TrackB existing-provider translation and bilingual notch/free overlay MVP (original clock/matcher unchanged), then TrackC one public RSS Transcript feasibility check. TrackA and B independently staffed; TrackC no ASR or production development. Reports: docs/reports/research/APPLE_TRANSLATION_POC_REPORT.md, BILINGUAL_LYRICS_MVP_REPORT.md, PODCAST_TRANSCRIPT_FEASIBILITY_REPORT.md. Stable0.8.2/70, Release/Tag/public Sparkle unchanged; existing free drag reused. No publication or source push this phase.

```text
Current status: A PoC and B MVP IN_PROGRESS; C bounded evidence research.
Completed: Requirements recovered; macOS26.5.2/arm64 SDK confirmed; responsibilities separated.
Pending confirmation: System model download if requested by OS; original Transcript project identity remains unknown.
Key files: existing NetEaseLyricsSource/LyricParser/OverlayLyricsWindow; three required reports.
Next step: Isolated real translation batch; fixtures for tlyric alignment and layout; one real RSS timed transcript.
Do not repeat: Stable delivery, old song audits, drag implementation, cloud ASR/member platform.
```

## Local Preview updater delivery — 2026-11-12

Local0.8.3 Preview71 passed build/packaged self-tests, no-update quiet startup, visible default-ON independent switches and actual signed loopback71→72 automatic download/install/relaunch (no manual check/install action;72 is a same-runtime test fixture). Installed `/Applications/NotchMuse Preview.app` now shows Build72. Daily timer logged delay/interval86400. Original69 rollback retained; first delivery failed startup verification and successfully rolled back, repeat delivery passed.36 policy/preferences/delegate checks +3 packaging configs and lifecycle tests passed. Full XCTest unavailable in CLT (missing XCTest). Actual24-hour wait, offline UI, corrupted-package installer and long-running prepared-update UI remain untested; do not mark full updater qualification complete. Public0.8.2/70 unchanged. Shared future runtime source is intentional, only Preview packaged/delivered; Preview fixture identity was checked before signing. Evidence: PM preview-updater-20261110/preview-verification.json.

## Release governance maintenance — 2026-11-12

Unified one-authorization rule in AGENTS/RELEASE_POLICY; reusable unchecked RELEASE_CHECKLIST replaces completed0.8.0 checklist (preserved in docs/archive). Execution procedure now uses release parameters and verifies all channels in dependency order. Added scripts/check_release_consistency.py; current0.8.2/70 local and real online checks PASS (12 pages, README/download/JSON-LD, Latest/About/package checksum, apex/www feed/notes). Stale README/site/feed mutations are rejected. About now has a version-free description; old screenshot labels correctly identify historical0.8.0 captures (asset commit9554338), so were retained. No Build70 rebuild or republication. Installer/media/translation/feature correctness and cryptographic verification remain explicit checklist items, not claims made by the lightweight script.

Local Preview71 updater development is separate from this governance synchronization; current formal release remains0.8.2/70. Full local XCTest remains unavailable (Command Line Tools lacks XCTest); standalone tests and Preview verification are recorded separately.

## Active — local Preview updater development, 2026-11-10

Owner explicitly authorizes direct coding and local Preview delivery: startup quiet checks (only new updates notify), independent automatic-update toggle default ON for unset preferences, respect explicit OFF, and checks while long-running. PM selects daily checks via existing Sparkle scheduler. Implementation/test plan: docs/superpowers/plans/2026-11-10-preview-updater.md. Public Stable70, official feed, GitHub release and website remain unchanged; no push/publication authorized for this new candidate. Preserve accepted Preview69 for rollback; next candidate >70.

## Owner decision — next-version updater and permanent notes rule, 2026-11-10

- NEXT_VERSION / NOT_IMPLEMENTED: check for available updates when the app opens, and add a separate user-opted-in automatic-download/install checkbox. Preserve update preferences, signed Stable validation and a usable old app on failure; verify install/relaunch before claiming completion. Current0.8.2 remains scheduled checking plus consented installation.
- PERMANENT: release notes must be equally complete in English and Chinese, with a short opening overview/language cue, English first and full Chinese below. This applies to the actual popup, GitHub and website. Owner accepts current0.8.2 wording unchanged. See [release policy](RELEASE_POLICY.md).
- This turn records requirements locally only; no app implementation, build, feed/site change, GitHub push or new release.

```text
Current status: Owner preferences and next-version updater requirements recorded locally; not implemented.
Completed: Equal-detail bilingual release-note policy; startup-check and opt-in automatic-install backlog.
Pending confirmation: No decision needed for recording; candidate implementation/testing and future public release remain separate.
Key files: docs/project/RELEASE_POLICY.md; docs/project/ROADMAP.md; docs/project/TASK_BOARD.md.
Next step: Use the next-version requirements for a bounded updater candidate; review both languages in the actual popup.
Do not repeat: Current-note rewrite/deploy, current-app/feed changes or claiming these future features are already shipped.
```

## Current — v0.8.2 / Build70 UPDATE DELIVERY LIVE, 2026-11-10

- Owner explicitly requested immediate old-user updates. Official signed appcast now advertises70, using the unchanged public v0.8.2 DMG; apex/www and origin bytes verified. Earlier manual-only checkpoints below are historical and superseded.
- Actual full old-app temporary copies passed47→70 and public61→70 download/install/relaunch (118 bundle entries exact); updated70 reports latest. Automatic61 check found70 without clicking Check for Updates and displayed Later/Install/Skip. Complete original preferences restored and compared; installed Stable61/Preview69 unchanged.
- Automatic checks follow user settings and schedule; users confirm installation. Offline apps/disabled checks and Beta3-or-earlier cannot be guaranteed a notice. No app runtime, build/tag or frozen asset replacement. Bilingual lyrics remain deferred.
- Source42b3d4a is synchronized to GitHub main/release branch; main CI passed. Website/notes deployed:46 current-source origin files exact,12 public apex/www checks exact, CSP preserved. Release script and process now support frozen inputs, versioned notes and required signed public-feed verification. [Evidence and limitations](../reports/release/V082_UPDATE_DELIVERY.md).

## v0.8.2 / Build70 — RELEASED / WEBSITE DEPLOYED, 2026-11-10

- Owner accepted Preview69 and approved publication. [GitHub v0.8.2](https://github.com/Xiye88/NotchMuse/releases/tag/v0.8.2) is the regular Latest release. Tag and website deployment source: `0e98ad09e093e61cea4686acbb369154446fbc0a`; [CI passed](https://github.com/Xiye88/NotchMuse/actions/runs/42745321470). Anonymous DMG download matched the frozen SHA256 `f0aef83093c7bd0845816f4a52986d8cd3dee1d9c2381145e53c6fdd8226540c` (7,270,643 bytes).
- Official website serves the GitHub website tree `1bdc6ca03838353d7226b4f93ba1839239186a9a` from `/opt/notchmuse-site/releases/20261110-v082-0e98ad0`. Origin: 48 exact file hashes with preserved CSP. Public apex/www: 36 exact HTTP checks, including 12 pages on each domain with 3 Build70 download links per page. Existing appcast, v0.8.0 notes and v0.8.1 notes preserved byte-for-byte. No DNS or Tunnel changes.
- Manual installation only; automatic update feed remains Build47. Local Stable61 and Preview69 were not replaced. Bilingual lyrics remain deferred. [Delivery record](../reports/release/V082_PUBLICATION_COMPLETION.md).

## Historical checkpoint: app published, website pending — 2026-11-10

- Product Owner explicitly approved publication. [GitHub v0.8.2](https://github.com/Xiye88/NotchMuse/releases/tag/v0.8.2) is a regular Latest release; annotated tag and public source point to `0e98ad09e093e61cea4686acbb369154446fbc0a`. Corresponding [tag CI](https://github.com/Xiye88/NotchMuse/actions/runs/42744796915) passed.
- Anonymous official DMG download returned HTTP200, 7,270,643 bytes, exact frozen SHA256 `f0aef83093c7bd0845816f4a52986d8cd3dee1d9c2381145e53c6fdd8226540c`. Source main/README/website download code are synchronized. This is a manual-install release; no automatic feed promotion or local Stable replacement occurred.
- Actual website server deployment is not complete. The old temporary connection entry is unavailable, and the bounded existing-record search found no reusable connection helper. A user question requests only the existing deployment tool/configuration location, not a password/private key in chat. No further release approval is needed.
- The verified44-file website/notes bundle is ready for the existing server layout; retain current feed and old notes/rollback when connection is restored. Do not rebuild or republish the DMG.

## v0.8.2 / Build70 — PUBLICATION_AUTHORIZED, 2026-11-10

Owner explicitly approved publication after reviewing the ready package. Publishing the frozen manual-install release and promoting the verified README/website0.8.2 download links. Runtime and package inputs remain unchanged from the verified build source443ac5a except release documents outside the build inputs. Public artifact/site verification is in progress; completion will be recorded after deployment. Official automatic feed47 stays unchanged; bilingual lyrics remain deferred.

## v0.8.2 / Build70 — publication ready, 2026-11-10

- Owner accepted Preview69 and requested source synchronization. Public main now contains `443ac5afb68d091cc154cdc5675bccea9bc37709`; [complete CI](https://github.com/Xiye88/NotchMuse/actions/runs/42741888196) passed, including Swift package tests and release/DMG checks. Twelve English labels were made explicit with values identical to their former fallback; lyric logic is unchanged from acceptance.
- Stable0.8.2/70 candidate is built and verified: signature, read-only DMG mount, 118 bundle file/link matches, Applications shortcut, mounted app self-test and all six uploaded draft asset digests. DMG SHA256: `f0aef83093c7bd0845816f4a52986d8cd3dee1d9c2381145e53c6fdd8226540c`.
- GitHub v0.8.2 is a draft, not publicly downloadable; no v0.8.2 Git tag exists yet. Website/README version changes are local and browser-tested (12 pages, download routing, consent and analytics), not deployed or pushed.
- Final public-release/download promotion is pending the separate Product Owner decision required by AGENTS.md. This will be a manual-install release; official automatic feed stays47. Bilingual lyrics are deferred.

## v0.8.2 / Build70 preparation — 2026-11-10

Owner accepted Preview69 listening/synchronization and requested pushing this update. Bilingual lyrics are deferred. Preparing a stable manual-download candidate with runtime byte-equivalent to accepted Preview69; preserve current website, private development history, and official Build47 feed. Code synchronization is authorized; public download promotion remains a separate final confirmation under the project release rule.

```text
Current status: RELEASE_PREPARATION; accepted Preview69 source frozen, GitHub sync and stable package preparation in progress.
Completed: Owner acceptance; public main and release-path inspection.
Pending confirmation: Final public release/download promotion after concrete package verification.
Key files: docs/releases/v0.8.2/; docs/project/PROJECT_HANDOFF.md.
Next step: Export accepted runtime on latest public main, verify parity, test, build stable0.8.2/70, synchronize source.
Do not repeat: Bilingual development, song/source research, private-history push, automatic feed activation, or unrelated website changes.
```

## Website three SEO fixes — 2026-11-04 (DEPLOYED)

GitHub main integrated source `9d1d50e79698d989b1bf80d53a49e19e93f7440b`; website tree `82d8ede83750e2ff111c3a8e3f8ceb1e7404fc1d`. Production `/opt/notchmuse-site/releases/20261104-seo-9d1d50e`:42GitHub static files+4retained feed/notes,46origin hashes/CSP PASS;72public requests exact-match PASS (66local,6media from production host via public Cloudflare HTTPS).12page schema/SEO/download protection PASS;public browser3/4PASS, remaining limits and original failures in report. App CI completed failure (job cancelled,no runner/steps), not PASS; unrelated App queue gate removed by PM, main rules=[]. Old release/server rollback retained. No App/Release/feed changes. Documentation-only follow-up preserves website tree; no redeploy. [Report](../reports/website/seo-3-fixes-2026-11-04.md).

## Current release — 2026-10-18

- **v0.8.1 / Build61 is PUBLIC / RELEASED**, for manual download and installation. [Release](https://github.com/Xiye88/NotchMuse/releases/tag/v0.8.1) · [Website](https://notchmuse.com) · [Completion report](V081_PUBLIC_RELEASE_COMPLETION.md).
- Annotated tag `v0.8.1` targets public source `8320271b4218431b66175bf40e203230ce8fa741`. The frozen DMG was built at `4c392efbd8da0c8abb0fdc70833575192e18d7d1`; 79 runtime/packaging inputs are byte-identical in the public release. [Provenance](../releases/v0.8.1/SOURCE_PROVENANCE.json).
- Public DMG SHA256: `d8e2bc73e22cc79919708b88539edf480b7c07f14fe67d1d9683c9d530f77851` (6,802,591 bytes). The website's 12 EN/ZH pages and all36 download CTAs point to this asset; SEO, GA4 consent and CSP are preserved.
- **Sparkle v0.8.1: NOT COMPLETED / not pushed.** Archive signature and tamper rejection passed, but real isolated Build47→61 installer/relaunch/recovery remains unverified. Official feed and its notes stay at Build47. Do not silently activate Build61.
- Local Stable47 and regular Preview60, including preferences, remain unchanged. Stable47 full rollback and v0.8.0 public assets remain available. Only the two existing resident Apps are retained.
- Developer ID/notarization and independent clean-Mac first-install tests are explicitly accepted limitations for this release. First-install/Gatekeeper/permission tests remain **NOT_TESTED**, not PASS. `PAUSED_BY_OWNER` has been explicitly lifted; do not reopen those waived gates or request an account switch.
- Lyrics algorithm remains frozen. Product Owner-accepted APT./Rubia are regression samples, not repeated manual QA tasks. No paid provider, Gateway, membership or new lyric source is included.

```text
Current status: v0.8.1 / Build61 PUBLIC / WEBSITE DEPLOYED; manual update.
Completed: Sanitized source/main/tag; frozen asset upload and public SHA256; EN/ZH materials;
12 website pages /36 CTAs; desktop/mobile and consent checks; local App/rollback protection.
Pending confirmation: None for this release. Sparkle installer E2E remains a separate uncompleted item.
Key files: docs/project/V081_PUBLIC_RELEASE_COMPLETION.md; docs/releases/v0.8.1/;
docs/reports/release/v081-public-completion/; website/.
Next step: Stop release execution; collect actual user feedback. Retain all rollback artifacts.
Do not repeat: Waived clean-Mac/signing gates, accepted-song manual QA, source/VPS research,
algorithm changes, or activation of an unqualified Sparkle update.
```

## Earlier public checkpoints (historical)

## Current status

NotchMuse **v0.8.0 Build 47 is released**. Its GitHub asset, official signed update feed, website download, and installed Stable app were verified. Media Showcase Round 2 is accepted, pushed, merged to main and deployed from source `8f4fb37`; it does not change the app or publish a new version.

## Current architecture

The macOS app lives in `MenuBarLyrics/`. Spotify and Apple Music have player adapters; NetEase, QQ Music, and Soda Music use the bundled MediaRemote bridge. `LyricsClient` tries ordered lyric providers and `TrackMatcher` conservatively validates matches. Production matcher thresholds and provider priority are frozen. Sparkle 2 uses a signed official feed; Preview uses separate identity and never enters that feed.

## Open work

README follow-up: Product Owner requested default-collapsed sponsorship details in both languages. Implemented native GitHub details/summary around the QR codes and support text; original contents preserved. GitHub GFM rendering verifies a closed disclosure and all three QR images/table retained. This small correction is synchronized to main; no website deployment is needed.

```text
Current status: README sponsorship defaults to collapsed in EN/ZH.
Completed: Native disclosure markup; original content preserved; GitHub GFM checks.
Pending confirmation: None for this README correction.
Key files: /Users/carlos/Documents/歌词/.worktrees/v08-main-integration-20260926/README.md;
/Users/carlos/Documents/歌词/.worktrees/v08-main-integration-20260926/README.zh-CN.md.
Next step: Stop after public GitHub closed/open smoke verification.
Do not repeat: Media creation, website deployment or App release work.
```

No active media task or P0. Product Owner accepted the current website and authorized push/merge/deploy without more media or page changes. The source-footage limitation and prior pause-control P2 are accepted/deferred for this version. Broader clean-Mac evidence, Developer ID/notarization and future App features remain separate work. Menu Bar Space stays paused.

## Closure handoff — 2026-10-04

```text
Current status: Media Showcase ACCEPTED / MERGED / DEPLOYED.
Completed: 8f4fb37 pushed to feature/main; both CI runs PASS; public EN/ZH README
six-media verification; production 20261004-media-8f4fb37; apex/www, Hero playback,
media bytes and unchanged appcast/release notes verified; canonical PM docs synced.
Pending confirmation: None for this task.
Key files: /Users/carlos/Documents/歌词/.worktrees/v08-main-integration-20260926/docs/project/PROJECT_STATUS.md;
/Users/carlos/Documents/歌词/.worktrees/v08-main-integration-20260926/docs/project/TASK_BOARD.md;
/Users/carlos/Documents/歌词/.worktrees/v08-main-integration-20260926/docs/project/THREAD_REGISTRY.md;
/Users/carlos/Documents/歌词/.worktrees/v08-main-integration-20260926/docs/reports/media/media-showcase-production-closure.md.
Next step: Stop this task; use main as the source of truth for future work.
Do not repeat: Media creation, page design, v0.8.0 release, App/provider/matcher changes.
```


## References

- **Start here:** [Master handoff](NOTCHMUSE_MASTER_HANDOFF.md)
- [Current status](PROJECT_STATUS.md) · [Task board](TASK_BOARD.md) · [Thread registry](THREAD_REGISTRY.md) · [Roadmap](ROADMAP.md)
- [Pre-cleanup detailed handoff](../archive/PROJECT_HANDOFF-through-v0.8.0.md) · [release evidence](../reports/v0.8.0-release-verification.md)

## Website publication — 2026-10-17

Responsibility `06_DOCS`, existing SEO chat `01a116ce-e921-70c3-ad28-40baf9e371ed`: **SYNCHRONIZED / DEPLOYED / PUBLIC HTTP VERIFIED**. Authorized source `983729a4c9e69a748c5772dcdbefc772b2f582c1` was pushed directly atop main; source CI PASS. Five distinct topics in English and Chinese (10 new URLs), home guide cards and12 sitemap URLs are live in `/opt/notchmuse-site/releases/20261017-seo-983729a`. All44 origin files match; public pages on apex/www match source. Three video transfer timeouts passed complete-hash rechecks. Local preview remains open; in-app public navigation failed with a connection error and is not counted as visual verification. Official appcast/notes preserved byte-for-byte; public App remains v0.8.0 Build47. No confirmation remains for this task. [Closure and evidence](../reports/website/seo-pages-production-2026-10-17.md).
