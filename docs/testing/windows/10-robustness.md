# Robustness

Broken and hand-edited data files, missing agents and folders, secrets, the environment new agents inherit,
crashes, the Russian interface, themes, displays and long-term behaviour on Windows. Feature behaviour lives in the
area files; this file checks how the app holds up around it. The status-line command's own robustness (garbage input,
exit codes) is in [09-cli.md](09-cli.md).

## Data files

### ROB-01 · A damaged database falls back to the defaults
`P2` · `config`

**Needs:** the app running with some settings changed (language Русский, a pinned default folder); `sqlite3`
(`winget install SQLite.SQLite` once, then a new terminal).

1. Quit the app. Replace the contents of `<data>\agents-tray.db` with text, e.g.
   `Set-Content "$env:LOCALAPPDATA\AgentsTray\agents-tray.db" 'this is not a database'` (delete a leftover
   `agents-tray.db-wal` / `-shm` first, if there).
2. Start the app. Open the card.
3. Change any setting (tray menu → **Language** → **English**).

**Expect:**
- The app starts without an error dialog; the card is in English and the default folder is the home folder (defaults); the
  subscriptions are the main ones.
- `<data>` has `agents-tray.db.corrupt-<UTC yyyyMMddHHmmss>` holding the replaced text, and a new `agents-tray.db`;
  `app-*.log` has, as a warning, `settings: the database was damaged, moved it to agents-tray.db.corrupt-<time> and started over`.
- After step 3 the new database is valid: `sqlite3 "$env:LOCALAPPDATA\AgentsTray\agents-tray.db" "select language from general_settings"` gives `en`.

### ROB-02 · A bad value falls back on its own, the others stay
`P3` · `config`

1. Quit the app. In `<data>\agents-tray.db` set bad values, keeping `language` `ru`:
   `sqlite3 "$env:LOCALAPPDATA\AgentsTray\agents-tray.db" "update general_settings set language = 'ru', terminal = 'split', subscription_view = 'grid'" "insert into tile_looks (account_id, hidden, color) values ('<a subscription id>', 0, 'magenta'), ('Bad Id', 1, null)" "insert into hotkeys (action, hotkey) values ('toggleCard', 'Ctrl+Nope')"`
   (if `general_settings` has no row yet, change a setting in the app first, then quit; if `hotkeys` already has a
   `toggleCard` row, `update` it instead).
2. Start the app. Open the card, then the settings.

**Expect:**
- The interface is Russian (the good value is kept).
- The subscriptions use the view by their number, new agents use the Windows Terminal default (new window), the tile has
  no background, the `Bad Id` row is skipped, **Open or close the card** shows **Not set**.
- No error dialog; `<data>\logs\app-*.log` has no `unhandled exception` line.
- Also try `default_agent = 'gemini'` (the default agent is Claude) and `language = 'xx'` (English); nothing crashes.

### ROB-03 · A broken `accounts.json` is kept aside at the 0.8.0 import
`P2` · `config`

**Needs:** second Claude subscription (it exists in the data written by 0.8.0); no `agents-tray.db` yet, i.e. the
first start of the new version after 0.8.0.

1. Quit the app. Back up `<data>\agents-tray.db` (and `-wal` / `-shm`) to the backup folder and move them out of `<data>`;
   put a copy of 0.8.0's `accounts.json` back in `<data>` (from the backup or `accounts.json.imported`), then replace its
   contents with `[[[`.
2. Start the app. Open the card.

**Expect:**
- The card shows only the main subscriptions; no error dialog.
- `<data>\accounts.json.corrupt-<UTC yyyyMMddHHmmss>` holds the broken text; the main subscriptions are stored
  (`sqlite3 "$env:LOCALAPPDATA\AgentsTray\agents-tray.db" "select account_id, is_main from accounts"` lists only main rows).
- Restore: quit the app, delete the new `agents-tray.db*`, put the backed-up database back, start the app; the second
  subscription is back.

### ROB-04 · An unreadable database is never wiped
`P3` · `config`

**Needs:** second Claude subscription. The app quit.

1. Note the size and hash of `<data>\agents-tray.db` (`Get-FileHash`).
2. In a PowerShell window hold the file open exclusively:
   `$h = [IO.File]::Open("$env:LOCALAPPDATA\AgentsTray\agents-tray.db", 'Open', 'ReadWrite', 'None')`
3. Start the app, open the card, wait 15 s. Try **Settings → Agents → Subscriptions** and change a setting. In another
   window run `& "$env:LOCALAPPDATA\Programs\AgentsTray\agents-tray-cli.exe" versions`.
4. `$h.Close()`. Note the hash again. Quit and start the app again.

**Expect:**
- While the file is locked the app starts with the defaults and the main subscriptions and keeps changes in memory only;
  `backend-*.log` has the error `settings: could not read the database, changes will not be saved`; it does not crash.
- The CLI's `versions` fails with `The tray app's settings could not be read: …`.
- After step 4 the hash of `agents-tray.db` equals the one from step 1, and after the restart the second subscription
  is back.

### ROB-05 · Old status records are pruned at start
`P3` · `config`

1. Quit the app. Copy any file from `<data>\status\` to `<data>\status\11111111-2222-4333-8444-555555555555.json`; in the
   copy set `"sessionId"` to `11111111-2222-4333-8444-555555555555` and `"observedAt"` to a time 15 days ago
   (ISO 8601, e.g. `2026-11-01T10:00:00+00:00`).
2. Do the same in `<data>\antigravity\` with a conversation record (if there is one) and a made-up conversation id.
3. Start the app and wait 10 s.

**Expect:**
- Both copies are gone; records observed within the last 14 days stay.
- `<data>\logs\app-*.log` has `housekeeping: removed <n> status records and <m> launch markers` with n ≥ 1.

### ROB-06 · Logs rotate at 1 MB
`P3` · `config`

1. Quit the app. Pad today's newest app log over 1 MB (today's `app-<yyyyMMdd>.log`, made if there is none yet):

   ```powershell
   $logs = "$env:LOCALAPPDATA\AgentsTray\logs"; $day = Get-Date -Format yyyyMMdd
   $log = (Get-ChildItem "$logs\app-$day*.log" | Sort-Object LastWriteTime | Select-Object -Last 1).FullName
   if (-not $log) { $log = "$logs\app-$day.log" }
   1..30000 | % { "padding line $_ for the rotation check" } | Add-Content $log
   $log; (Get-Item $log).Length
   ```

2. Start the app; wait 10 s. `Get-ChildItem "$logs\app-$day*.log" | Select Name, Length, LastWriteTime`
3. Quit the app. Make eight small old logs: `20200101..20200108 | % { Set-Content "$logs\app-$_.log" 'old' }`
4. Start the app; wait 10 s. `Get-ChildItem "$logs\app-*.log" | Select Name`; then
   `Remove-Item "$logs\app-202001*.log"`.

**Expect:**
- Step 1 prints a length over 1 000 000.
- Step 2: the padded file is not touched (same length, still ends with `padding line 30000 for the rotation check`); a
  new file, the padded one's name with the next number (`app-<yyyyMMdd>_001.log` after `app-<yyyyMMdd>.log`), starts
  small and holds `started on Windows`.
- Step 4: at most 7 `app-*.log` files are left; the oldest dummies are gone (at least `app-20200101.log` and
  `app-20200102.log`), the file the app writes now stays.

### ROB-30 · An app that does not answer: run reads the database after a second
`P3` · `agent`

**Needs:** the app running; Claude's configurations include `plan`.

1. Suspend the app: Resource Monitor (`resmon`) → **CPU** → right-click `agents-tray.exe` → **Suspend Process**.
2. `& $cli run --config plan`; `/exit`.
3. Resume it the same way (**Resume Process**).

**Expect:**
- Step 2: the terminal shows `settings: the tray app did not answer within 1 s; reading the database`, then Claude
  starts with `--permission-mode plan` (read from the database); the same `WRN` line is in `cli-*.log`.
- After step 3 the app works as before, and the next `run` prints no warning.

## Secrets

### ROB-07 · A Claude agent's command line holds no credentials
`P2` · `account` `agent`

**Needs:** second Claude subscription.

1. Select the second subscription's tile; click **New agent**. Leave the session idle.
2. List the command lines:
   `Get-CimInstance Win32_Process | ? { $_.Name -match 'claude|agents-tray-cli|WindowsTerminal|OpenConsole' } | Select ProcessId, CommandLine`

**Expect:**
- No command line contains `sk-ant-`. The CLI's line has `run … --account <id>`, the agent's line has no token; the
  subscription's folder travels in `CLAUDE_CONFIG_DIR`, not in the arguments.
- The session's row in **Active sessions** names the second subscription.

### ROB-08 · No credentials in the app's files and logs
`P2` · `safe`

**Needs:** ROB-07 done (a session ran on a folder subscription).

1. Search the data folder for the token prefix:
   `Get-ChildItem "$env:LOCALAPPDATA\AgentsTray" -Recurse -File | Select-String -Pattern 'sk-ant-' -List | Select Path`

**Expect:**
- No hit: not in `agents-tray.db`, `config.json.imported`, `accounts.json.imported` (where they exist), `logs\app-*.log`, `logs\backend-*.log`, `logs\cli-*.log`, `status\`, `launches\`.

### ROB-09 · An agent started from the tray is not a child of a Claude session
`P2` · `agent`

Windows Terminal passes its caller's environment to a new tab, so variables of a Claude Code session must not reach
an agent the tray starts.

1. Quit the app. Open a Claude Code session in a terminal and let it run the app through its shell tool:
   `! & "$env:LOCALAPPDATA\Programs\AgentsTray\agents-tray.exe"` (the app now inherits `CLAUDECODE`, `CLAUDE_PID`…).
2. Open the card; start **New agent** with the Claude tile in `<work>\site-a`.
3. In the new Claude session send `hi`, then quit it with `/exit`.

**Expect:**
- The new session does not print "Transcript saving is off".
- A transcript for it exists under `~\.claude\projects\<site-a as dashes>\` and it shows in **Recent**.
- Afterwards: quit the app and start it again from the Start menu.

## Folders and names

### ROB-10 · Folders with spaces and non-ASCII letters
`P2` · `agent` `config`

**Needs:** three agents.

1. Open the card → arrow next to **New agent** → **Choose folder…** → `<work>\folder with spaces`. Quit the agent with
   its own exit command after it starts.
2. Repeat with `<work>\проект` for Codex (send `hi`, then `/quit`) and for the Antigravity CLI.
3. In **Recent**, click **Resume** on each of the three sessions; hover a running one and click **Open folder**.

**Expect:**
- Each terminal starts in the chosen folder (the agent's own status shows it); nothing is cut at the space or garbled.
- Resume starts each session in its folder; **Open folder** opens File Explorer there.
- The launch line and the folder menu show the names correctly.

### ROB-11 · A long folder path is shortened, the card keeps its width
`P3` · `config`

1. Make a folder whose full path is about 200 characters (nested folders under `<work>`).
2. Pin it: arrow → **Default folder** → **Choose folder…**.
3. Open the card and the arrow menu.

**Expect:**
- The launch line shows the path shortened with "…"; the card stays 380 wide.
- The menu lists the folder cut in the middle with "…" (its tooltip is the whole path) and stays inside the card;
  starting an agent there works.

## Agents files and processes

### ROB-12 · A broken transcript line does not break the lists
`P3` · `system`

**Needs:** finished sessions. Work on a copy of the transcript folder or a test machine.

1. Append `{"broken` as a new last line to the transcript of one finished Claude session in
   `~\.claude\projects\<folder>\<sessionId>.jsonl`.
2. Open the card; open **History**.

**Expect:**
- **Recent** and the history still list the session with its title; the other sessions are unaffected.
- No "Couldn't read the sessions" error.

### ROB-13 · Compressed Codex rollouts are skipped
`P3` · `system`

**Needs:** finished sessions (Codex).

1. Rename one finished Codex rollout `…\sessions\YYYY\MM\DD\rollout-…-<id>.jsonl` to `….jsonl.zst`.
2. Open the card and **History**; then rename the file back.

**Expect:**
- The session leaves **Recent** and the history without any error; the others stay. After renaming back it returns.

### ROB-14 · The app killed while agents run
`P2` · `agent`

**Needs:** live sessions.

1. `Stop-Process -Name agents-tray -Force`.
2. Check the agents' terminals. Start the app again from the Start menu. Open the card.

**Expect:**
- The three agents keep running; nothing is written into their terminals.
- After the restart, **Active sessions** lists all three with their states and subscriptions within 15 s.
- One tray icon only (a stale icon of the killed process disappears when the pointer passes over it).

### ROB-15 · Explorer restarts
`P2` · `safe`

The taskbar disappears for a few seconds.

**Needs:** live sessions.

1. `Stop-Process -Name explorer -Force` (Windows starts it again; if not, run `explorer.exe`).
2. Wait for the taskbar.

**Expect:**
- The tray icon comes back by itself within 10 s, with the session badge.
- A click opens the card next to the icon as before.

### ROB-16 · An agent removed while the app runs
`P2` · `system`

**Needs:** three agents; a test machine.

1. Rename every `codex` executable Settings → Agents → Installations lists (e.g. `codex.exe` → `codex.exe.off`, and
   the npm shim `codex.cmd`), so none is found.
2. Select the Codex tile; click **New agent**.
3. Rename them back.

**Expect:**
- Step 2 shows a dialog **Codex was not found** with the text `codex`; no terminal opens.
- The tile stays (Codex's data folder still exists, so Codex still counts as installed).
- After step 3 **New agent** works again.

### ROB-17 · Offline
`P3` · `agent`

1. Disconnect the network (airplane mode or disable the adapter).
2. Open the card; start a Claude session from the tray and quit it; open **History**; open Settings → Agents →
   **Installations**.
3. Reconnect.

**Expect:**
- The card, the history and launches work; the agent itself may report it is offline.
- Installations lists the installs and shows "Could not load the versions: …" (or the cached list with its "checked" time).

## Language

### ROB-18 · The Russian interface
`P2` · `config`

1. Tray menu → **Language** → **Русский**.
2. Look at the tray menu, the card (all sections), its menus (with a submenu's header row), the history window and
   every settings page.
3. Switch back: **Язык** → **English**.

**Expect:**
- Every text switches at once, without a restart: the tray menu reads **Новый агент**, **Настройки…**, **Язык**,
  **Выход**; the card **Подписки**, **Активные сессии** / **Нет активных сессий**, **Недавние**, **История**.
- No English text is left in the card, its menus or the settings (product names Claude, Codex, Antigravity and flag
  names stay as they are).
- No text is cut off or overlaps (Russian words are longer).
- `general_settings.language` is `ru`, then `en`.

### ROB-19 · Russian plurals and durations
`P3` · `agent` `config`

**Needs:** Russian interface; Claude only is enough.

1. Run 1, then 2, then 5 idle Claude sessions from the tray (no prompts).
2. Each time, read the card's title strip and hover the tray icon. Read a tile's reset times.

**Expect:**
- Title strip: `1 ждёт`, `2 ждут`, `5 ждут`; with one working session `1 работает`.
- Tray tooltip: `Agents · 1 сессия`, `… · 2 сессии`, `… · 5 сессий`.
- Reset times read like `сброс через 2 ч 14 мин` (units `д`, `ч`, `мин`).

## Theme and displays

### ROB-20 · Light and dark mode switch live
`P2` · `system`

1. Settings (Windows) → Personalization → Colors → Choose your mode → Light; then Dark (locked on a Windows that is not
   activated: the README's recipe).
2. With each, open the card, the settings window and the history window; look at the tray icon.

**Expect:**
- The card, the settings and the history repaint in the new mode without a restart; text stays readable.
- The tray icon follows the taskbar's mode (dark icon on a light taskbar, light on a dark one).
- The settings and history windows' title bars follow the mode.

### ROB-21 · The accent colour follows the desktop
`P3` · `system`

1. Settings (Windows) → Personalization → Colors → Accent color → Manual → pick a clearly different colour (locked on a
   Windows that is not activated: the README's recipe).
2. Open the card and the settings.

**Expect:**
- The default tile's dot, the selected tile's bar, the limit rings below 80 %, the selected settings page and radio marks
  use the new accent (softened toward the surface).

### ROB-22 · Transparency effects off
`P3` · `system`

1. Settings (Windows) → Personalization → Colors → Transparency effects → Off. Open the card. Turn it back on (locked on
   a Windows that is not activated: the README's recipe).

**Expect:**
- The card shows a solid background instead of acrylic; all text and controls stay readable. With effects on, the
  acrylic returns.

### ROB-23 · Display scaling
`P2` · `system`

1. Settings (Windows) → System → Display → Scale: 150 %, then 200 % (sign out and in if Windows asks). Return to the
   original value afterwards.
2. Each time, look at the tray icon (with and without a session badge), open the card, the settings and the history.

**Expect:**
- The icon is sharp at each size; the badge digits are readable.
- The card keeps its layout (no clipped text, the tiles in one row); the windows fit the screen.

### ROB-24 · A small screen
`P3` · `system`

1. Set the display resolution to 1366 × 768 (or the smallest available). Open the card with live sessions and finished
   sessions present; open the settings and the history.

**Expect:**
- The card fits the screen height and scrolls inside; its top and bottom are reachable.
- The settings and history windows fit inside the work area.

### ROB-25 · Two monitors
`P3` · `system`

**Needs:** two displays; the taskbar shown on both.

1. Click the tray icon on the main display, then (Settings → Personalization → Taskbar → Taskbar behaviors → Show my
   taskbar on all displays, "where the window is open") move the tray to the other display's taskbar if available.
2. Open the settings and the history from the tray menu.

**Expect:**
- The card opens next to the tray icon that was clicked, inside that display's work area.
- The settings and history windows open centred on the tray's display.

## Long runs

### ROB-26 · Idle cost
`P3` · `safe`

1. With live sessions and the card closed, watch `agents-tray` in Task Manager for 2 minutes; open the card and watch
   for 1 minute; leave it 30 minutes and compare memory.

**Expect:**
- CPU stays near 0 % with the card closed (a short peak every 10 s is fine) and low with it open (refresh every 2 s).
- Memory does not grow steadily over 30 minutes.

### ROB-27 · A long history
`P3` · `safe`

**Needs:** a machine with several hundred finished sessions per agent (up to 500 per agent are read).

1. Open **History**; time until the first page shows. Type a word in the search; switch tabs; turn pages.

**Expect:**
- "Reading sessions…" gives way to the list within about 5 s.
- Typing, tabs and pages respond at once (they filter in memory).

### ROB-28 · Sleep and resume
`P3` · `safe`

**Needs:** live sessions; a tile with limit data.

1. Note a tile's reset times. Put the machine to sleep for 10 minutes; wake it.
2. Open the card.

**Expect:**
- The tray icon and the card update again within 10 s; the reset times count down from the real time (about 10
  minutes less than before).

### ROB-29 · A save that fails while the app runs shows an error
`P3` · `config`

**Needs:** the app running, a setting that can be changed (tray menu → **Language**).

1. With the app running, make the database unwritable (a lock would only make the app wait 5 s first; a denied write
   fails at once):
   `icacls "$env:LOCALAPPDATA\AgentsTray\agents-tray.db" /deny "${env:USERNAME}:(W,WD,AD)"`
2. Change the language (tray menu → **Language** → **Русский**).
3. Restore: `icacls "$env:LOCALAPPDATA\AgentsTray\agents-tray.db" /remove:d $env:USERNAME`.

**Expect:**
- Step 2 shows the error dialog `The settings database could not be read or written: SQLite Error …`; the language stays
  as it was.
- After step 3 the same change succeeds.
