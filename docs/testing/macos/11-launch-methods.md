# Launch methods

Settings › Launch › Method: where agents start — Terminal (the system's terminal), iTerm2, Ghostty, WezTerm, kitty,
Alacritty, a VS Code build or a JetBrains IDE (its own terminal, through the tray's plugin) — the default method, each
subscription's own, the icon in a tile's corner, a tile's **Launch in** menu, and the launches in each. The draft and the
search are in [06-settings.md](06-settings.md); configurations in [08-launch-configurations.md](08-launch-configurations.md).

The IDE cases need VS Code and a JetBrains IDE (WebStorm or another) in `/Applications`; `<vscode-ext>` is
`~/.vscode/extensions`, `<jb-plugins>` the IDE's plugins folder
(`~/Library/Application Support/JetBrains/<IDE><version>/plugins`). Requests the tray leaves for the plugins are in
`<data>/ide/requests/`. Stop every agent a case starts with its own exit (`/exit`) before the next case.

## The page

### LCH-01 · What the page shows
`P1` · `safe`

1. Open the settings, **Launch › Method**.

**Expect:**
- The page is the first under **Launch**, before **Folders**.
- **Where agents start** lists Terminal first (`system · /System/Applications/Utilities/Terminal.app`), then every other
  terminal in `/Applications` or `~/Applications` (iTerm2, Ghostty, WezTerm, kitty, Alacritty), then the IDEs found, each
  with its version, its path and the app's own icon.
- An IDE has a line under it with its plugin's state; **Install Plugin** (or **Update Plugin**) sits on the right of one
  without the current plugin.
- **Subscriptions:** lists every subscription as `Agent · Name` with a select reading **Default (Terminal)**.

### LCH-02 · The system terminal until another is chosen
`P1` · `config`

**Needs:** clean data, or `general_settings.launch_app` empty and no rows in `launch_methods`.

1. Read the page's radios. Close the settings. Select the Claude main tile, click **New agent**.

**Expect:**
- **Terminal** is checked; a Terminal window opens running the agent, as before this feature.
- Each tile shows Terminal's icon in its top-right corner; its tooltip ends with `Starts in: Terminal`.

### LCH-03 · A new agent in another terminal
`P1` · `agent` `config`

**Needs:** at least one of iTerm2, Ghostty, WezTerm, kitty, Alacritty.

1. On the page check that terminal, click **OK**. Click **New agent** in the card.

**Expect:**
- The terminal opens a window in the folder running the agent through the login shell (the agent sees the user's PATH);
  iTerm2 may ask once whether Agents Tray may control it (a consent: the person answers).
- Every tile's corner shows that terminal's icon.
- **Stop** on the session's row ends the agent.

### LCH-04 · A subscription's own method
`P1` · `config`

**Needs:** two subscriptions; LCH-03's terminal.

1. On the page set one subscription to the other terminal in **Subscriptions:**, keep the default, click **OK**.
2. Start a new agent on each tile.

**Expect:**
- `launch_methods` has that subscription's row; its tile's corner shows the other terminal's icon.
- Each agent opens in its own subscription's method.

### LCH-05 · A tile's "Launch in"
`P2` · `config`

1. Right-click a tile: **Launch in ▸**. Pick an app. Open **Launch in ▸** again; pick **Default (…)**.
2. Click the arrow next to **New agent**: **Launch in ▸** is there too.

**Expect:**
- The list starts with **Default (<the default's name>)**, then every app of the page, then **Edit launch methods…**;
  the tile's own choice is checked; the choice is saved at once and the corner icon follows.
- An IDE without the plugin reads `<name> (plugin needed)` and opens the Method page instead.

### LCH-06 · An IDE without the plugin blocks saving
`P1` · `safe`

**Needs:** an IDE without the tray's plugin.

1. On the page check that IDE.

**Expect:**
- A red line: "Install the plugin of <IDE> to save, or choose another method."; **OK** and **Apply** are greyed out,
  **Cancel** works; checking a terminal again makes them active.

## IDEs

### LCH-07 · The VS Code extension from the page
`P1` · `system`

**Needs:** VS Code in `/Applications`, the extension not installed.

1. Click **Install Plugin** next to Visual Studio Code. Wait.

**Expect:**
- **Installing…**, then **Plugin installed**; `<vscode-ext>/agentstray.agents-tray-launcher-<version>/` exists.

### LCH-08 · A new agent in VS Code's terminal
`P1` · `agent` `config`

**Needs:** LCH-07.

1. Check **Visual Studio Code**, **OK**, **New agent**. Then `/exit` in the agent.

**Expect:**
- VS Code opens the folder (or brings its window forward) and a terminal tab **Claude** runs the agent;
  `<data>/ide/requests/` is empty again within a few seconds; after `/exit` the tab closes.

### LCH-09 · The JetBrains plugin from the page
`P1` · `system`

1. Click **Install Plugin** next to the JetBrains IDE.

**Expect:**
- **Plugin installed** and "Restart <IDE> to load the plugin."; `<jb-plugins>/agents-tray-launcher/lib/agents-tray-launcher.jar`
  exists; after a restart the IDE lists **Agents Tray Launcher** under **Settings › Plugins › Installed**.

### LCH-10 · A new agent in a JetBrains IDE's terminal
`P1` · `agent` `config`

**Needs:** LCH-09 with the IDE restarted.

1. Check the IDE, **OK**, **New agent**; then `/exit`.

**Expect:**
- The IDE opens the folder as a project (or brings it forward) and its **Terminal** tool window shows a tab **Claude**
  running the agent; the tab closes after `/exit`.

### LCH-11 · Focus and Stop of a session in an IDE
`P2` · `agent`

1. With another window in front, click the session's row. Then **Stop** it.

**Expect:**
- The IDE comes forward with the agent's tab shown; Stop ends the agent and its tab closes.

### LCH-12 · A method that is gone
`P2` · `config`

1. Quit the app. `sqlite3 ~/Library/Application\ Support/AgentsTray/agents-tray.db "update general_settings set launch_app = 'alacritty'"`
   on a Mac without Alacritty. Start the app; **New agent**.

**Expect:**
- An alert says Alacritty is not on this Mac any more, with **Open Settings** to **Launch › Method**; nothing opens.

### LCH-14 · A resume follows the subscription's method
`P2` · `agent`

1. With a subscription set to VS Code, **Resume** one of its finished sessions in **Recent**.

**Expect:**
- The session resumes in VS Code's terminal.
