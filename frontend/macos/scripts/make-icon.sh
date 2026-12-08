#!/usr/bin/env bash
# The app icon: the SVG drawn at 1024 px on the macOS icon grid by AppKit (render-icon.swift; Swift comes with the
# toolchain that builds the app), cut to the iconset's sizes (sips) and packed into an .icns (iconutil).
#
#   frontend/macos/scripts/make-icon.sh <icon.svg> <AppIcon.icns>
set -euo pipefail

svg="${1:?usage: make-icon.sh <icon.svg> <AppIcon.icns>}"
icns="${2:?usage: make-icon.sh <icon.svg> <AppIcon.icns>}"
here="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

png="$work/icon-1024.png"
swift "$here/render-icon.swift" "$svg" "$png" 1024
[[ "$(sips -g pixelWidth "$png" | awk '/pixelWidth/ { print $2 }')" == 1024 ]] || {
  echo "The icon of $svg was not drawn at 1024 px" >&2
  exit 1
}

set="$work/AppIcon.iconset"
mkdir -p "$set"
for size in 16 32 128 256 512; do
  sips -z "$size" "$size" "$png" --out "$set/icon_${size}x${size}.png" > /dev/null
  sips -z $((size * 2)) $((size * 2)) "$png" --out "$set/icon_${size}x${size}@2x.png" > /dev/null
done
iconutil -c icns "$set" -o "$icns"
