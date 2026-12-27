# NotchMuse Task Board

## 0.9.4 · feat/batch1-foundation · 75b0cee · 2026-12-27

Windows KuGou adapter implemented locally. Playing SMTC sessions keep priority in automatic mode. The Windows-only bridge uses the marquee, UI Automation and WASAPI. Verified local KRC candidates reuse the existing recording checks. No macOS change or build number assigned. Release cross-build clean. Targeted portable checks 119/119. Full portable suite 384/388, same four Chinese conversion failures as HEAD (376/380). No implementation blocker. Next verify Windows playback, pause, minimization, seeking, delayed cache writes and SMTC switching on device.

## 0.9.4 · feat/batch1-foundation · a08b5ea · 2026-12-26

Local changes, no new build. Windows browser SMTC selection and labels, installer shutdown, notchmuse.com direct routing and bilingual feedback consent/429 handling implemented. Release cross-build clean, 145 portable checks and Swift vectors passed. Mac self-tests passed except skipped display focus. Two additional traditional Chinese vectors fail on macOS at HEAD too. Next: Windows ISCC, tray upgrade, live playback and feedback UI checks.

## v0.9.5 Candidate work (from v0.9.4 First-Principles & Adversarial Audit — 2026-12-24)

1. [x] **双端反馈隐私勾选文案对齐**：将 Windows（`FeedbackWindow.xaml.cs`）与 macOS（`zh-Hans Localizable.strings`）中文勾选框文案更新为明确说明包含当前播放歌曲及歌词源信息，与英文版及隐私承诺完全一致。
2. [x] **Windows Inno Setup 覆盖升级自动关闭旧进程**：在 `NotchMuseWindows/installer/NotchMuse.iss` 补充自动关闭运行中 `NotchMuse.exe`（`CloseApplications` / 进程检测），消除覆盖安装时的文件占用报错。
3. [x] **Windows `ResilientHttpHandler` 直连优先补全 `notchmuse.com`**：将 `notchmuse.com` 加入 `DirectPreferredDomains`，避免系统代理异常时反馈提交与更新检测白等 3.5 秒。
4. **低频边界打磨**：
   - [x] 双端反馈窗口针对服务端 `429` 限流单独给出「提交太频繁，请稍后再试」提示；
   - [ ] 按用户反馈评估网易云超大 `webdb.dat` 查询优化及自定义缓存目录读取。

## v0.9.4 Shipped (2026-12-24 · `1f7fc4b` · macOS Build 114 / Windows 0.9.4)

- 已全量发布 GitHub Release `v0.9.4`、HK VPS `dl.notchmuse.com/latest/`、`announcements.json`、`appcast.xml`（Sparkle DMG 下载已切至 `dl.notchmuse.com/v0.9.4/NotchMuse.dmg`）及飞书 App/网页来源区分标签。

## 0.9.4-preview.57 · feat/batch1-foundation · b11bbe1

Local, no new build. Device pass except Windows feedback 403. In progress: request headers, Windows direct updates and Mac feedback. Pending cross-platform checks and native UI verification.

## Windows timeline and feedback — 2026-12-24

Local candidate on `feat/batch1-foundation` based on `0cc5497`, Windows preview.54, no new build assigned. Player seek capability gates slider and lyric clicks. NetEase has a dismissible read-only reminder. The sidebar opens bilingual in-app feedback with optional diagnostics. Windows UI only, no matching changes. Release cross-build passed. All eight new tests passed. Portable results 334/338 versus 326/330 on baseline with the same four failures. Native Windows suite, live player checks and end-to-end delivery pending.

## Windows NetEase sync — 2026-12-24

Local follow-up to preview.54 on feat/batch1-foundation, no build assigned. Artwork loads after notification. NetEase estimated playback starts with a one-time 1.6 s lead. Estimated clocks without seek support allow lyric-only calibration. Windows adapter only, shared matching unchanged. Release cross-build and 96 clock tests passed. Portable tests passed 326/330 with four known failures. Native Windows suite and live NetEase/Soda timing checks pending on Windows.

## Windows lyrics routing and NetEase web database — 2026-12-24

- **Local candidate complete** on `feat/batch1-foundation`. The Windows cross-build and 21 targeted offline cases passed. Native Windows CI and real-device checks remain pending. [Handoff](PROJECT_HANDOFF.md#windows-lyrics-routing-and-netease-web-database--2026-12-24)

## Windows NetEase 3.x audio cache — 2026-12-24

- **Local candidate complete** on `feat/batch1-foundation`. Cache indexing, recording identity, estimated duration, and fast-path fixtures passed. Native Windows CI and real NetEase playback verification remain open. [Handoff](PROJECT_HANDOFF.md#windows-netease-3x-audio-cache--2026-12-24)

## Windows real-device lyric and seek regressions — 2026-12-20

- **LOCAL CANDIDATE COMPLETE** on `feat/batch1-foundation`. Fixed Windows slider click seeking, unknown-duration NetEase consensus selection, local queue/history duplicate and collaborator matching, and manual NetEase catalog search. Added xUnit coverage for all three bug groups.
- Swift build and `scripts/test_lyrics_selection.sh` passed locally. Native Windows CI and real Windows playback verification remain open because this host has no .NET SDK.

## Windows NetEase playback and correction sharing — 2026-12-20

Local candidate complete. Swift and correction service checks passed. Native Windows CI must run the queue/history and exact-ID xUnit fixtures, followed by Windows NetEase playback verification. [Handoff](PROJECT_HANDOFF.md#windows-netease-playback-and-correction-sharing--2026-12-20)

## Windows Soda and lyrics corrections — 2026-12-20

In progress on `feat/batch1-foundation`. Port the Soda cache and WP1–WP4, add offline xUnit regressions and validate through native Windows CI and the owner’s playback test.

## AMLL word-timed lyrics — 2026-12-20

- In progress on macOS and Windows. [Handoff](PROJECT_HANDOFF.md#amll-word-timed-lyrics--2026-12-20)

## Soda Music entries title matching — 2026-12-20

- **LOCAL CANDIDATE COMPLETE** on `feat/batch1-foundation`. Build, selection, manual lyrics and shared Swift vectors passed. The local cache resolves both title variants to the official ID. Host Preview playback and Windows CI remain open. [Handoff](PROJECT_HANDOFF.md#soda-music-entries-title-matching--2026-12-20)

## Soda Music active playback cache — 2026-12-20

- **LOCAL CANDIDATE COMPLETE** on `feat/batch1-foundation`. The macOS active playback cache feeds the official H5 lookup after a QueueCache miss. Build, selection, timing, manual lyrics and shared Swift precision checks passed. Host Preview Build 117 playback is pending.

## Real-device lyric regressions — 2026-12-20

- **State**: LOCAL CANDIDATE COMPLETE / host verification open
- **Scope**: Fixed immersive long-note sweep redraw starvation, added a 360-frame regression, added Soda QueueCache mtime detection with one retry per track, and included Soda in manual candidate search.
- **Verification**: Swift build, timing (155), selection (76/76), and manual lyrics scripts pass.
- **Open**: Host Preview Build 116 real-device long-note and Soda track-switch verification. No release or deployment.

## Active — Soda Music QueueCache lyrics bridge — 2026-12-20

- **State**: LOCAL CANDIDATE COMPLETE / host verification open
- **Scope**: Add read-only QueueCache indexing and H5 `seo_track` KRC lookup to the macOS Soda lyrics source, with offline fixtures and the requested Swift/provider/timing/manual verification.
- **Open**: Host Preview Build 115 real-device Soda playback verification.
- **Release**: No public release, deployment, or GitHub synchronization in this task.

## Immersive lyric sweep timing fix — 2026-12-20

- **LOCAL CANDIDATE COMPLETE** on `feat/batch1-foundation`: passed `swift build --disable-sandbox --package-path MenuBarLyrics`, `scripts/test_lyrics_timing.sh` (153), `scripts/test_bilingual_lyrics.sh` (23), and `scripts/test_manual_lyrics.sh`. Host Preview Spotify/Soda real-device verification remains open. No release or deployment.

## WP3–WP5 lyrics corrections — 2026-12-19

- WP3 and WP4 implemented locally on `feat/batch1-foundation`. Manual Match opens the rematch sheet. Consent is per correction, local imports stay private and publication requires explicit evidence.
- WP5 offline gate in progress. See [handoff](PROJECT_HANDOFF.md) for operation, scope and remaining checks.

## WP2 source and WP3 manual lyrics — 2026-12-19

Local WP3 UI integration complete on `feat/batch1-foundation` (v0.9.2, macOS Build 112 baseline). Rematch uses the shared manual store, recording-scoped evidence, a player recheck before writes and reversible offset previews. Swift build and standalone manual, timing (147) and bilingual (23) checks passed. Optional real YRC fixture unavailable. No live provider or seven-platform benchmark run. Host Preview playback, track switching, offset cancellation and light/dark screenshots remain pending.

## WP2 Immersive Lyrics Studio polish — 2026-12-19

- **LOCAL CANDIDATE COMPLETE**: Fixed live artwork retention in the 60fps immersive update path, centered the Studio information stack, added artwork shadow and placeholder treatment, refined source pill typography, made the transport bar responsive, replaced the volume text label with an SF Symbol control, and removed the lyrics scroller. Swift package build and Free Lyrics self-test passed. Real-device screenshot verification remains open.

## Cloudflare Geo-Scoped Analytics Consent Banner — 2026-12-07

- **COMPLETED (`feat/geo-consent-banner`)**: Scoped automatic `[data-analytics-consent]` popup to EEA/UK/CH visitors via `/cdn-cgi/trace` (`loc=`) + `sessionStorage` cache while keeping footer `[data-analytics-settings]` accessible globally, and updated `test-analytics.cjs`, `test-guides.cjs`, and `test-showcase.cjs`.

## GA4 Consent Mode v2 Realtime Fix — 2026-12-07

- **COMPLETED (`feat/ga4-realtime-consent`)**: Default `analytics_storage: 'granted'` outside EEA/UK/CH, preserve `region` `'denied'` default inside EEA/UK/CH, only wipe `_ga*` cookies when `choice === 'denied'`, and update `website/test-analytics.cjs` & `website/test-guides.cjs` (all 4 Playwright suites passing).

## Issue #1 Batch 1 Windows Taskbar Guide Publication — 2026-12-07

- **PUBLISHED (`feat/seo-guides-batch1-win-taskbar`, `Refs #1`, `Refs #2`)**: Promoted `/guides/spotify-taskbar-lyrics-windows/` from draft to live `website/` per user override (reusing Nov 28, 2026 Win11 capture + source-grounded behavior), updated `/guides/` (`4` guides), `/windows/`, `how-to-keep-spotify-lyrics-on-screen/`, `sitemap.xml` (`43` URLs), `llms.txt`, and `website/test-guides.cjs`, and removed `docs/drafts/guides/spotify-taskbar-lyrics-windows.html`.

## Issue #1 & #2 Batch 1 SEO Release — 2026-12-07

- **BATCH 1 COMPLETED (`feat/seo-guides-batch1`, `Refs #1`, `Refs #2`)**: Built `/guides/` hub + 3 published EN guides, kept Windows Taskbar troubleshooting guide as unpublished draft in `docs/drafts/guides/spotify-taskbar-lyrics-windows.html` pending Win 10/recovery recordings, and updated the 5 Batch 1 product pages (`/spotify-lyrics-mac/`, `/zh/spotify-lyrics-mac/`, `/windows/`, `/floating-lyrics-mac/`, `/menu-bar-lyrics/`), `sitemap.xml`, `llms.txt`, and `website/test-guides.cjs`. `test-language.cjs`, `test-guides.cjs`, `test-analytics.cjs`, `test-showcase.cjs`, and `git diff --check` all passed. Issues #1 & #2 remain open for multi-monitor/Win 10 verification and Batch 2/3.

## VPS download compatibility — 2026-12-05

**Verified locally.** Release path, legacy Windows redirect, and disconnect handling passed all 39 VPS unit tests. [Handoff](PROJECT_HANDOFF.md#vps-download-compatibility--2026-12-05)

## v0.9.1 website downloads — 2026-12-05

- **Completed — releasing v0.9.1.** Updated public pages, download analytics, and website tests for `NotchMuse-Windows-Setup.exe` and `NotchMuse-Windows-win-x64-portable.zip`.

## Batch 2 Round 2 — 2026-12-05

- **已合入 `main` 准备发布 `v0.9.1`** — Batch 2 新增 10 组命中，守卫误配归零（Batch 1+2 合计 `0/2,549`），时轴告警减少 4 组。Batch 1 无回退，双端测试通过。 [对比报告](../benchmarks/batch2_round2_comparison.md)

## Batch 2 Round 1 — 2026-12-04

- **全量基线已验收** — 4,000 首、20,000 条原型、4,000 条原始元数据对照零联网逐条回放。人声命中 10,145/18,000（56.4%），守卫误配 5/2,000 组，451 组待判定，命中质量告警 125 组。 [全量报告](../benchmarks/batch2_4000_baseline_report.md)

## Crash reporting & Sentry — 2026-12-05

**Completed & Live.** Implemented VPS `/t/crash/` relay + SQLite deduplication + live Sentry Cloud DSN forwarding, weekly WAU/retention/duration telemetry, macOS `CrashSignalSupport`/`CrashReporter.swift`, and Windows `CrashReporter.cs`. [Handoff](PROJECT_HANDOFF.md#crash-reporting--sentry-relay--2026-12-05)

## Windows and web tools pre-release work — 2026-12-05

**Verified on CI (`148/148 PASS`).** Deliverable A, Windows analytics and Win32 interop, updater asset selection, and dual packaging (`Setup.exe` + `portable.zip`) are verified and queued for `v0.9.1`. [Handoff](PROJECT_HANDOFF.md#windows-and-web-tools-pre-release-work--2026-12-05)

## Download mirror — 2026-12-05

**Completed** — Added `dl.notchmuse.com` download origin routing with Cloudflare Edge Cache, switched all 38 website HTML pages, updated Windows page trust/checksum notes, and verified locally & live. [Handoff](PROJECT_HANDOFF.md#download-mirror--2026-12-05)

## Online web tools Phase 2 — 2026-12-04

**Completed & Live** — Backend, bilingual pages, cross-tool handoffs, and analytics checks verified live with Gemma 4. [Handoff and verification](PROJECT_HANDOFF.md#online-web-tools-phase-2--2026-12-04)

## Online web tools Phase 1 — 2026-12-04

**Completed & Live** — Both bilingual tools, VPS API, handoffs, private analytics and navigation live. [Handoff and verification](PROJECT_HANDOFF.md#online-web-tools-phase-1--2026-12-04)

## Batch 1 Round 3 终局收尾 — 2026-12-04

- **本地验收通过，待 Gemini 审阅** — 全量守卫误配 29 → 0，22 组待判定，103 组 Live 正配全部保留。人声命中 90.62% → 90.72%，逐项零回退。全量回放零联网、零缺包。双端共用黄金向量，Windows 可移植测试 69/69，macOS 四套歌词脚本与完整自测通过。 [终局报告](../benchmarks/batch1_round3_final_report.md)

## Batch 1 歌词匹配全量体检 — 2026-12-04

- **待 Gemini 审阅** — 18,000 组评测完成，21,600 条含对照记录全部通过零联网逐条回放。人声 90.6%，守卫 29 组误配、22 组待判定。429 为 0，LRCMux 5xx 为 6，均已取得终态快照。等待决定 Round 3 收尾范围与合并时机。 [全量报告](../benchmarks/batch1_3600_audit_report.md)

## 歌词匹配 Round 2 — 2026-12-03

- 精准修复完成，YouTube 门禁待决策 — 双端清洗与匹配修复已提交，450 首回放逐行一致，总体 93.2%，本地 93.2%，YouTube 83.8%，守卫固定分母零误配。汽水本机 Accessibility 未暴露歌词文本。 Round 2 对比见 docs/benchmarks/lyrics_round2_comparison.md。

## 歌词匹配基准 Round 1 — 2026-12-03

- **450 首正式基线已完成，等待 Gemini 审阅** — 五活跃源完成 2,250 个原型评测，配对控制和零联网回放验收通过。汽水真实专项待后续采集。 [Round 1 报告](../benchmarks/lyrics_4000_baseline_report.md)

## macOS anonymous usage analytics — 2026-12-01

- **Ready for Gemini audit** — Local SDK-free analytics, General opt-out and bilingual privacy wording. Debug build, offline self-tests and 262-key localization parity passed. XCTest and desktop focus verification remain open. [Handoff](PROJECT_HANDOFF.md#macos-anonymous-usage-analytics--2026-12-01)

## v0.9.0 website and repository preview — 2026-11-28

- **Ready for Gemini review** — Bilingual website and READMEs implemented. Local references, language test, showcase test and four-page browser smoke test passed. Existing sitemap and analytics test conflicts reproduced on the base commit. Public Windows download depends on the v0.9.0 asset.

## Local Preview updater delivery — 2026-11-12

Local0.8.3 Preview71 passed build/packaged self-tests, no-update quiet startup, visible default-ON independent switches and actual signed loopback71→72 automatic download/install/relaunch (no manual check/install action;72 is a same-runtime test fixture). Installed `/Applications/NotchMuse Preview.app` now shows Build72. Daily timer logged delay/interval86400. Original69 rollback retained; first delivery failed startup verification and successfully rolled back, repeat delivery passed.36 policy/preferences/delegate checks +3 packaging configs and lifecycle tests passed. Full XCTest unavailable in CLT (missing XCTest). Actual24-hour wait, offline UI, corrupted-package installer and long-running prepared-update UI remain untested; do not mark full updater qualification complete. Public0.8.2/70 unchanged. Shared future runtime source is intentional, only Preview packaged/delivered; Preview fixture identity was checked before signing. Evidence: PM preview-updater-20261110/preview-verification.json.

## IN_PROGRESS — local Preview updater development, 2026-11-10

Owner explicitly authorizes direct coding and local Preview delivery: startup quiet checks (only new updates notify), independent automatic-update toggle default ON for unset preferences, respect explicit OFF, and checks while long-running. PM selects daily checks via existing Sparkle scheduler. Implementation/test plan: docs/superpowers/plans/2026-11-10-preview-updater.md. Public Stable70, official feed, GitHub release and website remain unchanged; no push/publication authorized for this new candidate. Preserve accepted Preview69 for rollback; next candidate >70.

## Owner decision — next-version updater and permanent notes rule, 2026-11-10

- NEXT_VERSION / NOT_IMPLEMENTED: check for available updates when the app opens, and add a separate user-opted-in automatic-download/install checkbox. Preserve update preferences, signed Stable validation and a usable old app on failure; verify install/relaunch before claiming completion. Current0.8.2 remains scheduled checking plus consented installation.
- PERMANENT: release notes must be equally complete in English and Chinese, with a short opening overview/language cue, English first and full Chinese below. This applies to the actual popup, GitHub and website. Owner accepts current0.8.2 wording unchanged. See [release policy](RELEASE_POLICY.md).
- This turn records requirements locally only; no app implementation, build, feed/site change, GitHub push or new release.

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

## v0.8.2 / Build70 — release preparation, 2026-11-10

- Product Owner accepted Preview69 listening/synchronization and requested this update; bilingual lyrics remain deferred.
- Public-source integration is based on latest main `2a63580`, exporting only accepted app/test/scripts changes. Runtime and packaging inputs match accepted Preview69; provenance is in [v0.8.2](../releases/v0.8.2/SOURCE_PROVENANCE.json). Current website SEO tree is preserved.
- Related offline timing/selection/provider/recovery/diagnostics and update-feedback checks pass. Stable0.8.2/70 package preparation is in progress. Complete local XCTest remains unavailable in the current Command Line Tools environment; CI status will be recorded separately.
- Public download and website promotion require the final publication confirmation separately from source synchronization. The official automatic-update feed stays at the last qualified Build47; this candidate is for manual installation.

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

## Current task disposition

| Work | State | Next action |
| --- | --- | --- |
| Build61 source, tag, GitHub assets, EN/ZH README/notes, CHANGELOG | DONE / PUBLIC | Keep published artifact immutable. |
| Website download/version update; preserve growth infrastructure | DONE / DEPLOYED | Monitor actual user reports; no redesign. |
| v0.8.1 Sparkle installer qualification | NOT COMPLETED / MANUAL UPDATE | Separate bounded updater task when a safe isolated session is available; no feed change now. |
| Developer ID / notarization / independent clean-Mac test | DEFERRED / ACCEPTED LIMITATIONS | Do not repeatedly request these for v0.8.1. |
| Lyrics matching and accepted-song manual QA | FROZEN | Only reproduce common regressions with evidence; no single-song development loop. |

## Earlier checkpoints (historical; current release above supersedes them)


Last reviewed: 2026-10-17. Detailed historical checklists are [archived](../archive/TASK_BOARD-through-v0.8.0.md).

## Active

None. Media Showcase closure is complete; no App development or release task is active.

## Recently completed

- README sponsorship: English/Chinese QR codes and support text placed in a native GitHub disclosure, closed by default; GitHub GFM rendering and original-content preservation verified.

- Media Showcase Round 2: Product Owner accepted the current visuals; `8f4fb37` pushed to feature and fast-forwarded/pushed to main; feature/main CI PASS; production `20261004-media-8f4fb37` verified. EN/ZH READMEs load Hero poster, Status Bar/Notch/Appearance GIFs and both Settings screenshots. [Evidence](../reports/media/media-showcase-production-closure.md).

- v0.8.0 Build 47: Product Owner accepted Preview; regular GitHub Release, public DMG, signed official appcast, website download, installed Stable, and verification evidence completed.
- Stable and Preview remain isolated. Historical release notes and QA evidence are retained.

## Backlog — start only as a new task

- Real-user feedback; any future physical-notch footage or pause-control work requires a new task. Current visuals are accepted and retained.
- Developer ID signing/notarization and wider clean-Mac testing.
- Native Player Lyrics fallback, Intel support, or new players only after separate product/technical review.
- Menu Bar Space: **PAUSED / ARCHIVED**; not a Stable feature.

## Website publication — 2026-10-17

Responsibility `06_DOCS`, existing SEO chat `01a116ce-e921-70c3-ad28-40baf9e371ed`: **SYNCHRONIZED / DEPLOYED / PUBLIC HTTP VERIFIED**. Authorized source `983729a4c9e69a748c5772dcdbefc772b2f582c1` was pushed directly atop main; source CI PASS. Five distinct topics in English and Chinese (10 new URLs), home guide cards and12 sitemap URLs are live in `/opt/notchmuse-site/releases/20261017-seo-983729a`. All44 origin files match; public pages on apex/www match source. Three video transfer timeouts passed complete-hash rechecks. Local preview remains open; in-app public navigation failed with a connection error and is not counted as visual verification. Official appcast/notes preserved byte-for-byte; public App remains v0.8.0 Build47. No confirmation remains for this task. [Closure and evidence](../reports/website/seo-pages-production-2026-10-17.md).
