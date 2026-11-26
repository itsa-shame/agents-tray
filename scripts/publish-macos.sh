#!/usr/bin/env bash
# Publishes Agents tray for macOS into one folder: "Agents Tray.app" (Mac Catalyst, ad-hoc signed) and
# agents-tray-cli (self-contained single file). Used by install-macos.sh and package-macos.sh. Needs
# the .NET 10 SDK, the maui-maccatalyst workload and the Xcode version that workload asks for.
#
#   scripts/publish-macos.sh <output folder> [arm64|x64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
output="${1:?usage: publish-macos.sh <output folder> [arm64|x64]}"
arch="${2:-arm64}"
case "$arch" in arm64 | x64) ;; *) echo "Unsupported architecture: $arch" >&2; exit 2 ;; esac

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
# Only the Mac Catalyst target is built, so restore does not look at the Windows one.
dotnet publish "$repo/src/AgentsTray.App/AgentsTray.App.csproj" -f net10.0-maccatalyst -c Release \
  -p:AgentsTrayTargets=net10.0-maccatalyst -p:RuntimeIdentifier="maccatalyst-$arch" \
  -p:CreatePackage=false -o "$work/app" --nologo -v quiet
# With CreatePackage=false, publish leaves the bundle in the build output instead of the publish folder.
bin="$repo/src/AgentsTray.App/bin/Release/net10.0-maccatalyst/maccatalyst-$arch"
built="$(find "$work/app" "$bin" -maxdepth 1 -name '*.app' -print -quit 2>/dev/null || true)"
if [[ -z "$built" ]]; then
  echo "dotnet publish produced no .app bundle in $work/app or $bin; what is there:" >&2
  ls -la "$work/app" "$bin" >&2 || true
  exit 1
fi
dotnet publish "$repo/src/AgentsTray.Cli/AgentsTray.Cli.csproj" -c Release -r "osx-$arch" --self-contained true \
  -p:PublishSingleFile=true -o "$work/cli" --nologo -v quiet

mkdir -p "$output"
rm -rf "$output/Agents Tray.app"
cp -R "$built" "$output/Agents Tray.app"
# A local build carries no Developer ID: an ad-hoc signature lets Apple silicon run it.
codesign --force --deep --sign - "$output/Agents Tray.app"
cp "$work/cli/agents-tray-cli" "$output/agents-tray-cli"
chmod +x "$output/agents-tray-cli"
echo "Published into $output"
