# Install, update, uninstall, start switches

The release archive and its `install.ps1` (in the repository `scripts/deploy.ps1`), the source installer
`scripts/install.ps1`, the status lines the installer writes, updating and uninstalling, the single instance and the
app's own switches (`--show`, `--exit`, `--screenshots`, `--render-icons`). The status-line commands themselves are
checked in [09-cli.md](09-cli.md); the tray icon in [02-tray.md](02-tray.md).

Most cases change the installed app or the agents' settings (`system`): run them on a test machine, or with the
person's OK, after the backup in the [Preparation](README.md#preparation).

### INS-01 · The archive matches its .sha256 and holds the installer and the app
`P2` · `safe`

**Needs:** `<archive>` and `<archive>.sha256` downloaded from the release into an empty folder.

1. `Get-FileHash .\agents-toolkit-<version>-win-x64.zip -Algorithm SHA256`
2. `Get-Content .\agents-toolkit-<version>-win-x64.zip.sha256`
3. `Expand-Archive .\agents-toolkit-<version>-win-x64.zip .\agents-toolkit` and list `.\agents-toolkit`.

**Expect:**
- The `.sha256` file is one line, `<64 hex digits>  agents-toolkit-<version>-win-x64.zip`; its hash equals the one from
  step 1 (compare without case: `Get-FileHash` prints upper case).
- `.\agents-toolkit` holds `install.ps1` and `app\`; `app\` holds `agents-toolkit.exe` and `agents-toolkit-cli.exe`.

### INS-02 · A fresh install with the defaults
`P1` · `system`

**Needs:** the app not installed (`<install>` absent); Claude Code installed; INS-01 done.

1. `powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-toolkit\install.ps1`

**Expect:**
- The script prints `Installed into <install>` and `Status line added to <home>\.claude\settings.json: …`, and ends
  without an error.
- The app starts by itself: its icon appears in the notification area (or under `^`; TRAY-01 in
  [02-tray.md](02-tray.md)).
- `<data>\logs\app-*.log` gets a line `started on Windows`.
- No `agents-toolkit.exe` is left running from the archive folder: `Get-Process agents-toolkit | Select Path` shows only
  `<install>\agents-toolkit.exe`.

### INS-03 · What the install leaves on disk
`P2` · `safe`

**Needs:** INS-02 done.

1. `Get-ChildItem <install> | Select Name`; `"{0:N0} MB" -f ((Get-ChildItem <install> -Recurse -File | Measure Length -Sum).Sum / 1MB)`
2. Look for `Zone.Identifier` streams: `Get-ChildItem <install> -Recurse -File | Get-Item -Stream Zone.Identifier -ErrorAction SilentlyContinue`

**Expect:**
- `<install>` holds `agents-toolkit.exe`, `agents-toolkit-cli.exe` and their libraries; about 170 MB (the app carries the
  Windows App SDK).
- No file carries a `Zone.Identifier` stream (the installer unblocks what came from the download).
- Nothing was written to `Program Files` and no administrator prompt appeared.
- `<data>` exists; until a setting changes it holds `settings.db` (empty tables, no `general_settings` row), `logs`,
  `instance` and `versions` (`probes.json` from the startup scan of the agents' installs).

### INS-04 · Claude Code's status line is set, with a backup
`P2` · `system`

**Needs:** `<home>\.claude\settings.json` exists without a `statusLine` key (a fresh Claude Code writes none: make
one with the README's recipe; INS-02 covers the missing file); the app not installed.

1. Note the files in `<home>\.claude`.
2. Run the installer as in INS-02.
3. Open `<home>\.claude\settings.json`.

**Expect:**
- It has `"statusLine": { "type": "command", "command": "C:/Users/<user>/AppData/Local/Programs/AgentsToolkit/agents-toolkit-cli.exe statusline" }`:
  forward slashes (Claude Code runs it through Git Bash), the path in double quotes only when it holds a space.
- Every other key of the file is unchanged.
- A new file `settings.json.bak-agents-toolkit-<yyyyMMdd-HHmmss>` holds the file as it was before.

### INS-05 · The Antigravity status line is set only when agy is installed
`P2` · `system`

**Needs:** two runs: one with the Antigravity CLI installed (`<home>\.gemini\antigravity-cli` exists, or
`%LOCALAPPDATA%\agy\bin\agy.exe`, or `agy` on PATH), one on a machine or account without any of them. On a test
machine, for the second run rename `%LOCALAPPDATA%\agy` and `<home>\.gemini` away (and any other `agy` on PATH) and
put them back afterwards.

1. With agy installed: run the installer; open `<home>\.gemini\antigravity-cli\settings.json`.
2. Without agy: run the installer; look for `<home>\.gemini`.

**Expect:**
- Step 1: `statusLine` is `{ "type": "command", "command": "<install>\agents-toolkit-cli.exe statusline --agent antigravity", "stack_with_default": true }`
  (backslashes; double quotes around the path only when it holds a space); a `settings.json.bak-agents-toolkit-*`
  backup exists when the file existed before.
- Step 2: the installer prints nothing about Antigravity and creates no `<home>\.gemini` folder.

### INS-06 · Another status line is left alone
`P2` · `system`

**Needs:** `<home>\.claude\settings.json` with `"statusLine": { "type": "command", "command": "my-own-statusline" }`.

1. Run the installer.
2. Open `<home>\.claude\settings.json`.

**Expect:**
- The installer prints `… already has another statusLine; left it unchanged.` and a warning
  `The status line was not installed (exit code 3).`; the install itself finishes and the app starts.
- `statusLine` still runs `my-own-statusline`; no backup file was written for this run.

### INS-07 · Running the installer again changes no status line
`P3` · `system`

**Needs:** INS-02 done.

1. Run the same installer again.

**Expect:**
- It prints `Status line already set in <home>\.claude\settings.json` (and the same for Antigravity where installed).
- No new `settings.json.bak-agents-toolkit-*` file appears in either folder.

### INS-08 · -NoStatusLine leaves the agents' settings alone
`P2` · `system`

**Needs:** the app not installed; note the hash of both `settings.json` files (`Get-FileHash`).

1. `powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-toolkit\install.ps1 -NoStatusLine`

**Expect:**
- Both `settings.json` files have the same hash as before; no backup file appears.
- The app is installed and started.

### INS-09 · -NoStart installs without starting
`P2` · `system`

**Needs:** the app not running.

1. `powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-toolkit\install.ps1 -NoStart`

**Expect:**
- The script prints `Installed into <install>`; no `agents-toolkit` process runs afterwards and no icon appears.
- Starting `<app>` by hand afterwards works (icon appears).

### INS-10 · -Autostart starts the app with the session
`P2` · `system`

**Needs:** no `Agents Toolkit.lnk` in `shell:startup`.

1. Install with `-Autostart`.
2. Open `shell:startup`; check the shortcut's target.
3. Sign out and sign in again (on a VM driven by an agent: reboot with autologon instead, see the README's recipes).

**Expect:**
- The script prints `Autostart shortcut: …\Startup\Agents Toolkit.lnk`.
- The shortcut points at `<install>\agents-toolkit.exe`, working folder `<install>`.
- After signing in, the icon appears without starting the app by hand; the `agents-toolkit` process's parent is
  `explorer.exe`.

### INS-11 · A missing .NET 10 Runtime stops the install
`P3` · `system`

**Needs:** a test machine without the .NET 10 Runtime (and so without the Desktop Runtime or the SDK)
(`dotnet --list-runtimes` shows no `Microsoft.NETCore.App 10.*`, or `dotnet` is missing).

1. Run the archive's installer.

**Expect:**
- It stops with `Agents Toolkit needs the .NET 10 Runtime: winget install Microsoft.DotNet.Runtime.10 (or https://dotnet.microsoft.com/download/dotnet/10.0).`
- `<install>` was not created or changed; no status line was written.

### INS-12 · The downloaded app starts without a security prompt
`P2` · `system`

**Needs:** the archive downloaded with a browser (it carries the "from the internet" mark); the app not installed.

1. Run the installer; let it start the app.
2. Quit the app, start `<app>` again from Explorer by double click.

**Expect:**
- No SmartScreen "Windows protected your PC" dialog and no "Open File – Security Warning" appears in either step.

### INS-14 · Updating while the app runs
`P1` · `system`

**Needs:** an older version installed and running (for a same-version check, the current archive works too);
some settings in `<data>\settings.db` (`general_settings`: language, a pinned folder: the card's arrow →
**Default folder ▸**); and rows in `accounts`, which exist only once a subscription changed (rename one in Settings →
Agents → Subscriptions, or add one). Without them, check `general_settings` alone. `sqlite3` is needed
(`winget install SQLite.SQLite` once, then a new terminal).

1. Save the query output aside (reading while the app runs is fine):
   `sqlite3 "$env:LOCALAPPDATA\AgentsToolkit\settings.db" ".dump general_settings" ".dump accounts" > <work>\db-before.sql`
2. Run the newer archive's `install.ps1`.

**Expect:**
- The running app quits by itself (its icon goes away) and the new one starts within a few seconds; one icon only.
- `(Get-Item <app>).VersionInfo.ProductVersion` starts with the archive's version.
- The same `.dump` query run again gives output equal to `<work>\db-before.sql` (compare with `fc`); subscriptions and
  settings are as before.

### INS-15 · Updating while an agent started from the tray runs
`P2` · `system` `agent`

**Needs:** a Claude session started from the tray in `<work>\site-a` and still open.

1. Run the archive's installer again.
2. In the running session, send a one-word prompt.
3. Start another agent from the tray (**New agent**).

**Expect:**
- The installer prints `In use, parked: <file>` for the files the running `agents-toolkit-cli` holds, and finishes.
- `<install>\.replaced\` holds those files with a time stamp suffix (`agents-toolkit-cli.exe.<yyyyMMddHHmmss>`…).
- The running session keeps working; its reply updates the limits (a new record in `<data>\status\`).
- The new agent starts normally.

### INS-16 · The next install clears the parked files
`P3` · `system`

**Needs:** INS-15 done; every agent started before the update has ended.

1. Run the installer once more.

**Expect:**
- `<install>\.replaced\` is empty (or holds only files of agents that still run).

### INS-18 · Uninstall
`P2` · `system`

**Needs:** the app installed with `-Autostart`; status lines set for Claude Code and Antigravity; no agent running.

1. `powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-toolkit\install.ps1 -Uninstall`
2. Check `<home>\.claude\settings.json`, `<home>\.gemini\antigravity-cli\settings.json`, `shell:startup`, `<install>`, `<data>`.

**Expect:**
- The app quits (icon gone). The script prints `Status line removed from …` for both files,
  `Removed …\Startup\Agents Toolkit.lnk` and `Removed <install>`.
- Neither `settings.json` has a `statusLine` any more; each got a `settings.json.bak-agents-toolkit-*` backup.
- `<install>` and the Startup shortcut are gone; `<data>` is still there with `settings.db`
  (settings and subscriptions as before; `sqlite3 <db> ".dump general_settings"` is unchanged).

### INS-19 · Uninstall while agents run
`P3` · `system` `agent`

**Needs:** a Claude session started from the tray, still open.

1. Run `install.ps1 -Uninstall`.
2. End the session (`/exit`), then delete `<install>` by hand.

**Expect:**
- Step 1 warns `<n> files in <install> are still used by running agents; delete the folder after they exit.`
  The session keeps running.
- Step 2: the folder can be deleted once the session ended.

### INS-20 · Uninstalling a test install leaves the real autostart alone
`P3` · `system`

**Needs:** the real install with `-Autostart` (shortcut points at `<install>\agents-toolkit.exe`).

1. `install.ps1 -Target <work>\scratch-install -NoStatusLine -NoStart`
2. `install.ps1 -Uninstall -Target <work>\scratch-install`
3. Open `shell:startup`.

**Expect:**
- `<work>\scratch-install` is created in step 1 and removed in step 2.
- `Agents Toolkit.lnk` is still there and still points at `<install>\agents-toolkit.exe`.
- Note: step 2 sends `--exit` through the single instance, so the running real app quits too; start it again
  afterwards (see the report on this case).

### INS-21 · The source installer
`P3` · `system`

**Needs:** a clone of the repository, the .NET 10 SDK and the `maui` workload (`dotnet workload install maui`, once,
as administrator).

1. From the clone: `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install.ps1 -NoStatusLine`

**Expect:**
- It publishes into a temporary folder, then installs into `<install>` exactly as the archive does and starts the app.
- The temporary `agents-toolkit-publish-*` folder under `%TEMP%` is gone afterwards.
- `<install>\agents-toolkit-cli.exe` exists next to the app.

### INS-22 · An unknown installer option is refused
`P3` · `safe`

1. `powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-toolkit\install.ps1 -Autostrat`

**Expect:**
- PowerShell refuses the parameter (`A parameter cannot be found that matches parameter name 'Autostrat'`); nothing is
  installed or stopped.

### INS-23 · A second start opens the running app's card
`P1` · `safe`

**Needs:** the app running, the card closed.

1. Start `<app>` again (double click in Explorer).

**Expect:**
- The card of the running app opens; no second icon appears; `Get-Process agents-toolkit` lists one process
  (the second one ends at once).

### INS-24 · --show opens the card
`P2` · `safe`

1. With the app running and the card closed: `& <app> --show` from a terminal.
2. Quit the app; run `& <app> --show` again.

**Expect:**
- Step 1: the running app's card opens (Windows may leave it behind the terminal: a `--show` from a background
  process cannot take the foreground).
- Step 2: the app starts and opens its card right away.

### INS-25 · --exit quits the running app
`P2` · `safe`

1. With the app running: `& <app> --exit`.
2. Run `& <app> --exit` again with nothing running.

**Expect:**
- Step 1: the icon goes away and no `agents-toolkit` process is left; `app-*.log` ends with `exit`. Agents started from
  the tray keep running.
- Step 2: returns at once; no app starts.

### INS-26 · --render-icons writes every icon state
`P3` · `safe`

1. `& <app> --render-icons <work>\icons` (the app may be running).

**Expect:**
- `<work>\icons\tray-icons.png` exists: ten columns (no sessions; 3 idle; 3 with 1 working at three moments of
  the rolling eyes; 3 and 12 sessions with one that waits, a yellow lamp; a finished turn, a green lamp; two monochrome
  macOS template states) at 16, 24 and 32 px, light panel above, dark below.
- The process ends by itself; a running app is not disturbed (its icon stays).

### INS-27 · --screenshots renders the README images from made-up data
`P3` · `safe`

1. `& <app> --screenshots <work>\shots` (the app may be running; the run takes the focus for a few seconds).

**Expect:**
- `<work>\shots` gets `tray-icons.png`, `card-dark.png`, `card-light.png`, `card-tip-*.png`, `card-antigravity-*.png`,
  `history-*.png`, `settings-*.png` (incl. `settings-tiles-*`, `settings-history-*`, `settings-versions-*`,
  `settings-configurations-*`, `settings-search-*`), `add-subscription-*.png` and `card-ru.png`.
- The images show made-up subscriptions and sessions only (no names, folders or ids from this machine).
- The process quits by itself; `sqlite3 <db> ".dump general_settings"` (the `.db` in `<data>`) is unchanged; a running app keeps its icon.

### INS-28 · The startup log names the OS and every agent install
`P2` · `safe`

1. Start the app; wait 10 s; open `<data>\logs\app-*.log`.

**Expect:**
- A line `started on Windows`.
- Three lines `versions: claude: …`, `versions: codex: …`, `versions: antigravity: …`, each either `not installed` or
  `<Method> <version> <path>` per install, separated by `; ` (for example `versions: claude: Native 2.1.330 C:\Users\<user>\.local\bin\claude.exe`).

### INS-29 · The installer starts the app outside the calling session's environment
`P3` · `system` `agent`

**Needs:** a Claude Code session in a terminal (its environment has `CLAUDECODE` and `CLAUDE_CODE_SESSION_ID`).

1. From a shell inside that session, run the archive's installer.
2. Start **New agent** (Claude) from the tray; in the new session send a one-word prompt; end it.

**Expect:**
- The app was started through Explorer: the new Claude session writes its transcript (a new
  `<home>\.claude\projects\…\<id>.jsonl` file) and does not say "Transcript saving is off".

### INS-30 · The first start after an upgrade from 0.8.0 imports the JSON files
`P1` · `system`

**Needs:** 0.8.0 installed with `<data>\config.json` (language `ru`, a pinned folder, `terminal` `newTab`) and
`<data>\accounts.json` (a renamed or added subscription); no `settings.db` yet; the new archive; `sqlite3`
(`winget install SQLite.SQLite`).

1. Quit the app. Run the new archive's `install.ps1`; let it start the app.
2. Read the files in `<data>` and `<data>\logs\app-*.log`; run
   `sqlite3 "$env:LOCALAPPDATA\AgentsToolkit\settings.db" "select language, terminal, pinned_folder from general_settings" "select account_id, name, is_main from accounts"`.
3. Quit the app. Write `{ "language": "en" }` to a new `<data>\config.json`. Start the app again.

**Expect:**
- Step 2: `config.json` and `accounts.json` were renamed to `config.json.imported` and `accounts.json.imported`
  (both kept); `backend-*.log` has `settings: imported config.json into the database` and
  `settings: imported accounts.json into the database`. The queries return `ru`, `newTab` and the pinned folder, and
  the subscriptions as in 0.8.0; the card shows them as before.
- Step 3: the new `config.json` is not imported while the database has settings: it stays where it is, and
  `general_settings.language` is still `ru`.
- `accounts.json.imported` has no `protectedToken`: a Claude setup-token subscription is a folder one now.
- Going back to 0.8.0 (not part of this case): rename the `.imported` files back; a setup-token subscription needs its
  token again there.
