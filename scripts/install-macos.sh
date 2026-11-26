#!/usr/bin/env bash
# Builds Agents tray for macOS (Mac Catalyst), installs the app into ~/Applications and the CLI into
# ~/Library/Application Support/AgentsTray/bin, registers the status-line helper in Claude Code's
# settings.json (and the Antigravity CLI's, when installed) and starts the app. Needs the .NET 10 SDK,
# the MAUI workload and Xcode. See README.md.
#
#   scripts/install-macos.sh [--autostart] [--no-statusline] [--no-start]
set -euo pipefail

autostart=0
statusline=1
start=1
for argument in "$@"; do
  case "$argument" in
    --autostart) autostart=1 ;;
    --no-statusline) statusline=0 ;;
    --no-start) start=0 ;;
    *) echo "Unknown option: $argument" >&2; exit 2 ;;
  esac
done

repo="$(cd "$(dirname "$0")/.." && pwd)"
data="$HOME/Library/Application Support/AgentsTray"
apps="$HOME/Applications"
app="$apps/Agents Tray.app"
cli="$data/bin/agents-tray-cli"

case "$(uname -m)" in
  arm64) arch=arm64 ;;
  x86_64) arch=x64 ;;
  *) echo "Unsupported CPU: $(uname -m)" >&2; exit 1 ;;
esac

# Ask a running copy to quit (it removes its menu-bar icon).
if [[ -x "$app/Contents/MacOS/agents-tray" ]]; then
  "$app/Contents/MacOS/agents-tray" --exit || true
  sleep 1
fi

build="$(mktemp -d)"
trap 'rm -rf "$build"' EXIT

dotnet publish "$repo/src/AgentsTray.App/AgentsTray.App.csproj" -f net10.0-maccatalyst -c Release \
  -p:AgentsTrayTargets=net10.0-maccatalyst -p:RuntimeIdentifier="maccatalyst-$arch" \
  -p:CreatePackage=false -o "$build/app" --nologo -v quiet
built="$(find "$build/app" -maxdepth 1 -name '*.app' -print -quit)"
if [[ -z "$built" ]]; then
  echo "dotnet publish produced no .app bundle in $build/app" >&2
  exit 1
fi

mkdir -p "$apps"
rm -rf "$app"
cp -R "$built" "$app"
# A local build carries no Developer ID: an ad-hoc signature lets Apple silicon run it.
codesign --force --deep --sign - "$app"

# The CLI runs under Claude Code (status line) and in Terminal (agents): self-contained, one file.
# Running agents keep the old file open; replacing it by rename leaves them undisturbed.
mkdir -p "$data/bin"
dotnet publish "$repo/src/AgentsTray.Cli/AgentsTray.Cli.csproj" -c Release -r "osx-$arch" --self-contained true \
  -p:PublishSingleFile=true -o "$build/cli" --nologo -v quiet
cp "$build/cli/agents-tray-cli" "$cli.new"
mv -f "$cli.new" "$cli"
echo "Installed $app and $cli"

if [[ $statusline -eq 1 ]]; then
  "$cli" install-statusline || echo "The status line was not installed (exit code $?)." >&2
  # The Antigravity CLI reports its sessions and quota the same way; only when it is installed.
  if [[ -d "$HOME/.gemini/antigravity-cli" || -x "$HOME/.local/bin/agy" ]] || command -v agy >/dev/null 2>&1; then
    "$cli" install-statusline --agent antigravity || echo "The Antigravity status line was not installed (exit code $?)." >&2
  fi
fi

if [[ $autostart -eq 1 ]]; then
  agents="$HOME/Library/LaunchAgents"
  mkdir -p "$agents"
  cat > "$agents/app.agentstray.tray.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>Label</key><string>app.agentstray.tray</string>
  <key>ProgramArguments</key><array><string>/usr/bin/open</string><string>-a</string><string>$app</string></array>
  <key>RunAtLoad</key><true/>
</dict>
</plist>
PLIST
  echo "Autostart: $agents/app.agentstray.tray.plist"
fi

if [[ $start -eq 1 ]]; then
  open "$app"
fi
