#!/usr/bin/env bash
set -euo pipefail

fail() {
  printf 'NotchMuse: %s\n' "$*" >&2
  exit 1
}

if [[ $(uname -s) != Darwin || $(uname -m) != arm64 ]]; then
  fail 'Requires macOS 14 or later on Apple Silicon. On Windows, visit https://notchmuse.com/windows/'
fi
version=$(sw_vers -productVersion)
[[ ${version%%.*} -ge 14 ]] || fail "Requires macOS 14 or later. Found macOS $version."

WORK_DIR=$(mktemp -d "${TMPDIR:-/tmp}/notchmuse.XXXXXXXX")
MOUNT_DIR="$WORK_DIR/volume"
DMG_PATH="$WORK_DIR/NotchMuse.dmg"
STAGE=''
DEST=''
attach_started=0

cleanup() {
  local status=$?
  trap - EXIT
  set +e
  if [[ -n $STAGE && -d $STAGE ]]; then
    if [[ -e $STAGE/previous.app ]]; then
      printf 'Previous installation retained at %s/previous.app\n' "$STAGE" >&2
    else
      rm -rf -- "$STAGE"
    fi
  fi
  if (( attach_started )); then
    if ! hdiutil detach -quiet "$MOUNT_DIR" 2>/dev/null; then
      if ! rmdir "$MOUNT_DIR" 2>/dev/null; then
        printf 'Could not detach the disk image. Eject it and remove %s manually.\n' "$WORK_DIR" >&2
        exit 1
      fi
    fi
  fi
  rm -rf -- "$WORK_DIR"
  exit "$status"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
trap 'exit 129' HUP

fetch() {
  curl -fsSL --proto '=https' --proto-redir '=https' --connect-timeout 15 --retry 2 "$1" -o "$2"
}

repo='https://github.com/Xiye88/NotchMuse/releases'
tag=${NOTCHMUSE_VERSION:-}
if [[ -z $tag ]]; then
  if fetch 'https://api.github.com/repos/Xiye88/NotchMuse/releases/latest' "$WORK_DIR/release.json"; then
    tag=$(plutil -extract tag_name raw -o - "$WORK_DIR/release.json" 2>/dev/null) || tag=''
  fi
fi
if [[ -n $tag ]]; then
  [[ $tag =~ ^[A-Za-z0-9][A-Za-z0-9._+-]*$ ]] || fail 'Invalid release tag.'
  base="$repo/download/$tag"
  dmg_url="$base/NotchMuse.dmg"
else
  base="$repo/latest/download"
  dmg_url='https://dl.notchmuse.com/latest/NotchMuse.dmg'
fi

printf 'Downloading NotchMuse %s...\n' "${tag:-latest}"
fetch "$dmg_url" "$DMG_PATH" || fail 'Disk image download failed.'
if fetch "$base/SHA256SUMS" "$WORK_DIR/SHA256SUMS"; then
  expected=$(awk 'NF == 2 && $2 ~ /^\*?(\.\/)?NotchMuse\.dmg$/ {print tolower($1)}' "$WORK_DIR/SHA256SUMS" | tr -d '\r')
  [[ $expected =~ ^[0-9a-f]{64}$ ]] || fail 'Missing, invalid or ambiguous NotchMuse.dmg checksum.'
  actual=$(shasum -a 256 "$DMG_PATH")
  [[ ${actual%% *} == "$expected" ]] || fail 'SHA-256 mismatch. Installation aborted.'
  printf 'SHA-256 verified.\n'
else
  printf 'SHA256SUMS unavailable. Continuing without checksum verification.\n' >&2
fi

mkdir "$MOUNT_DIR"
attach_started=1
hdiutil attach -nobrowse -quiet -mountpoint "$MOUNT_DIR" "$DMG_PATH"
APP="$MOUNT_DIR/NotchMuse.app"
[[ -d $APP && ! -L $APP ]] || fail 'Disk image is missing NotchMuse.app.'

if ! STAGE=$(mktemp -d '/Applications/.notchmuse.XXXXXXXX' 2>/dev/null); then
  mkdir -p "$HOME/Applications"
  STAGE=$(mktemp -d "$HOME/Applications/.notchmuse.XXXXXXXX")
fi
DEST="${STAGE%/*}/NotchMuse.app"
ditto "$APP" "$STAGE/NotchMuse.app"
hdiutil detach -quiet "$MOUNT_DIR"
attach_started=0

if pgrep -x NotchMuse >/dev/null; then
  pkill -x NotchMuse || true
  for ((attempt=0; attempt<50; attempt++)); do
    pgrep -x NotchMuse >/dev/null || break
    sleep 0.2
  done
  if pgrep -x NotchMuse >/dev/null; then
    fail 'Quit NotchMuse and run the installer again.'
  fi
fi
if [[ -e $DEST || -L $DEST ]]; then
  mv "$DEST" "$STAGE/previous.app"
fi
if ! mv "$STAGE/NotchMuse.app" "$DEST"; then
  if [[ -e $STAGE/previous.app || -L $STAGE/previous.app ]]; then
    mv "$STAGE/previous.app" "$DEST"
  fi
  fail "Could not install to $DEST."
fi
rm -rf -- "$STAGE/previous.app"
printf 'Installed NotchMuse at %s\n' "$DEST"
printf 'Launch with: open -a NotchMuse\n'
printf 'If Gatekeeper blocks first launch, go to System Settings -> Privacy & Security -> Open Anyway.\n'
