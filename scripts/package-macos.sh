#!/usr/bin/env bash
# Builds the macOS release archive of Agents tray: agents-tray-<version>-macos-<arch>.tar.gz with
# "Agents Tray.app" and agents-tray-cli in app/ (publish-macos.sh) and the installer install.sh
# (deploy-macos.sh). The version is <Version> from Directory.Build.props; in a GitHub Actions tag run
# the tag must be mac/<Version>. Needs what publish-macos.sh needs.
#
#   scripts/package-macos.sh [out dir] [arm64|x64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:-$repo/out}"
arch="${2:-arm64}"

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$repo/Directory.Build.props" | head -n 1)"
[[ -n "$version" ]] || { echo "No <Version> in Directory.Build.props" >&2; exit 1; }
if [[ "${GITHUB_REF_TYPE:-}" == tag && "${GITHUB_REF_NAME:-}" != "mac/$version" ]]; then
  echo "Tag ${GITHUB_REF_NAME:-} does not match <Version>$version</Version> in Directory.Build.props" >&2
  exit 1
fi

name="agents-tray-$version-macos-$arch"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
bash "$repo/scripts/publish-macos.sh" "$stage/$name/app" "$arch"
cp "$repo/scripts/deploy-macos.sh" "$stage/$name/install.sh"
chmod +x "$stage/$name/install.sh"

mkdir -p "$out"
tar -czf "$out/$name.tar.gz" -C "$stage" "$name"
echo "Archive: $out/$name.tar.gz"
