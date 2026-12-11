#!/usr/bin/env bash
# Builds the server part of Agents tray for Linux (docs/remote-agents/PLAN.md, decision 5):
# agents-tray-server-<version>-linux-<arch>.tar.gz with agents-tray-cli and agents-tray-backend, self-contained (the
# server needs no .NET; Debian 12+ / Ubuntu 22.04+, glibc 2.34), in a folder of that name: no client, no desktop entry,
# no IDE plugins. On a server it belongs to the service user, one folder per build under ~/.local/lib/agents-tray/
# with `current` pointing at the one in use; the backend runs there in server mode, started by `agents-tray-cli relay`
# (docs/protocol/relay.md). The tray's setup installs it (R3); until then, by hand, as the service user:
#   mkdir -p ~/.local/lib/agents-tray && tar -xzf <archive> -C ~/.local/lib/agents-tray
#   ln -sfn agents-tray-server-<version>-linux-<arch> ~/.local/lib/agents-tray/current
# The version is <Version> from common/Directory.Build.props; in a GitHub Actions tag run the tag must be linux/<Version>.
#
#   scripts/package-linux-server.sh [out dir] [x64|arm64]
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

name="agents-tray-server-$version-linux-$arch"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
for project in AgentsTray.Cli AgentsTray.BackendHost; do
  dotnet publish "$repo/backend/src/$project/$project.csproj" -c Release -r "linux-$arch" --self-contained true \
    -p:IdePlugins=false -o "$stage/$name" --nologo -v quiet
done
chmod +x "$stage/$name/agents-tray-cli" "$stage/$name/agents-tray-backend"

mkdir -p "$out"
tar -czf "$out/$name.tar.gz" -C "$stage" "$name"
echo "Archive: $out/$name.tar.gz"
