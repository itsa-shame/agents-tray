# Launch configurations

Settings › Agents › Configurations: named sets of flags and environment variables per agent, the agent's default, each
subscription's own choice, the variables the tray sets itself, and the launches that use them (new agents and resumes;
sign-ins never). The settings around it (draft, search) are in [06-settings.md](06-settings.md); tiles and their other
menu entries in [04-subscriptions.md](04-subscriptions.md); `agents-toolkit-cli run --config` arguments in [09-cli.md](09-cli.md).

To read an agent's command line and environment: Task Manager › Details with the **Command line** column, or
Process Explorer › Properties › Environment.
Stop every agent a case starts with its own exit (`/exit`, `/quit`) before the next case.

## The page

### CFG-01 · What the page shows
`P1` · `safe`

**Needs:** three agents.

1. Open the settings, **Agents › Configurations**. Pick each agent in the **Agent:** select.
2. Pick a subscription in the **Subscription:** select.

**Expect:**
- **Configurations:** is a table with **Default** (a radio), **Name**, **Arguments**; its first row is **No configuration**.
- Over it: "+" (**Add a configuration**), − (**Remove the configuration**), the copy button (**Copy the configuration**)
  and ✎ (**Edit the configuration**); the last three are greyed out while **No configuration** is selected.
- Under it the help ("The radio marks the agent's default… no tokens here."). Nothing on the page needs scrolling at the
  window's first size.
- **Subscription:** holds **All subscriptions** and the agent's subscriptions of this computer. With one picked, the table
  starts with `Agent default (…)`, its radio column reads **Chosen**, and the help says that the subscription can start
  with a configuration of its own.
- A configuration is edited in its sheet over the settings (✎ or a double click on its row): the steps **Name**,
  **Flags**, **Variables**, **Check**, each of them a click away; **Done** closes it, **Cancel** and Esc take back
  what it changed.

### CFG-02 · Ready-made configurations, none of them the default
`P1` · `safe`

**Needs:** clean data (or no rows in `launch_agents`: `sqlite3 "$env:LOCALAPPDATA\AgentsToolkit\settings.db" "select * from launch_agents"`; `winget install SQLite.SQLite` once).

1. Read the table for each agent.

**Expect:**
- Claude: Plan, Accept edits, Auto, Remote Control, Opus, max effort, Worktree, Safe mode, Debug,
  Skip permissions (sandbox) — arguments such as `--permission-mode plan`, `--remote-control`, `--model opus --effort max`, `--verbose --debug`.
- Codex: Read-only, Workspace write, Auto review, Web search, Keep scrollback, Full access (sandboxed machine).
- Antigravity: Plan, Accept edits, Auto, Sandbox, Remote Control, Max effort, Skip permissions.
- **No configuration** has the checked radio for every agent.

### CFG-03 · The presets change no launch until one is picked
`P2` · `agent`

**Needs:** CFG-02's state.

1. In the card select the Claude main tile, click **New agent**. Read the agent's command line.

**Expect:**
- The terminal's command ends without `--config`; the agent runs as plain `claude` with no flags from a preset.
- The launch line reads `Claude · Main` (no configuration part).

### CFG-04 · An emptied list stays empty
`P2` · `config`

1. For **Codex** select each configuration and click − until only **No configuration** is left. Click **OK**.
2. Quit the app (tray menu → **Exit**) and start it again. Open the page for Codex.

**Expect:**
- `launch_configs` has no row for `codex`, while `launch_agents` still has the `codex` row (an agent emptied by the user keeps it).
- After the restart Codex still has no configurations; the presets do not come back. Claude's and Antigravity's are untouched.

### CFG-05 · A new empty configuration
`P2` · `config`

1. Click "+". Read the sheet; press **Cancel**.
2. Click "+" again, keep **Empty configuration** and press **Next** until **Check**, then **Add**.

**Expect:**
- A sheet **New configuration** opens with the steps **Start**, **Flags**, **Variables**, **Check**, walked with
  **Back** and **Next**. **Start** lists **Empty configuration** (checked) and the agent's presets, and **Name:**
  holds `Configuration <n>`. **Flags** and **Variables** are empty tables; **Check** reads `Starts: claude` (or
  `codex`, `agy`) and lists what the tray sets itself (CFG-23).
- After **Cancel** the table is as it was and **Apply** stays greyed out.
- After **Add** the sheet closes; a row `Configuration <n>` is added and selected.
- Apply is enabled; **OK** writes it to `launch_configs` (`agent`, `config_id` made from the name: `configuration-<n>`, `position`, `name`).

### CFG-06 · A copy of a preset
`P2` · `config`

1. Click "+" and read **Start**. Pick **Plan**, press **Next** to **Flags**, then go to **Check** and press **Add**.
2. Do it again.

**Expect:**
- **Start** lists **Empty configuration**, then each preset as `<name>  ·  <its arguments>`.
- Picking **Plan** names it `Plan` (or `Plan (2)` when a Plan exists) and **Flags** holds `--permission-mode plan`;
  the second time it is `Plan (2)` / `Plan (3)`.

### CFG-07 · Copy and remove
`P2` · `config`

**Needs:** a configuration with a flag and a variable.

1. Select it, click the copy button. Then select the copy and click −.

**Expect:**
- The copy is named `<name> (<n>)`, selected, with the same flags and variables.
- − removes the selected configuration only; nothing is saved before **OK** / **Apply**.

### CFG-08 · Renaming in place
`P2` · `config`

1. Double-click a configuration's row. Type into **Name:** a new name, letter by letter; try to type more than 40
   characters. Press **Done**.

**Expect:**
- The sheet's title and the row's name under it follow each letter, and the caret stays in the box.
- The box takes 40 characters at most. OK saves the name; the id stays as it was.

### CFG-09 · The agent's default
`P1` · `config`

**Needs:** Claude presets.

1. Check the radio of **Plan**. Pick Claude's main subscription in **Subscription:**, look at the table. Click **OK**. Look at the card's launch line with the Claude main tile selected.
2. Check the radio of **No configuration**, **OK**.

**Expect:**
- The subscription rows say `Agent default (Plan)`; `launch_agents.default_config_id` of `claude` is `plan`; the launch line reads `Claude · Main · Plan`.
- After step 2 `default_config_id` is NULL, the rows say `Agent default (none)`, the launch line reads `Claude · Main`.

### CFG-10 · Removing a configuration that is in use
`P3` · `config`

**Needs:** Claude's default = Plan; a Claude subscription whose own choice is Plan too.

1. Select **Plan**, click −, **OK**.

**Expect:**
- **No configuration** becomes the default; the subscription follows the agent's default again (`Agent default (none)`);
  `launch_agents.default_config_id` of `claude` is NULL and that subscription's `launch_choices` row has `config_id` `''` (none).

## Flags

### CFG-11 · Known flags with their descriptions
`P2` · `config`

1. Open a configuration's sheet (✎) on **Flags**. Open **Add flag…** for each agent and read it. Add `--model`, then
   open the list again.

**Expect:**
- Each entry is `<flag>  ·  <what it does>`: 23 for Claude, 15 for Codex, 12 for Antigravity, then **Other flag…**.
- A flag already in the configuration is no longer offered. The list is wider than the select and scrolls.

### CFG-12 · How each kind of flag takes its value
`P2` · `config`

1. On **Flags** add (Claude) `--verbose`, `--permission-mode`, `--model`, `--remote-control`. Pick `acceptEdits` for the
   first choice, type `sonnet` for `--model`. Leave `--remote-control` empty and read **Starts:** on **Check**; back
   on **Flags** type `review` into it and read **Check** again.

**Expect:**
- `--verbose` shows "—" (no value); `--permission-mode` a select of `acceptEdits`, `auto`, `bypassPermissions`, `manual`,
  `dontAsk`, `plan`; `--model` and `--remote-control` a text box.
- **Starts:** reads `claude --verbose --permission-mode acceptEdits --model sonnet --remote-control`, then ends in
  `--remote-control=review` (an optional value is joined with `=`).

### CFG-13 · Flags that turn safety checks off are marked
`P2` · `safe`

1. Copy the preset **Skip permissions (sandbox)** (Claude), open the copy's sheet on **Flags** and rest the pointer on its
   flag. Do the same with Codex's **Full access (sandboxed machine)**.

**Expect:**
- `--dangerously-skip-permissions` and `--dangerously-bypass-approvals-and-sandbox` are drawn in the caution colour; the tip
  ends with "(turns safety checks off)".

### CFG-14 · Order and removal of flags
`P3` · `config`

1. On a configuration's **Flags** with no flag row selected, look at − ↑ ↓ next to **Add flag…**. Select the second
   flag, click ↑, then −.

**Expect:**
- The three are greyed out without a selected row.
- ↑ moves the flag first and **Starts:** on **Check** follows; − removes only that row.

### CFG-15 · Any other flag
`P2` · `config`

1. On **Flags** choose **Other flag…**. Read the problems on **Check**. Back on **Flags** type `--foo` into its flag
   box, then `bar` into its value; read **Check** again.

**Expect:**
- A row with an editable flag `--` appears, and the problem line says `--: not a flag (it starts with - or --).`
- With `--foo` the problem goes and **Starts:** ends in `--foo`; with the value it ends in `--foo bar`.

## Environment variables

### CFG-16 · Documented and other variables
`P2` · `config`

1. Open a Claude configuration's sheet on **Variables**, open **Add variable…**, add `MCP_TIMEOUT` with `30000`. Open
   the list for a Codex and an Antigravity configuration. Choose **Other variable…**, type `MY_TOOL_FLAG` = `1`; then
   select a variable row and click −.

**Expect:**
- Claude offers `ANTHROPIC_MODEL`, `CLAUDE_CODE_SUBAGENT_MODEL`, `CLAUDE_CODE_MAX_OUTPUT_TOKENS`, `MAX_THINKING_TOKENS`,
  `MAX_MCP_OUTPUT_TOKENS`, `BASH_DEFAULT_TIMEOUT_MS`, `BASH_MAX_TIMEOUT_MS`, `MCP_TIMEOUT`, `DISABLE_TELEMETRY`,
  `HTTPS_PROXY` with descriptions, then **Other variable…**; Codex and Antigravity offer only **Other variable…**.
- Rows show the name and a value box; − removes the selected row; **Starts:** shows flags only.

## Problems

### CFG-17 · The name
`P2` · `safe`

**Needs:** Claude configurations `Plan` and one more.

1. Open the second one's sheet and clear **Name:**; click **Check**. Then type `plan` on **Name** and click **Check**.

**Expect:**
- With the name empty **Next** is greyed out, and **Check** shows "Give the configuration a name."; `plan` shows
  "Another configuration of this agent has this name." (case does not matter).

### CFG-18 · Flags the tray sets itself
`P2` · `safe`

1. On **Flags** add **Other flag…** rows with: Claude `--resume`, `-p`, `--continue`; Codex `--cd`, `--image`;
   Antigravity `--conversation`, `--gemini_dir`, `--prompt`. Read **Check**.

**Expect:**
- Each shows `<flag>: the tray sets this itself.` (`--resume=abc` would show `not a flag`: `=` is not part of a flag.)

### CFG-19 · Values a terminal would read
`P2` · `safe`

1. Give `--model` (Claude) in turn the values `a"b`, `a&b`, `a|b`, `a<b`, `a>b`, `a^b`, `a%b`, `a!b`, reading
   **Check** after each. Then clear it.

**Expect:**
- Each shows `--model: the value has a line break or a character the terminal reads itself (" & | < > ^ % !).`
- An empty value shows `--model needs a value.`

### CFG-20 · Variable names and values
`P2` · `safe`

1. On **Variables** add **Other variable…** rows named `1BAD`, `MY-VAR`, `path`, `CLAUDE_CODE_OAUTH_TOKEN`,
   `CODEX_HOME`, `SSH_CONNECTION`, `DISABLE_AUTOUPDATER`. Give `MY_VALUE` a value of 1100 characters, and another
   `A_AND_B` the value `a&b`. Read **Check**.

**Expect:**
- `1BAD` and `MY-VAR`: `<name>: not a variable name.`
- `path` and the tray's variables: `<name>: the tray sets this itself.` (case does not matter).
- `MY_VALUE`: `MY_VALUE: the value has a line break or is too long.`; `A_AND_B` has no problem (variables never reach a command line).

### CFG-21 · Problems do not stop saving
`P2` · `config`

1. Give a configuration the value `a&b` for `--model`, press **Done** in its sheet, click **OK**.

**Expect:**
- **Done** is not held back by the problem; the settings close and `launch_arguments.value` holds the value as typed;
  the launch refuses it (CFG-31).

## Subscriptions and the tray's own variables

### CFG-22 · A subscription's own configuration
`P2` · `config`

**Needs:** Claude default = Plan; a second Claude subscription `Work`.

1. Pick `Work` in **Subscription:**, read the table, check the radio of **Accept edits**, **Apply**.
2. Check **No configuration**, **Apply**. Then check `Agent default (Plan)`, **Apply**.

**Expect:**
- The table holds `Agent default (Plan)`, **No configuration**, then every configuration of the agent.
- `launch_choices` for `claude` / `<work id>` has `config_id` `accept-edits`, then `''`, then (`Agent default`) no row.

### CFG-23 · What the tray sets itself
`P2` · `safe`

1. Open a configuration's sheet of each agent, click **Check** and read **Set by the tray:**; rest the pointer on a row.

**Expect:**
- Every row is read-only, tagged **session only, removed after**, with a help that ends in when it is set:
  - Claude: `CLAUDE_CONFIG_DIR` `<subscription folder>` (for subscriptions besides the main one),
    `CLAUDE_CODE_ENABLE_CFC` `1` (for a subscription with a browser profile), `AGENTS_TOOLKIT_ACCOUNT`
    `<subscription>` (for every launch from the tray).
  - Codex: `CODEX_HOME` `<data>/codex/<subscription>` (for subscriptions besides the main one).
  - Antigravity: `SSH_CONNECTION` `127.0.0.1 0 127.0.0.1 22` (for subscriptions besides the main one),
    `AGY_CLI_DISABLE_AUTO_UPDATE` `true` (while updates are frozen (Installations)).
- Under them: "The tray sets these in the agent's process for that session only… A configuration cannot set them."

## In the card

### CFG-24 · A tile's "Configuration" menu
`P2` · `config`

**Needs:** Claude default = none; Claude presets.

1. Right-click the Claude main tile; open **Configuration**. Choose **Plan**.
2. Rest the pointer on the tile. Click the tile and read its details.

**Expect:**
- The submenu replaces the tile's menu: under the header row `‹ Configuration` it lists `Agent default (none)`
  (checked), **No configuration**, a separator, every configuration, a separator, **Edit configurations…**.
- Choosing **Plan** saves at once (no settings involved): `launch_choices` has the row `claude`, `main`, `plan`.
- The tile shows a sliders mark next to its name; its tip says `Configuration: Plan`; the details' configuration button reads
  **Plan**; the launch line reads `Claude · Main · Plan`.

### CFG-25 · The details button and the arrow next to "New agent"
`P2` · `config`

1. Click the configuration button in the selected tile's details. Choose **No configuration**.
2. Click the arrow next to **New agent**; open **Configuration**; choose **Edit configurations…**.

**Expect:**
- The button opens the same entries as the tile's menu; after the choice it reads **No configuration** and the tile has no mark.
- The arrow's menu holds, after the folders, the **Configuration** entries of the selected tile; **Edit configurations…**
  opens the settings on **Configurations**.

### CFG-26 · The other views
`P3` · `config`

**Needs:** a subscription with its own configuration.

1. Switch the card to **Icons**, then **List**.

**Expect:**
- Icons show no sliders mark; the list line shows the configuration's name under the subscription's name.

## Launches

### CFG-27 · A new agent starts with the configuration
`P1` · `agent` `config`

**Needs:** Claude default = a configuration with `--permission-mode plan` and the variable `MY_TOOL_FLAG=1`.

1. Select the Claude main tile, click **New agent**. Read the terminal's command and the agent's command line and environment.

**Expect:**
- The terminal runs `agents-toolkit-cli run … --config <id>`.
- The agent's command line holds `--permission-mode plan`; its environment holds `MY_TOOL_FLAG=1` and `AGENTS_TOOLKIT_ACCOUNT=main`.

### CFG-28 · Each agent gets its flags in its own place
`P2` · `agent` `config`

**Needs:** Codex default = **Web search**; Antigravity default = **Plan**; a second Antigravity subscription; finished
sessions of Claude and Codex.

1. Start a new agent on the second Antigravity subscription. Resume a finished Codex session from **Recent**. Set a Claude
   default (**Plan**) and resume a finished Claude session.

**Expect:**
- Antigravity: `agy --gemini_dir=<data>/agy/<id> --mode plan`.
- Codex: `codex resume --search <session id>` (flags between `resume` and the id).
- Claude: `claude --resume <session id> --permission-mode plan`.

### CFG-29 · The subscription's choice wins over the agent's default
`P2` · `agent` `config`

**Needs:** Claude default = **Plan**; subscription `Work` set to **No configuration**.

1. Start a new agent on the main tile, then on `Work`.

**Expect:**
- Main runs with `--permission-mode plan`; `Work` runs with no configuration flags (and its terminal command has no `--config`).

### CFG-30 · A sign-in never uses a configuration
`P3` · `agent` `account`

**Needs:** Codex default = **Web search**; the person ready to cancel the sign-in.

1. Add a Codex subscription (Settings › Agents › Subscriptions, Codex, **+**, a name, **Add and sign in**).

**Expect:**
- The terminal runs `agents-toolkit-cli run --agent codex --account <id> --sign-in` without `--config`; the process is `codex login`
  without `--search`. Cancel the sign-in and remove the subscription afterwards.

### CFG-31 · A broken configuration is left out at launch
`P2` · `config` `agent`

**Needs:** CFG-21's configuration (`--model a&b`) made Claude's default.

1. Click **New agent** on a Claude tile.
2. Quit the app. In `<data>\settings.db` replace that configuration's rows in `launch_arguments` (`agent` `claude`, its `config_id`) with
   the flags `--verbose` = `x` and `--permission-mode` = `yolo`
   (`delete from launch_arguments where agent = 'claude' and config_id = '<id>'`, then two `insert into launch_arguments (agent, config_id, position, flag, value) values ('claude', '<id>', 0, '--verbose', 'x'), ('claude', '<id>', 1, '--permission-mode', 'yolo')`). Start the app and a new agent again.

**Expect:**
- The terminal first prints (on stderr) `The configuration '<name>' has problems (ValueUnsafe --model); starting
  without it.`, then the agent starts without the configuration's flags.
- The hand edit is refused the same way (`ValueNotTaken --verbose, ValueNotAChoice --permission-mode`).
- `<data>/logs/cli-*.log` has the same line as a `WRN` line of `AgentsToolkit.Cli.Commands.RunCommand`.

### CFG-32 · The saved shape of the launch configurations
`P3` · `config`

1. After CFG-22 and CFG-27, read `launch_agents`, `launch_configs`, `launch_arguments`, `launch_variables` and `launch_choices` in `<data>\settings.db`
   (`select * from <table>` for each).

**Expect:**
- Per agent one `launch_agents` row (`agent`, `default_config_id`); per configuration a `launch_configs` row (`agent`, `config_id`, `position`,
  `name`) with its `launch_arguments` rows (`flag`, `value`, `position`) and `launch_variables` rows (`name`, `value`, `position`); per
  subscription a `launch_choices` row (`account_id`, `config_id`, `''` = none); a switch flag has no `value`; nothing else (no tokens) is in them.

### CFG-33 · Telemetry is off by default and each switch can be left on
`P1` · `config` `agent`

1. Open Settings › Agents › Telemetry, pick each agent in turn.
2. With **Claude Code** picked, untick **Error reports**, press **OK**, then click **New agent** on a Claude tile and run
   `set DISABLE` in the agent's shell tool (or read the process environment with Process Explorer).
3. Tick it again and press **OK**.

**Expect:**
- Claude Code: two ticked rows, **Usage telemetry…** (`DISABLE_TELEMETRY=1`) and **Error reports**
  (`DISABLE_ERROR_REPORTING=1`). Codex: one ticked row, **Analytics…** (`-c analytics.enabled=false`). Antigravity: no
  table, a note that the CLI keeps the choice with the account and that `/config` › Enable Telemetry turns it off.
- After step 2 the agent has `DISABLE_TELEMETRY=1` and no `DISABLE_ERROR_REPORTING`; `<data>\settings.db` table
  `telemetry_allowed` holds one row, `claude-error-reports`. After step 3 the table is empty.
- A Codex agent started from a tile runs `codex -c analytics.enabled=false …` (the terminal's process command line).
- Searching the settings for `telemetry` (`телеметрия` in Russian) finds the Telemetry page.
