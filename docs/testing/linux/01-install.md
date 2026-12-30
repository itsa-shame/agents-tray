# Install, update, uninstall, start switches

The release archive and its `install.sh` (in the repository `scripts/deploy-linux.sh`), the source installer
`scripts/install-linux.sh`, the status lines the installer writes, updating, uninstalling by hand, the single instance
and the app's own switches (`--show`, `--exit`, `--screenshots`, `--render-icons`). The status-line commands themselves
are checked in [09-cli.md](09-cli.md); the tray icon in [02-tray.md](02-tray.md).

Most cases change the installed app or the agents' settings (`system`): run them on a test machine, or with the
person's OK, after the backup in the [Preparation](README.md#preparation). Run the installer and the app from a
terminal of the desktop session (see the README's notes for an agent).

### INS-01 · The archive matches its .sha256 and holds the installer and the app
`P2` · `safe`

**Needs:** `<archive>` and `<archive>.sha256` downloaded from the release into an empty folder.

1. `sha256sum -c agents-toolkit-<version>-linux-x64.tar.gz.sha256`
2. `tar -xzf agents-toolkit-<version>-linux-x64.tar.gz`; `ls -l agents-toolkit-<version>-linux-x64 agents-toolkit-<version>-linux-x64/app | head -20`

**Expect:**
- Step 1 prints `agents-toolkit-<version>-linux-x64.tar.gz: OK`.
- The folder holds an executable `install.sh` and `app/`; `app/` holds the client (the launcher `agents-toolkit`,
  `agents-toolkit.py` and the Python package `agents_toolkit/`, without `agents_toolkit/testengine`), the icon under `hicolor/`,
  and the executables `agents-toolkit-cli` and `agents-toolkit-backend` with their own .NET runtime (no system .NET needed).

### INS-02 · A fresh install with the defaults
`P1` · `system`

**Needs:** the app not installed (`~/.local/lib/agents-toolkit` absent); the client's packages (Python 3.12+, PyGObject
3.50+, GTK 4, libadwaita, pycairo: see the README's Preparation); a StatusNotifierItem host; Claude Code installed;
INS-01 done.

1. `bash agents-toolkit-<version>-linux-x64/install.sh`

**Expect:**
- The script prints `Installed into <home>/.local/lib/agents-toolkit/<yyyyMMddHHmmss> (<install>)` and
  `Status line added to <home>/.claude/settings.json: …`, and ends without an error.
- The app starts by itself, detached from the terminal (closing the terminal leaves it running): its icon appears in
  the panel's tray.
- `<data>/logs/app-*.log` gets `started on Linux` and `tray: registered with the StatusNotifierWatcher`.

### INS-03 · What the install leaves on disk
`P2` · `safe`

**Needs:** INS-02 done.

1. `ls -l ~/.local/lib/agents-toolkit`; `readlink ~/.local/lib/agents-toolkit/current`
2. `cat ~/.local/share/applications/agents-toolkit.desktop`

**Expect:**
- `~/.local/lib/agents-toolkit` holds one folder named by the install time and the symlink `current` pointing at it.
- The desktop entry has `Name=Agents Toolkit`, `Exec=<home>/.local/lib/agents-toolkit/current/agents-toolkit`,
  `Icon=<home>/.local/lib/agents-toolkit/current/hicolor/scalable/apps/agents-toolkit.svg`,
  `StartupWMClass=app.agentstoolkit.tray`, `Terminal=false`, `Categories=Development;`; the app shows up in the
  desktop's app launcher with the robot icon (on GNOME the card itself stays out of the dock).
- No `sudo` was asked for; nothing was written outside `~` (the backend's .NET runtime keeps its own
  `clr-debug-pipe-*` and `dotnet-diagnostic-*` files in `/tmp`; they do not count).

### INS-04 · Claude Code's status line is set through the stable path, with a backup
`P2` · `system`

**Needs:** `<home>/.claude/settings.json` exists without a `statusLine` key (a fresh Claude Code writes none: make
one with the README's recipe; INS-02 covers the missing file); the app not installed.

1. Run the installer as in INS-02.
2. Open `<home>/.claude/settings.json`.

**Expect:**
- `"statusLine": { "type": "command", "command": "/home/<user>/.local/lib/agents-toolkit/current/agents-toolkit-cli statusline" }`:
  through `current`, not the timestamped folder (the installer passes `--command-path`), so later installs keep it
  working.
- Every other key is unchanged; a `settings.json.bak-agents-toolkit-<yyyyMMdd-HHmmss>` file holds the old content.

### INS-05 · The Antigravity status line is set only when agy is installed
`P2` · `system`

**Needs:** two runs: one with the Antigravity CLI installed (`<home>/.gemini/antigravity-cli` exists, or
`<home>/.local/bin/agy`, or `agy` on PATH), one on an account without any of them. For the second, a scratch home
keeps the real install alone: `s=~/agents-toolkit-test/scratch-home; mkdir -p "$s"`.

1. With agy installed: run the installer; open `<home>/.gemini/antigravity-cli/settings.json`.
2. Without agy: `env -i HOME="$s" PATH=/usr/bin:/bin bash agents-toolkit-<version>-linux-x64/install.sh --no-start`
   (no `~/.local/bin` on PATH, no second app started); look for `$s/.gemini`. Remove `$s` afterwards.

**Expect:**
- Step 1: `statusLine` is `{ "type": "command", "command": "'/home/<user>/.local/lib/agents-toolkit/current/agents-toolkit-cli' statusline --agent antigravity", "stack_with_default": true }`
  (single quotes: agy runs it through `sh -c`); a backup exists when the file existed before.
- Step 2: nothing about Antigravity is printed and no `$s/.gemini` folder is created.

### INS-06 · Another status line is left alone
`P2` · `system`

**Needs:** `<home>/.claude/settings.json` with `"statusLine": { "type": "command", "command": "my-own-statusline" }`.

1. Run the installer.

**Expect:**
- It prints `… already has another statusLine; left it unchanged.` and `The status line was not installed (exit code 3).`;
  the install finishes and the app starts.
- `statusLine` still runs `my-own-statusline`; no backup was written for this run.

### INS-07 · Running the installer again changes no status line
`P3` · `system`

**Needs:** INS-02 done.

1. Run the same installer again.

**Expect:**
- It prints `Status line already set in <home>/.claude/settings.json` (and the same for Antigravity where installed);
  no new backup file appears.

### INS-08 · --no-statusline leaves the agents' settings alone
`P2` · `system`

**Needs:** the app not installed; note `sha256sum` of both `settings.json` files.

1. `bash agents-toolkit-<version>-linux-x64/install.sh --no-statusline`

**Expect:**
- Both files have the same checksum as before; no backup appears. The app is installed and started.

### INS-09 · --no-start installs without starting
`P2` · `system`

1. Quit the app; `bash agents-toolkit-<version>-linux-x64/install.sh --no-start`

**Expect:**
- `pgrep -af 'agents-toolkit(\.py|-backend)'` prints nothing afterwards; no tray icon. Starting `<app> &` afterwards works.

### INS-10 · --autostart starts the app with the session
`P2` · `system`

**Needs:** a desktop that runs XDG autostart entries (GNOME, KDE Plasma; on Hyprland use `exec-once` instead, see
the project README); no `~/.config/autostart/agents-toolkit.desktop`.

1. Install with `--autostart`.
2. `cat ~/.config/autostart/agents-toolkit.desktop`
3. Log out and log in again.

**Expect:**
- The script prints `Autostart: ~/.config/autostart/agents-toolkit.desktop (Hyprland: exec-once = <install>/agents-toolkit)`.
- The autostart file is a copy of the desktop entry (`Exec=<install>/agents-toolkit`).
- After logging in, the tray icon appears without starting the app by hand.

### INS-13 · Missing client packages stop the install with the command that installs them
`P3` · `system`

**Needs:** a test machine without one of the client's packages, e.g. libadwaita's typelib (Debian/Ubuntu:
`gir1.2-adw-1` not installed; `python3 -c 'import gi; gi.require_version("Adw", "1")'` fails).

1. Run the installer with `--no-start`; `echo $?`.

**Expect:**
- It prints `The app needs Python 3.12+, PyGObject 3.50+, GTK 4, libadwaita and pycairo (Ubuntu 26.04 and later have them):`
  and the install command for Debian/Ubuntu (`sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1`),
  Fedora and Arch, on stderr; exit code 1.
- Nothing was installed or stopped: no new folder under `~/.local/lib/agents-toolkit`, a running app keeps running.

### INS-14 · Updating while the app runs
`P1` · `system`

**Needs:** an older version installed and running (or the same version for a same-version check); `<data>/settings.db`
with some settings (change one first, for example Settings → Tiles → **Icons** → **OK**) and, once a subscription
changed (rename one in the settings), some `accounts` rows. `sqlite3` installed (`sudo apt install sqlite3`).

1. `sqlite3 ~/.local/share/AgentsToolkit/settings.db ".dump general_settings" > /tmp/before.sql` (read-only
   while the app runs); also `".dump accounts"` into `/tmp/before-accounts.sql`.
2. Run the newer archive's `install.sh`.

**Expect:**
- The running app quits (its icon goes away, `app-*.log` says `exit`) and the new one starts within a few seconds; one
  tray icon only, and the watcher lists only the new process's item.
- A new timestamped folder exists and `current` points at it; the folder before it stays (the two newest are kept,
  INS-17), older ones are gone.
- The same two `.dump` commands (run after the new app is up) print the same rows: the settings and subscriptions are unchanged.

### INS-15 · Updating while an agent started from the tray runs
`P2` · `system` `agent`

**Needs:** a Claude session started from the tray in `<work>/site-a` and still open.

1. Run the archive's installer again.
2. In the running session, send a one-word prompt.
3. Start another agent from the tray (menu or card).

**Expect:**
- The install finishes; the session's timestamped folder stays in place (the folder in use is never pruned) and the
  session's `agents-toolkit-cli run` keeps running (`pgrep -af agents-toolkit-cli` still lists it).
- The session's reply writes a new record into `<data>/status/` (its status line goes through `current`).
- The new agent starts from the new folder.

### INS-17 · Only the two newest installs are kept
`P3` · `system`

1. Run the installer three times in a row (a second apart).
2. `ls ~/.local/lib/agents-toolkit`

**Expect:**
- Two timestamped folders (the newest two by name) and `current`, pointing at the newest; every install printed
  `Status line already set …` (none failed with a missing `current/agents-toolkit-cli`).

### INS-18 · Uninstall by hand
`P2` · `system`

**Needs:** the app installed with `--autostart`; status lines set for Claude Code and Antigravity; no agent running.

1. Run, from the README's Uninstall section:

   ```bash
   ~/.local/lib/agents-toolkit/current/agents-toolkit-cli uninstall-statusline --command-path ~/.local/lib/agents-toolkit/current/agents-toolkit-cli
   ~/.local/lib/agents-toolkit/current/agents-toolkit-cli uninstall-statusline --agent antigravity --command-path ~/.local/lib/agents-toolkit/current/agents-toolkit-cli
   ~/.local/lib/agents-toolkit/current/agents-toolkit --exit
   rm -rf ~/.local/lib/agents-toolkit ~/.local/share/applications/agents-toolkit.desktop ~/.config/autostart/agents-toolkit.desktop
   ```

**Expect:**
- The first two print `Status line removed from …`; each file gets a backup and has no `statusLine` any more. (Without
  `--command-path` they would print `The status line is not this helper's; nothing removed.`, see CLI-26.)
- `--exit` removes the tray icon; no app process is left (`pgrep -af 'agents-toolkit(\.py|-backend)'` prints nothing).
- `<data>` stays; the app is gone from the launcher.

### INS-21 · The source installer
`P3` · `system`

**Needs:** a clone and the .NET 10 SDK (no workload); the client's packages (as for INS-02).

1. `bash scripts/install-linux.sh --no-statusline`

**Expect:**
- It copies the Python client (`scripts/stage-linux-client.sh`, without the test engine), builds the helper and the
  backend for this CPU (`linux-x64` or `linux-arm64`) and installs exactly as the archive does (timestamped folder,
  `current`, desktop entry) and starts the app; the temporary build folder is gone afterwards.
- The helper and the backend of this build are not self-contained: they run on the .NET 10 runtime of the SDK.

### INS-22 · An unknown installer option is refused
`P3` · `safe`

1. `bash agents-toolkit-<version>-linux-x64/install.sh --autostrat; echo $?`

**Expect:**
- `Unknown option: --autostrat` on stderr, exit code 2; nothing was installed or stopped.

### INS-23 · A second start opens the running app's card
`P1` · `safe`

**Needs:** the app running, the card closed.

1. `<app> &`, or start Agents Toolkit again from the launcher.

**Expect:**
- The running app's card opens; no second tray icon; after a moment `pgrep -af 'agents-toolkit(\.py|-backend)'` lists one
  client (`python3 -E -s …/agents-toolkit.py`) and one `agents-toolkit-backend`.

### INS-24 · --show opens the card
`P2` · `safe`

1. With the app running and the card closed: `<app> --show`
2. Quit the app; `<app> --show &`
3. Bind it in the desktop (Hyprland: `bind = SUPER ALT, A, exec, <app> --show` in `hyprland.conf`; GNOME and KDE: a
   custom shortcut, see the README's recipes); press the keys.

**Expect:**
- Step 1: the card opens. Step 2: the app starts and opens its card right away. (On GNOME the card goes to the
  top right of the work area until the tray icon has been clicked, then under the icon: CARD-01.)
- Step 3: the keys open the card (the replacement for global shortcuts on Linux).

### INS-25 · --exit quits the running app
`P2` · `safe`

1. With the app running: `<app> --exit`
2. Run it again with nothing running.

**Expect:**
- Step 1: the tray icon goes away; no app process remains (`pgrep -af 'agents-toolkit(\.py|-backend)'` prints nothing);
  `app-*.log` ends with `exit`. Agents started from the tray keep running.
- Step 2: returns at once; no app starts.

### INS-26 · --render-icons writes every icon state
`P3` · `safe`

1. `<app> --render-icons ~/agents-toolkit-test/icons`

**Expect:**
- `~/agents-toolkit-test/icons/tray-icons.png`: ten columns (no sessions; 3 idle; 3 with 1 working at three moments
  of the rolling eyes; 3 and 12 sessions with one that waits, a yellow lamp; a finished turn, a green lamp; two
  monochrome macOS template states) at 16, 24 and 32 px, light panel above, dark below.
- The process ends by itself; a running app keeps its icon.

### INS-27 · --screenshots renders the README images from made-up data
`P3` · `safe`

**Not on Linux yet:** the Python client parses `--screenshots` but renders nothing; it starts as a normal tray app
without its single-instance lock. Do not run the step; record the case as not run.

1. `<app> --screenshots ~/agents-toolkit-test/shots` (a card window shows while it runs).

**Expect:**
- `tray-icons.png` and the card PNGs are written; the process quits by itself within a minute; `<data>/settings.db`
  is unchanged (`.dump general_settings` and `.dump accounts` print the same as before).

### INS-28 · The startup log names the OS and every agent install
`P2` · `safe`

1. Start the app; wait 10 s; open the newest `<data>/logs/app-*.log` (`ls -t <data>/logs/app-*.log | head -1`).

**Expect:**
- `started on Linux` and `tray: registered with the StatusNotifierWatcher` (with a tray host running).
- Three lines `versions: claude: …`, `versions: codex: …`, `versions: antigravity: …`, each `not installed` or
  `<Method> <version> <path>` per install, separated by `; ` (distribution packages show as `SystemPackage`).

### INS-30 · Upgrading from 0.8.0 imports config.json and accounts.json once
`P1` · `system`

**Needs:** a 0.8.0 data folder: `<data>/config.json` with some settings (language, a pinned folder, a hidden tile, a
hotkey) and `<data>/accounts.json` with a second subscription; no `<data>/settings.db`. Back up `<data>` first.
`sqlite3` installed (`sudo apt install sqlite3`).

1. Start the new version (the app, or `agents-toolkit-cli` first: whichever starts first imports).
2. `ls <data>`; `sqlite3 <data>/settings.db "select language, pinned_folder from general_settings"`;
   `sqlite3 <data>/settings.db "select account_id, name from accounts"`; read the newest `<data>/logs/app-*.log`.
3. Quit the app. Write a new `<data>/config.json` by hand (`{ "language": "en" }`), start the app again.
4. To go back to 0.8.0: quit the app, rename `config.json.imported` and `accounts.json.imported` back.

**Expect:**
- Step 2: `settings.db` exists; `config.json` and `accounts.json` are renamed to `config.json.imported` and
  `accounts.json.imported` (kept); the queries show the old settings and subscriptions; the log has
  `settings: imported config.json into the database` and `settings: imported accounts.json into the database`.
  The card looks as it did with 0.8.0.
- Step 3: the new `config.json` is not imported (the database already has settings): the file stays where it is and the
  language in the database is unchanged.
- The `.imported` files are never read again; `accounts.json.imported` has no `protectedToken` (a Claude setup-token
  subscription is a folder one now, and 0.8.0 would need its token again).
