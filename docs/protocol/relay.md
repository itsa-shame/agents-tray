# Relay and the server mode

How the tray reaches the backend of a server (`docs/remote-agents/PLAN.md`): the local backend runs the system's
OpenSSH client with the tray's own SSH configuration; on the server, the CLI's `relay` carries the backend protocol
([README](README.md)) unchanged between ssh's stdin and stdout and that user's backend, which runs in server mode. The
clients never speak any of it: they talk to their local backend only.

C#: the SSH layer in `backend/src/AgentsTray.Core/Services/Remote` (`RemoteService`), the local side in
`backend/src/AgentsTray.Backend/Machines` (`ServerConnector`, `SshRelayConnector`), the commands in
`backend/src/AgentsTray.Cli/Commands` (`RelayCommand`, `AskpassCommand`), the server mode in
`backend/src/AgentsTray.BackendHost` (`--server`) and `BackendFactory` (`BackendMode.Server`).

```
local backend ── ssh -F <data>/ssh/config … agents-tray-<id> ──▶ sshd ──▶ agents-tray-cli relay ──▶ backend.sock
   (JSON-RPC over ssh's stdin and stdout)                                  (starts agents-tray-backend --server)
```

## The tray's SSH configuration

`<data>/ssh/config`, 0600 in a 0700 folder, is the one description of every server for each `ssh` the tray starts
(`-F`): the relay now, the terminals and Mutagen later. The local backend writes it at its start and again whenever a
saved change alters the stored servers (it writes only when the text would change; a tray that has no servers and no
file yet gets none); a relay writes it first too, with its server in it. A server-mode backend, and a screenshot run,
write none.

- One `Host` entry per stored server, named `agents-tray-<machine id>`: `HostName`, `Port`, `User`, `IdentityFile` with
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
# Agents tray's SSH configuration: one Host entry per server it reaches. The tray writes this file again
# whenever its servers change, so edits here are lost. Your own configuration is included at the end, for
# every host, and never edited by the tray.

Host agents-tray-build
    HostName 203.0.113.10
    Port 22
    User agents-tray
    IdentityFile /home/user/.ssh/id_ed25519
    IdentitiesOnly yes
    UserKnownHostsFile /home/user/.local/share/AgentsTray/ssh/known_hosts ~/.ssh/known_hosts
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
ssh -F <data>/ssh/config -T -o BatchMode=yes agents-tray-<id> -- "exec '.local/lib/agents-tray/current/agents-tray-cli' 'relay'"
```

- ssh never asks anything (`BatchMode`): a host key that is not trusted, or a key the server refuses, fails at once.
  The remote command is one argument, each word quoted for the server's POSIX shell; it runs in the service user's
  home, so the path is relative to it.
- Then the hello ([README](README.md#hello)), client `agents-tray-backend over ssh`, within 30 s (the first start makes
  the server's database). The server's backend must speak this protocol and be of this build (`<Version>+<commit>`, the
  server part is updated with the tray); anything else fails.
- A failure is `machineUnavailable` with a `ServerConnectException` inside that names the problem, from ssh's exit code
  (255 for its own failures, 127 when the server's shell finds no command) and its messages: no ssh here, host key
  unknown, host key changed, authentication refused, unreachable, not installed, another protocol, another build, other.
- The channel is the C# client (`RemoteBackend`) over the ssh process instead of a pipe or a socket, without reconnecting
  by itself: the machine's `ServerConnection` watches it and makes a new one (at once after a loss, then after 1 s up to
  60 s while the server cannot be reached, every 5 min while it needs an update, at once after `machines.update`). To end
  it, the local side closes ssh's stdin: relay ends and ssh exits; an ssh that has not exited 3 s later is killed (the
  Windows client has been seen hanging there).
- The local backend keeps one such link per stored server from its first client's hello on, merges the server's data into
  its answers and routes calls about it there ([README](README.md#a-servers-data)).
- An agent on the server runs in a terminal here whose program is the local runner; its ssh is
  `ssh -F <config> -t -o ServerAliveInterval=5 -o ServerAliveCountMax=3 agents-tray-<id> -- "exec '.local/lib/agents-tray/current/agents-tray-cli' 'attach' …"`
  ([`attach`](#agents-tray-cli-attach), [runner.md](runner.md#a-servers-session)).
- A terminal for a server (a sign-in, `claude setup-token`, a CLI's install, switch or uninstall) is a second ssh of the
  same configuration: `ssh -F <config> -t agents-tray-<id> -- "cd <home> && exec env <variables> <program> <args>"`, the
  command being what the server's backend answered to `launch.*Command`
  ([methods.md](methods.md#terminals-on-a-server)).

## `agents-tray-cli relay`

```
agents-tray-cli relay
```

- Run on the server by ssh. Connects to the user's backend channel (`<data>/backend/backend.sock`); when nothing
  listens, starts `agents-tray-backend --server` from beside the CLI, with none of relay's stdin, stdout and stderr (they
  are the SSH channel, which the backend would otherwise hold open), and tries the channel every 100 ms for up to 20 s.
- Copies bytes both ways, each chunk flushed at once, until either side closes: the local side's end of ssh's input, or
  the backend closing the channel (it exited, or was stopped). Nothing is read or changed on the way.
- Its stdout carries the protocol and nothing else; its own lines go to `cli-*.log`. A failure (no backend could be
  started) is also one line on stderr, which ssh hands to the local side, and the exit code 1; else 0.
- The data folder is made 0700 before anything is written there, the log included.

## `agents-tray-cli attach`

```
agents-tray-cli attach <launch id> [--new --cwd <folder>] [--agent claude|codex|antigravity] [--account <id>]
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
- The tmux client runs without `TMUX` and, where the login has no UTF-8 locale, with `LANG=C.UTF-8` (a server tmux
  starts takes its environment from this client); a `TERM` the server has no terminfo description of becomes
  `xterm-256color`.
- Exit 0 when tmux returns (the session ended, or this terminal was detached), 1 for tmux's own failure. Only errors are
  printed (stderr); its log is `cli-*.log`. A session ends when its `run` ends; the tmux server ends with its last
  session.

## The server mode

```
agents-tray-backend --server [--cli <path>] [--instance <folder>]
```

Started by `relay`, never by a tray client. What differs from a desktop's backend:

| | Desktop | Server (`--server`) |
|---|---|---|
| Ends | 3 s after its last client, 30 s after the start when none came; runners do not count | the same, but a runner counts as company: it stays while a client or a runner is attached |
| SIGTERM, SIGINT | the process ends | a clean stop: connections let go, the socket removed, `backend: exiting (stopped)`, exit 0 |
| Start | channel, then the database | the database, then the channel: a client never meets a backend that cannot answer yet |
| Data folder | as the system makes it | 0700 before the log is opened (made, or narrowed) |
| Token key | the key ring (DPAPI, Keychain, Secret Service) | `<data>/token.key`, 64 hex digits, 0600 from its creation; a key file others may read is refused |
| OpenSSL missing (no `libssl.so.3`) | — | an error in the log at the start; token protection and downloads refuse as `unsupported` instead of aborting the process |
| Launch methods (`launch.*`: terminals, sign-ins, installs, switches, uninstalls, folders, launch apps, IDE helpers) | served | refused as `unsupported` before anything runs (a server has no desktop); what its terminals would run is answered (`launch.*Command`: absolute paths, its PATH, the Antigravity freeze) |
| PATH | as inherited | `~/.local/bin` first (the agents the tray installed win over a machine's own copies); the CLI named by its path through `current` |
| The agents' status lines | written by the installer | written by the backend at its start (Claude Code always, the Antigravity CLI when it is there), naming the CLI through `current`, where the block is free or the tray's already |
| Refused calls | not logged | each answered `BackendException` leaves a warning in `backend-*.log` (method, kind, message; never a secret) |
| The tray's SSH configuration | written | not written |

Sessions, history, subscriptions, settings, installs (scans, feeds, plans, freeze) and the runners' requests work as on a
desktop. A server-mode backend answers with no `machineId` for its own data, as any backend does for its own computer;
the local backend stamps the server's id on what it merges.

## The CLI's askpass question

While a server is set up with a password (the setup login, `docs/remote-agents/PLAN.md` decision 10), ssh asks the
tray's CLI for it:

- The local backend keeps the password in memory for the setup run (`RemoteService.Askpass`, an `AskpassTicket`), never
  on disk, never in a log; it is reachable by the ticket's random reference (256 bits, hex) until the ticket is
  disposed, 30 minutes at most.
- The ssh it starts (`RemoteService.PasswordCommand`) gets `SSH_ASKPASS=<the CLI itself>` (the Windows client starts no
  script), `SSH_ASKPASS_REQUIRE=force`, `AGENTS_TRAY_ASKPASS=<reference>` and `AGENTS_TRAY_INSTANCE=<the backend's
  channel folder>`, and on the command line `-o StrictHostKeyChecking=yes`, both known-hosts files, keep-alive
  (15 s × 3), `-o BatchMode=no -o PubkeyAuthentication=no -o PreferredAuthentications=password,keyboard-interactive
  -o NumberOfPasswordPrompts=1` (the password method first: its prompt is the client's own, the same on every server).
  A setup login with a key file or "as in my SSH configuration" (`RemoteService.KeyCommand`) gets no askpass variables:
  `-o BatchMode=yes`, the key with `-o IdentitiesOnly=yes` (or none: the user's configuration, which the tray's includes,
  and agent decide), password methods off; so does the service user before its machine is stored.
- ssh runs the CLI with the prompt as its only argument. With `AGENTS_TRAY_ASKPASS` set and no command of the CLI named,
  the CLI is the askpass helper (`askpass <prompt>`). It answers a login's password prompt only (`user@host's password:`,
  keyboard-interactive's `Password:`), never a key's passphrase, a host key question, a new password or a one-time
  code (a prompt with `one-time`, `verification` or the word `OTP`).
- It connects to the backend's channel (the folder from `AGENTS_TRAY_INSTANCE`, else the data folder's), says hello and
  asks `askpass.password` with `{"reference": string, "prompt": string}`; the result is the password (a string), or an
  `invalidArgument` error for a reference the backend does not hold. 10 s for the answer.
- It prints the password and a newline on stdout and exits 0; anything else (another prompt, no answer) prints nothing
  and exits 1, so ssh's login fails. Its log line names the prompt, never the password or the reference.
- A setup's root step is one ssh call whose command is a fixed wrapper (`Services/ServerSetup/Scripts/wrapper.sh`,
  as one `sh -c` argument with the script's size, SHA-256 and mode) and whose stdin is the password line and then the
  script (`RootWrapper`): the wrapper feeds the line to `sudo -k -S -p ''` only, the script's stdin is `/dev/null`, so
  the password is in no command line, file or environment on either side. Every step's output ends with
  `agents-tray-exit:<code>`, which `SshProcess.RunStreamingAsync` reads: the Windows client (9.5) now and then crashes at
  its exit once the session ended (0xC0000005, 0xC0000374) and loses the code it would have passed on. A step without
  that line lost its session; long steps run as jobs on the server, so the same step run again follows its job.

## Where the server part lives

On the server, everything belongs to the service user (`agents-tray`), relative to its home: the backend and the CLI in
`.local/lib/agents-tray/<build>/`, `current` linked to the one in use (what the relay's command runs); the data folder
`.local/share/AgentsTray/` (or under `XDG_DATA_HOME`). The package is `agents-tray-server-<version>-linux-<x64|arm64>.tar.gz`
(`scripts/package-linux-server.sh`: owner 0, the executables 0755, the rest 0644, whatever OS builds it): the
self-contained backend and CLI, no client, no IDE plugins. Setup sends it through ssh's stdin with its SHA-256, unpacks
it into `.local/lib/agents-tray/<build>/` (the tray's own build) and switches `current` (`upload.sh`).
