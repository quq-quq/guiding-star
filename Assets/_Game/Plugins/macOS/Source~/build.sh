#!/bin/sh
# Builds SpringPadHaptics.bundle (arm64 + x86_64) next to this folder.
# The binary is replaced atomically, so a Unity that already loaded the old one keeps running; restart Unity to pick up changes.
set -e
here="$(cd "$(dirname "$0")" && pwd)"
out="$here/../SpringPadHaptics.bundle/Contents"
mkdir -p "$out/MacOS"
tmp="$(mktemp "${TMPDIR:-/tmp}/SpringPadHaptics.XXXXXX")"
clang -fobjc-arc -bundle -O2 -arch arm64 -arch x86_64 -mmacosx-version-min=11.0 \
    -framework Foundation -framework GameController -framework CoreHaptics \
    -o "$tmp" "$here/SpringPadHaptics.m"
mv -f "$tmp" "$out/MacOS/SpringPadHaptics"
cp "$here/Info.plist" "$out/Info.plist"
