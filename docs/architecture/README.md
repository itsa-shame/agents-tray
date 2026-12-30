# Architecture

Two pictures of the same app: everything on one computer, and an agent on a server. Both are simplified: they show
which parts talk and what moves between them, not every type. The details are in [data-flow.md](data-flow.md) (how
data moves, the files outside the repository), [clients.md](clients.md) (each client's shell per OS) and in
[the protocol](../protocol/README.md).

## On one computer

![The client, the backend, IDE plugins, the runner and the agent in its tab, and the agent's files](local.svg)

| Part | What it is |
|---|---|
| Client | The tray icon, the card and the settings: WinUI on Windows, AppKit and SwiftUI on macOS, GTK on Linux. It holds no logic of its own |
| Backend | `agents-toolkit-backend`, one process per user, started by the client when it needs it and gone a few seconds after its last client. Sessions, subscriptions, installs and launches live here; the settings are a SQLite database in the data folder |
| Runner | `agents-toolkit-cli run`, the process in the agent's terminal tab: it starts the agent with the subscription's environment and waits for it |
| Agent | Claude Code, Codex or Antigravity: the vendor's own CLI, unchanged |
| IDE plugins | A VS Code extension, a JetBrains plugin and a LazyVim plugin, installed by the tray: an IDE cannot be told from outside to run a command in its terminal |
| Agent files | What the agents write themselves: session files, transcripts, and the status line they hand to `agents-toolkit-cli` |

| Arrow | What moves |
|---|---|
| Client ↔ backend | [JSON-RPC](../protocol/README.md) over a named pipe (Windows) or a Unix socket (macOS, Linux). The client asks; the backend also notifies |
| Backend ↔ runner | The [runner](../protocol/runner.md) attaches on the same channel once its agent runs. The backend asks it to bring the tab forward or to stop the agent with everything it started |
| Backend ↔ IDE plugins | The plugins [attach](../protocol/ide-helpers.md) on the same channel. The backend asks one to open, focus or close an agent's terminal tab. For a plain terminal the backend opens the tab itself |
| Runner → agent | Starts it: the executable chosen in Installations, the subscription's folder, the launch configuration's flags and variables |
| Agent → agent files, backend → agent files | The agent writes; the backend scans those files and the running processes. That is where sessions, their state and the limits come from |
| Agent → providers | The only traffic to the model providers. The tray asks them nothing; its own network use is the public version lists of the Installations page |

## With a server

In development: [the plan](../remote-agents/PLAN.md) has the decisions, the stages and their state.

![This computer and a server joined by SSH over three channels; only the agent on the server talks to the providers](remote.svg)

The agent's CLI, its sign-in and its traffic are on the server. This computer shows the session, steers it and keeps
the project's files in step with a copy there. Nothing but SSH runs between the two, and neither side opens a port to
the network: the one port there is, the shared memory's on a server, listens on loopback only
([below](#shared-memory)).

| Channel | What moves |
|---|---|
| `ssh -t` | The session's screen and input. The local runner wraps this `ssh` (into the server CLI's `attach`), so the tab is focused and closed as a local one is. The agent runs inside the tray's own tmux on the server and outlives the connection: with no terminal here the card marks the session detached, and a click opens a terminal that attaches again. A sign-in and a CLI's install, switch or uninstall on the server take the same way: a terminal here running the command the server's backend names |
| JSON-RPC over `ssh` | State and commands, in the machine protocol. The server runs its own part (`agents-toolkit-server`: the same machine code the backend runs for its own computer, no desktop parts); the local backend reaches it through `agents-toolkit-cli relay`, one connection per server kept up while the tray runs, and adds the server's sessions, subscriptions, usage and installs to its own answers without ever waiting for them; a call about the server's data goes to the server. The clients still talk to the local backend only |
| Mutagen, git | Files both ways between the folder and its copy (`ssh` again: Mutagen's daemon runs beside the local backend and starts its agent on the server through the tray's SSH configuration). What git ignores stays on each side, and so does `.git`: branches, tags and `HEAD` travel by git's own transport (`git push` / `git fetch`), a ref changed on one side moving the other, one changed on both reported and never merged. A launch in a folder waits for its first pass, and an agent's turn ending there brings its edits here at once ([folders](../protocol/methods.md#folders)) |

A server is set up from its address and a login, over the same SSH: the local backend sends each step's script
through `ssh` (the root steps elevated with the login's password, which never leaves its memory and the pipe to
`sudo`), installs the server part it carries and the agents under a dedicated user, then checks the relay. Updates and
cleaning go through a root helper the service user may run without a password; a clean removes everything the setup
added. The clients only ask the local backend and show its steps ([methods](../protocol/methods.md#adding-updating-and-cleaning-a-server)).

## Shared memory

One memory for every subscription and agent ([the plan](../shared-memory/PLAN.md) has the decisions and what was
measured). It is optional and off at first.

| Part | What it is |
|---|---|
| Store | [ai-memory](https://github.com/akitaonrails/ai-memory), a program of its own: a Markdown wiki with a full-text index in SQLite. The tray downloads its pinned build when shared memory is first turned on (checked against a SHA-256) and the backend runs it as a child on a loopback port, from its first client until it ends. Its build and data are in `<data>/memory` |
| A connected subscription | Its agent folder carries two entries the tray writes with editors of its own: an MCP server (the store's stdio bridge) and hooks (the store's program, called at a session's start, end and steps). Both name the program and the data folder, never an address or a token. On the computer that runs the store the MCP server is started through the tray's CLI (`agents-toolkit-cli memory-bridge`), which records which agent and subscription wrote a page ([docs/memory-browser](../memory-browser/PLAN.md)). **Connect to common memory** is set per subscription; unticked, the entries are taken out |
| A server | Runs the store's Linux build as a client only. The relay's `ssh` carries a forward (`-R`) from a loopback port of the server to the store's loopback port here; the server's data folder holds that address and a key of its own, which the backend issues for the machine and revokes when shared memory is turned off or the server is removed. A folder's copy on the server is filed under the project its local folder has, through routes in the service user's `~/.ai-memory.toml` |

The store is reachable only while the link is up: on a server an agent's tool call then fails within seconds, the
session goes on, and what the hooks recorded waits in a local queue until the link is back. Skills, rules, subagents
and MCP servers are not the store's: they are files of each agent's folder, which the shared toolkit keeps in step
across the connected subscriptions, each written the way its agent keeps it
([docs/shared-toolkit](../shared-toolkit/PLAN.md)).

## Shared toolkit

One set of skills, rules, subagents and MCP servers for every connected subscription ([the plan](../shared-toolkit/PLAN.md)
has the decisions). It is optional and off at first.

| Part | What it is |
|---|---|
| The set | In `<data>/toolkit`: each entry in a form no agent owns, by kind and name, with what each folder held at the last pass. The backend's `ToolkitHost` runs a pass two seconds after a connected folder changes (a watch on the toolkit's paths only), when a subscription or the setting changes, at a server's link and every minute while one is linked |
| A pass | Reads every connected folder, plans with the set what each needs (`ToolkitPlanner`, pure), backs up what it will replace or remove, writes each entry in its agent's own form, then records what each folder holds. An entry changed differently in two folders, or a folder that lost many entries at once, becomes a conflict: nothing of it is written until a variant is chosen |
| A server | Its folders only receive, and only what the user let the server have for a launch (`ServerAccess`, [server-access](../server-access/PLAN.md)): nothing changed there comes back, and what was given goes after the launch's session. Written through the machine contract (`machine.toolkit.*`, [relay.md](../protocol/relay.md)) by its own server part, with its OS deciding what fits. It follows one computer's toolkit, whose install id it keeps; another computer's toolkit leaves it alone |
| The history | In `<data>/toolkit-history` ([its plan](../toolkit-history/PLAN.md)): `ToolkitJournal` records every change of the set (a pass that took an edit, the first merge, a join, a settled conflict, a restore, an undo, turning off) as the difference between its head and the saved set, with the folders the entries came from; values are stored once by hash. A restore or an undo writes the older value into the set and lets an ordinary pass carry it, so a folder edited meanwhile meets it as a conflict. Diffs are made in Core (`LineDiff`, `EntryDiff`), an MCP server's values masked; the clients only draw them |
