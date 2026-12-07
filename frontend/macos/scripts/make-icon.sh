#!/usr/bin/env bash
# The app icon: the SVG drawn at 1024 px by Quick Look (qlmanage reads SVG), cut to the iconset's sizes (sips) and packed
# into an .icns (iconutil). Tools every macOS has.
#
#   frontend/macos/scripts/make-icon.sh <icon.svg> <AppIcon.icns>
set -euo pipefail

svg="${1:?usage: make-icon.sh <icon.svg> <AppIcon.icns>}"
icns="${2:?usage: make-icon.sh <icon.svg> <AppIcon.icns>}"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

qlmanage -t -s 1024 -o "$work" "$svg" > /dev/null 2>&1
png="$work/$(basename "$svg").png"
[[ -f "$png" ]] || { echo "Quick Look drew no PNG of $svg" >&2; exit 1; }

set="$work/AppIcon.iconset"
mkdir -p "$set"
for size in 16 32 128 256 512; do
  sips -z "$size" "$size" "$png" --out "$set/icon_${size}x${size}.png" > /dev/null
  sips -z $((size * 2)) $((size * 2)) "$png" --out "$set/icon_${size}x${size}@2x.png" > /dev/null
done
iconutil -c icns "$set" -o "$icns"
