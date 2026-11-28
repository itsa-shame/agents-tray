# The card

The window a click on the tray icon opens: opening and closing, the title strip, the launch line with **New agent** and
its folder menu, the default folder, which terminal new agents open in, the sections and the footer, size and theme.
The tiles, their details and menus are [04-subscriptions.md](04-subscriptions.md); the session rows, Recent and the
history are [05-sessions.md](05-sessions.md); the settings (inside the card) are [06-settings.md](06-settings.md).

How the default folder is chosen: the pinned folder (`config.json` `defaultFolder`), else the folder the last new
agent started in (`lastFolder`), else `<home>`. On Linux the card is an undecorated, non-resizable GTK window (title
`Agents`, class `app.agentstray.tray`) that the compositor places; its menus are action sheets: submenus are flattened
into entries like `Default folder: ✓ Last used`, separators are left out, and an action sheet with a single choice runs
it at once. "Click the tray icon" means activating it: a double click on GNOME's AppIndicator extension, whose single
click opens the menu.

### CARD-01 · The card opens where the compositor puts it
`P1` · `safe`

1. Click the tray icon (GNOME: double-click it).

**Expect:**
- A window 380 wide, without decorations (no title bar, no window buttons), opens and takes the focus; without window
  rules the compositor places it like any new window (GNOME's mutter centres it; Hyprland with the README's rules:
  CARD-32).
- On a tiling compositor without rules it may be tiled; note how it looks in the run log.

### CARD-02 · Losing the focus closes the card
`P1` · `safe`

1. Open the card; click another window (or focus it with the keyboard).

**Expect:**
- The card hides at once; the next click on the icon (GNOME: double click) opens it again. (With focus-follows-mouse,
  moving the pointer onto another window is enough.)

### CARD-04 · "New agent" starts the selected tile's agent
`P1` · `agent` `config`

**Needs:** the **three agents** fixture; nothing pinned.

1. Open the card; click the Codex tile.
2. Click **New agent**; in the new terminal's tab or another one, run `pgrep -af agents-tray-cli`.
3. Open the card; click the Claude tile; click **New agent**.

**Expect:**
- Step 2: a terminal window opens (CARD-22 says which) running `<install>/agents-tray-cli run --cwd <folder> --agent codex …`
  directly, without a shell in between; `codex` starts in the default folder; `<data>/config.json` `lastFolder` is
  that folder.
- Step 3: another terminal runs Claude Code on the selected Claude subscription.

### CARD-05 · Action sheets and dialogs keep the card open
`P3` · `safe`

1. Open the card; click the arrow next to **New agent**; wait with the action sheet open.
2. Choose **Choose folder…**; leave the folder dialog open; cancel it.

**Expect:**
- The card stays open while the action sheet and the dialog are up; after Cancel it is still open and nothing started.

### CARD-06 · The title strip shows the sessions
`P2` · `agent`

1. Open the card with no session running.
2. Start the **live sessions** fixture; send one session a one-word prompt and open the card at once (the reply takes
   1–2 s); look while it works, then after.

**Expect:**
- The strip shows the robot mark and **Agents** on the left; step 1 shows nothing on the right.
- Step 2 shows `1 working · 2 idle` while one works, `3 idle` when none does.

### CARD-09 · The launch line names the subscription, its configuration and the folder
`P2` · `config`

**Needs:** the **three agents** fixture; Claude without an agent default configuration (Settings → Agents →
Configurations, **No configuration** marked) and no configuration of its own on the main tile. Put the tile back to
`Configuration: Agent default (none)` afterwards.

1. Open the card; click Claude's main tile.
2. Rest the pointer on the launch line, then on **New agent**, then on the arrow.
3. Tile's right-click action sheet → `Configuration: Plan`.
4. Click the Codex tile.

**Expect:**
- Step 1: `Claude · Main`, the default folder under it (shortened in the middle when long; GTK clips it at the
  line's end instead, see the README).
- Step 2: tips: the folder; `Claude · Main · <folder>`; `New agent in` (GTK shows tooltips in the card: each of the
  three needs its own).
- Step 3: `Claude · Main · Plan`. Step 4: `Codex · Main` (plus its configuration, if any).

### CARD-10 · The default folder on the first run is the home folder
`P2` · `config`

**Needs:** the **clean data** fixture.

1. Open the card.

**Expect:**
- The launch line's folder is `/home/<user>`, without a pin.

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
- The launch line shows `/home/<user>`; **New agent** starts there.

### CARD-16 · A pinned folder that is gone is reported
`P3` · `config`

**Needs:** `<work>/gone-pinned` pinned.

1. Quit the app; delete the folder; start the app; open the card; click **New agent**.

**Expect:**
- The launch line still shows `<work>/gone-pinned` with the pin.
- An alert **Couldn't start the agent** names the folder; no terminal opens; `defaultFolder` stays.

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
2. Repeat; cancel the dialog.

**Expect:**
- A GTK folder dialog opens in the default folder; step 1 starts the selected tile's agent in `<work>/site-b` and makes
  it the last folder.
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
- Both terminals open with the agent in the right folder: the agent's own screen names it (Claude's folder-trust
  question or its workspace line, Codex's header), or `/proc/<pid>/cwd` of the agent, or for agy the status
  record's `cwd` in `<data>/antigravity/`; the launch line and the action sheet show both names correctly.

### CARD-22 · Which terminal new agents open in
`P2` · `agent` `config` `system`

**Needs:** a test machine where the terminals below can be installed or hidden from PATH (the README's recipe:
install `foot`, `kitty`, `xterm`; hide `xdg-terminal-exec`; undo both afterwards).

1. With `xdg-terminal-exec` installed: click **New agent**.
2. Without `xdg-terminal-exec`, with `TERMINAL=foot` in the app's environment (start it as `TERMINAL=foot <app> &`):
   click **New agent**.
3. Without both (the app started without `TERMINAL`): click **New agent**.
4. Quit the app; add `"terminalApp": "kitty"` to `<data>/config.json`; start the app; click **New agent**.
5. Repeat step 4 with each other installed terminal (`xterm`, `ptyxis`; `gnome-terminal`, `wezterm` and
   `xfce4-terminal` where installed). Remove `terminalApp` afterwards.

**Expect:**
- Step 1 uses `xdg-terminal-exec` (the freedesktop default terminal), step 2 `foot`, step 3 the first known terminal
  on PATH in the order alacritty, kitty, ghostty, foot, wezterm, ptyxis, gnome-terminal, kgx, konsole, xfce4-terminal,
  tilix, xterm (with the recipe's terminals and no alacritty: `kitty`), step 4 `kitty`, whatever else is installed.
- Each terminal gets the command the way it takes one (`pgrep -af` on the terminal): none for xdg-terminal-exec, kitty
  and foot; `--` for gnome-terminal, kgx, ptyxis and tilix; `start --` for wezterm; `-x` for xfce4-terminal; `-e` for
  the rest. The agent starts in the default folder each time.

### CARD-23 · An agent that cannot be found
`P3` · `system`

**Needs:** a test machine with Codex installed through npm and `<home>/.codex` present.

1. Move Codex's executable away from PATH and its install folder; click the Codex tile → **New agent**.
2. Put it back. Move Claude Code's executable away; click the Claude tile → **New agent**. Put it back.

**Expect:**
- Step 1: an alert **Codex was not found** with `codex`; no terminal opens. The Codex tile stays (its data folder exists).
- Step 2: a terminal opens and prints `agents-tray: Claude (claude) was not found in its install folder or on PATH.` and
  `Press Enter to close this window.`.

### CARD-24 · A missing helper is reported
`P3` · `system`

1. `mv <cli> <cli>.off`; click **New agent**; `mv <cli>.off <cli>`.

**Expect:**
- An alert **Couldn't start the agent** names the missing path; `app.log` has `launch: missing …`.

### CARD-25 · With every tile hidden, "New agent" starts nothing
`P3` · `config`

1. Hide every tile (each tile's action sheet → `Hide tile`).
2. Click **New agent**; click the arrow.
3. View menu → `Show hidden tiles (n)`.

**Expect:**
- Step 1: the subscriptions section says `Every tile is hidden. Bring them back with the button under “+”.`
- Step 2: nothing starts and no action sheet opens. Step 3 brings the tiles back.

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

1. Open the card; click the gear; then **Cancel**.

**Expect:**
- The card shows the settings in place of its content, the pages as tabs above the page (no separate window);
  **Cancel** brings the main view back.

### CARD-28 · The card's height follows its content
`P2` · `safe`

1. Open the card with no session; then with up to eight sessions; then on a low-resolution output (the README's
   recipe: 1280×720), also after restarting the app there.

**Expect:**
- The card grows with the rows and stays below the display's height minus about 96 px; taller content scrolls in the
  middle and the footer with the gear stays visible; no empty strip at the top.

### CARD-29 · Light and dark follow the desktop
`P2` · `system`

1. Switch the desktop's style between light and dark with the card open (GNOME Settings → Appearance, which on
   Ubuntu sets both `color-scheme` and `gtk-theme`; KDE Breeze / Breeze Dark; or the commands in the README's
   recipes); reopen the card if it hid.
2. Restart the app in each style and open the card.

**Expect:**
- Step 1: the card switches between light and dark without a restart; text stays readable in both. A card that
  changes only after step 2 fails this bullet.
- Both steps: the background stays opaque (the wallpaper and windows behind never show through). The accent is the
  app's default blue (Linux gives the app no desktop accent).

### CARD-32 · Hyprland window rules place the card
`P3` · `system`

**Needs:** Hyprland.

1. Add to `~/.config/hypr/hyprland.conf`:

   ```ini
   windowrule = float, class:^(app\.agentstray\.tray)$
   windowrule = move 100%-w-12 48, class:^(app\.agentstray\.tray)$
   ```

2. Open the card; run `hyprctl clients`.

**Expect:**
- The card floats in the top-right corner, 12 px from the right edge and 48 px from the top.
- `hyprctl clients` lists it with `class: app.agentstray.tray` and `title: Agents`.
