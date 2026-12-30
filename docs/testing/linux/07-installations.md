# Installations

Settings › Agents › Installations: every install of Claude Code, Codex and the Antigravity CLI the scan finds, the install
the tray starts, installing an agent that is missing, removing an install, switching an install to another version, the Antigravity CLI's
binary swap, and freezing updates. The settings around it (draft, search) are in [06-settings.md](06-settings.md); the
`agents-toolkit-cli switch`, `install`, `uninstall` and `versions` arguments are checked in [09-cli.md](09-cli.md).

Installs, version switches and freezes change the agents on this machine: their cases are `system`, and most also
`net`. Before them, write down each agent's version and freeze state (`<cli> versions`) so they can be put back at the
end.

## The page

### VER-01 · Installs of the selected agent
`P1` · `safe`

**Needs:** three agents.

1. Open the settings, **Agents › Installations**. Pick each agent in the **Agent:** select.

**Expect:**
- The select always lists Claude, Codex and Antigravity; an agent without any install reads `<Agent> (not installed)`,
  for example `Codex (not installed)` (VER-36). It starts on the default agent when that one is installed, else on the
  first installed one.
- **Found on this computer:** is a table with **Tray**, **Installed with**, **Version**, **Path**; exactly one row's radio is checked.
- The install a terminal runs carries the **PATH** tag; the help reads "The tray starts the marked install; PATH marks the
  one a terminal runs."
- Over it: **Install…** (greyed: the agent is installed), **Switch version…** and **Uninstall…** for the selected row,
  each opening a sheet over the settings; under it **Updates** with **Freeze updates**. Nothing else is under the table:
  the page needs no scrolling at the window's first size.

### VER-02 · Every install method is told apart
`P2` · `safe`

**Needs:** a note of how each agent was installed on this machine.

1. Read the table for each agent.

**Expect:**
- Each install appears once, under its method:
  - Claude Code: **native installer** `~/.local/bin/claude` (a link into `~/.local/share/claude/versions`); **npm**;
    **system package** `/usr/bin/claude` (apt, dnf or apk); **Homebrew** on Linux; **old local install** `~/.claude/local/claude`.
  - Codex: **standalone installer** `~/.local/bin/codex`; **npm**; **bun** `~/.bun/bin/codex`; **Homebrew** (cask `codex`).
  - Antigravity CLI: **install script** `~/.local/bin/agy`; **Homebrew** (cask `antigravity-cli`).
  - Anything else PATH runs for `claude`, `codex` or `agy` is **other**.
- Each version equals what the install itself reports (`<executable> --version`).
- The same list is in `<data>/logs/backend-*.log` as `versions: …` lines written at start.

### VER-03 · An agent with a data folder but no executable
`P3` · `system`

**Needs:** Codex's executable renamed away (keep `<home>/.codex`); app restarted.

1. Open **Installations**, pick **Codex**.

**Expect:**
- The select lists `Codex (not installed)`; the table area says **Not installed**; **Switch version…** and
  **Uninstall…** are greyed and **Install…** is enabled (VER-36). The card keeps the Codex tile (its data folder
  exists).
- Put the executable back afterwards.

### VER-04 · The page scans again by itself and on ↻
`P2` · `net`

1. Open **Installations**. Note the time after **checked** in the line under the version select.
2. Click ↻ (**Scan again and reload the versions**).

**Expect:**
- The line shows **Loading the versions…**, then a new **checked HH:MM**, even within the hour.
- While the page is open the table follows changes made elsewhere within about 10 s (seen in VER-19).

### VER-05 · The tray's install is drafted and used by new agents
`P1` · `config` `agent`

**Needs:** two installs of Claude Code (for example native and npm).

1. Check the **Tray** radio of the install that is not checked. Look at **Apply**. Click **OK**.
2. In the card click **New agent** on a Claude tile. Look at the new process.

**Expect:**
- The radio drafts the choice (Apply enabled); checking the saved one again clears it.
- `agent_versions` has a row for `claude` with `install` = that path (`sqlite3 <data>/settings.db "select * from agent_versions"`).
- The new agent runs from that path (`ps -o args= -p <pid>`).

### VER-06 · A chosen install that is gone falls back
`P3` · `system` `agent`

**Needs:** VER-05 done; the chosen executable renamed away.

1. Click **New agent** on a Claude tile.

**Expect:**
- The agent starts from the install the tray finds by itself; nothing in `agent_versions` changes.
- Put the executable back afterwards.

### VER-07 · A click on a row selects it for a switch only
`P2` · `safe`

**Needs:** two installs of one agent.

1. Click the path of the row whose radio is not checked (not the radio).

**Expect:**
- The row gets the selection fill; the radio stays where it was; Apply stays greyed out.
- The version select and the line under it now belong to that install (its version marked **(installed)**).

## Installing an agent that is missing

### VER-36 · An agent without installs offers its install methods
`P1` · `safe`

**Needs:** an agent with no install on this machine: the **Agent:** select shows it as `<Agent> (not installed)`.
Where all three are installed, run the case on a scratch user or VM without one, or in VER-03's state (Codex's
executable moved away), and record which agent was used.

1. Open the settings, **Agents › Installations**. Open the **Agent:** select; pick the agent marked
   `(not installed)`.
2. Read the page. Click **Install…** over the table. Open the **Install with:** select; pick each method in turn and
   read the line under it. Press **Cancel**.
3. Pick an installed agent, then the missing one again, and click **Install…**.

**Expect:**
- The table area says **Not installed**; **Switch version…** and **Uninstall…** are greyed and **Install…** is enabled.
  **Install…** opens a sheet `Install <Agent>` with the steps **Method** and **Install**: **Install with:**, a select
  of methods, the line `Opens a terminal running: <command>`, and the accent **Install**. **Updates** stays on the page.
- The methods, in this order, the agent's own installer first and marked `(recommended)`; the select starts on it:
  - Claude: **native installer (recommended)**, **npm**.
  - Codex: **standalone installer (recommended)**, **npm**.
  - Antigravity: **install script (recommended)** only.
  - Homebrew is not offered on Linux, though a Homebrew install is found (VER-02).
- The line names the exact command, tools by their full path:
  - Claude's native installer: `/bin/sh -c 'curl -fsSL https://claude.ai/install.sh | bash'`
  - Codex's standalone installer: `/bin/sh -c 'curl -fsSL https://chatgpt.com/codex/install.sh | sh'`
  - Antigravity's install script: `/bin/sh -c 'curl -fsSL https://antigravity.google/cli/install.sh | bash'`
    (the three need `curl` and `bash` or `sh` found)
  - npm: `<npm> install --global @anthropic-ai/claude-code` (Codex: `@openai/codex`)
- **Install** is enabled while the line shows a command. Picking a method drafts nothing: **Apply** stays greyed out.
- Step 3: an installed agent shows its table with **Install…** greyed; back on the missing agent the sheet opens on the
  recommended method.

### VER-37 · A method whose tool is missing cannot run
`P2` · `safe`

**Needs:** VER-36's agent without installs, and a method whose tool this machine lacks: **npm** without Node.js, or
the own installer on a system without `curl`. Record the case as `blocked` where every tool is present; do not
uninstall a tool for it.

1. On **Agents › Installations**, pick the agent without installs, click **Install…**; in **Install with:** pick that
   method.
2. Pick the recommended method again.

**Expect:**
- Step 1: the line reads `npm was not found.` (or `curl was not found.`) instead of a command; **Install** is
  greyed out.
- Step 2: the command line comes back and **Install** is enabled again (unless the recommended method lacks a tool
  too).

### VER-38 · "Install…" installs the agent, and the sheet, the page and the card pick it up
`P2` · `system` `net`

**Needs:** VER-36's agent without installs; the person's OK to install it. Prefer a scratch user or a VM snapshot. Write
down what gets installed (agent, method, the path the terminal reports) so it can be removed afterwards.

1. Pick the agent; click **Install…**; keep its recommended method; read the line; click **Install**.
2. Read the terminal. Let the installer finish; the person answers any question it asks. Read its last lines; press
   Enter.
3. Look at the sheet without closing it, then **Close** it and look at the page. Then open the card, again within a
   minute if needed.
4. Remove what was installed the way its documentation says, or roll the VM back.

**Expect:**
- Step 1: a new terminal window (`xdg-terminal-exec`, `$TERMINAL`, the Terminal emulator of Settings → Launch → Terminal or a known terminal, as
  for **Switch…**) opens in `<home>`, running
  `<install>/agents-toolkit-cli install --agent <claude|codex|antigravity> --method <native|standalone|script>` directly;
  `<data>/logs/backend-*.log` has `install: <agent> with <method>`.
- It prints `Agents Toolkit: installing <Agent> (<method name>)` (for example
  `Agents Toolkit: installing Claude (native installer)`), then `> <the command the page showed>`, then the
  installer's own output, questions and progress, in sight (an installer that exits with an error adds
  `<program> exited with code <n>.`).
- Then `Done: <Agent> <version> at <path>. The tray shows it within a minute.`, or, where the agent landed in a folder
  the scan does not see yet, `No install of <Agent> was found yet. If the installer asked to open a new terminal or to
  add a folder to PATH, do that; the tray looks again by itself.`; then `Press Enter to close this window.`
  `<data>/logs/cli-*.log` holds the same lines under `AgentsToolkit.Cli.Commands.InstallCommand` (the installer's own
  output aside), e.g. `INF AgentsToolkit.Cli.Commands.InstallCommand: Done: <Agent> <version> at <path>. …`.
- Step 3: the sheet's **Install** step reads, with a spinner, `A terminal is installing it. The table shows it once
  the scan finds it.`, then within about 5 s of the install `<Agent> <version> is installed.` After **Close** the page
  shows the new install in the table, the select no longer marks the agent `(not installed)`, **Switch version…** and
  **Uninstall…** are enabled and **Install…** is greyed.
- Within a minute the card offers the agent: its main tile, signed in or not (SUB-22); a card that showed **No coding agents installed** shows its launch line and tiles again (CARD-35).

### VER-39 · Each install says what "Uninstall…" would do
`P1` · `safe`

**Needs:** at least one agent with an install (the **three agents** fixture shows more kinds).

1. Open **Agents › Installations**. For each agent, click each row of the table (a click selects the row), click
   **Uninstall…**, read the sheet and press **Cancel**.

**Expect:**
- The sheet `Uninstall <Agent>?` reads `<Agent> at <path> is removed in a terminal. Its settings, sign-ins and sessions
  stay.`, then a line for the selected row:
  - the agent's own installer: `Uninstalling the selected install removes: <paths>`: Claude Code's native installer
    `<home>/.local/bin/claude, <home>/.local/share/claude` (`$XDG_DATA_HOME/claude` when it is set); Codex's standalone installer `<home>/.codex/packages/standalone, <home>/.local/bin/codex`; the Antigravity CLI's install script `<home>/.local/bin/agy`;
  - a package manager: `Uninstalling the selected install opens a terminal running: <command>`: `npm uninstall --global --prefix <its prefix> <package>` for npm, `bun remove
    --global <package>` for bun;
  - a distribution package (apt, dnf, apk): `The selected install belongs to the system's package manager; remove it
    there.`; an unknown binary on PATH: `The tray does not know how the selected install got here, so it cannot remove
    it.`; a package manager that is not found: `<tool> was not found.`; **Uninstall** is disabled for these.
- An agent without installs has **Uninstall…** greyed (VER-36).

### VER-40 · "Uninstall…" removes the selected install after its sheet asks
`P2` · `system`

**Needs:** an install that may go: best the one VER-38 installed, else a scratch user or a VM snapshot; the person's OK.
Write down the agent's settings folder (for example `<home>/.claude`, `<home>/.codex`) to check it stays.

1. Select the install's row; click **Uninstall…**; read the sheet; press **Cancel**.
2. Click **Uninstall…** again; press **Uninstall**.
3. Read the terminal; press Enter.
4. Look at the page without closing the settings; open the card within a minute.

**Expect:**
- Step 1: the sheet `Uninstall <Agent>?` over the settings window with `<Agent> at <path> is removed in a terminal.
  Its settings, sign-ins and sessions stay.`, VER-39's line and **Uninstall** / **Cancel**; Cancel starts nothing. No
  other question follows.
- Step 2: a new terminal window opens in `<home>`, running `agents-toolkit-cli uninstall --agent <agent> --install <path>`; `<data>/logs/app-*.log` has
  `uninstall: <agent> <Method> <path>` (the method as in `versions`: `Native`, `Npm`…).
- It prints `Agents Toolkit: uninstalling <Agent> <version> (<method name>)` and the path, then either `> <command>` and the
  package manager's own output, or `Removed <path>` for each path the line named (`Already gone: <path>` for one that
  was not there); then `Done: <Agent> is no longer installed at <path>.` and `Press Enter to close this window.`
  `<data>/logs/cli-*.log` holds the same lines under `AgentsToolkit.Cli.Commands.UninstallCommand` (the package manager's
  output aside), e.g. `INF AgentsToolkit.Cli.Commands.UninstallCommand: Done: <Agent> is no longer installed at <path>.`
- Step 4: the sheet reads `<Agent> at <path> is removed.` once the scan no longer finds it; within about 5 s the row
  is gone from the table; with no install left the select marks the agent `(not installed)` and **Install…** is
  enabled. The settings folder written down is still there, and so is
  the agent's sign-in (a new install starts signed in). Within a minute the card drops the agent; with no agent left
  it shows **No coding agents installed** (CARD-35).

## The version list

### VER-08 · Where the list stands
`P2` · `net`

1. Open **Installations** for each agent, click **Switch version…** and read the line under the version select.

**Expect:**
- While loading: **Loading the versions…**; then for Claude Code `latest X · stable Y · checked HH:MM`, for the others
  `latest X · checked HH:MM` (the parts a feed gives).

### VER-09 · The versions offered
`P2` · `net`

1. In **Switch version…** open the version select for Claude Code, then for the Antigravity CLI.

**Expect:**
- Newest first; the selected install's own version reads `X (installed)`; versions kept on disk (Claude's native
  `versions` folder, Codex's standalone `releases`, the tray's Antigravity backups) read `X (on disk)`.
- For the Antigravity CLI the list holds the manifest's latest build and builds the tray has seen before (no winget-pkgs here).
- A long list scrolls and opens where there is more room.

### VER-10 · The list is kept an hour
`P3` · `net`

1. Open **Installations**, note **checked HH:MM**. Close the settings and open them again within the hour.

**Expect:**
- The list shows at once with the same time (no **Loading the versions…**); `<data>/versions/feeds.json` holds it.
- After an hour, or after ↻, it is fetched again.

### VER-11 · A feed that fails
`P3` · `system`

**Needs:** the network off (the person turns it off).

1. Click ↻.

**Expect:**
- The line reads `Could not load the versions: <error>`; the versions on disk and the installed one are still offered.
- With the network back the list loads again (it retries after a minute, or at once on ↻).

## What a switch would do

### VER-12 · The line names the exact command
`P1` · `safe`

1. For each install that has another version to go to, select it, click **Switch version…** and pick a version that
   is not **(installed)**.

**Expect:**
- **Switch** is enabled and the line reads `Opens a terminal running: <command>`, with tools by their full path:
  - native installer: `<executable> install <version>`
  - npm: `<npm> install --global --prefix <prefix> <package>@<version>`, the prefix being the folder above the install's `bin`
  - bun: `<bun> add --global @openai/codex@<version>`
  - Codex standalone: `/bin/sh -c 'curl -fsSL https://chatgpt.com/codex/install.sh | sh -s -- --release <version>'`
- Picking the **(installed)** version greys **Switch** out and empties the line.

### VER-13 · The Antigravity CLI's script install says it swaps the binary
`P2` · `safe`

1. Select the **install script** row of the Antigravity CLI, click **Switch version…**, pick another version.

**Expect:**
- The line says the tray downloads the build, checks its hash and replaces `<the agy path>`, keeping the old binary.

### VER-14 · An install of unknown origin cannot be switched
`P3` · `system`

**Needs:** a copy of an agent's executable in a folder early on PATH, outside every install folder; app restarted.

1. Select its **other** row, click **Switch version…**, open the version select.

**Expect:**
- The line reads "The tray does not know how this install got here, so it cannot change its version."; **Switch** is greyed out.
- Remove the copy afterwards.

### VER-15 · Homebrew keeps only the newest version
`P2` · `safe`

**Needs:** an agent installed with Homebrew.

1. Select the **Homebrew** row, pick another version.

**Expect:**
- The line reads "Homebrew keeps only the newest version of a cask: update it with brew, or install the agent another way
  to pick a version."; **Switch…** is greyed out.

### VER-16 · A system package is the package manager's
`P2` · `safe`

**Needs:** Claude Code installed as a system package (`/usr/bin/claude` from apt, dnf or apk).

1. Select the **system package** row, pick another version.

**Expect:**
- The line reads "This install belongs to the system's package manager: pick its version there."; **Switch…** is greyed out.

### VER-17 · The tool a switch needs is missing
`P3` · `system`

**Needs:** an npm install of an agent whose `npm` is gone from the machine (Node.js removed after `npm install --global`;
the tray also looks beside the install, on PATH and in npm's usual folders); app restarted.

1. Select the npm row, click **Switch version…**, pick another version.

**Expect:**
- The line reads `npm was not found.`; **Switch** is greyed out.

### VER-18 · Who updates the install
`P3` · `safe`

1. Look at the line under **Updates** for each agent's tray install, then pick another version for a Claude native
   install in **Switch version…** and close the sheet.

**Expect:**
- An install a package manager owns (Homebrew, system package) reads
  `<method> updates this install only when you run it.`
- Codex installs and **other** read "This install never updates itself."
- Codex adds `App-server daemon <version>` when `<home>/.codex/packages/app-server-daemon` is installed.
- A Claude Code install not owned by a package manager, or the Antigravity script install, adds while not frozen and once
  another version is picked: "Its updates are on: it may update itself again after a switch."

## Switching

### VER-19 · Switch an npm install
`P1` · `system` `net`

**Needs:** Codex installed with npm; the person's OK to move it one version and back.

1. Select the npm row, click **Switch version…**, pick the version above or below the installed one, click **Switch**.
2. Read the terminal. Press Enter. Look at the sheet, close it and look at the page.
3. Switch back to the version noted before.

**Expect:**
- A new terminal window (`xdg-terminal-exec`, `$TERMINAL`, the Terminal emulator setting or a known terminal) opens in `<home>`, running
  `agents-toolkit-cli switch --agent codex --install <path> --to <version>`.
- It prints `Agents Toolkit: Codex (npm) <old> -> <new>`, the path, `> <the npm command>`, npm's own output, then
  `Done: Codex <new>.` and `Press Enter to close this window.`
- Without closing the settings, the sheet reads `Codex is at <new> now.` and the table shows the new version within
  about 10 s; `logs/app-*.log` has `switch: codex Npm <old> -> <new>`.

### VER-20 · A switch of a frozen agent moves its pinned version
`P3` · `system` `net`

**Needs:** Claude Code frozen (VER-25), installed natively.

1. Switch the native install to another version (**Switch version…**), then back.

**Expect:**
- `agent_versions.pinned` for `claude` follows each target version; no drift warning appears.

### VER-21 · The Antigravity CLI moves to another build
`P2` · `system` `net`

**Needs:** the Antigravity CLI from its install script; a version to go to that the list offers and that is not **(on disk)**.

1. Select the script row, click **Switch version…**, pick that version, **Switch**. Read the terminal, press Enter.

**Expect:**
- The terminal prints `> download <url>`, progress in MB, `<hash kind> checked.`, `Replacing <path>`, then `Done: Antigravity <version>.`
  (while its updates are not frozen, then also `Its updates are not frozen: it may update itself again. Freeze them on
  the tray's versions page.`) and `Press Enter to close this window.`
- The replaced binary is kept as `<data>/versions/antigravity/<old version>/ agy`; the download is gone from `<data>/versions/staging`.
- The table shows the new version; the old one is offered as `X (on disk)`.

### VER-22 · Going back uses the kept binary
`P2` · `system`

**Needs:** VER-21 done.

1. Click **Switch version…**, pick the version marked **(on disk)**, **Switch**.

**Expect:**
- The terminal prints `Using the copy of <version> kept by the tray.` and no download; the install is back at that version.

### VER-23 · Five kept binaries at most
`P3` · `system` `net`

**Needs:** time and disk space (over 200 MB per build); the person's OK.

1. Switch the script install through six different versions.

**Expect:**
- `<data>/versions/antigravity` keeps the five newest versions only.

### VER-24 · A build no source has
`P3` · `system` `net`

**Needs:** a version in the list that is neither **(on disk)** nor known to a source (any version but the manifest's latest and builds seen before).

1. Click **Switch version…**, pick it, **Switch**.

**Expect:**
- The terminal prints `No download of the Antigravity CLI <version> is known for this system.`; the binary is untouched.

## Freezing updates

### VER-25 · Freeze Claude Code
`P2` · `system`

1. Pick **Claude Code**. Read the line under **Freeze updates**. Tick it; look at **Apply**. Click **OK**.

**Expect:**
- The line reads `Writes DISABLE_AUTOUPDATER=1 into <home>/.claude/settings.json; switching versions keeps working.`
- The tick is drafted (Apply enabled) and written on OK: `settings.json` has `"env": {"DISABLE_AUTOUPDATER": "1"}`, the rest
  of the file as before, and a backup `settings.json.bak-agents-toolkit-<yyyyMMdd-HHmmss>` (at most one a day).
- `agent_versions.pinned` for `claude` = the tray install's version; `app-*.log` has `versions: claude updates frozen at <version>`.

### VER-26 · Thaw Claude Code
`P2` · `system`

**Needs:** VER-25 done.

1. Untick **Freeze updates**, **OK**.

**Expect:**
- `DISABLE_AUTOUPDATER` is gone from `settings.json` (other `env` keys stay); `versions.claude.pinned` is gone; `app-*.log`
  has `versions: claude updates thawed`.

### VER-27 · Freeze Codex in every Codex folder
`P2` · `system`

**Needs:** a second Codex subscription.

1. Pick **Codex**, read the line, tick **Freeze updates**, **OK**. Rest the pointer on the line. Then thaw it the same way.

**Expect:**
- The line reads `Turns off the update check in config.toml of every Codex folder (<n>) and the app-server daemon's own
  updater.`, `<n>` counting the Codex folders; the tip lists the files.
- After OK, `config.toml` of `<home>/.codex` and of `<data>/codex/<id>` each has the top-level line
  `check_for_update_on_startup = false` (comments and the rest unchanged); where `packages/app-server-daemon` exists,
  `app-server-daemon/settings.json` has `"updater": {"autoUpdateEnabled": false}`.
- Thawing removes those lines and switches.

### VER-28 · Freeze the Antigravity CLI in the user environment
`P2` · `system`

1. Pick **Antigravity CLI**, read the line, tick **Freeze updates**, **OK**. Check the place it names. Then thaw it.

**Expect:**
- The line names `~/.config/environment.d/agents-tray.conf` (under `$XDG_CONFIG_HOME` when it is set). After OK the
  file holds `AGY_CLI_DISABLE_AUTO_UPDATE=true`; the next login's session sees it.
- Thawing removes the line, and the file when nothing else is left in it.
- `versions.antigravity.pinned` is set on freeze and removed on thaw.

### VER-29 · A frozen Antigravity CLI started from the tray gets the variable
`P3` · `system` `agent`

**Needs:** VER-28 frozen; the app started before the freeze (its own environment lacks the variable).

1. Start a new agent on an Antigravity tile. Read the agy process's environment.

**Expect:**
- `AGY_CLI_DISABLE_AUTO_UPDATE=true` is in it (`tr '\0' '\n' < /proc/<pid>/environ`).

### VER-30 · The page stays responsive while a freeze is written
`P2` · `system`

1. Pick **Antigravity CLI**, tick **Freeze updates**, click **Apply**, and right away click elsewhere on the page.
2. Within two seconds click **Freeze updates** once more; then **Cancel**.

**Expect:**
- The check box shows frozen at once and the page takes clicks while the write runs.
- The second click drafts a thaw (Apply enabled) instead of freezing again; after Cancel the agent stays frozen.
- Thaw it afterwards.

### VER-31 · Nothing to freeze yet
`P3` · `system`

**Needs:** Codex installed but `<home>/.codex` renamed away and no other Codex subscription; app restarted.

1. Pick **Codex**.

**Expect:**
- **Freeze updates** is greyed out; the line reads "There is nothing to freeze yet: the agent has no folder of its own."
- Put the folder back afterwards.

### VER-32 · The freeze is read back from the files
`P3` · `system`

**Needs:** Claude Code frozen.

1. With the page open, delete `DISABLE_AUTOUPDATER` from `<home>/.claude/settings.json` by hand.

**Expect:**
- Within about 5 s **Freeze updates** is unticked; nothing writes the key back.

### VER-33 · A frozen agent that moved on anyway
`P2` · `system` `net`

**Needs:** Codex frozen while at version A (installed with npm).

1. In a terminal of your own move it to version B (`npm install --global @openai/codex@<B>`). Watch the page.
2. Click **Keep B**. Then freeze at A again, repeat step 1, and click **Switch back to A**.

**Expect:**
- The page warns `Frozen at A, but B is installed now.` with **Switch back to A** and **Keep B**.
- **Keep B** saves at once (no OK needed): `versions.codex.pinned` = B, the warning goes.
- **Switch back to A** opens the switch terminal to A (as in VER-19).

## The CLI agrees

### VER-34 · `agents-toolkit-cli versions` prints what the page shows
`P2` · `safe`

1. Run `<cli> versions`. Compare with the page for each agent.

**Expect:**
- Per agent (`Claude`, `Codex`, `Antigravity`): `<name>: updates frozen|on (<places>)`, the daemon line for Codex when
  present, then each install as `<Method> <version> <path>` (methods as `Native`, `Npm`, `Standalone`, `Script`…) with `[tray]` on the page's radio row, `[PATH]` on the PATH row and `kept: …` for versions on disk.
- An agent without installs prints `not installed`.

### VER-35 · Versions are asked only once per binary
`P3` · `safe`

**Needs:** the Antigravity CLI from its install script.

1. Open **Installations** twice, a minute apart. Look at `<data>/versions/probes.json` and its modification time.

**Expect:**
- The file holds the script install's version; the second opening does not rewrite it (the binary is unchanged).
