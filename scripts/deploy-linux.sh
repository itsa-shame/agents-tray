#!/usr/bin/env bash
# Installs an already published Agents tray for Linux (the app/ folder of a release archive, or what
# install-linux.sh builds) into ~/.local/lib/agents-tray, adds a desktop entry, registers the
# status-line helper in Claude Code's settings.json (and the Antigravity CLI's, when installed) and
# starts it. In the release archive this script is install.sh. The tray icon needs GTK 4 and a
# StatusNotifierItem host; see README.md.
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

if [[ ! -x "$source_dir/agents-tray" || ! -x "$source_dir/agents-tray-cli" ]]; then
  echo "No agents-tray and agents-tray-cli in $source_dir" >&2
  exit 1
fi
if ! ldconfig -p 2>/dev/null | grep -q 'libgtk-4\.so'; then
  echo "GTK 4 was not found; the app needs it (Debian/Ubuntu: sudo apt install libgtk-4-1, Fedora: sudo dnf install gtk4, Arch: sudo pacman -S gtk4)." >&2
fi

root="$HOME/.local/lib/agents-tray"
current="$root/current"

# Ask a running copy to quit (it removes its tray icon).
if [[ -x "$current/agents-tray" ]]; then
  "$current/agents-tray" --exit || true
  sleep 1
fi

# Each install goes into its own folder and "current" points at it: agents started from the tray
# keep running from the folder they started in, and the status line always reaches current.
version="$root/$(date +%Y%m%d%H%M%S)"
mkdir -p "$version"
cp -a "$source_dir/." "$version/"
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
