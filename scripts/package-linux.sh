#!/usr/bin/env bash
# Builds the Linux release archive of Agents tray: agents-tray-<version>-linux-<arch>.tar.gz with the
# app and agents-tray-cli in app/ (self-contained: the target needs no .NET) and the installer
# install.sh (deploy-linux.sh). The version is <Version> from common/Directory.Build.props; in a GitHub
# Actions tag run the tag must be linux/<Version>.
#
#   scripts/package-linux.sh [out dir] [x64|arm64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:-$repo/out}"
arch="${2:-x64}"
case "$arch" in x64 | arm64) ;; *) echo "Unsupported architecture: $arch" >&2; exit 2 ;; esac

version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$repo/common/Directory.Build.props" | head -n 1)"
[[ -n "$version" ]] || { echo "No <Version> in common/Directory.Build.props" >&2; exit 1; }
if [[ "${GITHUB_REF_TYPE:-}" == tag && "${GITHUB_REF_NAME:-}" != "linux/$version" ]]; then
  echo "Tag ${GITHUB_REF_NAME:-} does not match <Version>$version</Version> in common/Directory.Build.props" >&2
  exit 1
fi

name="agents-tray-$version-linux-$arch"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
dotnet publish "$repo/frontend/maui/src/AgentsTray.App.Linux/AgentsTray.App.Linux.csproj" -c Release -r "linux-$arch" --self-contained true \
  -o "$stage/$name/app" --nologo -v quiet
dotnet publish "$repo/backend/src/AgentsTray.Cli/AgentsTray.Cli.csproj" -c Release -r "linux-$arch" --self-contained true \
  -o "$stage/$name/app" --nologo -v quiet
dotnet publish "$repo/backend/src/AgentsTray.BackendHost/AgentsTray.BackendHost.csproj" -c Release -r "linux-$arch" \
  --self-contained true -o "$stage/$name/app" --nologo -v quiet
cp "$repo/scripts/deploy-linux.sh" "$stage/$name/install.sh"
chmod +x "$stage/$name/install.sh" "$stage/$name/app/agents-tray" "$stage/$name/app/agents-tray-cli" \
  "$stage/$name/app/agents-tray-backend"

mkdir -p "$out"
tar -czf "$out/$name.tar.gz" -C "$stage" "$name"
echo "Archive: $out/$name.tar.gz"
