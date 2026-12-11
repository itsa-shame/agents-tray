# Remote agents — plan

An agent can run on another machine: a Debian or Ubuntu server reached over SSH. The agent's CLI, its sign-in and
every network call it makes live on the server. The local machine shows the session in a terminal and on the card,
and keeps the project's files in step with a copy on the server. A server is set up from its address and a login
(password or key), the way a self-hosted VPN client sets up its server: the tray installs everything the agents need
and can remove it again.

State: R1 done (domain, schema 4, protocol 3; see [State of the stages](#state-of-the-stages)), R2 – R10 not started.
This file is the hand-over: it holds every decision, what was measured, and the order of work. `AGENTS.md` holds the
repository's conventions and applies to all of it.

## Words

| Word | Meaning |
|---|---|
| Machine | Where agents run: this computer, or a server added in Settings |
| Server part | What the tray installs on a server: its own backend and CLI in server mode, the agents' CLIs, tmux and the tools they need, all under one dedicated user |
| Setup login | The login typed into the Add machine form (root or a sudo user). Used during setup, never stored |
| Service user | The dedicated server user (`agents-tray`) that owns the server part and runs the agents |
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
| 2 | Server OS: Debian and Ubuntu, x64 and arm64. Tested targets: Debian 12+, Ubuntu 22.04+ (confirm in S7) | One package manager, one init system, the versions the three agents and .NET support |
| 3 | The vendors' own CLIs, unmodified, signed in on the server through each CLI's own remote flow (a link opened in the local browser, a code pasted into the terminal) | The providers allow their own CLI with the user's own subscription; they do not allow another app to offer their sign-in or to route requests through subscription credentials |
| 4 | A server has its own list of subscriptions. A subscription belongs to one machine; its tile names the machine. The tray copies no tokens or sign-in folders between machines | Nothing secret travels; a server subscription keeps working whatever happens to the local sign-ins |
| 5 | The server part is the same backend and CLI, published self-contained for Linux, in a server mode: no terminals, no launch-app scans, no keyring, no exit while runners are attached | The scanners, subscriptions, installs and the runner already work on Linux. A second implementation would drift |
| 6 | The channel is the system's OpenSSH: the local backend runs `ssh <target> agents-tray-cli relay` and speaks JSON-RPC over its stdin and stdout; `relay` bridges to the server backend's Unix socket and starts that backend when needed | No port is opened on either side and nothing listens on the network. Measured: 1.5 – 2.2 ms a round trip on a local network (S2) |
| 7 | The clients talk to the local backend only. It adds the machines' data to its own answers; the protocol gets a machine id (version 3) | Three native clients stay free of SSH; one place owns connections, retries and versions |
| 8 | Every `ssh` the tray starts (relay, terminals, Mutagen's) uses a configuration file the tray writes in its data folder (`-F`), with one `Host` entry per machine and an `Include` of the user's own `~/.ssh/config` | One description of a machine for all three uses; the user's SSH files are never edited |
| 9 | SSH access after setup is the user's own key. The tray stores the address, port, user and the path of the identity file (or nothing, for the SSH agent): never a key's content, never a password | The key stays where the user keeps it and under the protection they chose |
| 10 | The setup login's password is asked in the form, kept in memory for the setup run, used to authorize the user's public key for the service user and to run the installer with `sudo`, then dropped. It reaches `ssh` through an askpass helper (the tray's CLI) | Address plus login is enough to set a server up; nothing reusable is left on the local machine. Works with the Windows client (S1) |
| 11 | Everything of the server part belongs to the service user `agents-tray`; the agents run as that user, never as root | An agent gets no more rights than it needs, the user's own `~/.claude`, `~/.codex`, `~/.gemini` on that server are not touched, and cleaning is exact |
| 12 | A root-owned helper (`/usr/local/lib/agents-tray-remote/`) with one `sudoers` rule for the service user does the root parts later: package updates and cleaning | Updates and cleaning need no password again. The helper can only maintain or remove the server part |
| 13 | A session runs inside tmux, on the tray's own tmux socket with the tray's own configuration file | It outlives a lost connection or a sleeping laptop; the user's own tmux, if any, is not affected |
| 14 | The local runner wraps the `ssh` that attaches to the session's tmux | Focus, Stop and the launch methods (terminals, IDEs) work on a remote session as they do on a local one |
| 15 | Files: Mutagen, two-way-safe, between the local folder and a copy under the service user's home, over the same SSH access | Chosen over Unison after measuring both (below): 40 – 75 ms a change against 0.6 – 0.9 s, native watching on all three local OSes, its own agent on the server, sessions that reconnect. Chosen over a mount: both sides work at disk speed and the agent keeps working while the link is down |
| 16 | Mutagen is downloaded on first use from its official release (version and SHA-256 pinned in the tray), kept in the tray's data folder with its own data directory (`MUTAGEN_DATA_DIRECTORY`); it is not shipped in the tray's packages | Its official builds include SSPL-licensed code: the tray redistributes nothing of it. A Mutagen the user runs themselves is not affected |
| 17 | Version-control directories are not synchronized (`--ignore-vcs`). Each side has its own `.git`; branches, tags and `HEAD` are exchanged by git's own transport over SSH, three states per ref (confirm in S5) | An index is per machine; Mutagen advises against VCS directories, and its Windows side cannot delete git's read-only objects (an open report). Git's transport is atomic and sends only what is new |
| 18 | What is specific to one OS is not synchronized: the ignore list of a mapping is what git ignores in that folder (`git ls-files --others --ignored --exclude-standard --directory`), shown before the first pass and editable; it is recomputed when a `.gitignore` changes. A folder without git gets a fixed default list | Builds and tests run on Linux there and on the local OS here; Mutagen does not read `.gitignore`. A git-ignored `.env` stays local unless the user lists it |
| 19 | Line endings: a mapping of a repository whose working tree has CRLF asks once. Recommended: switch that repository to LF (`core.autocrlf=false`, `core.eol=lf` in its own config, files checked out again; refused while there are uncommitted changes). Otherwise: keep CRLF and give the server's repository `core.autocrlf=true` | Mutagen copies bytes. Measured: with a CRLF tree, git on the server listed 1,773 of 2,186 files as modified and a commit there stored CRLF. With LF on both sides nothing differs and scripts run on the server |
| 20 | A server that already has a server part: Add machine offers to clean it, and to update it in place when it belongs to this tray install and is an older build | Two tray installs writing one server part would corrupt it; a new build of the tray needs the same build on the server |
| 21 | Cleaning stops the sessions and removes the backend, the agents' CLIs, the helper, the `sudoers` rule and the packages the installer added (by its record). Data is listed with checkboxes, all ticked by default: sign-ins, transcripts, project copies. With all ticked, the service user is removed too | Nothing is left behind by default, and nothing the installer did not add is removed |
| 22 | The Add machine form carries a short note: the server is for the user's own agents, and the providers' terms (who may use the account, from where) apply to it as they do locally | The providers bind their terms to the person and their location, not to the server |

## Shape

```
local machine                                        server (Debian / Ubuntu)
┌────────────────────────────────────┐               ┌──────────────────────────────────────────────┐
│ client (WinUI / AppKit / GTK)      │               │ user agents-tray                             │
│   │ JSON-RPC, protocol 3           │               │                                              │
│ backend ── machines, folders,      │               │ agents-tray-backend --server                 │
│   │        launch                  │   ssh (stdio) │   scans sessions, subscriptions, installs,   │
│   ├─ ssh … agents-tray-cli relay ──┼───────────────┼─▶ relay ─▶ backend.sock      runs git there  │
│   ├─ mutagen daemon ───────────────┼── ssh ────────┼─▶ mutagen agent ─▶ ~/projects/<folder>       │
│   ├─ git push / fetch ─────────────┼── ssh ────────┼─▶ ~/projects/<folder>/.git                   │
│   │                                │               │                                              │
│ terminal / IDE terminal            │               │ tmux -L agents-tray                          │
│   agents-tray-cli run --machine …  │   ssh -t      │   agents-tray-cli run … (runner)             │
│     (runner: focus, tab, ssh) ─────┼───────────────┼─▶   claude / codex / agy                     │
└────────────────────────────────────┘               └──────────────────────────────────────────────┘
```

## Server layout

```
/home/agents-tray/
  .local/lib/agents-tray/<build>/        the backend and the CLI (self-contained)
  .local/share/agents-tray/              the server part's data folder: database, status files, backend socket
  .local/bin/                            claude, codex, agy (each vendor's own installer)
  .claude/  .codex/  .gemini/            the agents' own folders: main sign-ins, transcripts
  .mutagen/                              Mutagen's agent, put there by Mutagen
  projects/<name>-<id>/                  copies of local folders, each with its own .git
  .ssh/authorized_keys                   the user's public key
/usr/local/lib/agents-tray-remote/       root-owned helper: update packages, clean
/etc/sudoers.d/agents-tray-remote        the service user may run that helper, nothing else
/var/lib/agents-tray-remote/install.json the install record: build, the tray install that owns it, packages added,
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
5. Install, as a list of steps with their output: packages (`tmux`, `git`, `bubblewrap`, `ca-certificates`, `curl`),
   the service user and its key, the helper and its rule, the server part's files, the chosen agents (each by its
   vendor's installer, as the service user), the install record.
6. Verify: connect as the service user with the key, `relay`, `hello`.
7. The password leaves memory. From here on every connection is the service user with the key.

Password logins: `SSH_ASKPASS` names the tray's CLI, `SSH_ASKPASS_REQUIRE=force`; the CLI gets the password from the
backend over the local channel. The helper must be an executable: the Windows client does not start a script (S1).

## Launching

1. New agent on a server subscription's tile, in a local folder.
2. The backend finds or creates the folder's mapping and waits for the first pass (the button shows it; a large
   folder takes its time once).
3. It opens the launch method's terminal with `agents-tray-cli run --machine <id> --launch <id> …`.
4. That runner starts `ssh -t <target> agents-tray-cli attach <launch id> …`; on the server `attach` creates or joins
   the tmux session of that launch, whose program is the server's `agents-tray-cli run --cwd <copy> --account …`.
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
3. `mutagen sync create --name <mapping> --sync-mode two-way-safe --ignore-vcs --ignore … <folder> <target>:<copy>`.

Afterwards:

| What | How |
|---|---|
| Files | Mutagen's daemon, started by the local backend and living as long as it. Its sessions persist and pick up after a restart or a lost connection |
| An agent's turn ends on the server | the server backend tells the local one, which runs `mutagen sync flush`: Mutagen polls a Linux side every 10 s for files it is not yet watching, so the first change of a file there can otherwise take up to 10 s |
| History | per ref (branch, tag, `HEAD`), three states: the value at the last exchange, here, there. Changed on one side: the other is moved to it (`git push` or `git fetch` for the objects, `update-ref` with the old value as a guard, `reset --mixed` when it is the checked-out branch). Changed on both: a conflict, shown, never resolved by the tray. Not while a rebase, merge or cherry-pick is open on either side |
| When history is exchanged | a change under `.git` (`HEAD`, `refs/`, `packed-refs`) seen by a watcher on either side, the end of an agent's turn, and every 30 s |
| Conflicts of files | Mutagen keeps both sides as they are and reports the path. The folder's state shows them; "keep local" / "keep the server's" removes the other one |
| State | first pass, in step, working, conflicts (paths), problems, disconnected: on the tile and in Settings › Machines › folders |

Not exchanged: the index (what is staged), stashes, linked worktrees, submodules.

## Protocol (version 3)

| Area | Change |
|---|---|
| `machines.*` | `list`, `probe`, `setUp`, `update`, `clean`, `remove`; notifications `machines.progress` (setup steps), `machines.changed` (connecting, connected, unreachable, needs update) |
| Sessions | a machine id on a session; `sessions.stop` / `sessions.focus` take machine + pid; a detached mark; `sessions.attach` |
| Subscriptions, installs, launch configurations, usage | a machine id on each list and on each call that changes one |
| `folders.*` | `list`, `map`, `unmap`, `setIgnores`, `resolve`; notification `folders.changed` (state, conflicts) |
| `relay`, `attach` | new CLI commands; `relay` carries the existing backend protocol unchanged |

Persistence: schema 4 — `machines` (id, name, address, port, user, identity path, known build) and `folder_mappings`
(machine, local folder, server folder, ignores, line-ending choice, last exchanged refs).

## Where things are today

Paths from a survey of the code on 2026-12-10; check each before relying on it.

| Area | Where |
|---|---|
| Launch | `backend/src/AgentsTray.Core/Services/Launch/LaunchService.cs` (checks the folder and the executable locally, picks the method), `Terminals/*Commands.cs` (a terminal's command line per OS), `Run/RunPlanner.cs`, `Commands/AgentCommand.cs` (the agent's command and environment) |
| Runner | `backend/src/AgentsTray.Cli/Commands/RunCommand.cs`, `Cli/Runner/` (`RunnerSession`, platforms); backend side `backend/src/AgentsTray.Backend/Runners/`, `Sessions/SessionStopper.cs`, `Launch/LaunchWatch.cs` |
| Sessions | `Core/Services/Sessions/` (a scanner per agent: local files and processes, a pid as the identity), `Backend/Sessions/LiveSessionSource.cs` |
| Subscriptions | `Core/Services/Subscriptions/` (`Protection/TokenProtectors.cs`: DPAPI, Keychain, Secret Service) |
| Installs | `Core/Services/Installations/` (plans are functions of the OS; scans, probes and freezes read the local machine directly) |
| Transport | `common/AgentsTray.Transport/`, `common/AgentsTray.Client/BackendConnector.cs`, `common/AgentsTray.Protocol/BackendProtocol.cs`; lifetime `backend/src/AgentsTray.BackendHost/BackendLifetime.cs` (exits 3 s after the last client; runners do not count) |
| Persistence | `backend/src/AgentsTray.Persistence/` (`AppDatabase.SchemaVersion`, migrations) |
| Settings pages | Windows `frontend/windows/src/AgentsTray.WinUI/Components/Settings/`, macOS `frontend/macos/Sources/AgentsTrayPresentation/Settings/`, Linux `frontend/linux/src/agents_tray/presentation/settings/` |
| Stand-ins for tests | `e2e/sandbox/AgentsTray.Sandbox/Emulators/EmulatorRoles.cs` (no `ssh`, `tmux` or `mutagen` stand-in yet) |
| Machines (R1) | `backend/src/AgentsTray.Domain/Config/Machines/` (Machine, SshEndpoint, MachineIds, StoredMachines, FolderMapping(s)); `AppConfig.Machines` / `FolderMappings`; `Machines/` under `backend/src/AgentsTray.Persistence/` `Entities`, `Configurations` and `Repositories`, migration `AddMachines`; `common/AgentsTray.Protocol/Api/IMachinesApi.cs`, `Json/WireOmissions.cs`; `backend/src/AgentsTray.Backend/Api/MachinesApi.cs`, `Machines/MachineGuard.cs` (the one place that refuses another machine) |

Every path above was checked on 2026-12-10 (R1): each exists.

What assumes one machine and must learn about machines: the folder checks (`Directory.Exists`), the search for an
agent's executable, a session's identity (pid), the runner's search by parent processes, the installs' scans, the
launch watch's folder comparison, the backend's lifetime.

## Measured

Windows 11 client, Ubuntu 26.04 server, local network.

| Id | Result |
|---|---|
| S1 | OpenSSH for Windows 9.5p2 and 10.0p2: with `SSH_ASKPASS_REQUIRE=force` the client asks an `.exe` helper for the password and logs in, with or without `DISPLAY`. A `.cmd` helper is never started. Not run yet: a password piped to `sudo -S`, macOS, Linux |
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
| S3 | Each agent's TUI inside tmux through Windows Terminal, macOS Terminal and a Linux emulator: keys (Shift+Enter, Esc), colours, mouse and scrollback, clipboard (OSC 52), resize | R5 |
| S4 | Mutagen driven by the tray: an `ssh` given through `MUTAGEN_SSH_PATH` that adds `-F <the tray's config>`; machine-readable state (`sync list` with a template); a lost and restored connection; a laptop's sleep; idle CPU with an IDE open on the folder; macOS and Linux as the local side | R6 |
| S5 | The history exchange on a real repository: first push, a commit on each side, a branch switch on each side, a rebase, both sides at once; with LF and with CRLF | R6 |
| S6 | The agents on a server with no desktop, as the service user: Claude's sign-in in tmux over SSH, `codex login --device-auth`, agy's file token, the status line with the server CLI's path, Codex's sandbox with `bubblewrap`; do sessions survive the last logout without `loginctl enable-linger` | R3, R5 |
| S7 | The self-contained backend on Debian 12 and Ubuntu 22.04 – 26.04, x64 and arm64: start, scan, memory | R2 |
| S1b | A password piped to `sudo -S` through `ssh`; askpass on macOS and Linux | R3 |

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

### R1 — done 2026-12-10 (not committed)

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
client's pytest, pyright (strict) and ruff in a scratch environment. Not verified: the Swift package was not built or
tested (no Mac in this stage); no e2e run; no client was started against the new backend; nothing ran on macOS or
Linux.

Open for later stages:

- Subscription ids are unique only within a machine, but tile looks, launch methods, launch configuration choices,
  default subscriptions and `SessionsSnapshot.usage` are still keyed by the subscription id alone: R4 has to key them by
  machine and id (a server's main Claude subscription is `main` too).
- Pins (`PinnedSession`) and the settings draft (`DefaultChoice`, `VersionChoices`, `LaunchMethodChoice`, the draft's
  launch configurations by agent) hold this computer's data only; R4 / R7 decide their shape for servers.
- `FolderMapping.ExchangedRefs` lives in `AppConfig`, so saving it goes through `AppState.UpdateConfig`, which publishes
  `state.changed` to every client: R6 should write the refs of an exchange without that (a repository write of its own).

## Limits and risks

| Item | Note |
|---|---|
| Mutagen's pace | Last release February 2025, one committer. Its source is open: if a fix is needed or the release disappears, the fallback is the tray's own build from source without the SSPL parts, then Unison (slower, no watcher on macOS) |
| What the server cannot reach | Local MCP servers, a local browser, images pasted from the local clipboard, ports of a dev server the agent starts |
| Projects bound to the local OS | A Windows-only build cannot run on the server; the agent can still read and edit |
| Executable bits | A file created on Windows arrives without one; Mutagen keeps the bit of a file that exists on the server |
| Secrets in a folder | A file git does not ignore is copied to the server. The ignore list is shown before the first pass |
| Staged changes | Moving a branch after a commit on the other side resets the index: what was staged becomes unstaged (nothing is lost) |
| Windows OpenSSH | Seen spinning or crashing at exit when its stdin is closed early in some sessions: every `ssh` child gets a kill timeout |
