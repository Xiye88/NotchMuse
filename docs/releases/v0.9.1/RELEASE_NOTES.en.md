# NotchMuse v0.9.1 (macOS Build 111 · Windows 0.9.1)

**A quality, reliability, and Windows packaging upgrade — 0/2,549 guard false positives across Batch 1 + Batch 2, slimmed Windows Installer + Portable `.zip`, global download CDN, and privacy-safe opt-out crash reporting.**

## Highlights

### 1. Lyrics Engine Precision & Guard Fixes (4,000-Track Batch 2 Stress Test)
- **0 / 2,549 Instrumental & Non-Vocal False Positives**: Closed the remaining `Instrumental with Background Vocals` edge case across both macOS and Windows — **0 false positives** across all 1,000 Batch 1 guards and 1,549 decidable Batch 2 guards (instrumentals, Lo-Fi, white noise/ASMR, podcasts, and soundtracks).
- **Zero Regression Across 18,000 Batch 1 Replays**: Retained **15,423 / 17,000 (90.72%)** Batch 1 vocal matches and all **103** live-recording hits bit-for-bit, while recovering additional Batch 2 tracks via preserved CV/featured-artist search attribution and stricter same-recording LRCLIB fallbacks.
- **Timeline Reversal Protection**: Reduced timeline reversal/overlap quality alerts by preferring clean same-recording lyric timelines over broken timestamps.

### 2. Windows Installer, Slimmed Build & Global CDN (`dl.notchmuse.com`)
- **Dual Windows Packaging (`~11 MB` smaller)**: Removed the legacy WinForms runtime dependency via native Win32 desktop interop and stripped unused symbols/satellites, shipping both a standard **`NotchMuse-Windows-Setup.exe`** installer and a zero-install **`NotchMuse-Windows-win-x64-portable.zip`** (~67 MB) that avoids raw naked-`.exe` browser blocks.
- **Global Download CDN (`dl.notchmuse.com`)**: Cloudflare-cached edge mirror in front of our primary origin with full HTTP `Range` resume support for fast, reliable downloads alongside GitHub Releases.
- **Windows In-App Updater**: Updated release asset resolution to prefer `NotchMuse-Windows-Setup.exe` and cleanly support both portable `.zip` and `.exe` packages.

### 3. Privacy-First Reliability & Opt-Out Diagnostics
- **SDK-Free Crash Reporting (Mac & Windows)**: Captures fatal signals/unhandled exceptions locally with automatic user home-directory path redaction and sends crash stacks strictly through NotchMuse's first-party `/t/crash/` relay (toggle off anytime in **Settings → General → Anonymous Usage Analytics**).
- **Windows Usage Analytics Parity**: Added the same lightweight, SDK-free anonymous analytics & **General** opt-out switch introduced on macOS (never collects song titles, artists, or audio).

## Downloads & Verification

- **macOS 14+ (Apple Silicon)**: `NotchMuse.dmg` (existing Mac users on v0.8.2–v0.9.0 receive this update automatically via Sparkle)
- **Windows 11/10 (x64 Installer — Recommended)**: `NotchMuse-Windows-Setup.exe`
- **Windows 11/10 (x64 Portable)**: `NotchMuse-Windows-win-x64-portable.zip`
- **Checksums**: Verified `SHA256SUMS.txt` published alongside every release asset on both GitHub Releases and `dl.notchmuse.com/v0.9.1/SHA256SUMS.txt`

## Community & Contact

- **QQ User Group**: `1137981671` ([Join Group](https://qm.qq.com/q/J6W0oSPtu0))
- **Feedback & Collaboration**: [support@notchmuse.com](mailto:support@notchmuse.com)
- **Website**: [https://notchmuse.com/](https://notchmuse.com/)
