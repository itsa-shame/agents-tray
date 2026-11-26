#!/usr/bin/env bash
# Installs an already published Agents tray for macOS (a folder with "Agents Tray.app" and
# agents-tray-cli: the app/ folder of a release archive, or what install-macos.sh builds): the app into
# ~/Applications, the CLI into ~/Library/Application Support/AgentsTray/bin; registers the status-line
# helper in Claude Code's settings.json (and the Antigravity CLI's, when installed) and starts the app.
# In the release archive this script is install.sh. See README.md.
#
#   install.sh [--source <folder>] [--autostart] [--no-statusline] [--no-start]
set -euo pipefail

source_dir="$(cd "$(dirname "$0")" && pwd)/app"
autostart=0
statusline=1
start=1
while [[ $# -gt 0 ]]; do
  case "$1" in
    --source) source_dir="${2:?--source needs a folder}"; shift ;;
    --autostart) autostart=1 ;;
    --no-statusline) statusline=0 ;;
    --no-start) start=0 ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
  shift
done

if [[ ! -d "$source_dir/Agents Tray.app" || ! -f "$source_dir/agents-tray-cli" ]]; then
  echo "No \"Agents Tray.app\" and agents-tray-cli in $source_dir" >&2
  exit 1
fi

data="$HOME/Library/Application Support/AgentsTray"
apps="$HOME/Applications"
app="$apps/Agents Tray.app"
cli="$data/bin/agents-tray-cli"

# The bundle's executable, as its Info.plist names it.
executable() { echo "$1/Contents/MacOS/$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$1/Contents/Info.plist" 2>/dev/null)"; }

# Ask a running copy to quit (it removes its menu-bar icon).
if [[ -d "$app" && -x "$(executable "$app")" ]]; then
  "$(executable "$app")" --exit || true
  sleep 1
fi

mkdir -p "$apps"
rm -rf "$app"
cp -R "$source_dir/Agents Tray.app" "$app"
# A downloaded archive marks what it holds as quarantined, and the app carries no Developer ID, so
# Gatekeeper would refuse to open it. Files that were never quarantined have no such attribute to drop.
xattr -dr com.apple.quarantine "$app" 2>/dev/null || true
# Ad-hoc signature: Apple silicon runs only signed code; the copy is signed again where it lives.
codesign --force --deep --sign - "$app"

# The CLI runs under Claude Code (status line) and in Terminal (agents). Running agents keep the old
# file open; replacing it by rename leaves them undisturbed.
mkdir -p "$data/bin"
cp "$source_dir/agents-tray-cli" "$cli.new"
chmod +x "$cli.new"
xattr -d com.apple.quarantine "$cli.new" 2>/dev/null || true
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
