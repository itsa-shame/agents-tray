# Robustness

Broken and hand-edited data files, missing agents and folders, secrets and the Secret Service key, crashes, the
Russian interface, themes, displays and long-term behaviour on Linux. Feature behaviour lives in the area files; this
file checks how the app holds up around it. The status-line command's own robustness is in [09-cli.md](09-cli.md);
the tray host restarting is in [02-tray.md](02-tray.md).

`D="${XDG_DATA_HOME:-$HOME/.local/share}/AgentsTray"` in the commands below.

## Data files

### ROB-01 · A damaged settings database is moved aside and replaced
`P2` · `config`

**Needs:** the app running with some settings changed (language Русский, a pinned default folder); `sqlite3`
(`sudo apt install sqlite3`).

1. Quit the app. `printf 'this is not a database' > "$D/agents-tray.db"` (remove `$D/agents-tray.db-wal` and `-shm` first if
   they exist, after copying all of them to the backup folder).
2. Start the app. Open the card.
3. Change any setting (tray menu → **Language** → **Русский**, then **English**).

**Expect:**
- The app starts without an alert; the card is in English with the default settings, the default folder is the home
  folder and the subscriptions are the main ones.
- `$D/agents-tray.db.corrupt-<UTC yyyyMMddHHmmss>` holds the text from step 1 (with its `-wal` / `-shm` if there were
  any); a new `agents-tray.db` exists; `$D/logs/app-*.log` has the warning `settings: the database was damaged, moved
  it to agents-tray.db.corrupt-<time> and started over`.
- After step 3, `sqlite3 "$D/agents-tray.db" "select language from general_settings"` prints `en`.
- Restore: quit the app, put the backed-up database files back (remove the new ones), start the app; the old settings
  and the second subscription are back.

### ROB-02 · A bad value falls back on its own, the others stay
`P3` · `config`

**Needs:** `sqlite3`; the database has a `general_settings` row (change any setting first).

1. Quit the app. `sqlite3 "$D/agents-tray.db"` with
   `update general_settings set language = 'ru', subscription_view = 'grid', terminal = 'split', default_agent = 'gemini', terminal_app = '';`
   `insert into tile_looks (account_id, hidden, color) values ('<a subscription id>', 0, 'magenta'), ('Bad Id', 1, 'teal');`
   `insert into hotkeys (action, hotkey) values ('toggleCard', 'Ctrl+Nonsense');`
2. Start the app. Open the card; start a Claude session from it and quit it.

**Expect:**
- The interface is Russian (the good value is kept).
- The subscriptions use the view by their number; the tile has no background and no tile is hidden (the `Bad Id` row is
  skipped); the new agent opens in a new window (`terminal` falls back); the default agent is Claude; the agent opens in the terminal found
  as with an empty Terminal emulator (xdg-terminal-exec, `$TERMINAL`, then the known list).
- No alert; `$D/logs/app-*.log` has no `unhandled exception` line.
- Clean-up: quit the app, delete the added `tile_looks` and `hotkeys` rows, restore the values.

### ROB-03 · A broken `accounts.json` is kept aside at the 0.8.0 import
`P2` · `config`

**Needs:** second Claude subscription; the 0.8.0 JSON state to import, so the database must not exist yet; `sqlite3`.

1. Quit the app. Move `$D/agents-tray.db` (and `-wal`, `-shm`) to the backup folder. Write a 0.8.0-style
   `$D/accounts.json` with the text `[[[`.
2. Start the app. Open the card.

**Expect:**
- The card shows only the main subscriptions; no alert.
- `$D/accounts.json.corrupt-<UTC yyyyMMddHHmmss>` holds the broken text; the main subscriptions are stored
  (`sqlite3 "$D/agents-tray.db" "select account_id, name from accounts"`).
- Restore: quit the app, remove the new `agents-tray.db` files and the `.corrupt` file, put the backed-up database
  files back, start the app; the second subscription is back.

### ROB-04 · An unreadable settings database is never wiped
`P3` · `config`

**Needs:** second Claude subscription. The app quit.

1. `sha256sum "$D/agents-tray.db"`; `chmod 000 "$D/agents-tray.db"` (an ordinary user: root ignores it).
2. Start the app, open the card, wait 15 s. Open **Settings** → **Agents › Subscriptions**. Change a setting (for
   example the language) and click **OK**.
3. Quit the app. `chmod 600 "$D/agents-tray.db"`; `sha256sum "$D/agents-tray.db"`. Start the app again.

**Expect:**
- While the file is unreadable the app starts with the default settings and the main subscriptions and keeps changes in
  memory only; `$D/logs/backend-*.log` has the error `settings: could not read the database, changes will not be saved`.
- After step 3 the hash equals the one from step 1, and after the restart the second subscription and the old settings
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

### ROB-06 · Logs rotate at 1 MB and keep the last seven
`P3` · `config`

**Needs:** no `app-<yyyyMMdd>_001.log` of today yet (else pad today's highest-numbered file and expect the next number).

1. Quit the app. `f="$D/logs/app-$(date +%Y%m%d).log"`;
   `for i in $(seq 30000); do echo "padding line $i for the rotation check"; done >> "$f"` (about 1.2 MB); `sha256sum "$f"`.
2. Start the app; wait 10 s; `ls -l "$D"/logs/app-*.log`; `sha256sum "$f"`.
3. Quit the app. `for d in 01 02 03 04 05 06 07 08; do echo "dummy" > "$D/logs/app-202001$d.log"; done`
4. Start the app; wait 10 s; `ls "$D"/logs/app-*.log`.

**Expect:**
- Step 2: `started on Linux` is in a new `app-<yyyyMMdd>_001.log`, which starts small; the padded file has the same
  checksum as before (the app wrote nothing more into it).
- Step 4: at most 7 `app-*.log` files are left, today's among them; the oldest dummies (`app-20200101.log` first) are
  gone.

### ROB-30 · An app that does not answer: run reads the database after a second
`P3` · `agent`

**Needs:** the app running; Claude's configurations include `plan`.

1. `kill -STOP "$(pgrep -f 'agents-tray\.py' | head -1)"`
2. `"$cli" run --config plan`; `/exit`.
3. `kill -CONT "$(pgrep -f 'agents-tray\.py' | head -1)"`

**Expect:**
- Step 2: the terminal shows `settings: the tray app did not answer within 1 s; reading the database`, then Claude
  starts with `--permission-mode plan` (read from the database); the same `WRN` line is in `cli-*.log`.
- After step 3 the app works as before, and the next `run` prints no warning.

## Secrets

### ROB-07 · A Claude token never appears on a command line
`P2` · `account` `agent`

**Needs:** second Claude subscription.

1. Select the second subscription's tile; click **New agent**. Leave the session idle.
2. `pgrep -a -f 'claude|agents-tray-cli'`

**Expect:**
- No command line contains `sk-ant-`. The CLI's line has `run --cwd <folder> … --account <id>`.
- `tr '\0' '\n' < /proc/<claude pid>/environ | grep -c CLAUDE_CODE_OAUTH_TOKEN` is 1 (the token travels only in the
  environment; do not print the value).
- The session's row in **Active sessions** names the second subscription.

### ROB-08 · No token in the app's files and logs
`P2` · `safe`

**Needs:** ROB-07 done.

1. `grep -rl 'sk-ant-' "$D"`

**Expect:**
- No hit: not in `agents-tray.db` (`grep -c sk-ant- "$D/agents-tray.db"` prints 0), `config.json.imported`, `logs/`, `status/`,
  `launches/`.
- `accounts.protected_token` holds the token only as a `v1:` value (AES-GCM): `sqlite3 "$D/agents-tray.db" "select account_id, substr(protected_token, 1, 3) from accounts"` shows `v1:` for the token subscription.

### ROB-33 · The Secret Service key is gone
`P3` · `system` `account`

**Needs:** second Claude subscription; a test machine (the stored tokens become unreadable).

1. `secret-tool clear service AgentsTray account token-key`
2. Select the second Claude subscription's tile; click **New agent**.
3. Remove that subscription and add it again with its token.

**Expect:**
- Step 2: the terminal prints `There is no encryption key in the Secret Service (secret-tool); add the subscription
  again.` and `Press Enter to close this window.`; no `claude` starts.
- Step 3 creates a new key (`secret-tool search service AgentsTray` finds it) and the subscription launches again.

### ROB-34 · No `secret-tool`
`P3` · `system` `account`

**Needs:** clean data or no Claude token subscription yet; a test machine.

1. Make `secret-tool` unavailable (uninstall `libsecret-tools`, or start the app with a `PATH` that lacks it).
2. Add a Claude subscription with a valid token (card **+** → **Claude**).
3. Make `secret-tool` available again.

**Expect:**
- Step 2 fails with an error naming the Secret Service (`Could not store the encryption key in the Secret Service
  (secret-tool): …`); no subscription is added and `accounts` has no new row.
- After step 3 adding works.

## Folders and names

### ROB-10 · Folders with spaces and non-ASCII letters
`P2` · `agent` `config`

**Needs:** three agents.

1. Card → arrow next to **New agent** → **Choose folder…** → `<work>/folder with spaces`. Quit the agent after it starts.
2. Repeat with `<work>/проект` for Codex (send `hi`, then `/quit`) and for the Antigravity CLI.
3. In **Recent**, click **Resume** on each; hover a running one and click **Open folder**.

**Expect:**
- Each terminal starts in the chosen folder (the CLI gets it as `--cwd`, no shell in between); nothing is cut or garbled.
- Resume starts each session in its folder; **Open folder** opens the file manager there.

### ROB-11 · A long folder path is shortened, the card keeps its width
`P3` · `config`

1. Make a folder whose full path is about 200 characters under `<work>`; pin it (arrow → **Default folder** →
   **Choose folder…**).
2. Open the card and the arrow menu.

**Expect:**
- The launch line shows the path cut short (GTK clips it without "…", see the README); the card stays 380 wide.
- The menu lists the folder cut at its edge (its tooltip is the whole path) and stays inside the card; starting an
  agent there works.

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

1. `pkill -9 -x agents-tray`
2. Check the agents' terminals. Start the app again. Open the card.

**Expect:**
- The three agents keep running (each terminal runs the CLI directly, not as a child of the app).
- After the restart, **Active sessions** lists all three with their states and subscriptions within 15 s.
- One tray icon only.

### ROB-16 · An agent removed while the app runs
`P2` · `system`

**Needs:** three agents; a test machine.

1. Rename every `codex` executable that **Settings → Agents › Installations** lists (e.g. `codex` → `codex.off`).
2. Select the Codex tile; click **New agent**.
3. Rename them back.

**Expect:**
- Step 2 shows an alert **Codex was not found** with the text `codex`; no terminal opens.
- The tile stays (Codex's data folder still exists). After step 3 **New agent** works again.

### ROB-17 · Offline
`P3` · `agent`

1. Disconnect the network (`nmcli networking off`).
2. Open the card; start a Claude session from the tray and quit it; open **History**; open **Settings → Installations**.
3. Reconnect (`nmcli networking on`).

**Expect:**
- The card, the history and launches work.
- Installations lists the installs and shows "Could not load the versions: …" (or the cached list with its "checked" time).

## Language

### ROB-18 · The Russian interface
`P2` · `config`

1. Tray menu → **Language** → **Русский**.
2. Look at the tray menu, the card (all sections), its menus (with a submenu's header row), the history window opened
   after the switch (its title too: **Поиск сессий**) and every page of the settings window (its title too:
   **Настройки**).
3. Switch back: **Язык** → **English**.

**Expect:**
- Every text switches at once, without a restart: the tray menu reads **Новый агент**, **Настройки…**, **Язык**,
  **Выход** (the panel may redraw the menu only on its next opening); the card **Подписки**, **Активные сессии** /
  **Нет активных сессий**, **Недавние**, **История**.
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

## Theme and displays

### ROB-20 · Light and dark style switch live
`P2` · `system`

1. GNOME: Settings → Appearance → Light, then Dark (KDE: Global Theme Breeze / Breeze Dark). Each time open the card,
   the settings and the history.

**Expect:**
- The card, its menus and the settings and history windows follow the desktop's style without a restart, the windows'
  header bars too (light or dark in the page's colour); text stays readable.
- The tray mark: on GNOME (and Unity) light in both styles, since the top bar is dark in both (TRAY-06); on KDE it
  follows the style; elsewhere write down how it looks on the bar.

### ROB-23 · Display scaling
`P2` · `system`

1. GNOME: Settings → Displays → Scale 100 %, then 200 % (fractional 125 % / 150 % if offered). Return afterwards.
2. Each time look at the tray icon with and without a badge, open the card, the settings and the history.

**Expect:**
- The icon is readable (the panel scales the pixmap); the card keeps its layout (no clipped text).

### ROB-24 · A small screen
`P3` · `system`

1. Set the display to 1366 × 768 (or the smallest available). Open the card with live and finished sessions; open the
   settings and the history.

**Expect:**
- The card fits the screen height and scrolls inside.
- At 1366 × 768 the settings (800 × 560) and history (720 × 600) windows fit inside the work area, their header bars
  reachable; on a smaller screen write down how they open.

## Long runs

### ROB-26 · Idle cost
`P3` · `safe`

1. With live sessions and the card closed, watch the app in `top -p $(pgrep -f 'agents-tray\.py' | head -1)` for 2 minutes; open
   the card for 1 minute; leave it 30 minutes and compare RES memory.

**Expect:**
- CPU near 0 % with the card closed (a short peak every 10 s is fine), low with it open; memory does not grow steadily.

### ROB-27 · A long history
`P3` · `safe`

**Needs:** several hundred finished sessions per agent.

1. Open **History**; time until the first page shows; type, switch tabs, turn pages.

**Expect:**
- The list shows within about 5 s; typing, tabs and pages respond at once.

### ROB-28 · Suspend and resume
`P3` · `safe`

1. Note a tile's reset times. `systemctl suspend`; wake the machine after 10 minutes. Open the card.

**Expect:**
- The icon and the card update within 10 s; the reset times count down from the real time.

### ROB-29 · A save that fails while the app runs shows an error and keeps the old value
`P3` · `config`

**Needs:** `sqlite3`; a made-up failure: a trigger that refuses writes to the settings row.

1. Quit the app. `sqlite3 "$D/agents-tray.db" "create trigger block_upd before update on general_settings begin select raise(abort, 'blocked'); end; create trigger block_ins before insert on general_settings begin select raise(abort, 'blocked'); end;"`
2. Start the app. In **Settings** → **Language** pick **Русский**, click **OK**.
3. Quit the app. `sqlite3 "$D/agents-tray.db" "drop trigger block_upd; drop trigger block_ins;"`. Start the app.

**Expect:**
- Step 2: an error dialog `The settings database could not be read or written: SQLite Error …`; the language stays as it
  was (English) and nothing is stored.
- Step 3: the language is as before step 2; changing it works again.

