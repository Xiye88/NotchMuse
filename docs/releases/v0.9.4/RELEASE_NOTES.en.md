# NotchMuse v0.9.4

Build 114 · macOS 14+ (Apple Silicon) & Windows 11/10 (x64)

## 1. Windows NetEase Cloud Music 3.x Matching Breakthrough
- **Local cache & database track resolution**: Read-only lookup of NetEase Cloud Music 3.x local cache (`.idx`/`.uc`) and `webdb.dat` restores real song IDs and track durations even when SMTC reports `00:00`, dramatically boosting lyrics hit rates.
- **Resilient direct/proxy networking**: IPv4-first HTTP routing with automatic direct-first for domestic lyric sources and proxy fallback fixes `3.5s` timeouts under system proxies.
- **Smoother start & clear read-only timeline**: Asynchronous album-art loading removes track-switch stalls, zero-lead startup prevents lyrics running early, startup grace period eliminates flashing SMTC alerts, and a dismissible notice clearly explains NetEase's Windows seek limitation (while Soda Music, Spotify, and QQ Music retain full two-way sync).

## 2. In-App Feedback Entry (macOS & Windows)
- **One-click sidebar feedback**: Both macOS and Windows now include a dedicated **Send Feedback** entry right above the bottom-left version banner, with localized English & Simplified Chinese UI.
- **Faster troubleshooting**: Submit bug reports, missing/wrong lyrics, or feature ideas directly in-app with optional version/player diagnostics and one-click QQ group copy.

## 3. Direct VPN-Free Windows Updates
- **Reliable China & global update checks**: Windows now checks `notchmuse.com/announcements.json` first and downloads installers directly from `dl.notchmuse.com/latest/NotchMuse-Windows-Setup.exe`, falling back to GitHub only when needed.

## Community & Support
- QQ User Group: **1137981671** (https://qm.qq.com/q/J6W0oSPtu0)
- Email: support@notchmuse.com
- GitHub: https://github.com/Xiye88/NotchMuse
