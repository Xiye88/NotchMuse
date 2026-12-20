# NotchMuse v0.9.3

Build 113 · macOS 14+ (Apple Silicon) & Windows 11/10 (x64)

## 1. Studio Layout Upgrade & Silky 60 FPS Word Sweep (macOS & Windows)
- **Refined Studio dual-column layout**: Centered album artwork with cleaner visual hierarchy, reliable artwork updates on track switches, and a compact responsive bottom transport dock.
- **Smooth 60 FPS word-timed sweep**: Fixed redraw starvation on sustained long notes so karaoke-style word progress tracks real vocals smoothly without sudden jumps.

## 2. Manual Lyrics Match & Per-Track Timing Offset (macOS & Windows)
- **One-click multi-source search**: When lyrics are missing or you prefer another version, click **Manual Match** to search across providers, preview synced lines live, and switch immediately.
- **Per-track offset & LRC import**: Fine-tune timing per song (`±0.1s` / `±0.5s`), import local `.lrc` files, and optionally share anonymous lyric mappings to help improve matching for everyone (enabled by default, opt-out anytime, never uploads local LRC or personal data).

## 3. Soda Music Deep Integration & Instant Matching (macOS & Windows)
- **Official word-timed KRC lyrics**: Both macOS and Windows now support official word-timed lyrics for Soda Music tracks, dramatically improving hit rates on trending songs.
- **Sub-second track switching & click-to-seek**: Soda Music matches now return in under a second without waiting on slow fallback sources, and the Windows progress bar supports instant single-click seeking anywhere on the rail.

## 4. AMLL Open Word-Timed Source & Batch 3 Quality Hardening
- **AMLL TTML lyrics source**: Integrated the CC0-licensed `amll-ttml-db` word-timed lyrics catalog on both platforms for richer pop and international coverage.
- **Batch 3 Stage 2 quality audit**: Improved vocal hit rate with zero regressions across 53,000 benchmark prototypes.
- **Windows background stability**: Reduced idle CPU usage, tightened process isolation, and localized lyric source labels in Chinese UI.

## Community & Support
- QQ User Group: **1137981671** (https://qm.qq.com/q/J6W0oSPtu0)
- Email: support@notchmuse.com
- GitHub: https://github.com/Xiye88/NotchMuse
