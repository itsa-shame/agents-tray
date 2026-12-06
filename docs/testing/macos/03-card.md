# The card

The panel a click on the menu-bar icon opens: opening and closing, the title strip, the launch line with **New agent**
and its folder menu, the default folder, the sections and the footer, size and theme. The tiles, their details and
menus are [04-subscriptions.md](04-subscriptions.md); the session rows, Recent and the history are
[05-sessions.md](05-sessions.md); the settings window is [06-settings.md](06-settings.md).

How the default folder is chosen: the pinned folder (`general_settings.pinned_folder`), else the folder the last new
agent started in (`general_settings.last_folder`), else `<home>`. On macOS the card is a panel under the menu-bar icon: no window
buttons, it cannot be moved, closed or minimised, and it hides when the app loses the focus, on Esc and on a second
click on the icon. Its menus (the arrow next to **New agent**, "+", the view button, a tile's right click or
Control-click, the configuration button in a tile's details) are drawn by the app inside the card, the same on every
OS (CARD-34); a submenu is written **Default folder ▸**. The menu-bar icon's own menu stays a native NSMenu
([02-tray.md](02-tray.md)). Cases that start an agent need the README's **Terminal control** (the first start raises
macOS's consent "“Agents Tray” wants access to control “Terminal”").

### CARD-01 · The card opens under the menu-bar icon
`P1` · `safe`

1. Click the menu-bar icon.
2. Move the icon close to the right screen edge (Command-drag it in the menu bar) and click it again.

**Expect:**
- The card opens just below the icon, centred under it, 380 wide (about 293 AppKit points: Catalyst scales the app to
  77 %), and takes the focus (typing reaches it).
- No title bar, no window buttons (traffic lights) and no empty band: the title strip (mark and **Agents**) is the
  card's top edge.
- `app-*.log` has `card: NSWindow found after … ms (…)` once after the start and `card: shown at <x>,<y> (AppKit, top
  left) <w>×<h>, visible True, …` on each opening.
- Step 2: the card stays fully on screen (at least 8 pt from the edge), still below the menu bar.

### CARD-02 · A click elsewhere closes the card
`P1` · `safe`

1. Open the card; click an empty part of the desktop. Open it again; click another app's window (or switch to it
   with Command-Tab).

**Expect:**
- Each time the card hides at once (the app hides when it loses the focus), and the focus goes back to the app that
  had it; the next click on the icon opens the card again.
- A click on the desktop may also trigger macOS's "click wallpaper to reveal desktop"; a second click on the
  wallpaper brings the windows back. The card still opens under the icon afterwards (CARD-36).

### CARD-36 · After "click wallpaper to reveal desktop" the card opens under the icon again
`P1` · `safe`

**Needs:** macOS 14 or later with System Settings → Desktop & Dock → **Click wallpaper to reveal desktop** set to
**Always** (the default); a few app windows open, so the sweep shows.

1. Click the menu-bar icon; note where the card opens (CARD-01).
2. Click an empty part of the wallpaper: the card hides and macOS sweeps the other windows to the screen's edges.
3. While the windows are swept aside, click the menu-bar icon again.
4. With the card open, read its frame as the window server has it:

   ```bash
   pid=$(pgrep -x agents-tray)
   osascript -l JavaScript -e "ObjC.import('CoreGraphics'); ObjC.deepUnwrap(ObjC.castRefToObject(\$.CGWindowListCopyWindowInfo(1, 0))).filter(w => w.kCGWindowOwnerPID == $pid && w.kCGWindowLayer == 3).map(w => JSON.stringify(w.kCGWindowBounds)).join('\n')"
   ```

   (`1` is `kCGWindowListOptionOnScreenOnly`, `0` `kCGNullWindowID`; layer 3 is the card's floating level.)
5. Click the wallpaper again so the windows come back; open the card once more.

**Expect:**
- Step 3: the card opens just below the icon, centred under it, where step 1 put it: not above the menu bar, not past
  the screen's edge, not swept aside with the other windows.
- Step 4 prints one frame (`X`, `Y`, `Width`, `Height` in points, the origin at the top left of the main display)
  whose `Y` is just under the menu bar (the menu bar's height: about 24, or about 37 on a display with a notch) and
  whose `X` lies under the icon. System Events (`position of window 1`) reports the app's own idea of the frame and is
  not enough: a card the sweep moved still reads as placed there.
- `app-*.log` has a `card: shown at …` line for each opening, all at the same place.
- Step 5: the card again opens under the icon.

### CARD-03 · Esc closes the card, an open form first
`P2` · `safe`

1. Open the card; press Esc.
2. Open the card; menu-bar icon's menu → **Add subscription…** (the Claude form opens in the card); press Esc; press
   Esc again.

**Expect:**
- Step 1: the card hides, also right after it opened.
- Step 2: the first Esc closes the form and shows the card's main view; the second hides the card.
- (The settings open in a window of their own; Esc there is SET-07.)

### CARD-04 · "New agent" starts the selected tile's agent
`P1` · `agent` `config`

**Needs:** the **three agents** fixture; nothing pinned.

1. Open the card; click the Codex tile.
2. Click **New agent**. On the first start macOS asks: "“Agents Tray” wants access to control “Terminal”". The person
   answers it (an agent running the plan does not); unanswered it times out after about 2 minutes, no Terminal window
   opens and `app-*.log` shows only `started osascript with … arguments, watching its end` until then (then `osascript
   ended with …`).
3. Open the card; click the Claude tile; click **New agent**.

**Expect:**
- Step 2: Terminal.app comes forward with a new window that runs `cd '<folder>' && exec '<cli>' 'run' '--agent' 'codex' …`
  and then `codex`, in the default folder; `general_settings.last_folder` is that folder.
- Step 3: another Terminal window runs Claude Code on the selected Claude subscription.
- The card hides when Terminal takes the focus.

### CARD-05 · The card stays open under its menu and the folder picker
`P3` · `safe`

1. Open the card; click the arrow next to **New agent**; move the pointer over the menu without choosing.
2. Choose **Choose folder…**; leave the folder picker open; cancel it.

**Expect:**
- The card stays open while its menu (drawn inside the card) and the picker are up; after Cancel it is still open and
  nothing started. (A click on another app still hides the card with its menu: CARD-34.)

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
4. Right-click (or Control-click) a tile on its name (the lowest part of the tile area); click **Background ▸**.
5. With that list open, click a tile beside the menu.
6. Click the arrow, then **Choose folder…**; cancel the folder picker.
7. Open the view menu; with it open, click another app's window. Click the menu-bar icon.

**Expect:**
- Step 1: the menu opens at the pointer, inside the card, drawn in the app's theme like a WinUI menu: rows 32 px high,
  hover fill, a check mark column where an entry is checked, the default (pinned) folder in strong text, separators as
  hairlines, disabled entries greyed out; no title and no Cancel, and never a row of buttons wider than the card. A
  row's tooltip is its full text; the long folder is cut in the middle with "…", its own name readable at the end.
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
- Step 6: the menu closes first, then the folder picker opens (it never sits under the menu); after Cancel nothing
  started.
- Step 7: the card hides together with its open menu; opened again, it shows no menu.

### CARD-06 · The title strip shows the sessions
`P2` · `agent`

1. Open the card with no session running.
2. Start the **live sessions** fixture; send one session a one-word prompt and open the card at once (the reply takes
   1–2 s); look while it works, then after.

**Expect:**
- The strip shows the robot mark and **Agents** on the left; step 1 shows nothing on the right.
- Step 2 shows `1 working · 2 idle` while one works, `3 idle` when none does.

### CARD-08 · The card stays out of the Dock and the app switcher
`P3` · `safe`

1. Open the card; press Command-Tab; look at the Dock.
2. Open the card over another app's window.

**Expect:**
- Agents Tray appears neither in the Dock nor in Command-Tab.
- The card floats above the other app's window while it is open.

### CARD-09 · The launch line names the subscription, its configuration and the folder
`P2` · `config`

**Needs:** the **three agents** fixture; Claude without an agent default configuration (Settings → Agents →
Configurations, **No configuration** marked) and no configuration of its own on the main tile. Put the tile's
configuration back to `Agent default (none)` afterwards.

1. Open the card; click Claude's main tile.
2. Rest the pointer on the launch line, then on **New agent**, then on the arrow.
3. In the tile's right-click (or Control-click) menu choose **Configuration ▸ Plan**.
4. Click the Codex tile.

**Expect:**
- Step 1: `Claude · Main`, the default folder under it (shortened in the middle when long).
- Step 2: tips: the folder; `Claude · Main · <folder>`; `New agent in`.
- Step 3: `Claude · Main · Plan`. Step 4: `Codex · Main` (plus its configuration, if any).

### CARD-10 · The default folder on the first run is the home folder
`P2` · `config`

**Needs:** the **clean data** fixture.

1. Open the card.

**Expect:**
- The launch line's folder is `/Users/<user>`, without a pin.

### CARD-11 · Starting in a folder makes it the next default
`P2` · `agent` `config`

**Needs:** nothing pinned; `<work>/site-a` listed in the arrow menu as a recent folder (the **prompt history**
fixture, or a finished session there) while the last folder is another one (`<work>/site-b`). Starting an agent in
`site-a` to get it listed would make it the last folder already, and step 1 would show no change.

1. Open the card; click the arrow; choose `<work>/site-a`.
2. Open the card again.

**Expect:**
- Step 1 starts the selected tile's agent in `<work>/site-a`; `general_settings.last_folder` is `<work>/site-a`; `pinned_folder` is NULL.
- Step 2: the launch line shows `<work>/site-a` without a pin.

### CARD-12 · A pinned folder wins over the last one
`P2` · `agent` `config`

**Needs:** CARD-11 done.

1. Arrow → **Default folder ▸** → `<work>/site-b` (start an agent there once first if it is not listed).
2. Arrow → `<work>/site-a`.
3. Open the card again.

**Expect:**
- After step 1 `general_settings.pinned_folder` is `<work>/site-b`
  (`sqlite3 "<data>/agents-tray.db" "select pinned_folder, last_folder from general_settings"`); the launch line shows
  it with a pin.
- After step 2 `last_folder` is `<work>/site-a`, yet the launch line keeps the pinned `<work>/site-b` and **New agent**
  starts there.

### CARD-13 · "Last used" unpins the folder
`P2` · `config`

**Needs:** CARD-12 done.

1. Click the arrow → **Default folder ▸**.
2. Click **Last used**.

**Expect:**
- In step 1 `<work>/site-b` is checked and **Last used** is not.
- After step 2 `general_settings.pinned_folder` is NULL (empty in the query output); the launch line shows the last folder without a pin.

### CARD-14 · Resumes and sign-ins do not move the last folder
`P3` · `agent` `config`

**Needs:** nothing pinned; `last_folder` = `<work>/site-a`; a finished session from `<work>/site-b` in Recent.

1. Click **Resume** on the `<work>/site-b` session; end it.
2. On an account where Codex is not signed in: "+" → `Codex` (runs `codex login`); cancel it.

**Expect:**
- `last_folder` is still `<work>/site-a`; the launch line still shows it.

### CARD-15 · A last folder that is gone is forgotten
`P3` · `config`

**Needs:** nothing pinned; `last_folder` = `<work>/gone` (set it with the app quit:
`sqlite3 "<data>/agents-tray.db" "update general_settings set last_folder = '<work>/gone'"`; the row exists once a
setting has changed).

1. Quit the app; `rm -r <work>/gone`; start the app; open the card.

**Expect:**
- The launch line shows `/Users/<user>`; **New agent** starts there.

### CARD-16 · A pinned folder that is gone is reported
`P3` · `config`

**Needs:** `<work>/gone-pinned` pinned.

1. Quit the app; delete the folder; start the app; open the card; click **New agent**.

**Expect:**
- The launch line still shows `<work>/gone-pinned` with the pin.
- An alert **Couldn't start the agent** names the folder; no Terminal window opens; `pinned_folder` stays.

### CARD-17 · The arrow menu lists the folders and the configuration
`P2` · `safe`

**Needs:** `<work>/site-b` pinned, `<work>/site-a` the last folder, the **prompt history** fixture (it lists
`<work>/folder with spaces` too; Claude keeps no finished session without a prompt); the Claude tile without a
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

1. Open the card; arrow → **Choose folder…**; pick `<work>/site-b`.
2. Repeat; cancel the picker.

**Expect:**
- The picker opens in the default folder; step 1 starts the selected tile's agent in `<work>/site-b` and makes it the
  last folder.
- Step 2 starts nothing and changes nothing.

### CARD-19 · "Default folder ▸ Choose folder…" pins a picked folder
`P3` · `config`

1. Arrow → **Default folder ▸** → **Choose folder…**; pick `<work>/folder with spaces`.

**Expect:**
- No agent starts; `pinned_folder` is that folder; the launch line shows it with the pin.

### CARD-20 · Folders with spaces and non-ASCII names
`P2` · `agent`

1. Start an agent with **Choose folder…** in `<work>/folder with spaces`; then in `<work>/проект`.

**Expect:**
- Both Terminal windows open in the right folder and the agent starts there: the agent's own screen names it
  (Claude's folder-trust question or its workspace line, Codex's header), or `lsof -a -d cwd -p <pid>`, or for agy the
  status record's `cwd` in `<data>/antigravity/`; the launch line and the arrow menu show both names correctly.

### CARD-23 · An agent that cannot be found
`P3` · `system`

**Needs:** a test Mac with Codex installed through npm (or Homebrew) and `<home>/.codex` present.

1. Move Codex's executable away so it is not on PATH or in its install folder; click the Codex tile → **New agent**.
2. Put it back. Move Claude Code's executable away; click the Claude tile → **New agent**. Put it back.

**Expect:**
- Step 1: the app does not check the PATH itself on macOS (an app gets a minimal PATH): a Terminal window opens and
  prints `Codex (codex) was not found in its install folder or on PATH.` and `Press Enter to close this window.`. The
  Codex tile stays (its data folder exists).
- Step 2: the same with `Claude (claude) was not found …`.

### CARD-24 · A missing helper is reported
`P3` · `system`

1. With the app running: `mv "<cli>" "<cli>.off"`; click **New agent**; `mv "<cli>.off" "<cli>"` (a restart would copy
   the helper back from the bundle: INS-38).

**Expect:**
- An alert **Couldn't start the agent** names `<cli>`; `backend-*.log` has `launch: missing <cli>`.

### CARD-25 · With every tile hidden, "New agent" starts nothing
`P3` · `config`

1. Hide every tile (each tile's right-click menu → **Hide tile**).
2. Click **New agent**; click the arrow.
3. View menu → **Show hidden tiles (n)**.

**Expect:**
- Step 1: the subscriptions section says `Every tile is hidden. Bring them back with the button under “+”.`
- Step 2: nothing starts and no menu opens.
- Step 3 brings the tiles back.

### CARD-26 · The sections and their headers
`P2` · `safe`

**Needs:** the **live sessions** and **finished sessions** fixtures.

1. Open the card.
2. Repeat with the **clean data** fixture and no session running. The fixture keeps the agents' own sessions: for the
   Recent bullet, also move `<home>/.claude/projects` and `<home>/.codex/sessions` aside (put them back afterwards),
   or record that bullet as not applicable.

**Expect:**
- From the top (the card opens downward from the menu bar, CARD-38): the footer with the gear; a
  divider; **Recent** with **History**; the finished sessions; a divider; **Active sessions** with their number; the
  rows; a divider; **Subscriptions** with the view button and "+"; the tiles; a divider; the launch line
  (subscription, folder, **New agent**, the arrow); the title strip at the very bottom.
- Texts start on one left line, header buttons end on one right line.
- Step 2: no number and `No active sessions`; no **Recent** section (and no **History**) while no agent has a
  finished session.

### CARD-35 · A card without any coding agent points to Installations
`P2` · `system`

**Needs:** no `claude`, `codex` or `agy` executable anywhere the app looks: a scratch macOS user or a VM where none is
installed, or on a test Mac every executable **Settings → Agents › Installations** lists moved away (note them; their
data folders may stay). Restart the app after moving them.

1. Open the card.
2. Click **Open Installations**.
3. Switch the language to **Русский** (menu-bar icon's menu → **Language**); open the card and the page again; switch
   back.
4. Install one agent (VER-38) or move the executables back. Reopen the card now and then for up to a minute.

**Expect:**
- Step 1: at the bottom of the card, in place of the launch line and the **Subscriptions** section, the title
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

### CARD-38 · From the menu bar the card opens downward
`P2` · `safe`

**Needs:** the **live sessions** and **finished sessions** fixtures.

1. Open the card from the menu-bar icon.
2. Open the card with `agents-tray --show` from Terminal.

**Expect:**
- Step 1: the card is mirrored against a card under a bottom taskbar: the gear first, at the top, next to the menu bar,
  with no empty band above it; then **Recent**, **Active sessions**, **Subscriptions**; the launch line with **New
  agent** and the arrow; the title strip last, at the very bottom: "Agents" on the left, the session summary and the
  mark at its right end, a little room under it. Each section keeps its header above its rows, and the dividers sit
  between the sections.
- The card is as tall as with the usual order (nothing cut off, no gap), and its tiles, menus, tips and buttons work.
- Step 2: the same order (the menu bar is always at the top).

### CARD-27 · The gear opens the settings
`P2` · `safe`

1. Open the card; rest the pointer on the gear; click it.

**Expect:**
- The gear's tip is `Settings`.
- The settings open in their own window, centred on the screen (SET-54); the card hides as the window takes the
  focus.

### CARD-28 · The card's height follows its content
`P2` · `safe`

1. Open the card with no session; then with up to eight sessions; then on a small display (or System Settings →
   Displays → Larger Text).

**Expect:**
- The card grows with the rows and never gets taller than the visible screen minus a margin; taller content scrolls in
  the middle and the footer with the gear stays visible; no empty strip at the top.

### CARD-29 · Light and dark follow the system
`P2` · `system`

1. System Settings → Appearance: Light, then Dark, with the card open (reopen it if it hid; the README's recipe from a
   shell keeps the card open).

**Expect:**
- The card switches between light and dark without a restart; text stays readable in both.

### CARD-30 · The accent follows the system
`P3` · `system`

1. System Settings → Appearance → Accent colour: green.
2. Quit and start the app; open the card.

**Expect:**
- After step 2, **New agent**, the arrow, the selected tile's bar and the rings take a shade of green. (The app reads
  the accent at start and on a light/dark switch only, so step 1 alone may change nothing yet.)

### CARD-33 · The card cannot be closed, minimised or moved
`P2` · `safe`

1. Open the card; press Cmd+W (with Agents Tray the front app).
2. Press Cmd+M.
3. Try to drag the title strip; double-click it.

**Expect:**
- Steps 1 and 2 do nothing: the card stays open and the same `agents-tray` process runs (Cmd+W would otherwise close
  the card's scene for good).
- Step 3 neither moves the card nor changes its size.
- The next click on the icon still opens and hides the card as before.
