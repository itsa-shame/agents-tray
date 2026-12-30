# Test plan: macOS

The plan for macOS 14+ on Apple silicon. Case format, effect tags, runs and the rules for an agent are in the
[common README](../README.md); this file resolves the placeholders, prepares the machine and lists the fixtures.

The macOS build is made and installed in CI; on a Mac so far only the install cases and the card's panel have run.
The first run past them is a **Full** run, and a failure early on (the app does not start, no menu-bar icon, no card)
blocks most later cases — record it and stop.

> The settings database is encrypted. Wherever a case looks into `settings.db`, look into a plain copy:
> `~/Library/Application\ Support/AgentsToolkit/bin/agents-toolkit-cli settings-export /tmp/settings-copy.db`, then `sqlite3 /tmp/settings-copy.db "…"`.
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
| `<data>` | `~/Library/Application Support/AgentsToolkit` |
| `<bundle>` | `/Applications/Agents Toolkit.app` (where the app is moved from the archive, and the source installer's default; its `--apps <folder>` puts it elsewhere) |
| `<app>` | `<bundle>/Contents/MacOS/agents-toolkit` |
| `<cli>` | `<data>/bin/agents-toolkit-cli` (the app copies it there at its start from `<bundle>/Contents/Helpers`) |
| `<home>` | `~` |
| `<work>` | `~/agents-toolkit-test` (made in Preparation) |
| `<archive>` | `agents-toolkit-<version>-macos-arm64.tar.gz` with its `.sha256`; it holds only `Agents Toolkit.app` |
| `<folder>` | the folder the archive was unpacked into (it holds `Agents Toolkit.app`), for `deploy-macos.sh --source` |
| `<clone>` | a checkout of this repository at the tested version (its `scripts/deploy-macos.sh`) |
| `<server>`, `<login>`, `<password>` | a Debian or Ubuntu test server's address, a throwaway sudo login made for the run and its password ([12-remote-agents](12-remote-agents.md)) |

Shell for the steps: zsh in Terminal.app. Quote paths with spaces (`"$HOME/Library/Application Support/AgentsToolkit"`).

## What is particular to macOS

- The icon is a menu-bar status item drawn as a template image (monochrome); the session badge is a filled disc when
  any session works and a ring when all wait. No Dock icon.
- The card is a panel under the status item: no window buttons, not in the Dock or Command-Tab; it cannot be moved,
  closed (Cmd+W) or minimised (Cmd+M); it hides when the app loses the focus, on Esc and on a second click on the
  icon. Esc closes an open form first, then hides the card. The menu bar is at the top, so the card opens downward:
  the gear first, **New agent** last (CARD-38).
- The settings and the session history open in **windows of their own** (as on Windows): 1040 × 700 and 720 × 600,
  centred on the screen, a normal macOS title bar ("Settings", "Search sessions") with only the close button; Cmd+W,
  Esc or the close button closes them; the card hides when one opens (SET-54, HIS-01).
- The menu-bar icon's menu is a native NSMenu. The card's menus ("+", the folder arrow, tiles, view, the configuration
  button in a tile's details, history tabs) are drawn by the app inside the card, the same on every OS (CARD-34).
- There is no Terminal page and no Keyboard shortcuts page in the settings.
- New agents open in Terminal.app (`osascript` … `do script`). **Go to window** selects the Terminal.app or iTerm2 tab
  through AppleScript. Both need macOS's Automation permission: macOS asks "“Agents Toolkit” wants access to control
  “Terminal”" at the first agent start, or right after a source install run in Terminal (INS-35); the archive's app is
  signed ad hoc, so it may ask again after an update (see **Terminal control** under Fixtures).
- On a Mac where Claude Code never ran in Terminal, its first start shows first-run screens: theme, security notes, an
  offer to change Terminal.app's Option-as-Meta setting (decline it with Esc, so Terminal's profile stays as it is),
  and folder trust.
- Settings and subscriptions are one SQLite database, `<data>/settings.db` (with `-wal` / `-shm` beside it while
  the app runs), written by the app and read by `agents-toolkit-cli`; the cases name the table and column. `sqlite3` is
  built in (`/usr/bin/sqlite3`), e.g. `sqlite3 ~/Library/Application\ Support/AgentsToolkit/settings.db "select * from
  tile_looks"`; reading while the app runs is fine, editing rows only with the app quit. An unreadable database is made
  with `chmod 000` (restore with `chmod 600`). The app imports 0.8.0's `config.json` and `accounts.json` once and keeps
  them as `*.imported` (INS-30).
- The release archive holds only `Agents Toolkit.app`, signed ad hoc, with its helper inside (`Contents/Helpers`); it is
  moved into `/Applications` by hand. At every start the app copies the helper to `<cli>` when that is missing or
  older, and after each copy points the status lines at it (INS-02, INS-07, INS-38). A browser download is quarantined:
  the first open needs **Open Anyway** (INS-12). Uninstalling an archive app is by hand (INS-42).
- The source installer (`scripts/install-macos.sh`, which builds and runs `scripts/deploy-macos.sh`) puts the app into
  `/Applications` and runs as the user: it asks for an administrator password (sudo) only when `/Applications` or an
  older bundle there is not the user's, and refuses to run as root. A copy that 0.7.0 put into `~/Applications` is
  quit and removed. Run in Terminal, it signs the app with a local identity "Agents Toolkit Local Signing" made once in
  the login keychain (a trust dialog the first time; INS-36), so updates keep the Terminal grant; over SSH or with
  `--ad-hoc` it signs ad hoc. It removes a quarantine mark so Gatekeeper lets the app start. `deploy-macos.sh
  --uninstall` removes the app, the helper, the login item and the status lines again (INS-18); the data folder stays.
- Autostart is a LaunchAgent: `~/Library/LaunchAgents/app.agentstoolkit.tray.plist`.
- The Antigravity update freeze writes a marked block into `~/.zprofile`.

## Preparation

Once per run, before any `config` case:

1. Quit the app: menu-bar icon → right click → **Exit**, or `"/Applications/Agents Toolkit.app/Contents/MacOS/agents-toolkit" --exit`
   (0.7.0 lived in `~/Applications`).
2. Back up the app's data (it holds `settings.db`; with the app quit its `-wal` is folded in) and the agents' settings:

   ```bash
   b="$HOME/agents-toolkit-backup-$(date +%Y%m%d-%H%M)"; mkdir -p "$b"
   [ -d "$HOME/Library/Application Support/AgentsToolkit" ] && cp -R "$HOME/Library/Application Support/AgentsToolkit" "$b/data"
   for f in ~/.claude/settings.json ~/.gemini/antigravity-cli/settings.json ~/.codex/config.toml ~/.zprofile; do
     [ -f "$f" ] && cp "$f" "$b/$(basename "$(dirname "$f")")-$(basename "$f")"; done
   ```

3. Make the test folders: `mkdir -p ~/agents-toolkit-test/{site-a,site-b,"folder with spaces",проект}`
4. Write down the versions under test: the archive name, `claude --version`, `codex --version`, `agy --version`,
   `sw_vers -productVersion`.
5. Start the app: `open "/Applications/Agents Toolkit.app"`.
6. For a run that starts agents, reach **Terminal control** (Fixtures) before the first such case.

After the run: quit the app, replace `<data>` with `$b/data`, put the settings files, `~/.zprofile` and
`~/.claude/history.jsonl` (if a recipe changed it) back, start the app. The Automation permission stays; reset it, if wanted,
with `tccutil reset AppleEvents app.agentstoolkit.tray`.

## Recipes

**Prompt history** (Claude prompts in a few folders, for the folder menus): back up `~/.claude/history.jsonl`, then
append made-up lines; the newest line is the last, and the menus list the folders newest first. `missing-folder` is
never made (the menus skip it); `site-b` comes twice (listed once).

```bash
h=~/.claude/history.jsonl; [ -f "$h" ] && cp "$h" "$b/claude-history.jsonl"
for f in site-b missing-folder "folder with spaces" проект site-b site-a; do
  printf '{"display":"test","timestamp":%s000,"project":"%s"}\n' "$(date +%s)" "$HOME/agents-toolkit-test/$f" >> "$h"; done
```

Afterwards put the copy back (or delete the file if there was none).

**Settings file without a status line** (Claude Code's native installer writes no `~/.claude/settings.json`):
`printf '{"$schema":"https://json.schemastore.org/claude-code-settings.json","cleanupPeriodDays":30}\n' > ~/.claude/settings.json`

**A downloaded archive without a browser** (the quarantine mark a download gets; `tar` passes it on to what it
unpacks): `xattr -w com.apple.quarantine "0083;$(printf %x "$(date +%s)");Safari;$(uuidgen)" <archive>`, then
`xattr -l <archive>` shows it. `open "<bundle>"` takes the same LaunchServices path as a double click in Finder.

**Light or dark from a shell**:
`osascript -e 'tell application "System Events" to tell appearance preferences to set dark mode to true'` (`false` for
light).

## Notes for an agent on macOS

- The card is a floating panel (window level above 0). Window-capture and accessibility tools that skip such windows
  find it only by its window id: with Peekaboo, `peekaboo see --app "Agents Toolkit"` lists it among the candidates
  (`id=<n> 'Agents'`), then `peekaboo see --window-id <n>` captures just the card and maps its elements, and
  `peekaboo click --on <element> --snapshot <id>` clicks one by label instead of coordinates. On macOS 26 every
  third-party menu-bar item is listed as "Control Center"; the tray icon is told apart by its position
  (`peekaboo menubar list`, then `menubar click --index <n>`), and `app-*.log`'s `card: shown at …` confirms the click.
- Send keys to the app with System Events (`osascript -e 'tell application "System Events" to key code 53'` for Esc,
  `… to keystroke "w" using command down` for Cmd+W), and only while Agents Toolkit is the front app (`lsappinfo info -only name "$(lsappinfo front)"`).
  With the Catalyst head cliclick's key presses (`kp:esc`, `kp:delete`) did not reach the window while its typing
  (`t:`) did; not checked yet with the Swift client.
- On a Mac that is not a test machine, capture only the card's region (`screencapture -R x,y,w,h`), never the whole
  screen.
- A click on the wallpaper may trigger "click wallpaper to reveal desktop" (the windows slide away); a second click
  brings them back. The window server's frames (`CGWindowListCopyWindowInfo`, CARD-36) show where a window really is;
  System Events reports the app's own idea of it.
- The settings window is a normal titled window ("Settings"): window tools list it by that title, unlike the card.

## Fixtures

| Fixture | How to reach it |
|---|---|
| **clean data** | app quit, `<data>` renamed away, app started: the first-run state (`settings.db` is created at once with empty tables: no `general_settings` row until a setting changes, no `accounts` rows until a subscription changes). The agents' own files stay: Recent and the folder menus still show their finished sessions and prompts. The app puts `<cli>` into `<data>/bin` again at that start (and the status lines, already set, stay) |
| **Terminal control** | Agents Toolkit may control Terminal: the person answers **Allow** when the source installer (run in Terminal) has macOS ask (INS-35); after an install from the archive (and after each update of one) or over SSH, start one agent from the card (**New agent**) and let the person answer macOS's consent "“Agents Toolkit” wants access to control “Terminal”" with Allow (System Settings → Privacy & Security → Automation → Agents Toolkit → Terminal shows it). Unanswered, the prompt times out after about 2 minutes and no Terminal window opens |
| **three agents** | Claude Code, Codex CLI and the Antigravity CLI installed as their documentation describes (native installer / Homebrew / npm), each main login signed in and past its first-run screens; the card shows three main tiles |
| **claude only** | only Claude Code found: rename the other executables and data folders (`~/.codex`, `~/.gemini`) away for the case |
| **second Claude subscription** | a Claude subscription added with "+" in a folder of its own (SUB-43), signed in with a second account |
| **second Codex subscription** | a Codex subscription besides the main one, signed in: `<data>/codex/<id>/auth.json` exists |
| **second Antigravity subscription** | an Antigravity subscription besides the main one, signed in: `<data>/agy/<id>/antigravity-cli/antigravity-oauth-token` exists |
| **live sessions** | from the tray: one idle Claude session in `<work>/site-a`, one Codex session with one prompt sent in `<work>/site-b`, one idle `agy` session in `<work>/folder with spaces` |
| **finished sessions** | at least 3 finished sessions per agent across `site-a`, `site-b` and `folder with spaces` (Claude and Codex keep a session only once it had a prompt) |
| **prompt history** | Claude prompts in `site-a`, `site-b`, `folder with spaces`, `проект` and a missing folder, without spending quota: see the recipe above |
| **many subscriptions** | 17 or more subscriptions in total (Claude folder subscriptions can repeat under different names) |
| **server** | a Debian 12+ or Ubuntu 22.04+ machine with systemd, reachable over SSH, with a throwaway sudo login (`<login>`, `<password>`) and no other tray's server part; [12-remote-agents](12-remote-agents.md) sets it up and cleans it back |
| **demo data** | `<app> --screenshots <folder>` renders the README images from made-up data |

Limits and states can be fed without spending quota: [09-cli.md](09-cli.md#payloads).

## Evidence on macOS

| What | Where / how |
|---|---|
| a process's command line | `ps -o pid,command -p <pid>` or `pgrep -fl codex` |
| a process's environment | `ps eww -o command -p <pid>` (own processes only) |
| autostart | `~/Library/LaunchAgents/app.agentstoolkit.tray.plist`, `launchctl list \| grep agentstoolkit` |
| the Automation permission | System Settings → Privacy & Security → Automation; a timed-out prompt shows in `log show --last 10m --predicate 'process == "tccd"' \| grep -i agentstoolkit` |
| the bundle's owner and signature | `ls -ld "<bundle>"`, `codesign -dv "<bundle>" 2>&1 \| grep Signature` |
| the card's frame on screen | `osascript -l JavaScript` reading `CGWindowListCopyWindowInfo` for the app's layer-3 window (CARD-36) |
| the app's logs | `<data>/logs/app-*.log` (the app), `<data>/logs/cli-*.log` (the CLI): `app-<yyyyMMdd>.log`, past 1 MB `app-<yyyyMMdd>_001.log`…, the last 7 of each kind kept; the newest: `ls -t "<data>/logs"/app-*.log \| head -1` |
