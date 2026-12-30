# Remote agents — plan

An agent can run on another machine: a Debian or Ubuntu server reached over SSH. The agent's CLI, its sign-in and
every network call it makes live on the server. The local machine shows the session in a terminal and on the card,
and keeps the project's files in step with a copy on the server. A server is set up from its address and a login
(password or key), the way a self-hosted VPN client sets up its server: the tray installs everything the agents need
and can remove it again.

Since the stages below were written, the server part became a process of its own: `agents-toolkit-server`
(`backend/src/AgentsToolkit.ServerHost`), which answers the machine protocol (`machine.*`,
[docs/protocol/relay.md](../protocol/relay.md#the-machine-protocol)) over the same socket; the backend has one mode
and no `--server` switch. Where the stages say "the server-mode backend", "`agents-toolkit-backend --server`" or name
a server-only method of the clients' protocol (`launch.*Command`, `launch.prepareFolder`, the copies' `folders.*`),
read the server part and its `machine.commands.*` and `machine.copies.*`: the stages are a record of what was built
and measured then and are left as written. The folders' pages of the settings (Machines › Folder sync and
Machines › Mutagen, the last synchronization and its side) came after R9 too: [ui.md](ui.md).

State: R1 done (domain, schema 4, protocol 3), R2 done (the SSH layer, relay, the server mode, the server package;
verified with Windows, macOS and Linux as the local side), R3 done (setup, update and clean from the backend's API, the
server-side scripts, the clients' protocol layers; verified from Windows against Debian and Ubuntu containers and
against an Ubuntu 26.04 machine with systemd; the tray's packages carry the server part), R4 done (protocol 4: the local
backend keeps a link to every server and merges its subscriptions, settings, installs, usage and sessions into its
answers, routes calls about them there, runs a server's sign-ins and CLI installs in a local terminal through `ssh -t`;
verified on Windows, Linux and macOS for the unit suites, against Debian containers and an Ubuntu 26.04 machine for the
flow), R5 done (agents started on a server in the tray's tmux from every launch method through the local runner,
detached sessions and `sessions.attach`, Focus and Stop through the local runner, the server terminals in the launch
methods, the backend kept while a setup runs; S3 measured; verified in Ubuntu 22.04 and 26.04 containers and on an
Ubuntu 26.04 machine), R6 done (folders: Mutagen downloaded on first use and driven by the local backend, the history
exchanged by git, the ignore list from git's rules, line endings, conflicts and diverged refs resolved, a launch waiting
for its first pass; S4 and S5 measured; verified in Debian 12 and Ubuntu 26.04 containers and on an Ubuntu 26.04
machine), R7 done (the Windows client's screens: Settings › Machines with the folders, Add machine, Clean, the folder
review, the machine select, a server's tiles and sessions on the card; `machines.rename`; verified on a Windows 11 VM
against an Ubuntu 26.04 VM), R8 done (the same screens in the macOS client, walked against the sandbox's fake server;
the agents' screens in tmux measured through Terminal.app), R9 done (the same screens in the Linux client, walked
against the fake server and an Ubuntu 26.04 machine as a real server), R10's first part done (the sandbox's remote
stand-ins, a workflow for the integration tests), R10's second part done (the e2e specs of the remote screens, green on
Windows; the fixes they found, checked on Linux too), R10's last part done (the full e2e suite green on Windows, Linux
and macOS, the sign-in rule of a server's agents, styled underlines per terminal, README, CHANGELOG, the wiki's pages,
the workflows read and linted); see [State of the stages](#state-of-the-stages). Left: the workflows' first runs on
GitHub, before a release, and [What is not verified](#what-is-not-verified).
This file is the hand-over: it holds every decision, what was measured, and the order of work. `AGENTS.md` holds the
repository's conventions and applies to all of it.

## Words

| Word | Meaning |
|---|---|
| Machine | Where agents run: this computer, or a server added in Settings |
| Server part | What the tray installs on a server: its own backend and CLI in server mode, the agents' CLIs, tmux and the tools they need, all under one dedicated user |
| Setup login | The login typed into the Add machine form (root or a sudo user). Used during setup, never stored |
| Service user | The dedicated server user (`agents-toolkit`) that owns the server part and runs the agents |
| Folder mapping | A local folder and its copy on a machine, kept in step |

## Scope of the first version

In: one or more servers; Debian and Ubuntu; Claude Code, Codex and Antigravity; setup, update and cleaning from the
tray; sessions that outlive the connection; two-way file synchronization of a local folder; the three clients.

Out, for later: folders that exist only on the server, forwarding of ports the agent opens, several local machines
sharing one server, other server OSes, a server that reaches the local machine.

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | The agent's CLI runs on the server; the local machine runs a terminal with `ssh` and the tray | The agent's traffic leaves from the server only. The tray itself makes no calls to the agents' providers, on either machine |
| 2 | Server OS: Debian and Ubuntu, x64 and arm64. Targets: Debian 12+, Ubuntu 22.04+ (the backend needs glibc 2.34: S7) | One package manager, one init system, the versions the three agents and .NET support |
| 3 | The vendors' own CLIs, unmodified, signed in on the server through each CLI's own remote flow (a link opened in the local browser, a code pasted into the terminal) | The providers allow their own CLI with the user's own subscription; they do not allow another app to offer their sign-in or to route requests through subscription credentials |
| 4 | A server has its own list of subscriptions. A subscription belongs to one machine; its tile names the machine. The tray copies no tokens or sign-in folders between machines | Nothing secret travels; a server subscription keeps working whatever happens to the local sign-ins |
| 5 | The server part is the backend's own code for one machine (Core and `AgentsToolkit.MachineHost`) and the CLI, published self-contained for Linux as `agents-toolkit-server`: no terminals, no launch-app scans, no keyring, no exit while runners are attached. At first it was the backend itself in a server mode | The scanners, subscriptions, installs and the runner already work on Linux. A second implementation would drift |
| 6 | The channel is the system's OpenSSH: the local backend runs `ssh <target> agents-toolkit-cli relay` and speaks JSON-RPC over its stdin and stdout; `relay` bridges to the server backend's Unix socket and starts that backend when needed | No port is opened on either side and nothing listens on the network. Measured: 1.5 – 2.2 ms a round trip on a local network (S2) |
| 7 | The clients talk to the local backend only. It adds the machines' data to its own answers; the protocol gets a machine id (version 3) | Three native clients stay free of SSH; one place owns connections, retries and versions |
| 8 | Every `ssh` the tray starts (relay, terminals, Mutagen's) uses a configuration file the tray writes in its data folder (`-F`), with one `Host` entry per machine and an `Include` of the user's own `~/.ssh/config` | One description of a machine for all three uses; the user's SSH files are never edited |
| 9 | SSH access after setup is the user's own key. The tray stores the address, port, user and the path of the identity file (or nothing, for the SSH agent): never a key's content, never a password | The key stays where the user keeps it and under the protection they chose |
| 10 | The setup login's password is asked in the form, kept in memory for the setup run, used to authorize the user's public key for the service user and to run the installer with `sudo`, then dropped. It reaches `ssh` through an askpass helper (the tray's CLI) | Address plus login is enough to set a server up; nothing reusable is left on the local machine. Works with the Windows client (S1) |
| 11 | Everything of the server part belongs to the service user `agents-toolkit`; the agents run as that user, never as root | An agent gets no more rights than it needs, the user's own `~/.claude`, `~/.codex`, `~/.gemini` on that server are not touched, and cleaning is exact |
| 12 | A root-owned helper (`/usr/local/lib/agents-toolkit-remote/`) with one `sudoers` rule for the service user does the root parts later: package updates and cleaning | Updates and cleaning need no password again. The helper can only maintain or remove the server part |
| 13 | A session runs inside tmux, on the tray's own tmux socket with the tray's own configuration file | It outlives a lost connection or a sleeping laptop; the user's own tmux, if any, is not affected |
| 14 | The local runner wraps the `ssh` that attaches to the session's tmux | Focus, Stop and the launch methods (terminals, IDEs) work on a remote session as they do on a local one |
| 15 | Files: Mutagen, two-way-safe, between the local folder and a copy under the service user's home, over the same SSH access | Chosen over Unison after measuring both (below): 40 – 75 ms a change against 0.6 – 0.9 s, native watching on all three local OSes, its own agent on the server, sessions that reconnect. Chosen over a mount: both sides work at disk speed and the agent keeps working while the link is down |
| 16 | Mutagen is downloaded on first use from its official release (version and SHA-256 pinned in the tray), kept in the tray's data folder with its own data directory (`MUTAGEN_DATA_DIRECTORY`); it is not shipped in the tray's packages | Its official builds include SSPL-licensed code: the tray redistributes nothing of it. A Mutagen the user runs themselves is not affected |
| 17 | Version-control directories are not synchronized (`--ignore-vcs`). Each side has its own `.git`; branches, tags and `HEAD` are exchanged by git's own transport over SSH, three states per ref (confirm in S5) | An index is per machine; Mutagen advises against VCS directories, and its Windows side cannot delete git's read-only objects (an open report). Git's transport is atomic and sends only what is new |
| 18 | What is specific to one OS is not synchronized: the ignore list of a mapping is what git ignores in that folder, shown before the first pass and editable; it is recomputed when a `.gitignore` changes. A folder without git gets a fixed default list. As S5 and R6 left it: git's ignore rules translated to Mutagen's patterns, exceptions for the tracked files they match (a rule ignores only untracked files), then the mapping's own patterns (additions and `!` exceptions); the review also shows the paths git ignores now (`git ls-files --others --ignored --exclude-standard --directory`) | Builds and tests run on Linux there and on the local OS here; Mutagen does not read `.gitignore`. A git-ignored `.env` stays local unless the user lists it. The paths alone missed what git ignores later: a build folder and a `.env` made after the mapping were copied (S5) |
| 19 | Line endings: a mapping of a repository whose working tree has CRLF asks once. Recommended: switch that repository to LF (`core.autocrlf=false`, `core.eol=lf` in its own config, files checked out again; refused while there are uncommitted changes). Otherwise: keep CRLF and give the server's repository `core.autocrlf=true` | Mutagen copies bytes. Measured: with a CRLF tree, git on the server listed 1,773 of 2,186 files as modified and a commit there stored CRLF. With LF on both sides nothing differs and scripts run on the server |
| 20 | A server that already has a server part: Add machine offers to clean it, and to update it in place when it belongs to this tray install and is an older build | Two tray installs writing one server part would corrupt it; a new build of the tray needs the same build on the server |
| 21 | Cleaning stops the sessions and removes the backend, the agents' CLIs, the helper, the `sudoers` rule and the packages the installer added (by its record). Data is listed with checkboxes, all ticked by default: sign-ins, transcripts, project copies. With all ticked, the service user is removed too | Nothing is left behind by default, and nothing the installer did not add is removed |
| 22 | The Add machine form carries a short note: the server is for the user's own agents, and the providers' terms (who may use the account, from where) apply to it as they do locally | The providers bind their terms to the person and their location, not to the server |
| 23 | The server part's archives (x64 and arm64) ship inside each of the tray's packages, in `server/` beside the backend; setup sends the one for the server's architecture through ssh | Setup needs no network on the local side beyond the server itself, the product holds no address of the project, and the server part is always the tray's own build; the cost is about 80 MB a package |
| 24 | Agents install what they need after their own request for more rights, without a root password: the root helper's `packages <name>...` installs packages from the server's repositories (names only, no apt options) for the service user, always; Add machine's **Agents may use sudo without a password** (off by default) adds `NOPASSWD: ALL` to the service user's rule. Each launch on a server writes a block between marker lines into the agent's global instructions (Claude's `~/.claude/CLAUDE.md`, Codex's `AGENTS.md` in its folder, Antigravity's `GEMINI.md`) naming both and nothing else (two lines under one heading: who set the server up and under which account the agent runs is nothing it can act on); Codex without a configuration of its subscription starts with `--sandbox workspace-write --ask-for-approval on-request`, so its request to leave the sandbox reaches the person | The agents' own approval is the person's consent; a password nobody can type in an agent's terminal would make that consent useless. A bare `sudo apt-get` is root (its `-o` options run commands), so the narrow way goes through the helper; full root is the person's choice for a machine that serves agents only. The helper replaces itself only with a setup (decision 12): a server set up before gets `packages` from Add machine's setup in place |
| 25 | A folder mapping owns exactly one Mutagen session: its name and its copy's label. Ending a mapping ends its sessions by id, starting the daemon for it when this backend has not run one yet; a session nobody owns is ended before a mapping makes or uses its own. Every new mapping gets a copy of its own on the server (`<slug>-<8 random hex>`), and a first pass that takes most of the local folder's files away is paused and shown as halted, holding its launch back | A session left by a removed server was resumed by the next daemon against a new, empty copy of the same name and emptied the local folder: Mutagen's own guards (halting on one-sided root emptying and on a missing root) did not stop it while a second session filled that copy. A fresh copy name makes a left session meet a missing root, and the first-pass check covers what the other two miss |

## Shape

A simplified picture of this, next to the one of a single computer: [docs/architecture](../architecture/README.md).

```
local machine                                        server (Debian / Ubuntu)
┌────────────────────────────────────┐               ┌──────────────────────────────────────────────┐
│ client (WinUI / AppKit / GTK)      │               │ user agents-toolkit                             │
│   │ JSON-RPC, protocol 3           │               │                                              │
│ backend ── machines, folders,      │               │ agents-toolkit-server                           │
│   │        launch                  │   ssh (stdio) │   scans sessions, subscriptions, installs,   │
│   ├─ ssh … agents-toolkit-cli relay ──┼───────────────┼─▶ relay ─▶ backend.sock      runs git there  │
│   ├─ mutagen daemon ───────────────┼── ssh ────────┼─▶ mutagen agent ─▶ ~/projects/<folder>       │
│   ├─ git push / fetch ─────────────┼── ssh ────────┼─▶ ~/projects/<folder>/.git                   │
│   │                                │               │                                              │
│ terminal / IDE terminal            │               │ tmux -L agents-toolkit                          │
│   agents-toolkit-cli run --machine …  │   ssh -t      │   agents-toolkit-cli run … (runner)             │
│     (runner: focus, tab, ssh) ─────┼───────────────┼─▶   claude / codex / agy                     │
└────────────────────────────────────┘               └──────────────────────────────────────────────┘
```

## Server layout

```
/home/agents-toolkit/
  .local/lib/agents-toolkit/<build>/        the backend and the CLI (self-contained)
  .local/share/AgentsToolkit/               the server part's data folder (0700): database, status files, backend socket,
                                         token.key, logs (AppPaths, as on a desktop)
  .local/bin/                            claude, codex, agy (each vendor's own installer)
  .claude/  .codex/  .gemini/            the agents' own folders: main sign-ins, transcripts
  .mutagen/                              Mutagen's agent, put there by Mutagen
  projects/<name>-<id>/                  copies of local folders, each with its own .git
  .ssh/authorized_keys                   the user's public key
/usr/local/lib/agents-toolkit-remote/       root-owned helper: update packages, clean
/etc/sudoers.d/agents-toolkit-remote        the service user may run that helper, nothing else
/var/lib/agents-toolkit-remote/install.json the install record: build, the tray install that owns it, packages added,
                                         whether the user was created
```

The server backend is started by `relay` and exits when no connection and no runner is left. Sessions do not depend
on it: they live in tmux. Tokens of extra Claude subscriptions on a server are protected with a key file of mode 0600
in the data folder (there is no keyring): the same protection the agents' own sign-in files have there.

## Setting a machine up

1. The form: address, port, login; password, or a key file, or "as in my SSH configuration"; the public key to
   authorize for the service user (one of `~/.ssh/*.pub`, or a new ed25519 pair made by `ssh-keygen` in `~/.ssh`).
2. The host key: its fingerprint is shown and, once confirmed, added to `known_hosts`.
3. Probe with the setup login: OS and version, architecture, `sudo`, free space, an install record.
4. An install record present: the dialog of decision 20.
5. Install, as a list of steps with their output: packages (`tmux`, `git`, `bubblewrap`, `ca-certificates`, `curl`,
   `procps`, `libssl3` (the name resolves to `libssl3t64` where the release has that), and `sudo` when it is missing),
   the service user and its key, linger for it, the helper and its rule, the server part's files, the chosen agents
   (each by its vendor's installer, as the service user, in a call with the key), the install record.
6. Verify: connect as the service user with the key, `relay`, `hello`.
7. The password leaves memory. From here on every connection is the service user with the key.

Password logins: `SSH_ASKPASS` names the tray's CLI, `SSH_ASKPASS_REQUIRE=force`; the CLI gets the password from the
backend over the local channel. The helper must be an executable: the Windows client does not start a script (S1).

Root steps (S1b): one ssh call a step. Its stdin is the password line and then the step's script; its command is a
fixed wrapper with the script's byte count and SHA-256. The wrapper reads exactly that, then runs the script directly
(a root login), with `sudo -n` (a passwordless rule) or with the line fed to `sudo -k -S -p ''` only; the script's own
stdin is `/dev/null`. The password is in no command line, file or environment on either side. A login that is not root
on a server without `sudo` is refused with that reason (`su -c` with root's password would work the same way: later).
A step that takes long (packages) must survive the loss of its ssh session: it runs detached on the server, with a log
and a status the tray follows and can pick up again.

The server part's archive comes from the local machine (decision 23): the tray's packages ship both archives in a folder
`server/` beside the backend (in the macOS bundle `Contents/Resources/server`, sealed by the bundle's signature); the
local backend takes the one of the server's architecture from there, or from a folder named by an override for
development and tests (`AGENTS_TOOLKIT_SERVER_PACKAGES`), and sends it through ssh with its hash.

## Launching

1. New agent on a server subscription's tile, in a local folder.
2. The backend finds the folder's mapping and waits for its first pass and first history exchange (the button shows
   it; a large folder takes its time once). A folder without a mapping answers the launch with its review
   (`folderNotMapped`): the client confirms it with `folders.map`, then launches again.
3. It opens the launch method's terminal with `agents-toolkit-cli run --machine <id> --launch <id> …`.
4. That runner starts `ssh -t <target> agents-toolkit-cli attach <launch id> …`; on the server `attach` creates or joins
   the tmux session of that launch, whose program is the server's `agents-toolkit-cli run --cwd <copy> --account …`.
5. The server runner attaches to the server backend, the local runner to the local one. The card's session comes
   from the server's scan; its identity is machine + pid.

| Action | Path |
|---|---|
| Focus | local backend → local runner (the local tab or IDE terminal) |
| Stop | local backend → server backend → server runner ends the agent's process group → tmux session ends → `ssh` exits 0 → the local tab closes |
| Connection lost, terminal closed | the local runner ends; the session stays, marked detached on the card; a click opens a terminal that attaches again |
| Sign in, `claude setup-token`, install / switch / uninstall of a CLI | the same wrapping: a local terminal running the server's CLI command through `ssh -t` |

## Folders

A mapping is created at the first launch in a folder on a machine (or from Settings):

1. Git on both sides: the server gets `git init` in the copy; the local side pushes its branches and tags to it
   (`git push <ssh url> 'refs/heads/*:refs/agents-tray/in/heads/*' …`), and the server backend moves its own
   branches and `HEAD` to them and resets its index (`git reset --mixed`): the copy's `git status` then shows the
   same uncommitted work as the local one. A folder without git skips this step.
2. Line endings (decision 19) and the ignore list (decision 18) are settled.
3. `mutagen sync create --name <mapping> --mode two-way-safe --ignore-vcs --no-global-configuration
   --configuration-file <the ignores> <folder> <target>:<copy>`.

As built (R6): the copy is made and git set up in it first (the identity and line endings of the local repository,
shallow pushes accepted), the session made, and the first history exchange run once the first pass is done; the server
then gives git's 100755 files their executable bit (Mutagen's files from Windows have none). `.git` is ignored as a
pattern too (a submodule's `.git` file broke git on the server).

Afterwards:

| What | How |
|---|---|
| Files | Mutagen's daemon, started by the local backend and living as long as it. Its sessions persist and pick up after a restart or a lost connection |
| An agent's turn ends on the server | the server backend tells the local one, which runs `mutagen sync flush`: Mutagen polls a Linux side every 10 s for files it is not yet watching, so the first change of a file there can otherwise take up to 10 s |
| History | per ref (branch, tag, `HEAD`), three states: the value at the last exchange, here, there. Changed on one side: the other is moved to it (`git push` or `git fetch` for the objects, `update-ref` with the old value as a guard, `reset --mixed` when it is the checked-out branch). Changed on both: a conflict, shown, never resolved by the tray. Not while a rebase, merge or cherry-pick is open on either side |
| When history is exchanged | after a flush: every 30 s, at the end of an agent's turn (a server's session working, then not, in the scans), on demand (`folders.exchange`), and once after the first pass. A watcher on `.git` was not built: the 30 s round and the turn's end were enough in the runs |
| Conflicts of files | Mutagen keeps both sides as they are and reports the path (both changed, both made, a file against a folder; an edit against a deletion is none: the edit wins). The folder's state shows them; "keep local" / "keep the server's" moves the other side's version aside on its own machine (never deleted) and a flush carries the kept one over |
| State | first pass, in step, working, conflicts (paths), problems, disconnected: on the tile and in Settings › Machines › folders |

Not exchanged: the index (what is staged), stashes, linked worktrees, submodules.

## Protocol (version 3)

| Area | Change |
|---|---|
| `machines.*` | `list`, `hostKey`, `trustHostKey`, `publicKeys`, `createKey`, `probe`, `setUp`, `update`, `clean`, `remove`, `cancel`, `endSession` (R3); notifications `machines.progress` (setup steps), `machines.changed` (the stored servers now; R4 adds connecting, connected, unreachable, needs update) |
| Sessions | a machine id on a session; `sessions.stop` / `sessions.focus` take machine + pid; a detached mark; `sessions.attach` (R5: `ActiveSession.launch` and `detached`, `SessionFocusOutcome.localPid`, `sessions.attach`, `launch.prepareFolder` asked of a server's backend; added to protocol 4 without a version change) |
| Subscriptions, installs, launch configurations, usage | a machine id on each list and on each call that changes one |
| `folders.*` | `list`, `map`, `unmap`, `setIgnores`, `resolve`, `exchange`; notification `folders.changed` (state, conflicts, problems); `launch.launch`'s `folderNotMapped`; a server's backend only: `prepareCopy`, `copyRefs`, `moveCopyRefs`, `setAsideInCopy`, `removeCopy` (R6, protocol 4 without a version change) |
| `relay`, `attach` | new CLI commands; `relay` carries the existing backend protocol unchanged |

Persistence: schema 4 — `machines` (id, name, address, port, user, identity path, known build) and `folder_mappings`
(machine, local folder, server folder, ignores, line-ending choice, last exchanged refs).

## Where things are today

Paths from a survey of the code on 2026-12-10; check each before relying on it.

| Area | Where |
|---|---|
| Launch | `backend/src/AgentsToolkit.Core/Services/Launch/LaunchService.cs` (checks the folder and the executable locally, picks the method), `Terminals/*Commands.cs` (a terminal's command line per OS), `Run/RunPlanner.cs`, `Commands/AgentCommand.cs` (the agent's command and environment) |
| Runner | `backend/src/AgentsToolkit.Cli/Commands/RunCommand.cs`, `Cli/Runner/` (`RunnerSession`, platforms); backend side `backend/src/AgentsToolkit.Backend/Runners/`, `Sessions/SessionStopper.cs`, `Launch/LaunchWatch.cs` |
| Sessions | `Core/Services/Sessions/` (a scanner per agent: local files and processes, a pid as the identity), `Backend/Sessions/LiveSessionSource.cs` |
| Subscriptions | `Core/Services/Subscriptions/` (`Protection/TokenProtectors.cs`: DPAPI, Keychain, Secret Service) |
| Installs | `Core/Services/Installations/` (plans are functions of the OS; scans, probes and freezes read the local machine directly) |
| Transport | `common/AgentsToolkit.Transport/`, `common/AgentsToolkit.Client/BackendConnector.cs`, `common/AgentsToolkit.Protocol/BackendProtocol.cs`; lifetime `backend/src/AgentsToolkit.BackendHost/BackendLifetime.cs` (exits 3 s after the last client; runners do not count) |
| Persistence | `backend/src/AgentsToolkit.Persistence/` (`AppDatabase.SchemaVersion`, migrations) |
| Settings pages | Windows `frontend/windows/src/AgentsToolkit.WinUI/Components/Settings/`, macOS `frontend/macos/Sources/AgentsToolkitPresentation/Settings/`, Linux `frontend/linux/src/agents_toolkit/presentation/settings/` |
| Stand-ins for tests | `e2e/sandbox/AgentsToolkit.Sandbox/Emulators/EmulatorRoles.cs`; remote agents (R10): `Emulators/Tools/{Ssh,SshKeygen,Tmux,Mutagen}Emulator.cs`, `Storage/Servers/`, `Services/{Ssh,ServerSide,ServerSetup,ServerBackend,Tmux,Mutagen}/`; the harness's `e2e/services/remote/`, `e2e/services/backend/`, `e2e/fixtures/remote.ts`; docs/testing/harness/remote.md |
| Machines (R1) | `backend/src/AgentsToolkit.Domain/Config/Machines/` (Machine, SshEndpoint, MachineIds, StoredMachines, FolderMapping(s)); `AppConfig.Machines` / `FolderMappings`; `Machines/` under `backend/src/AgentsToolkit.Persistence/` `Entities`, `Configurations` and `Repositories`, migration `AddMachines`; `common/AgentsToolkit.Protocol/Api/IMachinesApi.cs`, `Json/WireOmissions.cs`; `backend/src/AgentsToolkit.Backend/Api/MachinesApi.cs`, `Machines/MachineGuard.cs` (the one place that refused another machine; replaced by `MachineRouter` in R4) |

| SSH layer, relay, server mode (R2) | `backend/src/AgentsToolkit.Core/Services/Remote/` (RemoteService: Config\ the tray's SSH configuration, Ssh\ the command lines, SshProcess, failures, HostKeys\, Askpass\, Models\ ServerLayout); `backend/src/AgentsToolkit.Backend/Machines/` (ServerConnector, SshRelayConnector, ServerLink, SshConfigSync), `Api/ServerLaunchApi.cs`, `BackendMode.cs`; `backend/src/AgentsToolkit.BackendHost/` (`--server`, StopSignals, BackendLifetime); `backend/src/AgentsToolkit.Cli/Commands/RelayCommand.cs`, `AskpassCommand.cs`, `Relay/`, `Runner/Unix/ProcTable.cs`; `common/AgentsToolkit.Client/` (IBackendConnector, BackendChannel, BackendHandshake); `scripts/package-linux-server.sh`; `docs/protocol/relay.md`; `backend/tests/AgentsToolkit.Remote.IntegrationTests/` |

| Setup, update, clean (R3) | `backend/src/AgentsToolkit.Core/Services/ServerSetup/` (ServerSetupService; Scripts\ the server-side sh, embedded; Steps\, Flows\, Probe\, Records\, Archives\, Keys\, Sessions\, Failures\, Abstractions\); `backend/src/AgentsToolkit.Domain/Machines/` (the API's types); `common/AgentsToolkit.Protocol/Api/IMachinesApi.cs`, `common/AgentsToolkit.Client/Api/RemoteMachinesApi.cs`; `backend/src/AgentsToolkit.Backend/Api/MachinesApi.cs`, `Machines/` (MachineStore, MachinesWatch, ServerVerifier); `frontend/linux/src/agents_toolkit/protocol/` (models, api, backend); `frontend/macos/Sources/AgentsToolkitProtocol/Models/MachineSetup.swift`, `MachineRuns.swift`; `docs/protocol/methods.md` (Adding, updating and cleaning a server); `backend/tests/AgentsToolkit.Remote.IntegrationTests/` (Setup*Tests, TestBackend, SetupServer, ServerSnapshot) |

| Links, merging, routing (R4) | `backend/src/AgentsToolkit.Backend/Machines/` (MachineLinks, ServerConnection, ServerData, ServerStamps, ServerScanPart, MachineRouter, ServerTerminals, IServerConnector), `State/MergedState.cs`, `Sessions/ScanMerge.cs`; `backend/src/AgentsToolkit.Domain/Accounts/SubscriptionKeys.cs`, `Machines/MachineConnection.cs`, `Sessions/ServerScan.cs`, `Launch/LaunchCommand.cs`; `common/AgentsToolkit.Protocol/Models/ServerSettings.cs`, `BackendStateViews.cs`; `backend/src/AgentsToolkit.Core/Services/Launch/Commands/MachineCommands.cs`, `Remote/Models/RemoteCommand.cs` (Of), `Remote/Ssh/SshCommandLine.cs` (Terminal); migration `AddMachineKeys`; `backend/tests/AgentsToolkit.Remote.IntegrationTests/RemoteAgentsTests.cs`, `RealRemoteAgentsTests.cs` |

| Launch on a server, tmux, detached sessions (R5) | `backend/src/AgentsToolkit.Core/Services/ServerSessions/` (Tmux\ TrayTmux, TmuxConfiguration + `tmux.conf`, UserScope, AttachEnvironment; AttachCommands, ServerProjects), `Services/Launch/Models/ServerRun.cs`, `LaunchService.LaunchOnServer`, `OpenCommand` with a launch method, `Terminals/*` (`RunArguments` with a server run), `Remote/Ssh/SshCommandLine.cs` (Attach); `backend/src/AgentsToolkit.Cli/Commands/AttachCommand.cs`, `RunCommand.cs` (`--machine`, `--server-launch`), `Runner/Remote/` (ServerSessionRun, RemoteRunnerPlatform); `backend/src/AgentsToolkit.Backend/Machines/ServerLaunches.cs`, `IFolderSync.cs` + `NoFolderSync.cs` (R6's seam), `Runners/RunnerRegistry.cs` (FindRemote, ServerLaunchOf), `RunnerActions.cs` (FocusRemoteAsync, StopRemoteAsync), `Api/SessionsApi.cs` (launch names, detached marks, attach), `Api/ServerLaunchApi.cs` (`launch.prepareFolder`), `Rpc/BackendServer.cs` (DesktopIdle); `backend/src/AgentsToolkit.Domain/Config/Machines/ServerFolders.cs`; `backend/tests/AgentsToolkit.Remote.IntegrationTests/RemoteSessionsTests.cs`, `RealRemoteSessionsTests.cs`, `PseudoConsole.cs`, `SessionDriver.cs`; `docs/remote-agents/measurements/s3-tmux.md` |

| Folders (R6) | `backend/src/AgentsToolkit.Core/Services/FolderSync/` (Mutagen\, Git\, History\, Copies\, Helpers\, Models\), `Processes/KillOnCloseJob.cs`, `Paths/AppPaths.cs` (MutagenDir, FoldersDir); `backend/src/AgentsToolkit.Domain/Folders/`; `common/AgentsToolkit.Protocol/Api/IFoldersApi.cs`, `common/AgentsToolkit.Client/Api/RemoteFoldersApi.cs`; `backend/src/AgentsToolkit.Backend/Folders/` (FolderSync, FolderWorker, FolderWork, HistoryExchange, MutagenHost, FolderReviews, TurnEnds), `Api/FoldersApi.cs`, `Api/ServerFoldersApi.cs`, `Machines/IFolderSync.cs`; `backend/src/AgentsToolkit.Cli/Shim/` + the project's `mutagen-ssh` hosts; the clients' folder models and marks (`frontend/windows/.../Card/Helpers/FolderMarks.cs`, `frontend/linux/src/agents_toolkit/protocol/models/folders.py` + `domain/folders.py`, `frontend/macos/Sources/AgentsToolkitProtocol/Models/Folders.swift` + `FolderMapping.swift`, `AgentsToolkitPresentation/Card/FolderMarks.swift`); `backend/tests/AgentsToolkit.Remote.IntegrationTests/FolderSyncTests.cs`, `RealFolderSyncTests.cs`; `docs/remote-agents/measurements/s4-s5-folders.md` |

| The Windows client's screens (R7) | `frontend/windows/src/AgentsToolkit.WinUI/Components/Machines/` (MachinesPage, AddMachineView, CleanMachineView + CleanWindowView, RunStepsView, MachinesUi; ViewModels\ MachinesViewModel, AddMachineViewModel.*, CleanMachineViewModel, RunViewModel, IMachinesActions; Helpers\ MachineStates, RunSteps, ProbeFindings, ExistingInstallChoices), `Components/Folders/` (FolderReviewView, FolderDetailsView; ViewModels\, Helpers\ FolderStates, IgnoreLines), `Components/Settings/ViewModels/SettingsViewModel.Machines.cs`, `Components/Card/Helpers/RecentPlaces.cs`, `CardViewModel.Machines.cs`, `Common/Shell/AgentActions.Machines.cs`, `AgentActions.Folders.cs`, `TrayController.Machines.cs`, `Demo/DemoMachines.cs`, `Resources/Texts.Machines.cs`, `Texts.Folders.cs`; tests under `frontend/windows/tests/AgentsToolkit.WinUI.Tests/Components/{Machines,Folders}/`; `docs/remote-agents/ui.md`; `docs/testing/windows/12-remote-agents.md` |

Every path above was checked on 2026-12-10 (R1, and R2's row after R2) and 2026-12-11 (R3's to R7's rows): each
exists.

What assumes one machine and must learn about machines: the folder checks (`Directory.Exists`), the search for an
agent's executable, a session's identity (pid), the runner's search by parent processes, the installs' scans, the
launch watch's folder comparison, the backend's lifetime. Since R4 a session's identity is machine + pid on the wire and
in the clients, the installs' scans and the searches run on the server's own backend, and settings name a subscription
by machine and id. Since R5 a launch on a server checks the local folder here and the agent in the server's scan, the
local runner wraps the server's ssh, the launch watch settles a server launch by its id, and a running setup keeps the
backend; the folders' synchronization is R6's.

## Measured

Windows 11 client, Ubuntu 26.04 server, local network.

| Id | Result |
|---|---|
| S1 | OpenSSH for Windows 9.5p2 and 10.0p2: with `SSH_ASKPASS_REQUIRE=force` the client asks an `.exe` helper for the password and logs in, with or without `DISPLAY`. A `.cmd` helper is never started. macOS (OpenSSH 10.3p1) and Linux (9.2p1, 9.6p1): the same with a script or the CLI as the helper, also from a path with a space; the prompts are `<user>@<host>'s password: ` and, for keyboard-interactive, `(<user>@<host>) Password: `. |
| S1b | [measurements/s1b-s6.md](measurements/s1b-s6.md), parts A and B. A password reaches `sudo` through `ssh` without a terminal on Debian 12 / 13 and Ubuntu 22.04 / 24.04 / 26.04, with classic sudo and with sudo-rs, when one ssh call carries the password line and the script on stdin and a fixed wrapper reads exactly one line and exactly N bytes, then feeds the line to `sudo -k -S -p ''` only: 42 of 42 runs right from the Windows client (password sudo, passwordless sudo, root login, not in sudoers, wrong password, a password with quotes, `$`, a backslash and Cyrillic, no sudo), the password in no process's arguments or environment. The plain form (`sudo -S sh -s` with password + script) is unsafe: with a passwordless rule the shell runs the password line as a command and prints it, and a wrong password eats script lines. A validated timestamp does not carry over to the next ssh call. Windows `ssh.exe` 9.5p2 delivered stdin whole up to 1 MB (110 of 110) and crashed at exit in 98 of those runs: the exit code stays in-band. Once a 20 s session from Windows ended early and stopped the remote script with it |
| S6, the parts without a sign-in | the same file, parts C and D, on Ubuntu 26.04 with logind. tmux survives the last logout without linger while `KillUserProcesses=no` (the default); with `KillUserProcesses=yes` only linger plus `systemd-run --user --scope` survives. `/run/user/<uid>` goes when nothing of the user runs. The three vendors' installers run without a terminal as the service user (33 s, 10 s, 6 s; 1.1 GB in all; no node or unzip), each into `~/.local/bin`, which a plain ssh command does not have on its PATH. Codex's sandbox works there without a sign-in and uses the system `bwrap`. One name, `libssl3`, installs the right library on all five releases. The archive built on Windows had no executable bits |
| S3, without macOS Terminal | [measurements/s3-tmux.md](measurements/s3-tmux.md); the tray's `tmux.conf` follows it. Windows Terminal 1.25 (OpenSSH for Windows 9.5p2) and Ptyxis 50.1 (VTE 0.84) over `ssh -t` into tmux 3.6 on Ubuntu 26.04, with Claude Code, Codex and Antigravity; tmux 3.2a, 3.3a, 3.4, 3.5a, 3.6 and 3.7c in a pty matrix, the final file also in the five real images. The file loads silently on all six; colours (truecolor via `RGB`), unicode (needs `-u` or a UTF-8 `LANG`, else `_`), titles, focus, bracketed paste, resize, detach and attach again with the same screen work. Shift+Enter is Enter in both terminals whatever tmux does: the agents' newline keys are Ctrl+J (all), `\` + Enter and Alt+Enter (Claude; Alt+Enter is WT's full screen), Ctrl+Enter in WT. Claude and agy ask for modifyOtherKeys and read tmux's xterm form (Ctrl+C, Shift+Tab measured); Codex asks for none. No tmux answers the kitty protocol. OSC 52 reaches the Windows clipboard (from the pane and from tmux's mouse copy), never a VTE terminal. The wheel scrolls tmux's history over Claude and goes to Codex. Right-click opened tmux's pane menu with Kill: unbound. A local `TERM` without terminfo on the server (Ghostty, kitty, Alacritty, foot, WezTerm) makes tmux refuse to start. Once WT's answer to tmux's DA1 query was typed into Claude's input (3.6, 1 of 15 clients, cause open); 3.4 and 3.5a type a split answer whenever its pieces are further apart than `escape-time`: 50 ms now |
| S3, macOS Terminal | the same file, parts G and G2: Terminal.app 2.15 on macOS 26.6, alone and over `ssh -t` into tmux 3.6 on the Ubuntu 26.04 VM with the tray's `tmux.conf`, with Claude Code, Codex and Antigravity. Truecolor (Terminal sets `COLORTERM=truecolor`), unicode, titles, focus, bracketed paste, resize, detach and attach again with the same screen work. Shift+Enter is Enter, and Ctrl+Enter and Option+Enter send nothing (Meta on): the newline keys are Ctrl+J (Claude, Codex measured) and `\` + Enter. Esc, Ctrl+C, arrows reach the agents; the wheel scrolls tmux's history over Claude and Codex's own. No OSC 52, and every drag (Option-drag too) goes to tmux: nothing reaches the Mac's clipboard from a pane. Its answers to tmux 3.6's queries come 0.1 – 0.2 ms apart. A pane's curly underline (`usstyle`: `ESC[4::3m`) shows as a yellow background: `usstyle` dropped from `tmux.conf` (version 2, G2). The tray's `ssh -F` does not read macOS's `SendEnv LANG LC_*` |
| S3, `tmux.conf` version 2 | the same file, part H: in Windows Terminal and Ptyxis version 2 changes four capabilities only (`Smulx`, `Setulc`, `Setulc1`, `ol`); tmux 3.6 then sends nothing for a curly, double, dotted or dashed underline and drops an underline's colour, so the text loses them; keys, colours, unicode and titles as before. All three agents' programs carry styled underlines. The runner passes `attach --styled-underlines` from Windows Terminal (`WT_SESSION`) and VTE (`VTE_VERSION` ≥ 5200) when no `TERM_PROGRAM` / `TERMINAL_EMULATOR` names another terminal, and `attach` starts its tmux client with `-T usstyle`: every style drawn right in both terminals |
| S4 | [measurements/s4-s5-folders.md](measurements/s4-s5-folders.md). Mutagen 0.18.1 (still the latest): six archives' SHA-256 checked against its `SHA256SUMS`. `MUTAGEN_SSH_PATH` names the only folder searched for `ssh`/`scp`; what it passes and expects (exit 127 → install the agent; `uname`, `chmod`, the copy and `install` fail on any other code) measured through a shim. Its own `MUTAGEN_DATA_DIRECTORY` (a random pipe on Windows), `MUTAGEN_DISABLE_AUTOSTART=1` (else any command starts a daemon), `daemon run` as a child (0.6 s), a second daemon refused by the lock, a crash leaving nothing that blocks. `sync list` in JSON; `flush`; ignores change only by a new session (both sides keep what they had; what stops being ignored merges, a difference becomes a conflict). Files from Windows 0600 without the executable bit. A frozen server noticed in 12 s, back 12 s after; a network cut noticed in 20 s, back 5 s after; a restart back in 15 s; idle 0 CPU. 30,000 files and 1 GB in 178 s. Linux and macOS as the local side with two sh scripts as the shim (macOS: here → there 82 ms, there → here 41 ms, idle 0 CPU, 26 MB). Not measured: a laptop's sleep, an IDE on the tree |
| S5 | The same file. Each side's own `.git`, refs by push/fetch through the shim: a commit each way, a branch made and switched each way, an amend, both at once (diverged, nothing moved), staged work becoming untracked after a move, tags, a rebase open (waited for), hooks never run, CRLF with `core.autocrlf=true` there (clean; LF stored), the switch to LF, a shallow clone of django (first push 1.35 s, `receive.shallowUpdate`), a submodule (with `.git` ignored as a file), a worktree, LFS (modified there), the identity copied. Git's ignored paths are not enough (decision 18 above); git's rules alone hide tracked files they match (found with django on the real machine in R6: exceptions follow the rules) |
| S2 | Both Windows clients, started windowless from the interactive session: 200 round trips of a 200-byte JSON line through `ssh … cat` without a loss, 1.5 – 2.2 ms each, 0.2 – 0.35 s to connect; exit 0 at once when stdin closes, when the remote command ends with stdin open, and when the server ends first. Started from inside an SSH session of the same Windows machine (no desktop) the client hangs after the channel closes: the relay keeps a kill timeout, and tests on a Windows guest run through an interactive scheduled task |

Mutagen 0.18.1 (`--ignore-vcs`, two-way-safe) and Unison 2.54.0 (`-batch -auto -repeat watch`), a repository of 2,186
files (12 MB) with a CRLF working tree, both through the Windows OpenSSH client as it is:

| | Mutagen | Unison |
|---|---|---|
| First pass | 16 s with its agent's install, 2.6 s repeated | 13 s, 4.4 s repeated |
| New file, local → server / server → local (median) | 57 ms / 62 ms | 0.58 s / 0.81 s |
| Edit, local → server / server → local | 40 ms / 73 ms | 0.55 – 0.81 s / 0.85 s |
| 300 new files, local → server / server → local | 0.4 s / 3.7 s | 2.3 s / 3.4 s |
| Memory, local / server | 30 MB / 20 MB | 29 MB (two processes) / 11 MB |
| Download | 102 MB (client 14 MB, agents for every platform 97 MB) | 32 MB, of which 5 MB are needed |
| Watching | Windows, macOS, Linux | Windows and Linux; the macOS build has no watcher |
| With `.git` synchronized whole, one side at a time | commits arrived both ways, `git fsck` clean | the same |
| Line endings | `git status` on the server: 1,773 of 2,186 files modified; a commit there stored CRLF | the same |

Mutagen's first change of a file on the server took up to 9 s (the 10 s poll), and 1 of 43 server-side changes did not
arrive within 60 s (not seen again). Not tested: git on both sides at once, `git gc`, a lost connection.

## Still to measure, before the stage that needs it

| Id | Question | Needed by |
|---|---|---|
| S3, what is left | macOS Terminal with "Use Option as Meta key" off and its ⌘R selection (S3's part G2 measured the rest; the macOS side's check in R10); iTerm2; styled underlines in conhost, the IDE terminals and the Linux emulators other than VTE (part H: given back to Windows Terminal and VTE only). Also open: IDE terminals (VS Code, JetBrains), a terminal that sends Shift+Enter apart (kitty, Ghostty, WezTerm), the agents' streaming and scrolling once signed in on the server (S6), the cause of the DA1 answer typed into Claude on tmux 3.6 | R7 – R9 (the macOS client) |
| S4, what is left | a laptop's sleep, idle CPU with an IDE open on the watched folder | R7 – R9 |
| S6 | What is left of it, each needing a sign-in: Claude's sign-in in tmux over SSH, `codex login --device-auth`, agy's file token, the status line with the server CLI's path. Also not measured: Debian on a real logind system (a container has none) | R4, R5 |

## Stages

Each stage ends with its unit tests green, `AGENTS.md` and `docs/protocol` in step, and the three clients building.

| Stage | What | Done when |
|---|---|---|
| R1 | Domain, persistence, protocol: `Machine`, `FolderMapping`, schema 4, protocol 3 with a machine id (this computer is a machine too), docs/protocol, the clients' models and fixtures | the existing features work unchanged through protocol 3 on all three clients |
| R2 | SSH layer in Core (`Services/Remote`): the tray's ssh configuration, targets, host keys, askpass; CLI `relay`; the backend's server mode (lifetime, file key source, no desktop parts); the Linux server package in the build scripts and CI | a hand-installed server part answers `hello` and `sessions.scan` through `relay` from each local OS |
| R3 | Setup, update, clean: the installer and helper scripts, the install record, progress, the existing-install dialog | a fresh Debian and a fresh Ubuntu are set up from address + login + password, updated, and cleaned back to their first state, from the backend's API |
| R4 | The local backend merges a machine's subscriptions, installs, usage and sessions into its answers; connection states; sign-in and CLI installs through `ssh -t` | a server subscription signs in and shows its limits; CLI Control lists and switches a server's CLIs |
| R5 | Launch: the wrapping runner, `attach`, tmux, detached sessions, Stop and Focus | an agent starts on the server from each launch method, survives a dropped connection, attaches again, stops from the card |
| R6 | Folders: Mutagen's download and daemon, mappings, the ignore list, line endings, the history exchange, states and conflicts | a repository edited on both sides stays in step, commits made on either side appear on the other as commits, a conflict is shown and resolved |
| R7 – R9 | Clients, Windows first, then macOS, then Linux: Settings › Machines (list, Add form, progress, existing-install and clean dialogs, folders), the tile's machine mark, the session's machine and detached marks, the folder's state | each client passes the test plan `12-remote-agents` |
| R10 | Tests and docs: `ssh`, `tmux` and `mutagen` stand-ins in the sandbox, integration tests against Debian and Ubuntu containers running `sshd`, e2e specs, test plans `docs/testing/{windows,macos,linux}/12-remote-agents.md`, README, CHANGELOG, wiki | CI runs the integration tests; the e2e specs are green on the three OSes |

## State of the stages

### R1 — done 2026-12-10

What is in place:

- **Domain** (`Config/Machines/`): `Machine` (id, name; a server's `SshEndpoint`: address, port, user, identity file path,
  each checked as `ssh` would read it; known build), this computer = `MachineIds.Local` (`local`), never stored, its name
  the host name; `StoredMachines` (the servers in `AppConfig.Machines`); `FolderMapping` (machine, local folder, server
  folder, ignores, `LineEndingChoice`, exchanged refs) in `AppConfig.FolderMappings`. The settings draft has no part of
  them: machines change through `machines.*` methods (R3), mappings through `folders.*` (R6).
- A `MachineId` (null = this computer) on `ActiveSession`, `RecentSession`, `Account`, `AccountUsage`, `AgentInstall`,
  `AgentInstalls`, `AgentLaunchConfigs`, `SessionStop`, `LaunchRequest`.
- **Persistence**: schema 4, tables `machines` (ordered) and `folder_mappings` (ignores and refs as JSON columns,
  removed with their machine); a schema 3 database migrates and keeps its rows (`SchemaUpgradeTests`).
- **Protocol 3** (`docs/protocol/README.md`, Machines): `machines.list`; `machineId` on the types above (left out for
  this computer) and on every call about them (a parameter, or the value's own id); `machineUnavailable`. The backend
  refuses every machine but this computer in `MachineGuard`, before anything runs. The stored servers and mappings are
  not on the wire (`WireOmissions`).
- **Clients**: the C# client and the WinUI client (rows carry the machine id; focus, stop, resume, launch, pin, tile
  look, remove, default and delete-folder send it back; pages that list only this computer's data name this computer);
  the Python client (models, API, rows and actions, the same way); the Swift client (models, API, rows and actions;
  `machines.list`); the samples and every client fixture.

What was verified, on Windows only: every .NET test project except the Docker-based CLI integration tests, the Linux
client's pytest, pyright (strict) and ruff in a scratch environment. Afterwards, on a Mac (Swift 6.4, arm64): the Swift
package builds in debug and release without warnings and its tests pass (protocol 20, presentation 36, the fixture
round trip over all 39 fixtures). Not verified: no e2e run; no client was started against the new backend; nothing
else ran on macOS or Linux.

Open for later stages:

- Subscription ids are unique only within a machine, but tile looks, launch methods, launch configuration choices,
  default subscriptions and `SessionsSnapshot.usage` are still keyed by the subscription id alone: R4 has to key them by
  machine and id (a server's main Claude subscription is `main` too).
- Pins (`PinnedSession`) and the settings draft (`DefaultChoice`, `VersionChoices`, `LaunchMethodChoice`, the draft's
  launch configurations by agent) hold this computer's data only; R4 / R7 decide their shape for servers.
- `FolderMapping.ExchangedRefs` lives in `AppConfig`, so saving it goes through `AppState.UpdateConfig`, which publishes
  `state.changed` to every client: R6 should write the refs of an exchange without that (a repository write of its own).

### R2 — done 2026-12-10

What is in place (the details in `docs/protocol/relay.md`):

- **The tray's SSH configuration** (decision 8): `<data>/ssh/config` (0600, folder 0700), one `Host agents-toolkit-<id>`
  per stored server (HostName, Port, User, IdentityFile + IdentitiesOnly when stored, UserKnownHostsFile = the tray's
  `<data>/ssh/known_hosts` then `~/.ssh/known_hosts`, StrictHostKeyChecking yes, ServerAlive 15 × 3, ConnectTimeout
  10), then `Match all` and `Include ~/.ssh/config` (the user's file for every host; R10); written by the desktop backend at its start and whenever a saved change alters the
  stored servers (`SshConfigSync`; none while there never was a server), and before every relay. The user's SSH files
  are never written.
- **Targets and command lines** (`Core/Services/Remote`): `SshTarget`, `RemoteCommand` (exec + POSIX-quoted words),
  `SshExecutable` (System32\OpenSSH, /usr/bin, PATH), `SshCommandLine.Batch` (the relay: `-F … -T -o BatchMode=yes
  agents-toolkit-<id> -- "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'relay'"`), `SshCommandLine.WithPassword`
  (the setup login through askpass); `SshProcess` (no window, stdio redirected, stderr kept and logged, closed input then
  a kill after 3 s; `RunAsync` runs a command to its end, stdin open until ssh exits), `RemoteCommand.Reporting` +
  `RemoteExit` (the exit code as the output's last line: the Windows client crashed at exit in 4 of the first 6
  password logins, 0xC0000005 / 0xC0000374, losing its own), `SshFailures` (exit code + messages → host key
  unknown / changed, authentication, unreachable, not installed, other).
- **Host keys**: read through ssh itself (`-F none`, `accept-new` into a throwaway file, no login method), not
  ssh-keyscan (the Windows build offers a key exchange it does not support); fingerprint as ssh shows it; a confirmed
  key replaces the host's lines in the tray's `known_hosts`.
- **Askpass** (decision 10): `AskpassVault` (passwords in memory by a 256-bit reference, until the ticket is disposed or
  30 min), the CLI as `SSH_ASKPASS` (`SSH_ASKPASS_REQUIRE=force`, `AGENTS_TOOLKIT_ASKPASS`, `AGENTS_TOOLKIT_INSTANCE`), which
  asks the backend `askpass.password`; password prompts only.
- **CLI `relay`**: the user's backend channel, starting `agents-toolkit-backend --server` (without relay's stdio) when none
  listens, bytes both ways until either side closes, nothing else on stdout, a failure on stderr; the data folder 0700
  before its log. On Linux the runner reads `/proc` instead of `ps`.
- **Server mode** (`--server`, `BackendMode.Server`): a runner counts as company; SIGTERM / SIGINT stop it cleanly; the
  database before the channel; the data folder 0700; the token key in `<data>/token.key` (0600; refused when others may
  read it); OpenSSL checked at the start (missing: a logged error, token protection and downloads refuse); every
  `launch.*` refused; refused calls logged. New error kind `unsupported` (older clients read `failed`; no version
  change). Desktop mode is unchanged.
- **The local side** (`Backend/Machines`): `ServerConnector` → `SshRelayConnector` (ssh … relay, hello, protocol and
  build checked) → `ServerLink` (the C# client's `RemoteBackend` over the ssh process, reconnecting with a new ssh). A
  failure is `machineUnavailable` with a `ServerConnectException` (`ServerProblem`) inside. Nothing routes there yet:
  `MachineGuard` refuses every other machine.
- **Server package**: `scripts/package-linux-server.sh` → `agents-toolkit-server-<version>-linux-<x64|arm64>.tar.gz`
  (backend + CLI self-contained, `-p:IdePlugins=false`); CI's Linux package job builds both, checks that the x64 one
  answers hello through relay, uploads `release-linux-server`, and the release lists them.

What was verified, on Windows only (OpenSSH for Windows 9.5p2): every .NET test project of the backend, common and the
clients (Domain 201, Core 734, Persistence 96, Backend 94, Protocol 19, CLI 86, WinUI 274, UI 255, TestEngine 29,
Sandbox 101, the CLI's Docker tests 5); the Linux client's pytest (1103, 3 skipped), ruff and pyright (strict); the
WinUI client's build; `package-linux-server.sh x64` (the archive holds the backend and the CLI only); and
`AgentsToolkit.Remote.IntegrationTests` against debian:12-slim, ubuntu:22.04, ubuntu:24.04 and ubuntu:26.04 containers
with a hand-installed linux-x64 server part: an untrusted host key refused, the key read through ssh and trusted, hello
and `sessions.scan` through relay with the build check, the data folder 0700, `launch.apps` refused and logged, the
backend gone 3 s after the last connection, a clean SIGTERM stop, and a password login through the CLI as askpass.

Then on macOS and Linux, 2026-12-10. Unit tests on a Mac (arm64, macOS 26, SDK 10.0.404) and in an Ubuntu 24.04 SDK
container as a non-root user, the same on both: Domain 197, Core 702, Persistence 94, Backend 93 (each with
`Paths!=Windows`), Protocol 19, CLI 86 (its relay and askpass tests run the built CLI). The Swift client got `case
unsupported` and a test of it (and one that an unknown kind still reads as `failed`); its package builds in debug and
release without warnings, tests: protocol 22, presentation 36. As the local side, against the linux-x64 server part
hand-installed on Debian 12 (sshd in a container), with macOS's own ssh (OpenSSH 10.3p1) and Linux's (Ubuntu 24.04:
9.6p1, Debian 12: 9.2p1), by hand and through the product's code (a throwaway program over `ServerConnector`,
`RemoteService` and the CLI as askpass helper):

- the host-key probe stores the key ssh negotiates, and its fingerprint is the server's `ssh-keygen -l`;
- the configuration as `SshConfigWriter` writes it, paths with spaces quoted (as macOS's `Application Support`), is
  read back by `ssh -G`, with `Include ~/.ssh/config` and `~/.ssh/known_hosts` second too (`controlmaster false`,
  `updatehostkeys false`; a missing user configuration is taken silently). ssh expands that `~` from the user's
  account, not `$HOME`: a test that moves `HOME` still reads the real `~/.ssh/config` unless it passes its own
  `SshUserFiles`;
- an untrusted key refused as `HostKeyUnknown`; once trusted, hello with the build check, `sessions.scan`,
  `machines.list`, `launch.apps` refused as `unsupported`; ssh exits 0 at once when its input closes (11 – 30 ms); a key
  the server refuses, a changed host key, nothing listening, a name that does not resolve and a user without the server
  part each classified as such from that ssh's messages;
- a password login through a shell-script helper and through the CLI as `SSH_ASKPASS` (on macOS also from a path with
  a space), no terminal: the prompts ssh passes are `user@host's password: ` (password) and `(user@host) Password: `
  (keyboard-interactive), both answered by `AskpassPrompts` (S1b's askpass part; `sudo -S` is still open);
- timings: a first connection 1.1 – 1.7 s (the server's backend started), 0.3 s to a running backend; 100 round trips,
  median 1.0 ms over a Docker network, 8 ms from the Mac through an SSH tunnel to the container;
- on the server: SIGINT stops the backend as cleanly as SIGTERM (log line, socket removed, the relay ends); the runner's
  `/proc` table agrees with ps on the same processes and finds its own terminal.

No defect was found in the Unix paths; nothing in the backend or `common/` changed for them.

Not verified: a macOS or Linux desktop backend writing the configuration at its start (`SshConfigSync`: unit tests
only); a real server over a network from macOS (the tests reached a container through a tunnel); arm64 (built only); a
server without libssl (the probe and the refusals have unit tests only: sshd itself needs OpenSSL); CI's new steps (not
run); no e2e run; no client was started against the new backend.

Open for later stages:

- **R3**: the installer must put the server part into `~/.local/lib/agents-toolkit/<build>/` and link `current` (the path
  the relay runs; `ServerLayout`); the package's folder is `agents-toolkit-server-<version>-linux-<arch>`. Setup commands
  run as `RemoteCommand.Reporting` through `RemoteService.PasswordCommand` + `SshProcess.RunAsync` (ssh's own exit code
  is unreliable on Windows); the key-file and "as in my SSH configuration" logins have no command line yet; a
  password piped to `sudo -S` is unmeasured (S1b); the host-key probe logs in as `agents-toolkit` with no method (a failed
  attempt in the server's log; fail2ban may count it). Verify step: `StartRelay` writes the machine into the
  configuration even before it is stored.
- **R4**: route through `ServerLink`s (one per connected server), stamp the machine id on merged items; the server's
  launch API refuses, so sign-ins and CLI installs are the local backend's `ssh -t` terminals; Antigravity's update
  freeze writes `~/.config/environment.d`, which an SSH login does not read.
- **R5**: the CLI's `run` on a server must use `TokenProtectors.ForServer` and check OpenSSL before it decrypts (it
  uses the key ring today, and would abort without libssl); whether the server's backend and tmux survive the last
  logout without linger (S6).
- The server layout above said `.local/share/agents-toolkit/`; the code (AppPaths) uses `.local/share/AgentsToolkit/`, as on
  a desktop, and the layout now says so.

### R3 — done 2026-12-11

What is in place:

- **Server-side scripts** (`backend/src/AgentsToolkit.Core/Services/ServerSetup/Scripts/`, POSIX sh, LF, embedded in Core):

| File | Runs as | What |
|---|---|---|
| `wrapper.sh` | the setup login | design (f) of the measurements, the one ssh command argument (`exec sh -c '<wrapper>' agents-toolkit-wrapper <N> <sha256> <root\|user>`); stdin = password line (empty without one) + the script's N bytes. Prints `agents-toolkit-elevation: root\|sudo-nopasswd\|sudo-password`; exits 90 mktemp, 91 no password line, 92 damaged, 93 no sudo, 94 sudo needs a password but the line was empty; `user` mode runs the script as the login; the EXIT trap prints `agents-toolkit-exit:N`; HUP, INT, PIPE and TERM (a terminated session) remove its folder and print no exit line, so the tray takes the session for lost and follows the step's job |
| `lib.sh` | — | after every script's preamble: marks (`agents-toolkit-<kind>: <text>`), the install record (one key a line, read back by sed: `version, owner, build, state (installing\|installed\|cleaned), packagesAdded, userCreated, lingerSet, updatedAt`; 0644 in `/var/lib/agents-toolkit-remote/`), packages (`at_missing_packages`: libssl3 counts when libssl3t64 is there; `at_ensure_packages`: `dpkg --configure -a` (dpkg itself never waits for its lock: `at_dpkg` runs it again while it says the lock is taken, up to 5 min, as apt's `DPkg::Lock::Timeout=300` does), the names into the record before apt, `apt-get update` and `install` tried again together up to 5 times with pauses of 10 – 40 s, then the set added = installed now − the list before **this job** (`packages-before`, taken once per job token); `at_purge_packages`: `dpkg --purge` passes with `SUDO_FORCE_REMOVE=yes` (through `at_dpkg`), a package something now needs kept and named `agents-toolkit-kept:`), the service user's processes from /proc, the ancestry, and jobs |
| `probe.sh` | setup login, `user` mode | facts (`agents-toolkit-fact: name=value`: os-id, os-version, os-name, machine, glibc, free-kb of /home, systemd, sudo, service-user, missing, record yes\|no\|unreadable) and the record's lines |
| `root-check.sh` | `root` mode | the probe's second call: `uid=0` once elevation worked |
| `prepare.sh` | root | another install's record refused (`foreign`, 70), an account `agents-toolkit` with no record (`user-taken`, 71), a record that does not read (`broken`, 72); else the first record (state `installing`) |
| `packages.sh` | root, job | `at_ensure_packages` (the plan's list + sudo when missing) |
| `service-user.sh` | root | `useradd -m -s /bin/bash agents-toolkit` when missing (the record's `userCreated` first); the key appended to `authorized_keys` by the service user itself (`runuser`) |
| `linger.sh` | root | `loginctl enable-linger` + record; without systemd `agents-toolkit-result: unavailable`, exit 0 |
| `install-helper.sh` | root | the helper's text after `# ==== the helper follows ====`; installed 0755 root at `/usr/local/lib/agents-toolkit-remote/agents-toolkit-remote`, the rule `agents-toolkit ALL=(root) NOPASSWD: <helper>` (0440) in `/etc/sudoers.d/agents-toolkit-remote` after `visudo -cf` |
| `agents-toolkit-remote.sh` | root (sudo by the service user, or a setup login) | **the helper**: `update <token>` (packages ensured, the build `current` names recorded, state `installed`) and `clean <token> [sign-ins] [transcripts] [projects]` (the service user's processes stopped but the caller's ancestry, its /tmp and /var/tmp entries removed, the user-clean part as the service user when not all three kinds, linger off, helper + rule removed, the record's packages purged; all three: the account expired first (no login can start a process between the stop and `userdel`), `userdel -r` tried up to 3 times, the group, `/etc/*-` backups refreshed, deferred until the service user's own spared processes have ended when that user's session asked (`user-removal-pending`), then the record directory; fewer: the record kept as `cleaned` with the owner and `userCreated`, so the account left stays this install's; 20 s after the status `/run/agents-toolkit-remote` goes). Placeholders `# @lib` and `# @args` (through a setup login: `[ "${1:-}" = --job ] \|\| set -- <words>`: the job, a copy of the script, keeps its own arguments) |
| `agent.sh` | service user (key), job | the dotfiles saved once, `timeout 900 sh -c 'curl -fsSL "$url" \| "$runner"'` with `CODEX_NON_INTERACTIVE=1`, tried up to 3 times (a vendor's download was cut short once), `~/.local/bin/$command` checked, `agents-toolkit-version:` |
| `upload.sh` | service user (key) | the ssh command argument (`… agents-toolkit-upload <N> <sha256> <build> <folder>`), stdin = the archive: N bytes, hash checked (`refused: damaged`, 92), unpacked into `~/.local/lib/agents-toolkit/<build>/`, 0755 on the executables, `current` switched atomically, backends of other builds sent SIGTERM, other build folders removed |

  Jobs (long steps): `at_job <name> <token>` copies the script into the job folder (root `/run/agents-toolkit-remote/jobs/`,
  0700; the service user `~/.local/lib/agents-toolkit/jobs/`), starts it detached with `--job` (root: `systemd-run
  --collect` where systemd runs; user: `systemd-run --user`; else `setsid`) and follows `<name>.log` until
  `<name>.status` says `done <code>`. The same token again follows a running job, reports a finished one, restarts a dead
  one once; another token waits for a running job, then starts a new one. Followers never delete job files.
  `at_job_run` accepts only `<job folder>/<plain name>` whose status is `starting`. shellcheck 0.9.0 (in a debian:12
  container, on each composed script): no finding beyond the intended word splitting (SC2086, SC2046), the shared
  preamble's unused names (SC2034) and `A && B || C` guards (SC2015).

- **Core** (`Services/ServerSetup/`): `ServerSetupService` (runs off the caller's thread, one per session, stored server
  and address, `Progress`, typed outcomes; a setUp ends its session whatever the result, a clean through a session ends
  it when it failed); `Steps\` ScriptSource, StepScripts (composition), StepParameter (each value by its name's pattern:
  owner, key, job_token, command, url, runner), RootWrapper, UploadCommand, StepOutput + StepMark, SshProcessRunner;
  `Flows\` SetupRun (a step's ssh; a session lost before the exit line tried again up to 3 times after 5 s, never one ssh
  refused; every text scrubbed; cancellation kills the step's ssh), SetupTarget (setup login: askpass or key/config;
  service user before it is stored; stored server), StepLimits, ProbeFlow, SetUpFlow + SetUpPlan, UpdateFlow, CleanFlow,
  SharedSteps, SetupContext; `Probe\` ProbeFacts, ServerSupport; `Records\` InstallRecord, ExistingInstalls, InstallId
  (`<data>/install-id`); `Archives\` ServerArchives (`server/` beside the backend or `AGENTS_TOOLKIT_SERVER_PACKAGES`) +
  ServerArchive; `Keys\` PublicKeys, KeyMaker; `Sessions\` SetupSessions + SetupSession; `Failures\` StepFailures,
  SecretScrubber, SetupFailedException; `Abstractions\` IServerVerifier, IMachineStore, ISshRunner. In `Remote\`:
  `SshCommandLine.WithKey`, `PreferredAuthentications=password,keyboard-interactive` and keep-alive on the setup login,
  `RemoteService.KeyCommand` / `ServerCommand` / `IsTrusted` (the tray's and the user's known hosts, hashed names too) /
  `ForgetHostKey`, `SshProcess.RunStreamingAsync` + `SshRun`, scrubbed stderr, `HostKeyScan.ProblemKind`;
  `AskpassPrompts` refuses one-time-code prompts.
- **Domain** (`Machines/`): SetupLogin (password never printed), SetupAuth, HostKeyOffer, PublicKeyFile, MachineProbe,
  RootAccess, ServerArchitecture, ExistingInstall + ExistingInstallKind, SetupRequest, CleanData, MachineRunOutcome,
  MachineProgress, SetupStep, StepState, SetupFailure + SetupFailureReason, MachinesChange, RunIds.
- **Protocol / Backend / clients**: the `machines.*` methods and the two notifications (below) in `BackendProtocol`,
  `ProtocolJsonContext`, the enum converters, `IMachinesApi`, the C# client (`RemoteMachinesApi`, notifications in
  `RemoteBackend`); `MachinesApi` (refused as `unsupported` in server mode and in a screenshot run), `MachineStore`,
  `MachinesWatch`, `ServerVerifier`, `BackendServer`'s broadcasts, `BackendOptions` (`DataDir`, `SshUserFiles`,
  `SshKeyFolder`, `ServerArchives`, `SetupEnvironment`: what the tests point at scratch places); the Python client
  (models, api, `RemoteBackend.machines_progress` / `machines_changed`, fixtures, tests); the Swift client (models in
  `MachineSetup.swift` and `MachineRuns.swift`, WireTypes, `BackendMethod`, `MachinesAPI`, `RemoteBackend`'s
  `onMachinesProgress` / `onMachinesChanged`, 19 fixtures, `MachineSetupTests`); `docs/protocol` (README, methods,
  types, samples, relay).
- **Packaging**: `scripts/package-linux-server.sh` writes owner 0, the three executables 0755 and the rest 0644 whatever
  OS builds it (GNU tar `--mode` per entry, listed by name; bsdtar after a chmod). Checked on Windows (Git Bash): 3 ×
  0755, 232 × 0644, the folder 0755, all 0/0; that archive set servers up in the integration runs.

The API as it ended up (protocol 3, added without a version change):

| Method | Parameters → result |
|---|---|
| `machines.hostKey` | address, port → HostKeyOffer `{address, port, trusted, keyType?, fingerprint?, failure?}` |
| `machines.trustHostKey` | address, port, fingerprint → HostKeyOffer (trusted only while the server still presents that key) |
| `machines.publicKeys` | → PublicKeyFile[] `{path, type, fingerprint, comment?, identityFile?}` |
| `machines.createKey` | → PublicKeyFile (`id_ed25519_agents_toolkit[_N]`, never overwriting) |
| `machines.probe` | login: SetupLogin `{address, port, user, auth: password\|keyFile\|sshConfig, identityFile?, password?}` → MachineProbe `{session?, failure?, osId?, osVersion?, osName?, cpu?, architecture?, rootAccess?, freeMegabytes, glibc?, systemd, missingPackages[], existing?: {kind, build?, userCreated, packagesAdded[]}}` |
| `machines.setUp` | run, session, request `{name, publicKey, agents[]}` → MachineRunOutcome `{machine?, failure?, keptPackages[]}` |
| `machines.update` | run, machineId → MachineRunOutcome |
| `machines.clean` | run, machineId?, session?, data `{signIns, transcripts, projects}` → MachineRunOutcome |
| `machines.remove` | machineId → null |
| `machines.cancel` | run → bool |
| `machines.endSession` | session → null |
| notifications | `machines.progress` MachineProgress `{run, step, state: running\|done\|skipped\|unavailable\|failed, agent?, output?, failure?}`; `machines.changed` MachinesChange `{machines}` |

SetupFailure `{reason, detail, step?}`; reasons: sshMissing, hostKeyUnknown, hostKeyChanged, authenticationFailed,
passwordExpired, unreachable, sudoMissing, sudoPasswordNeeded, wrongPassword, notAllowed, requireTty, unsupportedOs,
unsupportedArchitecture, oldGlibc, lowSpace, serviceUserTaken, foreignInstall, newerInstall, brokenInstall, notInstalled,
archiveMissing, archiveDamaged, stepFailed, buildMismatch, verifyFailed, helperRefused, sessionExpired, busy, cancelled,
failed. Steps: probe, prepare, packages, serviceUser, linger, helper, upload, agent, record, verify, clean, confirm.

Changes to the inherited design (each found while building or by a run):

- The helper's `# @args` line sets its arguments only without `--job`: a job is a copy of the script and would otherwise
  start itself again and follow itself.
- `packages-before` is taken once per job token inside `at_ensure_packages`, no longer by `prepare.sh`: a later run that
  installs again would otherwise count everything the administrator installed since the first setup as the tray's.
- The deferred account removal waits only for the service user's own spared processes (the ancestry ends at root's sshd
  listener, which never ends), and expires the account before it stops its processes: the sudo-rs run caught the confirm
  step's login landing between the stop and `userdel`; the confirm step now takes a lost session for "not gone yet".
- An agent's installer is tried up to 3 times (Claude's download was cut short once: `curl: (18)`), and apt's update and
  install are retried together with growing pauses (a mirror in the middle of a sync served lists that did not fit
  together for minutes: Ubuntu 26.04, an unsatisfiable dependency until the lists were fetched again).
- A partial clean keeps the record as `cleaned` (owner, `userCreated`): without it the account left read as someone
  else's (`serviceUserTaken`) and could be neither set up again nor cleaned fully. ExistingInstallKind gained
  `incomplete` (no build recorded: a setup cut short or such a clean) and the reasons `newerInstall` and `busy`.
- The probe's machine field is `cpu` (`machine` named something else everywhere in the protocol); HostKeyOffer carries
  a typed `failure` instead of a sentence.
- A probe that reaches root opens a session even when the server cannot be set up as it is (old OS, another install's
  server part), so the client can offer a clean; setUp refuses with the same reason.
- Found by the real-system run (below): dpkg runs are waited for (`at_dpkg`). The daily unattended-upgrade held dpkg's
  lock while a clean purged; `dpkg --purge` failed at once ("dpkg frontend lock was locked by …"), the purge loop took
  tmux and its library for kept and the record went, so they stayed installed. Setup's `dpkg --configure -a` fails the
  same way (reproduced in containers: `stepFailed` in `packages`). apt's own calls already waited (`DPkg::Lock::Timeout`).
- Found by the same run: the wrapper removes its folder (with the step's script; never a password) also when a signal
  ends it. `loginctl terminate-user` of the setup login left `/tmp/tmp.*/step.sh` of the killed packages step: dash runs
  no EXIT trap on a signal. The signal traps print no exit line, so a terminated step is still retried and follows its job.
- The user part of a clean also removes `~/.local/state/claude` (the native installer's lock folder): a partial clean
  left it beside the kept sign-ins.

Decisions taken here (besides the "R3 — in progress" ones, which stand): a run is not bound to the connection that asked
(`machines.cancel` ends it); one run at a time per session, stored server and address (`busy`); setUp stores the server
under the id of a stored one of the same address and port, else one from the name, with the private key beside the
chosen `.pub` (none: the agent); a clean forgets the machine here (with a session also a stored one of the same address
and port) but keeps the tray's host key line; `remove` forgets the host key unless another stored server shares the
address and port; a setup whose check fails takes the pending entry out of the SSH configuration again; the server part's
folder is named after this tray's build; setup needs 2 GiB free under /home; `machines.update` replaces the archive and
records the build but not the helper (a setup with a setup login does: the update in place of decision 20).

What was verified, on Windows (OpenSSH for Windows 9.5p2 as the local side): every .NET suite (Domain 211, Core 924, Persistence 96, Backend 104, Protocol 23, CLI 86, WinUI
274, UI 255, TestEngine 29, Sandbox 101, the CLI's Docker tests 5); the WinUI client's build (0 warnings); the Linux
client's pytest (1136 passed, 3 skipped), ruff and pyright (strict); shellcheck as above; the packaging script in Git
Bash (modes and owners checked, and its archive is the one the integration runs set servers up with). The Unix check in
a .NET 10 SDK container (Alpine, 10.0.403) as a non-root user on a copy of the tree: Domain 207, Core 892, Persistence
94, Backend 103 (`Paths!=Windows`), Protocol 23, CLI 86.

`AgentsToolkit.Remote.IntegrationTests` through the backend's API (a desktop backend of this build on scratch folders,
served on a scratch channel, driven by the C# client; the CLI of this build as askpass helper), containers with sshd and
no systemd, compared with a snapshot taken before setup (accounts and groups, packages by name and state, linger,
processes by user, files under /etc /usr/local /var/lib /home /tmp /root with mode, owner and content hash; left out:
/var/lib/dpkg and /var/lib/apt, /var/lib/sudo, the setup logins' homes, the shadow tools' `/etc/*-` backups (checked not
to name the account), and versions of packages that were there before, which apt raised as dependencies — seen
libssl3t64 on Ubuntu 24.04 and 26.04, openssl-provider-legacy and perl-base on 26.04; a clean does not downgrade):

| Image | Scenario | Result |
|---|---|---|
| debian:12-slim, debian:13-slim, ubuntu:22.04, ubuntu:24.04, ubuntu:26.04 | password login with sudo: host key read and trusted, probe (sudoPassword, x64, missing packages), setUp (prepare … verify, linger `unavailable`), the machine stored with this build; probe again (`current`) and a second setUp in place; the server part made to look older (`0.9.0+old`), probe (`older`), `machines.update` with the key; a partial clean through the helper (transcripts and projects ticked) leaving exactly the account, its sign-ins and a `cleaned` record; probe (`incomplete`), full clean through the session; snapshot identical to the first | passed on all five against the final scripts (Debian 12 in four runs; Ubuntu 26.04's first try never got past the test image's own apt step, the mirror in the middle of a sync; Ubuntu 22.04 once failed in `packages`: archive.ubuntu.com served a damaged `.deb` through apt's tries, reported as `stepFailed` with apt's "Hash Sum mismatch", and passed when run again) |
| debian:12-slim | wrong password (`authenticationFailed`), not in sudoers (`notAllowed`), NOPASSWD (`sudoNoPassword`), root (`root`), key file + sudo password (`sudoPassword`), key file alone (`sudoPasswordNeeded`), key file + wrong sudo password (`wrongPassword`), "as in my SSH configuration" (the scratch user configuration names the key), an OS that says Debian 11 (`unsupportedOs`, with a session; setUp refuses) | passed |
| debian:12-slim without sudo | non-root login (`sudoMissing`); root: setUp adds sudo, the service user's rule works with it, full clean through the helper takes it again; snapshot identical | passed |
| debian:13-slim | the setup login's sshd session killed (`kill -9`) while apt printed: the step tried again with the same token, followed the job (`packages.status` = `done 0`), setup done; full clean through the helper; snapshot identical | passed |
| ubuntu:24.04 | setup, then the record's owner changed: probe `foreign` + `foreignInstall` + a session, `machines.update` refused `foreignInstall`, clean through the session; snapshot identical | passed |
| ubuntu:26.04 with sudo-rs | probe `sudoPassword` through sudo-rs, setUp, update, full clean through the helper (sudo-rs runs the rule); snapshot identical | passed in round 2; round 1 met the account-removal race (the confirm step's login landed while the helper removed the account), fixed |
| ubuntu:24.04 (`AGENTS_TOOLKIT_TEST_AGENTS=1`) | setUp with Claude Code, Codex and Antigravity by their vendors' installers, the three in `~/.local/bin`, full clean; snapshot identical | passed in round 2 (about 7½ min); round 1: Claude's download was cut short (`curl: (18)`), reported as `stepFailed` with the installer's text; the installer is tried up to 3 times since |
| debian:12-slim, ubuntu:22.04 / 24.04 / 26.04 | R2's relay checks, the part installed by hand from the script-built archive | passed; Debian 12 once missed its "backend gone 15 s after the last connection" check under the run's load and passed when run again (R2's path, untouched by R3) |
| debian:12-slim, ubuntu:24.04 | another package manager's run holds dpkg's lock (`BusyDpkg`: a local package whose postinst sleeps 25 s) while setup's packages step and the clean's purge run: both wait ("dpkg is busy …"), nothing kept; snapshot identical | passed; before the fix setup failed in `packages` (`stepFailed`, "dpkg frontend lock was locked by another process") |
| debian:12-slim, ubuntu:24.04 | the wrapper running a step, its process group sent SIGTERM (as `terminate-user` does): no `/tmp/tmp.*` left, no exit line | passed; before the fix the folder stayed |

The main flow above passed again on debian:12-slim and ubuntu:24.04 against the fixed scripts.

**The real-system run** (`RealServerTests`, trait `Needs=Server`, 2026-12-11): an Ubuntu 26.04 desktop machine with
logind (systemd 259, sudo-rs 0.2.13 as `sudo` and its own `visudo`, OpenSSH 10.2p1, `KillUserProcesses=no`,
`dbus-user-session` and unattended-upgrades on, a desktop session of another account running), reached from Windows
(OpenSSH for Windows 9.5p2) over a host-only virtual network; a throwaway sudo login made for the run, its password with
a space, both quotes, `$`, a backslash, `!` and Cyrillic; the backend's API as in the container runs, with the three
agents. Five runs: 1 – 3 found the dpkg lock and the Claude state folder above and three faults of the test itself (a
mode list that assumed agents; a `terminate-user` that landed after a 7 s apt run, so the run now holds dpkg's lock
meanwhile; the busy package's folder under the wrapper's umask 077); run 4 passed whole (8½ min), and the look for
leftovers after it found the wrapper's folder; run 5, with that fixed and checked in the test, passed whole (9 min).
Seen, with run 5's timings:

| What | Result |
|---|---|
| Probe | every fact as the machine says (`ubuntu` 26.04, x86_64, glibc 2.43, free space, systemd); `sudoPassword` through askpass and the wrapper with that password; missing: tmux; 7 s with the host key read and a key made |
| setUp, three agents | 78 s: prepare 4, packages 7 (tmux and libevent), service user 2, linger 2, helper 4, upload 4, Claude 24, Codex 14, Antigravity 9, record 6, verify 1 |
| Root jobs | transient system units `agents-toolkit-<job>-<pid>.service` in `system.slice`, audit session unset (outside every login session); log and status in `/run/agents-toolkit-remote/jobs/` (0700); `--collect` leaves no unit |
| The service user's jobs | `systemd-run --user` units `agents-toolkit-agent-<cli>-<pid>.service` in `user@<uid>.service/app.slice`. Before linger the new account had no manager and no `/run/user/<uid>`; `enable-linger` started both at once (`State=lingering`), before any login. `systemd-run --user` needs only `XDG_RUNTIME_DIR` (the manager's private socket): without `DBUS_SESSION_BUS_ADDRESS`, or with it pointing nowhere, it works; with neither it exits 1 ("… not defined") and the job falls back to `setsid` |
| Linger, helper, rule | `Linger=yes`; `visudo -c` (sudo-rs's) parses; `sudo -n -l` as the service user lists exactly `(root) NOPASSWD: <helper>`; the helper runs without a password, `sudo -n true` is refused |
| Modes | helper folder and helper 0755 root, rule 0440 root, record folder 0755 and record 0644 root, root job folder 0700 root, home 0750 (`HOME_MODE`), `.ssh` 0700, `authorized_keys` 0600, data folder 0700, the executables 0755, the user job folder 0700; record `installed`, the build, `userCreated` and `lingerSet` true |
| Verify | as the service user with the key: each agent's `--version` by absolute path, `bwrap --ro-bind / / true`; through relay: hello with the build check, `sessions.scan`, `installations` of each agent (Claude native, Codex standalone and the machine's own npm copy in `/usr/local/bin`, which is first on the server backend's PATH, Antigravity script) |
| Update from an older-looking build | 17 s with the key alone (probe 3, upload 8, the helper's update through the rule 3, verify 3); `current` moved, the old folder gone, the old build's running backend stopped |
| Partial clean | 7 s; the account, its home with the sign-ins and a `cleaned` record left; linger off, manager stopped, no process, packages and helper gone |
| setUp again, its sessions cut | the setup login's sessions terminated while the packages job waited for dpkg's lock: the step tried again after 5 s and followed the same job (one pid, `done 0`, its log once); the local ssh killed during Claude's install: the same (one attempt); 111 s with the 25 s lock |
| Full clean from the service user's own session | clean 3 s, confirm 4 s (the account removed once the session ended): account, group, home, linger, record, helper, rule, root jobs, `/run/user/<uid>`, the manager, every unit and process, `/tmp/codex-*-<uid>` and `/tmp/tmux-<uid>` (a tmux server and Codex's sandbox ran first) gone |
| setUp without agents, clean through the setup login | 29 s, then clean 8 s, confirm 4 s; everything gone as above |
| Against the state before | nothing of the tray, after each full clean and after the throwaway login was removed: accounts, groups, the sudo group, linger, package set, sudoers, homes, the other account's `~/.ssh` and data folder (checksums) identical. What differed is the machine's own: unattended-upgrade upgraded 26 packages during the runs (cups, libheif, jq, rsyslog, tar, patch, cloud-init, …) with `/etc/printcap`, cups' subscriptions and `/run/unattended-upgrades.*`, `/run/adduser`, `/run/ufw.lock`; apt's update hooks (ubuntu-advantage's ESM cache, update-notifier, PackageKit started, idle-exits later); fwupd, chrony, logrotate; the other account's JVM files in `/tmp` |

On a desktop, linger starts a full user manager for the service user, so the desktop's user services run for it too
(wireplumber, snap's prompting-client, ubuntu-pro's cache) and write into its home; a full clean stops them (11
processes) and removes the home.

Not verified: Debian on a real systemd/logind system; a server over a real network (only a host-only virtual network
here, containers on 127.0.0.1); macOS and Linux as the local side of a setup (R2 checked them for the relay only); arm64
(the archive is built into every package since the packaging follow-up below, but no arm64 server was set up);
`KillUserProcesses=yes`; a machine without `dbus-user-session` (simulated by unsetting the variables only);
keyboard-interactive-only servers, `requireTty`, `passwordExpired`, `hostKeyChanged` during a setup and Windows OpenSSH
10.x (unit tests and R2's measurements only); the backend quitting mid-run; CI (no job runs these tests: R10); no e2e
run; no client UI (R7 – R9).

Follow-ups done the same day (not committed):

- **The Swift layer**, on the Mac (macOS 26, Swift 6.4.2, arm64), from a copy of the tree: `swift build` debug and
  release with no error and no warning as written, `swift test` green: protocol 36 (22 before R3), presentation 36,
  the fixture round trip over all 58 fixtures. Its models, methods, notifications and the 19 new fixtures agree with
  `docs/protocol` and with Domain's `Machines\` and Protocol's names (field names, optionality, enum values; every
  sample of samples.md is a fixture, equal as JSON). Kept as the other models do: an enum value it does not know fails
  the value's decoding (a notification holding one is logged and dropped), a list a C# `init` property defaults to `[]`
  reads as `[]` when missing, a C# positional bool is required. `SetupLogin`'s description, debug description and
  mirror (so `dump`) print `(hidden)` or `none` for the password; only its JSON carries it. One comment changed
  (`MachineProgress.output`: one line a notification, as the backend sends it).
- **Packaging (decision 23)**: every package carries both archives, built by `package-linux-server.sh` from the same
  checkout in the same run: `server/` beside the backend in the Windows (`app\server\`) and Linux (`app/server/`)
  packages and the source installers' folders, `Contents/Resources/server` in the macOS bundle (`build-app.sh`, release
  builds, with the bundle's own build string through `AGENTS_TOOLKIT_BUILD`; Resources is sealed by the bundle's signature,
  `Contents/Helpers` would need one per data file). `ServerArchives` looks there when `server/` is not beside the
  backend. `publish-windows.ps1` runs the script through Git for Windows' bash (never `bash` from PATH, which may be
  WSL's) and stops with a clear error without it, so one script writes the layout, modes and owner on every OS. The
  script accepts any OS's tag and, on macOS, sets each entry's mode exactly (the runtime pack's files come out of NuGet
  executable: 213 of 236 were 0755 with the old `chmod -R u=rwX`) and keeps macOS metadata out. `deploy-linux.sh` drops
  the `server/` copy of the older install it keeps; `deploy.ps1` and `deploy-macos.sh` needed no change (every old file
  removed first; the bundle as a whole). CI: each package job checks both archives in its package by their tar listing
  (one anchored bash step), Linux's also that the package's x64 part answers hello through relay; the separate
  `release-linux-server` artifact and its release row are gone (every package carries the part). A Debug run has no
  `server/`: setup fails at once with `archiveMissing` (step `upload`, the architecture's archive named in the detail),
  covered by a Core test; docs/testing/development.md says how to point `AGENTS_TOOLKIT_SERVER_PACKAGES` at archives of
  the same build.
  Verified: on Windows, `package-windows.ps1` (both archives in `app\server\`; 236 entries each: the folder 0755, three
  executables 0755, 232 files 0644, all 0/0, listed with GNU tar and Windows' bsdtar; the archives' build string equal to
  the backend's) and `deploy.ps1`'s own copy / clear / removal code run against a scratch target (copied, an older
  version's archives replaced on update, gone on uninstall); in Docker, `package-linux.sh` in an Alpine SDK container on
  a copy of the tree, then its `install.sh` in a fresh Debian 13 container: `server/` beside the backend, then the
  installed backend (a fresh home) set that same container up as a server through sshd on 127.0.0.1 with a password
  login and sudo (every step done, the archive uploaded from `server/`, the check's build equal), a second install
  dropped the first install's `server/`, the uninstall by hand removed it; on the Mac, `package-macos.sh` from a copy
  in a temp folder (`Contents/Resources/server` with both archives, nothing in Helpers but the two executables,
  `codesign --verify --deep --strict` valid, the archives listed by bsdtar as above with no AppleDouble or extended
  attribute entries, their build string the bundle's). Core tests: Windows 928, Linux (Alpine SDK, non-root) 896, macOS
  896. Not run: CI; `install.ps1` / `deploy.ps1` against a real install and `deploy-macos.sh` / `install-macos.sh`
  (an installed tray runs on both machines); a setup from the Windows or macOS package's archives against a server.

Open for later stages:

- **R4**: route through `ServerLink`s; a server's update status (`needs update` on `machines.changed`) and connection
  states; the data kinds of a clean (which files are sign-ins and transcripts) are still R3's guess until a server signs
  in; the Python client's `models.py` passed 1,600 lines (its README says 800): split the machines types out when R7–R9
  touch it. The server backend's PATH can put a machine's own copy of a CLI before `~/.local/bin` (seen: an npm Codex in
  `/usr/local/bin`, listed as on PATH by `installations`): a server's launches and sign-ins use the service user's CLIs
  by absolute path.
- **R5**: the backend's lifetime does not count a setup run: a client that quits mid-run ends the backend 3 s later and
  the run with it (server jobs go on; the next run follows them).
- The helper is replaced only by a setup with a setup login; an update that needs a new helper must say so (no such
  change yet).
- "As in my SSH configuration" takes the address as a real host name: a `Host` alias of the user's configuration is not
  resolved for the host key read or the stored machine.
- `/run/agents-toolkit-remote/jobs` keeps finished jobs until a clean or a reboot; a clean through the helper whose ssh dies
  after the rule is gone is confirmed only by a probe with a setup login.

### R4 — done 2026-12-11

What is in place:

- **Protocol 4** (`docs/protocol/README.md`, "Machines" and "A server's data"; methods.md "Terminals on a server").
  A subscription's id is unique within its machine only, so wherever a setting or a map names a subscription it now
  uses its key: the id for this computer's, `<machineId>/<id>` for a server's (both ids are slugs, so the slash is
  unambiguous): the keys of `tiles` (config and draft), `LaunchMethodChoice.accountId`, `AccountsState.default*AccountId`,
  `DefaultChoice.id` and `SessionsSnapshot.usage`. This computer's keys are its ids, so stored rows and the wire keep
  their meaning; the version was raised because an older client would misread a server's (an installed older client
  meets the existing "other protocol" path: it retires this backend and starts its own). New: `PinnedSession.machineId`,
  `PublishedState.servers` ([ServerSettings]: a server's launch configurations, stamped, and version choices),
  `SessionsSnapshot.servers` ([ServerScan]: installed, signed in, Claude plan, error, `readAt`, `stale`),
  `Machine.connection` ([MachineConnection]: `connecting | connected | unreachable | needsUpdate`, `problem`
  ([ServerProblem], moved from Backend to Domain), `detail`, `build`, `since`, `retryAt`) on `machines.list` and
  `machines.changed` (sent also when a link's state changes), `machineId` on `installations.cachedFeed` / `feed` (a
  server's backend downloads its own lists), and `launch.setupTokenCommand`, `signInCommand`, `installCommand`,
  `switchCommand`, `uninstallCommand` → [LaunchCommand] (`spec` or `refusal`), which the local backend asks a server's
  backend and clients never call.
- **Domain**: `SubscriptionKeys` + `SubscriptionKey`, `Account.Key`; `AccountsState` defaults by key (`DefaultFor` falls
  back to this computer's main while a server's subscription is not listed), `Find(machine, id)`, `FindKey`,
  `WithServer`, `SetDefaultTo`, `WithoutDefaultsOn`, its changes touching this computer's subscriptions only;
  `AccountTileLook`/`DefaultAccount` with a machine; `LaunchMethods.WithoutMachine`; pins by machine and session
  (`PinnedSession.Key`, `Contains/Unpin(machine, id)`, `WithoutMachine`); `MachineConnection`, `MachineConnectionState`,
  `ServerProblem`, `ServerScan`, `LaunchCommand`; `SessionsSnapshot.Servers`, `InstalledOn/SignedInOn/UsageOf/MainPlanOf`.
- **Persistence**: schema 5, migration `AddMachineKeys`: `machine_id` (NOT NULL, default `local`) in the keys of
  `tile_looks`, `launch_methods`, `pinned_sessions` and in `default_accounts`, which lost its foreign key to `accounts`
  (a default may be a server's; one naming a removed subscription of this computer reads as the main one). A schema 4
  database keeps every row as this computer's (`SchemaUpgradeTests`).
- **Backend** (`Machines/`): `MachineLinks` (one `ServerConnection` per stored server from the first client's hello on;
  a setup's stored server joins at once; a removed one closes with its data; a changed endpoint or build reconnects),
  `ServerConnection` (the state machine; made again at once after a loss, then after 1, 2, 5, 10, 30, 60 s while
  unreachable, every 5 min while it needs an update, woken by `machines.update`; a link alive under 10 s counts as a
  failure; `ServerData`: what the server published, its last scan, recent sessions and history, the sessions dropped when
  the link goes), `ServerStamps`, `ServerScanPart`, `MachineRouter` (replaces `MachineGuard`: this computer's calls here,
  a stored server's to its backend with a 60 s limit and its own typed errors, a lost link or no answer
  `machineUnavailable`, an unknown id or a server not connected `machineUnavailable` before anything runs),
  `ServerTerminals` (asks the server's `launch.*Command`, wraps the answer as `ssh -F <config> -t agents-toolkit-<id> --
  "cd <home> && exec env <vars> <program> <args>"` and opens the system's terminal with it), `IServerConnector`
  (`ServerConnector`; `RemoteBackend` connects without reconnecting by itself for a link). `State/MergedState` (published
  state: this computer's, then each server's subscriptions and settings as last published in this run),
  `Sessions/ScanMerge`. The APIs: subscriptions, installations, launch-configuration and version choices, stops routed;
  tile looks, launch methods, pins and the default saved here by key (`subscriptions.setDefault` of a server's needs it
  listed); `launch.launch` of a server's sign-in through `ServerTerminals`, any other launch there `unsupported`;
  `sessions.focus` of a server's session `unsupported` (the local runner is R5's). `MachineStore.Remove` also drops the
  local choices about the server.
- **Server side**: the backend host puts `~/.local/bin` first on its PATH (so `onPath` and every process it starts see the
  tray's CLIs before a machine's own copy) and names its CLI through `current`; at its start it sets the agents' status
  lines to that CLI (Claude always, Antigravity when it is there), as a desktop's installer does, so a server's limits
  come as on a desktop. `MachineCommands` (Core) builds the commands: absolute paths, the server's PATH, the Antigravity
  CLI's freeze (`LaunchChoice.WithFreeze`: the freeze lives in `~/.config/environment.d`, which an SSH login does not
  read; the server-side `run` reads the same file through `UserEnvironments`), the home folder; Codex signs in with
  `run --sign-in --device-auth` (new switch → `codex login --device-auth`, its remote flow).
- **Clients**: the three clients key tiles, selections, looks, launch methods, usage and defaults by the subscription key,
  show a server's tiles when its agent is installed there, take a server tile's plan and configurations from the
  server's part and settings, send the machine with every action; a server's session row offers Stop only (no Go to
  window, no Open folder, a click looks for no window); Resume uses the default only on its own machine; the settings
  pages list this computer's subscriptions only. WinUI (C#), Swift (models, fixtures, `RemoteDataTests`), Python
  (models split by area, fixtures, tests). The MAUI UI library got only the compile fix (feeds); its view models still
  key by id (it has no head).

The done-when, as far as no person is needed: a server's subscriptions, their limits and its sessions come through the
local backend's answers, and its CLIs are listed, switched, installed and removed from there (through the API: the
clients have no page for a server's CLIs yet, R7 – R9), each verified in containers and, for the installs, the version
lists and a real switch, on a real machine; a sign-in runs on the server in a local terminal up to the person's part
(stand-ins completed it in the containers, a person completes it in the live check that came with the stage).

Decisions taken here (nothing settled them before):

- **Protocol 4, not an addition to 3**: the keys of tile looks, launch-method choices, defaults and usage change meaning for
  a server's subscription, and a protocol-3 client keyed tiles by id alone (two `main`s), so the version moved; this
  computer's values stay byte for byte. The key is a string (`<machineId>/<id>`) rather than a pair of fields, so the
  maps stay maps and every stored row and local value keeps its form.
- **A server's data is never waited for**: each scan and history read starts the next read of every connected server and
  takes the server's part as it stands when this computer's part is ready (`readAt`, `stale`); so a server's new session
  shows at the next scan (the card asks every 2 – 10 s). Calls naming a server wait for that server only, at most 60 s.
- **While a server is unreachable** its subscriptions, own settings and last usage stay (as last seen in this backend's
  run, not stored), its part of a scan is `stale`, its active and recent sessions are left out (nothing can act on them;
  they may have ended); the client tells by the machine's `connection`. A server never reached in this run has nothing.
- **Links start with the first client's hello**, not at the backend's start (the CLI's `launch.settings` question and a
  runner must not open ssh connections), and a setup's newly stored server connects at once.
- **Where each setting lives**: a server's subscriptions, launch configurations and their choices, version choices,
  installs and freezes in its own database (calls go there); how its tiles look, their launch methods, the default
  subscription and pins of its sessions here (by key), dropped with the machine.
- **Terminals**: the system's terminal (as for this computer's installs and setup-token), the subscription's launch
  method not yet (sign-ins never opened an IDE; R5's runner will carry the launch methods); `claude setup-token`'s window
  stays, the others close as on this computer. Sign-out has no action in the product (removing a Codex or Antigravity
  subscription with its folder is the way, routed); none was added.
- **Focus of a server's session** is refused (`unsupported`) and the clients look for no window: a pid here is another
  process. Stop is routed and works (the server's stopper ends the process tree; with R5's runner, its group).
- **The integration tests' stand-ins** are POSIX scripts (`AgentStandIns`), not the e2e sandbox's emulators, which need
  the e2e hub for their network calls (token exchanges, model calls); the scripts play the terminal side (links, codes,
  versions, the installer through a `curl` stand-in). The pty a terminal gives is given on the server by script(1):
  Windows' ssh cannot force one while its input is a pipe.

What was verified:

- **Windows** (this host, OpenSSH for Windows 9.5p2): every .NET suite (Domain 227, Core 941, Persistence 98, Backend 114,
  Protocol 26, CLI 86, WinUI 277, UI 255, TestEngine 29, Sandbox 101, the CLI's Docker tests 5); the WinUI client builds
  with 0 warnings (Debug and the test build). The Linux client's pytest (1173 passed, 3 skipped), pyright (strict, 0)
  and ruff (check and format) in a scratch environment.
- **Linux**: the unit projects in a .NET 10 SDK container (Alpine, 10.0.403) as a non-root user on a copy of the tree,
  filtered as CI does: Domain 223, Core 909, Persistence 96, Backend 113, Protocol 26, CLI 86.
- **macOS** (a Mac, Swift 6.4.2, arm64, from a copy in a temp folder, removed afterwards): `swift build` debug and release
  without warnings, `swift test` protocol 42, presentation 45.
- **Docker** (`RemoteAgentsTests`, debian:12-slim with sshd, the server part of this build set up through R3's API, then
  everything through the local backend's API; 3 min): the link up 0.5 s after the setup; the server's subscriptions
  merged after this computer's and `main` on both kept apart (tile look of `build/main` hidden, `main`'s not); a Codex
  folder subscription `team` on both machines, removed here only; the server's status line naming its CLI; its installs
  listed and stamped, Claude (stand-in native install 2.1.2) switched to 2.1.4, uninstalled and installed again (2.1.3,
  through the `curl` stand-in), each through the terminal command the backend would have opened (recorded, run here
  through ssh with script(1) giving it a terminal on the server); the Antigravity freeze set there; setup-token's terminal
  answered with a pasted code and its token added as a server subscription (protected with the server's `token.key`);
  Codex's device-code sign-in run there, then `signedIn` in the server's part; a status line's limits for the server's
  `main` in the local scan under `build/main`; a session of the server's (a live process and its session file) appearing
  stamped, stopped from here, gone; launching an agent and focusing a session on the server refused as `unsupported`, no
  terminal opened; the server's backend killed: a new one served 1.6 s later and the link was back; the server part
  moved away: `unreachable` (`notInstalled`) in 1.7 s, the subscriptions kept, the part `stale`, no sessions, calls
  refused, back connected 3.3 s after it returned; the container frozen for 8 s: a call to the server still waiting,
  every local scan under the bound; another build (the protocol assembly of `0.9.0+0000000`): `needsUpdate` with that
  build in 1.7 s, `machines.update`, connected again in 1 s; the machine removed: its subscriptions, settings, tile looks
  and scan part gone. Every local scan throughout answered in under 2 s (asserted). R2's relay tests ran again on
  debian:12-slim, ubuntu:22.04, 24.04 and 26.04 (4 passed).
- **A real system** (`RealRemoteAgentsTests`, the Ubuntu 26.04 machine of R3's run, reached from Windows over its host-only
  network; a throwaway sudo login with a random password made for the run and removed after it; 4½ min): set up with
  the three agents by their vendors' installers (110 s); the link up and the server's subscriptions merged at once; its
  status line set to its CLI through `current`; its installs through the local backend: Claude native 2.1.345, Codex
  standalone 0.177.1 **on PATH from `~/.local/bin`** (the machine's own npm Codex 0.172.0 in `/usr/local/bin` listed
  beside it, no longer first), Antigravity script 1.5.29; Claude's version list from the server's own backend; a real
  switch through the terminal command, 2.1.345 → 2.1.341 (the vendor's installer in the terminal, then the CLI's "Done"
  and its Enter); the Antigravity freeze written on the server, and the Antigravity sign-in command carrying it and the
  server's PATH. The terminals up to where a person acts, then ended (nobody signed in): `claude setup-token` showed its
  sign-in link and "Paste code here if prompted >"; Codex's sign-in (`run --sign-in --device-auth`) showed the device-code
  page's address and a one-time code; the Antigravity CLI (in the SSH session it keeps its sign-in in a file) showed its
  Google sign-in link. Then the full clean through the helper; the machine compared with the snapshot before the setup:
  10 differences, none the tray's (Ubuntu Pro's ESM apt caches refreshed by apt's hook, a desktop JVM's perf file).
  An earlier attempt stopped after the setup on a fault of the test itself (a file read without a last newline ran into
  the wrapper's exit line) and left the server part there; it was cleaned at once through the installed helper (account,
  group, home, linger, helper, rule, record, tmux and its library gone, checked), and the test now cleans in a `finally`.

Verified afterwards by a person (the live check of R4 and R5, 2026-12-11), from a Windows machine against an Ubuntu
26.04 machine, with the sandboxed Windows client of the stage's build: Codex's device sign-in on the server completed in
a local Console window, the server subscription showed its limits after a prompt, an agent launched from the server's
tile, its window closed and the session shown as detached, a click attached again, Stop ended it, and the server was
cleaned. Still not verified by it: Windows Terminal for a sandboxed client (Console was used: Windows Terminal starts
its tabs with the user's own environment), the IDE helpers, macOS and Linux as the local side with real windows,
Claude's and Antigravity's sign-ins.

What was not verified:

- Claude's and Antigravity's sign-ins completed on a server (Codex's was, by the person's live check above). So the data
  kinds of a clean (which files are sign-ins) are R3's guess for those two.
- A real terminal window other than Console: the integration runs record what the backend would open (wt here) and run
  its ssh part with script(1) on the server; ending that ssh left the three CLIs waiting on the server (the clean
  stopped them), where a real `ssh -t` closes the server's pty and its hangup ends them — not seen. macOS Terminal's and
  the Linux terminals' command lines for it have unit tests only.
- The clients: no client was started against a backend with a server (no e2e run, no screenshot); their view models
  have unit tests (WinUI card rows and pins, the Swift `RemoteDataTests`, the Python card and actions tests).
- macOS and Linux as the local side of a link or a server terminal (R2 checked the relay from them, not R4's code);
  arm64 servers; `KillUserProcesses=yes`; R3's setup scenarios were not run again (setup ran in both R4 flows).
- CI (no job runs the remote tests; R10).

Open for later stages:

- **R5**: launching on a server (`launch.launch` without `signIn` is `unsupported` now) and the local runner, which will
  bring focus (`sessions.focus` of a server's session is `unsupported` now) and the subscription's launch method for a
  server's terminals; the server-side `run` must use `TokenProtectors.ForServer` before it decrypts a token (R2's note:
  a token subscription added on a server is protected with `token.key` already); a server's session being "detached"
  while unreachable (they are dropped from the answers now); the backend's lifetime does not count a setup run (R3).
- **R6**: folders: a server's recent sessions carry the server's folders; Open folder is offered for this computer's only.
- **R7 – R9**: Settings › Machines (the connection states are on `machines.list` / `machines.changed`: `needsUpdate`
  with the server's build, `unreachable` with the problem and `retryAt`), the machine mark on tiles and session rows,
  CLI Control and the subscriptions tables for a server (the API takes a `machineId` everywhere; the pages list this
  computer only), a server's default subscription from the settings (the API supports it), the tiles page for a server's
  tiles. The MAUI UI library (no head) still keys tiles by id.
- The links reconnect after 1 – 60 s; a laptop waking from sleep waits for the next try (at most 60 s).
- `machines.changed` comes on every state change, including each failed try while a server is unreachable (at most one a
  second, then far fewer).

### R5 — done 2026-12-11

What is in place:

- **The server's side.** The tray's own tmux (`Core/Services/ServerSessions/Tmux`): socket `<data>/tmux/sessions` and
  configuration `<data>/tmux/tmux.conf` in a 0700 folder of the server part's data folder; the configuration is embedded
  in the CLI (`tmux.conf`, version on its first line, every option newer than tmux 3.2a set with `-q`; the reasons line by
  line in [measurements/s3-tmux.md](measurements/s3-tmux.md)), written when its text differs and read again by a running
  server. The CLI's **`attach <launch> [--new --cwd <folder>] <agent words>`** (run through `ssh -t`): refuses without a
  terminal (`TERM=dumb`, redirected stdio: S6), joins the launch's session (`tmux -u … attach-session -t =<id>`), or with
  `--new` creates it attached to this terminal (its first screen has the terminal's size) running the server's **`run
  --cwd <folder> … --server-launch <id>`**; the first session starts the tmux server through `systemd-run --user --scope
  --collect` when a trial scope runs (else plainly); the client gets no `TMUX`, `LANG=C.UTF-8` where the login has no
  UTF-8 locale, `xterm-256color` for a `TERM` the server has no terminfo for; a session that does not run without `--new`
  is exit 4 with a line on stderr. A session ends with its `run`; the tmux server with its last session. The server's
  `run` protects tokens with `TokenProtectors.ForServer` after `OpenSsl.IsAvailable` (a `RefusingTokenProtector`
  otherwise), puts `~/.local/bin` first on PATH, and attaches with `serverLaunch`; the server's backend names that launch
  on the session it scans (`ActiveSession.launch`, from the runner above the session's process). `launch.prepareFolder`
  (`ServerLaunchApi` over `ServerProjects`): `~/projects/<name>` of the service user, 0700, the name
  `ServerFolders.NewName` (the folder's own name as a slug, `-`, 8 random hex digits: each mapping a copy of its own,
  decision 25); mappings made before keep `ServerFolders.NameFor` (FNV-1a of the folder's full path in 8 hex digits,
  lower-cased first where the file system ignores case).
- **The local side.** `launch.launch` of a server's subscription (not a sign-in) goes to `ServerLaunches`: the server
  connected or `machineUnavailable` before anything; the local folder must be here (`folderMissing`); the agent must be in
  the server's last scan (`agentNotFound`); the folder's `FolderMapping` found or made (the server answers the copy's full
  path; stored through `AppState.UpdateConfig`); **R6's seam** `IFolderSync.WaitForFirstPassAsync` (`NoFolderSync` now:
  the copy stays empty); the server's own launch configuration of the subscription when the request names none; a
  one-time pass for the launch (also for terminals); then `LaunchService.LaunchOnServer` opens the subscription's launch
  method by its key (`<machine>/<id>`) exactly as for a local launch — a terminal of any OS, VS Code, JetBrains or
  Neovim through the helpers, unchanged (the IDE launch's id is the server launch's) — with the local runner `run
  --machine <id> --launch <id> --new --server-cwd <copy> <agent words>`; the launch watch settles it by its id.
  **`ServerSessionRun`** (`Cli/Runner/Remote`): uses the pass up (a restored terminal starts nothing), runs `ssh -F <the
  tray's config> -t -o ServerAliveInterval=5 -o ServerAliveCountMax=3 agents-toolkit-<id> -- "exec
  '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' …"` in the Windows job / Unix process group the system's
  platform prepares (`RemoteRunnerPlatform` over it), attaches to the local backend with `machine` and `launch`, and ends
  with 0 on ssh's 0 or a stop, with ssh's code after a lost connection (a line says the agent goes on there; no "Press
  Enter": the runner never waits on a dead terminal), or as a failure that keeps its window when the session was gone
  (exit 4).
- **Sessions.** A server's session is named by machine + pid (R4); the local runner ↔ server session link is the launch.
  `SessionsApi` marks a server's session with a launch that no local runner shows as `detached` (one scan after the
  terminal went: 2.2 s in the runs); **`sessions.attach`** opens the launch method's terminal or IDE with the same launch
  and no `--new` (joins; never starts a second agent), in the mapping's local folder (else home). **Focus** of a server's
  session goes to its local runner (`RunnerActions.FocusRemoteAsync`: Windows selects the tab and names the window; where
  the runner cannot, `SessionFocusOutcome.localPid` names the runner for the client's own focus, macOS and Linux);
  **Stop** goes to the server (its runner ends the agent's process group, the tmux session ends, `attach` and ssh exit 0),
  then `runner.stop` to the local runner, which ends what is left and ends as a stop (the tab closes even when Windows'
  ssh crashed on its way out; it waits up to 2 s for that stop after a failed ssh). After this computer restarts, the
  server's sessions come back in its first scan, detached; no terminal opens by itself.
- **Server terminals** (sign-in, setup-token, CLI install/switch/uninstall): opened in a launch method — a sign-in the
  subscription's (by key), the others the default — a terminal app only (an IDE or a method not here: the system's
  terminal, as local sign-ins); `AppTerminals.ForCommand`. A closed terminal ends the command on the server (sshd's
  hang-up), verified with a real pseudo terminal.
- **The local backend's lifetime**: a desktop backend stays while a setup, update or clean runs, whatever the clients
  (`ServerSetupService.IdleSince`, `BackendServer.DesktopIdle`), then ends 3 s after the later of its last client and
  its last run.
- **Clients** (all three, minimal): a server tile's New agent launches there (they already sent the machine); a click on
  a server's session attaches a detached one (`sessions.attach`, handled as a launch) or focuses it (macOS, Linux: by
  `localPid` as a local session); Stop as before; `detached` in the row model and a plain mark in the details line
  ("detached" / "отключена", key `Detached`).
- **Protocol** (4, added without a version change): `ActiveSession.launch` and `detached`, `SessionFocusOutcome.localPid`,
  `sessions.attach`, `launch.prepareFolder` (a server's backend only), the runner's `machine` and `serverLaunch`; the
  samples and the clients' fixtures; `docs/protocol` (README, methods, types, runner "A server's session", relay
  "agents-toolkit-cli attach", ide-helpers, samples).

Decisions taken here (nothing settled them before):

- **One id for a launch on a server**: it names the tmux session, the local runner's one-time pass and, in an IDE, the
  helper's launch. `--new` (with the copy's folder) is what allows creating a session; an attach never does, so a
  terminal restored or a click on a session that just ended starts no second agent. Every launch on a server writes a
  pass, terminals too.
- **The server's CLI by its path relative to the home** in the local runner's ssh command, as the relay's (ssh starts
  the command in the service user's home; no PATH lookup); the server's `run` in the session by its full path through
  `current`, the agents by theirs.
- **`attach` waits for tmux as a child** (.NET has no exec); it is the session leader of the server's pseudo terminal, so
  sshd's hang-up ends it and its tmux client together.
- **A lost connection ends the run with ssh's code** (Windows Terminal keeps the tab with ssh's message; other terminals
  close); the keep-alive of that ssh is 5 s × 3 instead of the configuration's 15 s × 3.
- **Stop goes to the server first**, then to the local runner; a stop the server refuses leaves the terminal as it is.
- **A server that cannot be reached shows no sessions** (R4's rule kept): nothing can attach to them then; they come back,
  detached, once it is reached.
- **macOS and Linux focus** a server's session through `localPid` (the runner's process here), the way they focus a local
  session; no new runner capability.
- **The copy's name** is made here (slug + FNV-1a of the path, no cryptography library), and the server only checks and
  makes it; a mapping is stored with the settings (`state.changed` follows, as R1 noted for the refs).
- **The launch watch** gives a launch on a server the IDE's time (3½ min), as any launch that carries an id.
- **Windows Terminal starts its tabs with the user's own environment**, not the launching process's: a sandboxed or
  test client's terminals there look for the real data folder. The live check therefore uses Console (conhost) as the
  server's subscriptions' method; the product, with one data folder, is not affected.

What was verified:

- **Windows** (this host, OpenSSH for Windows 9.5p2): every .NET suite (Domain 237, Core 970, Persistence 98,
  Backend 127, Protocol 26, CLI 95, WinUI 278, UI 255, TestEngine 29, Sandbox 101, the CLI's Docker tests 5); the WinUI
  client builds with 0 warnings. The Linux client's pytest (1185 passed, 3 skipped), pyright (strict, 0) and ruff (check
  and format) in a scratch environment.
- **Linux**: the unit projects in a .NET 10 SDK container (Alpine, 10.0.403) as a non-root user on a copy of the tree,
  filtered as CI does: Domain 233, Core 933, Persistence 96, Backend 126, Protocol 26, CLI 95.
- **macOS** (a Mac, arm64, Swift 6.4.2, .NET SDK 10.0.404, from copies in a temp folder, removed afterwards): `swift
  build` debug and release without warnings, `swift test` protocol 45, presentation 51 (the fixture round trip over 65
  fixtures); Core 933 (`Paths!=Windows`), CLI 95.
- **Docker** (`RemoteSessionsTests`, ubuntu:22.04 with tmux 3.2a and ubuntu:26.04 with tmux 3.6, no systemd: the
  plain start; the server set up through R3's API; everything through the local backend's API, the local runner the
  real CLI in a Windows pseudo console (ConPTY, no window) running OpenSSH for Windows with `ssh -t`; about 1 min each):
  a launch there answered `started` with its id, the copy `~/projects/site-<8 hex>` made, the stand-in agent's prompt on
  the screen and its session in the scan with its launch, attached, 0.7 – 1.2 s after the call; a line typed here read
  back from tmux's screen; the local ssh killed: the local runner ended, the session detached 2.2 s later, the agent and
  its tmux session alive; `sessions.attach` opened a terminal on the same launch and it showed the same screen (the
  typed line); focus answered with the runner's process (no window to select in a pseudo console); a second session of
  the subscription in the same folder; the server's backend killed: both sessions back with their launches in 6.5 –
  6.8 s; one agent ending by itself (`exit`): its local runner exited 0, its tmux session and scan row gone; the other
  stopped from here: `stopped`, the local runner exited 0 within 0.16 s, the agent, its tmux session and every server
  `run` gone; a launch while the server's part was moved away: `machineUnavailable`, no terminal; a `claude
  setup-token` terminal closed: nothing of it left on the server; at the end no tmux server left. R4's
  `RemoteAgentsTests` (its refusal step replaced: focus of a session no terminal shows is not handled) and R2's relay
  on four images passed again.
- **A real system** (`RealRemoteSessionsTests`, the Ubuntu 26.04 machine of R3 and R4 with logind, systemd 259, linger
  set by the setup; a throwaway sudo login made for the run and removed after it): set up with the three agents by their
  vendors' installers (46 s); each agent, not signed in, started there through the local backend's API and the local
  runner in a pseudo console: Claude Code's theme picker, Codex's and Antigravity's sign-in screens drawn in the tray's
  tmux; Codex's and Antigravity's sessions in the scan with their launch (Claude writes no session file before a sign-in,
  so it was attached by its launch); the local ssh killed; every login session of the service user ended
  (`loginctl terminate-session`, the relay's included): the tmux session lived on, the tmux server in
  `user@<uid>.service/app.slice/run-….scope` (`systemd-run --user --scope`), the link back and the session in the scan
  detached; attached again (`sessions.attach`, else by its launch): the same first screen; stopped (from here for Codex
  and Antigravity; through tmux for Claude): the local runner ended with 0, the tmux session gone. The full clean
  afterwards: 3 differences against the snapshot, none the tray's (a desktop JVM's file, a udev worker).
- **Windows Terminal on a Windows 11 machine as the local side** (the runner only: this checkout's CLI, self-contained,
  with an isolated home and the tray's SSH files copied there; no backend on that machine; the server set up by a
  sandboxed backend on this host with a throwaway key, Codex only): a real Windows Terminal window (an interactive
  scheduled task) ran `run --machine … --launch … --new` and showed Codex's sign-in screen from the server's tmux, the
  tab titled with the server's host name; an arrow key moved its selection; closing the window left no ssh or CLI on the
  Windows machine and the session running there; a new window without `--new` attached and showed the same screen (the
  moved selection); Stop from the sandboxed backend ended the session and the Windows Terminal window closed by itself
  (ssh exited 0). The server was cleaned and the Windows machine's files and task removed.

Verified afterwards by a person (the live check of R4 and R5, 2026-12-11), from a Windows machine against an Ubuntu
26.04 machine, with the sandboxed Windows client of the stage's build: Codex's device sign-in on the server completed in
a local Console window, the server subscription showed its limits after a prompt, an agent launched from the server's
tile, its window closed and the session shown as detached, a click attached again, Stop ended it, and the server was
cleaned. Still not verified by it: Windows Terminal for a sandboxed client (Console was used: Windows Terminal starts
its tabs with the user's own environment), the IDE helpers, macOS and Linux as the local side with real windows,
Claude's and Antigravity's sign-ins.

What was not verified:

- macOS Terminal, iTerm2 and the other macOS and Linux terminal apps as the local side of a server's session, and the
  IDE helpers (VS Code, JetBrains, Neovim) with a server's launch (their command is unchanged: the tray's CLI with `run`);
  macOS and Linux as the local side at all (unit tests only: the Unix runner platform over ssh, `localPid`).
- The clients against a backend with a server in an e2e run: the person's live check above started the Windows client
  (Console windows); the macOS and Linux clients were not started against a server.
- A signed-in agent's streaming and scrolling in the tray's tmux on a server (S3 ran one Codex prompt outside the tray's
  flow), `KillUserProcesses=yes`, Debian with logind, arm64, OpenSSH for Windows 10.x, a slow or lossy network (only the
  keep-alive's arithmetic: 5 s × 3).
- CI (no job runs the remote tests; R10).

Open for later stages:

- **R6**: `IFolderSync` gets Mutagen's first pass (the launch waits there; the button shows it); the copy is empty until
  then, so an agent on a server sees an empty folder; mappings are made by the first launch (`ServerLaunches.MappingAsync`)
  and never removed but with their machine; `launch.prepareFolder` makes the folder only (no `git init`).
- **R7 – R9**: the detached mark as a visual mark, the machine mark on session rows, a busy state while an attach opens;
  the Settings › Machines pages; the clients' session menus for a server's session (Attach as an item).
- Windows' ssh sometimes crashes at its exit: a session that ended by itself then leaves Windows Terminal's tab open with
  the crash code (a stop does not: the local runner ends as a stop). A `--status` check of the session after such an
  exit would tell an ended session from a lost connection.
- `KillUserProcesses=yes`, Debian with logind, arm64 and macOS Terminal as the local terminal: not measured.

### R6 — done 2026-12-11

What is in place:

- **Mutagen in the product** (`Core/Services/FolderSync/Mutagen`). Version 0.18.1 pinned with the SHA-256 of each of the
  six archives (Windows, macOS, Linux; x64 and arm64), downloaded from Mutagen's GitHub release on the first mapping
  (resumable with HTTP ranges, given up after a minute without bytes, progress in the folder's state), or taken from the
  folder `AGENTS_TOOLKIT_MUTAGEN_ARCHIVES` names (tests, machines without GitHub). Only the CLI and its agents bundle are
  unpacked, into `<data>/mutagen/<version>` (a `.new` folder moved into place, then a marker). The daemon runs as the
  backend's child (`daemon run`, a kill-on-close job on Windows) with its own `MUTAGEN_DATA_DIRECTORY`
  (`<data>/mutagen/data`), `MUTAGEN_DISABLE_AUTOSTART=1`, `MUTAGEN_SSH_PATH` = the shim; a daemon left by a killed
  backend is stopped at the next start; the daemon stops with the last mapping and with the backend. The deploy scripts
  (install and uninstall) end a daemon of the tray's own that a killed backend left. Sessions: `--mode two-way-safe
  --ignore-vcs --no-global-configuration`, the ignores in a configuration file, the name `at-` + 16 hex digits of the
  machine and folder, labels with the machine and the copy. A mapping owns the session of its name **and** its copy's
  label (decision 25): every other session of the tray's daemon is ended by id, at each list and before a mapping makes
  its own; ending a mapping ends its sessions by id and starts the daemon for that when this backend has not run one
  (Mutagen installed). Until a session's first cycle ends, the local side's file count of its first scan is the
  baseline: under half of it (5 files at least gone) or none pauses the session and shows a `halted` problem
  (`FirstPassGuard`).
- **The ssh shim**: on macOS and Linux two sh scripts in `<data>/mutagen/ssh` (`exec ssh -F <the tray's config> -o
  BatchMode=yes "$@"`, scp the same); on Windows the CLI itself under the names `ssh.exe` and `scp.exe` in its
  `mutagen-ssh` folder (application hosts the CLI's build makes; the WinUI client copies them next to itself): the
  remote command's exit code is carried in a marker on stderr, scp is `ssh … cat >` with a size check. Git's exchange
  uses the same shim (`GIT_SSH`).
- **The history exchange** (`Core/Services/FolderSync/{Git,History,Copies}`, `Backend/Folders/HistoryExchange`). Each
  side keeps its own `.git` (Mutagen ignores `.git` always, also as a file). Three states per ref (the value at the last
  exchange stored in the mapping, here, there): one side moved → the other follows (objects pushed into the copy's
  `refs/agents-tray/in/<n>` or fetched into `refs/agents-tray/<machine>/…` here, then `update-ref` guarded by the old
  value, `reset --mixed` when the checked-out branch moved); both moved → diverged, nothing moves, reported. Hooks never
  run (`core.hooksPath` = an empty folder here, `/dev/null` there), an open rebase, merge, cherry-pick or revert waits.
  Runs after a flush every 30 s, at the end of an agent's turn (a server session busy, then idle in the scans), after
  the first pass, and on `folders.exchange`. The server's side (server backend only, over the link): `prepareCopy` (`git
  init`, the identity and line endings of the local repository, `receive.shallowUpdate`), `copyRefs`, `moveCopyRefs`
  (refs and values checked), `setAsideInCopy`, `removeCopy`; 100755 files get their executable bit there.
- **Ignores**: git's rules translated to Mutagen's patterns (the user's excludes file, `info/exclude`, every
  `.gitignore`), then exceptions for the tracked files a rule matches, then the mapping's own patterns; a folder without
  git gets `FolderIgnores.Default`. A change of the rules recreates the session (Mutagen cannot change ignores in
  place).
- **Line endings** (decision 19): the review reports a CRLF working tree (`git ls-files --eol`); `crlf` keeps it and the
  copy gets `core.autocrlf=true`; `lf` switches the local repository (`core.autocrlf=false`, `core.eol=lf`, `rm -r
  --cached`, `reset --hard`), refused with uncommitted changes.
- **The API** (`IFoldersApi`, protocol 4 without a version change): `folders.list`, `map` (without answers: the review —
  git's rules, the paths git ignores now, CRLF facts — and nothing stored; with answers: the mapping, its first pass
  started), `unmap` (the session ended; the copy kept or deleted), `setIgnores`, `resolve` (a file conflict: the losing
  side's file moved aside on its own machine under `<data>/folders/aside/<copy>/<time>/`, then a flush; a diverged ref:
  the losing value kept under `refs/agents-tray/kept/<time>/`, then the ref moved), `exchange`; notification
  `folders.changed`. `FolderState`: activity (preparing / first pass / in step / syncing / paused / problem / stopped),
  preparation step and progress, conflicts, problems (download, daemon, session, connection, scan, transition, halted,
  git missing, history, diverged, history waits), last exchange.
- **Launching**: `ServerLaunches` uses `IFolderSync.ReadyAsync`: a folder without a mapping answers `folderNotMapped`
  with its review; a mapped one waits for the first pass and first exchange (up to 30 min; a problem that blocks fails
  the launch). The clients (all three, the same small change): `folderNotMapped` → `folders.map` with the review's own
  defaults (git's rules, CRLF kept) → the launch again once; a refusal fails the launch with its detail; the launching
  tile looks busy meanwhile; a folder mark on the session row (preparing, first pass, paused, problem, conflicts,
  stopped). No folder screens yet.
- **Cleaning**: removing or cleaning a machine drops its mappings, so their sessions end and the local hidden refs go;
  the daemon stops with the last mapping.

Decisions taken here (nothing settled them before):

- **The ignore list** deviates from decision 18 as S4/S5 measured (git's rules, not the paths git ignores now) and adds
  the tracked files' exceptions (django on the real machine: a tracked `tests/.coveragerc` matched by
  `tests/.coverage*`).
- **A launch never maps by itself**: the review goes back to the client first, so what stays local is seen before the
  first pass; the clients answer with the defaults until a folder screen exists (R7 – R9).
- **The server's diverged branch is kept here** at `refs/agents-tray/<machine>/heads/<b>`, so a person can look at both
  before resolving; nothing merges by itself.
- **Mutagen's daemon belongs to the backend** (a child, never `~/.mutagen`); one daemon per data folder, so sandboxes
  and tests never meet the user's.
- **The Windows shim is the CLI**: Windows' ssh can lose the remote exit code at its exit, which Mutagen reads to decide
  on installing its agent.

What was verified:

- **S4 and S5 first** ([measurements/s4-s5-folders.md](measurements/s4-s5-folders.md)): Windows, Linux (a container) and
  macOS (a Mac) as the local side, a Debian 12 container as the server; what they changed is in "What contradicts the
  plan" there and in the Measured rows above.
- **Windows** (this host): every .NET suite (Domain 251, Core 1024, Persistence 98, Backend 132, Protocol 29, CLI 99,
  WinUI 282, UI 255, TestEngine 29, Sandbox 101, the CLI's Docker tests 5); the WinUI client builds with 0 warnings and
  carries the `mutagen-ssh` hosts. The Linux client's pytest (1237 passed, 3 skipped), pyright (strict, 0) and ruff
  (check and format). The shim by hand: exit codes 0, 127 and 3 through it, stderr passed, a copy by `cat`.
- **Linux**: the unit projects in a .NET 10 SDK container (Alpine, with git) as a non-root user on a copy of the tree,
  filtered as CI does: Domain 247, Core 987, Persistence 96, Backend 131, Protocol 29, CLI 99.
- **macOS** (a Mac, arm64, from copies in a temp folder, removed afterwards): `swift build` debug and release without
  warnings, `swift test` protocol 55, presentation 65; Core 987 (`Paths!=Windows`, git's tests with the Mac's git), CLI
  99; S4 with Mutagen's darwin build and the product's sh shim (numbers in the measurements).
- **Docker** (`FolderSyncTests`, debian:12-slim and ubuntu:26.04 set up through the product, the real Mutagen from the
  pinned archive, the local backend in-process with its own data folder): a made-up repository (300 files, a
  `.gitignore`, build output, `.env`, a 100755 script, tracked files under an ignored folder and matched by a rule)
  reviewed and mapped through the API; first pass and first exchange 6.2 – 6.5 s (agent install included); a new file
  here → there 180 ms, there → here 7.7 – 8.0 s (Mutagen's 10 s poll on the Linux side for a new folder); ignored output
  stayed on its side, a `.gitignore` change recreated the session; the executable bit; commits and branches each way
  with clean statuses on both sides; both sides committing → diverged, resolved both ways (the losing value kept); file
  conflicts of three shapes (the server's agent stopped with SIGSTOP) resolved both ways; the server frozen → paused, in
  step 1.9 – 2.1 s after the thaw; a launch on the mapped folder waited for its pass, an agent stand-in's turn wrote a
  file that arrived here 3.2 s after its line was typed (the turn's end flushes and exchanges); the backend restarted
  with its mappings; CRLF kept (status clean, LF stored) and switched to LF; unmap keeping and deleting the copy; the
  machine removed (Debian) or cleaned (Ubuntu) with its sessions ended and the daemon stopped. The rest of the remote
  suite with R6 in place (R2's relay, R3's setup flows and recovery, R4's agents, R5's sessions, which now map their
  folder before a launch): 25 passed (the real-machine ones skip without a server).
- **A real machine** (`RealFolderSyncTests`, an Ubuntu 26.04 VM on the LAN, a throwaway sudo login made and removed by
  the run, set up with the three agents): a shallow clone of django (7,138 files, a CRLF tree from Git for Windows'
  `autocrlf=true`, 4,550 files) reviewed (18 rules: git's 17 and the tracked `tests/.coveragerc`'s exception) and
  mapped; first pass and first exchange 33.5 s (7,109 files there, the agent installed); one new file here → there 217
  ms, there → here 2.8 s; 300 files here → there 0.3 s, there → here 0.7 s; a commit here reached there in 1.6 s, one
  there here in 2.0 s (flush and exchange), both statuses clean; port 22 dropped on the server for 45 s: paused 21.8 s
  after the cut, in step 71 s after it (24 s after the drop ended: Mutagen's and the connection's retries), the file
  made meanwhile carried; unmap with the copy deleted; full clean through the helper, the machine compared with its
  snapshot: nothing of the tray's left. The first run of it found the tracked-file gap (` D tests/.coveragerc` on the
  server), fixed above. Afterwards: no `agents-toolkit` account, no install record, no throwaway login, no nft table or
  timer of the run.

What was not verified:

- The clients with folders in a running UI (no e2e run, no screenshot): their folder models, marks and the
  launch-maps-first flow have unit tests (WinUI `FolderMarksTests`, the Python folder and launch tests, the Swift
  `FolderTests`, `FolderMarkTests`, `ServerLaunchTests`). The live check below is for the Windows client.
- macOS and Linux as the local side through the backend itself (the backend's Unix code ran in unit tests on both; S4
  drove Mutagen with the product's shim script on both, outside the backend).
- Mutagen downloaded by the product from GitHub in a full flow: every flow above took the archive from a folder
  (`AGENTS_TOOLKIT_MUTAGEN_ARCHIVES`). The installer alone ran against GitHub on this host: the first attempt stalled at 86
  of 97 MiB and ended as a download problem after a minute without bytes; the next resumed with a range request and
  finished in 1.4 s, the hash checked, the staging folder left empty.
- A laptop's sleep; an IDE open on a watched tree; a slow or lossy network (only the LAN VM and loopback containers);
  arm64 servers and clients; Windows on arm64.
- Many tracked files under ignored folders (one pattern each), and very large trees through the product (S4's 30,000
  files and 1 GB went through Mutagen alone, not the backend).
- Submodules, LFS and worktrees through the product (S5's prototype only).
- CI (no job runs the remote tests; R10).

Open for later stages:

- **R7 – R9**: folder screens in the clients (the review with its rules and paths, ignore editing, conflicts and
  diverged refs with their resolve buttons, the first pass's progress, unmap with or without the copy); today the
  clients map with the defaults and show a mark only. Settings › Machines: mappings of a machine.
- **R10**: CI for the Docker folder tests (they need the Mutagen archive or GitHub); a documented way for a computer
  that cannot reach GitHub (the override folder with an archive the user fetched themselves: decision 16 keeps Mutagen
  out of the tray's packages); arm64.
- One run of the Core unit tests in ten failed a single test right after a build on a busy machine (not caught again in
  nine runs): look for a timing assumption in this stage's tests (the download's stall limit, the workers' waits).
- A watcher on `.git` would shorten the 30 s exchange round; Mutagen's 10 s poll on the Linux side delays the first file
  of a new folder there → here (a flush at the turn's end covers agents).
- Many tracked files under ignored folders make many patterns (one per file): not measured at scale.

### R7 — done 2026-12-12

The Windows client's screens; their decisions, data, element ids and texts are in [ui.md](ui.md) (U1–U21), the test plan
is `docs/testing/windows/12-remote-agents.md` (REM-01 … REM-25). What is in place:

- **Settings › Machines** (`Components/Machines/`): a top-level page after Agents. The machines table ("This computer
  (host)" first; a server's address `user@host[:port]`, its state coloured, + − ✎), the selected server's connection
  with the problem, what to do and when it tries again, address, key, server part; **Update** inline (its steps under
  the details; the accent while the server part needs it), **Clean…**, links to the server's subscriptions and CLIs;
  **Rename** inline (checked 1–40, one line) and **Remove** with a question that says it changes nothing on the server.
  The server's **folders**: a table (local folder, the copy, the state: paused, problem, conflicts — a diverged branch
  counts as one — or the activity with progress), + (pick a folder, the review, map) and − (keep or delete the copy),
  and the selected folder's details: state and facts, Sync now, Open folder, the conflicts and diverged refs with Keep
  this computer's / Keep the server's, the problems worded, the own patterns (checked, saved), git's rules.
- **The machine select** on Subscriptions and Installations (shown once a server is stored): every call on those pages
  names the machine; a server's version choices are drafted like this computer's and written by OK / Apply; a server
  that is not connected shows its last data with a note.
- **Add machine** (window `add-machine`): Server → Host key → Access → Check → Install. The password lives only in the
  view's box (read at the probe, cleared after it and on close; never in a view model, the log shows `(hidden)`); a
  refused login goes back to Server with the reason; the host key with its fingerprint (trusted keys say so); the key
  for the agents' account (`~/.ssh/*.pub` or a new pair) and the agents; decision 22's note; the probe's findings;
  decision 20's box with Update in place / Set up again / Clean first (the clean in place, then the setup on the same
  session); the run's steps with their output (collapsible), Cancel, the failure with its reason and Retry; the result
  above the steps.
- **Clean** (window `clean-machine`): what goes, the three boxes ticked (unticking says what stays), the danger button
  naming the server, the steps, the result with the packages kept.
- **The folder review** (window `folder-review`) before a folder's first copy, from a launch and from the folders' +:
  git's rules, the paths git ignores now, the own patterns, the CRLF question with Switch to LF preselected (CRLF and LF
  disabled while there are uncommitted changes); it replaced R6's silent defaults.
- **The card**: a server's tile has the server mark, its machine in the plan line and the tooltip, is drawn faint while
  the machine is not connected, with New agent disabled and the reason under the launch line; a launch on a server shows
  its folder's first copy on the tile and the launch line; a server's session row has the server mark, the machine first
  in its details, then the folder's mark (`files: conflicts`), the detached mark with Attach (a ring until a terminal
  shows it), Focus once attached, Open folder (the local folder), Resolve (Settings › Machines on that folder); Recent
  and the history name a server's session by its server and local folder and resume it through the mapping.
- **Texts**: about 280 keys in English and Russian (every `SetupFailureReason`, connection problem, folder problem,
  conflict kind, refusal, step); `Texts.Machines.cs`, `Texts.Folders.cs`; sizes in decimal units.
- **Protocol**: `machines.rename` (protocol 4, no version change) in the backend, the docs and the three clients'
  protocol layers (`Machine.CheckedName` is the one check). Nothing else changed in the protocol.
- **Screenshots** (`--screenshots`, made-up data: "build box" at 203.0.113.10, "lab" at 198.51.100.7): `remote-*.png` in
  `docs/screenshots`; the README's settings screenshots retaken (the tree has Machines).
- **The ssh shim in the client's build** (found by the coordinator: a test build had `mutagen-ssh\ssh.exe` without
  `scp.exe`): the client copies both by name from the CLI's output; the client's target, the CLI's build and publish
  (`CheckSshShimOutput`, `CheckSshShimPublish`) and `publish-windows.ps1` fail when either is missing; a CLI test checks
  its output.

Found and fixed during the walk on the VMs: a button whose text was set while it showed stayed blank (`ShrinkRow` placed
only what it had measured; the button now measures again and the row arranges what it has); the run's step marks were
inverted; Resume of a server's session sent the server's path as a local folder; the folder mark was cut off at the end
of a session's details; the setup's result was below the fold; the Installations label said "this computer" for a
server; the Add window went behind the settings on success; a greyed button stayed greyed for a capture right after it
was enabled.

Verified:

- Unit tests: Domain 258, Core 1025, Persistence 98, Backend 132, Protocol 29, Cli 100, WinUI 355, UI 255, TestEngine
  29, Sandbox 101, CLI integration (Docker) 5; the Linux client (pytest 1237, ruff, pyright strict) and the Swift
  package (build without warnings, tests 55 + 65) for `machines.rename`; the .NET units also in a Linux SDK container
  (Alpine, filtered as CI does): Domain 254, Core 988, Persistence 96, Backend 131, Protocol 29, Cli 100.
- The WinUI client builds without warnings (Debug, test build); `publish-windows.ps1` (NativeAOT): no warning, trimming
  ones included, `agents-toolkit.exe` 19.8 MB native, `mutagen-ssh\ssh.exe` and `scp.exe` in the output (the package zips
  that output whole).
- The walk on a Windows 11 VM (this branch's test build in a sandbox of its own: home, data folder, keys) against an
  Ubuntu 26.04 VM with a throwaway sudo login, Console window as the method, English light and Russian dark, 100 % and
  150 %: REM-01, 03, 04, 05, 06 (a wrong password: back to Server, the box empty), 07 (twice, Claude and Codex, then
  Claude), 14, 15 (a CRLF repository: the review, the progress on the tile and the launch line, the agent there), 16
  (detached, Attach, Focus, Stop), 17 (Open folder; Resume after its fix), 20 (sshd stopped and the tray's connections
  cut: connecting, unreachable with the reason and the next try, the tiles faint, New agent disabled; back by itself),
  22, Update of the same build (its four steps inline; REM-21's offer for an older build not), 23 (a clean keeping the
  copies, then Add found the part, Clean first in place, set up again on the same session), 24, 25 passed; REM-13 (the
  server's Claude switched 2.1.346 → 2.1.332; Freeze not tried), REM-18 (a file conflict made while sshd was stopped,
  kept the server's; no diverged branch), REM-19 (patterns kept, Sync now; no unmap) and REM-10 (Clean first on this
  tray's own part; no other install's part at hand) in part; REM-02's refusals and REM-08 (Cancel, Retry) by unit tests
  only. After the walk the server's snapshot (accounts, groups, packages, linger, sudoers.d, `/usr/local/lib`, the
  install record, homes, units, sshd) equals the one before; nothing of the run is left on the Windows VM (its sandbox
  folder, tasks, theme, scale and Run history back as they were).

Not verified: REM-09 / REM-21 (an older server part: needs another build's server part), REM-11's "never kept" beyond
the log and the view (no memory inspection), REM-12's sign-in (a person signs in), a real agent's reply on the server
(the walk's Claude had no sign-in; its onboarding was marked done in the server account to get a transcript), the macOS
and Linux clients' screens (R8, R9), e2e specs (R10).

Open for later stages:

- **R8, R9**: port the view models and helpers with their tests (`ui.md`, For the macOS and Linux clients); the folder
  mark right after the server's name (U19), Recent's server rows and Resume through the mapping (U20) and the run's
  result above its steps (U21) apply to them too; their R6 marks still put the folder mark last.
- **R10**: e2e specs for these screens (the automation ids are in `docs/testing/harness/ui-ids.md`; the windows are
  `add-machine`, `clean-machine`, `folder-review`), with a server stand-in.
- An older server part to update (REM-09, REM-21) needs another build's archive; a person's sign-in on a server (REM-12)
  and an agent's real replies there.

### R8 — done 2026-12-12

The macOS client's screens (`frontend/macos`, Swift: AppKit + SwiftUI), a port of R7's: the same screens, element ids
and texts ([ui.md](ui.md); its part "The macOS client (R8)" lists the files and where macOS differs), the test plan
`docs/testing/macos/12-remote-agents.md` (REM-01 … REM-25). What is in place:

- Settings › Machines with the folders, the machine select on Subscriptions and Installations (a server's version
  choices drafted, written by OK / Apply), Add machine, Clean, the folder review, a server's tiles and sessions on the
  card, as R7 has them (U1 – U21), with U19 (the folder mark after the server's name, "detached" last, also after a
  subscription's name), U20 (Recent and Resume through the mapping) and U21 (a run's result above its steps).
- Models and helpers in `AgentsToolkitPresentation` (no AppKit) with the WinUI client's tests ported; views, the three
  windows (`add-machine`, `clean-machine`, `folder-review`) and the shell's calls in `AgentsToolkitApp`. The password is an
  `NSSecureTextField` the window's holder owns: the model gets a read and a clear function only, the test engine reports
  `isEmpty`.
- Texts: the 268 remote keys of `Strings.resx` / `Strings.ru.resx` under the same names (`RemoteTexts(+Russian).swift`),
  worded by `Texts+Machines.swift` and `Texts+FolderScreens.swift`; sizes in decimal units, a comma in Russian. A run's
  result and failure are worded when shown, so a language change rewords them.
- No protocol change: `BackendAPI` already took the machine everywhere; `RemoteBackend` keeps the backend's build from
  its welcome (Update's "this tray's build"). The test engine's `windows` gives each window's number; its picker answer
  takes a file too.
- Screenshots: `--screenshots` renders the macOS screens too (made-up data: `DemoMachines.swift`).
- S3's macOS Terminal part: [measurements/s3-tmux.md](measurements/s3-tmux.md), part G.

Found and fixed during the walk: the password was gone before the probe read it (the SwiftUI view owned the secure
field, and the Server step's view went when the flow moved on); the Access step's key select pushed the window wider;
the review's line-endings box was below the fold; the rename field was too narrow; the results stayed in English after
a switch to Russian. From the coordinator's review: Back from Access after a trust asked about the host key again; the
ids `add-machine-step:<step>`, `add-machine-password-label`, `machine-name-error`, `versions-installs-field`.

Verified, on a Mac (macOS 26.6.2, Apple silicon):

- `swift build` debug and release from clean: no warnings; `swift test`: protocol 55, presentation 145 (65 before).
- The walk: this branch's e2e test bundle in the harness's sandbox (its own home and data folder) against the fake
  server (203.0.113.10) with its tmux, ssh and Mutagen stand-ins, driven through the test engine, English and Russian:
  REM-01 – 07, 08 (Cancel at Packages, Retry back to Server for the password), 09 and 10 (this build's part found: Set
  up again; Clean first in place, then the setup on the same session), 11 (the password in no log, database or file of
  the sandbox but the fake server's own), 13 (the server's CLIs, Freeze written on the server), 14, 15 (CRLF: switched
  to LF), 16 (detached through the stand-in, Attach with its ring, Stop), 18 (a file conflict and a diverged branch,
  Resolve, Keep), 19 (patterns refused and saved, a folder added from the page, unmapped keeping the copy), 20 (the
  connection cut: unreachable with the reason, the tile faint, New agent disabled with the reason, the pages' note;
  back), 21 (another build: needs update, Update inline), 22, 23 (a clean keeping the copies), 24, 25. The rendered
  screenshots looked at in dark, light and Russian.

Not verified: Focus and Open folder clicked (they would drive the person's Terminal and Finder; their targets checked in
the model), REM-17's Recent row of a server session (the stand-in writes no transcript; unit tests), REM-12's sign-in
(a person), a real Linux server (the fake one gives the protocol's answers, not real sshd, sudo, apt, tmux and Mutagen
timing, nor an agent's screen over `ssh -t` in Terminal), keys and the pointer in Terminal through tmux (the Mac's
screen was locked).

### R9 — done 2026-12-12

The Linux client's screens (`frontend/linux`, Python on GTK 4 + libadwaita): R7's screens ported with their view
models, helpers and tests, the same element ids and texts; the Linux notes in [ui.md](ui.md) (The Linux client, with
`docs/screenshots/linux-remote-*.png`); the test plan `docs/testing/linux/12-remote-agents.md` (REM-01 … REM-25).
What is in place:

- **Presentation** (no gi): `presentation/machines/` (Settings › Machines, Add machine as a flow in mixins, a run's
  steps, Clean, the helpers MachineStates, RunSteps, ProbeFindings, ExistingInstallChoices; MachinesActions),
  `presentation/folders/` (the review, a mapping's details, FolderStates, IgnoreLines; FoldersActions), the card's
  servers (`card/view_model_machines.py`, `recent_places.py`: the server mark, the tile faint and New agent waiting with
  the reason while its machine is not connected, the first copy on the tile and the launch line, detached with Attach
  and a busy row, Open folder of the mapping, Resolve, Recent and Resume through the mapping), the settings' machine
  select (`settings/vm_machines.py`: subscription keys on the Subscriptions, Tiles and Method pages, a server's version
  choices drafted apart and written by OK / Apply), the shell's calls (`shell/agent_actions_machines.py`,
  `_folders.py`: the review before a server folder's first copy, Unmap's question, rename, remove); `domain/machines.py`
  and `domain/folders.py` (R7's rules: a diverged branch counts with the conflicts); texts: 268 keys in English and
  Russian (`text_machines.py`, `text_folders.py`; sizes in decimal units).
- **Views** (GTK): `ui/settings/pages_machines.py` (+ `machine_select.py` on Subscriptions and Installations),
  `ui/machines/` (Add machine, Clean, a run's steps, their CSS), `ui/folders/` (the review, a mapping's details), the
  card's tiles and session rows, `ui/controller_machines.py` (the machines, the runs' progress, the windows
  `add-machine`, `clean-machine`, `folder-review`; a scan as soon as a server connects); the key file picker in
  `LinuxShell`; `Dialogs.choose` with a message; Update in accent while the server part needs it.
- **Test engine**: a password box reports `isEmpty`, never its text, its `type` as WinUI's `PasswordBox`, and a fill of
  it is journaled `(hidden)`; every card button reports its `kind` (`Accent`, `Standard`, …); `fill` takes a
  multi-line box (a `Gtk.TextView`, read as its `text`), and its `submit` reaches a `Gtk.Entry`'s `activate` (the
  entry itself takes no `gtk_widget_activate`); a capture of a window's page is cut from the window's drawing, a
  control's is drawn whole over the page's colour, and a capture waits a few frames for a widget not drawn yet.
- **Harness**: the Linux client's profile lists the Machines page (`e2e/services/clients/linux/linux-client.ts`).
- **Corrections from the coordinator** (the Windows specs' findings): the ids `add-machine-step:<Step>` (with
  `isCurrent`, `isDone`), `add-machine-password-label`, `machine-name-error`, `versions-installs-field`,
  `menu-item:choose-folder`; the host key trusted before Access opens (Back shows it trusted); "detached" last also
  after a subscription's name.

Found and fixed during the walks and the specs on the Ubuntu VM: captures without the window's top padding or cut by a
scroll; the fingerprint, git's rules and a run's output shown selected when the focus passed through them; the Machines
table's name cut to "…"; the review and Clean scrolled to the focused control; in Russian, Sync now cut to "Син…"
beside a long copy path and New agent to "Новый …" beside the reason a server is not connected (both keep their text,
`CardButton.keep_whole`); an empty select showed GTK's own "(None)" in the system's language; a tap within the
double-click time after a double click started a rename again (`DoubleTap` now takes it as that click's last press);
a just-connected server's agents waited for the timer's next scan.

Verified:

- Linux client: pytest 1399 passed, 3 skipped on Windows (1237 at 7b16b3f), 1411 passed on the Ubuntu VM with GTK and a
  display (the engine's GTK tests with them); ruff check and ruff format clean; pyright strict 0 errors.
- The main branch's remote screen specs (`e2e/specs/12-remote-agents`, R10 at ff81a1c) with this client on the Ubuntu
  VM, the tree being the main branch with this branch's `frontend/linux` (the merge as it will be): 23 of 24 passed; the
  one left, REM-12's sign-in through `ssh -t`, chose an agent before the server's first scan answer, fixed in that spec
  on the main branch (bca5163) together with `state.changed` on a server's scan news.
- The whole e2e suite once with this client on the same tree: 74 passed, 3 skipped, 2 failed: SET-10 (the profile
  above, then passed with SET-14) and that REM-12 test; inside it the earlier suite's 46 + 3 skipped and the harness's
  6 remote checks (`@harness`) all passed.
- The fake-server walk (a Playwright spec outside the repository), English and Russian, light and dark, 27 captures
  each, every one looked at: REM-01 – 07, 11, 12's way in, 14 – 16, 18 – 24; the repository's images come from it.
- The real-server walk on the same VM through `localhost` (a throwaway sudo login made and removed by root; the client
  in the harness's sandbox with Ptyxis as terminal; the merged tree's server part 0.10.0 and the pinned Mutagen archive
  through `AGENTS_TOOLKIT_SERVER_PACKAGES` / `AGENTS_TOOLKIT_MUTAGEN_ARCHIVES`), one pass from end to end (14 min): REM-10
  (a part an earlier pass left, another install's now: Clean first in place, then a new Add), Add machine with all
  nine steps → connected; REM-13 (Claude switched 2.1.346 → 2.1.332 through `ssh -t`); REM-12's way in
  (`claude setup-token` running on the server, closed where a person signs in); REM-15 (review, first copy, the agent
  in tmux; Claude's folder-trust answered through tmux, `hasCompletedOnboarding` set in the service account); REM-16
  (terminal closed → detached, Attach, Stop from the row's hover actions); REM-18 (an edit reached the server copy; a
  file conflict made with the server's Mutagen agent paused, kept this computer's; a diverged branch, kept the
  server's); REM-20 with IPv4 and IPv6 dropped on the loopback (unreachable with the reason, the server's tile at
  0.45, New agent disabled with the reason as its tooltip, this computer's tiles at 1; back to connected by itself);
  REM-23 (Clean with Copies unticked: the record `cleaned`, the copy kept; Add again: "Set up again", the copy still
  there); REM-24 (Remove: the machine gone here, the account and record kept there); Add again as this tray's own part;
  REM-21 (an older-looking part as `RealRun.UpdateAsync` makes it: Update's four steps, `current` on 0.10.0, the old
  build's folder gone, the record's build 0.10.0); the full Clean (the account, record, helper, linger and tmux package
  gone). In an earlier pass, REM-08's Retry (the password asked again) after the backend race below.
- After it the server's snapshot (accounts, groups, packages, sudoers.d, `/usr/local/lib`, linger, the record, homes,
  units, sshd, iptables, ip6tables) equals the one before except `packagekit.service` now loaded (apt's purge starts
  it); the checksums of `user`'s `~/.local/share/AgentsToolkit`, `~/.claude`, `~/.gemini` and `~/.claude.json` are
  unchanged; `~/.codex` changed under that user's own Codex app-server daemon (`HOME=/home/user`, started with the
  desktop session, not by the harness's sandbox); nothing of this branch is left on the VM.

Not verified: REM-17 (Open folder, Resume through the mapping) and REM-19 (Unmap) on a real server; REM-09 and REM-25's
existing-part choices beyond those above; Codex and Antigravity on a server; GNOME scale 150 %; a person's sign-in on
a server; CI.

Known problems and notes for the merge:

- `ui/controller_machines.py` `_fallback_rescans` (two more scans 1 s and 3 s after a server connects) is for a backend
  without `state.changed` on a server's scan news (this branch's); with the main branch's backend (bca5163) it can go in
  one edit (the function, its call, `FALLBACK_RESCAN_DELAYS`). The scan at the connection stays: it starts the
  backend's read of the server.
- A setup started within 20 s of a clean lost its jobs folder ("Install record": `cp: cannot create regular file
  '/run/agents-toolkit-remote/jobs/update.sh'`; Retry sets it up): fixed on the main branch; walks wait 30 s after a clean.
- Retry shows "Enter the password again to retry." twice, under the box and as the step's error, as WinUI does (R7).
- A capture right after a click can catch GTK's 200 ms check-box animation (an unticked box still filled).
- The real walk's helper scripts (the root steps, the checkpoints) stay outside the repository; their shape: the
  harness's sandbox with a terminal app set that keeps the caller's environment, a throwaway sudo login, checkpoints at
  which root pauses the service user's Mutagen agent, commits in its copy, drops SSH on the loopback for both
  families, answers an agent's question through the service user's tmux, makes the part look older.

### R10, first part — done 2026-12-12

The first part of R10: what the end-to-end harness needs to test remote agents without a real server, the remote
integration tests in CI, and two leftovers. The second part (the clients' specs, test plans, README, CHANGELOG, wiki,
the full runs) follows the clients' screens (R7 – R9).

What is in place:

- **A server in the sandbox** (docs/testing/harness/remote.md, with a table per program of what is real and what is
  played): a fake server is a folder of the test's sandbox (`<sandbox>/s/<n>/`: its scenario `server.json`, which the
  stand-ins read on every call, `state.json`, `calls.jsonl`, the service user's home `h/`, its own sandbox file, its
  tmux sessions). New roles of the sandbox emulator: **ssh** (mapped from the system's path the tray takes: OpenSSH's
  command line and `-F` configuration, the fake server by address and port, reach, host keys with accept-new and strict
  checking, key and askpass password logins with OpenSSH's refusals, an expired password, a cut session), **ssh-keygen**,
  **tmux** (sessions in host processes started out of the caller's job or process group, screens, typed input, detach,
  kill) and **mutagen** (installed where the tray's installer leaves the pinned build; its daemon the backend's child;
  sessions created, listed in Mutagen 0.18's JSON, flushed, paused, terminated; a two-way-safe copy on this disk with
  the ignore patterns, conflicts of each shape). On the server: the setup wrapper's protocol (password line, script by
  size and hash, elevation for root, sudo with and without a password, no sudo, not in sudoers; classic sudo's and
  sudo-rs's texts), every setup script told apart and played from the scenario (facts, an existing record of this or
  another install, refusals, jobs that a cut session leaves running and a retry follows, a failing or slow step), the
  upload (size, hash, layout, `current`), the root helper's update and clean, git's pack programs on the copy, a
  server terminal's command, the server CLI's `attach` (played: the real one needs a pseudo terminal).
- **The relay, one seam** (`IServerBackend`): on macOS and Linux the **real server-mode backend of this build** runs on
  the fake home (the upload links the test build as `~/.local/lib/agents-toolkit/<build>`); on Windows it is **played**
  with the protocol's own models and JSON (hello, scan with the tmux sessions and the scenario's usage, history, stop,
  a copy's folder, the copies' methods with real git; the rest `unsupported`). The server-mode backend cannot serve on
  Windows: the paths it reports are Windows paths, which the tray refuses where a server's path is due
  (`FolderMapping.IsServerFolder`, `RemoteCommand.Of`), and `ServerLayout.PathWithBin` splits PATH on `:`.
- **Scenario controls** (`server.json`, `e2e/services/remote/server-scenario.ts`): `connection` up / unreachable /
  refused / cut, `logins` (password, access, sudo-rs, expired, keys), `os`, `missingPackages`, `existing`,
  `serviceUserTaken`, `steps.<step>` (`failExit`, `failRefused`, `failError`, `cutTimes`, `delayMs`), `build` (another
  build's hello), `backend`, `holdSync` (both sides edited into a conflict), `agents`, `usage` (played).
- **Harness**: `test.use({ remote: true })` (the stand-ins mapped, Mutagen installed, the server part's archives,
  git on PATH on Windows); fixtures `server` (a `FakeServer`: scenario, state, calls, sessions, screen, type, detach,
  clients, server paths) and `backend` (the sandbox's backend alone as a JSON-RPC client, `BackendClient`); API helpers
  (`addMachine`, `waitForConnection`, `mapFolder`, `waitForFolder`, `waitForServerSession`, `runServerCli`). The Linux
  image has git.
- **Smoke checks** (`e2e/specs/harness/remote-server.spec.ts`, `@harness`, no screen): a machine added (host key,
  key, probe, setUp, connected); a launch on the server (folderNotMapped, the folder mapped, started, the agent in
  tmux, the session in the scan), the server subscription's usage, detached when its terminal goes, attached again,
  stopped; a folder mapped, in step both ways, a conflict made and resolved; a repository's commits exchanged both ways
  (git over the ssh stand-in); a cut connection unreachable and back; a server of another build `needsUpdate`.
- **CI**: `.github/workflows/remote.yml` (AGENTS.md has its line).
- **Leftovers**: the Core test that failed once in ten runs was R2's `SshProcessTests.A_child_that_exits_when_its_input_closes_is_not_killed`
  (a 1 s kill timeout around starting `cmd.exe /c more`): reproduced under load and made deterministic (30 s limit,
  exit code checked; the kill test watches the child through its own handle); R6's tests have no real-time race. The
  backend logs a settings-database migration (`migrated schema 3 -> 5 in 42 ms`) or creation (`AppDatabase.Migrate(ILogger)`).

What was verified:

- **Windows** (this host): every .NET suite (Sandbox 150, of them 49 new: ssh's logins, refusals and host keys driven by
  Core's own command lines and readers, every setup script told apart, a whole setup with the upload and the helper,
  cut and failed steps, the played backend over Protocol's connection, tmux sessions hosted by the emulator, the sync
  cycle's conflicts read by Core's MutagenJson and SessionStates; Domain 251, Core 1024, Persistence 102, Backend 132,
  Protocol 29, CLI 99, TestEngine 29); the WinUI test build; the six smoke checks with the played backend (1.3 min).
- **Linux** (a container of the harness's image with git added, 4 CPUs, 8 GB; the real server-mode backend): the whole
  e2e suite 51 passed, 3 skipped (the baseline's 46 and 3, and the five smoke checks of that moment), then the six
  smoke checks again after the last fixes; Sandbox 150, Core 987 and Persistence 100 (`Paths!=Windows`).
- **macOS** (a Mac, arm64, from a copy in a temp folder, removed afterwards; no app started): Sandbox 150; the six smoke
  checks with the real server-mode backend of this build (1.4 min). The first run there found the stand-in splitting a
  quoted `UserKnownHostsFile` path with a space (`Application Support`): fixed and covered by a unit test.
- **CI**: `remote.yml` parsed and checked by actionlint with shellcheck; its matrix step and the prepare job's steps (the
  server part, Mutagen's pinned download and hash) run in an Ubuntu 24.04 container. Not run: any test class in that
  container (Docker Desktop stopped during the run) and the workflow on GitHub.
- **The leftovers**: Core's flaky test reproduced under load (1 in 21 loaded runs, 10 of 30 runs of its class at the
  busiest), then after the fix 30 sequential full runs and 4 loaded ones without a failure (the loaded series was
  stopped early on request: no artificial load on this host); the migration log line by four Persistence tests.

After the two fixes (`Match all`, `SshProcess.Exited`): Core on Windows 1029 (OpenSSH for Windows 9.5p2), in an Ubuntu
24.04 SDK container as a non-root user 992 (OpenSSH 9.6p1), on the Mac 992 (OpenSSH 10.3p1), the `ssh -G` tests passing
on all three; Sandbox 151; the six smoke checks on Windows again. On the Mac, Core's
`GitRepositoryTests.A_repository_s_refs_with_head_on_its_branch_and_a_fresh_one_has_no_head_yet` failed with macOS's
default temp folder (`/var/folders/…`, a link into `/private/var/…`): `GitRepository.IsTopLevel` compared git's real
path with the folder as given, so a repository reached through a link (macOS's `/tmp`, a linked projects folder, a
junction) would have been synchronized as plain files without its history. Fixed: `Core/IO/RealPath` (every link and
junction on the way resolved; `Same` compares two paths by their real paths, case ignored where the file system ignores
it); `IsTopLevel` compares real paths on both sides; a mapping is found by the real path of the folder asked for, so
another spelling makes no second mapping and copy (`FolderSync.Worker`); Mutagen gets the folder's real path as its
root; the launch watch compares a launch's and a runner's folders by real paths. The folder the user gave stays the
mapping's path. Git's ignore rules and the exchange run git in the folder and read relative paths: unchanged. Tests: a
linked folder, a link to a link, a relative link, the system's temp folder (`RealPathTests`); a repository through a
link is its top, a linked subfolder is not. Core: Windows 1034 (junctions), Linux 997 (symbolic links, an Ubuntu 24.04
container, non-root), the Mac 997 with its default temp folder; Backend 132.

Not verified: the clients' screens against a fake server (no spec yet: the second part); the played backend's
methods beyond those the smoke checks call; arm64; the CI workflow on GitHub; the Linux image's new git layer in CI's
e2e workflow (it runs on hosted runners, which have git).

Found on the way:

- The tray's SSH configuration put `Include ~/.ssh/config` after its last `Host` entry, where OpenSSH reads it as part
  of that entry only: with a stored server, the user's own configuration reached only that last server, and an "as in
  my SSH configuration" setup login of another address did not read it. Fixed: `Match all` before the `Include`
  (`SshConfigText.Of`); `SshConfigOpenSshTests` runs the system's `ssh -G` on a written file (a user's `Host *` option
  reaches every tray host and the setup login's address, the tray's HostName, Port, User, IdentityFile,
  StrictHostKeyChecking and UserKnownHostsFile stay first, a missing user file is silent).
- `SshProcess.DisposeAsync` could leave `Exited` incomplete when a kill was reported after the process was disposed.
  Fixed: `Exited` is completed by dispose with the code read then (or -1). The late report did not reproduce here, so
  the test (`Exited_has_ended_when_dispose_returns_even_if_the_kill_is_reported_late`) guards the contract.
- A `Host` alias of the user's configuration typed as the address of "as in my SSH configuration": the setup login
  itself now gets the user's entry for it (above), but the host-key read uses `-F none` on purpose and the host key is
  checked and stored under the typed name, while ssh checks it under the entry's `HostName`; and the stored server's
  `HostName` would be the alias, which ssh does not resolve again. Supporting aliases means resolving the address with
  `ssh -G` against the user's file before the host-key read (`HostName`, `Port`, `HostKeyAlias`) and deciding what is
  stored: not a few lines, left open.

What the second part needs to know:

- The specs of the clients' screens use `test.use({ remote: true })`, the `server` fixture and the `app` fixture
  together; `addMachine` stands in for the Add machine form where a spec is about something else.
- On Windows the server's backend is played: no server subscriptions to add or remove, no launch configurations,
  installs, sign-ins or CLI installs of a server (`unsupported`), usage from the scenario; a played session runs the
  agent's stand-in directly (subscription and configuration not applied). A spec of those screens runs on macOS and
  Linux, or the played backend learns the methods it needs.
- A session's screen is plain text (no pseudo terminal): assert words, not layout.
- Not played: Mutagen's agent install, scp, apt and systemd, keyboard-interactive-only servers, arm64 servers.

Open for later:

- CI runs RelayTests, SetupFlowTests, SetupLoginTests, SetupRecoveryTests and RemoteAgentsTests on Linux runners;
  RemoteSessionsTests and FolderSyncTests drive the local runner in a Windows pseudo console and return at once
  elsewhere: a Unix twin of `PseudoConsole` (openpty) behind the same interface for `SessionDriver` / `LocalTerminal`
  would let them run there (two rows of remote.yml's `pick` table).
- A user's `Host` alias as a setup login's address (above).

### R10, second part (Windows) — done 2026-12-12

The end-to-end specs of the remote screens (docs/remote-agents/ui.md) against the sandbox's fake server, written and
green for the Windows client and shaped so the macOS and Linux clients run the same specs once their screens expose the
same ids (docs/testing/harness/remote.md, "The screens' specs" and "What a client must expose").

What is in place:

- **Specs** `e2e/specs/12-remote-agents/` (one file per part of the plan, each test tagged with its cases): Add machine's
  steps, every typed refusal, Cancel and Retry, an older part updated in place, another install's part cleaned first;
  Settings › Machines (this computer only, unreachable and back with the card's faint tiles, an update offered for
  another build, rename, remove); Clean keeping the copies, set up again over the half-way part, Clean fully back to the
  server's first state; the card (a server's tiles, New agent through the review with the first copy on the tile, the
  session row, detached / Attach / Stop, Open folder, Recent and Resume through the mapping and without it); folders
  (edits both ways, six conflicts of the three shapes each kept each way, a diverged branch, the card's mark and
  Resolve, patterns, Sync now, unmap keeping and deleting the copy); the Machine select on Subscriptions and
  Installations; Russian on the main path. Each asserts the screen and what reached the server (the fake server's
  calls and state: the steps and who ran them, the data kinds a clean was sent, the password in no file).
- **Page objects** `pages/machines/` (Add machine, the Clean form and window, a run's steps), `pages/settings/machines-page.ts`
  + `folder-details.ts`, `pages/folders/folder-review-window.ts`, the card's server parts, the Machine selects; the
  `api` fixture (the app's backend as a second client); services `server-launch.ts`, `git-repo.ts`, `ssh-keys.ts`;
  `helpers/secrets.ts`.
- **The played server backend** learnt what Recent needs (the scenario's `history`, as `sessions.history` and a detailed
  scan's recent sessions) and an older tray's part left in the state (`server.installedBuild`: its hello names that
  build on both seams, an update replaces it); the stand-ins record a clean's data kinds and a server terminal's
  command. A server's sign-in command, installs and freeze stay with the real server-mode backend: their tests skip on
  Windows with the reason and run on macOS and Linux.
- **Test hooks** in the Windows client (ids only, no behaviour change): `add-machine-step:<step>`,
  `add-machine-password-label`, `machine-name-error`, `versions-installs-field`, `menu-item:choose-folder`; the engine
  reports a password box's `isEmpty`, never its text.

Found and fixed:

- Add machine: Back from Access showed a key just trusted as untrusted, with "Trust and continue" (REM-03).
- A clean through the setup session (Clean first) left the session's probe as it was, so the setup that follows on the
  same session refused another install's part that the clean had removed (REM-10; Core: `CleanFlow.ProbeAfter`,
  `SetupSessions.Update`).
- A detached server session's details put the subscription's name after "detached" (U19: detached last).
- Own patterns typed on several lines were read as one: WinUI's TextBox keeps a line break as "\r" (the review and a
  mapping's details; `IgnoreLines`).
- The Windows client's settings tree in the harness lacked Machines (SET-10).
- Reported by the Linux client's walk on a real Ubuntu 26.04: the root helper's clean job removed the whole
  `/run/agents-toolkit-remote` 20 s after its status, so a setup started meanwhile (Clean first, Close, Add machine again)
  lost its jobs' folder under it ("Install record": `cp: cannot create regular file
  '/run/agents-toolkit-remote/jobs/update.sh'`). Now the clean's late tidy (`at_job_tidy`, lib.sh) removes only its own
  files (unless another run of its name took them), those of jobs that ended before it started and the folders when
  empty, under a lock (`flock` on `/run/lock/agents-toolkit-remote.lock`) that a root job's start takes too; a job's files
  are written into a folder made again (`at_job_files`), so Retry of a step works after any removal; a full clean's
  deferred removal of the service user leaves the account to a setup that has claimed the server meanwhile (its record
  is there again). The service user's jobs folder has no late removal. Tests: `JobFilesTests` (Core: lib.sh's
  functions run by the system's sh on scratch folders, macOS and Linux) and the Docker test
  `SetupRecoveryTests.A_setup_right_after_a_clean_keeps_its_jobs_through_the_clean_s_late_tidy` (debian:12-slim; setup
  servers' containers now run with 2 CPUs and 2 GiB).
- The integration test project did not compile (`SetupServer`'s container limits dereferenced a nullable `HostConfig`).
- Reported by the Linux client's run of these specs (its screens are on another branch): REM-12's sign-in test chose
  Codex about 300 ms after the server connected, before any scan had brought the server's agents ("has no option
  'Codex'"). The spec now waits for the agent select's options, as REM-12's other test does; REM-13's freeze test has no
  such race (Installations lists every agent on every client).
- Behind it, in the backend: a server's scan answers raised no notification, so a client learnt the server's agents
  only at its own next scan (the Windows client: 2 s later with the card open, 10 s with it closed; the Linux client had
  added rescans 1 s and 3 s after a connection). Now an answer that brings news raises `state.changed`: the first on a
  link, other agents installed or signed in, another Claude plan, a read error come or gone (`ServerData.IsNews`,
  `ServerConnection`). Sessions and usage alone do not: a notice for them would start a client's scan, and so the
  server's next read, without end. The Windows and Linux clients scan again on `state.changed` (the Linux client's
  timers can go); the macOS client applies its last scan and waits for its timer. Tests: two in `MachineLinksTests`;
  docs/protocol/README.md says when `state.changed` comes.

Verified:

- **Windows e2e**, on a Windows 11 VM (the test build, one worker): the whole suite three times in a row, 77 passed and 2
  skipped each time (49 existing specs, the 6 smoke checks, 22 of the 24 new tests; the 2 skipped are REM-12's sign-in
  and REM-13's installs, which need the real server-mode backend), 15.7 – 16.1 min a run; after the backend's
  notification fix, the smoke checks and the remote specs once more: 28 passed, 2 skipped (6.8 min; REM-07 9.8 s
  instead of 15.0, REM-12 13.1 s instead of 16.9). The agents' folders on that VM were as before the runs.
- **.NET on Windows**: Domain 258, Core 1042 (`JobFilesTests` return at once there), Persistence 102, Backend 134 (with
  the fix), Protocol 29, CLI 100, Sandbox 156, WinUI 360; `AgentsToolkit.Backend.slnx` with Core.Tests and
  Remote.IntegrationTests builds with 0 warnings and 0 errors; the e2e project's typecheck is clean.
- **.NET on Linux** (a container of the harness's Ubuntu 26.04 image, 4 CPUs, 8 GB, a non-root user, `/bin/sh` is dash;
  CI's `Paths!=Windows` for Domain, Core, Persistence and Backend): Domain 254, Core 1005 (the four `JobFilesTests`
  ran and passed), Persistence 100, Backend 131 (before the notification fix), Protocol 29, CLI 100, Sandbox 156.
- **shellcheck** 0.11.0 of the scripts as the tray composes them (each step with lib.sh, the helper with lib.sh in
  place of `# @lib`), compared with the scripts before this work: no warning or error added (the same two SC2154
  warnings, `rc` in upload.sh and wrapper.sh, on both sides); the new functions only get SC2329 notes (called through
  `at_job_locked`, as lib.sh's other shared functions are).
- **Docker** (from Windows, Ryuk off): `SetupRecoveryTests.A_setup_right_after_a_clean_keeps_its_jobs_through_the_clean_s_late_tidy`
  on debian:12-slim (3 min 52 s) and `SetupFlowTests`' whole setup, update and clean on ubuntu:24.04 (5 min 8 s) and
  debian:12-slim (7 min 31 s): all pass. With Ryuk off the setup servers' containers and images stay after the run.
- **Linux e2e** (the same container, Xvfb and a D-Bus session, the real server-mode backend): the 6 smoke checks pass;
  the 24 new tests fail, each at a screen, id or model value this tree's Linux client lacks (19 at
  `settings-nav:Machines`, the others at `tile-machine`, `menu-item:choose-folder`, `session-detached`, a tile's
  `model.Opacity`, a row's `Row.CanOpenFolder`); none for another reason.

Not run: macOS (the Sandbox suite and the smoke checks after the stand-ins' changes), the remote workflow on GitHub.

Left for macOS and Linux and for R10's final part: their clients' screens expose the ids listed in remote.md and run
`specs/12-remote-agents/` (with the real server-mode backend there, the sign-in, installs and freeze tests too); the
macOS run of the Sandbox suite and the smoke checks; the test plans of the other OSes (R8, R9) get the same "Automated"
table; README, CHANGELOG, wiki; the full runs on the three OSes and CI (the e2e workflow runs by hand).

### R10, last part (Windows and Linux) — done 2026-12-12

Everything of R10's last part but its macOS side (the macOS client, the macOS harness files, `docs/testing/macos`,
Terminal.app), which has an entry of its own.

What changed:

- **Linux client after the merge**: the fallback rescans 1 s and 3 s after a server connects are gone; the card scans
  when a server connects and on `state.changed`. A scan asked for while one runs now runs once more right after it
  (`presentation/card/card_scans.py`, the timer's scan still dropped while one runs): the backend's `state.changed` for
  a server's first answer can arrive while the scan that started the server's read is on its way, and was lost before.
  Tests: a just-connected server's agents shown from `state.changed` alone over a fake backend (fails with the old
  guard), the queueing, the timer, a failing scan, the connection rule.
- **A server's agents and their sign-in** (found by REM-12 on Linux and macOS, the rule decided by the coordinator): a
  server's accounts carry every agent's main subscription, signed in or not, so the main tile made a server's Codex
  count as signed in and "+" on Settings › Subscriptions opened the folder form instead of the sign-in. For a server
  the server's scan decides now; this computer keeps its rule (its scan, or the main tile). New agent on a server's main
  Codex or Antigravity tile that the server's scan does not list as signed in launches with the sign-in flag (Codex's
  device sign-in through `ssh -t`; its browser sign-in cannot reach a server). Windows (`SubscriptionRules`,
  `CardRows.SignsInFirst`, `AccountRow.SignInFirst`) and Linux (`vm_subscriptions._is_signed_in`,
  `card_rows.signs_in_first`, `AccountRow.sign_in_first`), with tests; the macOS client is its side's. REM-12's spec
  asserted a `codex login` command that only a played backend could give: the real server-mode backend's sign-in
  command is the server CLI's `run --agent codex --sign-in --device-auth` (as this computer's, SUB-28), which the spec
  now checks. Found on the way, not changed (the coordinator's decision keeps it): on this computer too the main tile
  makes Codex and Antigravity count as signed in, so "+" on Settings › Subscriptions offers "Add Codex subscription"
  while Codex is not signed in (seen in a Linux sandbox with Codex signed out); the card's "+" (SUB-28) is not affected.
- **Styled underlines** (S3 part H): `tmux.conf` version 2 claims `usstyle` for nobody; measured in Windows Terminal and
  Ptyxis it changes four capabilities only and tmux 3.6 then draws no curly, double, dotted or dashed underline and no
  underline colour, and all three agents' programs carry such underlines. The runner passes `attach
  --styled-underlines` from Windows Terminal and VTE terminals (`StyledUnderlines`), and `attach` starts its tmux client
  with `-T usstyle`; both terminals then draw every style right. Version 2 itself unchanged (a comment only). The
  sandbox's played attach records the flag. Tests: the detection, both command lines, the CLI reading the flag.
- **Fake server**: `dataFolder()` (a macOS real backend keeps macOS's data folder; REM-18's set-aside files).
- **A `Host` alias as the address**: decided not to implement (Limits and risks: the alias's own options would need a
  schema change or `ssh -G` at every configuration write, a typed refusal a protocol change); documented in the README,
  the wiki and Limits and risks. An unresolvable alias fails at the host key as `unreachable` with ssh's words.
- **CI**: Windows' smoke install checks `mutagen-ssh\ssh.exe` and `scp.exe`; e2e.yml's Linux job runs on ubuntu-26.04
  with the harness image's packages (it installed GTK alone on 24.04, where the Python client's PyGObject 3.50 is not
  available); two shellcheck notes fixed. actionlint 1.7.12 (with shellcheck) in one container: clean but for the
  runner labels it does not know and an unused anchor.
- **Docs**: README (Agents on a server, with the Terminal.app notes), CHANGELOG (the next release's section, its version
  and date left for the release), the wiki's pages (written outside the repository for the owner to publish), the
  Linux plan's "Automated" table, the harness docs, AGENTS.md, ui.md, S3 part H, this plan's last section.

Verified:

- **Linux e2e** on the Ubuntu 26.04 VM (GNOME, the test build, one worker, the tree after every change of this part):
  the whole suite 76 passed, 3 skipped, 10.1 min (the earlier suite, the 6 remote smoke checks and all 24 remote specs,
  REM-12's sign-in and REM-13's installs with the real server-mode backend). Before the fixes: 75 passed, 1 failed (REM-12's
  sign-in, the rule above), then 76 passed with REM-12 failing on the command's shape only. The Linux client's pytest
  there with GTK and a display: 1419 passed. The VM user's tray and agents' folders: checksums equal before and after
  but for `~/.codex`'s own logs, written by that user's Codex app-server daemon (started with the desktop session
  before this work).
- **Windows e2e** on the Windows 11 VM (the test build, one worker, the same final tree): the whole suite 77 passed, 2
  skipped (REM-12's sign-in and REM-13's installs: the played backend), 15.7 min. One full run, as agreed: R10's second
  part showed three in a row on this VM.
- **Unit suites on this host** (Windows): Core 1049, CLI 101, Sandbox 156, WinUI 364; the Linux client's pytest 1407
  passed and 3 skipped, ruff check and format clean, pyright strict 0 errors; the e2e project's typecheck clean.
- **Docker** (from Windows, Ryuk off, the servers' containers at 2 CPUs and 2 GiB, one class at a time, the classes
  whose code or covered code changed since they last ran): FolderSyncTests on debian:12-slim passed (6 min),
  RemoteAgentsTests passed (3 min), RemoteSessionsTests on ubuntu:26.04 passed once in four runs: in the other three
  its step "the agent ends by itself: the runner ends with 0" got OpenSSH for Windows 9.5p2's crash code at ssh.exe's
  exit (`0xC0000005`, `0xC0000374` twice), with and without `--styled-underlines` (with `WT_SESSION` in the test's
  environment the runner passed the flag, the real `attach` gave tmux `-T usstyle`, and every step before the agent's own
  end passed). The crash is R5's open item (Windows' ssh crashing at its exit; a session that ends by itself can leave
  Windows Terminal's tab open with the code): this host showed it far more often than R5's runs did; not fixed here.
  The tests' containers and images removed afterwards; no other container touched.
- **tmux** (S3 part H): Windows Terminal 1.25 and Ptyxis 50.1 over `ssh -t` into tmux 3.6 with version 2, then with
  `-T usstyle`; the scratch tmux, sshd, keys and windows removed from both VMs afterwards.

Not done: the `linux-remote-*.png` screenshots still show the harness's paths (ui.md says why and what neutral ones
need); open items of the stages beyond the Docker classes above (the coordinator narrowed this part: no
`KillUserProcesses=yes` run, no new spec for REM-09 / REM-21, whose UI the existing specs `add-machine-existing` and
`machines-page` already run against the fake server's "another build" on Windows and Linux); the crash above.
For the macOS side: "+" on a server's Codex and New agent's sign-in first (the rule above), `dataFolder()`, REM-12's
command check, and Terminal.app with `attach` unchanged (macOS Terminal names itself, so it never gets
`--styled-underlines`: a session there looks as with version 2 alone).

### R10, last part — macOS

The macOS client runs `specs/12-remote-agents/` with the real server-mode backend behind the fake server, the sign-in,
installs and freeze tests included; `docs/testing/macos/12-remote-agents.md` has the "Automated" table.

Fixed in the macOS client:

- It scans again on `state.changed` (`ScanTimer`, Presentation: due at once on a state change, also one that comes while
  a scan runs), so a just-connected server's agents and subscriptions show without waiting for the timer.
- A server's agent is signed in only when the server's scan says so (a server's accounts always carry each agent's
  main one): "+" on Subscriptions starts the sign-in there, the table says "Not signed in", New agent on a server's main
  Codex or Antigravity tile launches with the sign-in flag (`CardTiles.needsSignIn`, as Windows' `SignsInFirst`); this
  computer's rule is unchanged.
- What the specs read and the client lacked (docs/testing/harness/remote.md, "What a client must expose"): the step
  header's `model.IsCurrent` / `IsDone` and texts with the numbers, a run step's `Key`, `Note` (`State` absent while it
  waits), machine rows' `Id` and `Level`, folder rows' `Level`, `machine-update`'s `kind`, conflict rows' model, the
  refusal's and the existing part's titles in their texts, the password box's type and its `isEmpty` after the Server
  step, the review's line-endings texts, radios' and check boxes' texts, a tile's `Opacity` and tooltip,
  `Row.CanOpenFolder` / `Row.FolderToOpen`, Recent's `Row.LocalFolder`, `session:` and `recent:` ids by session id
  alone; the harness's settings tree for macOS with Machines (SET-10).
- The engine kept a control's click from its first registration: Resume of a Recent row whose folder had been unmapped
  resumed it as it was (a review window instead of the "not kept in step" alert). A control's actions are now updated
  on every view update.

In the shared files, as agreed: `server.dataFolder()` (REM-18's set-aside copies are under macOS's data folder when
the server-mode backend runs on a Mac) and REM-12's sign-in assertion (the server's CLI with `run --agent codex
--sign-in --device-auth`).

S3's part G3 (Terminal.app with `tmux.conf` version 2): a pane's curly underline is plain text now, not a yellow
background; nothing else changed; "Use Option as Meta key" off makes Option type characters; ⌘R (mouse reporting off),
a drag and ⌘C copy an agent's text.

Verified on a Mac (macOS 26.6, Apple silicon):

- `swift build` debug and release from clean without warnings; `swift test`: protocol 55, presentation 153.
- The e2e suite with this client's test build (one worker, the real server-mode backend behind the fake server): first
  run 40 passed before it was stopped at the remote specs (SET-10 and every remote test then failing at a value or id
  listed above); after the fixes, the whole suite once: 76 passed, 3 skipped (SET-42, VER-38, VER-21: OS-specific, as
  before), 12.9 min — the 49 existing specs, the 6 smoke checks and all 24 remote tests, REM-12's sign-in and REM-13's
  installs and freeze included.
- .NET on the Mac: Sandbox 156, Core 1005 (`Paths!=Windows`, as CI runs it on macOS), CLI 100; the e2e typecheck is
  clean.

### For R2, from S7

The self-contained linux-x64 build of `master` was run in containers of Debian 12 and 13 and Ubuntu 22.04, 24.04 and
26.04, as a plain user with no desktop, D-Bus, keyring or display (no systemd, no real agents; arm64 only under
emulation, on Debian 12).

| What | Seen |
|---|---|
| Start | answers `hello` and `sessions.scan` on all five; first answer 2 s on an empty home (the database is created), 1.5 s afterwards; later scans 2 – 4 ms |
| Memory, size | 95 MiB resident after the first scan (22 MiB of it private heap), 100 MiB after a minute of polling; backend + CLI published: 89 MiB x64, 95 MiB arm64 |
| glibc | 2.34 at least, set by the bundled SQLite library (the .NET runtime alone needs 2.27): Debian 11 and Ubuntu 20.04 crash at start, after the socket is already open |
| OpenSSL | without `libssl.so.3` the process aborts on the first encryption or HTTPS call, with nothing in its log (a slim Debian 12 has none); without `ca-certificates` the version feeds fail with a `network` error |
| Lifetime | exits 31.5 s after a start with no client and 3 s after the last one, code 0; a second copy for the same user exits at once, also with 0; after `kill -9` the next start replaces the stale socket; on SIGTERM it exits with 143, logs nothing and leaves the socket file |
| Token protection | with no `secret-tool` or no session bus `subscriptions.addWithToken` fails (`tokenProtection`): a server cannot add a Claude token subscription until the key has a file source |
| Launch parts | `launch.launch`, `launch.openFolder`, `launch.openDataFolder` return a failure and log an error with a stack trace; `launch.automaticTerminal` answers `xterm` and `launch.apps` lists it though it is not installed |
| Data folder | `~/.local/share/AgentsToolkit` (or under `XDG_DATA_HOME`) is created 0755 and the database and logs 0644 under umask 022: readable by other users of the server. `backend/` is 0700, the socket 0600 |
| Refused calls | an answer that is a `BackendException` leaves no line in the backend's log |

So the server mode needs, beyond what the plan already says: a clean stop on SIGTERM; a start that loads the database
before it listens, and a clear error instead of an abort when OpenSSL is missing; the data folder created 0700; the
launch parts switched off rather than failing; refused calls logged. From the code, not run: the CLI runner's process
table calls `/bin/ps` and returns nothing when it is missing (slim images have no `procps`); the packaging scripts
always include the GTK client and its desktop entry; Antigravity's update freeze writes
`~/.config/environment.d/`, which an SSH login does not read.

## Limits and risks

| Item | Note |
|---|---|
| Mutagen's pace | Last release February 2025, one committer. Its source is open: if a fix is needed or the release disappears, the fallback is the tray's own build from source without the SSPL parts, then Unison (slower, no watcher on macOS) |
| What the server cannot reach | Local MCP servers, a local browser, images pasted from the local clipboard, ports of a dev server the agent starts |
| Projects bound to the local OS | A Windows-only build cannot run on the server; the agent can still read and edit |
| Executable bits | A file created on Windows arrives without one; Mutagen keeps the bit of a file that exists on the server |
| Secrets in a folder | A file git does not ignore is copied to the server. The ignore list is shown before the first pass |
| Staged changes | Moving a branch after a commit on the other side resets the index: what was staged becomes unstaged (nothing is lost; S5: a staged new file became untracked) |
| Mutagen's download | 102 MB on first use (the CLI 14 MB, the agents of every platform 97 MB), kept in the data folder (111 MB unpacked). A machine without network to GitHub needs the archive put where `AGENTS_TOOLKIT_MUTAGEN_ARCHIVES` names |
| Submodules, LFS | A submodule's files are synchronized, its history is not; LFS files read as modified in the copy (no LFS filter there) |
| Diverged history | Kept as each side has it until resolved: keeping one side moves the other's ref (its value kept under `refs/agents-tray/kept/`); the losing commit's files stay in the working tree, untracked, on both sides |
| Windows OpenSSH | Seen spinning or crashing at exit when its stdin is closed early in some sessions: every `ssh` child gets a kill timeout. 9.5p2 crashed at exit in most measured runs though the remote command had finished: a remote command's exit code is read from its output, never from `ssh.exe` |
| Package size | The two server archives (linux-x64 about 39.7 MB, linux-arm64 about 37.6 MB, already gzip-compressed) add about 77 MB to every package of the tray (decision 23). Measured 2026-12-11, the same tree with and without them (MB = 10^6 bytes): Windows zip 82.7 → 159.4, Linux tar.gz 40.2 → 117.0, macOS tar.gz 69.2 → 146.2; all without the JetBrains plugin (no JDK on the build machines), the Linux and macOS ones also without the VS Code extension. An install grows by the same 77 MB (Linux keeps it in the install in use only) |
| `KillUserProcesses=yes` | An administrator's setting kills everything of a user at the last logout. Setup enables linger for the service user, and R5 starts tmux with `systemd-run --user --scope`: the one combination that survived (S6) |
| Sign-in prompts | A server whose PAM asks for a one-time code under a prompt containing "password" would get the account password as its answer (not measured); the setup login prefers the password method, whose prompt is the client's own |
| A `Host` alias as the address | Not resolved (R10's last part): the host-key read runs with `-F none` and stores the key under the typed name, while ssh checks it under the entry's `HostName`; the stored server would carry the alias as its `HostName`, which ssh does not resolve again, and the alias's own options (`ProxyJump`, `ProxyCommand`, `HostKeyAlias`, `Port`) would not reach the tray's `Host agents-toolkit-<id>` entry. The user types the host name or address (their configuration's options for it still apply to the setup login); an unresolvable alias fails at the host key as `unreachable` with ssh's "Could not resolve hostname". Supporting aliases needs those options stored per server (a schema change) or resolved through `ssh -G` at every configuration write, and a typed refusal for an alias needs a new `SetupFailureReason` (a protocol change) |

## What is not verified

For the whole feature, as of R10's last part. Each line says what would verify it.

**Needs a person**

- A person's sign-in on a server for each agent: Claude's `setup-token` and main login through `ssh -t`, Codex's device
  sign-in, Antigravity's file token (S6's open part); the e2e specs reach the sign-in command only.
- A real agent's replies, streaming and scrolling over `ssh -t` in tmux (the walks' agents had no sign-in there).
- GNOME at 150 % scale for the Linux screens; the screens read by eye in both themes after R10's changes (the specs
  read the models).
- macOS Terminal's own selection with ⌘R and "Use Option as Meta key" off: measured by the macOS side in R10, not
  repeated on these OSes.

**Needs hardware or a system not here**

- arm64 servers (the archive is built and packaged; no arm64 server was set up), and an arm64 local side for Linux.
- Debian on a real systemd/logind system (Debian ran in containers only); `KillUserProcesses=yes` with the product's own
  tmux start (S6 measured the mechanism by hand).
- A server over a real WAN (only a local virtual network and containers): latencies, the terminal answer leak of S3
  part D, Mutagen's behaviour over a slow link.
- A laptop's sleep with sessions and folder mappings (S4), an IDE watching a mapped folder.
- Terminals other than Windows Terminal, VTE's and macOS Terminal for styled underlines and keys (conhost, IDE
  terminals, Konsole, kitty, Ghostty, WezTerm, Alacritty, foot, xterm, iTerm2: S3 part H gives them version 2 alone).
- OpenSSH for Windows 10.x as the local client (9.5p2 measured), a keyboard-interactive-only server, a PAM one-time-code
  prompt.

**Needs CI or a release**

- The workflows on GitHub: ci.yml's package jobs with the server part and Windows' `mutagen-ssh` check, e2e.yml on the
  three hosted runners (its Linux job moved to ubuntu-26.04 with the Python client's packages in R10's last part),
  remote.yml's classes (RelayTests, SetupFlowTests, SetupLoginTests, SetupRecoveryTests, RemoteAgentsTests). actionlint
  1.7.12 passes them but for the runner labels it does not know (`ubuntu-26.04`, `xcode-27`) and an unused anchor
  (`install-workload`).
- RemoteSessionsTests and FolderSyncTests run on Windows only (a Windows pseudo console drives the local runner); a Unix
  twin of `PseudoConsole` would let remote.yml run them.
- An update from a real older release's server part (REM-09 / REM-21 run against the fake server's "another build" and
  R9's made-older part only); `install.ps1` / `deploy-macos.sh` over a real install with the server part.

**Known problem, open**: OpenSSH for Windows 9.5p2 crashes at its exit after a session that ended by itself, so the
local runner reports a crash code and Windows Terminal's tab stays open with it instead of closing (R5's open item;
RemoteSessionsTests' step for it failed in 3 of 4 runs on this host in R10's last part). A `--status` check of the
session after a non-zero exit would tell a session's own end from a lost connection; OpenSSH for Windows 10.x is not
measured.

**Known limits, by decision** (see Limits and risks): a `Host` alias as the address; local MCP servers, browser,
clipboard images and dev-server ports from the server; Mutagen's pace; submodules' history and LFS.
