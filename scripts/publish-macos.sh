#!/usr/bin/env bash
# Publishes Agents tray for macOS into a folder: "Agents Tray.app" (Mac Catalyst, ad-hoc signed) with the helper
# agents-tray-cli (self-contained single file) inside, in Contents/Helpers; the app installs the helper into its data
# folder when it starts. Used by install-macos.sh and package-macos.sh. Needs the .NET 10 SDK, the maui-maccatalyst
# workload and the Xcode version that workload asks for.
#
#   scripts/publish-macos.sh <output folder> [arm64|x64]
set -euo pipefail

repo="$(cd "$(dirname "$0")/.." && pwd)"
output="${1:?usage: publish-macos.sh <output folder> [arm64|x64]}"
arch="${2:-arm64}"
case "$arch" in arm64 | x64) ;; *) echo "Unsupported architecture: $arch" >&2; exit 2 ;; esac

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
# The app bundle comes from a Release build in place: `dotnet publish -o` for Mac Catalyst splits the
# bundle between the publish folder and bin/ and leaves neither complete.
bin="$repo/frontend/maui/src/AgentsTray.App.Mac/bin/Release/net10.0-maccatalyst/maccatalyst-$arch"
rm -rf "$bin"
dotnet build "$repo/frontend/maui/src/AgentsTray.App.Mac/AgentsTray.App.Mac.csproj" -c Release \
  -p:RuntimeIdentifier="maccatalyst-$arch" --nologo -v quiet
# A complete bundle: its Info.plist names an executable that is there.
complete() {
  local exe
  exe="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$1/Contents/Info.plist" 2>/dev/null || true)"
  [[ -n "$exe" && -x "$1/Contents/MacOS/$exe" ]]
}
built=''
while IFS= read -r candidate; do
  if complete "$candidate"; then built="$candidate"; break; fi
done < <(find "$bin" -maxdepth 1 -name '*.app' -type d 2>/dev/null || true)
if [[ -z "$built" ]]; then
  echo "The build produced no complete .app bundle in $bin; what is there:" >&2
  find "$bin" -maxdepth 3 -not -path '*/MonoBundle/*' >&2 || true
  exit 1
fi
echo "Bundle: $built"
# One file, native SQLite (the settings database) inside it: the app copies only this file to <data>/bin, and the
# runtime unpacks the library on the first start.
dotnet publish "$repo/backend/src/AgentsTray.Cli/AgentsTray.Cli.csproj" -c Release -r "osx-$arch" --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "$work/cli" --nologo -v quiet
# The backend the same way; the app starts it from the bundle (only the app does, so it needs no path of its own).
dotnet publish "$repo/backend/src/AgentsTray.BackendHost/AgentsTray.BackendHost.csproj" -c Release -r "osx-$arch" \
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "$work/backend" \
  --nologo -v quiet

mkdir -p "$output"
app="$output/Agents Tray.app"
rm -rf "$app"
ditto "$built" "$app"
mkdir -p "$app/Contents/Helpers"
install -m 755 "$work/cli/agents-tray-cli" "$app/Contents/Helpers/agents-tray-cli"
install -m 755 "$work/backend/agents-tray-backend" "$app/Contents/Helpers/agents-tray-backend"
# A local build carries no Developer ID: an ad-hoc signature lets Apple silicon run it. --deep signs the helper first
# (nested code in Contents/Helpers), then seals the bundle with it. The release archive stays ad hoc (CI has no
# identity); deploy-macos.sh signs an installed copy again with the local signing identity.
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict "$app"
echo "Published into $output"
