# The backend protocol

How a client talks to `agents-toolkit-backend`: the channel, the messages, the JSON, every method and type. Each client
implements it by hand from this description; nothing is generated.

- [methods.md](methods.md): the methods, by area, with their parameters and results.
- [runner.md](runner.md): the CLI's `run` on the backend's channel while its agent runs (attach, focus, stop); clients
  do not speak it.
- [relay.md](relay.md): how the local backend reaches a server over ssh (the tray's SSH configuration, host keys, the
  CLI's `relay`), the server part (`agents-toolkit-server`) with the machine protocol it answers, and the CLI's askpass
  question; clients do not speak it.
- [ide-helpers.md](ide-helpers.md): the files the backend and the IDE helpers (VS Code extension, JetBrains plugin)
  exchange to start an agent in an IDE's terminal; clients do not speak it.
- [types.md](types.md): every type they carry: enums, closed hierarchies, objects with their fields.
- [samples.md](samples.md): the protocol's samples as JSON.

The reference implementation is C#: the types in `backend/src/AgentsToolkit.Domain` and `common/AgentsToolkit.Protocol/Models`,
the JSON rules in `common/AgentsToolkit.Protocol/Json/ProtocolJson.cs`, the method names in `BackendProtocol.cs`, the
methods in the API interfaces (`common/AgentsToolkit.Protocol/Api`), the connection in `common/AgentsToolkit.Client`. Its tests
(`common/AgentsToolkit.Protocol.Tests`) pin the JSON.

| Client | Where it implements the protocol |
|---|---|
| Windows (WinUI, C#) | uses the C# implementation itself (`common/AgentsToolkit.Client`, `common/AgentsToolkit.Protocol`) |
| macOS (Swift) | `frontend/macos/Sources/AgentsToolkitProtocol`: `Models/` (types; `WireTypes.swift` lists them by name), `Api/` (`BackendProtocol.swift`: version and method names; `BackendAPI.swift`: the calls), `Wire/`, `Rpc/`, `Transport/`, `Client/` |
| Linux (Python) | `frontend/linux/src/agents_toolkit/protocol`: `models.py` (types), `api.py` (methods), `_wire.py` (JSON), `rpc.py`, `connector.py`, `backend.py` |
| The CLI (C#) | `backend/src/AgentsToolkit.Cli/Commands/BackendLaunchSettings.cs` (`launch.settings` only), `backend/src/AgentsToolkit.Cli/Runner/RunnerSession.cs` (the [runner protocol](runner.md)), `AskpassCommand.cs` (`askpass.password`) and `RelayCommand.cs` (bytes only, [relay.md](relay.md)) |
| A server's part (C#) | not this protocol: the local backend reaches a server in the machine protocol over `ssh … relay` (`backend/src/AgentsToolkit.MachineHost`, `backend/src/AgentsToolkit.Backend/Machines/SshRelayConnector.cs`, [relay.md](relay.md#the-machine-protocol)) |

## Changing the protocol

One change carries all of it: the C# types and methods; `BackendProtocol.Version` raised when a method's name,
parameters or result change in a way an older client cannot read; these documents; the macOS and Linux clients; the
samples (`Samples.cs`) and the clients' copies of them (`frontend/linux/tests/fixtures/protocol.json`,
`frontend/macos/Tests/Fixtures/`). A field added with a null default is read by older clients as left out; they keep
working without a version change.

In the backend a method is a class of its own: an endpoint (`IRpcEndpoint` in `AgentsToolkit.Protocol`, with the bases
`RpcEndpoint<TResult>` and `RpcEndpoint`) that names the method, reads its parameters by name and makes one call of
the API. It sits in its feature's `Endpoints` folder of `AgentsToolkit.Backend`, named after the method's constant
(`SubscriptionsRenameEndpoint` for `subscriptions.rename`); the machine protocol's are in
`AgentsToolkit.MachineHost/Rpc/Endpoints` with the `Machine` prefix. No list names them: the backend finds the classes
of its assembly by reflection at its start, and two classes of one method stop it there. A test holds the constants
of `BackendProtocol` against the methods served, so a constant without its class fails it.

Version now: **5** (5: the copy between agents and a new subscription's sources are gone, replaced by the shared
toolkit (`docs/shared-toolkit/PLAN.md`, U6): `subscriptions.transferPreview`, `subscriptions.transfer` and the
`sources` of [`subscriptions.addWithFolder`](methods.md#subscriptionsaddwithfolder); a client of 4 would call them. New in
5: the shared toolkit's [`toolkit.*`](methods.md#toolkit) methods, the notification `toolkit.changed`,
[`subscriptions.setSharedToolkit`](methods.md#subscriptionssetsharedtoolkit), and `sharedToolkit` on
[Account](types.md#account) and [AppConfig](types.md#appconfig). Added to 5 without a version change (the toolkit's
history, `docs/toolkit-history/PLAN.md`): [`toolkit.history`, `toolkit.change`, `toolkit.restore`, `toolkit.undo`,
`toolkit.clearHistory`](methods.md#history) and [ToolkitInfo](types.md#toolkitinfo)'s `lastChange`.
4: a server's data in the answers, [below](#machines): the subscription keys of tile looks,
launch-method choices, default subscriptions and a scan's usage, `machineId` on pins, `servers` in
[PublishedState](types.md#publishedstate) and [SessionsSnapshot](types.md#sessionssnapshot), a machine's `connection`
on `machines.list` and `machines.changed`, `machineId` on `installations.cachedFeed` and `installations.feed`, the
`launch.*Command` methods; 3: machines: `machines.list`, a `machineId` on sessions, subscriptions,
installs, launch configurations and usage and on every call about one of them, the `machineUnavailable` error; 2: launch
methods: `launch.apps`, `launch.installHelper`, `settings.setSubscriptionLaunch`, `launch.helperSilent`, the
`appMissing` and `helperMissing` launch outcomes). Added to 2 without a version change: `launch.settled` and
`started`'s `launchId`, `helperSilence`'s `launch`, `launchApp`'s `restartPending`. Added to 3 without a version change:
the `unsupported` error (a server-mode backend's refusal; an older client reads it as `failed`), the CLI's
`askpass.password` ([relay.md](relay.md)), and setting a server up: `machines.hostKey`, `trustHostKey`, `publicKeys`,
`createKey`, `probe`, `setUp`, `update`, `clean`, `remove`, `cancel`, `endSession` and the notifications
`machines.progress` and `machines.changed` ([methods.md](methods.md#adding-updating-and-cleaning-a-server); all new, so an older client
simply does not call them). Added to 4 without a version change (agents on a server): [ActiveSession](types.md#activesession)
`launch` and `detached`, [SessionFocusOutcome](types.md#sessionfocusoutcome) `localPid`,
[`sessions.attach`](methods.md#sessionsattach), `launch.prepareFolder` (asked of a server's backend only), the runner's
`machine` and `serverLaunch` ([runner.md](runner.md#a-servers-session)); `launch.launch` of a server's subscription
starts the agent there, and `sessions.focus` of a server's session goes to the terminal here that shows it (both were
`unsupported`). Added to 4 without a version change (folder mappings, stage R6): the `folders.*` methods and the
notification `folders.changed` ([methods.md](methods.md#folders)), the [LaunchOutcome](types.md#launchoutcome) case
`folderNotMapped` (a launch on a server in a folder without a mapping), `accessNotGiven` (added to 5 the same way: a launch
on a server nobody was asked about, with `access` of [LaunchRequest](types.md#launchrequest)), and the server-only `folders.prepareCopy`,
`copyRefs`, `moveCopyRefs`, `setAsideInCopy`, `removeCopy`. Added to 4 without a version change (the clients' screens,
stage R7): [`machines.rename`](methods.md#machinesrename). Added to 4 without a version change (the folders' pages):
[FolderState](types.md#folderstate) `syncedAt`, `syncedFrom`, `historyMovedAt`, `historyMovedFrom`, and
[`folders.mutagen`](methods.md#foldersmutagen). Added to 4 without a version change (the shared memory,
`docs/shared-memory/PLAN.md`): [`memory.info`](methods.md#memoryinfo), [`memory.setEnabled`](methods.md#memorysetenabled),
the notification `memory.changed`, [AppConfig](types.md#appconfig)'s `sharedMemory`,
[`subscriptions.setSharedMemory`](methods.md#subscriptionssetsharedmemory) and [Account](types.md#account)'s
`sharedMemory` (a client that does not know them calls none and reads the settings and the subscriptions as before).
Added to 4 without a version change (the same plan's stage T): the optional `sharedMemory` of
[`subscriptions.addWithFolder`](methods.md#subscriptionsaddwithfolder) (left out, a subscription is added as before).
Added to 4 without a version change (the shared memory on a server, stage M3): [Machine](types.md#machine)'s
`memory` ([MachineMemory](types.md#machinememory)), told with `machines.changed`. Added to 4 without a version change
(Claude Code's own notes into the shared memory, stage M4): [`memory.importPreview`](methods.md#memoryimportpreview)
and [`memory.import`](methods.md#memoryimport), whose groups name their agent since stage M7; and
[`memory.clear`](methods.md#memoryclear), which empties the store. Added to 5 without a version change (the memory's
browser, `docs/memory-browser/PLAN.md`): [`memory.pages`](methods.md#memorypages),
[`memory.page`](methods.md#memorypage), [`memory.pageDiff`](methods.md#memorypagediff) and
[`memory.savePage`](methods.md#memorysavepage). Added to 5 without a version change (sessions agents open,
`docs/open-session/PLAN.md`): [`launch.openSession`](methods.md#launchopensession),
[`launch.runHeadless`](methods.md#launchrunheadless), `launch.headlessRun`, `launch.stopHeadless`, the notification
`launch.promptNotTyped` and [ActiveSession](types.md#activesession)'s `headless`.
Added to 5 without a version change (tokens for the tray's MCP server, `docs/mcp-tokens/PLAN.md`):
[AppConfig](types.md#appconfig)'s and the draft's `agentTokens`, [`settings.agentToken`](methods.md#settingsagenttoken),
`token` and `send` of the calls above, and [AgentToken](types.md#agenttoken)'s `skill`.
Taken out of 4 without a version change: the calls only a
server answered (`launch.*Command`, `launch.prepareFolder`, the copies' `folders.prepareCopy`, `copyRefs`,
`moveCopyRefs`, `setAsideInCopy`, `removeCopy`) and the backend's server mode. No client ever called them; a server
runs a part of its own now and answers the machine protocol ([relay.md](relay.md#the-machine-protocol)).

## Machines

Agents run on a machine: this computer, or a server added in the settings and reached over SSH
(`docs/remote-agents/PLAN.md`). A client talks to its local backend only; that backend answers for every machine.

- This computer's id is `local`. It always exists and is never stored; [`machines.list`](methods.md#machineslist) gives it
  first, then the servers, each with its `connection` ([MachineConnection](types.md#machineconnection)).
- What belongs to a machine carries its id as `machineId`: [ActiveSession](types.md#activesession),
  [RecentSession](types.md#recentsession), [PinnedSession](types.md#pinnedsession), [Account](types.md#account),
  [AccountUsage](types.md#accountusage), [AgentInstall](types.md#agentinstall), [AgentInstalls](types.md#agentinstalls),
  [AgentLaunchConfigs](types.md#agentlaunchconfigs). An absent (or null) `machineId` is this computer; the backend
  leaves this computer's out. A session is named by its machine and its `pid`.
- **A subscription's key.** A subscription's id is unique within its machine only (a server's main Claude subscription
  is `main` too). Where a setting or a map names a subscription it uses its key: the id for this computer's,
  `<machineId>/<id>` for a server's (both ids are lower-case letters, digits and dashes, so the slash cannot be part of
  either). That is so for the keys of [AppConfig](types.md#appconfig) `tiles` and of the draft's `tiles`,
  [LaunchMethodChoice](types.md#launchmethodchoice) `accountId`, [AccountsState](types.md#accountsstate)
  `default*AccountId`, [DefaultChoice](types.md#defaultchoice) `id`, and the keys of
  [SessionsSnapshot](types.md#sessionssnapshot) `usage`. This computer's keys are its ids, as before servers. A client
  keys what it shows (tiles, selections) by the key too. A launch configuration's subscription choices
  ([AgentLaunchConfigs](types.md#agentlaunchconfigs) `subscriptions`) stay by id: each machine's configurations are its
  own.
- A call about one of them names the machine: a `machineId` parameter ([methods.md](methods.md)), or the `machineId` of
  the value it takes ([SessionStop](types.md#sessionstop), [LaunchRequest](types.md#launchrequest),
  [AgentInstall](types.md#agentinstall), [RecentSession](types.md#recentsession), the draft's launch configurations).
  Absent or null is this computer; `local` names it too. A client sends back the `machineId` the value came with.
- A server is added, updated and cleaned through `machines.*` ([methods.md](methods.md#adding-updating-and-cleaning-a-server)):
  the client asks, the backend runs ssh; the setup login's password is sent once, to `machines.probe`, and lives
  in the backend's memory only.
- A call naming a machine the backend cannot act on fails with `machineUnavailable` ([Errors](#errors)) and does
  nothing, there or here: an id it does not know, or a server that is not connected (or does not answer in time).

### A server's data

The local backend connects to every stored server once its first client has said hello (and to a server as soon as a
setup stores it), through `ssh … agents-toolkit-cli relay` ([relay.md](relay.md)); a lost connection is made again at
once, then with growing pauses (1 s up to 60 s) while the server cannot be reached; a server part of another build is
`needsUpdate` until `machines.update` (tried again every 5 minutes meanwhile). The connection's state is on
`machines.list` and `machines.changed`.

- **Merged into the answers.** The published state ([PublishedState](types.md#publishedstate): `state.changed`, the
  welcome) holds every server's subscriptions after this computer's, stamped with the machine, and each server's own
  settings (`servers`: its launch configurations and version choices). A server's `state.changed` comes as the local
  backend's own. A scan ([SessionsSnapshot](types.md#sessionssnapshot)) holds the servers' sessions, usage (by key),
  recent sessions and each server's part (`servers`: its installed and signed-in agents, its Claude plan, its error).
  `installed`, `signedIn`, `mainPlan`, `error` and `recentFolders` stay this computer's. A scan never waits for a
  server: it starts the server's next read and answers with the part as it stands; a read that brings news (the first
  on a connection, other agents there) is followed by `state.changed`, so a client's next scan has it.
- **Never waited for.** This computer's part of an answer is never held back for a server: each scan and history read
  starts the next read of every connected server and takes the server's part as it stands when this computer's is ready
  (`readAt`, `stale` in its part). A call that names a server waits for that server only, at most 60 s.
- **Routed.** A call naming a server goes to its backend (the same method), with the server's typed error back. What
  lives in the server's database goes there: its subscriptions, launch-configuration choices, version choices, installs,
  freezes, stops. The local user's choices about a server stay here: how its tiles look, their launch methods, the
  default subscription, pins.
- **While a server is unreachable** (or needs an update) its subscriptions and their last usage stay in the answers, as
  last seen in this backend's run, and its part of a scan is `stale`; its active and recent sessions are left out
  (nothing can act on them, and they may have ended). A client tells by the machine's `connection`. A server never
  reached in this run has nothing in the answers. A server forgotten (`machines.remove`, a clean) goes with all of it,
  and so do the local choices about it.
- **Terminals.** A sign-in and a CLI's install, switch or uninstall on a server open a terminal
  here running the server's command through `ssh -t` ([methods.md](methods.md#terminals-on-a-server)).
- **Agents.** An agent of a server's subscription starts there, in the tray's tmux, shown by a terminal here (the
  subscription's launch method) whose program is the local runner ([`launch.launch`](methods.md#launchlaunch),
  [runner.md](runner.md#a-servers-session)). The session outlives that terminal and its connection: with no terminal
  here it is `detached` and [`sessions.attach`](methods.md#sessionsattach) opens one again; focus goes to the terminal
  here, Stop to the server and then to the terminal here. While the server is unreachable its sessions are left out as
  above; they come back (detached) when it is reached again.
- **Folders.** An agent on a server works in the copy of a local folder ([methods.md](methods.md#folders)): the first
  launch in a folder gets `folderNotMapped` with a review (what stays local, the line-ending question), the client answers
  it with `folders.map`, and the next launch waits for the first pass. The files are kept in step by Mutagen, the history
  by git, both by the local backend; `folders.changed` carries each mapping's state, conflicts and problems.

## The backend process

One backend per user and data folder: it holds `<data>/backend/backend.lock` while it runs.

```
agents-toolkit-backend [--cli <path>] [--instance <folder>] [--demo] [--server]
```

- Started by a tray client when its channel is not there: from beside the CLI the client runs agents through (macOS:
  the bundle's `Contents/Helpers`). `--cli` names that CLI, `--instance` the lock and channel folder (default
  `<data>/backend`), `--demo` made-up data (screenshots). A server runs no backend: the CLI's `relay` starts the
  server part there ([relay.md](relay.md#the-server-part)).
- Ends when a client asks (`backend.exit`), 3 s after its last client went, or 30 s after start when none came. A
  second one started for a folder whose lock is held ends at once.
- Logs to `backend-*.log` in the data folder's logs.

## The channel

| OS | Channel |
|---|---|
| macOS, Linux | Unix domain socket `<data>/backend/backend.sock`; the folder 0700, the socket 0600 |
| Windows | Named pipe `\\.\pipe\AgentsToolkit-<16 hex>`, open to the current user only. The hex is the first 8 bytes of the SHA-256 of the instance folder's full path (UTF-8, no trailing separator, upper-cased), in lower case |

A client connects; when nothing listens and it may start a backend, it starts one (no window, working folder the
backend's own) and tries the channel every 100 ms for up to 20 s.

## Hello

The first message on a connection is `hello`, with the [BackendHello](types.md#backendhello) itself as `params`:

```json
{"jsonrpc":"2.0","id":1,"method":"hello","params":{"protocol":4,"client":"agents-toolkit (macOS)","build":"0.8.0+<commit>"}}
```

The answer is a [BackendWelcome](types.md#backendwelcome): the backend's protocol and build, its data folder and
whether it saves changes, and the state now (the same [PublishedState](types.md#publishedstate) `state.changed`
carries).

- `client` names the client in the backend's log. `build` is the build the client was made with and ships the backend
  of (`<Version>+<commit>`); a client without one (a development build) leaves it out.
- A backend of another `protocol`, or, for a client that starts backends and knows its build, of another `build` (left
  running across an update), is told `backend.exit` (5 s for the answer), waited for until its channel is gone (up to
  5 s) and 1 s more for its lock, and started again, once. A second mismatch fails the connection.

`backend.exit` takes no parameters and answers `null`; the backend then lets every connection go and ends.

## Messages

JSON-RPC 2.0 over the channel:

- UTF-8, one message per line, each line ending in `\n` (a `\r` before it is dropped), at most 32 MiB (the history is
  the largest answer). A longer line ends the connection.
- A request: `{"jsonrpc":"2.0","id":<integer>,"method":"area.method","params":{…}}`. Ids are integers counting up per
  connection. `params` is an object of the method's parameters by name ([methods.md](methods.md)); a method without
  parameters sends none.
- The answer: `{"jsonrpc":"2.0","id":…,"result":…}`; `null` for a method without a result.
- The backend handles requests in the order they arrive and answers each when it is done. A notification it sends
  meanwhile (the state a change published) goes out before that answer, so a client's state is current when the call
  returns.
- When the connection ends, every call still waiting fails; the next call connects again (and starts the backend when
  the client may), and the state in the new welcome replaces what the client had.

### Errors

```json
{"jsonrpc":"2.0","id":7,"error":{"code":-32000,"message":"The settings could not be saved.","data":{"kind":"storage"}}}
```

| `code` | Meaning |
|---|---|
| -32000 | The backend refused or failed the call. `data.kind` says why (below); `message` is for the user and never holds a secret |
| -32700 | The line is not JSON |
| -32600 | The message is not a request (not an object, no method) |
| -32601 | No such method |
| -32602 | A parameter is missing or does not read |
| -32603 | The method failed unexpectedly; `message` names the exception's type only |

| `data.kind` | Why |
|---|---|
| `storage` | A file or the settings database could not be read or written; the change is not saved |
| `network` | A download (a version list) failed or was cut off |
| `invalidArgument` | The call named something the backend does not know (an install it no longer finds) |
| `failed` | Anything else; the message says what |
| `machineUnavailable` | The call named a machine the backend cannot act on (an id it does not know, or a server it is not connected to or that did not answer in time); nothing was done ([Machines](#machines)) |
| `unsupported` | The backend cannot do this where it runs: a screenshot run sets no server up and keeps no folder mappings, or a library the call needs is missing on a server (OpenSSL); nothing was done ([relay.md](relay.md#the-server-part)) |

Clients add `unavailable` of their own: no backend could be reached, or the connection ended before the answer.

## Notifications

Messages without an `id`, from the backend to every client. `params` is the value itself, not an object of names.

| Method | `params` | When |
|---|---|---|
| `state.changed` | [PublishedState](types.md#publishedstate) | After every change to the settings or the subscriptions is saved, before the call that made it is answered; also when a server's published state changes, it connects or its connection is lost, and when a scan of a server brings news to the next scan's answer: its first answer on a connection, or other installed or signed-in agents, Claude plan or error in its part (the state itself may be the same: scan again). Sessions and usage alone never raise it |
| `launch.scriptFailed` | [ScriptFailure](types.md#scriptfailure) | macOS: the terminal could not be opened (osascript) for a launch already answered as started |
| `launch.helperSilent` | [HelperSilence](types.md#helpersilence) | An IDE launch no helper picked up within 3 minutes: the request was withdrawn, the agent did not start |
| `launch.settled` | [LaunchSettled](types.md#launchsettled) | A `launch.launch` answered `started` came out: its agent's runner attached (`opened`), its IDE launch was withdrawn (`dropped`, after or with `launch.helperSilent`), or no runner came in time (`timedOut`: 1 minute for a terminal, 3½ for an IDE). The clients show the launch as going on until then |
| `launch.promptNotTyped` | [UntypedPrompt](types.md#untypedprompt) | The prompt of a session an agent asked for did not get into its input, here or on a server: the session never opened, ended first, or its question stayed open for 10 minutes. The clients offer the prompt to copy |
| `machines.progress` | [MachineProgress](types.md#machineprogress) | A step of a setup, update or clean run as it goes (to every client): started, a line of its output, done, unavailable, failed |
| `machines.changed` | [MachinesChange](types.md#machineschange) | The stored servers changed (a setup, a clean, a remove), or a server's connection did: the machines as `machines.list` gives them; they are not on `state.changed` |
| `folders.changed` | [FoldersChange](types.md#folderschange) | A mapping's state changed: made, its preparation or pass went on (at most a few a second), in step, a conflict or problem came or went, paused with its server, removed; every mapping as `folders.list` gives them |

## The CLI's question: `launch.settings`

Before `run`, the CLI asks a running backend what that launch reads, so it uses the settings in use rather than the
database: `params` `{"agent": AgentKind, "account": string, "config": string | null}`, answered with the launch's
settings (the JSON the CLI also reads from the database) or `null` when the backend's state is not the saved one. The
CLI waits 1 s for it and never starts a backend. Tray clients do not call it.

## JSON

The backend writes and reads every type the same way (`ProtocolJson.Options`):

- **Names** are the C# names in camelCase.
- **Nulls are left out.** A property that is not there reads as null, or as its type's default (`false`, `0`); a
  client reads a missing array as empty.
- **Computed values** (C# properties without a setter) are not written; a client computes them itself.
- **Enums** are strings: the member's name in camelCase (`fiveHour`), also as map keys. A flags enum
  ([HotkeyModifiers](types.md#hotkeymodifiers)) is one string of its names joined by `", "` (`"ctrl, shift"`), `"none"`
  for none.
- **Numbers:** `integer` has no fraction and may need 64 bits (process ids, start times, token counts); `number` is a
  double.
- **date-time:** ISO 8601 with an offset, up to 7 fraction digits: `"2026-12-07T21:15:00.1234567+01:00"`; a value
  without an offset is a local time.
- **time span:** `[-][d.]hh:mm:ss[.fffffff]`, as .NET writes a TimeSpan: `"00:05:00"`, `"1.02:00:00"`.
- **Closed hierarchies** ([SwitchPlan](types.md#switchplan), [LaunchOutcome](types.md#launchoutcome),
  [SessionStopOutcome](types.md#sessionstopoutcome)) are objects with a `"kind"` (the case's name in camelCase) beside
  the case's fields: `{"kind":"run","spec":{…}}`. The backend writes `kind` first; they only come from the backend.
- **Domain's collections** have wire shapes of their own, which [types.md](types.md) shows in their place: tile looks a
  map from the subscription's key ([Machines](#machines)), history folders `{pinned, hidden}`, pinned sessions an array,
  version preferences and launch configurations maps from the agent, version choices `{installs, freezes}`.
- **Left out:** the settings' stored servers and folder mappings stay in the backend (`WireOmissions`): a published
  [AppConfig](types.md#appconfig) never has them, and the backend ignores them in one it reads.
