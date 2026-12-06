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

# -f, not -x: an archive packed on Windows (GNU tar in Git Bash) loses the executables' mode bits;
# the installed copies get them below.
if [[ ! -f "$source_dir/agents-tray" || ! -f "$source_dir/agents-tray-cli" || ! -f "$source_dir/agents-tray-backend" ]]; then
  echo "No agents-tray, agents-tray-cli and agents-tray-backend in $source_dir" >&2
  exit 1
fi
if ! ldconfig -p 2>/dev/null | grep -q 'libgtk-4\.so'; then
  echo "GTK 4 was not found; the app needs it (Debian/Ubuntu: sudo apt install libgtk-4-1, Fedora: sudo dnf install gtk4, Arch: sudo pacman -S gtk4)." >&2
fi

root="$HOME/.local/lib/agents-tray"
current="$root/current"

# Ask a running copy to quit (it removes its tray icon), then wait until it has gone: a start that meets
# the old process still on the session bus is handed to it by GTK and starts nothing.
if [[ -x "$current/agents-tray" ]]; then
  "$current/agents-tray" --exit || true
  app_pattern="^$root/[^ ]*/agents-tray(-backend)?( |\$)"
  # The backend goes with the app (asked to on its exit, else a few seconds after its last client).
  for _ in $(seq 1 40); do
    pgrep -u "$(id -u)" -f "$app_pattern" > /dev/null 2>&1 || break
    sleep 0.25
  done
fi

# Each install goes into its own folder and "current" points at it: agents started from the tray
# keep running from the folder they started in, and the status line always reaches current.
stamp="$(date +%Y%m%d%H%M%S)"
version="$root/$stamp"
suffix=1
while [[ -e "$version" ]]; do
  version="$root/$stamp-$suffix"
  suffix=$((suffix + 1))
done
mkdir -p "$version"
cp -a "$source_dir/." "$version/"
chmod +x "$version/agents-tray" "$version/agents-tray-cli" "$version/agents-tray-backend"
ln -sfn "$version" "$current"
# Keep the two newest installs; older ones are no longer in use once their agents ended. Newest by
# name (the timestamps sort): cp -a gives every folder the archive's mtime, so times cannot tell them
# apart. The folder "current" points at is never removed.
in_use="$(readlink -f "$current")"
mapfile -t installs < <(find "$root" -mindepth 1 -maxdepth 1 -type d -name '2*' -printf '%f\n' | sort -r)
for old in "${installs[@]:2}"; do
  if [[ "$(readlink -f "$root/$old")" != "$in_use" ]]; then
    rm -rf "${root:?}/$old"
  fi
done
echo "Installed into $version ($current)"

if [[ $statusline -eq 1 ]]; then
  "$current/agents-tray-cli" install-statusline --command-path "$current/agents-tray-cli" || echo "The status line was not installed (exit code $?)." >&2
  # The Antigravity CLI reports its sessions and quota the same way; only when it is installed.
  if [[ -d "$HOME/.gemini/antigravity-cli" || -x "$HOME/.local/bin/agy" ]] || command -v agy >/dev/null 2>&1; then
    "$current/agents-tray-cli" install-statusline --agent antigravity --command-path "$current/agents-tray-cli" || echo "The Antigravity status line was not installed (exit code $?)." >&2
  fi
fi

# StartupWMClass is the app's GTK application id (its Wayland app_id), so the dock shows this entry's icon
# for the card window.
desktop="$HOME/.local/share/applications/agents-tray.desktop"
mkdir -p "$(dirname "$desktop")"
cat > "$desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Agents Tray
Comment=Coding agents (Claude Code, Codex, Antigravity CLI): subscriptions, limits, active sessions
Exec=$current/agents-tray
Icon=$current/hicolor/scalable/apps/agents-tray.svg
StartupWMClass=app.agentstray.tray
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
