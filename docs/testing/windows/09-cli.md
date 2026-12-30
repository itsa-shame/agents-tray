# agents-toolkit-cli

The helper next to the app: `statusline` (what Claude Code and the Antigravity CLI run), `run` (what every terminal the
tray opens runs), `switch`, `install`, `uninstall`, `versions`, `install-statusline` and `uninstall-statusline`. This file starts
with status-line payloads that other files use to feed limits and states without spending quota. The tray's use of
`run` is checked in [03-card.md](03-card.md) and [08-launch-configurations.md](08-launch-configurations.md); the
versions page that opens `switch`, `install` and `uninstall` in [07-installations.md](07-installations.md).

Run the steps in Windows PowerShell 5.1 from a Windows Terminal tab. `switch`, `install` and `uninstall`
always end with `Press Enter to close this window.`; `run` only when the helper itself fails (bad arguments, agent not found,
subscription not set up, could not start), not when the agent exits: press Enter, then read `$LASTEXITCODE`.

Every line the helper prints also goes to `<data>\logs\cli-*.log`, after a timestamp, its level (`INF`, `WRN`, `ERR`)
and the class that wrote it (`AgentsToolkit.Cli.Commands.<Name>Command`; `Program` for the usage): warnings and errors on
stderr, the rest on stdout. `statusline` prints nothing and writes to the file only. A wrong command line (an unknown
argument, an option without its value or given twice, a missing or bad value) exits with 2.

## Payloads

Define once per PowerShell session (the values are made up; `ConvertTo-Json` takes care of escaping the paths):

```powershell
$cli = "$env:LOCALAPPDATA\Programs\AgentsToolkit\agents-toolkit-cli.exe"
$data = "$env:LOCALAPPDATA\AgentsToolkit"
# A shell inside a Claude session started from the tray inherits the session's subscription; drop it.
Remove-Item Env:AGENTS_TOOLKIT_ACCOUNT -ErrorAction SilentlyContinue

function Send-ClaudeStatus([string]$Session = '11111111-2222-4333-8444-555555555555', [double]$FiveHour = 35,
                           [double]$Weekly = 62, [long]$WeeklyResetIn = 259200,
                           [string]$Folder = "$env:USERPROFILE\agents-toolkit-test\site-a") {
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $payload = @{
        session_id     = $Session
        cwd            = $Folder
        model          = @{ id = 'claude-test-model'; display_name = 'Test model' }
        context_window = @{ used_percentage = 42; context_window_size = 200000
                            current_usage = @{ input_tokens = 60000; cache_creation_input_tokens = 4000
                                               cache_read_input_tokens = 20000; output_tokens = 1500 } }
        rate_limits    = @{ five_hour = @{ used_percentage = $FiveHour; resets_at = $now + 7200 }
                            seven_day = @{ used_percentage = $Weekly; resets_at = $now + $WeeklyResetIn } }
    } | ConvertTo-Json -Depth 5
    $payload | & $cli statusline
    "exit code $LASTEXITCODE"
}

function Send-AgyStatus([string]$Conversation = '22222222-3333-4444-8555-666666666666', [string]$State = 'idle',
                        [bool]$Pending = $false, [string]$Folder = "$env:USERPROFILE\agents-toolkit-test\site-b") {
    $payload = @{
        conversation_id           = $Conversation
        conversation_title        = 'Test conversation'
        cwd                       = $Folder
        agent_state               = $State
        tool_confirmation_pending = $Pending
        model                     = @{ id = 'gemini-test-model'; display_name = 'Gemini test' }
        context_window            = @{ used_percentage = 18; context_window_size = 1000000
                                       current_usage = @{ input_tokens = 180000 } }
        plan_tier                 = 'Antigravity Pro Quota'
        quota                     = @{
            'gemini-5h'     = @{ remaining_fraction = 0.6; reset_in_seconds = 5400 }
            'gemini-weekly' = @{ remaining_fraction = 0.9; reset_in_seconds = 432000 }
            '3p-5h'         = @{ remaining_fraction = 0.15; reset_in_seconds = 3600 }
            '3p-weekly'     = @{ remaining_fraction = 0.5; reset_in_seconds = 518400 }
        }
    } | ConvertTo-Json -Depth 5
    $payload | & $cli statusline --agent antigravity
    "exit code $LASTEXITCODE"
}
```

| Payload | What it writes | What the card shows |
|---|---|---|
| `Send-ClaudeStatus` | `<data>\status\11111111-2222-4333-8444-555555555555.json`: `accountId` `main` (or `$env:AGENTS_TOOLKIT_ACCOUNT` when it is a valid subscription id), `model` `claude-test-model`, `contextPercent` 42, `contextWindowSize` 200000, `usedTokens` 84000 (input + cache creation + cache read), `fiveHour` / `sevenDay` with `usedPercentage` and `resetsAt`, `observedAt`, `cwd` | Claude's main tile: 5-hour 35 %, resets in about 2 h; Weekly 62 %, resets in about 3 d |
| `Send-ClaudeStatus -FiveHour 85` / `-FiveHour 97` | the same with 85 / 97 | the outer ring yellow (from 80 %) / red (from 95 %) |
| `Send-AgyStatus` | `<data>\antigravity\22222222-3333-4444-8555-666666666666.json`: `key` and `conversationId` that id, `title` `Test conversation`, `cwd`, `status` `idle`, `model` `Gemini test`, `contextPercent` 18, `usedTokens` 180000, `windowTokens` 1000000, four `quota` buckets (`remainingFraction`, `resetsAt`), `planTier`, `pid` null (no agy above the helper), `geminiDir` null (the main subscription) | Antigravity's main tile, plan `Pro`: Gemini 5-hour 40 %, weekly 10 %; Claude & GPT 5-hour 85 % (yellow), weekly 50 % |

Each limit's percentage is the used share (Antigravity: 1 − `remaining_fraction`). A Claude window without `resets_at`
is dropped; a reset time in the past shows `reset` and 0 %.

Side effects and clean-up: the Antigravity record also puts **Test conversation** into Recent and the history (it has a
conversation id); resuming it fails, as the conversation does not exist. Remove the test records when done; the tiles
then fall back to the newest real records:

```powershell
Remove-Item "$data\status\11111111-2222-4333-8444-555555555555.json", "$data\antigravity\22222222-3333-4444-8555-666666666666.json" -ErrorAction SilentlyContinue
```

Agents started by `run` cases: Claude needs to be signed in and past its first-run screens for `/exit` and its exit
code 0; where it is not, leave it as the [common README](../README.md#rules-for-an-agent-running-a-plan) says (exit code 1)
and note it. Every `agy` a case starts runs the real status line, which writes `<data>/antigravity/pid-<pid>.json` (the
account's real quota and plan tier): remove those after CLI-13, CLI-15 and CLI-16 (`Remove-Item "$data\antigravity\pid-*.json"`).
Codex's first start installs and starts its app-server daemon, so after CLI-13 `versions` (CLI-23) lists the daemon
and a second freeze place.

### CLI-01 · Anything but a known command prints the usage
`P2` · `safe`

1. `& $cli; $LASTEXITCODE`
2. `& $cli nosuch; $LASTEXITCODE`
3. `& $cli --help 2>$null; $LASTEXITCODE`; the same with `-h` and with `help`.
4. `& $cli statusline --agent codex; $LASTEXITCODE`
5. `& $cli versions --all; $LASTEXITCODE`

**Expect:**
- Steps 1 and 2 print the usage to stderr and exit with 2: `agents-toolkit-cli: helper of the Agents Toolkit app.`, a blank
  line, then per command its syntax line (indented 2 spaces) and its description (indented 6): `statusline`, `run`,
  `switch`, `install` (`--agent claude|codex|antigravity --method native|standalone|script|npm|homebrew|winget`),
  `uninstall`, `versions`, `install-statusline`, `uninstall-statusline`.
- Step 3 prints the same usage to stdout (it shows despite `2>$null`) and exits with 0, for each of the three.
- A known command with a wrong argument prints no usage. Step 4 prints nothing and exits with 2; `cli-*.log` gets
  `--agent: 'codex' is not one of claude|antigravity.` Step 5 prints `Unexpected argument: --all` to stderr and exits
  with 2.
- Only `statusline`, `statusline --agent claude` and `statusline --agent antigravity` (or its short name `agy`) are
  status-line commands; `--agent codex` is not.

### CLI-34 · A missing value and a repeated argument are named
`P2` · `safe`

1. `& $cli install --agent; $LASTEXITCODE` (press Enter at the prompt)
2. `& $cli run --agent --cwd $env:USERPROFILE; $LASTEXITCODE` (press Enter at the prompt)
3. `& $cli uninstall --agent claude --agent codex --install C:\no\such\claude.exe; $LASTEXITCODE` (press Enter at the prompt)

**Expect:**
- Step 1: `--agent needs a value.` on stderr, then `Press Enter to close this window.`; exit code 2 after Enter.
- Step 2: `--agent needs a value.` as well (the argument after it is another name, not a value); no agent starts;
  exit code 2 after Enter.
- Step 3: `--agent is given twice.`; nothing is scanned or removed; exit code 2 after Enter.
- `cli-*.log` has the three messages as `ERR` lines of `InstallCommand`, `RunCommand` and `UninstallCommand`.

### CLI-02 · statusline saves a Claude record
`P1` · `config`

1. `Send-ClaudeStatus`
2. `Get-Content "$data\status\11111111-2222-4333-8444-555555555555.json"`

**Expect:**
- Step 1 prints only `exit code 0` (the helper itself prints nothing: Claude Code's status line stays empty).
- The record is one line of camelCase JSON with the fields and values of the [payload table](#payloads).

### CLI-03 · A Claude record moves the main tile's limits
`P2` · `config`

**Needs:** Claude installed; no Claude session running (a running one would send its own numbers).

1. `Send-ClaudeStatus`; open the card; click Claude's main tile.
2. `Send-ClaudeStatus -FiveHour 85`; wait 2 s.
3. `Send-ClaudeStatus -FiveHour 97`; wait 2 s.

**Expect:**
- Step 1: the outer ring is filled about a third in the accent colour, the inner ring about 62 %; the details list
  `5-hour` `35%` `resets in 1h 59m` (or so) and `Weekly` `62%` `resets in 2d 23h` (or so).
- Step 2: the outer ring and its row turn yellow at 85 %. Step 3: red at 97 %.

### CLI-04 · AGENTS_TOOLKIT_ACCOUNT picks the subscription
`P2` · `config`

**Needs:** the **second Claude subscription** fixture; its id from `accounts.account_id` in `<data>\settings.db` (`<id>`; `sqlite3 "$env:LOCALAPPDATA\AgentsToolkit\settings.db" "select account_id, name from accounts"`).

1. `$env:AGENTS_TOOLKIT_ACCOUNT = '<id>'; Send-ClaudeStatus -Session 33333333-4444-4555-8666-777777777777 -FiveHour 10; Remove-Item Env:AGENTS_TOOLKIT_ACCOUNT`
2. `$env:AGENTS_TOOLKIT_ACCOUNT = 'Not An Id!'; Send-ClaudeStatus -Session 44444444-5555-4666-8777-888888888888 -FiveHour 20; Remove-Item Env:AGENTS_TOOLKIT_ACCOUNT`

**Expect:**
- Step 1: the record's `accountId` is `<id>`; that subscription's tile shows 5-hour 10 %; the main tile is unchanged.
- Step 2: the record's `accountId` is `main` (an invalid value falls back to the main subscription).
- Clean-up: remove both records.

### CLI-05 · statusline never fails the session
`P2` · `config`

1. `'not json' | & $cli statusline; $LASTEXITCODE`
2. `'{"session_id":"bad id!"}' | & $cli statusline; $LASTEXITCODE`
3. `'[1,2,3]' | & $cli statusline --agent antigravity; $LASTEXITCODE`
4. `('x' * 1100000) | & $cli statusline; $LASTEXITCODE`

**Expect:**
- Every step prints nothing and exits with 0; no new file appears in `<data>\status\` or `<data>\antigravity\`.
- `<data>\logs\cli-*.log` gets an `ERR` line of `AgentsToolkit.Cli.Commands.StatusLineCommand` for each:
  `The Claude Code status-line input (<n> chars) is not JSON or has no usable session_id` for steps 1 and 2,
  `The Antigravity status-line input (<n> chars) is not JSON or has no conversation, process or folder` for step 3,
  and `Could not save the Claude Code status-line record` for step 4, followed by the error
  `System.ArgumentException: The status-line input is larger than 1 MB.` and its stack.

### CLI-06 · Out-of-range numbers are clamped
`P3` · `config`

1. `Send-ClaudeStatus -FiveHour 150 -WeeklyResetIn -3600`
2. Open the card; select Claude's main tile.

**Expect:**
- The record's `fiveHour.usedPercentage` is 100.
- The tile shows 5-hour `100%` (red) and Weekly `0%` with `reset` instead of a time.

### CLI-07 · statusline --agent antigravity saves a record
`P1` · `config`

1. `Send-AgyStatus`
2. `Get-Content "$data\antigravity\22222222-3333-4444-8555-666666666666.json"`

**Expect:**
- Step 1 prints only `exit code 0`.
- The record holds the fields and values of the [payload table](#payloads); `status` is `idle`, `pid` and `geminiDir`
  are null.

### CLI-08 · An Antigravity record fills the main Antigravity tile
`P2` · `config`

**Needs:** the Antigravity CLI installed; no `agy` session running.

1. `Send-AgyStatus`; open the card; click Antigravity's main tile.

**Expect:**
- The tile is shown (seen quota counts as signed in) with its rings filled from the 5-hour and weekly pools.
- The details show plan `Pro` and two pools side by side: **Gemini** (5-hour 40 %, weekly 10 %) and **Claude & GPT**
  (5-hour 85 % in yellow, weekly 50 %), each with its time to the reset.
- Clean-up: remove the record.

### CLI-09 · An Antigravity payload without a folder or conversation is dropped
`P2` · `config`

1. `'{"conversation_id":"55555555-6666-4777-8888-999999999999"}' | & $cli statusline --agent antigravity; $LASTEXITCODE`
2. `'{"cwd":"C:\\Users"}' | & $cli statusline --agent antigravity; $LASTEXITCODE`

**Expect:**
- Both exit with 0 and write no record (step 1 has no folder; step 2 has no conversation and no agy process above the
  helper); `cli-*.log` has
  `The Antigravity status-line input (<n> chars) is not JSON or has no conversation, process or folder` for each.

### CLI-10 · Antigravity states become working, idle or waiting for the user
`P3` · `config`

1. `Send-AgyStatus -State working`; read the record's `status`.
2. `Send-AgyStatus -State tool_use`; then `-State idle -Pending $true`; then `-State initializing`; then `-State thinking`.

**Expect:**
- `working` and `tool_use` → `busy`; a pending tool confirmation → `waiting` whatever the state; `idle`, `error`,
  `initializing`, `authenticating` → `idle`; anything else → `unknown`.
- Clean-up: remove the record.

### CLI-11 · run starts the main Claude in the current folder and waits
`P2` · `agent`

1. `Set-Location "$env:USERPROFILE\agents-toolkit-test\site-a"; & $cli run`
2. While Claude runs, list `<data>\launches\`.
3. Leave Claude with `/exit`; read `$LASTEXITCODE`.

**Expect:**
- Claude Code starts in `site-a` in the same terminal, on the main subscription; the prompt returns only after it exits.
- Step 2: `<pid>.json` for the claude process (`accountId` `main`).
- Step 3: the marker is gone; `$LASTEXITCODE` is Claude's exit code (0).

### CLI-12 · run --cwd needs an existing full path
`P2` · `agent`

1. `& $cli run --cwd "$env:USERPROFILE\agents-toolkit-test\site-b"`; then `/exit`.
2. `& $cli run --cwd site-b`
3. `& $cli run --cwd "$env:USERPROFILE\agents-toolkit-test\missing"`

**Expect:**
- Step 1 starts Claude in `site-b` whatever the current folder.
- Step 2 prints `--cwd: 'site-b' is not the full path of an existing folder.`, step 3
  `--cwd: '<home>\agents-toolkit-test\missing' is not the full path of an existing folder.` (both on stderr), each then
  `Press Enter to close this window.`; after Enter the exit code is 2 and no agent started; `cli-*.log` has the same
  lines (the error as an `ERR` line of `AgentsToolkit.Cli.Commands.RunCommand`).

### CLI-13 · run --agent
`P2` · `agent`

**Needs:** the three agents installed (no sign-in needed: the case checks which binary starts).

1. `& $cli run --agent codex` (quit with `/quit`); `& $cli run --agent antigravity` and `& $cli run --agent agy` (quit
   each with `/quit` or Ctrl+C twice).
2. `& $cli run --agent gemini`

**Expect:**
- Step 1 starts Codex, then the Antigravity CLI twice (`agy` is accepted as a short name).
- Step 2 prints `--agent: 'gemini' is not one of claude|codex|antigravity.`; exit code 2 after Enter.

### CLI-14 · run --account for Claude starts on that subscription, with no token on the command line
`P2` · `agent` `config`

**Needs:** the **second Claude subscription** fixture (`<id>`).

1. `& $cli run --account <id>`; in another tab: `Get-CimInstance Win32_Process -Filter "Name='claude.exe'" | Select ProcessId, CommandLine`
2. Read `<data>\launches\<pid>.json`; send a one-word prompt; read the newest `<data>\status\*.json`; `/exit`.
3. `& $cli run --account nosuch`
4. `& $cli run --account Bad_Id`

**Expect:**
- Step 1: Claude starts on the second subscription; its command line holds no token (no `sk-ant`).
- Step 2: the marker and the status record carry `accountId` `<id>`.
- Step 3: `The Claude subscription 'nosuch' is not set up in the tray app.`; exit code 1 after Enter.
- Step 4: `--account: 'Bad_Id' is not a subscription id.`; exit code 2 after Enter.

### CLI-15 · run --account for Codex and Antigravity runs on the subscription's folder
`P2` · `agent` `config`

**Needs:** the **second Codex subscription** (`<codex-id>`) and **second Antigravity subscription** (`<agy-id>`) fixtures.

1. `& $cli run --agent codex --account <codex-id>`; send a one-word prompt; `/quit`.
2. `& $cli run --agent antigravity --account <agy-id>`; in another tab read the `agy` process's command line (CIM as in
   CLI-14, `Name='agy.exe'`); quit it.
3. `& $cli run --agent codex --account <agy-id>`

**Expect:**
- Step 1: a new rollout appears under `<data>\codex\<codex-id>\sessions\<yyyy>\<MM>\<dd>\` (Codex ran with
  `CODEX_HOME` set to that folder); nothing new under `<home>\.codex\sessions` for this run.
- Step 2: the command line holds `--gemini_dir=<data>\agy\<agy-id>`; the folder exists.
- Step 3: `The Codex subscription '<agy-id>' is not set up in the tray app.`; exit code 1 after Enter.

### CLI-16 · run --resume uses each agent's own resume
`P2` · `agent`

**Needs:** a finished session of each agent and its id (from the history window's row or the session files).

1. `& $cli run --resume <claude-session-id>`; check the claude command line; quit.
2. `& $cli run --agent codex --resume <codex-thread-id>`; check the `codex.exe` command line; quit.
3. `& $cli run --agent antigravity --resume <conversation-id>`; check the `agy` command line; quit.
4. `& $cli run --resume 'abc;def'`

**Expect:**
- Steps 1–3 resume the session: `claude … --resume <id>`, `codex resume <id>`, `agy --conversation <id>`.
- Step 4: `--resume: 'abc;def' is not a session id.` (ids are letters, digits and dashes only); exit code 2 after
  Enter.

### CLI-17 · run --sign-in
`P3` · `agent`

1. `& $cli run --agent codex --sign-in`; cancel the login with Ctrl+C.
2. `& $cli run --sign-in --config plan`; check the claude command line; `/exit`.

**Expect:**
- Step 1 runs `codex login` (Codex's browser sign-in prompt), not an interactive session.
- Step 2 starts plain Claude: `--sign-in` means nothing to Claude, and no configuration flags are added on a sign-in.

### CLI-18 · run --config adds a launch configuration
`P2` · `agent`

**Needs:** Claude's configurations include `plan` (the **Plan** preset, as long as Claude's list was never emptied).

1. `& $cli run --config plan`; check the claude command line; `/exit`.
2. `& $cli run --config nosuch`; `/exit`.
3. `& $cli run --config Plan`

**Expect:**
- Step 1: the command line holds `--permission-mode plan`.
- Step 2: stderr says `The configuration 'nosuch' no longer exists; starting without it.` (a `WRN` line in
  `cli-*.log`) and Claude starts without extra flags; no `Press Enter` prompt.
- Step 3: `--config: 'Plan' is not a launch configuration id.` (ids are lower-case words joined by dashes); exit code 2
  after Enter.

### CLI-19 · run reports an agent it cannot find
`P3` · `system`

**Needs:** a test machine without Codex (no `codex` on PATH or in its install folders).

1. `& $cli run --agent codex`

**Expect:**
- `Codex (codex) was not found in its install folder or on PATH.` (on stderr) and `Press Enter to close this window.`;
  exit code 1 after Enter.

### CLI-20 · run drops agent-session variables it inherited
`P3` · `agent`

1. In a PowerShell tab: `$env:CLAUDECODE = '1'; $env:CLAUDE_CODE_SESSION_ID = '11111111-2222-4333-8444-555555555555'; & $cli run --cwd "$env:USERPROFILE\agents-toolkit-test\site-a"`
2. Send a one-word prompt; open the card; `/exit`.

**Expect:**
- Claude starts as a normal session, not as a child: no "Transcript saving is off"; a new transcript appears under
  `<home>\.claude\projects\`; the card lists the session while it runs.

### CLI-21 · switch checks its arguments
`P2` · `safe`

1. `& $cli switch --agent claude`
2. `& $cli switch --agent claude --install claude.exe --to 2.1.0`
3. `& $cli switch --agent claude --install C:\Windows\notepad.exe --to latest`
4. `& $cli switch --install C:\Windows\notepad.exe --to 2.1.0`

**Expect:**
- Step 1: `--install is required.` on stderr, then `Press Enter to close this window.`; exit code 2 after Enter.
- Step 2: `--install: 'claude.exe' is not a full path.`; step 3: `--to: 'latest' is not a version such as 2.1.3.`;
  step 4: `--agent is required.` (switch has no default agent); each then `Press Enter to close this window.`; exit
  code 2.

### CLI-22 · switch refuses a path that is not an install
`P2` · `safe`

1. `& $cli switch --agent claude --install C:\Windows\notepad.exe --to 2.1.0`

**Expect:**
- `Claude is not installed at C:\Windows\notepad.exe.` on stderr, then `Press Enter to close this window.`; exit code 1
  after Enter.
- No package manager or installer ran; no download started (nothing in `<data>\versions\staging`).

### CLI-29 · install checks its arguments
`P2` · `safe`

1. `& $cli install; $LASTEXITCODE`
2. `& $cli install --agent claude; $LASTEXITCODE`
3. `& $cli install --agent gemini --method npm; $LASTEXITCODE`
4. `& $cli install --agent claude --method apt; $LASTEXITCODE`
5. `& $cli install --agent claude --method npm --force; $LASTEXITCODE`

**Expect:**
- Step 1: `--agent is required.`; step 2: `--method is required.`; each on stderr, then
  `Press Enter to close this window.`; exit code 2 after Enter.
- Step 3: `--agent: 'gemini' is not one of claude|codex|antigravity.`; step 4:
  `--method: 'apt' is not one of native|npm|winget.` (the methods offered for Claude on Windows); step 5:
  `Unexpected argument: --force`; each on stderr, then `Press Enter to close this window.`; exit code 2.
- Nothing is installed; no installer or package manager starts.

### CLI-30 · install refuses a method not offered for the agent here
`P2` · `safe`

1. `& $cli install --agent antigravity --method npm; $LASTEXITCODE`
2. `& $cli install --agent claude --method homebrew; $LASTEXITCODE`
3. `& $cli install --agent codex --method native; $LASTEXITCODE`

**Expect:**
- Each prints `Agents Toolkit: installing <Agent> (<method name>)` (`npm`, `Homebrew`, `native installer`), then
  (on stderr) `This method is not offered for this agent on this system.` and `Press Enter to close this window.` (no
  scan follows: nothing ran); exit code 1 after Enter.
- No installer or package manager runs (npm is for Claude Code and Codex only, Homebrew for macOS only, and Codex's
  own installer is `standalone`).

### CLI-31 · install reports a tool it cannot find
`P3` · `safe`

**Needs:** a method whose tool this machine lacks: `npm` without Node.js (or `winget` on a Windows without App
Installer). Record the case as `blocked` where every tool is present; do not uninstall a tool for it.

1. `& $cli install --agent codex --method npm; $LASTEXITCODE`

**Expect:**
- `Agents Toolkit: installing Codex (npm)`, then (on stderr) `npm was not found on PATH.` and
  `Press Enter to close this window.` (no scan, as in CLI-30); exit code 1 after Enter.
- A real install through **Install…** on the Installations page is VER-38 in [07-installations.md](07-installations.md).

### CLI-32 · uninstall checks its arguments
`P2` · `safe`

1. `& $cli uninstall; $LASTEXITCODE` (press Enter at the prompt)
2. `& $cli uninstall --agent claude; $LASTEXITCODE`
3. `& $cli uninstall --agent claude --install relative/claude; $LASTEXITCODE`

**Expect:**
- Step 1: `--agent is required.`; step 2: `--install is required.`; step 3:
  `--install: 'relative/claude' is not a full path.`; each on stderr, then `Press Enter to close this window.`; exit
  code 2. Nothing is removed.

### CLI-33 · uninstall removes only an install it finds
`P2` · `safe`

1. `& $cli uninstall --agent claude --install C:\Users\user\no\such\claude.exe; $LASTEXITCODE`

**Expect:**
- `Claude is not installed at C:\Users\user\no\such\claude.exe.` on stderr, `Press Enter to close this window.`; exit
  code 1 after Enter. Nothing is removed; a real removal through **Uninstall…** is VER-40 in
  [07-installations.md](07-installations.md).

### CLI-23 · versions prints every install
`P2` · `safe`

**Needs:** the **three agents** fixture; run it from a Windows Terminal tab on the desktop, whose `PATH` decides the ` [PATH]` marks.

1. `& $cli versions; $LASTEXITCODE`
2. Open Settings → Agents → Installations for each agent and compare.

**Expect:**
- Per agent a line `<Agent>: updates on|frozen (<places>)`; for Codex with its daemon also `  app-server daemon <version>`;
  then one line per install: method (`Native`, `Npm`, `Bun`, `LegacyLocal`, `Homebrew`, `WinGet`, `SystemPackage`,
  `Standalone`, `Script`, `Other`), version (`?` when unknown) and path, marked ` [tray]` for the install the tray
  starts and ` [PATH]` for the one a terminal runs, with ` kept: <versions>` where the tray keeps older builds; an agent
  without installs prints `  not installed`.
- The same installs, versions, marks and freeze state as the page; exit code 0.

### CLI-24 · install-statusline and uninstall-statusline for Claude Code
`P2` · `safe`

These steps point Claude Code's folder at a test folder with `CLAUDE_CONFIG_DIR`, so nothing real changes.

1. `$env:CLAUDE_CONFIG_DIR = "$env:USERPROFILE\agents-toolkit-test\claude-config"; New-Item -ItemType Directory -Force $env:CLAUDE_CONFIG_DIR | Out-Null`
2. `& $cli install-statusline; $LASTEXITCODE` (no settings file yet), then again.
3. `& $cli uninstall-statusline; $LASTEXITCODE`, then again.
4. Write `{"statusLine":{"type":"command","command":"other"}}` into `settings.json`; `& $cli install-statusline; $LASTEXITCODE`.
5. Delete `settings.json`; `& $cli uninstall-statusline`; then `Remove-Item Env:CLAUDE_CONFIG_DIR`.

**Expect:**
- Step 2: `Status line added to …\claude-config\settings.json: C:/…/agents-toolkit-cli.exe statusline` (exit 0, no backup:
  there was no file); the second run prints `Status line already set in …` (exit 0).
- Step 3: `Status line removed from …` (exit 0, a `settings.json.bak-agents-toolkit-*` backup appears, the other keys stay);
  the second run prints `The status line is not this helper's; nothing removed.` (exit 0).
- Step 4: `…\settings.json already has another statusLine; left it unchanged.` on stderr, exit code 3; the file is
  unchanged.
- Step 5: `No settings file; nothing to remove.`, exit 0.

### CLI-25 · install-statusline --agent antigravity
`P2` · `system`

**Needs:** the Antigravity CLI installed; `<home>\.gemini\antigravity-cli\settings.json` backed up.

1. `& $cli uninstall-statusline --agent antigravity`, then `& $cli install-statusline --agent antigravity`.
2. Open the settings file.

**Expect:**
- Step 1 prints `Status line removed from …` and `Status line added to …`; both exit 0.
- `statusLine` is `{ "type": "command", "command": "<install>\agents-toolkit-cli.exe statusline --agent antigravity",
  "stack_with_default": true }` with backslashes (agy runs it through `cmd /c`); the rest of the file is unchanged.

### CLI-26 · --command-path and the argument checks
`P2` · `safe`

1. `$env:CLAUDE_CONFIG_DIR = "$env:USERPROFILE\agents-toolkit-test\claude-config"`
2. `& $cli install-statusline --command-path "C:\Program Files\Test\agents-toolkit-cli.exe"`; read `settings.json`.
3. `& $cli uninstall-statusline` (without the path).
4. `& $cli uninstall-statusline --command-path "C:\Program Files\Test\agents-toolkit-cli.exe"`
5. `& $cli install-statusline --command-path relative\cli.exe; $LASTEXITCODE`; `& $cli install-statusline --agent codex; $LASTEXITCODE`
6. `Remove-Item Env:CLAUDE_CONFIG_DIR`

**Expect:**
- Step 2: the command is `"C:/Program Files/Test/agents-toolkit-cli.exe" statusline` (forward slashes, quoted for the space).
- Step 3: `The status line is not this helper's; nothing removed.` (the command differs). Step 4 removes it.
- Step 5: the first prints `--command-path: 'relative\cli.exe' is not a full path.`, the second
  `--agent: 'codex' is not one of claude|antigravity.`, both on stderr; both exit with 2 and change nothing.

### CLI-27 · A settings file that is not JSON is left alone
`P3` · `safe`

1. `$env:CLAUDE_CONFIG_DIR = "$env:USERPROFILE\agents-toolkit-test\claude-config"`; write `{ not json` into `settings.json`.
2. `& $cli install-statusline; $LASTEXITCODE`; then `Remove-Item Env:CLAUDE_CONFIG_DIR`.

**Expect:**
- `Could not update …\settings.json: Claude Code's settings file is not valid JSON.` on stderr; exit code 1.
- The file still holds `{ not json`; no backup was written; `cli-*.log` has the same line as an `ERR` line of
  `AgentsToolkit.Cli.Commands.StatusLineSettingsCommand`, the error and its stack below it.

### CLI-28 · cli-*.log holds no secrets
`P2` · `safe`

**Needs:** CLI-14 done (a Claude run on a folder subscription).

1. `Select-String -Path "$data\logs\cli-*.log", "$data\logs\app-*.log" -Pattern 'sk-ant', 'CLAUDE_CODE_OAUTH_TOKEN='`

**Expect:**
- No match. The logs name sessions, commands and errors, never a token or a status-line payload's contents.

### CLI-35 · run takes the launch from the running app
`P2` · `agent`

**Needs:** the app running; Claude's configurations include `plan`; the second Claude subscription (`<id>`). Change no
setting in the app until step 3 is done: a save fails while the file is denied.

1. Deny yourself reading the database: `icacls "$data\settings.db" /deny "${env:USERNAME}:(R)"`.
2. `& $cli run --account <id> --config plan`; check the claude command line; `/exit`.
3. `icacls "$data\settings.db" /remove:d $env:USERNAME`; quit the app (tray menu → **Exit**);
   `& $cli run --account <id> --config plan`; `/exit`.

**Expect:**
- Step 2: Claude starts on the subscription with `--permission-mode plan` on its command line although the database
  cannot be read: the running app answered (over the pipe `\\.\pipe\AgentsToolkit-…`). No warning in the terminal.
- Step 3: the same start, read from the database (the app is not running).
