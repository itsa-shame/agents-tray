# An agent opens a session for another agent

An agent asks the tray to open a full interactive session (any agent, subscription and folder) with a prompt already
typed into its input. The user reads the prompt, changes it if needed and sends it. An agent whose token allows it may
have the prompt sent too, in the open terminal. A headless mode (step 5) runs the agent without a terminal and gives its
answer back to the caller. Which agent may do what say the user's tokens ([docs/mcp-tokens](../mcp-tokens/PLAN.md)).

## The way of a prompt

1. The agent calls the tool `open_session` of the tray's MCP server (`agents-toolkit-cli mcp`).
2. The MCP server calls the running backend's [`launch.openSession`](../protocol/methods.md#launchopensession).
3. The backend keeps the prompt in memory under the launch's ticket and opens the subscription's launch method as for any
   launch. The prompt is never on a command line.
4. The CLI's `run` starts the agent in the tab and attaches to the backend with the ticket (`--ticket`).
5. Once the agent's input is ready, the prompt is pasted into it. Enter follows only for a caller that may send.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| 1 | The runner types the prompt; no agent's own prefill is used. | Claude Code's `--prefill` is hidden and undocumented; Codex and Antigravity document only a prompt that is sent at once. One way serves all three. |
| 2 | The prompt goes in as a bracketed paste. Enter is typed only for an agent whose token allows it (since 2026-12-30), and only on a prompt that has stayed on the screen. | A line break in a paste does not send the message; the user stays the one who sends unless they gave that away. |
| 3 | The runner pastes and then reads the console's screen for the prompt or the agent's placeholder. Not there: it waits and tries again; after the time limit the prompt is offered in the tray to copy. Claude Code's first status line call and Antigravity's `agent_state` `idle` say when to begin; Codex gives no sign, so the screen decides. | Before the input an agent may show a trust question, a sign-in or an update menu. The spike's questions and menu ignored a bracketed paste, so an early one is lost, not harmful. |
| 4 | A folded prompt is unfolded or goes to a file. Claude Code: the same paste once more when the screen shows the placeholder. Codex and Antigravity: a prompt over their limit goes to a file, and the input gets one line that names it. | Agents fold a long paste into a placeholder, which the user cannot check before sending. |
| 5 | Agents reach it through an MCP server, not a shell command. | A prompt of many lines needs no shell quoting, and Codex's sandbox refuses its commands the backend's pipe, while an MCP server Codex starts opens it. |
| 6 | The caller names an existing subscription and launch configuration; it cannot pass flags or variables. | An agent must not give another one more rights than the user has set up. |
| 7 | The number of sessions opened by agents within a time window is limited; over it the call is refused with the reason. | A looping agent would otherwise fill the desktop with tabs. |
| 8 | The feature is off until turned on in the settings. | It writes an MCP server into the agents' settings and lets agents open windows. |
| 9 | Headless is a tool and a backend method of its own, not a flag of `open_session`. | It differs in what matters: the prompt is sent without the user, no tab opens, the answer goes to the caller. The user can allow one and not the other. |
| 10 | A ticket names the launch to its runner; the IDE launches' `--launch` is not reused. | Agent, subscription and folder do not tell two launches in one folder apart, and `--launch` makes focus ask an IDE. |
| 11 | An agent on a server opens sessions and runs agents on that server only. | A server is trusted less than the user's computer: what runs there must not open windows or start agents here. The machine protocol has no call in that direction. |

## Steps

Each step ends with its tests and a check on the target system.

1. **Spike on Windows** (done, results below). The runner's console is the agent's: `WriteConsoleInput` from the parent process. For each of
   Claude Code, Codex and Antigravity:
   - a paste of several lines, with Cyrillic and quotes, arrives whole and is not sent;
   - the length from which the agent folds the paste;
   - the sign of a ready input: the first status line call (Claude Code, Antigravity), the console's screen or modes
     (Codex), and that it does not come while the trust question is open;
   - whether an MCP server started by a sandboxed Codex reaches the backend's named pipe.
2. **Runner, Windows** (done). [`runner.type`](../protocol/runner.md#runnertype), offered in `can`: one attempt a
   request, with the check on the screen and the second paste for Claude Code. Control characters of the prompt are
   dropped, so nothing in it can end the paste and press Enter. Unit tests; the runner's own code run against the three
   agents in a hidden console, its first attempt right after the start: three lines (Claude Code, Codex), 12 lines
   (Antigravity) and 40 lines (Claude Code, unfolded) landed once within 1.1 s, 40 lines in Antigravity stayed folded,
   Claude Code's trust question answered `ignored`.
3. **Backend** (done). `launch.openSession`: the launch with its ticket, the prompt typed by the
   runner that brings the ticket, attempts repeated while the answer is `notReady` or `ignored` (10 minutes), never
   after `unread`. The call answers with the prompt's fate, or with `waiting` after 45 s. At most 5 sessions in 10
   minutes. A prompt the input would fold goes to `<data>/prompts`, kept a week. A server's subscription is refused
   until step 8. Checked end to end in hidden consoles with a backend of its own data folder: Claude Code (40 lines),
   Antigravity, Codex short and through a file; Codex's update menu held the prompt back until Esc, then it landed once.
   In a real Windows Terminal window Claude Code had the prompt 0.7 s after the call. An IDE's terminal and the e2e
   emulators go with step 7.
4. **MCP server** (done). `agents-toolkit-cli mcp` (stdio) with `open_session` and `list_targets` (subscriptions and launch
   configurations by id or name; of a configuration's variables only the names, a value may be a key). It speaks through
   the repository's own `RpcConnection`, so no MCP library was added. It never starts a backend: without the tray the
   agent is told to ask for it. A refusal names what exists, so the model can correct itself. Checked with a real agent:
   Claude Code in print mode, asked to hand a task over, called `open_session`, and Codex opened with the prompt in its
   input. The entry in the agents' settings comes with its switch in step 7.
5. **Headless** (done). `launch.runHeadless`, `launch.headlessRun`, `launch.stopHeadless`; the tools `run_headless` (waits
   45 s, then gives the run's id), `headless_result`, `stop_headless`. `claude -p`, `codex … exec -`, `agy -p` with the
   prompt through standard input, one JSON answer read per agent. At most 3 at once, 20 an hour, an hour each; answers
   kept 6 hours. The backend stays while a run goes on and ends its runs when it exits. A caller inside a run is
   refused, told by its process's parents (an agent that runs its MCP servers from a daemon escapes that; the limits
   hold). Checked with the three real agents.
   **What a run may do is decided by the agent's own settings as well as the launch configuration**: in the check
   Codex with "Read-only" changed nothing, while Claude Code and Antigravity, whose own settings allow edits, wrote a
   file without any configuration. The settings' help and the tool say so.
6. **When and how to use the tools** (done). In the tools' descriptions and the server's instructions, which every
   agent reads with the server. Since 2026-12-30 a token can also bring a skill with the whole way in it
   ([mcp-tokens](../mcp-tokens/PLAN.md#the-skill)).
7. **Settings and the tray** (done). Tokens on Agents > MCP server in the three clients (until 2026-12-30 two boxes for
   every subscription); the backend refuses what a token does not allow and keeps the MCP server in the settings of the
   subscriptions that have one (`ToolsConnections`). A prompt that did not get in is offered to copy (`launch.promptNotTyped`). A headless run is a
   row among the sessions, marked "no terminal": a click does nothing, Stop ends the run and its caller is told.
8. **Servers** (done). One way serves both callers: the server's part makes the session in the tray's tmux with no
   terminal (`attach --new --detached`) and types the prompt through the session's runner there.
   - *An agent here, a server's subscription*: the folder must have its copy on the server; a terminal here attaches at
     once, because the agent may ask something before its input. `list_targets` names a server's subscriptions
     `<server>/<id>`; a plain name means this computer's first.
   - *An agent on the server*: its entry runs `mcp --server`, which asks the server's part. Its sessions wait on the
     card as detached, and no window opens here.
   - Headless runs work both ways, in the server's part, within its own limits.
   - The server follows the setting of the computer that links it.
   Checked by `RemoteOpenSessionsTests` against a real sshd and tmux (Ubuntu 26.04) with a stand-in for Claude Code, and
   by `RealRemoteOpenSessionsTests` with the real Codex on an Ubuntu 26.04 machine with systemd (2026-12-30).
9. **macOS and Linux: the study** (done). A pseudo terminal of the runner's own, below.
10. **macOS and Linux: the build** (done). `Runner/Unix/Pty`: `PtySession` (the pass-through and the paste),
    `ScreenModel` (what the terminal shows), `pty-child` (takes the terminal and becomes the agent). Only a launch with a
    ticket runs so. Checked end to end on Ubuntu 26.04 and macOS 26.6 (Apple silicon) with Claude Code (3 and 40 lines)
    and Codex (3 lines, a file); resizing, Ctrl+C and the exit code come through. Antigravity stood in its first-run
    setup on both and was not checked there. Not looked at yet: focus by the session's tty on macOS.

## A prompt that seems to be there

Codex shows its input for a moment and then puts its update menu or its hooks' review over it: the first build took such
a prompt for typed. A prompt now counts once it has stayed on the screen for 1.5 s, and an attempt after one that was
covered first looks whether the prompt is back, so it is not pasted twice.

## The study: Linux

Ubuntu 26.04 (GNOME, Wayland, kernel 7.0), 2026-12-29. A script ran the agent behind a pseudo terminal of its own.

- `TIOCSTI` is out: the kernel has it off (`dev.tty.legacy_tiocsti = 0`). Ptyxis, the system's terminal, has no remote
  control, and tmux is not installed by default. A pseudo terminal in the runner works with every terminal and IDE.
- Codex 0.172 (12 lines) and Claude Code 2.1.346 (3 lines; 40 lines folded) took the paste and sent nothing; the
  window's size, Ctrl+C and the exit code came through. Claude Code's trust question ignored the paste. Antigravity
  stood in its first-run setup and was not checked.
- Searching the agent's output for the prompt is not enough: Claude Code draws only the cells that change, and its three
  lines were found only after a full redraw. The runner needs a small model of the screen.
- Only a launch with a ticket needs the pseudo terminal; every other launch can stay as it is.
- To look at when building: the agent's terminal is then not the tab's, so what goes by the session's tty (macOS's
  focus, closing Terminal's window) must take the runner's; Stop by the process group, since the agent leads its own.

Not pursued on macOS, since the pseudo terminal serves there too: iTerm2's `write text … newline NO`, `TIOCSTI`.
Terminal's own AppleScript always presses Enter.

## What is left

- Claude Code and Antigravity on a real server: only Codex was checked there.
- A prompt in an IDE's terminal; Antigravity on macOS and Linux; focus by the session's tty on macOS.

## Open

- Whether the new session tells the caller anything back. Not in the first version.

## Spike results

Windows, 2026-12-29: Claude Code 2.1.358, Codex 0.178.0, Antigravity CLI 1.6.5, each in a hidden pseudo console with
a parent process that wrote the paste (`ESC[200~`, the text with CR line breaks, `ESC[201~`) by `WriteConsoleInputW`.
Nothing was sent to a model.

| | Claude Code | Codex | Antigravity |
|---|---|---|---|
| Three lines, Cyrillic, quotes, `$`, backticks | whole, not sent | whole, not sent | whole, not sent |
| Shown in full | 3 lines; one line of 700 characters | 12 lines (380 characters) | 12 lines (380 characters) |
| Folded | 6 lines; one line of 1500 characters | 40 lines (1270 characters) | 40 lines (1270 characters) |
| The same paste again | unfolds it, one copy (40 lines) | not tried | not tried |
| Paste into a question before the input | trust question: ignored | update menu: ignored | trust question: ignored |
| First status line call | 0.3 s with the input; none during the trust question | has none | also during the trust question, with `agent_state` `initializing`; `idle` with the input |
| The paste found on the screen by the parent | yes | yes | yes |

- The console's modes do not tell the input from a question: they are the same in both.
- Codex's update menu opens with "Update now" selected, so an Enter there would start `npm install`. The runner types
  none. `-c check_for_update_on_startup=false` starts Codex without the menu.
- The backend's pipe: refused (access denied) to a command under `codex sandbox`, opened by an MCP server that Codex
  started.
- Folding limits: Codex above 1000 characters whatever the lines; Antigravity above 12 to 19 lines or 800 to 1009
  characters.
- Not covered: the IDEs' terminals, a sign-in screen.
