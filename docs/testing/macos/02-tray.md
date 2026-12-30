# Menu-bar icon and its menu

The status item in the menu bar, its session badge and tooltip, what a click and a right click (or Control-click) do,
and every entry of its menu. The card that a click opens is [03-card.md](03-card.md); the settings window is
[06-settings.md](06-settings.md).

The icon is a template image: macOS colours it for the menu bar, so states differ by shape, not colour. The badge
counts real sessions, so its cases need running agents (the **live sessions** fixture). Every case that starts an
agent opens Terminal through AppleScript and needs the README's **Terminal control** (the first start raises macOS's
consent "“Agents Toolkit” wants access to control “Terminal”").

### TRAY-01 · The icon appears after start
`P1` · `safe`

**Needs:** the app not running; no agent session running.

1. `open "<bundle>"`
2. Look at the right side of the menu bar.

**Expect:**
- Within a few seconds a robot head with two big antennas appears, monochrome like the other menu-bar icons, no badge.
- No Dock icon and no app menu bar take over (it stays a menu-bar app); exactly one such icon.

### TRAY-02 · The tooltip says how many sessions run
`P2` · `safe`

**Needs:** first no session; then the **live sessions** fixture with one session working.

1. Rest the pointer on the icon with no session.
2. Rest it again with the sessions running and one working.

**Expect:**
- Step 1: `Agents · no active sessions`.
- Step 2: `Agents · 3 sessions · 1 working`; once every session waits: `Agents · 3 sessions`.

### TRAY-03 · The badge counts the sessions
`P1` · `agent`

**Needs:** no session running; Claude signed in (a Claude still at its first-run screens writes no session file and
is no session); Agents Toolkit allowed to control Terminal (the README's **Terminal control**).

1. Start one Claude session from the tray menu (or the card); wait up to 15 s.
2. Start a Codex and an `agy` session; wait up to 15 s after each shows its own screen.
3. End all three; wait up to 15 s.

**Expect:**
- Step 1: a badge with `1` takes the place of the right antenna's ball (top right of the head), separated from the head
  by a transparent gap; both eyes stay visible.
- Step 2: the badge shows `3`; sessions started by hand in Terminal count too.
- Step 3: the badge disappears.

### TRAY-04 · The badge shape says whether a session works
`P2` · `agent`

**Needs:** the **live sessions** fixture, all idle.

1. Look at the badge.
2. Send one session a one-word prompt; look at once, while it works (a reply takes 1–2 s).

**Expect:**
- Step 1: the badge is a ring (hollow disc) with the number inside.
- Step 2: it becomes a filled disc with the number cut out while the session works, and a ring again once it is idle.

### TRAY-24 · The face says what the agents do, the lamp that one waits for you
`P1` · `agent`

**Needs:** two idle Claude sessions, the card closed.

1. Look at the icon.
2. Give one session a task of a minute or more.
3. Ask the other to do something that needs your permission, or to ask you a question; do not answer.
4. Answer it.

**Expect:**
- Step 1: a neutral face `-_-`, no lamp, a hollow badge.
- Step 2: within 10 s the eyes open and roll once in about two seconds; the badge is a filled disc.
- Step 3: within 3 s wide eyes and an open mouth; the left antenna's ball is a pulsing orange lamp, the only colour
  in the icon. The tooltip ends in "1 waiting for you", the session's row reads "waiting for you" with a yellow dot.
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

1. Turn animations off: System Settings › Accessibility › Motion › Reduce motion.
2. Repeat TRAY-24, steps 2 and 3.

**Expect:**
- Nothing in the menu bar moves: a working agent shows open eyes that do not roll, a waiting one the surprised face under a
  lamp that does not pulse.

### TRAY-05 · More than nine sessions show 9+
`P3` · `agent`

**Needs:** ten sessions (Claude sessions started from the tray without a prompt are enough).

1. Start the tenth session; wait up to 15 s.

**Expect:**
- The badge reads `9+`, legible at the menu bar's size.

### TRAY-06 · The icon follows the menu bar's appearance
`P2` · `system`

1. System Settings → Appearance: Light, then Dark (or the README's recipe from a shell).

**Expect:**
- The icon is drawn black on a light menu bar and white on a dark one, like the system icons, without restarting the
  app; the badge keeps its shapes from TRAY-04.

### TRAY-07 · The icon is sharp on Retina and non-Retina displays
`P3` · `safe`

1. Look at the icon on the built-in Retina display; then, if available, on an external non-Retina display.

**Expect:**
- The icon is 18 pt high, crisp on Retina; on a non-Retina display it is scaled down without losing the antennas or eyes.

### TRAY-08 · A click opens and closes the card
`P1` · `safe`

1. Click the icon.
2. Click the icon again.
3. Click the icon once more.

**Expect:**
- Step 1: the card opens under the icon.
- Step 2: the card closes and stays closed.
- Step 3: the card opens again.

### TRAY-09 · A right click opens the menu
`P1` · `safe`

**Needs:** the **three agents** fixture.

1. Right-click the icon. Close the menu with Esc.
2. Control-click the icon.

**Expect:**
- Both open the same menu under the icon with, in this order: **New agent ▸**, **New agent in ▸**, a separator,
  **Add subscription ▸**, **Settings…**, **Language ▸**, **Open data folder**, a separator, **Exit**.
- After the menu closes, a plain click opens the card again (the menu is not left attached to the icon).

### TRAY-10 · New agent with one agent installed
`P2` · `agent` `config`

**Needs:** the **claude only** fixture; Agents Toolkit allowed to control Terminal (the README's **Terminal control**).

1. Right-click the icon; click **New agent**.

**Expect:**
- **New agent** is a plain entry (no submenu; macOS menus show no bold default).
- A Terminal.app window opens in the default folder (see CARD-10 to CARD-12) running Claude Code on the default Claude
  subscription.

### TRAY-11 · New agent with several agents is a submenu
`P2` · `agent` `config`

**Needs:** the **three agents** fixture.

1. Right-click the icon; open **New agent ▸**; click **Antigravity**.

**Expect:**
- The submenu lists **Claude**, **Codex**, **Antigravity** (only installed agents).
- A Terminal.app window opens in the default folder running `agy` on Antigravity's default subscription.

### TRAY-12 · New agent in ▸ lists the folders
`P2` · `agent` `config`

**Needs:** a last folder (`general_settings.last_folder`), the **prompt history** fixture, nothing pinned.

1. Right-click the icon; open **New agent in ▸**; click the second folder.

**Expect:**
- The list: the default folder first, which with nothing pinned is the last folder; then the folders of recent Claude
  prompts (`<home>/.claude/history.jsonl`, newest first, existing folders only, each once, 8 in all at most); a
  separator; **Choose folder…**; a separator; **Default folder ▸** with **Last used** (checked while nothing is
  pinned), a separator, the folders to pin, a separator and **Choose folder…**.
- The click starts the default agent in that folder; `general_settings.last_folder` becomes it
  (`sqlite3 "<data>/settings.db" "select last_folder from general_settings"`).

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
- Step 1: the settings open in their own window centred on the screen, the search box and the pages on the left
  (SET-54); the card does not open.
- Step 2: the window closes.

### TRAY-15 · Language ▸ switches the interface
`P2` · `config`

1. Right-click the icon; open **Language ▸**; click **Русский**; open the card and the menu.
2. Switch back to **English**.

**Expect:**
- The submenu lists **English** and **Русский**, the current one checked.
- After step 1 the card, the menu and the tooltip are in Russian (the menu starts with **Новый агент**);
  `general_settings.language` is `ru` (`sqlite3 "<data>/settings.db" "select language from general_settings"`).
  Step 2 brings English back (`en`).

### TRAY-16 · Open data folder
`P2` · `safe`

1. Right-click the icon; click **Open data folder**.

**Expect:**
- Finder opens `~/Library/Application Support/AgentsToolkit`, which holds at least `logs`, `instance` and `bin`.

### TRAY-17 · Exit
`P2` · `safe`

**Needs:** one agent session started from the tray.

1. Right-click the icon; click **Exit**.

**Expect:**
- The icon leaves the menu bar; no `agents-toolkit` process remains; `app-*.log` ends with `exit`.
- The agent session keeps running in Terminal.
