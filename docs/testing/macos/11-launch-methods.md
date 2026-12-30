# Launch methods

Settings › Launch › Method: where agents start — Terminal (the system's terminal), iTerm2, Ghostty, WezTerm, kitty,
Alacritty, a VS Code build or a JetBrains IDE (its own terminal, through the tray's plugin) — the default method, each
subscription's own, the icon in a tile's corner, a tile's **Launch in** menu, and the launches in each. The draft and the
search are in [06-settings.md](06-settings.md); configurations in [08-launch-configurations.md](08-launch-configurations.md).

The IDE cases need VS Code and a JetBrains IDE (WebStorm or another) in `/Applications`; `<vscode-ext>` is
`~/.vscode/extensions`, `<jb-plugins>` the IDE's plugins folder
(`~/Library/Application Support/JetBrains/<IDE><version>/plugins`). The plugins connect to the tray's backend:
`logs/backend-*.log` says `ide: <app> … attached`. Stop every agent a case starts with its own exit (`/exit`) before the next case.

## The page

### LCH-01 · What the page shows
`P1` · `safe`

1. Open the settings, **Launch › Method**.

**Expect:**
- The page is the first under **Launch**, before **Folders**.
- On top **Subscription:** reads **All subscriptions**; its list holds every subscription as `Agent · Name`.
- Under **Launch methods:** one table, Default · Name · Version · Plugin; every row is as high as one with a button.
- The table lists Terminal first, tagged `system`, then every other terminal in `/Applications` or `~/Applications`
  (iTerm2, Ghostty, WezTerm, kitty, Alacritty), then the IDEs found (LazyVim among them when Neovim has a LazyVim
  config), each with its version and the app's own icon.
- The Plugin column: a dash for a terminal; **Plugin installed**, or **Install Plugin** / **Update Plugin**.
- Choosing a subscription in **Subscription:** turns the first column's header into **Chosen** and puts
  **Default (Terminal)** first, the row checked; **All subscriptions** shows the default again.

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
  iTerm2 may ask once whether Agents Toolkit may control it (a consent: the person answers).
- Every tile's corner shows that terminal's icon.
- **Stop** on the session's row ends the agent.

### LCH-04 · A subscription's own method
`P1` · `config`

**Needs:** two subscriptions; LCH-03's terminal.

1. On the page choose one subscription in **Subscription:**, check the other terminal, keep the default (**All
   subscriptions** still checks Terminal), click **OK**.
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
- **Installing…**, then **Plugin installed**; `<vscode-ext>/agentstoolkit.agents-toolkit-launcher-<version>/` exists.

### LCH-08 · A new agent in VS Code's terminal
`P1` · `agent` `config`

**Needs:** LCH-07.

1. Check **Visual Studio Code**, **OK**, **New agent**. Then `/exit` in the agent.

**Expect:**
- VS Code opens the folder (or brings its window forward) and a terminal tab **Claude** runs the agent;
  the backend's log has `ide: launch <id> opened in vscode`; after `/exit` the tab closes.

### LCH-09 · The JetBrains plugin from the page
`P1` · `system`

1. Click **Install Plugin** next to the JetBrains IDE.

**Expect:**
- **Plugin installed** and "Restart <IDE> to load the plugin."; `<jb-plugins>/agents-toolkit-launcher/lib/agents-toolkit-launcher.jar`
  exists; after a restart the IDE lists **Agents Toolkit Launcher** under **Settings › Plugins › Installed**.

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

1. Quit the app. `sqlite3 ~/Library/Application\ Support/AgentsToolkit/settings.db "update general_settings set launch_app = 'alacritty'"`
   on a Mac without Alacritty. Start the app; **New agent**.

**Expect:**
- An alert says Alacritty is not on this Mac any more, with **Open Settings** to **Launch › Method**; nothing opens.

### LCH-14 · A resume follows the subscription's method
`P2` · `agent`

1. With a subscription set to VS Code, **Resume** one of its finished sessions in **Recent**.

**Expect:**
- The session resumes in VS Code's terminal.

### LCH-15 · An IDE's restart starts no agent again
`P1` · `agent`

**Needs:** an agent started in VS Code (and the JetBrains IDE) (LCH-08 / LCH-10) and still running; for the second part a tab restored by the
1.0.0 plugin, when one is around.

1. Quit VS Code (and the JetBrains IDE) with the agent's tab open. Start VS Code (and the JetBrains IDE) again on the same folder.
2. If an older VS Code (and the JetBrains IDE) restored a tab of an earlier launch: look at that tab.

**Expect:**
- No terminal tab of the earlier launch comes back, and no new agent starts (the card lists no new session;
  `<data>/ide/launches/` is empty).
- A restored tab of an earlier launch prints that it was restored by the IDE and that there is nothing to start, and
  closes; `logs/cli-*.log` has that line, and no agent runs in it.

### LCH-16 · Stop closes the whole window
`P2` · `agent` `config`

**Needs:** an agent in VS Code with the plugin 2.1.0 (LCH-08 / LCH-10).

1. On the page choose **Close the whole window** in **When Stop stops an agent:** (over the table), **OK**.
2. Click **Stop** on the agent's session in the card, confirm.
3. Choose **Close its tab** again, **OK**; start an agent in VS Code and stop it.

**Expect:**
- Step 2: the agent ends and the window that held it closes (VS Code's window); `general_settings.stop_action`
  is `closeWindow`.
- Step 3: only the agent's tab closes; the window stays.

### LCH-17 · An agent opens a session of another agent
`P2` · `agent` `config`

**Before:** Claude Code and Codex signed in; a project folder both have been started in.

1. On Agents › MCP server press "+": a token **Work** that may open sessions, with the Claude subscription ticked; **Add**,
   **OK**. There was no token before. The box for the skill was ticked: the subscription's skills now have the folder
   `agents-toolkit`.
2. Start Claude Code from the tray and ask: "Hand over to a new Codex session in this folder: list the three largest
   files, change nothing." Allow the tool `open_session`.
   - A Codex session opens in the subscription's launch method; within seconds the prompt stands in its input and is
     not sent. Claude Code says so.
3. Repeat with Codex's update menu or folder question on the screen: the prompt appears once after the question is
   answered.
4. Allow the token to run agents without a terminal too, **OK**, start a new Claude Code session and ask for a second
   opinion by Codex. Allow `run_headless`: no window opens and the answer comes back into the conversation.
5. Delete the token, **OK**. The running session's next call is refused with a word on the deleted token; a new session
   has no tools of `agents-toolkit`, and the entry and the skill are gone from the agent's folder.

### LCH-18 · A run without a terminal on the card
`P2` · `agent` `config`

**Before:** LCH-17's step 4 done.

1. Ask Claude Code for something longer by Codex ("review this repository") and allow `run_headless`. Open the card.
2. Click the row's text.
3. Click **Stop** on the row, confirm.

**Expect:**
- Step 1: a row with the prompt's first line as its title, busy, its details ending in **no terminal**; it has no
  **Go to window** button.
- Step 2: nothing happens.
- Step 3: the row goes and Claude Code says that the run was stopped.

### LCH-19 · A prompt that did not get into the input
`P2` · `agent`

**Before:** LCH-17's step 1 done; a folder Claude Code has never been started in.

1. Ask an agent to open a Claude Code session in that folder. When it asks whether to trust the folder, close the
   terminal.
2. In the dialog that comes click **Copy prompt** and paste into an editor.

**Expect:**
- The dialog **The prompt is not in the session** names the agent and the folder.
- The whole prompt is pasted, line breaks included. **Cancel** leaves the clipboard alone.

### LCH-20 · An agent that may send starts the work in an open terminal
`P2` · `agent` `config`

**Before:** Claude Code and Codex signed in; a project folder both have been started in.

1. On Agents › MCP server make a token that may open sessions **and send the prompt without you**, for the Claude
   subscription; **OK**.
2. Start Claude Code from the tray and ask: "Open a Codex session in this folder and start it at once: list the three
   largest files, change nothing." Allow the tool `open_session`.
3. Repeat in a folder Codex has not been started in, or while its hooks or its update wait for an answer: look at the
   question for ten seconds, then answer it.

**Expect:**
- Step 2: a terminal opens with Codex; the prompt shows in its input and about three seconds later Codex works on it.
  Claude Code says that the prompt was sent.
- Step 3: nothing presses Enter on the question. After the answer the prompt is sent, once.

### LCH-21 · Each subscription has the rights of its own token
`P2` · `config`

1. On Agents › MCP server make a token for a Claude subscription that may open sessions, and another one for a Codex
   subscription that may only run agents without a terminal, without the skill; **Apply**.
2. Select a token, press **Copy the token**, then **Copy JSON**, and paste each into an editor.
3. Open the second token and tick the Claude subscription too; **Done**, **OK**.
4. Look at `agents-toolkit` in the settings and among the skills of both subscriptions and of a third one.
5. Put a `SKILL.md` of your own into `skills/agents-toolkit` of the third one, then tick that subscription and the skill
   in a token; **OK**. Delete the token; **OK**.

**Expect:**
- Step 1: before **Apply** the copy buttons are grey for a new token.
- Step 2: the first is `atk_` and 43 characters, the second an `mcpServers` entry with it in `env`. The clipboard's
  history does not hold them where the system's one follows the mark (Windows: Win+V).
- Step 3: the sheet says next to the Claude subscription which token it has now; afterwards the first token's row says
  **none**.
- Step 4: both entries have the second token and `--headless` only; the third subscription has no entry. The Claude
  subscription had the skill until step 3 and has it no more, the others never had it.
- Step 5: your own skill is as you left it, before and after.
