# Remote agents: the server in the sandbox

How an end-to-end test gets "a server" for remote agents (docs/remote-agents/PLAN.md) with no network and no Linux
machine, on Windows, macOS and Linux: what the real programs do, what the sandbox's stand-ins do instead, and how a
spec drives and reads them. The stand-ins live in `e2e\sandbox\AgentsToolkit.Sandbox` beside the agents' (README,
Stand-ins); the harness's side in `e2e/services/remote`, `e2e/services/backend` and `e2e/fixtures/remote.ts`.

## The design

A fake server is a folder of the test's sandbox, `<sandbox>/s/<n>/` (short names: a Unix socket's path is limited to
104 bytes on macOS, and a real server backend's socket lies deep in the server's home):

| Path | What |
|---|---|
| `server.json` | the **scenario**, written by the harness and read again by every stand-in call: change it while the app runs |
| `state.json` | what setup changed there (record, service user, linger, helper, packages, build, agents, jobs), written by the stand-ins |
| `calls.jsonl` | every call a stand-in played for it (ssh logins, steps, relay, attach, git, Mutagen, a played backend's methods) |
| `h/` | the service user's home: `.ssh/authorized_keys`, `.local/lib/agents-toolkit/<build>` + `current`, `.local/bin/` (the agents), `projects/` (the copies) |
| `sandbox.json` | the server side's own sandbox file: its processes count as the server's, never as this computer's agents |
| `bin/` | the server's programs: the tmux stand-in |
| `tmux/sessions/` | the tmux stand-in's sessions: record, screen, typed input, detach requests, attached clients |

The tray's own code runs as it ships, from this computer's side: the host-key read, the known hosts, askpass with the
CLI as helper, every ssh command line (`SshCommandLine`), setup's steps, flows, retries and refusals, the upload, the
relay connector and the links, the launch, the local runner and its ssh, Mutagen's installer check, daemon and CLI
calls, the shim, git's transport and the history exchange, the folder states and resolutions. What is played is what
runs **on the server** and the three programs the tray drives there or around it:

- **ssh** (`Emulators/Tools/SshEmulator`, `Services/Ssh`, `Services/ServerSide`): the tray finds it at the system's path
  (`System32\OpenSSH\ssh.exe`, `/usr/bin/ssh`), which `sandbox.json` maps to the stand-in in `bin`. It reads the command
  line and `-F` configuration as OpenSSH does, finds the fake server by address and port, then connects, checks the host
  key, logs in and runs the command on the server (below).
- **the server's backend** behind `relay`, through one seam (`Services/ServerBackend/IServerBackend`, chosen by
  `ServerBackends.For`):
  - **macOS and Linux: the real server-mode backend of this build** (`RealServerBackend`). The upload installs the test
    build's CLI and backend as `~/.local/lib/agents-toolkit/<build>/` (links to `serverPart`) and `relay` runs that CLI
    with the server's environment, which starts `agents-toolkit-backend --server` on the fake home. Its scans, subscriptions,
    status lines, copies (git), `run` under tmux and stops are the product's.
  - **Windows: played** (`PlayedServerBackend`). The server-mode backend cannot serve a server there: the paths it
    reports (a copy's folder, an agent's executable) are Windows paths, which the tray refuses where a server's path is
    due (`FolderMapping.IsServerFolder`, `RemoteCommand.Of`), and `ServerLayout.PathWithBin` splits PATH on `:`. The
    stand-in answers with the protocol's own connection, models and JSON: hello (the build of the server part there:
    the one setup uploaded, or an older one a test left, `installedBuild`), the scan (the tmux stand-in's sessions, the
    scenario's `usage`, the agents installed; a detailed scan also the scenario's `history` as its recent sessions),
    history (the same), a stop, a copy's
    folder and the copies' methods (real git on the fake home's copy, a port of `ServerCopies`); every other method is
    `unsupported`. On Windows a server names its home `/home/agents-toolkit`, mapped to the fake home (`ServerPaths`).
  - A scenario may ask for `played` anywhere; `real` needs `serverPart`.
- **tmux** (`Emulators/Tools/TmuxEmulator`, `Services/Tmux`): sessions as files and a host process per session, started
  out of the caller's job (Windows: `CREATE_BREAKAWAY_FROM_JOB`) or process group (`setsid`, `setpgrp`), so a session
  outlives the ssh that made it and the local runner's stop.
- **the server CLI's `attach`** is played by the ssh stand-in (`ServerSide/AttachPlayer`): the real one refuses without a
  pseudo terminal, which the sandbox's terminal stand-ins do not give (RemoteSessionsTests runs the real one). It runs
  what the real one runs: the server's `run --cwd … --server-launch <launch>` with the real backend, else the agent's
  stand-in from `~/.local/bin` in the copy. Its `--styled-underlines` (the runner's terminal draws them; the real
  attach then gives its tmux client `-T usstyle`) is recorded in the `attach` call as `styledUnderlines`.
- **mutagen** (`Emulators/Tools/MutagenEmulator`, `Services/Mutagen`): the harness installs it as the tray's installer
  leaves the pinned build (`<data>/mutagen/0.18.1/mutagen`, the agents' bundle, the marker with the pinned SHA-256), so
  nothing is downloaded. Its daemon is the backend's child as Mutagen's is; it copies files on this disk between the
  folder and the fake server's copy, two-way-safe, with the ignore patterns.
- **ssh-keygen** (`Emulators/Tools/SshKeygenEmulator`): a key pair in OpenSSH's layout, the public key well formed.

## What the real programs do, and the stand-ins

### ssh

| Real | Stand-in | |
|---|---|---|
| Options before and after the destination, `-o Key=Value`, `--`, the command as one string | the same parsing | ✅ |
| `-F <file>`: `Host` blocks, the first value wins, `Include` (conditional when inside a `Host` block), `~`, `%%`, quoted values | the same; `Match` only `all` | ✅ |
| Name resolution, TCP connect, `ConnectTimeout` | a fake server found by address and port, else "Could not resolve hostname"; `connection: unreachable` / `cut` → "Connection timed out" after 0.3 s; `refused` → "Connection refused" | ✅ played |
| Host key: known_hosts files (plain, hashed `|1|`, `[host]:port`), `StrictHostKeyChecking` yes / accept-new / ask, a changed key | the same checks and OpenSSH's texts; accept-new appends the line | ✅ |
| Public key login (`-i`, `IdentityFile`, `IdentitiesOnly`, the default identities) | the identity's `.pub` against the account's keys (the service user's `authorized_keys` in the fake home; a setup login's `keys`) | ✅ |
| Password and keyboard-interactive through `SSH_ASKPASS` (`SSH_ASKPASS_REQUIRE=force`), `NumberOfPasswordPrompts`, `BatchMode` | the askpass program run with `user@host's password: `; wrong → "Permission denied, please try again." then "Permission denied (publickey,password)." | ✅ |
| An expired password without a terminal | OpenSSH's two lines, exit 1 | ✅ |
| `-t`, a pseudo terminal on the server | `TERM` set for the command, attach allowed; no pty | ⚠️ |
| A session that loses the server (keep-alives unanswered) | the scenario read every 250 ms: `cut` ends it with "Timeout, server … not responding." (255) | ✅ |
| The remote command run by the login shell | recognised by its form (below); anything else: `sh: 1: <word>: not found` (127) | ✅ played |
| Port forwarding, agent forwarding, ControlMaster, `-G`, `-N`, scp | — | ❌ |

### The server side of setup (Core's Scripts)

| Real | Stand-in | |
|---|---|---|
| `wrapper.sh`: password line + N bytes, SHA-256, elevation (root, `sudo -n`, `sudo -k -S`), exit codes 90–94, `agents-toolkit-exit:N` | the same protocol and codes; sudo's measured texts for classic sudo and sudo-rs (wrong password, not in sudoers); no sudo | ✅ played |
| `probe.sh` facts and the record's lines | from `os`, `missingPackages`, the state; `record` from `existing` (`owner: self` = this install) | ✅ played |
| `prepare`, `service-user` (account + key), `linger` (unavailable without systemd), `install-helper`, refusals `foreign` / `user-taken` / `broken` | the same marks and refusals, kept in `state.json` | ✅ played |
| `packages` and `agent` as jobs that survive a lost session; the same token follows the job | a job's token remembered; `steps.<step>.cutTimes` cuts the session before it reports, the retry follows the job | ✅ played |
| An agent's vendor installer into `~/.local/bin` | the agent's stand-in put there (Claude: `versions/<v>` + launcher), with the version of `agents`; its `--version` line reported | ✅ |
| `upload.sh`: N bytes, SHA-256, the archive's layout, `<build>/` + `current`, old builds removed | the same checks on the archive the backend sends (the harness's archives: placeholders of the right name and layout); the build made current (links to this build on macOS and Linux) | ✅ |
| The root helper: `update` and `clean` through the setup wrapper or the service user's sudoers rule | the record's build and state, packages; a clean stops the tmux sessions, removes the server part, agents, helper, linger, packages, the data kinds ticked, and with all three the account and the record; each call recorded with the data kinds it was sent (`kinds`, never the token) | ✅ played |
| apt, dpkg's lock, systemd units, logind, `userdel`, the real files under `/etc` and `/var` | — | ❌ |
| A step that fails or is slow | `steps.<step>.failExit` (+ `failRefused`, `failError`), `delayMs` | ✅ |

### The relay and the server's backend

| Real | Stand-in | |
|---|---|---|
| `exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'relay'` (missing part: 127) | the same; then the backend seam | ✅ |
| A server backend of this build | macOS, Linux: the real one on the fake home; Windows: played (above) | ✅ / ⚠️ played |
| A server part of another build | `build`, or an older part in the state (`server.installedBuild`): the real backend's welcome rewritten (`RealServerBackend.Rewritten`), the played one answers it; an update's upload makes this build current again | ✅ |
| A server's finished sessions (`sessions.history`) | real backend: its agents' transcripts; played: the scenario's `history` | ✅ / ⚠️ played |
| A server's subscriptions, launch configurations, installs, sign-ins and CLI installs through `ssh -t` | real backend: all; played: none (`unsupported`; the published state is the defaults) | ✅ / ❌ played |
| Usage of a server subscription | real backend: the server CLI's status line (`runServerCli(…, ['statusline'], …)`); played: `usage` | ✅ |
| The server's CLI for other commands | `exec '<cli>' <words>` run on the real server part; 127 when played | ✅ / ❌ played |

### Sessions: tmux and attach

| Real | Stand-in | |
|---|---|---|
| `attach <launch> [--styled-underlines] [--new --cwd <copy>]` refused without a terminal, joins or creates the launch's session, exit 4 for one that is gone | the same, played in the ssh stand-in (the flag recorded, no tmux client to give it to) | ✅ played |
| The session's program: the server's `run … --server-launch` (the runner) and the agent under it | real backend: that run; played: the agent's stand-in directly (account and configuration not applied) | ✅ / ⚠️ played |
| The tmux server outliving the connection; detach, attach again with the same screen | a host process per session; the screen file shown to each client from its start | ✅ |
| `has-session`, `list-sessions`, `new-session`, `attach-session`, `kill-session`, `kill-server`, `send-keys`, `capture-pane -p`, `detach-client`, `source-file` | the tmux stand-in's commands over the same files | ✅ |
| Terminal behaviour: colours, keys, resize, mouse, OSC 52 (S3) | plain bytes | ❌ |

### Folders: Mutagen and git

| Real | Stand-in | |
|---|---|---|
| `daemon run` as the backend's child, `daemon stop`, a command without a daemon failing | the same | ✅ |
| `sync create --name --label… --mode two-way-safe --ignore-vcs --configuration-file f <folder> <host>:<path>` | the same arguments; the host through the tray's SSH configuration; refused while the server cannot be reached | ✅ |
| `sync list --template '{{ json . }}'` / `'{{ len . }}'` | Mutagen 0.18's fields the tray reads: status, paused, cycles, each side's connection and counts, conflicts, ignores | ✅ |
| `flush`, `pause`, `resume`, `terminate` | the same; a flush waits for the next cycle | ✅ |
| Two-way-safe: changes carried, deletions only of unchanged files, an edit wins over a deletion, conflicts (both changed, both created, kinds differ) left as they are | the same rules against each path's ancestor | ✅ |
| Ignores: Mutagen's patterns (`!`, anchored `/`, `dir/`, globs, `**`), `.git` always | the same rules, simplified (an ignored folder hides what is under it) | ⚠️ |
| A lost connection: the session connecting with an error, picked up afterwards | while `connection` is not `up`: connecting with Mutagen's error | ✅ |
| A session that does not end | `keepSessions: true` fails `sync terminate` | ✅ |
| Holding both sides apart to make a conflict | `holdSync: true` skips cycles (the session stays connected) | ✅ |
| Its agent installed on the server over ssh and scp, file watching, staging progress, executable bits on Windows | — | ❌ |
| git's transport through the shim: `git-receive-pack` / `git-upload-pack` on the server | real git on the fake home's copy (`git` of the scenario), the Windows shim's exit marker kept | ✅ |

### ssh-keygen

| Real | Stand-in | |
|---|---|---|
| `-q -t ed25519 -N "" -C <comment> -f <file>`, never overwriting | the same; the private file a placeholder (0600), the public key well formed with random bytes | ✅ |
| Other key types, passphrases, `-l`, `-R` | — | ❌ |

## Writing a test

```ts
import { expect, test } from '../../fixtures';
import { addMachine, mapFolder, waitForConnection } from '../../services/remote/remote-api';

test.use({ remote: true });

test('…', async ({ backend, server, sandbox }) => {
  const machine = await addMachine(backend, server);          // host key, key, probe, setUp, connected
  server.cut();                                               // running connections end, new ones time out
  await waitForConnection(backend, machine.id, 'unreachable');
  server.restore();
});
```

- `test.use({ remote: true })` gives the sandbox the ssh and ssh-keygen stand-ins (mapped from the system's paths),
  Mutagen's installed stand-in, the server part's archives (`AGENTS_TOOLKIT_SERVER_PACKAGES`) and, on Windows, git on
  PATH. A spec of a client's screens uses the `app` fixture as usual; the server is there for it.
- `server` (`services/remote/fake-server.ts`): the sandbox's first fake server, `203.0.113.10:22`, a setup login
  `admin` with the password `SETUP_PASSWORD` and sudo, Ubuntu 24.04 x86_64 without systemd, Claude to install.
  `server.update({...})` changes the scenario (`services/remote/server-scenario.ts` lists the keys); `cut()`,
  `restore()`; `state()`, `calls(program?, kind?)`; `sessions()`, `screen(launch)`, `type(launch, text)`,
  `detach(launch)`, `clients(launch)`; `serverPath(relative)` and `onDisk(serverPath)` between the server's names and
  this disk; `dataFolder()`, the server backend's data folder on this disk (a Linux server's `~/.local/share/AgentsToolkit`;
  on macOS the real backend keeps macOS's `~/Library/Application Support/AgentsToolkit`).
- `backend` (`services/backend/backend-client.ts`): the sandbox's backend started alone, connected, hello said;
  `call(method, params)`, `waitFor(notification, test)`, its notifications. Use it where no screen exists yet.
- `services/remote/remote-api.ts`: `addMachine`, `waitForConnection`, `mapFolder` (the review's defaults),
  `waitForFolder`, `waitForServerSession`, `runServerCli` (the server's CLI through ssh, real backend only).
- What to assert: the backend's answers and notifications, `server.state()` and `server.calls()`, the files on both
  sides, the hub's agents (a server's agent registers like a local one), the tray's SSH files under `<data>/ssh`.

The harness's own checks are `specs/harness/remote-server.spec.ts` (`@harness`): a machine added, a launch with
usage, detach, attach and stop, a folder in step with a conflict resolved, a repository's history exchanged both ways
(git over the ssh stand-in), a cut connection, a server of another build.

## The screens' specs

`specs/12-remote-agents/` drives the clients' remote screens (docs/remote-agents/ui.md) against the fake server, one file
per part of the plan `docs/testing/<os>/12-remote-agents.md`, each test tagged with its cases: `add-machine` (REM-02,
03 – 05, 07, 11), `add-machine-refusals` (REM-06 and every typed refusal), `add-machine-existing` (REM-08 – 10),
`machines-page` (REM-01, 20 – 22, 24), `clean` (REM-23), `card` (REM-14 – 17), `folders` (REM-18, 19),
`server-settings` (REM-12, 13), `language` (REM-25).

- Page objects: `pages/machines/` (Add machine `add-machine-window.ts`, the Clean form and window `clean-form.ts`, a run's
  steps `run-steps.ts`), `pages/settings/machines-page.ts` + `folder-details.ts`, `pages/folders/folder-review-window.ts`,
  the card's server parts in `card-window.ts` (`serverTile`, `launchNote`, `newAgentIn`), the Machine select on
  `subscriptions-page.ts` and `installations-page.ts`; fixtures `machines`, `addMachine`, `cleanMachine`, `folderReview`.
- `api` (fixtures/remote.ts): the backend the app started, as a second client (`BackendClient.attach`): a spec about
  something else adds the server and maps folders through it (`addMachine`, `mapFolder`; `services/remote/server-launch.ts`:
  `mappedServer`, `launchOnServer`) and checks behind the screen with it.
- Helpers: `services/remote/git-repo.ts` (`git`, `makeRepository` with CRLF or LF, `readIfThere`), `ssh-keys.ts` (a key
  pair in the person's `~/.ssh`), `helpers/secrets.ts` (`secretHolders`: the files of a sandbox that hold a password);
  `server.hostKey()` (type and fingerprint as `ssh-keygen -lf` prints them there), `server.installedBuild(build)` (an
  older tray's part there: its next hello names that build, an update replaces it), `PLAYED_BACKEND`.
- What a played backend cannot answer (a server's subscriptions' sign-in, its installs and freeze) is in tests of their
  own that skip on Windows with the reason; macOS and Linux run them against the real server-mode backend. For Recent
  and Resume the played backend lists the scenario's `history` (RecentSession objects as the protocol writes them).

### What a client must expose

The specs find every control by the ids of ui.md (docs/testing/harness/ui-ids.md) and read these values through the
engine; a client's screens pass them when they expose the same:

| Where | Ids | Values read |
|---|---|---|
| Windows | `add-machine`, `clean-machine`, `folder-review` in `windows` | `title` (Add machine's, "Clean build box", "Copy folder to build box") |
| Add machine | ui.md's `add-machine-*`; also `add-machine-step:<Server\|HostKey\|Access\|Check\|Install>` (each step of the header) and `add-machine-password-label` | header items `model.IsCurrent`, `model.IsDone`; `add-machine-steps`' `texts` ("1", "Server", …); `add-machine-error`'s `texts` (the reason, then the raw detail); `add-machine-key` `selectedValue` (the `.pub` path) and `options` (`id_ed25519.pub · ssh-ed25519 · SHA256:…`); agents' `isChecked`; `add-machine-findings`' `texts` (label, value pairs); `add-machine-refusal` and `add-machine-existing` `texts`; the password box `type` and `isEmpty` (never its text) |
| A run | `run-steps`, `run-step:<step>[:<Agent>]`, `run-output`, `run-output-toggle`, `run-failure` | steps' `model.Key`, `model.Name`, `model.State` (`Running`, `Done`, `Skipped`, `Unavailable`, `Failed`; absent while waiting), `model.Note`; the failure's `texts` |
| Clean | ui.md's `clean-*` | the boxes' `isChecked` and `texts`; `clean-result` `text` |
| Settings › Machines | ui.md's `machines-*`, `machine-*`, `folders-*`, `folder-*`; also `machine-name-error` (the rename editor's refusal) | rows `machine:<id>` `model.Id`, `Name`, `Address`, `State`, `Level` (`Normal`, `Busy`, `Caution`, `Critical`), `IsSelected`, `IsEditing`; `machine-update` `kind` (`Accent` while needed, else `Standard`); folder rows `folder:<local folder>` `model.LocalFolder`, `ServerFolder`, `State` ("in step", "6 conflicts"), `Level`, `IsSelected`; conflicts `conflict:<path>` / `diverged:<ref>` `model.Text`, buttons `keep-local`, `keep-server`; `folder-patterns-summary` text; in the patterns' sheet `folder-patterns` filled, `folder-save-patterns` enabled while changed |
| Review | ui.md's `review-*` | `review-git-rules` and `review-ignored-now` `text` (one a line); `review-crlf:Lf` / `:Crlf` `isChecked`, `texts` |
| Machine selects | `subscriptions-machine`, `versions-machine` (options: `local`, then the machine ids, the server's name as the option's text); also `versions-installs-field` (the installs table's label); a server's subscription rows are `subscription:<machine>/<id>` (its key) | `selectedValue`, `options`; `subscriptions-agent`'s options (the agents installed there) |
| The card | `tile:<machine>/<id>` with `tile-machine`, `tile-progress`; `details:<machine>/<id>` with `details-unavailable`; `card-launch-note`; `card-new-agent` (`tooltip` = the reason while disabled); `menu-item:choose-folder` ("Choose folder…" in the folders menu, then the folder picker) | tile `model.Opacity` (1, 0.45 while not connected), `model.Row.Plan`, `RingsText`, `tooltip` ("Runs on build box"); `card-launch-name` `text` |
| Sessions, Recent | `session:<id>` with `session-machine`, `session-detached`, `session-attaching`, hover buttons `attach`, `focus`, `open-folder`, `resolve`, `stop`; `recent:<id>` with `resume` | `model.Row.Details` (the server first, "files: conflicts" next, "detached" last), `Row.Detached`, `Row.Attaching`, `Row.CanOpenFolder`, `Row.FolderToOpen` (the local folder); recent `model.Row.Details` ("build box · remote-repo · …"), `Row.LocalFolder` |
| Dialogs | through the engine's `pending` / `dialog.answer` | Remove ("Remove build box?", buttons Remove, Cancel), Stop keeping in step (Delete the copy / Keep the copy / Cancel), Stop session, a resume without its mapping (an alert) |

## Not reproduced

A real network and real sshd (Remote.IntegrationTests covers them in containers), a pseudo terminal on the server, the
real `attach` and terminal behaviour, apt and systemd, Mutagen's agent and watching, scp, the played backend's
subscriptions, settings, installs and server terminals (Windows), arm64 servers.
