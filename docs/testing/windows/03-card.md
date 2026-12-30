# The card

The flyout a click on the tray icon opens: opening and closing, the title strip, the launch line with **New agent** and
its folder menu, the default folder, the sections and the footer, size and theme. The tiles, their details and menus
are [04-subscriptions.md](04-subscriptions.md); the session rows, Recent and the history are
[05-sessions.md](05-sessions.md); the settings window is [06-settings.md](06-settings.md).

How the default folder is chosen: the pinned folder (`general_settings.pinned_folder`), else the folder the last new
agent started in (`general_settings.last_folder`), else `<home>`. Read them with
`sqlite3 "$env:LOCALAPPDATA\AgentsToolkit\settings.db" "select pinned_folder, last_folder from general_settings"`
(`winget install SQLite.SQLite` once). The card's menus (the arrow next to **New agent**, "+", the view
button, a tile's right click, the configuration button in a tile's details) are drawn by the app inside the card, the
same on every OS (CARD-34); a submenu is written **Default folder ▸**. The tray icon's own menu stays a native Win32
menu ([02-tray.md](02-tray.md)).

### CARD-01 · The card opens next to the tray
`P1` · `safe`

1. Click the tray icon with the taskbar at the bottom.
2. Move the taskbar to the top (Windows 10), or on Windows 11, which cannot move it and shows the tray only on the main
   display, make a second monitor the main one (Settings → System → Display); click the icon again. With one display
   on Windows 11, record step 2 as not runnable.

**Expect:**
- The card opens in the corner of the work area next to the tray (bottom right for a bottom taskbar), with a small
  gap to the screen edge and the taskbar, never over the taskbar; on several monitors, on the tray's monitor.
- It is 380 wide, has rounded corners and no title bar, and takes the focus.
- Step 2: it opens in the corner nearest the moved tray (top right for a top taskbar, bottom left for a left one), on
  the monitor that holds the tray.

### CARD-02 · A click elsewhere closes the card
`P1` · `safe`

1. Open the card; click the desktop or another window.

**Expect:**
- The card hides at once; the next click on the tray icon opens it again.

### CARD-03 · Esc closes the card
`P2` · `safe`

1. Open the card; press Esc.
2. Open the card; "+" → **Claude…** (the Add subscription window opens); press Esc there.

**Expect:**
- Step 1: the card hides.
- Step 2: the card hides when the window opens; Esc closes the window (nothing is saved), and the card stays hidden.

### CARD-04 · "New agent" starts the selected tile's agent
`P1` · `agent` `config`

**Needs:** the **three agents** fixture; nothing pinned.

1. Open the card; click the Codex tile.
2. Click **New agent**.
3. Open the card; click the Claude tile; click **New agent**.

**Expect:**
- Step 2: a new Windows Terminal window (the default **New window** target) opens in the default folder and runs
  `agents-toolkit-cli run --agent codex …`, which starts `codex`; `general_settings.last_folder` is that folder.
- Step 3: another window runs Claude Code on the selected Claude subscription.
- The card hides when the terminal takes the focus.

### CARD-05 · The card stays open under its menu and the folder dialog
`P3` · `safe`

1. Open the card; click the arrow next to **New agent**; move the pointer over the menu without choosing.
2. Choose **Choose folder…**; leave the folder dialog open for a few seconds; cancel it.

**Expect:**
- The card stays open while its menu (drawn inside the card) and the folder dialog are up; after Cancel it is still
  open and nothing started. (A click on another app still hides the card with its menu: CARD-34.)

### CARD-34 · The card's menus are the app's own
`P2` · `safe`

**Needs:** the **three agents** and **prompt history** fixtures; a folder pinned (so **Default folder ▸** has a
checked entry); for the last bullet of step 1, a folder path longer than the card is wide in the folder menu
(ROB-11's long folder, pinned or recent).

1. Open the card; click the arrow next to **New agent**. Look at the menu; rest the pointer on a row, then on the long
   folder.
2. Click **Default folder ▸**; click the header row `‹ Default folder`. Click **Default folder ▸** again; press Esc;
   press Esc once more.
3. Click "+" at the right end of the **Subscriptions** header.
4. Right-click a tile on its name (the lowest part of the tile area); click **Background ▸**.
5. With that list open, click a tile beside the menu.
6. Click the arrow, then **Choose folder…**; cancel the folder dialog.
7. Open the view menu; with it open, click another app's window. Click the tray icon.

**Expect:**
- Step 1: the menu opens at the pointer, inside the card, drawn in the app's theme like a WinUI menu: rows 32 px high,
  hover fill, a check mark column where an entry is checked, the default (pinned) folder in strong text, separators as
  hairlines, disabled entries greyed out; no title and no Cancel. A row's tooltip is its full text; the long folder is
  cut in the middle with "…", its own name readable at the end.
- Step 2: **Default folder ▸** ends in a chevron ›; clicking it replaces the list with its entries under the header row
  `‹ Default folder` in strong text; the header row, and the first Esc, go back to the first list; the second Esc
  closes the menu and the card stays open.
- Step 3: the menu would run past the card's right edge at the pointer, so it opens to the pointer's left, at least
  8 px inside the card.
- Step 4: where the colours fit below the pointer they open there; where they do not, the list opens above the
  pointer, or, fitting neither way, is moved up just enough to fit and scrolls when it is taller than the card. It
  never comes closer than 8 px to the card's edges.
- Step 5: the click closes the menu without choosing anything; the tile under it is not selected and the background
  is unchanged.
- Step 6: the menu closes first, then the folder dialog opens (it never sits under the menu); after Cancel nothing
  started.
- Step 7: the card hides together with its open menu; opened again, it shows no menu.

### CARD-06 · The title strip shows the sessions
`P2` · `agent`

1. Open the card with no session running.
2. Start the **live sessions** fixture; send one session a one-word prompt and open the card at once (the reply takes
   1–2 s); look while it works, then after.

**Expect:**
- The strip shows the robot mark and **Agents** on the left; step 1 shows nothing on the right.
- Step 2 shows `1 working · 2 idle` on the right while one session works, `3 idle` when none does (sessions waiting for
  approval count as idle here).

### CARD-07 · The title strip drags the card and never maximizes it
`P3` · `safe`

1. Click on the title strip: nothing happens.
2. Drag the title strip a little.
3. Double-click the title strip and the card's top edge.

**Expect:**
- Step 2 moves the card; it stays open.
- Step 3 never maximizes the card or changes its size.

### CARD-08 · The card stays out of the window switcher
`P3` · `safe`

1. Open the card; press Alt+Tab; look at the taskbar.
2. Move a terminal window over the corner where the card opens; open the card.

**Expect:**
- The card appears neither in Alt+Tab nor on the taskbar.
- The card is drawn above other windows while it is open.

### CARD-09 · The launch line names the subscription, its configuration and the folder
`P2` · `config`

**Needs:** the **three agents** fixture; Claude's main subscription without a launch configuration of its own and no
agent default (Settings → Agents → Configurations, **No configuration** checked for the agent); a default folder
whose path is longer than the line (for example a pinned `<work>\site-a`). Put the tile's configuration back to
`Agent default (none)` afterwards.

1. Open the card; click the Claude main tile.
2. Rest the pointer on the launch line, then on **New agent**, then on the arrow.
3. In the tile's right-click menu choose **Configuration ▸ Plan**.
4. Click the Codex tile.

**Expect:**
- Step 1: the line reads `Claude · Main` with the default folder under it, shortened in the middle when long, so the
  folder's own name stays readable at the end (`C:\Users\…\site-a`).
- Step 2: the launch line's tip is the folder; **New agent**'s tip is `Claude · Main · <folder>`; the arrow's tip is
  `New agent in`.
- Step 3: the line reads `Claude · Main · Plan`.
- Step 4: the line reads `Codex · Main` (plus its configuration, if any).

### CARD-10 · The default folder on the first run is the home folder
`P2` · `config`

**Needs:** the **clean data** fixture.

1. Open the card.

**Expect:**
- The launch line's folder is `<home>`, without a pin.

### CARD-11 · Starting in a folder makes it the next default
`P2` · `agent` `config`

**Needs:** nothing pinned; `<work>\site-a` listed in the arrow menu as a recent folder (the **prompt history**
fixture, or a finished session there) while the last folder is another one (`<work>\site-b`). Starting an agent in
`site-a` to get it listed would make it the last folder already, and step 1 would show no change.

1. Open the card; click the arrow; click `<work>\site-a`.
2. Open the card again.

**Expect:**
- Step 1 starts the selected tile's agent in `<work>\site-a`.
- `general_settings.last_folder` is `<work>\site-a`; `pinned_folder` is NULL (not pinned).
- Step 2: the launch line shows `<work>\site-a` without a pin; **New agent** starts there.

### CARD-12 · A pinned folder wins over the last one
`P2` · `agent` `config`

**Needs:** CARD-11 done.

1. Click the arrow → **Default folder ▸** → `<work>\site-b` (start an agent there once first if it is not listed).
2. Click the arrow → `<work>\site-a` (starts an agent there).
3. Open the card again.

**Expect:**
- After step 1 `general_settings.pinned_folder` is `<work>\site-b` and the launch line shows `<work>\site-b` with a
  pin before it.
- After step 2 `last_folder` is `<work>\site-a`, yet the launch line still shows the pinned `<work>\site-b`, and
  **New agent** starts there.

### CARD-13 · "Last used" unpins the folder
`P2` · `config`

**Needs:** CARD-12 done.

1. Click the arrow → **Default folder ▸**.
2. Click **Last used**.

**Expect:**
- In step 1 `<work>\site-b` is checked and **Last used** is not.
- After step 2 `general_settings.pinned_folder` is NULL; the launch line shows the last folder without a pin;
  `app-*.log` has `config: default folder = last used`.

### CARD-14 · Resumes and sign-ins do not move the last folder
`P3` · `agent` `config`

**Needs:** nothing pinned; `general_settings.last_folder` = `<work>\site-a`; a finished session from `<work>\site-b` in Recent.

1. Click **Resume** on the `<work>\site-b` session; end it.
2. With Codex not signed in on a test account, "+" → **Codex** (runs `codex login`); cancel it.

**Expect:**
- `last_folder` is still `<work>\site-a` after both steps; the launch line still shows it.

### CARD-15 · A last folder that is gone is forgotten
`P3` · `config`

**Needs:** nothing pinned; `general_settings.last_folder` = `<work>\gone` (start an agent in a new folder `<work>\gone`, end it).

1. Quit the app; delete `<work>\gone`; start the app; open the card.

**Expect:**
- The launch line shows `<home>`; **New agent** starts there.

### CARD-16 · A pinned folder that is gone is reported
`P3` · `config`

**Needs:** `<work>\gone-pinned` pinned as the default folder.

1. Quit the app; delete `<work>\gone-pinned`; start the app; open the card.
2. Click **New agent**.

**Expect:**
- Step 1: the launch line still shows `<work>\gone-pinned` with the pin.
- Step 2: a dialog **Couldn't start the agent** names the folder; no terminal opens; `pinned_folder` stays.

### CARD-17 · The arrow menu lists the folders and the configuration
`P2` · `safe`

**Needs:** `<work>\site-b` pinned, `<work>\site-a` the last folder, the **prompt history** fixture (it lists
`<work>\folder with spaces` too; Claude keeps no finished session without a prompt); the Claude tile without a
configuration of its own.

1. Open the card; click the Claude tile; click the arrow next to **New agent**.
2. Click **Default folder ▸**. Click its header row `‹ Default folder` to go back. Click **Configuration ▸**.

**Expect:**
- The card's menu at the pointer (CARD-34), no title and no Cancel: the default (pinned) folder first in strong text,
  the last folder, then recent folders (from Claude's prompt history and the recent sessions of every agent: existing
  folders only, each once, 8 in all at most); a separator; **Choose folder…**; a separator; **Default folder ▸**; a
  separator; **Configuration ▸**. Both submenu rows end in a chevron ›.
- **Default folder ▸** replaces the list: the header row `‹ Default folder` in strong text, then **Last used**
  (unchecked, since a folder is pinned), a separator, the pinned folder (checked), the last and recent folders, a
  separator, **Choose folder…**. The header row brings the first list back.
- **Configuration ▸**: under the header row `‹ Configuration`, **Agent default (…)** with the default's name or
  `(none)`, **No configuration**, a separator and Claude's configurations (when it has any), a separator,
  **Edit configurations…**; the tile's choice is checked (**Agent default (none)** while it has none of its own).
- Every list stays inside the card; one taller than the card scrolls.

### CARD-18 · "Choose folder…" starts the agent in a picked folder
`P2` · `agent` `config`

1. Open the card; click the arrow → **Choose folder…**.
2. Pick `<work>\site-b` in the folder dialog.
3. Repeat step 1; cancel the dialog.

**Expect:**
- The dialog opens in the default folder.
- Step 2 starts the selected tile's agent in `<work>\site-b`; `last_folder` becomes it (unless a pin exists, the
  launch line shows it next).
- Step 3 starts nothing and changes nothing.

### CARD-19 · "Default folder ▸ Choose folder…" pins a picked folder
`P3` · `config`

1. Click the arrow → **Default folder ▸** → **Choose folder…**; pick `<work>\folder with spaces`.

**Expect:**
- No agent starts; `pinned_folder` is that folder; the launch line shows it with the pin.

### CARD-20 · Folders with spaces and non-ASCII names
`P2` · `agent`

1. Start an agent with **Choose folder…** in `<work>\folder with spaces`.
2. Start one in `<work>\проект`.

**Expect:**
- Both terminals open in the right folder and the agent starts there: the agent's own screen names it (Claude's
  folder-trust question or its workspace line, Codex's header), or the process's working folder, or for agy the
  status record's `cwd` in `<data>\antigravity\` (first-run screens show no prompt to run `pwd` in).
- The launch line and the arrow menu show both names correctly.

### CARD-21 · Folders Windows Terminal cannot take are refused
`P3` · `agent`

1. Make `<work>\a;b`; start an agent there with **Choose folder…**.

**Expect:**
- A dialog **Couldn't start the agent** says `Not a full path Windows Terminal can take: …\a;b`; no terminal opens;
  `last_folder` is unchanged.

### CARD-23 · An agent that cannot be found
`P3` · `system`

**Needs:** a test machine: Codex installed through npm, its data folder `<home>\.codex` present.

1. Rename Codex's executable (`codex.cmd` in npm's global folder) so it is not found; open the card; click the
   Codex tile → **New agent**.
2. Rename it back. Rename Claude Code's executable instead; click the Claude tile → **New agent**.
3. Rename it back.

**Expect:**
- Step 1: a dialog **Codex was not found** with `codex`; no terminal opens. The Codex tile stays (its data folder exists).
- Step 2: a terminal opens and prints `Claude (claude) was not found in its install folder or on PATH.` and
  `Press Enter to close this window.`; Enter closes it.

### CARD-24 · A missing helper is reported
`P3` · `system`

1. Rename `<cli>` to `agents-toolkit-cli.exe.off`; click **New agent**.
2. Rename it back.

**Expect:**
- A dialog **Couldn't start the agent** names the missing `<cli>` path; `backend-*.log` has `launch: missing <cli>`.

### CARD-25 · With every tile hidden, "New agent" starts nothing
`P3` · `config`

1. Hide every tile (each tile's right-click menu → **Hide tile**).
2. Click **New agent**; click the arrow.
3. View menu → **Show hidden tiles (n)**.

**Expect:**
- Step 1: the subscriptions section says `Every tile is hidden. Bring them back with the button under “+”.`
- Step 2: nothing starts and no menu opens (there is no selected tile).
- Step 3 brings the tiles back; **New agent** works again.

### CARD-26 · The sections and their headers
`P2` · `safe`

**Needs:** the **live sessions** and **finished sessions** fixtures.

1. Open the card.
2. Repeat with the **clean data** fixture and no session running. The fixture keeps the agents' own sessions: for the
   Recent bullet, also move `<home>\.claude\projects` and `<home>\.codex\sessions` aside (put them back afterwards),
   or record that bullet as not applicable.

**Expect:**
- From the top: the title strip; the launch line (subscription, folder, **New agent** and the arrow); a divider;
  **Subscriptions** with the view button and "+" on its right, then the tiles; a divider; **Active sessions** with
  the number of sessions on its right, then the rows; a divider; **Recent** with **History** on its right, then the
  finished sessions; a divider; the footer with the gear on the right.
- Every section's text starts on one left line and every header button ends on one right line.
- Step 2: **Active sessions** shows no number and the note `No active sessions`; the **Recent** section (and with it
  **History**) is absent while no agent has a finished session.

### CARD-35 · A card without any coding agent points to Installations
`P2` · `system`

**Needs:** no `claude`, `codex` or `agy` executable anywhere the app looks: a scratch Windows user or a VM where none
is installed, or on a test machine every executable **Settings → Agents › Installations** lists renamed away (note
them; their data folders may stay). Restart the app after renaming.

1. Open the card.
2. Click **Open Installations**.
3. Switch the language to **Русский** (tray menu → **Language**); open the card and the page again; switch back.
4. Install one agent (VER-38) or rename the executables back. Reopen the card now and then for up to a minute.

**Expect:**
- Step 1: under the title strip, in place of the launch line and the **Subscriptions** section, the title
  **No coding agents installed**, the line "Install Claude Code, Codex or the Antigravity CLI to start agents from
  here." and an accent button **Open Installations**. No **New agent**, no arrow, no tiles, no view button and no "+".
- **Active sessions** (with `No active sessions`) and **Recent** (while the agents' folders hold finished sessions)
  stay, and so does the footer with the gear.
- Step 2: the settings window opens on **Agents › Installations** and the card hides; every agent in the **Agent:**
  select is marked `(not installed)` (for example `Claude (not installed)`), and the page shows the **Install**
  section (VER-36).
- Step 3: the card reads **Агенты не установлены**, "Установите Claude Code, Codex или Antigravity CLI, чтобы
  запускать агентов отсюда." and **Открыть «Установки»**; the page it opens is **Установки**.
- Step 4: within a minute the block is gone and the launch line and the **Subscriptions** section are back (the tiles of the
  agents now installed, a main tile signed in or not, SUB-22).

### CARD-38 · Under a taskbar at the top the card opens downward
`P2` · `system`

**Needs:** the **live sessions** and **finished sessions** fixtures; a taskbar at the top of the screen: Windows 10
(taskbar settings → **Taskbar location on screen** → **Top**). Windows 11 cannot move its taskbar: record the case as
not runnable there, and note that the usual order (CARD-26) holds with the taskbar at the bottom.

1. With the taskbar at the top, open the card from the tray icon.
2. Move the taskbar to the left (or right); open the card. Move it back to the bottom; open the card.

**Expect:**
- Step 1: the card opens in the top-right corner (CARD-01) with its sections in reverse order: the gear first, right
  under the title strip and next to the taskbar; then **Recent**, **Active sessions**, **Subscriptions**; the launch
  line with **New agent** and the arrow last, at the bottom. Each section keeps its header above its rows, and the
  dividers sit between the sections. The title strip stays on top (it still drags the card, CARD-07).
- The card is as tall as with the usual order (nothing cut off, no gap), and its tiles, menus, tips and buttons work.
- Step 2: with a left or right taskbar, and back at the bottom, the card has the usual order (CARD-26): the tray of a
  side taskbar is at its bottom. The order changes on the next opening, without restarting the app.

### CARD-39 · New agent in: search, hide, the Folders table
`P2` · `config`

**Needs:** the **finished sessions** fixture (sessions in at least four folders on this computer).

1. Open the card, select a tile, click the arrow beside **New agent**.
2. Type part of one folder's name into **Search folders**; press Enter.
3. Open the arrow again; click the struck-through eye beside a folder that is not the first one.
4. Open the arrow again. Open Settings › Launch › **Folders**.
5. Click the **Folder** header, then again; click the **Last used** header, then again.
6. Tick the hidden folder's **Shown** box; **Apply**; open the arrow again.

**Expect:**
- Step 1: the search box has the focus; the folders follow it (the default one first, in bold, without an eye), then a
  line, **Choose folder…**, **Default folder ▸** and, for a tile, **Configuration ▸** and **Launch in ▸** (their submenus
  open beside them).
- Step 2: only folders holding the text stay; Enter starts the tile's agent in the first of them and the menu closes.
  A text no folder holds shows "No folder matches".
- Step 3: the row goes at once; the menu stays open.
- Step 4: the hidden folder is not in the menu, nor in the tray menu's **New agent in ▸** and **Default folder ▸**. The
  table lists the menu's folders and the hidden one unticked and faint; the default folder's box is ticked and faint and
  does not change; **Last used** reads like "2h ago" from the recent sessions, "—" where none is known.
- Step 5: by folder A→Z, then Z→A (▲/▼ by the header); by last use newest first, then oldest first, the folders without a
  known use after the others.
- Step 6: **Apply** becomes available with the tick; after it the folder is back in the menu. **Cancel** instead drops
  the change.

### CARD-27 · The gear opens the settings
`P2` · `safe`

1. Open the card; rest the pointer on the gear; click it.

**Expect:**
- The gear's tip is `Settings`.
- The settings open in their own window, centred on the tray's monitor; the card hides as the window takes the focus.

### CARD-28 · The card's height follows its content
`P2` · `safe`

1. Open the card with no session; note its height.
2. Start sessions one by one up to eight; reopen the card after each.
3. Open it at a low screen height (1366×768, or a 125 % scale on a 1080p screen).

**Expect:**
- The card grows with the rows and never gets taller than the work area; when the content is taller, the middle
  scrolls and the footer with the gear stays visible.
- There is never an empty strip above the title strip or a cut-off footer, also after opening it several times.

### CARD-29 · Light and dark follow the desktop
`P2` · `system`

1. Open the card; in Settings → Personalization → Colors set "app mode" to Light, then Dark, while the card is open
   (reopen it if it hid). On a Windows that is not activated, use the README's recipe (`AppsUseLightTheme`) from a
   shell that does not take the focus from the card (a scheduled task, or type it and reopen the card).

**Expect:**
- The card, its menus and the settings and history windows (their title bars too) switch between light and dark within
  a second, without a restart; text stays readable on both.

### CARD-30 · The accent follows the desktop
`P3` · `system`

1. Settings → Personalization → Colors → Accent colour → Manual; pick a green, then a red (locked on a Windows that is
   not activated: the README's recipe).

**Expect:**
- **New agent**, the arrow, the selected tile's bar, the rings and the badge take a shade of the new accent within a
  second (softened toward the card's surface, readable in both modes).

### CARD-31 · Acrylic follows the transparency setting
`P3` · `system`

1. Settings → Personalization → Colors → Transparency effects On; open the card over a colourful window (locked on a
   Windows that is not activated: the README's recipe).
2. Turn Transparency effects Off; reopen the card.

**Expect:**
- Step 1: the card's background is translucent acrylic (the window behind shows blurred).
- Step 2: the background is solid; nothing else changes.
