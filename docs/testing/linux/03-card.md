# The card

The window a click on the tray icon opens: opening and closing, the title strip, the launch line with **New agent** and
its folder menu, the default folder, which terminal new agents open in, the sections and the footer, size and theme.
The tiles, their details and menus are [04-subscriptions.md](04-subscriptions.md); the session rows, Recent and the
history are [05-sessions.md](05-sessions.md); the settings window is [06-settings.md](06-settings.md).

How the default folder is chosen: the pinned folder (`general_settings.pinned_folder`), else the folder the last new
agent started in (`general_settings.last_folder`), else `<home>`. On Linux the card is an undecorated, non-resizable GTK window (title
`Agents`, class `app.agentstoolkit.tray`). On a GNOME Wayland session the app runs on X11 through XWayland and the card
asks for its place under the tray icon; on other Wayland compositors the compositor places it (CARD-01, CARD-37).
Its menus (the arrow next to **New agent**, "+", the view button, a tile's right click, the configuration button in a
tile's details) are drawn by the app inside the card, the same on every OS (CARD-34); a submenu is written
**Default folder ▸**. Esc does not reach the card on Linux: a submenu's header row goes back, a click beside a menu
closes it. The tray menu stays a DBusMenu drawn by the panel ([02-tray.md](02-tray.md)). "Click the tray icon" means
activating it: a double click (or a middle click) on GNOME's AppIndicator extension, whose single click opens the menu.

### CARD-01 · The card opens under the tray icon on GNOME, elsewhere where the compositor puts it
`P1` · `safe`

**Needs:** GNOME: a Wayland session (`echo $XDG_SESSION_TYPE` prints `wayland`, Ubuntu 26.04's default) and the app
started without `GDK_BACKEND` (from the app menu, or a desktop terminal where `echo $GDK_BACKEND` prints nothing).
Other desktops: steps 2 and 4 only (the last bullet).

1. Quit the app (tray menu → **Exit**) and start it again. Before any click on its icon, run `<app> --show`. Read the
   newest lines of `<data>/logs/app-*.log`. Click the card's title strip, then an empty part of the desktop (it hides).
2. Click the tray icon (GNOME: double-click it). Read `app-*.log` again.
3. In a terminal run `sleep 5; xprop -root _NET_ACTIVE_WINDOW` and open the card from the icon within the 5 s; then
   `xprop -id <the id it printed> _NET_WM_NAME`. Click an empty part of the desktop.
4. Open the card from the icon again; hide it the same way; open it once more with a middle click on the icon.

**Expect:**
- Every time a window 380 wide opens, without decorations (no title bar, no window buttons); opened from the icon, it
  takes the focus.
- GNOME: `app-*.log` has `display: X11, the card goes under the tray icon` from the start (the app runs on XWayland).
- Step 1: the card sits in the top-right corner of the work area: 8 px below the top bar, its right edge 8 px from the
  screen's right edge. `app-*.log` has `card: placed at <x>,<y> (X11), work area <x>,<y> <w>x<h>, click unknown`, the
  place's x being the work area's x + w − 388 and its y the work area's y + 8.
- Step 2: the card opens under the icon, 8 px below the top bar, horizontally centred on the click the panel reported
  (`click <x>,<y>` in the new `card: placed at` line, the place's x being the click's x minus 190), but never closer than
  8 px to the work area's edges: with the icon near the right end of the top bar, the card sits flush 8 px from the
  screen's right edge.
- Step 3: `xprop -root` names a window whose `_NET_WM_NAME` is `"Agents"` (the card is the active window); the click
  on the desktop hides it.
- Step 4: each time the card reappears at the same place as in step 2, without first flashing in the middle of the
  screen; each show logs a `card: placed at` line with the same place. The middle click opens it like the double
  click.
- Other Wayland compositors (KDE Plasma, Hyprland; GNOME with `GDK_BACKEND=wayland`: CARD-37): `app-*.log` has
  `display: Wayland, the compositor places the card` and no `card: placed at` line; without window rules the compositor
  places the card like any new window (Hyprland with the README's rules: CARD-32). On a tiling compositor without
  rules it may be tiled; note how it looks in the run log.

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
2. Click **New agent**; in the new terminal's tab or another one, run `pgrep -af agents-toolkit-cli`.
3. Open the card; click the Claude tile; click **New agent**.

**Expect:**
- Step 2: a terminal window opens (CARD-22 says which) running `<install>/agents-toolkit-cli run --cwd <folder> --agent codex …`
  directly, without a shell in between; `codex` starts in the default folder; `general_settings.last_folder` is
  that folder (`sqlite3 <data>/settings.db "select last_folder from general_settings"`).
- Step 3: another terminal runs Claude Code on the selected Claude subscription.

### CARD-05 · The card stays open under its menu and the folder dialog
`P3` · `safe`

1. Open the card; click the arrow next to **New agent**; move the pointer over the menu without choosing.
2. Choose **Choose folder…**; leave the folder dialog open; cancel it.

**Expect:**
- The card stays open while its menu (drawn inside the card) and the dialog are up; after Cancel it is still open and
  nothing started. (A click on another window still hides the card with its menu: CARD-34.)

### CARD-34 · The card's menus are the app's own
`P2` · `safe`

**Needs:** the **three agents** and **prompt history** fixtures; a folder pinned (so **Default folder ▸** has a
checked entry); for the last bullet of step 1, a folder path longer than the card is wide in the folder menu
(ROB-11's long folder, pinned or recent).

1. Open the card; click the arrow next to **New agent**. Look at the menu; rest the pointer on a row, then on the long
   folder.
2. Click **Default folder ▸**; click the header row `‹ Default folder`. Click **Default folder ▸** again; press Esc.
3. Click "+" at the right end of the **Subscriptions** header.
4. Right-click a tile on its name (the lowest part of the tile area); click **Background ▸**.
5. With that list open, click a tile beside the menu.
6. Click the arrow, then **Choose folder…**; cancel the folder dialog.
7. Open the view menu; with it open, click another window. Click the tray icon (GNOME: double-click it).

**Expect:**
- Step 1: the menu opens at the pointer, inside the card, drawn in the app's theme like a WinUI menu: rows 32 px high,
  hover fill, a check mark column where an entry is checked, the default (pinned) folder in strong text, separators as
  hairlines, disabled entries greyed out; no title and no Cancel, and never a list that grows past the card. A row's
  tooltip is its full text; the long folder is cut at the menu's edge (GTK draws no "…", see the README).
- Step 2: **Default folder ▸** ends in a chevron ›; clicking it replaces the list with its entries under the header row
  `‹ Default folder` in strong text; the header row goes back to the first list. Esc does not reach the card on Linux:
  the submenu stays (the header row, a choice or a click beside the menu leaves it).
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
- Step 2 shows `1 working · 2 idle` while one works, `3 idle` when none does.

### CARD-09 · The launch line names the subscription, its configuration and the folder
`P2` · `config`

**Needs:** the **three agents** fixture; Claude without an agent default configuration (Settings → Agents →
Configurations, **No configuration** marked) and no configuration of its own on the main tile. Put the tile's
configuration back to `Agent default (none)` afterwards.

1. Open the card; click Claude's main tile.
2. Rest the pointer on the launch line, then on **New agent**, then on the arrow.
3. In the tile's right-click menu choose **Configuration ▸ Plan**.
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

**Needs:** nothing pinned; `<work>/site-a` listed in the arrow menu as a recent folder (the **prompt history**
fixture, or a finished session there) while the last folder is another one (`<work>/site-b`). Starting an agent in
`site-a` to get it listed would make it the last folder already, and step 1 would show no change.

1. Open the card; click the arrow; choose `<work>/site-a`.
2. Open the card again.

**Expect:**
- Step 1 starts the selected tile's agent in `<work>/site-a`; `lastFolder` is `<work>/site-a`; no `defaultFolder`.
- Step 2: the launch line shows `<work>/site-a` without a pin.

### CARD-12 · A pinned folder wins over the last one
`P2` · `agent` `config`

**Needs:** CARD-11 done.

1. Arrow → **Default folder ▸** → `<work>/site-b` (start an agent there once first if it is not listed).
2. Arrow → `<work>/site-a`.
3. Open the card again.

**Expect:**
- After step 1 `general_settings.pinned_folder` is `<work>/site-b` (`sqlite3 <data>/settings.db "select pinned_folder from general_settings"`); the launch line shows it with a pin.
- After step 2 `general_settings.last_folder` is `<work>/site-a`, yet the launch line keeps the pinned `<work>/site-b` and **New agent**
  starts there.

### CARD-13 · "Last used" unpins the folder
`P2` · `config`

**Needs:** CARD-12 done.

1. Click the arrow → **Default folder ▸**.
2. Click **Last used**.

**Expect:**
- In step 1 `<work>/site-b` is checked and **Last used** is not.
- After step 2 `general_settings.pinned_folder` is NULL (empty in the query); the launch line shows the last folder without a pin.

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
2. Repeat; cancel the dialog.

**Expect:**
- A GTK folder dialog opens in the default folder; step 1 starts the selected tile's agent in `<work>/site-b` and makes
  it the last folder.
- Step 2 starts nothing and changes nothing.

### CARD-19 · "Default folder ▸ Choose folder…" pins a picked folder
`P3` · `config`

1. Arrow → **Default folder ▸** → **Choose folder…**; pick `<work>/folder with spaces`.

**Expect:**
- No agent starts; `defaultFolder` is that folder; the launch line shows it with the pin.

### CARD-20 · Folders with spaces and non-ASCII names
`P2` · `agent`

1. Start an agent with **Choose folder…** in `<work>/folder with spaces`; then in `<work>/проект`.

**Expect:**
- Both terminals open with the agent in the right folder: the agent's own screen names it (Claude's folder-trust
  question or its workspace line, Codex's header), or `/proc/<pid>/cwd` of the agent, or for agy the status
  record's `cwd` in `<data>/antigravity/`; the launch line and the arrow menu show both names correctly.

### CARD-22 · Which terminal new agents open in
`P2` · `agent` `config` `system`

**Needs:** a test machine where the terminals below can be installed or hidden from PATH (the README's recipe:
install `foot`, `kitty`, `xterm`; hide `xdg-terminal-exec`; undo both afterwards).

1. With `xdg-terminal-exec` installed: click **New agent**.
2. Without `xdg-terminal-exec`, with `TERMINAL=foot` in the app's environment (start it as `TERMINAL=foot <app> &`):
   click **New agent**.
3. Without both (the app started without `TERMINAL`): click **New agent**.
4. In Settings → Launch → **Terminal**, type `kitty` into **Terminal emulator** and click **OK** (SET-55); click **New agent**.
5. Repeat step 4 with each other installed terminal (`xterm`, `ptyxis`; `gnome-terminal`, `wezterm` and
   `xfce4-terminal` where installed). Clear the field afterwards (**OK**).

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
- Step 2: a terminal opens and prints `Claude (claude) was not found in its install folder or on PATH.` and
  `Press Enter to close this window.`.

### CARD-24 · A missing helper is reported
`P3` · `system`

1. `mv <cli> <cli>.off`; click **New agent**; `mv <cli>.off <cli>`.

**Expect:**
- An alert **Couldn't start the agent** names the missing path; `backend-*.log` has `launch: missing …`.

### CARD-25 · With every tile hidden, "New agent" starts nothing
`P3` · `config`

1. Hide every tile (each tile's right-click menu → **Hide tile**).
2. Click **New agent**; click the arrow.
3. View menu → **Show hidden tiles (n)**.

**Expect:**
- Step 1: the subscriptions section says `Every tile is hidden. Bring them back with the button under “+”.`
- Step 2: nothing starts and no menu opens. Step 3 brings the tiles back.

### CARD-26 · The sections and their headers
`P2` · `safe`

**Needs:** the **live sessions** and **finished sessions** fixtures.

1. Open the card.
2. Repeat with the **clean data** fixture and no session running. The fixture keeps the agents' own sessions: for the
   Recent bullet, also move `<home>/.claude/projects` and `<home>/.codex/sessions` aside (put them back afterwards),
   or record that bullet as not applicable.

**Expect:**
- From the top (the card opens downward from the tray in GNOME's top bar, CARD-38): the footer with
  the gear; a divider; **Recent** with **History**; the finished sessions; a divider; **Active sessions** with their
  number; the rows; a divider; **Subscriptions** with the view button and "+"; the tiles; a divider; the launch line
  (subscription, folder, **New agent**, the arrow); the title strip at the very bottom.
- Texts start on one left line, header buttons end on one right line.
- Step 2: no number and `No active sessions`; no **Recent** section (and no **History**) while no agent has a
  finished session.

### CARD-35 · A card without any coding agent points to Installations
`P2` · `system`

**Needs:** no `claude`, `codex` or `agy` executable anywhere the app looks: a scratch user or a VM where none is
installed, or on a test machine every executable **Settings → Agents › Installations** lists moved away (note them;
their data folders may stay). Restart the app after moving them.

1. Open the card.
2. Click **Open Installations**.
3. Switch the language to **Русский** (tray menu → **Language**); open the card and the page again; switch back.
4. Install one agent (VER-38) or move the executables back. Reopen the card now and then for up to a minute.

**Expect:**
- Step 1: at the bottom of the card (from GNOME's top bar), in place of the launch line and the **Subscriptions** section, the title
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

### CARD-38 · The card's order follows the panel the tray is on
`P2` · `safe`

**Needs:** the **live sessions** and **finished sessions** fixtures; GNOME on its default X11 path (CARD-01).

1. Open the card from the icon in GNOME's top bar.
2. Open the card with `agents-toolkit --show` from a terminal, without a click.
3. Where a desktop with the tray in a **bottom** panel on X11 is at hand (KDE Plasma on X11, or GNOME with its top bar
   moved to the bottom by an extension): open the card from that icon. Otherwise record step 3 as not runnable.

**Expect:**
- Step 1: the card opens downward from the top bar, mirrored: the gear first, at the top; then **Recent**, **Active
  sessions**, **Subscriptions**; the launch line with **New agent** and the arrow; the title strip last, at the very
  bottom: "Agents" on the left, the session summary and the mark at its right end, a little room under it. Each section
  keeps its header above its rows, and the dividers sit between the sections.
- The card is as tall as with the usual order (nothing cut off, no gap), and its tiles, menus, tips and buttons work.
- Step 2: the same downward order (without a click the card goes to the top right, under the top bar).
- Step 3: above a bottom panel the card has the usual order (CARD-26 as on Windows): the title strip on top, the
  launch line under it, the gear at the bottom, next to the panel.
- On Wayland without X11 (Hyprland, `GDK_BACKEND=wayland`) the card opens downward, wherever the compositor puts it.

### CARD-27 · The gear opens the settings
`P2` · `safe`

1. Open the card; click the gear; then **Cancel** in the settings window.

**Expect:**
- The settings open in their own window, centred on the screen by GNOME (SET-54); the card hides as the window opens.
- **Cancel** closes the window; the card stays hidden until the tray icon opens it again.

### CARD-28 · The card's height follows its content
`P2` · `safe`

1. Open the card with no session; then with up to eight sessions; then on a low-resolution output (the README's
   recipe: 1280×720), also after restarting the app there.

**Expect:**
- The card grows with the rows and stays on the screen: on GNOME (X11) at most the work area's height minus 16 px, so
  it ends at least 8 px above the work area's bottom; on Wayland below the display's height minus about 96 px. Taller
  content scrolls in the middle and the footer with the gear stays visible; no empty strip at the top.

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
   windowrule = float, class:^(app\.agentstoolkit\.tray)$
   windowrule = move 100%-w-12 48, class:^(app\.agentstoolkit\.tray)$
   ```

2. Open the card; run `hyprctl clients`.

**Expect:**
- The card floats in the top-right corner, 12 px from the right edge and 48 px from the top.
- `hyprctl clients` lists it with `class: app.agentstoolkit.tray` and `title: Agents`.

### CARD-37 · `GDK_BACKEND=wayland` keeps the app on Wayland
`P3` · `safe`

**Needs:** GNOME on a Wayland session (Ubuntu 26.04's default).

1. Quit the app (tray menu → **Exit**). In a terminal of the desktop session: `GDK_BACKEND=wayland <app> &`.
2. Read the newest lines of `<data>/logs/app-*.log`. Click the tray icon (double-click it); read `app-*.log` again.
3. In a terminal run `sleep 5; xwininfo -name Agents` and open the card within the 5 s.
4. Quit the app; start it as usual (from the app menu, or `<app> &` without `GDK_BACKEND`); open the card.

**Expect:**
- Step 2: `app-*.log` has `display: Wayland, the compositor places the card`; the card opens where GNOME puts a new
  window, in the middle of the screen (the behaviour before the app moved to X11 on GNOME), and opening it writes no
  `card: placed at` line. The card works as usual otherwise.
- Step 3: `xwininfo` reports that no window named `Agents` exists (the card is a Wayland window, not an X11 one).
- Step 4: `app-*.log` has `display: X11, the card goes under the tray icon` again and the card opens under the icon
  (CARD-01).
