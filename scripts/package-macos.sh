#!/usr/bin/env bash
# Builds the macOS release archive of Agents Toolkit: agents-toolkit-<version>-macos-<arch>.tar.gz holding only
# "Agents Toolkit.app" (publish-macos.sh), with its helper and the server part's archives inside; no install script: the
# app installs the helper and the status lines itself when it starts. The version is <Version> from common/Directory.Build.props; in a GitHub Actions
# tag run the tag must be mac/<Version>. Needs what publish-macos.sh needs.
#
#   scripts/package-macos.sh [out dir] [arm64|x64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:-$repo/out}"
arch="${2:-arm64}"

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$repo/common/Directory.Build.props" | head -n 1)"
[[ -n "$version" ]] || { echo "No <Version> in common/Directory.Build.props" >&2; exit 1; }
if [[ "${GITHUB_REF_TYPE:-}" == tag && "${GITHUB_REF_NAME:-}" != "mac/$version" ]]; then
  echo "Tag ${GITHUB_REF_NAME:-} does not match <Version>$version</Version> in common/Directory.Build.props" >&2
  exit 1
fi

name="agents-toolkit-$version-macos-$arch"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
bash "$repo/scripts/publish-macos.sh" "$stage" "$arch"

mkdir -p "$out"
tar -czf "$out/$name.tar.gz" -C "$stage" "Agents Toolkit.app"
echo "Archive: $out/$name.tar.gz"
