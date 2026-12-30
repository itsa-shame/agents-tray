# The runner protocol

How the CLI's `run` (the runner: the process that starts an agent in its terminal tab and waits for it) and the backend
talk. The clients never speak it: they ask the backend (`sessions.focus`, `sessions.stop` in [methods.md](methods.md)),
and the backend asks the session's runner. C#: `RunnerProtocol` and `Models/Runner*.cs` in
`common/AgentsToolkit.Protocol`, the runner in `backend/src/AgentsToolkit.Cli/Runner`, the backend's side in
`backend/src/AgentsToolkit.Backend/Runners`.

## The connection

- The runner uses the backend's own channel ([README](README.md#the-channel)) and the same messages: JSON-RPC 2.0, one
  per line, both ends may ask.
- It connects after the agent started and says `runner.attach` first, instead of `hello`. The connection stays open
  while the agent runs: the open connection is how the backend knows the runner runs, and the system closes it when
  the runner ends, however it ends. No heartbeat is sent. When the agent ends it says `runner.end`.
- Without a backend (the tray not running) the runner tries the channel every 2 s; when the backend goes (an update, the
  tray quit) it tries again the same way. A backend that refuses the attach (another runner protocol, or a backend from
  before runners) is tried again every 30 s. The runner never starts a backend and never asks one to exit.
- A runner is no client: the backend does not count it when it decides to end ("3 s after its last client"), and sends
  it no notification.
- The runner logs to `cli-*.log` only (its lines come while the agent owns the terminal).

## `runner.attach`

The runner's first message, with the [RunnerAttach](#runnerattach) itself as `params`. The answer is a
[RunnerWelcome](#runnerwelcome). A backend of another runner protocol answers an error (`invalidArgument`).

```json
{"jsonrpc":"2.0","id":1,"method":"runner.attach","params":{"protocol":1,"pid":52010,"agentPid":52014,"agent":"claude","accountId":"main","folder":"C:\\Users\\user\\Projects\\site","can":["focus","stop"],"startedAt":"2026-12-08T12:00:00+00:00","build":"0.8.0+abc1234"}}
```

## `runner.end`

The runner's last request, once its agent ended: `params` `{"exitCode": integer, "stopped": boolean}`, answered with
`null` (the runner waits 1 s at most, and first for any request it is still serving, so a stop is answered before the
run ends). A run ends with 0 after a stop the backend asked for, else with the agent's code. On macOS the backend then
closes the runner's Terminal window once nothing runs in it when the run ended with 0 (Terminal's default profile keeps
it, "[Process completed]"); a failed run keeps its window and its last output, as Windows Terminal keeps such a tab.
Linux terminals close on their own.

## The backend's requests

A session belongs to the runner whose `pid` is the session's process or an ancestor of it (the agent itself, or a
script in between such as npm's shim), up to 8 levels. The runner checks that the process is its own before it acts
and answers `invalidArgument` otherwise. The backend asks only for what the runner's `can` lists; a runner that refuses,
fails or does not answer in time leaves the work to the backend's own way.

### `runner.focus`

Selects the runner's terminal tab and names the window to bring forward. 3 s to answer.

| Parameter | Type |
|---|---|
| `pid` | integer: the session's process |

Result: [RunnerFocusResult](#runnerfocusresult).

### `runner.stop`

Ends every process of the session, orphans included, but the runner itself and `spare` with everything below it (the
backend, when it was started from a terminal inside the session). The runner then ends as a success, so the terminal
closes the tab. 10 s to answer. With `closeWindow`, a Windows runner whose console is a Windows Terminal tab then
posts WM_CLOSE to that tab's window (its pseudo console's owner: the right window even when several are open); the
terminal asks first when other tabs are open. Elsewhere the run's window is its own and closes with the run; an IDE
launch's window is closed by the IDE's plugin ([ide-helpers.md](ide-helpers.md#close)).

| Parameter | Type |
|---|---|
| `pid` | integer: the session's process |
| `spare` | integer: the backend's process |
| `closeWindow` | boolean, optional (false): once the run ended, close the whole window that holds the runner's tab (the Stop setting `closeWindow`); a runner before it ignores it |

Result: [RunnerStopResult](#runnerstopresult).

### `runner.type`

One attempt to paste a prompt into the agent's input, as one bracketed paste: the user reads and sends it
([docs/open-session](../open-session/PLAN.md)), or with `send` the runner presses Enter. Control characters but line breaks and tabs are dropped, so nothing
in the text can end the paste and press a key. The runner then looks for the text, or for the agent's placeholder of a
long paste, on the console's screen for up to 3 s (twice that when it pastes again), and it must stay there for 1.5 s:
an agent may show its input for a moment and then put a question over it. With `send` it must stay for 3 s, and only then
Enter is pressed: on a question it would be an answer. An attempt after such a one first looks whether the prompt is back
before it pastes again. The backend allows 12 s and decides about another attempt. The text is never logged.

| Parameter | Type |
|---|---|
| `text` | string: the prompt; one with nothing to show is `invalidArgument` |
| `secondUnfolds` | boolean, optional (false): the agent shows a folded paste in full when it is pasted once more (Claude Code), so the runner does that |
| `send` | boolean, optional (false): press Enter once the prompt has stayed on the screen |

Result: [RunnerTypeResult](#runnertyperesult).

## What a runner can do, per system

| System | `can` | How |
|---|---|---|
| Windows | `focus`, `stop`, `type` | The runner puts itself in a job object before it starts the agent, so the agent and everything it starts are in it from their first instruction (a process that asks to break away may). Stop ends the job's processes, in rounds while new ones appear. Focus: the runner's console window is the pseudo console Windows Terminal owns; its owner is the terminal window. The tab is the one titled like the runner's console (UI Automation, a tab-item condition the terminal evaluates); when none or several are, the console takes a unique title for a moment and the tab that shows it is selected. The window's handle goes back for the client to activate. Type: the runner shares the agent's console, writes the paste into its input (`WriteConsoleInput`) and reads its screen. When the job cannot be made, `can` is empty. |
| macOS, Linux | `stop`; `type` for a run with `--ticket` | The runner's process group is the session's: a Linux terminal runs the runner as the leader of a session of its own; on macOS it replaces the shell of a Terminal tab, whose `login` leads the group; a shell with job control gives it a group of its own. The agent and what it starts stay in that group, orphans too. Stop ends the group, but the runner and its ancestors (`login`), and every process below one of its members (a tool that started a session of its own), in rounds, with SIGKILL (from `ps -A -o pid=,ppid=,pgid=,comm=`). A runner whose group holds other commands of the shell that ran it (a script) offers no `stop`. No `focus`: the clients bring the session forward themselves (they have the user's click; macOS Terminal by its tab's tty, Hyprland by `hyprctl`). `tty` names the runner's terminal for `runner.end`. Type: a run with a ticket puts the agent on a pseudo terminal of its own (`pty-child` leads the session there and becomes the agent), passes keys, output and the window's size through, and keeps a model of the screen; every other run has the terminal itself. |

## A server's session

An agent on a server (`docs/remote-agents/PLAN.md`, Launching) has two runners, one on each machine, both of this
protocol:

- **The local runner**, `run --machine <id> --launch <launch id> [--new --server-cwd <folder>]`, in the launch method's
  terminal or IDE here. Its program is not an agent but `ssh -F <the tray's SSH configuration> -t -o
  ServerAliveInterval=5 -o ServerAliveCountMax=3 agents-toolkit-<id> -- exec .local/lib/agents-toolkit/current/agents-toolkit-cli
  attach <launch id> [--new --cwd <folder>] --agent … --account … [--config …] [--resume …]` ([relay.md](relay.md#agents-toolkit-cli-attach)),
  wrapped as an agent is: the Windows job holds ssh, the Unix process group is the runner's, it attaches to the local
  backend with `machine` and `launch` set and `agentPid` = ssh's process. Like an IDE's terminal it first uses up the
  launch's one-time pass (`<data>/ide/launches/<id>`, written by the backend for every launch on a server): a terminal
  restored and run again starts nothing. The backend asks it `runner.focus` / `runner.stop` with ssh's pid.
- **The server's runner**, `run --cwd <folder> … --server-launch <launch id>`, the program of the launch's tmux session
  on the server. It attaches to the server's backend with `serverLaunch` set; that backend names the launch on the
  session it scans (`ActiveSession.launch`), which is how the local backend knows which terminal here shows which session
  there (machine + launch), and marks a session no local runner shows as detached. On a server `run` protects tokens with
  the data folder's key file after checking for OpenSSL, as the server's backend does, and puts `~/.local/bin` first on
  PATH.

| What happens | Then |
|---|---|
| Stop from the card | the local backend asks the server's backend `sessions.stop`; its runner ends the agent's process group, its `run` ends, the tmux session ends, `attach` and ssh exit 0; the local backend then sends the local runner `runner.stop` (pid = ssh's): it ends ssh if it is still there and ends as a stop (0), so the tab closes even where ssh crashed on its way out |
| The agent ends by itself | as above without the stop: ssh exits 0 and the local runner with it |
| The terminal is closed, the connection drops | ssh ends (a lost connection within about 15 s), the local runner ends with ssh's code and says the agent goes on there; the session is detached on the card |
| `sessions.attach` | a new local runner with the same launch and no `--new`: `attach` joins the running session (tmux redraws its screen); a session gone meanwhile ends `attach` with code 4 and the local runner says so and keeps its window until Enter |
| The server's backend restarts | the server's runner attaches to the new one within 2 s; the local backend's link reconnects |
| A ssh that ended with an error while a stop was coming | the local runner waits up to 2 s for `runner.stop` before it ends with ssh's code |

## Types

### RunnerAttach

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `protocol` | integer |  | the runner protocol it speaks (now 1) |
| `pid` | integer |  | the runner's process |
| `agentPid` | integer |  | the process it started (the agent, or the script that starts it) |
| `agent` | [AgentKind](types.md#agentkind) |  | |
| `accountId` | string |  | the subscription of the launch |
| `folder` | string |  | the launch's folder |
| `can` | string[] |  | the requests it serves: `focus`, `stop`, `type` |
| `startedAt` | date-time |  | when it started the agent |
| `build` | string | yes | the build it was made from (`<Version>+<commit>`) |
| `tty` | string | yes | its terminal device on macOS and Linux (`/dev/ttys003`, `/dev/pts/2`); null on Windows |
| `launch` | string | yes | the IDE launch request it came from (`run --launch <id>`, [ide-helpers.md](ide-helpers.md)): the backend asks that IDE's helper to show its tab; null in a terminal. The local runner of a server's session names that session's launch here, in a terminal too |
| `machine` | string | yes | the local runner of a server's session (`run --machine`): the server; null for an agent of this computer |
| `serverLaunch` | string | yes | on a server, the launch of the tray's tmux session the run serves (`run --server-launch`, started by `attach`); null elsewhere |
| `ticket` | string | yes | the launch's ticket (`run --ticket`): the backend types the prompt waiting for it; null for a launch without a prompt |

### RunnerWelcome

| Field | Type | Meaning |
|---|---|---|
| `protocol` | integer | the runner protocol the backend speaks |
| `backendPid` | integer | the backend's process |

### RunnerFocusResult

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `selected` | boolean |  | its tab is the selected one of its window now |
| `window` | integer | yes | the top-level window that shows the session (Windows: its handle), for the client to bring to the front |

### RunnerStopResult

| Field | Type | Meaning |
|---|---|---|
| `ended` | integer | how many of the session's other processes it ended |
| `started` | integer | how many other processes the session had |

### RunnerTypeResult

| Field | Type | Meaning |
|---|---|---|
| `outcome` | string | `typed`: the input shows the prompt; `folded`: it holds the prompt behind a placeholder; `notReady`: the agent does not read single keys yet, nothing was pasted; `ignored`: the agent read the paste and shows nothing of it (a question before its input); `unread`: the agent has not read the paste yet, so another attempt could double it; `sent`: the prompt stood in the input and Enter was pressed on it, as `send` asked |
