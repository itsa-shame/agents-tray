#!/usr/bin/env bash
# Builds the Linux release archive of Agents Toolkit: agents-toolkit-<version>-linux-<arch>.tar.gz with the
# Python client (frontend/linux), agents-toolkit-cli and agents-toolkit-backend in app/ (the .NET parts
# self-contained: the target needs no .NET; the client needs the system's Python, PyGObject, GTK 4 and
# libadwaita), the server part of remote agents for x64 and arm64 in app/server/ (package-linux-server.sh)
# and the installer install.sh (deploy-linux.sh). The version is <Version> from common/Directory.Build.props; in a GitHub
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

name="agents-toolkit-$version-linux-$arch"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
bash "$repo/scripts/stage-linux-client.sh" "$stage/$name/app"
dotnet publish "$repo/backend/src/AgentsToolkit.Cli/AgentsToolkit.Cli.csproj" -c Release -r "linux-$arch" --self-contained true \
  -o "$stage/$name/app" --nologo -v quiet
bash "$repo/scripts/build-ide-plugins.sh"
dotnet publish "$repo/backend/src/AgentsToolkit.BackendHost/AgentsToolkit.BackendHost.csproj" -c Release -r "linux-$arch" \
  --self-contained true -o "$stage/$name/app" --nologo -v quiet
# The server part of remote agents (docs/remote-agents/PLAN.md, decision 23), both architectures, beside the backend.
for server_arch in x64 arm64; do
  bash "$repo/scripts/package-linux-server.sh" "$stage/$name/app/server" "$server_arch"
done
cp "$repo/scripts/deploy-linux.sh" "$stage/$name/install.sh"
chmod +x "$stage/$name/install.sh" "$stage/$name/app/agents-toolkit" "$stage/$name/app/agents-toolkit-cli" \
  "$stage/$name/app/agents-toolkit-backend"

mkdir -p "$out"
tar -czf "$out/$name.tar.gz" -C "$stage" "$name"
echo "Archive: $out/$name.tar.gz"
