# Tray icon and tray menu

The icon in the notification area, its session badge and tooltip, what a click and a right click do, and every entry
of the tray menu. The card that a click opens is [03-card.md](03-card.md); the settings window is
[06-settings.md](06-settings.md); the global shortcuts are on the settings' Keyboard shortcuts page.

The badge counts real sessions, so its cases need running agents (the **live sessions** fixture); limits fed through
the status-line payloads do not make sessions.

### TRAY-01 · The icon appears after start
`P1` · `safe`

**Needs:** the app not running; no agent session running.

1. Start the app (`explorer.exe <app>`).
2. Look in the notification area; on Windows 11 also under `^` (new icons start there).

**Expect:**
- Within a few seconds a robot head with two big antennas appears: no badge, the mark dark on a light taskbar and
  light on a dark one.
- Exactly one such icon.

### TRAY-02 · The tooltip says how many sessions run
`P2` · `safe`

**Needs:** first no session; then the **live sessions** fixture with one session working (send it a one-word prompt
and rest the pointer on the icon at once; a reply takes 1–2 s).

1. Rest the pointer on the icon with no session.
2. Rest it again with the sessions running and one working.

**Expect:**
- Step 1: `Agents · no active sessions`.
- Step 2: `Agents · 3 sessions · 1 working`; once every session waits: `Agents · 3 sessions`.

### TRAY-03 · The badge counts the sessions
`P1` · `agent`

**Needs:** no session running; Claude signed in (a Claude still at its first-run screens writes no session file and
is no session).

1. Start one Claude session from the tray menu (or the card); wait up to 15 s.
2. Start a Codex session and an `agy` session; wait up to 15 s after each shows its own screen.
3. End all three (`/exit`, `/quit`); wait up to 15 s.

**Expect:**
- Step 1: a badge with `1` takes the place of the right antenna's ball (top right of the head); a transparent ring
  separates it from the head; both eyes stay visible.
- Step 2: the badge shows `3`. Sessions started by hand in a terminal (not from the tray) count too.
- Step 3: the badge disappears.

### TRAY-04 · The badge colour says whether a session works
`P2` · `agent`

**Needs:** the **live sessions** fixture, all idle.

1. Look at the badge.
2. Send one session a one-word prompt; look at once, while it works (a reply takes 1–2 s; ask agy to run a command,
   such as `whoami`, for a longer look).

**Expect:**
- Step 1: the badge is grey (dark grey on a light taskbar, light grey on a dark one).
- Step 2: the badge turns the accent colour while the session works and grey again once it is idle.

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
- Step 3: within 3 s wide eyes and an open mouth; the left antenna's ball is a pulsing lamp, orange on a light
  taskbar and yellow on a dark one; the badge keeps the accent colour while the other session works. The tooltip ends
  in "1 waiting for you", the session's row reads "waiting for you" with a yellow dot.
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

1. Turn animations off: Settings › Accessibility › Visual effects › Animation effects.
2. Repeat TRAY-24, steps 2 and 3.

**Expect:**
- Nothing in the taskbar moves: a working agent shows open eyes that do not roll, a waiting one the surprised face under a
  lamp that does not pulse.

### TRAY-05 · More than nine sessions show 9+
`P3` · `agent`

**Needs:** ten sessions (Claude sessions started from the tray in `<work>\site-a` without a prompt are enough).

1. Start the tenth session; wait up to 15 s.

**Expect:**
- The badge reads `9+` and stays legible at 16 px.

### TRAY-06 · The icon follows the taskbar's light or dark mode
`P2` · `system`

1. Settings → Personalization → Colors → Choose your mode → Custom; set "Windows mode" to Light, then Dark (leave
   "app mode" alone). On a Windows that is not activated the page is locked: set `SystemUsesLightTheme` with the
   README's recipe instead (that is what the page does, and what the app listens for).

**Expect:**
- On a light taskbar the head is drawn dark, on a dark taskbar light; the change happens within a second, without
  restarting the app.
- The badge (when sessions run) keeps its rules from TRAY-04 on both.

### TRAY-07 · The icon is sharp at the display scale
`P3` · `system`

1. Set the display scale to 100 %, then 150 % (Settings → System → Display → Scale); restart the app after each.

**Expect:**
- The icon fills its slot without blur at both scales (16 px at 100 %, 24 px at 150 %); the antennas and eyes stay
  distinct.

### TRAY-08 · A click opens and closes the card
`P1` · `safe`

1. Click the icon.
2. Click the icon again.
3. Click the icon once more.

**Expect:**
- Step 1: the card opens next to the tray.
- Step 2: the card closes and stays closed (the click that takes the focus away does not reopen it).
- Step 3: the card opens again.

### TRAY-09 · A right click opens the tray menu
`P1` · `safe`

**Needs:** the **three agents** fixture.

1. Right-click the icon.

**Expect:**
- A native menu in the current theme (dark menu on dark app mode) with, in this order: **New agent ▸**, **New agent
  in ▸**, a separator, **Add subscription ▸**, **Settings…**, **Language ▸**, **Open data folder**, a separator, **Exit**.
- Esc or a click elsewhere closes it without doing anything.

### TRAY-10 · New agent with one agent installed
`P2` · `agent` `config`

**Needs:** the **claude only** fixture.

1. Right-click the icon.
2. Click **New agent**.

**Expect:**
- **New agent** is a plain entry (no submenu), drawn bold.
- A Windows Terminal window opens in the default folder (see CARD-10 to CARD-12) running Claude Code on the default
  Claude subscription.

### TRAY-11 · New agent with several agents is a submenu
`P2` · `agent` `config`

**Needs:** the **three agents** fixture with Codex signed in (its main row is in Settings → Agents → Subscriptions
only then); there, Codex's main subscription marked as the default and saved with **OK** (that makes Codex the
default agent, `general_settings.default_agent`). Set it back to Claude afterwards.

1. Right-click the icon; open **New agent ▸**.
2. Click **Antigravity**.

**Expect:**
- The submenu lists **Claude**, **Codex**, **Antigravity** (only installed agents); **Codex**, the default agent, is bold.
- Step 2 opens a terminal in the default folder running `agy` on Antigravity's default subscription.

### TRAY-12 · New agent in ▸ lists the folders
`P2` · `agent` `config`

**Needs:** a last folder (`general_settings.last_folder`), the **prompt history** fixture (Claude prompts in a few other
folders), nothing pinned (arrow → **Default folder ▸** → **Last used**).

1. Right-click the icon; open **New agent in ▸**.
2. Click the second folder in the list.

**Expect:**
- The list: the default folder first (bold), which with nothing pinned is the last folder; then the folders of recent
  Claude prompts (from `<home>\.claude\history.jsonl`, newest first, existing folders only, each once, 8 in all at
  most); a separator; **Choose folder…**; a separator; **Default folder ▸**.
- **Default folder ▸** holds **Last used** (checked while nothing is pinned), a separator, the folders to pin, a
  separator and **Choose folder…**.
- Step 2 starts the default agent in that folder; `general_settings.last_folder` becomes that folder.

### TRAY-13 · Add subscription ▸ opens the Add subscription window
`P2` · `safe`

1. Right-click the icon; open **Add subscription ▸**; click **Codex…**.

**Expect:**
- The submenu lists **Claude…**, **Codex…** and **Antigravity…**, whatever agents are installed.
- **Codex…** opens the window **Add Codex subscription** on its machine step (SUB-41), as the card's "+" does.
- **Cancel** closes it; nothing is saved.

### TRAY-14 · Settings… opens the settings window
`P2` · `safe`

1. Right-click the icon; click **Settings…**.
2. Press Esc.

**Expect:**
- Step 1: the settings open in their own window centred on the monitor of the tray, the search box and the pages on
  the left.
- Step 2: the window closes.

### TRAY-15 · Language ▸ switches the interface
`P2` · `config`

1. Right-click the icon; open **Language ▸**.
2. Click **Русский**; open the card and the tray menu.
3. Switch back to **English**.

**Expect:**
- The submenu lists **English** and **Русский**, the current one checked.
- After step 2 the card, the tray menu and the tooltip are in Russian (the menu starts with **Новый агент**);
  `general_settings.language` is `ru`; an open settings window renames itself.
- Step 3 brings English back; `general_settings.language` is `en`.
  (Read it with `sqlite3 "$env:LOCALAPPDATA\AgentsToolkit\settings.db" "select language from general_settings"`.)

### TRAY-16 · Open data folder
`P2` · `safe`

1. Right-click the icon; click **Open data folder**.

**Expect:**
- Explorer opens `<data>` (`%LOCALAPPDATA%\AgentsToolkit`), which holds at least `logs` and `instance`.

### TRAY-17 · Exit
`P2` · `safe`

**Needs:** one agent session started from the tray.

1. Right-click the icon; click **Exit**.

**Expect:**
- The icon disappears at once (no ghost icon left until the pointer passes over it); no `agents-toolkit` process remains;
  `app-*.log` ends with `exit`.
- The agent session keeps running in its terminal.

### TRAY-18 · The icon survives an Explorer restart
`P3` · `system`

1. Restart Explorer (Task Manager → Windows Explorer → Restart).

**Expect:**
- When the taskbar comes back, the icon is there again (same badge), and a click still opens the card.

### TRAY-19 · The icon works from the keyboard
`P3` · `safe`

1. Press Win+B, move to the icon with the arrow keys (open `^` first if it is there), press Enter.
2. Press Win+B again, move to the icon, press Shift+F10 (or the menu key).

**Expect:**
- Step 1 opens the card.
- Step 2 opens the tray menu.
