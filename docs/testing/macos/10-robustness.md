# Robustness

Broken and hand-edited data files, missing agents and folders, secrets and the Keychain key, crashes, the Russian
interface, appearance, displays and long-term behaviour on macOS. Feature behaviour lives in the area files; this file
checks how the app holds up around it. The status-line command's own robustness is in [09-cli.md](09-cli.md).

`D="$HOME/Library/Application Support/AgentsTray"` in the commands below. Cases that start agents from the app need
the README's **Terminal control**.

## Data files

Settings and subscriptions are in one SQLite database, `$D/agents-tray.db` (`-wal` and `-shm` beside it while the app
runs). Read it with the built-in `sqlite3` (reading while the app runs is fine); edit rows only with the app quit.

### ROB-01 · A damaged database is moved aside and the defaults are used
`P2` · `config`

**Needs:** the app running with some settings changed (language Русский, a pinned default folder) and the second
Claude subscription.

1. Quit the app. Copy `$D/agents-tray.db` to the backup folder. `printf 'this is not a database' > "$D/agents-tray.db"`;
   `rm -f "$D/agents-tray.db-wal" "$D/agents-tray.db-shm"`.
2. Start the app. Open the card. `ls "$D"`; `grep 'settings:' "$D"/logs/app-*.log`
3. Change any setting (menu → **Language** → **English**); `sqlite3 "$D/agents-tray.db" "select language from general_settings"`

**Expect:**
- The app starts without an alert; the card is in English with the main subscriptions only, and the default folder is
  the home folder (the defaults).
- `$D/agents-tray.db.corrupt-<UTC yyyyMMddHHmmss>` holds the text of step 1; a new `agents-tray.db` is there. `app-*.log`
  has the warning `settings: the database was damaged, moved it to agents-tray.db.corrupt-<time> and started over`.
- After step 3 the new database holds `en`.
- Restore: quit the app, put the backed-up `agents-tray.db` back (remove the new one and its `-wal`/`-shm`), start the
  app; the settings and the second subscription are back.

### ROB-02 · A bad value falls back on its own, the others stay
`P3` · `config`

**Needs:** a row in `general_settings` (change any setting first), `language` `ru`.

1. Quit the app. `sqlite3 "$D/agents-tray.db" "update general_settings set subscription_view = 'grid', terminal =
   'split', default_agent = 'gemini'; insert into tile_looks (account_id, hidden, color) values ('Bad Id', 0, 'teal');
   insert into hotkeys (action, hotkey) values ('toggleCard', 'Banana+Q')"`.
2. Start the app. Open the card.
3. Quit the app. `sqlite3 "$D/agents-tray.db" "update general_settings set language = 'xx'"`. Start the app.

**Expect:**
- Step 2: the interface is Russian (the good value is kept); the subscriptions use the view by their number; new
  agents open in a new window (`terminal` falls back to `newWindow`) and the default agent is Claude; the `tile_looks`
  row with the bad id and the `hotkeys` row with the bad shortcut are skipped.
- No alert; `$D/logs/app-*.log` has no `unhandled exception` line.
- Step 3: the interface is English.

### ROB-03 · A broken `accounts.json` from 0.8.0 is kept aside at the import
`P2` · `config`

**Needs:** 0.8.0's data as in INS-30 (`$D/accounts.json` with a second Claude subscription, `config.json`, no
`agents-tray.db`); the new version not started on it yet.

1. Quit the app. Copy `$D/accounts.json` to the backup folder. `printf '[[[' > "$D/accounts.json"`.
2. Start the app. Open the card. `ls "$D"`

**Expect:**
- The card shows only the main subscriptions; no alert; the main subscriptions are stored in `accounts`.
- `$D/accounts.json.corrupt-<UTC yyyyMMddHHmmss>` holds the broken text.
- Restore: quit the app, put the backed-up `accounts.json` back and remove `agents-tray.db` (with `-wal`/`-shm`), start
  the app; the import runs again and the second subscription is back.

### ROB-04 · An unreadable database is never wiped
`P3` · `config`

**Needs:** second Claude subscription. The app quit.

1. `shasum -a 256 "$D/agents-tray.db"`; `chmod 000 "$D/agents-tray.db"`.
2. Start the app, open the card, wait 15 s. Change a setting (menu → **Language**). Open **Settings** → **Agents ›
   Subscriptions**. `grep 'settings:' "$D"/logs/app-*.log`
3. Quit the app. `chmod 600 "$D/agents-tray.db"`; `shasum -a 256 "$D/agents-tray.db"`. Start the app again.

**Expect:**
- While the file is unreadable the app starts with the defaults and the main subscriptions and keeps its changes in
  memory only (nothing is saved); `backend-*.log` has the error `settings: could not read the database, changes will not be
  saved`. What else it shows is written down.
- After step 3 the hash equals the one from step 1 (nothing was written), and the settings and the second subscription
  are back.

### ROB-05 · Old status records are pruned at start
`P3` · `config`

1. Quit the app. Copy any file from `$D/status/` to `$D/status/11111111-2222-4333-8444-555555555555.json`; in the copy
   set `"sessionId"` to `11111111-2222-4333-8444-555555555555` and `"observedAt"` to a time 15 days ago (ISO 8601).
2. Do the same in `$D/antigravity/` with a conversation record (if there is one) and a made-up conversation id.
3. Start the app and wait 10 s.

**Expect:**
- Both copies are gone; records observed within the last 14 days stay.
- `$D/logs/app-*.log` has `housekeeping: removed <n> status records and <m> launch markers` with n ≥ 1.

### ROB-06 · Logs rotate at 1 MB
`P3` · `config`

**Needs:** no file of today past the first yet: `ls "$D"/logs/app-$(date +%Y%m%d)_*.log` finds nothing.

1. Quit the app. `f="$D/logs/app-$(date +%Y%m%d).log"`;
   `for i in $(seq 30000); do echo "padding line $i for the rotation check"; done >> "$f"`; `ls -l "$f"`
2. Start the app; wait 5 s. `ls -l "$D/logs"`; `tail -1 "$f"`; `grep 'started on' "$D/logs/app-$(date +%Y%m%d)_001.log"`
3. Quit the app. `for d in 01 02 03 04 05 06 07 08; do echo old > "$D/logs/app-202001$d.log"; done`; start the app;
   wait 5 s; `ls "$D"/logs/app-*.log`. Afterwards remove the dummies that are left: `rm -f "$D"/logs/app-2020*.log`.

**Expect:**
- Step 1: today's `app-<yyyyMMdd>.log` is over 1 000 000 bytes.
- Step 2: `started on MacOS` lands in a new `app-<yyyyMMdd>_001.log`; the padded file keeps the size step 1 showed
  and still ends with `padding line 30000 for the rotation check` (nothing was added to it).
- Step 3: at most 7 `app-*.log` files are left: the oldest dummies are gone (at least `app-20200101.log` and
  `app-20200102.log`; more when other logs exist, such as step 2's two files of today), the newest files stay.
  `cli-*.log` files are counted on their own.

### ROB-29 · A save that fails while the app runs shows an error and keeps the old value
`P3` · `config`

**Needs:** the app running with a row in `general_settings` (change any setting first).

1. In a second Terminal window hold the database's write lock: `sqlite3 "$D/agents-tray.db" "begin exclusive;" ".shell
   sleep 120"`.
2. In the app change a setting that saves at once (menu → **Language** → **Русский**), within those 120 s.
3. After the lock is released (the command ends), look at the setting and `sqlite3 "$D/agents-tray.db" "select language
   from general_settings"`.

**Expect:**
- Step 2: after about 5 s (the app waits that long for the lock) an error dialog `The settings database could not be
  read or written: SQLite Error 5: 'database is locked'.`; the setting stays as it was.
- Step 3: the language is still the old one in the app and in the table; the next change saves normally.

### ROB-30 · An app that does not answer: run reads the database after a second
`P3` · `agent`

**Needs:** the app running; Claude's configurations include `plan`.

1. `kill -STOP "$(pgrep -x agents-tray)"`
2. `"$cli" run --config plan`; `/exit`.
3. `kill -CONT "$(pgrep -x agents-tray)"`

**Expect:**
- Step 2: the terminal shows `settings: the tray app did not answer within 1 s; reading the database`, then Claude
  starts with `--permission-mode plan` (read from the database); the same `WRN` line is in `cli-*.log`.
- After step 3 the app works as before, and the next `run` prints no warning.

## Secrets

### ROB-07 · A Claude token never appears on a command line
`P2` · `account` `agent`

**Needs:** second Claude subscription.

1. Select the second subscription's tile; click **New agent**. Leave the session idle.
2. `ps -axo pid,command | grep -E 'claude|agents-tray-cli|osascript' | grep -v grep`

**Expect:**
- No command line contains `sk-ant-`. The CLI's line has `run … --account <id>`.
- The session's row in **Active sessions** names the second subscription.

### ROB-08 · No token in the app's files and logs
`P2` · `safe`

**Needs:** ROB-07 done.

1. `grep -rl 'sk-ant-' "$D"`
2. `sqlite3 "$D/agents-tray.db" "select account_id, substr(protected_token, 1, 3) from accounts"`

**Expect:**
- No hit: not in `agents-tray.db` (nor its `-wal`/`-shm`), `logs/`, `status/`, `launches/`, nor in a
  `config.json.imported` / `accounts.json.imported` kept from the upgrade.
- `accounts.protected_token` holds the token only as a `v1:` value (AES-GCM); step 2 prints `v1:` for each token
  subscription.

### ROB-33 · The Keychain key is gone
`P3` · `system` `account`

**Needs:** second Claude subscription; a test machine (the stored tokens become unreadable).

1. `security delete-generic-password -s AgentsTray -a token-key`
2. Select the second Claude subscription's tile; click **New agent**.
3. Remove that subscription and add it again with its token.

**Expect:**
- Step 2: the terminal prints `There is no encryption key in the macOS Keychain; add the subscription again.` and
  `Press Enter to close this window.`; no `claude` starts.
- Step 3 creates a new key (`security find-generic-password -s AgentsTray -a token-key` finds it) and the subscription
  launches again.

## Folders and names

### ROB-10 · Folders with spaces and non-ASCII letters
`P2` · `agent` `config`

**Needs:** three agents.

1. Card → arrow next to **New agent** → **Choose folder…** → `<work>/folder with spaces`. Quit the agent after it starts.
2. Repeat with `<work>/проект` for Codex (send `hi`, then `/quit`) and for the Antigravity CLI.
3. In **Recent**, click **Resume** on each; hover a running one and click **Open folder**.

**Expect:**
- Each Terminal.app window starts in the chosen folder; nothing is cut at the space or garbled (the `cd '<folder>'`
  quoting holds).
- Resume starts each session in its folder; **Open folder** opens Finder there.

### ROB-11 · A long folder path is shortened, the card keeps its width
`P3` · `config`

1. Make a folder whose full path is about 200 characters under `<work>`; pin it (arrow → **Default folder** →
   **Choose folder…**).
2. Open the card and the arrow menu.

**Expect:**
- The launch line shows the path shortened with "…"; the card stays 380 wide.
- The menu lists the folder cut in the middle with "…" (its tooltip is the whole path) and stays inside the card;
  starting an agent there works.

## Agents files and processes

### ROB-12 · A broken transcript line does not break the lists
`P3` · `system`

**Needs:** finished sessions; a test machine.

1. `echo '{"broken' >> ~/.claude/projects/<folder>/<sessionId>.jsonl` for one finished Claude session.
2. Open the card; open **History**.

**Expect:**
- **Recent** and the history still list the session with its title; no "Couldn't read the sessions" error.

### ROB-13 · Compressed Codex rollouts are skipped
`P3` · `system`

1. Rename one finished Codex rollout in `~/.codex/sessions/YYYY/MM/DD/` from `….jsonl` to `….jsonl.zst`.
2. Open the card and **History**; rename it back.

**Expect:**
- The session leaves **Recent** and the history without an error; after renaming back it returns.

### ROB-14 · The app killed while agents run
`P2` · `agent`

**Needs:** live sessions.

1. `pkill -9 -f 'Agents Tray.app/Contents/MacOS/agents-tray'`
2. Check the agents' Terminal windows. `open "<bundle>"`. Open the card.

**Expect:**
- The three agents keep running.
- After the restart, **Active sessions** lists all three with their states and subscriptions within 15 s.
- One menu-bar icon only.

### ROB-16 · An agent removed while the app runs
`P2` · `system`

**Needs:** three agents; a test machine.

1. Rename every `codex` executable that **Settings → Agents › Installations** lists (e.g. `codex` → `codex.off`).
2. Select the Codex tile; click **New agent**.
3. Rename them back.

**Expect:**
- On macOS the app does not check first (an app gets a minimal PATH): a Terminal window opens and prints
  `Codex (codex) was not found in its install folder or on PATH.` and `Press Enter to close this window.`
- The tile stays (Codex's data folder still exists). After step 3 **New agent** works again.

### ROB-17 · Offline
`P3` · `agent`

1. Turn Wi-Fi off / unplug the network.
2. Open the card; start a Claude session from the tray and quit it; open **History**; open **Settings → Installations**.
3. Reconnect.

**Expect:**
- The card, the history and launches work.
- Installations lists the installs and shows "Could not load the versions: …" (or the cached list with its "checked" time).

## Language

### ROB-18 · The Russian interface
`P2` · `config`

1. Menu-bar icon → right click → **Language** → **Русский**.
2. Look at the menu, the card (all sections), its menus (with a submenu's header row), the history panel and every
   page of the settings window.
3. Switch back: **Язык** → **English**.

**Expect:**
- Every text switches at once, without a restart: the menu reads **Новый агент**, **Настройки…**, **Язык**, **Выход**;
  the card **Подписки**, **Активные сессии** / **Нет активных сессий**, **Недавние**, **История**.
- No English text is left (product names and flag names stay); no text is cut off or overlaps.
- `general_settings.language` is `ru`, then `en` (`sqlite3 "$D/agents-tray.db" "select language from general_settings"`).

### ROB-19 · Russian plurals and durations
`P3` · `agent` `config`

**Needs:** Russian interface.

1. Run 1, then 2, then 5 idle Claude sessions from the tray (no prompts). Each time read the card's title strip and a
   tile's reset times.

**Expect:**
- Title strip: `1 ждёт`, `2 ждут`, `5 ждут`; with one working session `1 работает`.
- Reset times read like `сброс через 2 ч 14 мин` (units `д`, `ч`, `мин`).

## Appearance and displays

### ROB-20 · Light and dark appearance switch live
`P2` · `system`

1. System Settings → Appearance → Light; then Dark. Each time open the card, the settings and the history.

**Expect:**
- The card, its panels and the settings window repaint without a restart; text stays readable.
- The menu-bar icon (a template image) follows the menu bar's colour; the badge (filled disc / ring) stays visible.

### ROB-21 · The accent colour follows the system
`P3` · `system`

1. System Settings → Appearance → Accent colour → a clearly different colour. Open the card and the settings.

**Expect:**
- The default tile's dot, the selected tile's bar, the rings below 80 % and the selected tab use the new accent.

### ROB-23 · Display scaling
`P2` · `system`

1. System Settings → Displays: try "Larger text" and "More space" (and a non-Retina external display if available).
2. Each time look at the menu-bar icon with and without a badge, open the card, the settings and the history.

**Expect:**
- The icon is sharp; the card keeps its layout (no clipped text).

### ROB-24 · A small screen
`P3` · `system`

1. Displays → the largest-text setting (the smallest logical resolution). Open the card with live and finished
   sessions; open the settings and the history panel.

**Expect:**
- The card fits the screen height and scrolls inside; the history panel takes the screen's height when 560 does not fit.

### ROB-25 · Two displays
`P3` · `system`

**Needs:** two displays, "Displays have separate Spaces" on.

1. Click the status item in the second display's menu bar.

**Expect:**
- The card opens under the icon that was clicked, on that display.

## Long runs

### ROB-26 · Idle cost
`P3` · `safe`

1. With live sessions and the card closed, watch `agents-tray` in Activity Monitor for 2 minutes; open the card for
   1 minute; leave it 30 minutes and compare memory.

**Expect:**
- CPU near 0 % with the card closed (a short peak every 10 s is fine), low with it open; memory does not grow steadily.

### ROB-27 · A long history
`P3` · `safe`

**Needs:** several hundred finished sessions per agent.

1. Open **History**; time until the first page shows; type, switch tabs, turn pages.

**Expect:**
- The list shows within about 5 s; typing, tabs and pages respond at once.

### ROB-28 · Sleep and wake
`P3` · `safe`

1. Note a tile's reset times. Sleep the Mac for 10 minutes; wake it. Open the card.

**Expect:**
- The icon and the card update within 10 s; the reset times count down from the real time.
