#!/usr/bin/env bash
# Installs an already published Agents Toolkit for Linux (the app/ folder of a release archive, or what
# install-linux.sh builds) into ~/.local/lib/agents-toolkit, adds a desktop entry, registers the
# status-line helper in Claude Code's settings.json (and the Antigravity CLI's, when installed) and
# starts it. In the release archive this script is install.sh. The client needs Python 3.12+, PyGObject,
# GTK 4 and libadwaita (checked below); the tray icon a StatusNotifierItem host; see README.md.
# Everything in the source is copied, the server part of remote agents (server/) included; there is no
# uninstall here: removing ~/.local/lib/agents-toolkit by hand (the wiki's Install page) takes it all.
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
if [[ ! -f "$source_dir/agents-toolkit" || ! -f "$source_dir/agents-toolkit-cli" || ! -f "$source_dir/agents-toolkit-backend" ]]; then
  echo "No agents-toolkit, agents-toolkit-cli and agents-toolkit-backend in $source_dir" >&2
  exit 1
fi
# The client is Python on the system's PyGObject, GTK 4 and libadwaita; it starts only with all of them.
deps_check='import sys, gi
assert sys.version_info >= (3, 12)
gi.require_version("Gtk", "4.0"); gi.require_version("Adw", "1")
from gi.repository import Gtk, Adw
from gi.events import GLibEventLoopPolicy
import cairo
gi.require_foreign("cairo")'
if ! python3 -c "$deps_check" > /dev/null 2>&1; then
  echo "The app needs Python 3.12+, PyGObject 3.50+, GTK 4, libadwaita and pycairo (Ubuntu 26.04 and later have them):" >&2
  echo "  Debian/Ubuntu: sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1" >&2
  echo "  Fedora:        sudo dnf install python3-gobject gtk4 libadwaita" >&2
  echo "  Arch:          sudo pacman -S python-gobject python-cairo gtk4 libadwaita" >&2
  exit 1
fi

root="$HOME/.local/lib/agents-toolkit"
current="$root/current"

# Ask a running copy to quit (it removes its tray icon), then wait until it has gone: a start that meets
# the old process still holding the instance lock hands itself to it and starts nothing.
if [[ -x "$current/agents-toolkit" ]]; then
  "$current/agents-toolkit" --exit || true
  # The backend runs as itself; the client as python3 with its install folder's agents-toolkit.py (the MAUI client
  # of 0.8.0 and before as agents-toolkit).
  app_pattern="(^| )$root/[^ ]*/agents-toolkit(-backend|\.py)?( |\$)"
  # The backend goes with the app (asked to on its exit, else a few seconds after its last client).
  for _ in $(seq 1 40); do
    pgrep -u "$(id -u)" -f "$app_pattern" > /dev/null 2>&1 || break
    sleep 0.25
  done
fi
# The app was Agents Tray until 0.13.0: this install takes over from it. Its data folder stays, the new app goes on in it.
old_root="$HOME/.local/lib/agents-tray"
old_desktop="$HOME/.local/share/applications/agents-tray.desktop"
old_autostart="$HOME/.config/autostart/agents-tray.desktop"
if [[ -x "$old_root/current/agents-tray" ]]; then
  "$old_root/current/agents-tray" --exit || true
  for _ in $(seq 1 40); do
    pgrep -u "$(id -u)" -f "(^| )$old_root/[^ ]*/agents-tray(-backend|\.py)?( |\$)" > /dev/null 2>&1 || break
    sleep 0.25
  done
fi
if [[ -f "$old_autostart" ]]; then autostart=1; fi
# Mutagen's daemon (folder mappings) goes with the backend; one a killed backend left is ended here. Only the tray's own:
# its executable lives in the tray's data folder.
pkill -u "$(id -u)" -f "^${XDG_DATA_HOME:-$HOME/.local/share}/Agents(Toolkit|Tray)/mutagen/[^ ]*/mutagen daemon run" 2>/dev/null || true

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
chmod +x "$version/agents-toolkit" "$version/agents-toolkit-cli" "$version/agents-toolkit-backend"
# The client's bytecode now, so its first start does not write into the install folder.
python3 -m compileall -q "$version/agents_toolkit" > /dev/null 2>&1 || true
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
# The server part of remote agents (server/, about 80 MB) is read only by the backend of the install in use, which
# sends it to a server at setup: the older install kept for its running agents needs no copy of it.
for old in "${installs[@]}"; do
  if [[ "$(readlink -f "$root/$old")" != "$in_use" ]]; then
    rm -rf "${root:?}/$old/server"
  fi
done
echo "Installed into $version ($current)"

if [[ $statusline -eq 1 ]]; then
  "$current/agents-toolkit-cli" install-statusline --command-path "$current/agents-toolkit-cli" || echo "The status line was not installed (exit code $?)." >&2
  # The Antigravity CLI reports its sessions and quota the same way; only when it is installed.
  if [[ -d "$HOME/.gemini/antigravity-cli" || -x "$HOME/.local/bin/agy" ]] || command -v agy >/dev/null 2>&1; then
    "$current/agents-toolkit-cli" install-statusline --agent antigravity --command-path "$current/agents-toolkit-cli" || echo "The Antigravity status line was not installed (exit code $?)." >&2
  fi
fi

# StartupWMClass is the app's GTK application id (its Wayland app_id), so the dock shows this entry's icon
# for the card window.
desktop="$HOME/.local/share/applications/agents-toolkit.desktop"
mkdir -p "$(dirname "$desktop")"
cat > "$desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Agents Toolkit
Comment=Coding agents (Claude Code, Codex, Antigravity CLI): subscriptions, limits, active sessions
Exec=$current/agents-toolkit
Icon=$current/hicolor/scalable/apps/agents-toolkit.svg
StartupWMClass=app.agentstoolkit.tray
Terminal=false
Categories=Development;
DESKTOP

if [[ $autostart -eq 1 ]]; then
  mkdir -p "$HOME/.config/autostart"
  cp "$desktop" "$HOME/.config/autostart/agents-toolkit.desktop"
  echo "Autostart: ~/.config/autostart/agents-toolkit.desktop (Hyprland: exec-once = $current/agents-toolkit)"
fi

# The old app's entries and files; an install that running agents still use stays until they end.
if [[ -d "$old_root" ]]; then
  rm -f "$old_desktop" "$old_autostart"
  if pgrep -u "$(id -u)" -f "$old_root/" > /dev/null 2>&1; then
    echo "Agents Tray's files in $old_root are still used by running agents; delete the folder after they exit."
  else
    rm -rf "$old_root"
    echo "Removed Agents Tray from $old_root"
  fi
fi

if [[ $start -eq 1 ]]; then
  setsid "$current/agents-toolkit" > /dev/null 2>&1 < /dev/null &
fi
