# agents-toolkit-cli

The helper next to the app in `<install>`: `statusline` (what Claude Code and the Antigravity CLI run), `run` (what
every terminal the tray opens runs, directly, without a shell), `switch`, `install`, `uninstall`, `versions`, `install-statusline`
and `uninstall-statusline`. This file starts with status-line payloads that other files use to feed limits and states
without spending quota. The tray's use of `run` is checked in [03-card.md](03-card.md) and
[08-launch-configurations.md](08-launch-configurations.md); the versions page that opens `switch`, `install` and `uninstall` in
[07-installations.md](07-installations.md).

Run the steps in bash. Every message of the CLI goes to the terminal as plain text (warnings and errors on stderr, the
rest on stdout) and the same line to `<data>/logs/cli-*.log` with its time, level and class
(`AgentsToolkit.Cli.Commands.<Name>Command`, `Program` for the usage); `statusline` writes to the file only. `switch`,
`install` and `uninstall` always
end with `Press Enter to close this window.` (on stdout), `run` only when it fails
itself (bad arguments, an agent or a subscription it cannot find, a start that fails), not when the agent exits: press
Enter, then read `$?`. A wrong command line exits with 2.

## Payloads

Define once per shell (the values are made up):

```bash
data="${XDG_DATA_HOME:-$HOME/.local/share}/AgentsToolkit"
cli="$HOME/.local/lib/agents-toolkit/current/agents-toolkit-cli"
unset AGENTS_TOOLKIT_ACCOUNT   # a shell inside a Claude session started from the tray inherits the session's subscription

# send_claude_status [5-hour %] [weekly %] [weekly reset in seconds] [session id]
send_claude_status() {
  local five="${1:-35}" week="${2:-62}" week_in="${3:-259200}" sid="${4:-11111111-2222-4333-8444-555555555555}"
  local now; now=$(date +%s)
  "$cli" statusline <<EOF
{"session_id":"$sid","cwd":"$HOME/agents-toolkit-test/site-a",
 "model":{"id":"claude-test-model","display_name":"Test model"},
 "context_window":{"used_percentage":42,"context_window_size":200000,
   "current_usage":{"input_tokens":60000,"cache_creation_input_tokens":4000,"cache_read_input_tokens":20000,"output_tokens":1500}},
 "rate_limits":{"five_hour":{"used_percentage":$five,"resets_at":$((now + 7200))},
                "seven_day":{"used_percentage":$week,"resets_at":$((now + week_in))}}}
EOF
  echo "exit code $?"
}

# send_agy_status [agent_state] [tool_confirmation_pending: true|false] [conversation id]
send_agy_status() {
  local state="${1:-idle}" pending="${2:-false}" cid="${3:-22222222-3333-4444-8555-666666666666}"
  "$cli" statusline --agent antigravity <<EOF
{"conversation_id":"$cid","conversation_title":"Test conversation","cwd":"$HOME/agents-toolkit-test/site-b",
 "agent_state":"$state","tool_confirmation_pending":$pending,
 "model":{"id":"gemini-test-model","display_name":"Gemini test"},
 "context_window":{"used_percentage":18,"context_window_size":1000000,"current_usage":{"input_tokens":180000}},
 "plan_tier":"Antigravity Pro Quota",
 "quota":{"gemini-5h":{"remaining_fraction":0.6,"reset_in_seconds":5400},
          "gemini-weekly":{"remaining_fraction":0.9,"reset_in_seconds":432000},
          "3p-5h":{"remaining_fraction":0.15,"reset_in_seconds":3600},
          "3p-weekly":{"remaining_fraction":0.5,"reset_in_seconds":518400}}}
EOF
  echo "exit code $?"
}
```

| Payload | What it writes | What the card shows |
|---|---|---|
| `send_claude_status` | `<data>/status/11111111-2222-4333-8444-555555555555.json`: `accountId` `main` (or `$AGENTS_TOOLKIT_ACCOUNT` when it is a valid subscription id), `model` `claude-test-model`, `contextPercent` 42, `contextWindowSize` 200000, `usedTokens` 84000 (input + cache creation + cache read), `fiveHour` / `sevenDay` with `usedPercentage` and `resetsAt`, `observedAt`, `cwd` | Claude's main tile: 5-hour 35 %, resets in about 2 h; Weekly 62 %, resets in about 3 d |
| `send_claude_status 85` / `send_claude_status 97` | the same with 85 / 97 | the outer ring yellow (from 80 %) / red (from 95 %) |
| `send_agy_status` | `<data>/antigravity/22222222-3333-4444-8555-666666666666.json`: `key` and `conversationId` that id, `title` `Test conversation`, `cwd`, `status` `idle`, `model` `Gemini test`, `contextPercent` 18, `usedTokens` 180000, `windowTokens` 1000000, four `quota` buckets (`remainingFraction`, `resetsAt`), `planTier`, `pid` null (no agy above the helper), `geminiDir` null (the main subscription) | Antigravity's main tile, plan `Pro`: Gemini 5-hour 40 %, weekly 10 %; Claude & GPT 5-hour 85 % (yellow), weekly 50 % |

Each limit's percentage is the used share (Antigravity: 1 − `remaining_fraction`). A Claude window without `resets_at`
is dropped; a reset time in the past shows `reset` and 0 %.

Side effects and clean-up: the Antigravity record also puts **Test conversation** into Recent and the history;
resuming it fails, as the conversation does not exist. Remove the test records when done:

```bash
rm -f "$data/status/11111111-2222-4333-8444-555555555555.json" "$data/antigravity/22222222-3333-4444-8555-666666666666.json"
```

Agents started by `run` cases: Claude needs to be signed in and past its first-run screens for `/exit` and its exit
code 0; where it is not, leave it as the [common README](../README.md#rules-for-an-agent-running-a-plan) says (exit code 1)
and note it. Every `agy` a case starts runs the real status line, which writes `<data>/antigravity/pid-<pid>.json` (the
account's real quota and plan tier): remove those after CLI-13, CLI-15 and CLI-16 (`rm -f "$data"/antigravity/pid-*.json`).
Codex's first start installs and starts its app-server daemon, so after CLI-13 `versions` (CLI-23) lists the daemon
and a second freeze place.

### CLI-01 · Anything but a known command prints the usage
`P2` · `safe`

1. `"$cli"; echo $?`; `"$cli" nosuch; echo $?`
2. `"$cli" --help 2>/dev/null; echo $?`; the same with `-h` and with `help`
3. `"$cli" statusline --agent codex; echo $?`; `tail -n 1 "$(ls -t "$data"/logs/cli-*.log | head -1)"`
4. `"$cli" versions --all; echo $?`

**Expect:**
- Step 1: each prints the usage to stderr and exits with 2. Step 2: each prints the usage to stdout and exits with 0.
- The usage: `agents-toolkit-cli: helper of the Agents Toolkit app.`, a blank line, then per command its syntax line
  (indented 2) and what it does (indented 6): `statusline`, `run`, `switch`, `install` (`install --agent
  claude|codex|antigravity --method native|standalone|script|npm|homebrew|winget`), `uninstall`, `versions`,
  `install-statusline`, `uninstall-statusline`.
- Step 3 prints nothing but the 2; the log's last line is
  `… ERR AgentsToolkit.Cli.Commands.StatusLineCommand: --agent: 'codex' is not one of claude|antigravity.`
- Step 4: `Unexpected argument: --all` on stderr (no usage); exit 2.
- Only `statusline`, `statusline --agent claude` and `statusline --agent antigravity` are status-line commands.

### CLI-34 · A missing value and a repeated argument are named
`P2` · `safe`

1. `"$cli" install --agent; echo $?` (press Enter at the prompt)
2. `"$cli" run --agent --cwd "$HOME"; echo $?` (press Enter at the prompt)
3. `"$cli" uninstall --agent claude --agent codex --install /no/such/claude; echo $?` (press Enter at the prompt)

**Expect:**
- Step 1: `--agent needs a value.` on stderr, then `Press Enter to close this window.`; exit code 2 after Enter.
- Step 2: `--agent needs a value.` as well (the argument after it is another name, not a value); no agent starts;
  exit code 2 after Enter.
- Step 3: `--agent is given twice.`; nothing is scanned or removed; exit code 2 after Enter.
- `cli-*.log` has the three messages as `ERR` lines of `InstallCommand`, `RunCommand` and `UninstallCommand`.

### CLI-02 · statusline saves a Claude record
`P1` · `config`

1. `send_claude_status`
2. `cat "$data/status/11111111-2222-4333-8444-555555555555.json"`

**Expect:**
- Step 1 prints only `exit code 0` (the helper prints nothing, so Claude Code's status line stays empty).
- The record is one line of camelCase JSON with the fields and values of the [payload table](#payloads).

### CLI-03 · A Claude record moves the main tile's limits
`P2` · `config`

**Needs:** Claude installed; no Claude session running.

1. `send_claude_status`; open the card; click Claude's main tile.
2. `send_claude_status 85`; wait 2 s. 3. `send_claude_status 97`; wait 2 s.

**Expect:**
- Step 1: the outer ring about a third full in the accent colour, the inner about 62 %; the details list `5-hour` `35%`
  `resets in 1h 59m` (or so) and `Weekly` `62%` `resets in 2d 23h` (or so).
- Step 2: the outer ring and its row turn yellow; step 3: red.

### CLI-04 · AGENTS_TOOLKIT_ACCOUNT picks the subscription
`P2` · `config`

**Needs:** the **second Claude subscription** fixture; its id from `sqlite3 <data>/settings.db "select account_id, name from accounts"` (`<id>`).

1. `AGENTS_TOOLKIT_ACCOUNT=<id> send_claude_status 10 62 259200 33333333-4444-4555-8666-777777777777`
2. `AGENTS_TOOLKIT_ACCOUNT='Not An Id!' send_claude_status 20 62 259200 44444444-5555-4666-8777-888888888888`

**Expect:**
- Step 1: the record's `accountId` is `<id>`; that subscription's tile shows 5-hour 10 %; the main tile is unchanged.
- Step 2: the record's `accountId` is `main`.
- Clean-up: remove both records.

### CLI-05 · statusline never fails the session
`P2` · `config`

1. `echo 'not json' | "$cli" statusline; echo $?`
2. `echo '{"session_id":"bad id!"}' | "$cli" statusline; echo $?`
3. `echo '[1,2,3]' | "$cli" statusline --agent antigravity; echo $?`
4. `head -c 1100000 /dev/zero | tr '\0' x | "$cli" statusline; echo $?`

**Expect:**
- Every step prints nothing but the exit code 0; no new file appears in `<data>/status/` or `<data>/antigravity/`.
- `<data>/logs/cli-*.log` gets `ERR AgentsToolkit.Cli.Commands.StatusLineCommand` lines: `The Claude Code status-line
  input (<n> chars) is not JSON or has no usable session_id` (steps 1, 2), `The Antigravity status-line input (<n>
  chars) is not JSON or has no conversation, process or folder` (step 3) and `Could not save the Claude Code
  status-line record` followed by `System.ArgumentException: The status-line input is larger than 1 MB.` (step 4).

### CLI-06 · Out-of-range numbers are clamped
`P3` · `config`

1. `send_claude_status 150 62 -3600`; open the card; select Claude's main tile.

**Expect:**
- The record's `fiveHour.usedPercentage` is 100; the tile shows 5-hour `100%` (red) and Weekly `0%` with `reset`.

### CLI-07 · statusline --agent antigravity saves a record
`P1` · `config`

1. `send_agy_status`; `cat "$data/antigravity/22222222-3333-4444-8555-666666666666.json"`

**Expect:**
- `exit code 0` only; the record holds the fields and values of the [payload table](#payloads); `pid` and `geminiDir`
  are null.

### CLI-08 · An Antigravity record fills the main Antigravity tile
`P2` · `config`

**Needs:** the Antigravity CLI installed; no `agy` session running.

1. `send_agy_status`; open the card; click Antigravity's main tile.

**Expect:**
- The tile is shown (seen quota counts as signed in); the details show plan `Pro` and two pools side by side:
  **Gemini** (5-hour 40 %, weekly 10 %) and **Claude & GPT** (5-hour 85 % in yellow, weekly 50 %).
- Clean-up: remove the record.

### CLI-09 · An Antigravity payload without a folder or conversation is dropped
`P2` · `config`

1. `echo '{"conversation_id":"55555555-6666-4777-8888-999999999999"}' | "$cli" statusline --agent antigravity; echo $?`
2. `echo '{"cwd":"/tmp"}' | "$cli" statusline --agent antigravity; echo $?`

**Expect:**
- Both exit with 0 and write no record; `cli-*.log` has a `The Antigravity status-line input (<n> chars) is not JSON or
  has no conversation, process or folder` line for each.

### CLI-10 · Antigravity states become working, idle or waiting for the user
`P3` · `config`

1. `send_agy_status working`; read the record's `status`.
2. Repeat with `tool_use`; `idle true`; `initializing`; `thinking`.

**Expect:**
- `working`, `tool_use` → `busy`; a pending confirmation (`idle true`) → `waiting`; `idle`, `error`, `initializing`,
  `authenticating` → `idle`; anything else → `unknown`. Clean-up: remove the record.

### CLI-11 · run starts the main Claude in the current folder and waits
`P2` · `agent`

1. `cd ~/agents-toolkit-test/site-a && "$cli" run`
2. In another terminal: `ls "$data/launches"`.
3. Leave Claude with `/exit`; `echo $?`.

**Expect:**
- Claude Code starts in `site-a` in the same terminal, on the main subscription; the shell returns only after it exits.
- Step 2: `<pid>.json` for the claude process (`accountId` `main`). Step 3: the marker is gone; the exit code is
  Claude's (0).

### CLI-12 · run --cwd needs an existing full path
`P2` · `agent`

1. `"$cli" run --cwd ~/agents-toolkit-test/site-b`; `/exit`.
2. `"$cli" run --cwd site-b`; 3. `"$cli" run --cwd ~/agents-toolkit-test/missing`

**Expect:**
- Step 1 starts Claude in `site-b` (this is how the tray's terminals start every agent on Linux).
- Steps 2 and 3 print `--cwd: '<the value>' is not the full path of an existing folder.` on stderr (`'site-b'`,
  `'/home/<user>/agents-toolkit-test/missing'`) and `Press Enter to close this window.`; exit code 2.

### CLI-13 · run --agent
`P2` · `agent`

**Needs:** the three agents installed (no sign-in needed: the case checks which binary starts).

1. `"$cli" run --agent codex`; `"$cli" run --agent antigravity`; `"$cli" run --agent agy` (quit each).
2. `"$cli" run --agent gemini`

**Expect:**
- Step 1 starts Codex, then the Antigravity CLI twice (`agy` is a short name).
- Step 2: `--agent: 'gemini' is not one of claude|codex|antigravity.` and `Press Enter to close this window.`; exit
  code 2.

### CLI-14 · run --account for Claude starts on that subscription, with no token on the command line
`P2` · `agent` `config`

**Needs:** the **second Claude subscription** fixture (`<id>`).

1. `"$cli" run --account <id>`; in another terminal `tr '\0' ' ' < /proc/$(pgrep -n claude)/cmdline`.
2. Read `"$data/launches/<pid>.json"`; send a one-word prompt; read the newest `"$data"/status/*.json`; `/exit`.
3. `"$cli" run --account nosuch`; 4. `"$cli" run --account Bad_Id`

**Expect:**
- Step 1: Claude starts on that subscription; its command line holds no token (no `sk-ant`).
- Step 2: marker and record carry `accountId` `<id>`.
- Step 3: `The Claude subscription 'nosuch' is not set up in the tray app.` (exit 1).
  Step 4: `--account: 'Bad_Id' is not a subscription id.` (exit 2). Both then `Press Enter to close this window.`

### CLI-15 · run --account for Codex and Antigravity runs on the subscription's folder
`P2` · `agent` `config`

**Needs:** the **second Codex subscription** (`<codex-id>`) and **second Antigravity subscription** (`<agy-id>`) fixtures.

1. `"$cli" run --agent codex --account <codex-id>`; in another terminal
   `tr '\0' '\n' < /proc/$(pgrep -n codex)/environ | grep CODEX_HOME`; send a one-word prompt; `/quit`.
2. `"$cli" run --agent antigravity --account <agy-id>`; `pgrep -af agy`;
   `tr '\0' '\n' < /proc/$(pgrep -n agy)/environ | grep SSH_CONNECTION`; quit it.
3. `"$cli" run --agent codex --account <agy-id>`

**Expect:**
- Step 1: `CODEX_HOME=<data>/codex/<codex-id>`; a new rollout appears under that folder's `sessions/`, none under
  `~/.codex/sessions` for this run.
- Step 2: `agy --gemini_dir=<data>/agy/<agy-id>` and `SSH_CONNECTION=127.0.0.1 0 127.0.0.1 22`.
- Step 3: `The Codex subscription '<agy-id>' is not set up in the tray app.` (exit 1).

### CLI-16 · run --resume uses each agent's own resume
`P2` · `agent`

**Needs:** a finished session of each agent and its id.

1. `"$cli" run --resume <claude-session-id>`; `"$cli" run --agent codex --resume <codex-thread-id>`;
   `"$cli" run --agent antigravity --resume <conversation-id>`; check each with `pgrep -af` and quit it.
2. `"$cli" run --resume 'abc;def'`

**Expect:**
- Step 1: `claude … --resume <id>`, `codex resume <id>`, `agy --conversation <id>`; each resumes its session.
- Step 2: `--resume: 'abc;def' is not a session id.` (exit 2).

### CLI-17 · run --sign-in
`P3` · `agent`

1. `"$cli" run --agent codex --sign-in`; cancel with Ctrl+C.
2. `"$cli" run --sign-in --config plan`; check `pgrep -af claude`; `/exit`.

**Expect:**
- Step 1 runs `codex login`. Step 2 starts plain Claude without configuration flags.

### CLI-18 · run --config adds a launch configuration
`P2` · `agent`

**Needs:** Claude's configurations include `plan` (the **Plan** preset, as long as Claude's list was never emptied).

1. `"$cli" run --config plan`; `pgrep -af claude`; `/exit`.
2. `"$cli" run --config nosuch`; `/exit`. 3. `"$cli" run --config Plan`

**Expect:**
- Step 1: the command line holds `--permission-mode plan`.
- Step 2: `The configuration 'nosuch' no longer exists; starting without it.` on stderr (`WRN` in `cli-*.log`), then
  Claude starts.
- Step 3: `--config: 'Plan' is not a launch configuration id.`; exit code 2.

### CLI-19 · run reports an agent it cannot find
`P3` · `system`

**Needs:** a test machine without Codex.

1. `"$cli" run --agent codex`

**Expect:**
- `Codex (codex) was not found in its install folder or on PATH.`, `Press Enter to close this window.`; exit code 1.

### CLI-21 · switch checks its arguments
`P2` · `safe`

1. `"$cli" switch --agent claude`
2. `"$cli" switch --agent claude --install claude --to 2.1.0`
3. `"$cli" switch --agent claude --install /bin/ls --to latest`
4. `"$cli" switch --install /bin/ls --to 2.1.0`

**Expect:**
- Step 1: `--install is required.`; step 2: `--install: 'claude' is not a full path.`; step 3: `--to: 'latest' is not a
  version such as 2.1.3.`; step 4: `--agent is required.` (no fallback to Claude). Each on stderr, then
  `Press Enter to close this window.`; exit 2.

### CLI-22 · switch refuses a path that is not an install
`P2` · `safe`

1. `"$cli" switch --agent claude --install /bin/ls --to 2.1.0`

**Expect:**
- `Claude is not installed at /bin/ls.` on stderr, `Press Enter to close this window.`; exit 1. No package manager ran;
  nothing in `<data>/versions/staging`.

### CLI-29 · install checks its arguments
`P2` · `safe`

1. `"$cli" install; echo $?`
2. `"$cli" install --agent claude; echo $?`
3. `"$cli" install --agent gemini --method npm; echo $?`
4. `"$cli" install --agent claude --method apt; echo $?`
5. `"$cli" install --agent claude --method npm --force; echo $?`

**Expect:**
- Step 1: `--agent is required.`; step 2: `--method is required.`; step 3: `--agent: 'gemini' is not one of
  claude|codex|antigravity.`; step 4: `--method: 'apt' is not one of native|npm.` (the methods offered for Claude on
  Linux); step 5: `Unexpected argument: --force`. Each on stderr, then `Press Enter to close this window.`; exit 2
  after Enter.
- Nothing is installed; no installer or package manager starts.

### CLI-30 · install refuses a method not offered for the agent here
`P2` · `safe`

1. `"$cli" install --agent antigravity --method npm; echo $?`
2. `"$cli" install --agent claude --method homebrew; echo $?`
3. `"$cli" install --agent codex --method native; echo $?`

**Expect:**
- Each prints `Agents Toolkit: installing <Agent> (<method name>)` (`npm`, `Homebrew`, `native installer`), then
  `This method is not offered for this agent on this system.` and `Press Enter to close this window.` (no scan
  follows: nothing ran); exit 1 after Enter.
- No installer or package manager runs (npm is for Claude Code and Codex only, Homebrew for macOS only, and Codex's
  own installer is `standalone`).

### CLI-31 · install reports a tool it cannot find
`P3` · `safe`

**Needs:** a method whose tool this machine lacks: `npm` without Node.js (or `curl` for the own installers). Record
the case as `blocked` where every tool is present; do not uninstall a tool for it.

1. `"$cli" install --agent codex --method npm; echo $?`

**Expect:**
- `Agents Toolkit: installing Codex (npm)`, then `npm was not found on PATH.` and `Press Enter to close this window.` (no scan, as in
  CLI-30); exit 1 after Enter.
- A real install through **Install…** on the Installations page is VER-38 in [07-installations.md](07-installations.md).

### CLI-32 · uninstall checks its arguments
`P2` · `safe`

1. `"$cli" uninstall; echo $?` (press Enter at the prompt)
2. `"$cli" uninstall --agent claude; echo $?`
3. `"$cli" uninstall --agent claude --install relative/claude; echo $?`

**Expect:**
- Step 1: `--agent is required.`; step 2: `--install is required.`; step 3: `--install: 'relative/claude' is not a
  full path.`. Each on stderr, then `Press Enter to close this window.`; exit code 2. Nothing is removed.

### CLI-33 · uninstall removes only an install it finds
`P2` · `safe`

1. `"$cli" uninstall --agent claude --install /home/user/no/such/claude; echo $?`

**Expect:**
- `Claude is not installed at /home/user/no/such/claude.` on stderr, `Press Enter to close this window.`; exit code
  1 after Enter. Nothing is removed; a real removal through **Uninstall…** is VER-40 in
  [07-installations.md](07-installations.md).

### CLI-23 · versions prints every install
`P2` · `safe`

**Needs:** the **three agents** fixture; run it from a terminal of the desktop session: over SSH `~/.local/bin` is often missing from `PATH`, and the
` [PATH]` marks then differ from the page's.

1. `"$cli" versions; echo $?`; compare with Settings → Agents → Installations.

**Expect:**
- Per agent `<Agent>: updates on|frozen (<places>)`; Codex with its daemon also `  app-server daemon <version>`; one
  line per install: method (`Native`, `Npm`, `Bun`, `LegacyLocal`, `Homebrew`, `SystemPackage`, `Standalone`,
  `Script`, `Other`), version (`?` when unknown), path, ` [tray]` / ` [PATH]` marks and ` kept: …`; `  not installed`
  for a missing agent.
- The same as the page; exit code 0.

### CLI-24 · install-statusline and uninstall-statusline for Claude Code
`P2` · `safe`

These steps point Claude Code's folder at a test folder with `CLAUDE_CONFIG_DIR`, so nothing real changes.

1. `export CLAUDE_CONFIG_DIR=~/agents-toolkit-test/claude-config; mkdir -p "$CLAUDE_CONFIG_DIR"`
2. `"$cli" install-statusline; echo $?` (no file yet), then again.
3. `"$cli" uninstall-statusline; echo $?`, then again.
4. `echo '{"statusLine":{"type":"command","command":"other"}}' > "$CLAUDE_CONFIG_DIR/settings.json"; "$cli" install-statusline; echo $?`
5. `rm "$CLAUDE_CONFIG_DIR/settings.json"; "$cli" uninstall-statusline; unset CLAUDE_CONFIG_DIR`

**Expect:**
- Step 2: `Status line added to …/claude-config/settings.json: /home/<user>/.local/lib/agents-toolkit/<yyyyMMddHHmmss>/agents-toolkit-cli statusline`
  — the resolved, timestamped folder, not `current`: without `--command-path` the CLI only knows where it really
  lives, which is why the installer passes `--command-path` (CLI-26). No backup (there was no file). Then
  `Status line already set in …`. Both exit 0.
- Step 3: `Status line removed from …` with a `settings.json.bak-agents-toolkit-*` backup; then
  `The status line is not this helper's; nothing removed.` Both exit 0.
- Step 4: `… already has another statusLine; left it unchanged.` on stderr, exit 3; the file is unchanged.
- Step 5: `No settings file; nothing to remove.`, exit 0.

### CLI-25 · install-statusline --agent antigravity
`P2` · `safe`

These steps use a test home through `HOME`, so the real `~/.gemini` stays untouched.

1. `mkdir -p ~/agents-toolkit-test/home; HOME=~/agents-toolkit-test/home "$cli" install-statusline --agent antigravity --command-path "$cli"`
2. `cat ~/agents-toolkit-test/home/.gemini/antigravity-cli/settings.json`

**Expect:**
- Step 1: `Status line added to …/home/.gemini/antigravity-cli/settings.json: '/home/<user>/.local/lib/agents-toolkit/current/agents-toolkit-cli' statusline --agent antigravity`.
- The file has `statusLine` with that command in single quotes (agy runs it through `sh -c`) and
  `"stack_with_default": true`.

### CLI-26 · --command-path and the argument checks
`P2` · `safe`

1. `export CLAUDE_CONFIG_DIR=~/agents-toolkit-test/claude-config`
2. `"$cli" install-statusline --command-path "$cli"`; read `settings.json`.
3. `"$cli" uninstall-statusline`; 4. `"$cli" uninstall-statusline --command-path "$cli"`
5. `"$cli" install-statusline --command-path "/opt/Test Dir/agents-toolkit-cli"`; read `settings.json`; remove it the
   same way.
6. `"$cli" install-statusline --command-path relative/cli; echo $?`; `"$cli" install-statusline --agent codex; echo $?`
7. `unset CLAUDE_CONFIG_DIR`

**Expect:**
- Step 2: the command is `/home/<user>/.local/lib/agents-toolkit/current/agents-toolkit-cli statusline`.
- Step 3: `The status line is not this helper's; nothing removed.` (its own path is the timestamped one); step 4 removes it.
- Step 5: `"/opt/Test Dir/agents-toolkit-cli" statusline` (quoted for the space).
- Step 6: `--command-path: 'relative/cli' is not a full path.` and `--agent: 'codex' is not one of
  claude|antigravity.` on stderr; both exit 2.

### CLI-27 · A settings file that is not JSON is left alone
`P3` · `safe`

1. `export CLAUDE_CONFIG_DIR=~/agents-toolkit-test/claude-config; echo '{ not json' > "$CLAUDE_CONFIG_DIR/settings.json"`
2. `"$cli" install-statusline; echo $?; unset CLAUDE_CONFIG_DIR`

**Expect:**
- `Could not update …/settings.json: Claude Code's settings file is not valid JSON.` on stderr; exit 1; the file still
  holds `{ not json`; no backup; `cli-*.log` has the same line
  (`ERR AgentsToolkit.Cli.Commands.StatusLineSettingsCommand: Could not update …`) with the error's stack below it.

### CLI-28 · cli-*.log holds no secrets
`P2` · `safe`

**Needs:** CLI-14 done.

1. `grep -E 'sk-ant|CLAUDE_CODE_OAUTH_TOKEN=' "$data"/logs/cli-*.log "$data"/logs/app-*.log`

**Expect:**
- No match: the logs name sessions, commands and errors, never a token or a payload's contents.

### CLI-37 · Commands that need the settings fail on an unreadable database
`P2` · `config`

**Needs:** the app quit; a copy of `<data>/settings.db` in the backup folder (`$B`).

1. `chmod 000 <data>/settings.db`
2. `"$cli" run --agent claude; echo $?`; `"$cli" versions; echo $?`
3. `chmod 600 <data>/settings.db`; `"$cli" versions; echo $?`

**Expect:**
- Step 2: each prints `The tray app's settings could not be read: …` on stderr and exits non-zero; no agent starts.
  (Running as root ignores `chmod 000`; use an ordinary user.)
- Step 3: `versions` works again; the database file is unchanged (compare with the copy by `sha256sum` before and after).

### CLI-35 · run takes the launch from the running app
`P2` · `agent`

**Needs:** the app running; Claude's configurations include `plan`; the second Claude subscription (`<id>`); an
ordinary user (root ignores `chmod 000`). Change no setting in the app until step 3 is done: a save fails while the
file is unreadable.

1. `chmod 000 "$data/settings.db"`
2. `"$cli" run --account <id> --config plan`; `pgrep -af claude`; `/exit`.
3. `chmod 600 "$data/settings.db"`; quit the app (menu → **Exit**); `"$cli" run --account <id> --config plan`;
   `/exit`.

**Expect:**
- Step 2: Claude starts on the subscription with `--permission-mode plan` although the database cannot be read: the
  running app answered over `$data/instance/app.sock`. No warning in the terminal.
- `ls -ld "$data/instance"; ls -l "$data/instance/app.sock"` while the app runs: `drwx------` and `srw-------`.
- Step 3: the same start, read from the database (the app is not running).
