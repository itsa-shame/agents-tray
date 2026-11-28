# The card

The panel a click on the menu-bar icon opens: opening and closing, the title strip, the launch line with **New agent**
and its folder menu, the default folder, the sections and the footer, size and theme. The tiles, their details and
menus are [04-subscriptions.md](04-subscriptions.md); the session rows, Recent and the history are
[05-sessions.md](05-sessions.md); the settings (inside the card) are [06-settings.md](06-settings.md).

How the default folder is chosen: the pinned folder (`config.json` `defaultFolder`), else the folder the last new
agent started in (`lastFolder`), else `<home>`. On macOS the card is a panel under the menu-bar icon: no window
buttons, it cannot be moved, closed or minimised, and it hides when the app loses the focus, on Esc and on a second
click on the icon. Its menus are action sheets: submenus are flattened into entries like
`Default folder: ✓ Last used`, separators are left out, and an action sheet with a single choice runs it at once.
Cases that start an agent need the README's **Terminal control** (the first start raises macOS's consent "“Agents
Tray” wants access to control “Terminal”").

### CARD-01 · The card opens under the menu-bar icon
`P1` · `safe`

1. Click the menu-bar icon.
2. Move the icon close to the right screen edge (Command-drag it in the menu bar) and click it again.

**Expect:**
- The card opens just below the icon, centred under it, 380 wide (about 293 AppKit points: Catalyst scales the app to
  77 %), and takes the focus (typing reaches it).
- No title bar, no window buttons (traffic lights) and no empty band: the title strip (mark and **Agents**) is the
  card's top edge.
- `app.log` has `card: NSWindow found after … ms` once after the start and `card: shown at <x>,<y> (AppKit, top left)
  <w>×<h>, visible True, …` on each opening.
- Step 2: the card stays fully on screen (at least 8 pt from the edge), still below the menu bar.

### CARD-02 · A click elsewhere closes the card
`P1` · `safe`

1. Open the card; click an empty part of the desktop. Open it again; click another app's window (or switch to it
   with Command-Tab).

**Expect:**
- Each time the card hides at once (the app hides when it loses the focus), and the focus goes back to the app that
  had it; the next click on the icon opens the card again.
- A click on the desktop may also trigger macOS's "click wallpaper to reveal desktop"; a second click on the
  wallpaper brings the windows back.

### CARD-03 · Esc closes the card, an open form first
`P2` · `safe`

1. Open the card; press Esc.
2. Open the card; menu-bar icon's menu → **Add subscription…** (the Claude form opens in the card); press Esc; press
   Esc again.
3. Open the card; click the gear (the settings open in the card); press Esc; press Esc again.

**Expect:**
- Step 1: the card hides, also right after it opened.
- Step 2: the first Esc closes the form and shows the card's main view; the second hides the card.
- Step 3: the first Esc closes the settings (as their ×, dropping a draft); the second hides the card.

### CARD-04 · "New agent" starts the selected tile's agent
`P1` · `agent` `config`

**Needs:** the **three agents** fixture; nothing pinned.

1. Open the card; click the Codex tile.
2. Click **New agent**. On the first start macOS asks: "“Agents Tray” wants access to control “Terminal”". The person
   answers it (an agent running the plan does not); unanswered it times out after about 2 minutes, no Terminal window
   opens and `app.log` shows only `started osascript with … arguments`.
3. Open the card; click the Claude tile; click **New agent**.

**Expect:**
- Step 2: Terminal.app comes forward with a new window that runs `cd '<folder>' && exec '<cli>' 'run' '--agent' 'codex' …`
  and then `codex`, in the default folder; `<data>/config.json` `lastFolder` is that folder.
- Step 3: another Terminal window runs Claude Code on the selected Claude subscription.
- The card hides when Terminal takes the focus.

### CARD-05 · Action sheets and dialogs keep the card open
`P3` · `safe`

1. Open the card; click the arrow next to **New agent**; wait with the action sheet open.
2. Choose **Choose folder…**; leave the folder picker open; cancel it.

**Expect:**
- The card stays open while the action sheet and the picker are up; after Cancel it is still open and nothing started.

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
Configurations, **No configuration** marked) and no configuration of its own on the main tile. Put the tile back to
`Configuration: Agent default (none)` afterwards.

1. Open the card; click Claude's main tile.
2. Rest the pointer on the launch line, then on **New agent**, then on the arrow.
3. Tile's right-click (or Control-click) action sheet → `Configuration: Plan`.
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

**Needs:** nothing pinned; `<work>/site-a` offered in the arrow's action sheet as a recent folder (the **prompt
history** fixture, or a finished session there) while the last folder is another one (`<work>/site-b`). Starting an
agent in `site-a` to get it offered would make it the last folder already, and step 1 would show no change.

1. Open the card; click the arrow; choose `<work>/site-a`.
2. Open the card again.

**Expect:**
- Step 1 starts the selected tile's agent in `<work>/site-a`; `lastFolder` is `<work>/site-a`; no `defaultFolder`.
- Step 2: the launch line shows `<work>/site-a` without a pin.

### CARD-12 · A pinned folder wins over the last one
`P2` · `agent` `config`

**Needs:** CARD-11 done.

1. Arrow → `Default folder: <work>/site-b` (start an agent there once first if it is not offered).
2. Arrow → `<work>/site-a`.
3. Open the card again.

**Expect:**
- After step 1 `config.json` has `"defaultFolder": "<work>/site-b"`; the launch line shows it with a pin.
- After step 2 `lastFolder` is `<work>/site-a`, yet the launch line keeps the pinned `<work>/site-b` and **New agent**
  starts there.

### CARD-13 · "Last used" unpins the folder
`P2` · `config`

**Needs:** CARD-12 done.

1. Click the arrow; look at the `Default folder:` entries; choose `Default folder: Last used`.

**Expect:**
- Before choosing, `Default folder: ✓ <work>/site-b` is checked and `Default folder: Last used` is not.
- Afterwards `config.json` has no `defaultFolder`; the launch line shows the last folder without a pin.

### CARD-14 · Resumes and sign-ins do not move the last folder
`P3` · `agent` `config`

**Needs:** nothing pinned; `lastFolder` = `<work>/site-a`; a finished session from `<work>/site-b` in Recent.

1. Click **Resume** on the `<work>/site-b` session; end it.
2. On an account where Codex is not signed in: "+" → `Codex` (runs `codex login`); cancel it.

**Expect:**
- `lastFolder` is still `<work>/site-a`; the launch line still shows it.

### CARD-15 · A last folder that is gone is forgotten
`P3` · `config`

**Needs:** nothing pinned; `lastFolder` = `<work>/gone`.

1. Quit the app; `rm -r <work>/gone`; start the app; open the card.

**Expect:**
- The launch line shows `/Users/<user>`; **New agent** starts there.

### CARD-16 · A pinned folder that is gone is reported
`P3` · `config`

**Needs:** `<work>/gone-pinned` pinned.

1. Quit the app; delete the folder; start the app; open the card; click **New agent**.

**Expect:**
- The launch line still shows `<work>/gone-pinned` with the pin.
- An alert **Couldn't start the agent** names the folder; no Terminal window opens; `defaultFolder` stays.

### CARD-17 · The arrow's action sheet lists the folders and the configuration
`P2` · `safe`

**Needs:** `<work>/site-b` pinned, `<work>/site-a` the last folder, the **prompt history** fixture (it lists
`<work>/folder with spaces` too; Claude keeps no finished session without a prompt); the Claude tile without a
configuration of its own.

1. Open the card; click the Claude tile; click the arrow next to **New agent**.

**Expect:**
- An action sheet titled **New agent in** with, in order: the default (pinned) folder, the last folder and recent
  folders (Claude's prompt history and every agent's recent sessions; existing folders only, each once, 8 at most);
  **Choose folder…**; `Default folder: Last used`, `Default folder: ✓ <pinned folder>`, `Default folder: <folder>` for
  the others, `Default folder: Choose folder…`; `Configuration: ✓ Agent default (none)` (with the default's name in
  the brackets when Claude has one; the ✓ marks the tile's own choice instead when it has one),
  `Configuration: No configuration`, one `Configuration: <name>` per Claude configuration,
  `Configuration: Edit configurations…`; and **Cancel**.
- The title, every entry and **Cancel** are readable and can be reached on screen (the sheet fits the screen or
  scrolls; no entry is cut off at an edge).
- **Cancel** closes it without doing anything.

### CARD-18 · "Choose folder…" starts the agent in a picked folder
`P2` · `agent` `config`

1. Open the card; arrow → **Choose folder…**; pick `<work>/site-b`.
2. Repeat; cancel the picker.

**Expect:**
- The picker opens in the default folder; step 1 starts the selected tile's agent in `<work>/site-b` and makes it the
  last folder.
- Step 2 starts nothing and changes nothing.

### CARD-19 · "Default folder: Choose folder…" pins a picked folder
`P3` · `config`

1. Arrow → `Default folder: Choose folder…`; pick `<work>/folder with spaces`.

**Expect:**
- No agent starts; `defaultFolder` is that folder; the launch line shows it with the pin.

### CARD-20 · Folders with spaces and non-ASCII names
`P2` · `agent`

1. Start an agent with **Choose folder…** in `<work>/folder with spaces`; then in `<work>/проект`.

**Expect:**
- Both Terminal windows open in the right folder and the agent starts there: the agent's own screen names it
  (Claude's folder-trust question or its workspace line, Codex's header), or `lsof -a -d cwd -p <pid>`, or for agy the
  status record's `cwd` in `<data>/antigravity/`; the launch line and the action sheet show both names correctly.

### CARD-23 · An agent that cannot be found
`P3` · `system`

**Needs:** a test Mac with Codex installed through npm (or Homebrew) and `<home>/.codex` present.

1. Move Codex's executable away so it is not on PATH or in its install folder; click the Codex tile → **New agent**.
2. Put it back. Move Claude Code's executable away; click the Claude tile → **New agent**. Put it back.

**Expect:**
- Step 1: the app does not check the PATH itself on macOS (an app gets a minimal PATH): a Terminal window opens and
  prints `agents-tray: Codex (codex) was not found in its install folder or on PATH.` and `Press Enter to close this
  window.`. The Codex tile stays (its data folder exists).
- Step 2: the same with `agents-tray: Claude (claude) was not found …`.

### CARD-24 · A missing helper is reported
`P3` · `system`

1. `mv "<cli>" "<cli>.off"`; click **New agent**; `mv "<cli>.off" "<cli>"`.

**Expect:**
- An alert **Couldn't start the agent** names `<cli>`; `app.log` has `launch: missing …`.

### CARD-25 · With every tile hidden, "New agent" starts nothing
`P3` · `config`

1. Hide every tile (each tile's action sheet → `Hide tile`).
2. Click **New agent**; click the arrow.
3. View menu → `Show hidden tiles (n)`.

**Expect:**
- Step 1: the subscriptions section says `Every tile is hidden. Bring them back with the button under “+”.`
- Step 2: nothing starts and no action sheet opens.
- Step 3 brings the tiles back.

### CARD-26 · The sections and their headers
`P2` · `safe`

**Needs:** the **live sessions** and **finished sessions** fixtures.

1. Open the card.
2. Repeat with the **clean data** fixture and no session running. The fixture keeps the agents' own sessions: for the
   Recent bullet, also move `<home>/.claude/projects` and `<home>/.codex/sessions` aside (put them back afterwards),
   or record that bullet as not applicable.

**Expect:**
- From the top: the title strip; the launch line (subscription, folder, **New agent**, the arrow); a divider;
  **Subscriptions** with the view button and "+"; the tiles; a divider; **Active sessions** with their number; the
  rows; a divider; **Recent** with **History**; the finished sessions; a divider; the footer with the gear.
- Texts start on one left line, header buttons end on one right line.
- Step 2: no number and `No active sessions`; no **Recent** section (and no **History**) while no agent has a
  finished session.

### CARD-27 · The gear opens the settings inside the card
`P2` · `safe`

1. Open the card; click the gear (tip `Settings`).
2. Click **Cancel**.

**Expect:**
- Step 1: the card shows the settings in place of its content, the pages as tabs above the page (no separate window).
- Step 2: the card's main view comes back.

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
