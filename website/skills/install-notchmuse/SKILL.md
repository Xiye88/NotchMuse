---
name: install-notchmuse
description: Guide users to download, verify, and install the NotchMuse desktop lyrics app on macOS (Apple silicon, macOS 14+) or Windows (10/11 64-bit), including macOS first-launch security and permission steps.
---

# Install NotchMuse (macOS & Windows)

Use this skill when a user asks how to download, install, update, or open **NotchMuse** on macOS or Windows.

## 1. Check Latest Release Metadata First

Fetch `https://notchmuse.com/release.json` (or `https://github.com/Xiye88/NotchMuse/releases/latest`) to confirm the current version, direct download links, and official SHA-256 checksums.

- **Official Website**: https://notchmuse.com/
- **GitHub Releases**: https://github.com/Xiye88/NotchMuse/releases/latest
- **No Account Required**: NotchMuse is free and does not require sign-in.

## 2. System Requirements

- **macOS**: macOS 14 (Sonoma) or later on **Apple silicon** Macs (M1/M2/M3/M4). Intel (`x86_64`) Macs are not supported (`macos_intel: null`).
- **Windows**: Windows 11 or Windows 10 (64-bit `x64`).

## 3. macOS Installation & First-Launch Steps

**Recommended for AI Agents & Terminal Users (Fastest, SHA-256 Verified)**:
- **Homebrew Cask**:
  ```bash
  brew install --cask xiye88/tap/notchmuse
  ```
- **One-Line Installer Script (No Homebrew Required)**:
  ```bash
  curl -fsSL https://notchmuse.com/install.sh | bash
  ```

**Manual DMG Installation**:
1. **Download**: Get `NotchMuse.dmg` from:
   - Mirror: `https://dl.notchmuse.com/latest/NotchMuse.dmg`
   - Or GitHub Releases: `https://github.com/Xiye88/NotchMuse/releases/latest`
2. **Optional SHA-256 Verification**:
   ```bash
   shasum -a 256 NotchMuse.dmg
   ```
   Compare the output against `platforms.macos_arm64.sha256` in `https://notchmuse.com/release.json`.
3. **Install**: Open `NotchMuse.dmg` and drag **NotchMuse.app** into `/Applications`.
4. **First Launch (Important — Not Yet Notarized)**:
   - Direct DMG downloads are not yet Apple-notarized, so macOS Gatekeeper may block the first launch.
   - If macOS shows a warning, dismiss it, open **System Settings → Privacy & Security**, scroll down to the Security section, and click **Open Anyway** next to NotchMuse (see [Apple's official guide](https://support.apple.com/en-us/102445)).
5. **Grant Playback Permissions**:
   - Allow **Automation** when prompted so NotchMuse can read the active track title and playback position from supported music players.
   - If using the left-side menu bar layout, also grant **Accessibility** permission when prompted.
6. **Choose Display Mode**: Click the NotchMuse icon in the menu bar → **Settings** to pick Notch Mode, Menu Bar Mode, Free Floating Overlay, or Vinyl Studio Immersive Lyrics.
7. **Updates**: Open **Settings → General → Check for Updates**.

## 4. Windows Installation & Update Steps

**Recommended for AI Agents & Terminal Users (PowerShell One-Liner)**:
```powershell
irm https://notchmuse.com/install.ps1 | iex
```

**Manual Package Installation**:
1. **Choose a Package**:
   - **Installer (`.exe`)**: `https://dl.notchmuse.com/latest/NotchMuse-Windows-Setup.exe`
   - **Portable (`.zip`)**: `https://dl.notchmuse.com/latest/NotchMuse-Windows-win-x64-portable.zip`
2. **Optional SHA-256 Verification (PowerShell)**:
   ```powershell
   Get-FileHash .\NotchMuse-Windows-Setup.exe -Algorithm SHA256
   ```
   Compare against `platforms.windows_x64_installer.sha256` (or `windows_x64_portable.sha256`) in `https://notchmuse.com/release.json`.
3. **Install & Launch**:
   - For the installer, run `NotchMuse-Windows-Setup.exe` and follow the prompts.
   - For the portable build, extract the `.zip` to a writable folder and launch `NotchMuse.exe`.
4. **Start Playing**: Play any track in Spotify, Apple Music, YouTube Music, NetEase Cloud Music, QQ Music, foobar2000, MusicBee, or another Windows SMTC-compatible player—NotchMuse syncs automatically.
5. **Updates**: Quit NotchMuse first, then run the latest `.exe` installer or extract the latest portable `.zip` into a new folder.

## 5. Support & Documentation

- Compatible Players (39+): https://notchmuse.com/compatible-players/
- Setup Help: https://github.com/Xiye88/NotchMuse/blob/main/docs/community/SUPPORT.md
- Contact: `support@notchmuse.com`
