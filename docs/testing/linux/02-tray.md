# Tray icon and its menu

The StatusNotifierItem icon in the panel's tray (Waybar's `tray` module, KDE Plasma, GNOME with an AppIndicator
extension), its session badge and tooltip, what a click and a right click do, the DBusMenu with every entry, and how
the icon copes with the panel coming and going. The card that a click opens is [03-card.md](03-card.md); the settings
window is [06-settings.md](06-settings.md).

The panel draws the icon and the menu, so their look depends on the host; the cases name what the app controls. The
badge counts real sessions, so its cases need running agents (the **live sessions** fixture). On GNOME's AppIndicator
extension a single click opens the menu and a double click or a middle click opens the card (see the README).

### TRAY-01 · The icon appears after start
`P1` · `safe`

**Needs:** a StatusNotifierItem host running; the app not running; no agent session running.

1. `<app> &`
2. Look at the panel's tray; run the `busctl` check from the README's Evidence table.

**Expect:**
- Within a few seconds a robot head with two big antennas appears, no badge; exactly one such icon.
- The watcher's `RegisteredStatusNotifierItems` lists the app; `app-*.log` has `tray: registered with the StatusNotifierWatcher`.

### TRAY-02 · The tooltip says how many sessions run
`P2` · `safe`

**Needs:** a host that shows tray tooltips (KDE Plasma, Waybar; GNOME's AppIndicator extension shows none: there,
read the item's `ToolTip` property over D-Bus instead, see the README's Evidence table, and record it so); first no
session, then the **live sessions** fixture with one session working (a one-word prompt; look at once).

1. Rest the pointer on the icon with no session; then again with the sessions running and one working.

**Expect:**
- `Agents · no active sessions`; then `Agents · 3 sessions · 1 working`; once every session waits, `Agents · 3 sessions`.

### TRAY-03 · The badge counts the sessions
`P1` · `agent`

**Needs:** no session running; Claude signed in (a Claude still at its first-run screens writes no session file and
is no session).

1. Start one Claude session from the tray menu (or the card); wait up to 15 s.
2. Start a Codex and an `agy` session; wait up to 15 s after each shows its own screen.
3. End all three; wait up to 15 s.

**Expect:**
- Step 1: a badge with `1` takes the place of the right antenna's ball (top right of the head), separated by a
  transparent ring; both eyes stay visible.
- Step 2: the badge shows `3`; sessions started by hand in a terminal count too. Step 3: the badge disappears.

### TRAY-04 · The badge colour says whether a session works
`P2` · `agent`

**Needs:** the **live sessions** fixture, all idle.

1. Look at the badge; send one session a one-word prompt; look at once, while it works (a reply takes 1–2 s).

**Expect:**
- Idle: the badge is grey. While a session works: the accent colour; grey again once it is idle.

### TRAY-24 · The face says what the agents do, the lamp that one waits for you
`P1` · `agent`

**Needs:** two idle Claude sessions, the card closed.

1. Look at the icon.
2. Give one session a task of a minute or more.
3. Ask the other to do something that needs your permission, or to ask you a question; do not answer.
4. Answer it.

**Expect:**
- Step 1: a neutral face `-_-`, no lamp, a grey badge.
- Step 2: within 10 s the eyes open and roll once in about two seconds; the badge has the accent colour.
- Step 3: within 3 s wide eyes and an open mouth; the left antenna's ball is a pulsing yellow lamp; the badge keeps
  the accent colour while the other session works. The tooltip ends in "1 waiting for you", the session's row reads
  "waiting for you" with a yellow dot.
- Step 4: the lamp goes within 3 s and the eyes roll on while an agent works.
- A Codex question lights the lamp too; a command Codex wants approved does not (its session file does not tell).

### TRAY-25 · A finished turn lights the green lamp
`P2` · `agent`

**Needs:** a Claude session, the card closed.

1. Give it a task of ten seconds or more and wait for its end without opening the card.
2. Give it the next task.
3. Wait for its end and open the card.

**Expect:**
- Step 1: a steady green lamp on the left antenna, a neutral face; the tooltip ends in "1 finished".
- Step 2: the lamp goes when the session works again.
- Step 3: the lamp is back at the end of the turn and goes once the card is open.

### TRAY-26 · The icon stands still when animations are off
`P3` · `agent` `system`

**Before:** note the setting's value; put it back afterwards.

1. Turn animations off: Settings › Accessibility › Seeing › Reduce Animation (GNOME).
2. Repeat TRAY-24, steps 2 and 3.

**Expect:**
- Nothing in the panel moves: a working agent shows open eyes that do not roll, a waiting one the surprised face under a
  lamp that does not pulse.

### TRAY-05 · More than nine sessions show 9+
`P3` · `agent`

**Needs:** ten sessions (Claude sessions started from the tray without a prompt are enough).

1. Start the tenth session; wait up to 15 s.

**Expect:**
- The badge reads `9+` and stays legible.

### TRAY-06 · The icon follows the desktop's light or dark style
`P2` · `system`

1. Switch the desktop between its light and dark style (GNOME: Settings → Appearance; KDE: Global Theme Breeze /
   Breeze Dark; elsewhere the GTK `color-scheme` setting, see the README's recipes); restart the app if nothing
   changes within a few seconds.

**Expect:**
- GNOME (and Unity): the head is drawn light in both styles, since GNOME's top bar is dark in the light style too.
- KDE Plasma: the head is dark with the light style and light with the dark one, as the panel follows the colour
  scheme. Other hosts (Waybar…): the head follows the app's light/dark style; record how it looks on the bar.

### TRAY-07 · The icon looks sharp in the panel
`P3` · `safe`

1. Look at the icon in the panel at the panel's usual size (and at a 2× output scale, if available).

**Expect:**
- The host scales the app's 32 px icon; the antennas and eyes stay distinct, the badge digits legible.

### TRAY-08 · A click opens and closes the card
`P1` · `safe`

1. Click the icon (on GNOME's AppIndicator extension: double-click it). 2. Do it again. 3. Once more.
4. GNOME: middle-click the icon; middle-click it again.

**Expect:**
- Step 1 opens the card: on GNOME under the icon, elsewhere where the compositor places it (see CARD-01). Step 2
  closes it and it stays closed. Step 3 opens it again, at the same place.
- On GNOME a single click opens the menu (TRAY-09), not the card; its **Open card** opens the card (TRAY-23). Step 4: a
  middle click opens the card like a double click, and the next one closes it.

### TRAY-09 · A right click opens the menu
`P1` · `safe`

**Needs:** the **three agents** fixture; a host with DBusMenu support (Waybar, KDE, GNOME AppIndicator).

1. Right-click the icon (on GNOME a single click opens the same menu).

**Expect:**
- The panel shows the app's menu with, in this order: **Open card**, a separator, **New agent ▸**, **New agent in ▸**, a
  separator, **Add subscription ▸**, **Settings…**, **Language ▸**, **Open data folder**, a separator, **Exit**.
- Esc or a click elsewhere closes it without doing anything.

### TRAY-10 · New agent with one agent installed
`P2` · `agent` `config`

**Needs:** the **claude only** fixture.

1. Right-click the icon; click **New agent**.

**Expect:**
- **New agent** is a plain entry (no submenu).
- A terminal (CARD-22 says which) opens in the default folder running Claude Code on the default Claude subscription.

### TRAY-11 · New agent with several agents is a submenu
`P2` · `agent` `config`

**Needs:** the **three agents** fixture.

1. Right-click the icon; open **New agent ▸**; click **Antigravity**.

**Expect:**
- The submenu opens in the panel and lists **Claude**, **Codex**, **Antigravity** (only installed agents). (Its
  entries can also be read over D-Bus, the README's Evidence table, but the case passes only when the panel shows
  the submenu.)
- A terminal opens in the default folder running `agy` on Antigravity's default subscription.

### TRAY-12 · New agent in ▸ lists the folders
`P2` · `agent` `config`

**Needs:** a last folder (`lastFolder`), the **prompt history** fixture (it includes `<work>/my_project`), nothing
pinned.

1. Right-click the icon; open **New agent in ▸**; click the second folder.

**Expect:**
- The list: the default folder first, which with nothing pinned is the last folder; then the folders of recent Claude
  prompts (`<home>/.claude/history.jsonl`, newest first, existing folders only, each once, 8 in all at most); a
  separator; **Choose folder…**; a separator; **Default folder ▸** with **Last used** (with a check mark while nothing
  is pinned), a separator, the folders to pin, a separator and **Choose folder…**.
- `<work>/my_project` shows its underscore (it is not taken as a keyboard accelerator).
- The click starts the default agent in that folder; `general_settings.last_folder` becomes it (`sqlite3 <data>/settings.db "select last_folder from general_settings"`).

### TRAY-13 · Add subscription ▸ opens the Add subscription window
`P2` · `safe`

1. Right-click the icon; open **Add subscription ▸**; click **Codex…**.

**Expect:**
- The submenu lists **Claude…**, **Codex…** and **Antigravity…**, whatever agents are installed.
- **Codex…** opens the window **Add Codex subscription** on its machine step (SUB-41), as the card's "+" does.
- **Cancel** closes it; nothing is saved.

### TRAY-14 · Settings… opens the settings window
`P2` · `safe`

1. Right-click the icon (on GNOME a single click opens the same menu); click **Settings…**.
2. Press Esc.

**Expect:**
- Step 1: the settings open in their own window titled **Settings**, centred on the screen (GNOME; elsewhere where the
  compositor puts a new window), the search box and the pages on the left (SET-54); the card does not open.
- Step 2: the window closes; nothing of it is left on screen.

### TRAY-15 · Language ▸ switches the interface
`P2` · `config`

1. Right-click the icon; open **Language ▸**; click **Русский**; open the card; right-click the icon again.
2. Switch back to **English**.

**Expect:**
- The submenu lists **English** and **Русский**, the current one with a check mark.
- After step 1 the card and the menu are in Russian (the menu starts with **Новый агент**); `general_settings.language` is
  `ru` (`sqlite3 <data>/settings.db "select language from general_settings"`). Step 2 brings English back.

### TRAY-16 · Open data folder
`P2` · `safe`

1. Right-click the icon; click **Open data folder**.

**Expect:**
- The default file manager (`xdg-open`) opens `<data>`, which holds at least `logs` and `instance`.

### TRAY-17 · Exit
`P2` · `safe`

**Needs:** one agent session started from the tray.

1. Right-click the icon; click **Exit**.

**Expect:**
- The icon leaves the tray; no `agents-toolkit` process remains; `app-*.log` ends with `exit`.
- The agent session keeps running in its terminal.

### TRAY-18 · The icon comes back when the panel restarts
`P3` · `safe`

1. Restart the tray host: Waybar `pkill waybar; waybar &`; KDE `plasmashell --replace &`; GNOME: turn the AppIndicator
   extension off and on.

**Expect:**
- When the host is back, the icon is there again (same badge) and a click opens the card; `app-*.log` has a new
  `tray: registered with the StatusNotifierWatcher`.

### TRAY-20 · A host without DBusMenu: a right click opens the card
`P3` · `safe`

**Needs:** a StatusNotifierItem host that asks the item for a context menu instead of reading its DBusMenu.

1. Right-click the icon.

**Expect:**
- The card opens (the app cannot draw a menu itself); its gear and "+" reach the same actions.

### TRAY-21 · A tray host that starts later
`P3` · `safe`

1. Stop the tray host (or start a session without one); start the app.
2. Run `<app> --show`.
3. Start the tray host.

**Expect:**
- Step 1: no icon; the app keeps running (`pgrep -a agents-toolkit`).
- Step 2: the card opens.
- Step 3: the icon appears without restarting the app; `app-*.log` gets `tray: registered with the StatusNotifierWatcher`.

### TRAY-22 · The menu shows the current state every time
`P3` · `agent` `config`

1. Right-click the icon and close the menu.
2. Start an agent in `<work>/site-b` (from the card's **Choose folder…**); switch the language in the settings.
3. Right-click the icon again.

**Expect:**
- The menu in step 3 already lists `<work>/site-b` as the last folder and shows the new language (the app rebuilds the
  menu when the panel is about to show it).

### TRAY-23 · Open card in the menu opens the card at its place at once
`P1` · `safe`

**Needs:** GNOME (the AppIndicator extension); the card hidden. For the "at once" check: a person watching the screen,
or `xprop` and `xwininfo` (`x11-utils`) plus an event watcher (a few lines of Xlib, for example Python with ctypes, that
select SubstructureNotify on the root window and print each MapNotify and ConfigureNotify with the window's position).

1. Click the icon once; in the menu click **Open card**.
2. Click elsewhere on the desktop; repeat step 1.
3. Double-click the icon, then hide the card again; repeat step 1.

**Expect:**
- Step 1: the card appears straight away under the top bar at the place CARD-01 describes (the top right before any
  double or middle click on the icon); it never shows in the middle of the screen first. `<data>/logs/app-*.log` has
  `card: placed at <x>,<y> (X11), …` and no `the window manager had not taken the card on`.
- The card is the active window (`xprop -root _NET_ACTIVE_WINDOW` names it, read a few seconds later from a shell that
  does not take the focus), and a click elsewhere hides it (step 2).
- An X11 event watcher on the root window sees the card's window mapped at its final position, with no move to the
  middle of the screen around the map (on a show after a hide: a map and no move at all).
- Step 3: after the double click the card comes back under the icon (the click position is kept) also through
  **Open card**.
