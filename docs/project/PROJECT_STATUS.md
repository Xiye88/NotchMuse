# NotchMuse Project Status

## Windows NetEase sync — 2026-12-24

Local follow-up to preview.54 on feat/batch1-foundation, no build assigned. Artwork loads after notification. NetEase estimated playback starts with a one-time 1.6 s lead. Estimated clocks without seek support allow lyric-only calibration. Windows adapter only, shared matching unchanged. Release cross-build and 96 clock tests passed. Portable tests passed 326/330 with four known failures. Native Windows suite and live NetEase/Soda timing checks pending on Windows.

## Windows NetEase playback and correction sharing — 2026-12-20

The local candidate fills missing Windows NetEase duration and catalog ID from the queue or history. Both apps default to sharing eligible corrections in the rematch dialog. Swift build, manual lyrics, shared precision vectors, and review-service checks passed. Native CI and real Windows playback verification are pending. [Handoff](PROJECT_HANDOFF.md#windows-netease-playback-and-correction-sharing--2026-12-20)

## Active local candidate — Soda Music active playback cache — 2026-12-20

The macOS candidate on `feat/batch1-foundation` adds the active playback cache after a QueueCache miss, observes both timestamps and favors validated Soda word timing at the same identity tier. The Swift build and offline regressions pass. Host Preview Build 117 playback is pending. [Handoff](PROJECT_HANDOFF.md#soda-music-active-playback-cache--2026-12-20)

## Immersive lyric sweep timing fix — 2026-12-20

Local candidate complete on `feat/batch1-foundation`. The macOS immersive sweep now uses word highlights and laid-out glyph widths with bounded forward smoothing and immediate reset behavior. Swift build, timing (153), bilingual (23), and manual lyric checks passed. Host Preview Spotify/Soda real-device verification remains pending. No release or deployment.

## WP3–WP5 lyrics corrections — 2026-12-19

Local macOS build passed. WP4 uses an isolated review queue and loopback tests. WP5 final verification is in progress. No VPS deployment. [Handoff](PROJECT_HANDOFF.md)

## Online web tools Phase 2 — 2026-12-04

**Local verification passed.** Phase 2 is on `feat/web-tools-phase2`. The browser tests used live LRCLIB/iTunes catalogs and a loopback LLM fixture. Neon screenshot review and confirmation of the live provider key are pending. [Handoff and verification](PROJECT_HANDOFF.md#online-web-tools-phase-2--2026-12-04)

## Online web tools Phase 1 — 2026-12-04

**Local candidate** — Bilingual Lyrics Downloader and Lyrics Card Generator are implemented on `feat/web-tools-phase1`. Tools and guides browser suites passed. [Handoff and verification](PROJECT_HANDOFF.md#online-web-tools-phase-1--2026-12-04)

## macOS anonymous usage analytics — 2026-12-01

Implemented locally on `main` for Gemini audit. Debug build, full self-test with desktop focus case skipped, localization parity and standalone lyric-selection and updater checks passed. The Command Line Tools installation lacks XCTest. [Handoff](PROJECT_HANDOFF.md#macos-anonymous-usage-analytics--2026-12-01)

## Track A/B/C results — 2026-11-12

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

## Current release — 2026-10-18

- **v0.8.1 / Build61 is PUBLIC / RELEASED**, for manual download and installation. [Release](https://github.com/Xiye88/NotchMuse/releases/tag/v0.8.1) · [Website](https://notchmuse.com) · [Completion report](V081_PUBLIC_RELEASE_COMPLETION.md).
- Annotated tag `v0.8.1` targets public source `8320271b4218431b66175bf40e203230ce8fa741`. The frozen DMG was built at `4c392efbd8da0c8abb0fdc70833575192e18d7d1`; 79 runtime/packaging inputs are byte-identical in the public release. [Provenance](../releases/v0.8.1/SOURCE_PROVENANCE.json).
- Public DMG SHA256: `d8e2bc73e22cc79919708b88539edf480b7c07f14fe67d1d9683c9d530f77851` (6,802,591 bytes). The website's 12 EN/ZH pages and all36 download CTAs point to this asset; SEO, GA4 consent and CSP are preserved.
- **Sparkle v0.8.1: NOT COMPLETED / not pushed.** Archive signature and tamper rejection passed, but real isolated Build47→61 installer/relaunch/recovery remains unverified. Official feed and its notes stay at Build47. Do not silently activate Build61.
- Local Stable47 and regular Preview60, including preferences, remain unchanged. Stable47 full rollback and v0.8.0 public assets remain available. Only the two existing resident Apps are retained.
- Developer ID/notarization and independent clean-Mac first-install tests are explicitly accepted limitations for this release. First-install/Gatekeeper/permission tests remain **NOT_TESTED**, not PASS. `PAUSED_BY_OWNER` has been explicitly lifted; do not reopen those waived gates or request an account switch.
- Lyrics algorithm remains frozen. Product Owner-accepted APT./Rubia are regression samples, not repeated manual QA tasks. No paid provider, Gateway, membership or new lyric source is included.

## Earlier checkpoints (historical; current release above supersedes them)


Last reviewed: 2026-10-17. [Master handoff](NOTCHMUSE_MASTER_HANDOFF.md) is the project entry point; older checkpoints are in [the archive](../archive/).

## Current

- Public: **v0.8.0, Build 47, RELEASED**. GitHub Release, signed official Sparkle feed, website download, and installed Stable app were verified in [release evidence](../reports/v0.8.0-release-verification.md).
- Stable: `/Applications/NotchMuse.app`. Isolated, non-public development app: `/Applications/NotchMuse Preview.app`.
- Media Showcase Round 2: **ACCEPTED / MERGED / DEPLOYED**. Product Owner accepted the current visuals and explicitly authorized closure. Source `8f4fb378e54c658246757a336810394d332efbd3` is on GitHub main and the feature branch; official site deployment `20261004-media-8f4fb37` is verified. [Closure evidence](../reports/media/media-showcase-production-closure.md).
- No active App feature or release work. Menu Bar Space is experimental, paused, archived, and absent from Stable.
- The repository cleanup is complete. The active media correction creates no App version or release.

## Blockers and next

- No blocker for the already-published v0.8.0.
- Media task complete; EN/ZH GitHub main READMEs load all six media classes. Feature and promoted main CI PASS. Current source-footage limitation and prior pause-control P2 are accepted/deferred for this version; no further media/page work is authorized by this closure.
- Clean-Mac feedback, Developer ID/notarization and future App features remain separate tasks.
- Current `00_PM` has adopted the master handoff; the former long PM remains ready for archival.

## Website publication — 2026-10-17

Responsibility `06_DOCS`, existing SEO chat `01a116ce-e921-70c3-ad28-40baf9e371ed`: **SYNCHRONIZED / DEPLOYED / PUBLIC HTTP VERIFIED**. Authorized source `983729a4c9e69a748c5772dcdbefc772b2f582c1` was pushed directly atop main; source CI PASS. Five distinct topics in English and Chinese (10 new URLs), home guide cards and12 sitemap URLs are live in `/opt/notchmuse-site/releases/20261017-seo-983729a`. All44 origin files match; public pages on apex/www match source. Three video transfer timeouts passed complete-hash rechecks. Local preview remains open; in-app public navigation failed with a connection error and is not counted as visual verification. Official appcast/notes preserved byte-for-byte; public App remains v0.8.0 Build47. No confirmation remains for this task. [Closure and evidence](../reports/website/seo-pages-production-2026-10-17.md).
