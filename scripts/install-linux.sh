#!/usr/bin/env bash
# Builds Agents tray for Linux (GTK4 backend), installs it into ~/.local/lib/agents-tray, adds a
# desktop entry, registers the status-line helper in Claude Code's settings.json (and the
# Antigravity CLI's, when installed) and starts it.
# Needs the .NET 10 SDK and GTK 4; the tray icon needs a StatusNotifierItem host. See README.md.
#
#   scripts/install-linux.sh [--autostart] [--no-statusline] [--no-start]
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
root="$HOME/.local/lib/agents-tray"
current="$root/current"

case "$(uname -m)" in
  x86_64) rid=linux-x64 ;;
  aarch64 | arm64) rid=linux-arm64 ;;
  *) echo "Unsupported CPU: $(uname -m)" >&2; exit 1 ;;
esac

# Ask a running copy to quit (it removes its tray icon).
if [[ -x "$current/agents-tray" ]]; then
  "$current/agents-tray" --exit || true
  sleep 1
fi

# Each install goes into its own folder and "current" points at it: agents started from the tray
# keep running from the folder they started in, and the status line always reaches current.
version="$root/$(date +%Y%m%d%H%M%S)"
mkdir -p "$version"
dotnet publish "$repo/src/AgentsTray.App.Linux/AgentsTray.App.Linux.csproj" -c Release -r "$rid" --self-contained false \
  -o "$version" --nologo -v quiet
dotnet publish "$repo/src/AgentsTray.Cli/AgentsTray.Cli.csproj" -c Release -r "$rid" --self-contained false \
  -o "$version" --nologo -v quiet
ln -sfn "$version" "$current"
# Keep the two newest installs; older ones are no longer in use once their agents ended.
ls -1dt "$root"/2* 2>/dev/null | tail -n +3 | xargs -r rm -rf
echo "Installed into $version ($current)"

if [[ $statusline -eq 1 ]]; then
  "$current/agents-tray-cli" install-statusline --command-path "$current/agents-tray-cli" || echo "The status line was not installed (exit code $?)." >&2
  # The Antigravity CLI reports its sessions and quota the same way; only when it is installed.
  if [[ -d "$HOME/.gemini/antigravity-cli" || -x "$HOME/.local/bin/agy" ]] || command -v agy >/dev/null 2>&1; then
    "$current/agents-tray-cli" install-statusline --agent antigravity --command-path "$current/agents-tray-cli" || echo "The Antigravity status line was not installed (exit code $?)." >&2
  fi
fi

desktop="$HOME/.local/share/applications/agents-tray.desktop"
mkdir -p "$(dirname "$desktop")"
cat > "$desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Agents Tray
Comment=Claude Code agents: subscriptions, limits, active sessions
Exec=$current/agents-tray
Terminal=false
Categories=Development;
DESKTOP

if [[ $autostart -eq 1 ]]; then
  mkdir -p "$HOME/.config/autostart"
  cp "$desktop" "$HOME/.config/autostart/agents-tray.desktop"
  echo "Autostart: ~/.config/autostart/agents-tray.desktop (Hyprland: exec-once = $current/agents-tray)"
fi

if [[ $start -eq 1 ]]; then
  setsid "$current/agents-tray" > /dev/null 2>&1 < /dev/null &
fi
