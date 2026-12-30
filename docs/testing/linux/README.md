# Test plan: Linux

The plan for Linux x64 with GTK 4 and a StatusNotifierItem tray. Case format, effect tags, runs and the rules for an
agent are in the [common README](../README.md); this file resolves the placeholders, prepares the machine and lists
the fixtures.

The app on Linux is a Python client (PyGObject: GTK 4 + libadwaita, from the distribution's packages) over the
backend `agents-toolkit-backend` and the helper `agents-toolkit-cli`, which the archive ships as self-contained .NET. The plan
has run on Ubuntu 26.04 with GNOME on Wayland (its AppIndicator extension as the tray host); the first run on another
desktop (KDE Plasma, Hyprland with Waybar) is a **Full** run, and a failure early on (the app does not start, no tray
icon) blocks most later cases — record it and stop.

> The settings database is encrypted. Wherever a case looks into `settings.db`, look into a plain copy:
> `agents-toolkit-cli settings-export /tmp/settings-copy.db`, then `sqlite3 /tmp/settings-copy.db "…"`.
> Make a new copy for each look and delete it afterwards.

## Files

[01-install](01-install.md) · [02-tray](02-tray.md) · [03-card](03-card.md) · [04-subscriptions](04-subscriptions.md) ·
[05-sessions](05-sessions.md) · [06-settings](06-settings.md) · [07-installations](07-installations.md) ·
[08-launch-configurations](08-launch-configurations.md) · [09-cli](09-cli.md) · [10-robustness](10-robustness.md) ·
[11-launch-methods](11-launch-methods.md) · [12-remote-agents](12-remote-agents.md) ·
[13-shared-memory](13-shared-memory.md) · [14-shared-toolkit](14-shared-toolkit.md)

## Placeholders

| Placeholder | Value |
|---|---|
| `<data>` | `$XDG_DATA_HOME/AgentsToolkit`, else `~/.local/share/AgentsToolkit` |
| `<install>` | `~/.local/lib/agents-toolkit/current` (a symlink to the installed version's folder) |
| `<app>` | `<install>/agents-toolkit` (a shell launcher: the client runs as `python3 -E -s <folder>/agents-toolkit.py`, `<folder>` the timestamped one `current` points at) |
| `<cli>` | `<install>/agents-toolkit-cli` |
| `<home>` | `~` |
| `<work>` | `~/agents-toolkit-test` (made in Preparation) |
| `<archive>` | `agents-toolkit-<version>-linux-x64.tar.gz` with its `.sha256` |
| `<server>`, `<login>`, `<password>` | a Debian or Ubuntu test server's address (`localhost` when this computer is the server), a throwaway sudo login made for the run and its password ([12-remote-agents](12-remote-agents.md)) |

Shell for the steps: bash.

## What is particular to Linux

- The icon needs a StatusNotifierItem host: Waybar's `tray` module, KDE Plasma, or GNOME with an AppIndicator extension
  (Ubuntu ships one enabled). The app re-registers when the host (the watcher) restarts. The menu is a DBusMenu drawn
  by the panel.
- GNOME's AppIndicator extension opens the menu on a single click and the card on a double click or a middle click;
  wherever a case says "click the tray icon" to open the card, double-click it there. It shows no tray tooltips.
- The tray mark is drawn light on GNOME (and Unity) in both styles, since the top bar is dark in the light style too;
  on KDE it follows the colour scheme, elsewhere the app's style.
- The card is an undecorated libadwaita window; on X11 it is kept out of the dock and the window switcher (skip-taskbar
  hints). On a GNOME Wayland session the app runs on X11 through XWayland (it chooses GTK's X11 backend itself unless
  `GDK_BACKEND` is set), so the card opens under the tray icon (CARD-01); `app-*.log` says at start which one it got
  (`display: X11, …` or `display: Wayland, …`). `GDK_BACKEND=wayland` keeps it on Wayland, where GNOME centres the card
  (CARD-37). On other Wayland compositors the compositor decides where the card goes (Hyprland: window rules for class
  `app.agentstoolkit.tray`, see the project README).
- The card's questions and confirmations are libadwaita alerts inside the card window; the card stays open while one
  (or the folder picker) is up.
- The session history and the settings open in **windows of their own**, centred on the screen by GNOME; the card
  hides when one opens. The history (opened only by **History** in the card's **Recent** header: no tray entry, no
  shortcut) is titled "Search sessions", 720 × 600 (HIS-01); the settings "Settings", 1040 × 700 (SET-54); they can
  be made as small as 720 × 560 and 860 × 560. Both have libadwaita's frame, drawn by GTK itself (client-side): a
  header bar in the page's colour with the title and the buttons of the desktop's button layout (Ubuntu: minimize,
  maximize, close; plain GNOME: close only), all four corners rounded, a shadow.
- The close button and Esc close either window. Esc first closes what is open inside: in the history an open tab menu
  (HIS-06); in the settings an open select list, then a rename or an add (SET-07). **OK** and **Cancel** close the
  settings too.
- The card's menus ("+", the folder arrow, tiles, view, the configuration button in a tile's details) and the history
  window's tab menu are drawn by the app at the pointer, inside the card or the window, the same on every OS
  (CARD-34). Esc in the card backs out of an open menu (a submenu first), then closes the add form, then hides the
  card; a submenu's header row goes back, a click beside a menu closes it.
- There is no Keyboard shortcuts page; bind `<app> --show` in the compositor instead.
- New agents open in `xdg-terminal-exec`, else `$TERMINAL`, else the first of alacritty, kitty, ghostty, foot, wezterm,
  ptyxis, gnome-terminal, kgx, konsole, xfce4-terminal, tilix, xterm; the **Terminal emulator** field of Settings → Launch → Terminal (`general_settings.terminal_app`) overrides it. The
  terminal runs `agents-toolkit-cli run --cwd <folder> …` directly, without a shell.
- **Go to window** works only under Hyprland (`hyprctl`); elsewhere it reports that the window was not found.
- Autostart is `~/.config/autostart/agents-toolkit.desktop`; the menu entry is `~/.local/share/applications/agents-toolkit.desktop`.
- The Antigravity update freeze writes `~/.config/environment.d/agents-tray.conf`.

## Preparation

Once per run, before any `config` case:

1. Quit the app: tray menu → **Exit**, or `~/.local/lib/agents-toolkit/current/agents-toolkit --exit`.
2. Back up the app's data (the settings database `settings.db` is in it; the app is quit, so its `-wal` is folded in) and the agents' settings:

   ```bash
   d="${XDG_DATA_HOME:-$HOME/.local/share}/AgentsToolkit"
   b="$HOME/agents-toolkit-backup-$(date +%Y%m%d-%H%M)"; mkdir -p "$b"
   [ -d "$d" ] && cp -a "$d" "$b/data"
   for f in ~/.claude/settings.json ~/.gemini/antigravity-cli/settings.json ~/.codex/config.toml ~/.config/environment.d/agents-tray.conf; do
     [ -f "$f" ] && cp "$f" "$b/$(basename "$(dirname "$f")")-$(basename "$f")"; done
   ```

3. Make the test folders: `mkdir -p ~/agents-toolkit-test/{site-a,site-b,"folder with spaces",проект,my_project}`
4. Write down the versions under test: the archive name, `claude --version`, `codex --version`, `agy --version`,
   `. /etc/os-release; echo $PRETTY_NAME`, `echo $XDG_CURRENT_DESKTOP $XDG_SESSION_TYPE GDK_BACKEND=$GDK_BACKEND`, the
   terminal used.
5. Check the prerequisites: the client's packages (Debian/Ubuntu: `sudo apt install python3-gi python3-gi-cairo
   gir1.2-gtk-4.0 gir1.2-adw-1`; the installer checks them too)

   ```bash
   python3 -c 'import gi; gi.require_version("Gtk", "4.0"); gi.require_version("Adw", "1"); from gi.repository import Gtk, Adw; from gi.events import GLibEventLoopPolicy; import cairo' && echo ok
   ```

   and, on GNOME `command -v xprop xwininfo` (package `x11-utils`, for CARD-01), `command -v sqlite3` (`sudo apt install sqlite3`; the cases read
   the settings database `<data>/settings.db` with it, also while the app runs, but edit it only with the app quit), and that the panel shows tray icons of other apps.
6. Start the app: from the app menu (Agents Toolkit) or `~/.local/lib/agents-toolkit/current/agents-toolkit &` in a terminal of
   the desktop session.

After the run: quit the app, replace `<data>` with `$b/data`, put the settings files back (remove
`~/.config/environment.d/agents-tray.conf` if the backup has none), put `~/.claude/history.jsonl` back if a recipe
changed it, undo the desktop changes the recipes made (style, resolution, terminals), start the app.

## Recipes

**Prompt history** (Claude prompts in a few folders, for the folder menus): back up `~/.claude/history.jsonl`, then
append made-up lines; the newest line is the last, and the menus list the folders newest first. `missing-folder` is
never made (the menus skip it); `site-b` comes twice (listed once).

```bash
h=~/.claude/history.jsonl; [ -f "$h" ] && cp "$h" "$b/claude-history.jsonl"
for f in site-b missing-folder "folder with spaces" проект my_project site-b site-a; do
  printf '{"display":"test","timestamp":%s000,"project":"%s"}\n' "$(date +%s)" "$HOME/agents-toolkit-test/$f" >> "$h"; done
```

Afterwards put the copy back (or delete the file if there was none).

**Settings file without a status line** (a fresh Claude Code writes no `~/.claude/settings.json`):
`printf '{"$schema":"https://json.schemastore.org/claude-code-settings.json","cleanupPeriodDays":30}\n' > ~/.claude/settings.json`

**Light or dark style from a shell** (GNOME; Ubuntu's Settings → Appearance sets both keys, note both first):

```bash
gsettings get org.gnome.desktop.interface color-scheme; gsettings get org.gnome.desktop.interface gtk-theme
gsettings set org.gnome.desktop.interface color-scheme prefer-dark   # light: default
gsettings set org.gnome.desktop.interface gtk-theme Yaru-dark          # Ubuntu; light: Yaru (or what it was)
```

**Low resolution** (GNOME): Settings → Displays → Resolution 1280 × 720 → Apply → Keep Changes. Settings writes
`~/.config/monitors.xml`; set the old resolution back the same way afterwards (or restore that file from before).

**Other terminals** (Debian/Ubuntu, `system`): `sudo apt install foot kitty xterm`; hide the freedesktop default
with `sudo mv /usr/bin/xdg-terminal-exec /usr/bin/xdg-terminal-exec.off` (if it is installed); afterwards
`sudo mv /usr/bin/xdg-terminal-exec.off /usr/bin/xdg-terminal-exec` and `sudo apt remove foot kitty xterm`.

**A shortcut for `<app> --show`**: GNOME: Settings → Keyboard → View and Customize Shortcuts → Custom Shortcuts →
"+", command `<app> --show`; KDE: System Settings → Shortcuts → Add Command; Hyprland: a `bind` line (INS-24).

## Notes for an agent on Linux

- Start the app, agents and `agents-toolkit-cli versions` from a terminal of the desktop session. A shell over SSH lacks
  the session's `WAYLAND_DISPLAY`, `DISPLAY` and D-Bus address, often `~/.local/bin` on `PATH`, and carries
  `SSH_CONNECTION` (agy then keeps its login in a file, as for a subscription besides the main one).
- The card hides when it loses the focus, and a terminal command takes the focus: read what needs the card open with
  a delay (`sleep 5; xprop -root _NET_ACTIVE_WINDOW`, then open the card within the 5 s).
- The app's processes: the client runs as `python3 -E -s <timestamped folder>/agents-toolkit.py` (its process name is
  `python3`, so `pgrep` needs `-f`), the backend as `agents-toolkit-backend`. `pgrep -af agents-toolkit` also lists the
  `agents-toolkit-cli` of agents started from the tray; `pgrep -af 'agents-toolkit(\.py|-backend)'` lists only the app.
- The .NET runtime of the backend (and of a running `agents-toolkit-cli`) keeps `clr-debug-pipe-*` and
  `dotnet-diagnostic-*` files in `/tmp`; they are not files the installer or the app wrote.
- Where the panel cannot show a menu entry, its content and its action can be checked over D-Bus (Evidence below) to
  narrow a failure down; the case still fails.

## Fixtures

| Fixture | How to reach it |
|---|---|
| **clean data** | app quit, `<data>` renamed away, app started: the first-run state (`settings.db` with empty tables, no `general_settings` row until a setting changes, no `accounts` rows until a subscription changes). The agents' own files stay: Recent and the folder menus still show their finished sessions and prompts |
| **three agents** | Claude Code, Codex CLI and the Antigravity CLI installed as their documentation describes, each main login signed in and past its first-run screens; the card shows three main tiles |
| **claude only** | only Claude Code found: rename the other executables and data folders (`~/.codex`, `~/.gemini`) away for the case |
| **second Claude subscription** | a Claude subscription added with "+" in a folder of its own (SUB-43), signed in with a second account |
| **second Codex subscription** | a Codex subscription besides the main one, signed in: `<data>/codex/<id>/auth.json` exists |
| **second Antigravity subscription** | an Antigravity subscription besides the main one, signed in: `<data>/agy/<id>/antigravity-cli/antigravity-oauth-token` exists |
| **live sessions** | from the tray: one idle Claude session in `<work>/site-a`, one Codex session with one prompt sent in `<work>/site-b`, one idle `agy` session in `<work>/folder with spaces` |
| **finished sessions** | at least 3 finished sessions per agent across `site-a`, `site-b` and `folder with spaces` (Claude and Codex keep a session only once it had a prompt) |
| **prompt history** | Claude prompts in `site-a`, `site-b`, `folder with spaces`, `проект`, `my_project` and a missing folder, without spending quota: see the recipe above |
| **server** | a Debian 12+ or Ubuntu 22.04+ machine with systemd, reachable over SSH (this computer through `localhost` will do), with a throwaway sudo login (`<login>`, `<password>`) and no other tray's server part; [12-remote-agents](12-remote-agents.md) sets it up and cleans it back |
| **many subscriptions** | 17 or more subscriptions in total (Claude folder subscriptions can repeat under different names) |
| **demo data** | not on Linux yet: the Python client has no `--screenshots` run (cases that need it are not run) |

Limits and states can be fed without spending quota: [09-cli.md](09-cli.md#payloads).

## Evidence on Linux

| What | Where / how |
|---|---|
| a process's command line | `tr '\0' ' ' < /proc/<pid>/cmdline` or `pgrep -a codex` |
| a process's environment | `tr '\0' '\n' < /proc/<pid>/environ \| grep CODEX_HOME` |
| the tray registration | `busctl --user call org.kde.StatusNotifierWatcher /StatusNotifierWatcher org.freedesktop.DBus.Properties Get ss org.kde.StatusNotifierWatcher RegisteredStatusNotifierItems` (the app's item is `org.kde.StatusNotifierItem-<pid>-1`) |
| the tray tooltip (hosts that show none) | `busctl --user get-property org.kde.StatusNotifierItem-<pid>-1 /StatusNotifierItem org.kde.StatusNotifierItem ToolTip` |
| the tray menu's entries | `busctl --user call org.kde.StatusNotifierItem-<pid>-1 /MenuBar com.canonical.dbusmenu GetLayout iias 0 -1 0` |
| the app's logs | `<data>/logs/app-<yyyyMMdd>.log` (the app), `<data>/logs/backend-<yyyyMMdd>.log` (the backend) and `<data>/logs/cli-<yyyyMMdd>.log` (the CLI): a new file each day and past 1 MB (`app-<yyyyMMdd>_001.log`, `_002`, …), the last 7 of each kind kept; a line reads `<yyyy-MM-dd HH:mm:ss.fff zzz> INF\|WRN\|ERR <source>: <message>` (the source: the Python module in the app's file, e.g. `agents_toolkit.ui.controller`; the logging class in the others). The newest from bash: `ls -t <data>/logs/app-*.log \| head -1` |
| X11 or Wayland | `app-*.log` at start: `display: X11, the card goes under the tray icon` or `display: Wayland, the compositor places it` |
| where the card went (X11) | `app-*.log` on each show: `card: placed at <x>,<y> (X11), work area <x>,<y> <w>x<h>, click <x>,<y>` (`click unknown` without a click position) |
| the active window (X11) | `sleep 5; xprop -root _NET_ACTIVE_WINDOW` with the card opened within the 5 s, then `xprop -id <the id> _NET_WM_NAME` (`"Agents"` for the card, `"Search sessions"` and `"Settings"` for the panel windows) |
