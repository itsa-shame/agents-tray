# Relay and the server part

How the tray reaches a server (`docs/remote-agents/PLAN.md`): the local backend runs the system's OpenSSH client with
the tray's own SSH configuration; on the server, the CLI's `relay` carries the machine protocol
([below](#the-machine-protocol)) unchanged between ssh's stdin and stdout and that user's server part, a process of
its own (`agents-toolkit-server`). The clients never speak any of it: they talk to their local backend only.

C#: the SSH layer in `backend/src/AgentsToolkit.Core/Services/Remote` (`RemoteService`), the local side in
`backend/src/AgentsToolkit.Backend/Machines` (`ServerConnector`, `SshRelayConnector`), the commands in
`backend/src/AgentsToolkit.Cli/Commands` (`RelayCommand`, `AskpassCommand`), the server part in
`backend/src/AgentsToolkit.ServerHost` over `backend/src/AgentsToolkit.MachineHost` (the machine contract, its local side,
its wire), the protocol's names in `common/AgentsToolkit.Protocol/MachineProtocol.cs`.

```
local backend ── ssh -F <data>/ssh/config … agents-toolkit-<id> ──▶ sshd ──▶ agents-toolkit-cli relay ──▶ backend.sock
   (the machine protocol over ssh's stdin and stdout)                      (starts agents-toolkit-server)
```

## The tray's SSH configuration

`<data>/ssh/config`, 0600 in a 0700 folder, is the one description of every server for each `ssh` the tray starts
(`-F`): the relay now, the terminals and Mutagen later. The local backend writes it at its start and again whenever a
saved change alters the stored servers (it writes only when the text would change; a tray that has no servers and no
file yet gets none); a relay writes it first too, with its server in it. A screenshot run writes none.

- One `Host` entry per stored server, named `agents-toolkit-<machine id>`: `HostName`, `Port`, `User`, `IdentityFile` with
  `IdentitiesOnly yes` when a key file is stored (none: the SSH agent and the user's configuration choose),
  `UserKnownHostsFile` (the tray's `<data>/ssh/known_hosts`, then the user's `~/.ssh/known_hosts`),
  `StrictHostKeyChecking yes`, `ServerAliveInterval 15`, `ServerAliveCountMax 3`, `ConnectTimeout 10`.
- Then `Match all` and `Include ~/.ssh/config`. ssh takes the first value it reads for a keyword, so the tray's entries
  win for its hosts and the user's file adds what they leave open (a jump host, an agent socket), for every host: the
  tray's servers and a setup login's address alike. Without the `Match all`, OpenSSH reads an `Include` after a `Host`
  line as part of that entry, and the user's file reached the last server only. A user's file that is not there is
  skipped silently. With `-F`, ssh reads no `/etc/ssh/ssh_config`.
- Values are written so that ssh's parser reads them back unchanged: double quotes around a space, `#`, `'` or `=`;
  `%` doubled where ssh expands its tokens (`HostName`, `IdentityFile`, `UserKnownHostsFile`); a Windows path with
  forward slashes; an IPv6 address without brackets. A server whose key path cannot be written so (a double quote, a
  backslash on macOS or Linux, a control character, `${`) gets a comment instead of an entry, so ssh reports an unknown
  host rather than trying another key.
- The user's own SSH files are read, never written.

For a server with id `build` at `203.0.113.10`, the service user and a key, on Linux:

```
# Agents Toolkit's SSH configuration: one Host entry per server it reaches. The tray writes this file again
# whenever its servers change, so edits here are lost. Your own configuration is included at the end, for
# every host, and never edited by the tray.

Host agents-tray-build
    HostName 203.0.113.10
    Port 22
    User agents-toolkit
    IdentityFile /home/user/.ssh/id_ed25519
    IdentitiesOnly yes
    UserKnownHostsFile /home/user/.local/share/AgentsToolkit/ssh/known_hosts ~/.ssh/known_hosts
    StrictHostKeyChecking yes
    ServerAliveInterval 15
    ServerAliveCountMax 3
    ConnectTimeout 10

Match all
Include ~/.ssh/config
```

## Host keys

- **Read before the first login** (`RemoteService.ScanHostKeys`): ssh connects with no configuration (`-F none`), every
  authentication method off and a throwaway known-hosts file it may add to (`StrictHostKeyChecking=accept-new`,
  `GlobalKnownHostsFile=none`); the key it negotiates lands there during the key exchange, the login then fails as
  meant, and the file is read and deleted. So the key shown is the one ssh checks at every later connection. Its
  fingerprint is ssh's: `SHA256:` and the blob's SHA-256 in base64 without padding. A key counts only when its blob is an
  SSH key of the type its line names. ssh-keyscan is not used: the Windows build (9.5) offers a key exchange it does not
  support and gets no key from current servers.
- **Trusted once confirmed** (`TrustHostKey`): added to `<data>/ssh/known_hosts` as `host type base64`, the host being
  the address, or `[address]:port` off port 22; what the file held for that host is replaced (the server was set up
  again).

## The connection

The local side (`ServerConnector`) runs, without a window, its stdin and stdout redirected:

```
ssh -F <data>/ssh/config -T -o BatchMode=yes agents-toolkit-<id> -- "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'relay'"
```

- ssh never asks anything (`BatchMode`): a host key that is not trusted, or a key the server refuses, fails at once.
  The remote command is one argument, each word quoted for the server's POSIX shell; it runs in the service user's
  home, so the path is relative to it.
- Then `machine.hello`, within 30 s (the first start makes the server's database). The server part must speak this
  machine protocol and be of this build (`<Version>+<commit>`, the server part is updated with the tray); anything
  else fails. A server part from before the machine protocol answers the hello with an error (it knows no such
  method): that is "another protocol" too, and the tray asks for an update.
- A failure is `machineUnavailable` with a `ServerConnectException` inside that names the problem, from ssh's exit code
  (255 for its own failures, 127 when the server's shell finds no command) and its messages: no ssh here, host key
  unknown, host key changed, authentication refused, unreachable, not installed, another protocol, another build, other.
- The channel is the machine's proxy (`RemoteMachineHost`) over the ssh process, without reconnecting by itself: the machine's `ServerConnection` watches it and makes a new one (at once after a loss, then after 1 s up to
  60 s while the server cannot be reached, every 5 min while it needs an update, at once after `machines.update`). To end
  it, the local side closes ssh's stdin: relay ends and ssh exits; an ssh that has not exited 3 s later is killed (the
  Windows client has been seen hanging there).
- The local backend keeps one such link per stored server from its first client's hello on, merges the server's data into
  its answers and routes calls about it there ([README](README.md#a-servers-data)).
- While shared memory is enabled on this computer and its store's port is known, the relay's ssh also carries
  `-o ExitOnForwardFailure=no -R 127.0.0.1:<server port>:127.0.0.1:<store port>` before the host: a loopback port
  of the server that leads to the store here for as long as the relay lives
  ([The shared memory on a server](#the-shared-memory-on-a-server)). No other ssh of the tray carries it. A forward
  the server refuses (its port is taken) does not end the relay.
- An agent on the server runs in a terminal here whose program is the local runner; its ssh is
  `ssh -F <config> -t -o ServerAliveInterval=5 -o ServerAliveCountMax=3 agents-toolkit-<id> -- "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' …"`
  ([`attach`](#agents-toolkit-cli-attach), [runner.md](runner.md#a-servers-session)).
- A terminal for a server (a sign-in, a CLI's install, switch or uninstall) is a second ssh of the
  same configuration: `ssh -F <config> -t agents-toolkit-<id> -- "cd <home> && exec env <variables> <program> <args>"`, the
  command being what the server answered to `machine.commands.*`.

## `agents-toolkit-cli relay`

```
agents-toolkit-cli relay
```

- Run on the server by ssh. Connects to the server part's channel (`<data>/backend/backend.sock`); when nothing
  listens, starts `agents-toolkit-server` from beside the CLI, with none of relay's stdin, stdout and stderr (they are
  the SSH channel, which the server part would otherwise hold open), and tries the channel every 100 ms for up to
  20 s.
- Copies bytes both ways, each chunk flushed at once, until either side closes: the local side's end of ssh's input, or
  the server part closing the channel (it exited, or was stopped). Nothing is read or changed on the way.
- Its stdout carries the protocol and nothing else; its own lines go to `cli-*.log`. A failure (no server part could
  be started) is also one line on stderr, which ssh hands to the local side, and the exit code 1; else 0.
- The data folder is made 0700 before anything is written there, the log included.

## `agents-toolkit-cli attach`

```
agents-toolkit-cli attach <launch id> [--new [--detached] --cwd <folder>] [--agent claude|codex|antigravity] [--account <id>]
    [--config <id>] [--resume <id>]
```

- Run on the server through `ssh -t` by the local runner of a server's session ([runner.md](runner.md#a-servers-session));
  needs a terminal (`TERM` set and not `dumb`, stdin and stdout a terminal): an `ssh -T` session attaches nothing, so it
  is refused at once (exit 1).
- The tray's own tmux: the socket `<data>/tmux/sessions` and the configuration `<data>/tmux/tmux.conf`, in a 0700 folder
  of the data folder (never the user's tmux, never `/run/user` or `/tmp`); the configuration (embedded in the CLI,
  `Services/ServerSessions/Tmux/tmux.conf`, its version on the first line, the reasons in
  `docs/remote-agents/measurements/s3-tmux.md`) is written when its text differs, and a running tmux server reads it
  again.
- One tmux session per launch, named by the launch id. Running: this terminal attaches to it
  (`tmux -u -S … attach-session -t =<id>`). Not running, with `--new`: a new session in `--cwd` whose program is the
  server's `run --cwd <folder> --agent … --account … [--config …] [--resume …] --server-launch <id>`, attached to this
  terminal (`tmux -u -S … -f … new-session -s <id> -c <folder> -- …`), so its first screen has the terminal's size. The
  first session starts the tmux server, through `systemd-run --user --scope` where the service user's manager answers
  (with the linger setup enables, the one start that outlives the last logout even with `KillUserProcesses=yes`),
  plainly otherwise. Not running, without `--new`: `The session <id> is not running on this server any more.` on stderr
  and exit 4.
- `--detached` (with `--new`): the server's part makes the session for an agent and leaves it, so no terminal is needed.
  The session is 160 by 50 until the first terminal attaches, and its `run` gets the launch id as `--ticket` too, so a
  prompt can be typed into it.
- The tmux client runs without `TMUX` and, where the login has no UTF-8 locale, with `LANG=C.UTF-8` (a server tmux
  starts takes its environment from this client); a `TERM` the server has no terminfo description of becomes
  `xterm-256color`.
- Exit 0 when tmux returns (the session ended, or this terminal was detached), 1 for tmux's own failure. Only errors are
  printed (stderr); its log is `cli-*.log`. A session ends when its `run` ends; the tmux server ends with its last
  session.

## The server part

```
agents-toolkit-server [--cli <path>] [--instance <folder>]
```

Started by `relay`, never by a tray client. It is not the backend: it serves no client, opens no terminal and reaches no
other machine. It answers the machine protocol over this machine's side of the machine contract
(`AgentsToolkit.MachineHost`: the same code the desktop's backend runs in its own process for its own computer) and keeps
the runners of the sessions in the tray's tmux.

| | |
|---|---|
| Ends | 3 s after its last company went, 30 s after the start when none came; company is a backend that said hello, or a runner (the agents' sessions outlive the backends' connections). A headless run keeps it too |
| SIGTERM, SIGINT | a clean stop: connections let go, the socket removed, `server: exiting (stopped)`, exit 0 |
| Start | the database, then the channel: a backend never meets a server part that cannot answer yet |
| Data folder | 0700 before the log is opened (made, or narrowed) |
| OpenSSL missing (no `libssl.so.3`) | an error in the log at the start; downloads refuse as `unsupported` instead of aborting the process |
| PATH | `~/.local/bin` first (the agents the tray installed win over a machine's own copies); the CLI named by its path through `current` |
| The agents' status lines | written at its start (Claude Code always, the Antigravity CLI when it is there), naming the CLI through `current`, where the block is free or the tray's already |
| The agents' MCP entry | `agents-toolkit` in the subscriptions' settings while `machine.settings.setAgentSessions` allows something: `agents-toolkit-cli mcp --server …`, whose tools ask this part and reach this server only |
| Refused calls | each answered `BackendException` leaves a warning in `server-*.log` (method, kind, message; never a secret) |
| Lock and channel | `<data>/backend/backend.lock` and `<data>/backend/backend.sock`, as a desktop's backend: the server's runners attach there |

## The machine protocol

What a backend asks of a machine it reaches (`MachineProtocol`, version 1). The wire is the clients' protocol's: JSON-RPC
2.0, one message per line, named parameters, the same JSON for Domain's models ([README](README.md), [types.md](types.md)).
No call names a machine: the other end is one, and what it answers carries no `machineId`; the local backend stamps the
server's id on what it merges and takes it off what it sends.

- `machine.hello` `{"protocol": 1, "build": string}` → `{"protocol": 1, "build": string, "state": MachineState}`. Said
  first; a call before it is refused as `invalidArgument`. A machine welcomes a backend of another protocol too, so the
  backend reads the machine's version and build and decides.
- `machine.state.changed` (notification, to every backend that said hello): `MachineState`, after a change was saved.
- `machine.launches.promptNotTyped` (notification, to every backend that said hello): [UntypedPrompt](types.md#untypedprompt).
- `MachineState` is `{"accounts": Account[], "launchConfigs": LaunchConfigs, "versions": AgentVersionPrefs}`: the
  machine's subscriptions without their tokens, its launch configurations and its version choices. The rest of a
  machine's settings stays with it.

| Method | Parameters | Result |
|---|---|---|
| `machine.scans.scan` | `query` | `SessionsSnapshot`; a session a runner of the tray's tmux serves carries its `launch` |
| `machine.scans.history` | `excludeIds`, `max` | `RecentSession[]` |
| `machine.sessions.stop` | `stop` | `SessionStopOutcome` |
| `machine.subscriptions.rename` | `id`, `name` | `AccountsChange` |
| `machine.subscriptions.remove` | `id` | `AccountsChange` |
| `machine.subscriptions.deleteFolder` | `agent`, `id` | — |
| `machine.subscriptions.seedChoices` | `agent`, `sharedToolkit` (optional, true when absent) | `SeedItem[]` |
| `machine.subscriptions.addWithFolder` | `agent`, `name`, `items`, `sharedMemory`, `sharedToolkit` (optional, true when absent) | `AccountsChange`; the sources are the machine's own subscriptions |
| `machine.subscriptions.setMaster` | `id` | `AccountsChange` |
| `machine.subscriptions.setSharedMemory` | `id`, `connected` | `AccountsChange`; the switch is the machine's own (a server writes no entries yet: `docs/shared-memory/PLAN.md`, stage M3) |
| `machine.subscriptions.syncPreview` | `id`, `direction`, `items` | `SyncReport` |
| `machine.subscriptions.sync` | `id`, `direction`, `items` | `SyncReport`; the backup folder is the server's |
| `machine.installations.snapshot` | | `VersionsSnapshot` |
| `machine.installations.scan` | `agent` | `AgentInstalls` |
| `machine.installations.cachedFeed` | `agent` | `AgentFeed` or null |
| `machine.installations.feed` | `agent`, `refresh` | `AgentFeed` |
| `machine.installations.installMethods` | `agent` | `InstallMethod[]` |
| `machine.installations.planInstall` | `agent`, `method` | `SwitchPlan` |
| `machine.installations.planSwitch` | `install`, `version` | `SwitchPlan` |
| `machine.installations.planUninstall` | `install` | `SwitchPlan` |
| `machine.installations.setFreeze` | `agent`, `frozen` | `AgentInstalls` as they stand with the freeze |
| `machine.settings.setSubscriptionConfig` | `agent`, `accountId`, `choice` | — |
| `machine.settings.setVersionPref` | `agent`, `pref` | — |
| `machine.settings.setAgentSessions` | `allowed` (`{"open": boolean, "headless": boolean, "send": boolean}`) | —; what the tokens of the computer that links the server allow together, told at every link and change; no token goes there |
| `machine.launches.openSession` | `request` (its folder is the server's), `prompt`, `send` (optional) | [OpenedSession](types.md#openedsession) at once, its prompt `waiting`, its `ticket` naming the tmux session |
| `machine.launches.prompt` | `ticket` | string: what became of the prompt, `waiting` after 45 s |
| `machine.launches.runHeadless` | `request`, `prompt`, `caller` (optional) | [HeadlessRun](types.md#headlessrun) |
| `machine.launches.headlessRun` | `id`, `waitSeconds` (optional) | [HeadlessRun](types.md#headlessrun) |
| `machine.launches.stopHeadless` | `id` | [HeadlessRun](types.md#headlessrun) |
| `machine.commands.signIn` | `agent`, `accountId` | `LaunchCommand` |
| `machine.commands.install` | `agent`, `method` | `LaunchCommand` |
| `machine.commands.switch` | `install`, `version` | `LaunchCommand` |
| `machine.commands.uninstall` | `install` | `LaunchCommand` |
| `machine.copies.prepare` | `name`, `setup` | the copy's folder, made when missing |
| `machine.copies.refs` | `name` | `CopyRefs` |
| `machine.copies.moveRefs` | `name`, `moves` | `RefMovesOutcome` |
| `machine.copies.setAside` | `name`, `path` | where the path went |
| `machine.copies.remove` | `name` | — |
| `machine.memory.state` | | `MachineMemory` |
| `machine.memory.install` | `stagedFolder` | `MachineMemory` |
| `machine.memory.connect` | `port`, `key` (optional), `routes` | `MachineMemory` |
| `machine.memory.setRoutes` | `routes` | — |
| `machine.memory.disconnect` | | `MachineMemory` |
| `machine.toolkit.folders` | | string[]: the connected subscriptions whose folders are there |
| `machine.toolkit.read` | `accountId` | `ToolkitSnapshotData` |
| `machine.toolkit.apply` | `accountId`, `writes`, `removes`, `label` | `ToolkitOutcomeData[]` |
| `machine.toolkit.check` | `accountId`, `items` | `ToolkitNotesData[]` |
| `machine.toolkit.claim` | `installId` | string: the owner's install id |
| `machine.toolkit.owner` | — | string or null: the owner's install id, nothing written |
| `machine.toolkit.setEnabled` | `enabled` | — |
| `machine.subscriptions.setSharedToolkit` | `id`, `connected` | `AccountsChange`; the switch is the machine's own |

Errors are the clients' protocol's (`BackendException` with its kind). A runner attaches on the same channel
(`runner.attach`, [runner.md](runner.md)); it says no hello and is no backend.

### What a machine's terminals would run

`machine.commands.*` answer a [LaunchCommand](types.md#launchcommand): `spec` (the program by its absolute path, its
arguments, its variables, its folder) or `refusal` (a [LaunchOutcome](types.md#launchoutcome) other than `started`).
Nothing is opened: the local backend runs the command in a terminal of its own through `ssh -t`
([methods.md](methods.md#terminals-on-a-server)). A server's commands carry its PATH with the tray's `~/.local/bin`
first, the Antigravity CLI's carry its freeze, and Codex signs in through its remote flow.

| Method | The command |
|---|---|
| `machine.commands.signIn` | `<cli> run --agent <agent> [--account <id>] --sign-in [--device-auth]` (`--device-auth` for Codex; `agentNotFound` without the agent) |
| `machine.commands.install` | `<cli> install --agent <agent> --method <method>` |
| `machine.commands.switch` | `<cli> switch --agent <agent> --install <path> --to <version>` |
| `machine.commands.uninstall` | `<cli> uninstall --agent <agent> --install <path>` |

### A machine's copies

`machine.copies.*` are about the copies a server keeps of the local computer's folders. `name` is a copy's name,
`<the folder's own name as a slug>-<8 hex digits>`; another name is `invalidArgument`.

| Method | What it does |
|---|---|
| `machine.copies.prepare` | the copy's full path, `~/projects/<name>` of the service user, made (0700) when missing; with `setup.repository` git there (`git init`, `receive.shallowUpdate=true`, the identity, `core.autocrlf=true` for `crlf`) |
| `machine.copies.refs` | [CopyRefs](types.md#copyrefs): the copy's refs, and what is open there |
| `machine.copies.moveRefs` | [RefMovesOutcome](types.md#refmovesoutcome): each ref moved with its old value as a guard (`HEAD` with `symbolic-ref`), `reset --mixed` when the checked-out branch or `HEAD` moved, then the executable bit set on the files git records as executable (Mutagen copies Windows' files without it); every git there without hooks |
| `machine.copies.setAside` | where the path went, `~/.local/share/AgentsToolkit/folders/aside/<name>/<time>/<path>` |
| `machine.copies.remove` | the copy deleted |

### The shared memory on a server

The store runs on the local computer only (`docs/shared-memory/PLAN.md`). A server's agents are its clients, and
`machine.memory.*` is what the local backend asks of a server's part to make them so. The computer that runs the
store answers `machine.memory.state` with nothing and refuses the rest (`unsupported`).

| Method | What the server's part does |
|---|---|
| `machine.memory.state` | [MachineMemory](types.md#machinememory): the store's build unpacked in `~/.local/share/AgentsToolkit/memory/<version>/`, whether the link's files are there, whether `/healthz` of the store answers through the link's port (2 s), and the release archive of the server's own system by its file name |
| `machine.memory.install` | unpacks that archive from `stagedFolder` (where an upload kept it), checking its pinned SHA-256 once more, and removes the uploaded file |
| `machine.memory.connect` | writes the link into `…/memory/data/`, for the owner alone: `config.toml` with `server_url = "http://127.0.0.1:<port>"`, and the machine's key in `auth-token` and `auth-header`, which the store's hooks and bridge read. Without a `key` only the port changes, and a machine that holds no key refuses (`invalidArgument`). Then the routes as `machine.memory.setRoutes`, and the store's entries in the folders of the server's connected subscriptions, the same ones as on a desktop |
| `machine.memory.setRoutes` | the service user's `~/.ai-memory.toml`: a `[routes.path."<folder>"]` table with `route_workspace` and `route_project` per [MemoryRoute](types.md#memoryroute), so a folder copy's sessions go to the local folder's project; removed when there are none. A file there that the tray did not write stays |
| `machine.memory.disconnect` | removes the link's files and the routes and takes the store's entries out of every subscription's folder; the build and what the hooks queued stay |

The shared toolkit's set and ledger are the local computer's (`docs/shared-toolkit/PLAN.md`, K5). A server's folders
take part while its link is up and it follows this computer's toolkit: `machine.toolkit.*` is what a pass asks of
the server's part. An entry travels as the toolkit's JSON of it (a skill's files in base64; a file path that would
leave the skill's folder is refused).

| Method | What the server's part does |
|---|---|
| `machine.toolkit.folders` | the server's subscriptions whose own switch connects them and whose folders are there |
| `machine.toolkit.read` | reads the subscription's folder through its agent's stores: each entry with its key (`kind/name`), its JSON, its native and neutral hashes, and the agent's formats |
| `machine.toolkit.apply` | writes and removes as asked, with the server's OS (a program named by a Windows path is not written: `notHere` `otherOs`), copying what it replaces or removes first into its own `sync-backups/toolkit-<label>/`; `label` must be `yyyyMMdd-HHmmss` |
| `machine.toolkit.check` | what the folder would make of each entry, nothing written |
| `machine.toolkit.claim` | the install id of the computer whose toolkit the server follows, kept in `…/AgentsToolkit/toolkit/owner`: the asking one's when it follows none yet. Another computer's toolkit leaves the server's folders alone |
| `machine.toolkit.owner` | whose toolkit the server follows, without claiming it: a preview of the first merge asks this, so that opening the sheet changes nothing there |
| `machine.toolkit.setEnabled` | the server's own setting: while a toolkit follows it, its syncs with a master and a new folder's copy leave the toolkit's kinds alone. Disabled by its owner, the server lets the owner go: the next computer that links it claims it |

A pass reads the servers' folders when it runs: at the passes of this computer's changes, when a server's link comes
up, and every minute while one is linked. A server whose link is down keeps its marks and catches up at a later pass.

The local backend follows each connected server while shared memory is enabled and its store runs:

1. A link made before the store's port was known, or with another port than the one wanted now, is made again.
2. A server without the pinned build gets it: the archive of the server's system is taken from the tray's memory
   folder (downloaded there once) and sent with an ssh command of the service user, as the server part's own archive
   goes (`memory-upload.sh`: stdin is the archive, its size and SHA-256 are arguments, the file is kept in
   `~/.cache/agents-toolkit/memory/`), then `machine.memory.install`.
3. A server without the link gets a key of its own: the store's user `agents-toolkit-<machine id>` and an `aim_…`
   credential, issued by the store's program here with the root token, which never leaves this computer. The
   credential's id is kept in `<data>/memory/servers.json` with the server's port; the key itself only on the server.
4. `machine.memory.connect` with the port, the key and the routes; later syncs send the port and the routes alone.
5. A server whose store does not answer through the forward gets another port (20000 to 32000, picked at random)
   with its next link, three times at most per run.

Disabling shared memory disconnects each connected server and revokes its key; a server that was removed or cleaned
has its key revoked the next time the store runs. `machines.list` carries what a server last answered
([Machine](types.md#machine) `memory`).

## The CLI's askpass question

While a server is set up with a password (the setup login, `docs/remote-agents/PLAN.md` decision 10), ssh asks the
tray's CLI for it:

- The local backend keeps the password in memory for the setup run (`RemoteService.Askpass`, an `AskpassTicket`), never
  on disk, never in a log; it is reachable by the ticket's random reference (256 bits, hex) until the ticket is
  disposed, 30 minutes at most.
- The ssh it starts (`RemoteService.PasswordCommand`) gets `SSH_ASKPASS=<the CLI itself>` (the Windows client starts no
  script), `SSH_ASKPASS_REQUIRE=force`, `AGENTS_TOOLKIT_ASKPASS=<reference>` and `AGENTS_TOOLKIT_INSTANCE=<the backend's
  channel folder>`, and on the command line `-o StrictHostKeyChecking=yes`, both known-hosts files, keep-alive
  (15 s × 3), `-o BatchMode=no -o PubkeyAuthentication=no -o PreferredAuthentications=password,keyboard-interactive
  -o NumberOfPasswordPrompts=1` (the password method first: its prompt is the client's own, the same on every server).
  A setup login with a key file or "as in my SSH configuration" (`RemoteService.KeyCommand`) gets no askpass variables:
  `-o BatchMode=yes`, the key with `-o IdentitiesOnly=yes` (or none: the user's configuration, which the tray's includes,
  and agent decide), password methods off; so does the service user before its machine is stored.
- ssh runs the CLI with the prompt as its only argument. With `AGENTS_TOOLKIT_ASKPASS` set and no command of the CLI named,
  the CLI is the askpass helper (`askpass <prompt>`). It answers a login's password prompt only (`user@host's password:`,
  keyboard-interactive's `Password:`), never a key's passphrase, a host key question, a new password or a one-time
  code (a prompt with `one-time`, `verification` or the word `OTP`).
- It connects to the backend's channel (the folder from `AGENTS_TOOLKIT_INSTANCE`, else the data folder's), says hello and
  asks `askpass.password` with `{"reference": string, "prompt": string}`; the result is the password (a string), or an
  `invalidArgument` error for a reference the backend does not hold. 10 s for the answer.
- It prints the password and a newline on stdout and exits 0; anything else (another prompt, no answer) prints nothing
  and exits 1, so ssh's login fails. Its log line names the prompt, never the password or the reference.
- A setup's root step is one ssh call whose command is a fixed wrapper (`Services/ServerSetup/Scripts/wrapper.sh`,
  as one `sh -c` argument with the script's size, SHA-256 and mode) and whose stdin is the password line and then the
  script (`RootWrapper`): the wrapper feeds the line to `sudo -k -S -p ''` only, the script's stdin is `/dev/null`, so
  the password is in no command line, file or environment on either side. Every step's output ends with
  `agents-toolkit-exit:<code>`, which `SshProcess.RunStreamingAsync` reads: the Windows client (9.5) now and then crashes at
  its exit once the session ended (0xC0000005, 0xC0000374) and loses the code it would have passed on. A step without
  that line lost its session; long steps run as jobs on the server, so the same step run again follows its job.

## Where the server part lives

On the server, everything belongs to the service user (`agents-toolkit`), relative to its home: the server part and the CLI in
`.local/lib/agents-toolkit/<build>/`, `current` linked to the one in use (what the relay's command runs); the data folder
`.local/share/AgentsToolkit/` (or under `XDG_DATA_HOME`). The package is `agents-toolkit-server-<version>-linux-<x64|arm64>.tar.gz`
(`scripts/package-linux-server.sh`: owner 0, the executables 0755, the rest 0644, whatever OS builds it): the
self-contained `agents-toolkit-server` and CLI, no client, no IDE plugins. Setup sends it through ssh's stdin with its SHA-256, unpacks
it into `.local/lib/agents-toolkit/<build>/` (the tray's own build) and switches `current` (`upload.sh`).
