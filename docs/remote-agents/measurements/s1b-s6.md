# S1b / S6 findings for R3: elevation over SSH without a terminal, askpass, relay, sessions after logout, installers

Measured 2026-12-10 for [the plan](../PLAN.md) (its rows S1b and S6). The scripts and raw logs of the runs are not kept
in the repository. Every row says where it was run.
"Measured" = seen in a run; "Inferred" = reasoned from sources or from neighbouring measurements, not run.

Systems:

| Name | What |
|---|---|
| Windows client | Windows 11, OpenSSH for Windows 9.5p2 (`System32\OpenSSH\ssh.exe`, LibreSSL 3.8.2), driven by a throwaway .NET 10 launcher (`Process`, stdio redirected, no window) |
| Linux client | OpenSSH 10.2p1 (Ubuntu 26.04 container, and the Ubuntu 26.04 VM) |
| deb12 / deb13 | containers debian:12-slim (OpenSSH 9.2, sudo 1.9.13p3, util-linux 2.38.1) / debian:13-slim (OpenSSH 10.0p2, sudo 1.9.16p2, util-linux 2.41.5) |
| u2204 / u2404 / u2604 | containers ubuntu:22.04 (OpenSSH 8.9p1, sudo 1.9.9) / 24.04 (9.6p1, sudo 1.9.15p5) / 26.04 (10.2p1; package `sudo` = classic sudo 1.9.17p2 as `sudo.ws` via alternatives; after `apt-get install sudo-rs`, `/usr/bin/sudo` = sudo-rs 0.2.13) |
| VM | Ubuntu 26.04.1 desktop with logind/systemd 259, sudo-rs 0.2.13 as `sudo` (classic as `sudo.ws`), OpenSSH 10.2p1, `KbdInteractiveAuthentication no`, address 192.0.2.3 here |

All containers have `Defaults use_pty` in `/etc/sudoers` (Debian and Ubuntu alike). Containers have no logind: part C was
measured on the Ubuntu VM only; **Debian was not measured on a real systemd/logind system.**

---

## A. Password to `sudo` through ssh with no terminal

### A1. `sudo -S -p ''` with the password as the first stdin line

| What was run | Result | Where |
|---|---|---|
| `printf '%s\n' "$PW" \| ssh -T u@h "sudo -S -p '' id -u"` | PASS, `0`, nothing on stderr (sudo-rs: one empty line on stderr) | deb12, deb13, u2204, u2404, u2604 (classic and sudo-rs), VM |
| same without `-p ''` | prompt on **stderr**, no newline: classic `[sudo] password for <user>: `, sudo-rs `[sudo: authenticate] Password: ` | same |
| stdin = password line + script, `sudo -S -p '' sh -s` | PASS: sudo consumed exactly one line; all script lines ran (4/4, and 2000/2000 lines) | all, classic and sudo-rs |
| stdin = password line + 270,177 bytes, `sudo -S -p '' sh -c 'wc -c'` | PASS: 270177 bytes arrived | all, classic and sudo-rs |
| sudo-rs accepts `-p ''` | yes (`-p, --prompt` in `sudo-rs --help`) | u2604, VM |

### A2. Failure modes (exact stderr, exit code)

Lines shown as they appear on stderr (`␤` = an empty line). Exit code is sudo's, through `ssh -T` from the Linux client.

| Case | classic sudo (all five OSes) | sudo-rs 0.2.13 | Exit |
|---|---|---|---|
| Wrong password, stdin = that line + script lines | `Sorry, try again.` ×2, `sudo: 3 incorrect password attempts` — **script lines were eaten as password attempts** (5 s) | `␤ sudo: Authentication failed, try again.` ×2, `␤ sudo: maximum 3 incorrect authentication attempts` | 1 |
| Wrong password, stdin = one line then EOF | `Sorry, try again.` `␤` `sudo: no password was provided` `sudo: 1 incorrect password attempt` (2–2.7 s) | `␤` `sudo: Authentication failed, try again.` `␤` `sudo: Authentication required but not attempted` (2 s) | 1 |
| Empty stdin | `␤` `sudo: no password was provided` `sudo: a password is required` | `␤` `sudo: Authentication required but not attempted` | 1 |
| `sudo -n true`, password needed | `sudo: a password is required` | `sudo: interactive authentication is required` | 1 |
| NOPASSWD rule, stdin = password line + script, `sudo -S sh -s` | **the password line is run as a command**: `sh: 1: <password>: not found` on stderr, then the script runs | same | 0 |
| Valid timestamp (`sudo -S -v; sudo -S sh -s` in one shell) | the second sudo asked again and read line 2 (see A3 d: the timestamp is keyed to the parent process) | same | 0 |
| Not in sudoers, right password | `<user> is not in the sudoers file.` (u2204: `<user> is not in the sudoers file.  This incident will be reported.`) | `sudo: I'm sorry <user>. I'm afraid I can't do that` | 1 |
| Not in sudoers, wrong password | the wrong-password texts (the password is checked first) | `sudo: I'm sorry <user>. I'm afraid I can't do that` (no password asked) | 1 |
| Not in sudoers, `sudo -n true` | `sudo: a password is required` (indistinguishable from a sudo user) | `sudo: I'm sorry <user>. I'm afraid I can't do that` | 1 |
| sudo not installed | login shell bash: `bash: line 1: sudo: command not found`; under `sh -c`: `sh: 1: sudo: not found` | — | 127 |
| `Defaults requiretty` | `sudo: sorry, you must have a tty to run sudo` (also for NOPASSWD and `-n`) | not supported: `/etc/sudoers.d/<file>:1:10: unknown setting: 'requiretty'` + 2 lines on stderr, **the command runs** | 1 / 0 |
| `Defaults use_pty` and `!use_pty` | no effect without a terminal: the command's stdin is the pipe (`not a tty`, `pipe:[…]`) | same | 0 |
| `Defaults lecture=always` | 9-line lecture on stderr (`We trust you have received the usual lecture…`, `For security reasons, the password you type will not be visible.`) before the password read; only when a password is asked; command runs | accepted silently, no lecture | 0 |
| `sudo -k -S -p '' cmd` | asks every time, ignores a cached timestamp, PASS | same | 0 |

Seen live on the VM (sudo-rs), in a helper script of this run: `{ printf '%s\n' "$PW"; printf 'user:pass\n'; } | sudo -S chpasswd`
right after another `sudo -S` in the same script → the timestamp was valid, sudo read nothing, and `chpasswd` received
the sudo password as its first line (`chpasswd: line 1: missing new password`). With `sudo -k` this cannot happen.

### A3. Delivery designs compared

| Design | Measured behaviour | Verdict |
|---|---|---|
| (a) password + script on one stdin, `sudo -S -p '' sh -s` | works when a password is asked; with NOPASSWD or a valid timestamp the password line is executed and echoed in an error message; a wrong password eats script lines | rejected |
| (b) script as one argument, `sudo -S -p '' sh -c '<script>'`, stdin = password | works; with NOPASSWD the password stays on the command's stdin (`cat` printed it) unless the script starts with `exec </dev/null` (then nothing). Limits (inferred): Windows command line 32,767 chars for all of ssh's arguments; Linux 128 KiB for one argument | only for tiny scripts |
| (c) upload (`cat > file`) in one ssh call, then `sudo -S -p '' sh file` with stdin = password only | works on all | works, but two password logins (two askpass round trips, two auth log entries, two chances of the Windows crash) |
| (d) validate first (`sudo -S -p '' -v`), run in a later call | **the timestamp does not carry over** to the next ssh call: classic `sudo: a password is required`, sudo-rs `sudo: interactive authentication is required`. Within one call it holds only when both sudo processes have the same parent: `sudo -v; sudo -n id; echo` works, `sudo -v; sudo -n cmd` as the last command does not (bash execs the last command, so its parent differs) | rejected as a mechanism |
| **(f) one ssh call: stdin = password line + script bytes; a fixed wrapper as the one command argument reads exactly one line and exactly N bytes, checks SHA-256, then elevates with the password fed only to sudo** | PASS in every case below | **recommended** |

Design (f), the wrapper as measured (965 chars as sent):

```sh
umask 077
n=$1 h=$2
d=$(mktemp -d) || { echo "agents-toolkit-exit:90"; exit 90; }
trap 'rc=$?; rm -rf "$d"; echo "agents-toolkit-exit:$rc"' EXIT
IFS= read -r pw || { echo "agents-toolkit: no password line" >&2; exit 91; }
head -c "$n" > "$d/setup.sh"
[ "$(sha256sum < "$d/setup.sh" | cut -d' ' -f1)" = "$h" ] || { echo "agents-toolkit: script damaged in transit" >&2; exit 92; }
if [ "$(id -u)" -eq 0 ]; then
  echo "agents-toolkit-elevation: root"
  pw=; sh "$d/setup.sh" </dev/null
elif ! command -v sudo >/dev/null 2>&1; then
  echo "agents-toolkit: no sudo" >&2; exit 93
elif sudo -n true 2>/dev/null; then
  echo "agents-toolkit-elevation: sudo-nopasswd"
  pw=; sudo -n sh "$d/setup.sh" </dev/null
else
  echo "agents-toolkit-elevation: sudo-password"
  printf '%s\n' "$pw" | sudo -k -S -p '' sh -c 'exec sh "$1" </dev/null' agents-toolkit-setup "$d/setup.sh"
fi
```

Sent as `exec sh -c '<wrapper, POSIX-quoted>' agents-toolkit-wrapper <N> <sha256>`; stdin = `<password>\n` + the script's N
bytes (UTF-8, LF). For a root login the first line is ignored (an empty line is fine).

| What was run (design f) | Result | Where |
|---|---|---|
| sudo user with password | PASS: `agents-toolkit-elevation: sudo-password`, script as uid 0, script's stdin `/dev/null`, 0 bytes readable, `agents-toolkit-exit:0` | Windows client → deb12, deb13, u2204, u2404, u2604 (sudo-rs); Linux client → the five + VM (sudo-rs); Windows → VM (sudo-rs) |
| NOPASSWD user | PASS: `sudo-nopasswd`, exit 0 | the five, Windows and Linux clients |
| root login (password through askpass) | PASS: `root`, exit 0 | the five + deb12 without sudo, Windows client |
| user not in sudoers | marker `sudo-password`, no script output, `agents-toolkit-exit:1` + the A2 text | the five, both clients |
| wrong sudo password | no script output, `agents-toolkit-exit:1` + the A2 one-line-then-EOF text (2.2–3.9 s) | the five + VM, both clients |
| script exits 7 | `agents-toolkit-exit:7` | the five, Windows client |
| server without sudo, non-root login | `agents-toolkit: no sudo`, `agents-toolkit-exit:93` | deb12 without sudo, Windows client |
| hash mismatch | `agents-toolkit: script damaged in transit`, exit 92 | the five, Linux client |
| 30 KB and 300 KB scripts | PASS (hash checked) | Windows client → the five, Windows → VM (30 KB) |

The marker `agents-toolkit-elevation: …` on stdout says which path ran; a setup script's own first line (e.g. `setup: start`)
says whether sudo let it run; sudo's exit code 1 alone cannot be told from the script's own 1 without that.

### A4. Special-character password, visibility

| What was run | Result | Where |
|---|---|---|
| Password `<token> a b'c"d\e$f!g Пароль` (space, both quotes, backslash, `$`, `!`, Cyrillic) set with `chpasswd`, used for the ssh login (askpass) and for sudo (stdin) | PASS | Windows client (askpass .exe writing UTF-8 bytes, as the repo's `AskpassCommand` does) and Linux client → the five |
| During a 4 s script: every `/proc/*/cmdline` and `/proc/*/environ` on the server searched for a token of that password, as root with ptrace rights | **no process carries it** (the wrapper's argv is the fixed wrapper text; sudo's argv is `sudo -S -p  sh -c exec sh "$1" </dev/null agents-toolkit-setup /tmp/tmp.XXXX/setup.sh`) | deb13, u2604 (sudo-rs); deb12 without ptrace rights showed the same argv |

Inferred: the password lives only in the wrapper shell's memory (`pw`, not exported) and in the pipe to sudo.

### A5. `su -c` with root's password, no terminal (util-linux su)

| What was run | Result | Where |
|---|---|---|
| `printf '%s\n' "$ROOTPW" \| ssh -T u@h "su -c 'id -u'"` (and `su - root -c`) | PASS, `0`; prompt `Password: ` on stderr | deb12, deb13 (no sudo) |
| password line + more lines, `su -c 'cat'` | su consumed exactly one line; the rest reached the command (also when the rest arrived 1 s later) | deb13 |
| wrong password / empty stdin | `Password: su: Authentication failure`, exit 1 (3–3.8 s / 1.1 s) | deb12, deb13 |

So a no-sudo server can be set up with root's password through `su -c` and the same one-line-then-script stdin shape (it
needs root's password, a second field in the form). Not built into the wrapper above.

### A6. Windows `ssh.exe` and stdin

Launcher writes N random bytes to `StandardInput.BaseStream` (no BOM), then closes stdin (or keeps it open); remote
`cat | sha256sum; echo done` (or `head -c N | sha256sum; echo done`); deb13 container on the same host; 10 runs per size.

| Size | Data arrived whole | Remote finished | ssh.exe exit 0 / 0xC0000374 / 0xC0000005 | Hangs | Time |
|---|---|---|---|---|---|
| 0 (control) | 10/10 | 10/10 | 1 / 7 / 2 | 0 | 0.8–1.4 s |
| 1 KB | 20/20 | 20/20 | 3 / 12 / 5 | 0 | 0.29–2.5 s |
| 16 KB | 20/20 | 20/20 | 0 / 14 / 6 | 0 | 0.8–1.4 s |
| 64 KB | 20/20 | 20/20 | 3 / 16 / 1 | 0 | 0.29–1.5 s |
| 256 KB | 20/20 | 20/20 | 4 / 13 / 3 | 0 | 0.31–0.88 s |
| 1 MB | 20/20 | 20/20 | 1 / 17 / 2 | 0 | 0.39–1.1 s |

(20 = 10 with stdin closed after writing + `cat`, 10 with stdin kept open until ssh exits + `head -c N`.)

- **Stdin delivery is reliable up to 1 MB** (110/110 runs whole); EOF always arrived in these runs; no hang.
- **ssh.exe's exit code is not**: it crashed at exit in 98 of 110 runs, independent of size and of when stdin closed; every
  run printed `close - IO is still pending on closed socket. read:1, write:1, io:<address>` on stderr. In the
  end-to-end runs (A3): 63 of 82 crashed. Keep reading the exit code in-band (`agents-toolkit-exit:N`).
- Design (f) reads exactly N bytes (`head -c`), so it does not depend on EOF arriving at all.
- Observed once: a long (≈20 s) helper session from this Windows host to the VM ended early and the remote script
  stopped with it (no exit code captured); runs started detached on the server (`setsid`, log file) were not affected.
  Inferred: long install steps should not depend on one Windows ssh session staying up.

### A7. Prompts handed to the askpass helper

Helper: a logging `.exe` on Windows (a script is never started there, S1), a `#!/bin/sh` script on Linux (**confirmed: a
script works on Linux**, OpenSSH 10.2p1). In every case: exactly one argument (the prompt), `SSH_ASKPASS_PROMPT` unset,
`DISPLAY` not needed with `SSH_ASKPASS_REQUIRE=force`.

| Situation | Prompt (Windows 9.5p2 / Linux 10.2p1 identical unless noted) | `AskpassPrompts.IsPassword` | Outcome |
|---|---|---|---|
| password method | `<user>@<host>'s password: ` | answers | correct |
| keyboard-interactive (PAM) | `(<user>@<host>) Password: ` | answers | correct |
| same, sshd started with `LANG=ru_RU.UTF-8` and PAM translations installed (deb13) | still `(<user>@<host>) Password: ` | answers | sshd did not localize the PAM prompt |
| expired password, keyboard-interactive | `(<user>@<host>) You are required to change your password immediately (administrator enforced).⏎Changing password for <user>.⏎Current password: ` | **answers** (with the login password, which is what it asks) | harmless |
| then | `(<user>@<host>) New password: `, `(<user>@<host>) Retype new password: `, `(<user>@<host>) No password has been supplied.⏎New password: ` (3 rounds) | refuses | correct; ssh then falls back to the password method, the login is accepted and fails: stderr `WARNING: Your password has expired.` `Password change required but no TTY available.`, exit 1 |
| expired password, password method only | `<user>@<host>'s password: ` | answers | same stderr, exit 1 |
| wrong password, both methods allowed | `(<user>@<host>) Password: ` then `<user>@<host>'s password: ` | answers both | **two failed authentications per connection** despite `NumberOfPasswordPrompts=1` (it is per method); `<user>@<host>: Permission denied (publickey,password,keyboard-interactive).`, exit 255 |
| key with a passphrase | `Enter passphrase for key '<path>': ` | refuses | correct; `Permission denied (publickey,password).`, 255 |
| unknown host key with `StrictHostKeyChecking=ask` | `The authenticity of host '[127.0.0.1]:22213 ([127.0.0.1]:22213)' can't be established.⏎ED25519 key fingerprint is SHA256:<fp>.⏎This key is not known by any other names.⏎Are you sure you want to continue connecting (yes/no/[fingerprint])? ` (Linux 10.2: `…key fingerprint is: SHA256:<fp>⏎…`, no final dot) | refuses | correct; `Host key verification failed.`, 255. Never reached with the tray's `StrictHostKeyChecking=yes` |
| changed host key | no prompt | — | `WARNING: REMOTE HOST IDENTIFICATION HAS CHANGED!` block, `Host key for [127.0.0.1]:22213 has changed and you have requested strict checking.`, `Host key verification failed.`, 255 |
| Linux, `SSH_ASKPASS_REQUIRE=prefer` | helper used only with `DISPLAY` or `WAYLAND_DISPLAY` set (`WAYLAND_DISPLAY` alone suffices); without either: not called, `Permission denied`, 255 | — | use `force` |
| Linux, no `SSH_ASKPASS_REQUIRE`, no display | not called, `Permission denied (publickey,password).`, 255 | — | |

Not measured (inferred from OpenSSH and PAM sources): `Enter PIN for <type> key <path>: ` (FIDO; refused — correct),
`Confirm user presence for key …` (`SSH_ASKPASS_PROMPT=none`, a notice), agent confirmations (`SSH_ASKPASS_PROMPT=confirm`),
OTP modules: `Verification code: ` (refused — correct), `One-time password (OATH) for '<user>': ` (contains "password":
**would be answered wrongly** with the account password, one failed OTP attempt). A server PAM prompt without the word
"password" (e.g. `Passcode:`) would be refused; the client-generated password-method prompt then still works when the
server allows `PasswordAuthentication`.

---

## B. Askpass and the relay with Linux as the local side (VM)

### B1. Askpass, local side Linux (`user` → throwaway password account on `localhost`, no terminal)

| What was run | Result |
|---|---|
| `SSH_ASKPASS=<script> SSH_ASKPASS_REQUIRE=force`, no `DISPLAY`/`WAYLAND_DISPLAY`, ssh started without a terminal | PASS (helper called once, login, command ran) |
| same under `setsid -w` | PASS |
| same with `DISPLAY=:0 WAYLAND_DISPLAY=wayland-0` | PASS |
| `prefer` without a display / with `WAYLAND_DISPLAY` only | not called, exit 255 / PASS |
| no `SSH_ASKPASS_REQUIRE`, no display | not called, exit 255 |
| wrong password | helper called once, `Permission denied (publickey,password).`, 255 |
| design (f) through askpass against sudo-rs, right / wrong sudo password | PASS / exit 1 with the sudo-rs text |

OpenSSH 10.2p1 (Ubuntu 26.04).

### B2. Relay through a tray-shaped config (`user` → `agents-toolkit@localhost`)

Account `agents-toolkit` did not exist and was created for this (then removed). Server package unpacked under
`~agents-toolkit/.local/lib/agents-toolkit/agents-toolkit-server-0.10.0-linux-x64`, `current` linked. Config as in the R2 sample
(Host `agents-toolkit-s1b`, `IdentityFile`, `IdentitiesOnly yes`, `UserKnownHostsFile <temp> ~/.ssh/known_hosts`,
`StrictHostKeyChecking yes`, ServerAlive, `Include ~/.ssh/config`); the missing `~/.ssh/known_hosts` and
`~/.ssh/config` of the local user were no problem.

| What was run | Result |
|---|---|
| First relay attempt | **FAIL: `bash: line 1: …/current/agents-toolkit-cli: Permission denied`** — the archive built on Windows has no executable bits (`-rw-r--r--` for `agents-toolkit-backend`, `agents-toolkit-cli`, `createdump`) and carries the build machine's user name and numeric id as file owner. Inferred exit code 126 |
| After `chmod 755 agents-toolkit-backend agents-toolkit-cli createdump` | relay started the backend |
| `hello` (protocol 3, no build) | answer in 2.15 s (first start, database created), 1.0–1.3 s afterwards; `protocol=3`, `build=0.10.0+ea8f066…`, `info.dataDir=/home/agents-toolkit/.local/share/AgentsToolkit` |
| `sessions.scan` | 42–51 ms, keys `detailed, installed, now, recent, recentFolders, sessions, signedIn, usage` |
| Linux `ssh` exit code when stdin closes | **0**, 0.02 s after the close, stderr empty (3 of 3 runs) |
| Backend exit after the connection closed | **3.26 s and 3.27 s** after the close (connection held 5 s and 40 s; log `backend: exiting (no clients)` 3.1 s after `disconnected`). **Surprise:** a connection that closed 0.13 s after the hello left the backend running until **30.06 s after its start** (the no-client start timeout), not 3 s |
| Data folder | `AgentsToolkit` 0700, `backend/` 0700, `backend.sock` 0600; inside: db 0644, `logs/` 0775, `backend.lock` 0664 (Ubuntu's umask 002); unreachable for others through the 0700 folder |
| Backend's cgroup | the relay's login session (`session-N.scope`); after it exited, the session ended and the user manager stopped |

---

## C. Sessions that outlive the login (VM, Ubuntu 26.04, systemd 259; no linger unless stated)

`KillUserProcesses=no` (`busctl … KillUserProcesses` → `b false`), `UserStopDelayUSec` 10 s, logind `CanReload=yes`.

| What was run | Result |
|---|---|
| As `agents-toolkit` over ssh (no terminal): three tmux servers with a counting loop: `-L at-s1b` (socket `/tmp/tmux-1002/at-s1b`), `-S /run/user/1002/at-s1b.sock`, and `systemd-run --user --scope tmux -L …` (cgroup `user@1002.service/app.slice/…`); the first two in the ssh session's `session-N.scope` | started |
| Log out of every session, wait 3.5 min | **all three alive and counting** (218 s → 221 s); user `State=closing`, `user@1002.service` active, **`/run/user/1002` kept** (a session with processes left is "closing", not gone) |
| Log in again | `tmux ls` shows all three; a client attached through a pty (`script`) and detached. The first try, with the `TERM=dumb` an `ssh -T` session has, attached no client; with `TERM=xterm-256color` it worked (R5's `ssh -t` passes the local `TERM`) |
| All tmux servers stopped, nothing of the user left | user gone (`not logged in or lingering`), `user@1002` inactive, **`/run/user/1002` removed** within 15 s |
| Backend started by relay | lives in the relay's session scope; exited by its own rule (B2); nothing killed it early, nothing kept it |
| **`KillUserProcesses=yes` for this user only** (logind drop-in `KillOnlyUsers=agents-toolkit`, `systemctl reload systemd-logind`), no linger, log out, 30 s | session-scope tmux **killed at logout** (loop stopped at 3); `systemd-run --user --scope` tmux killed ~10 s later with the user manager (loop stopped at 13); `/run/user/1002` removed |
| same **with `loginctl enable-linger`** | session-scope tmux **killed**; `systemd-run --user --scope` tmux **survived** (counting, attachable after re-login); `State=lingering`, user manager kept |
| Cleanup | drop-in removed, logind reloaded (`b false` again), `disable-linger`, `/var/lib/systemd/linger` empty |

Recommendation for the socket: under the service user's data folder, e.g. `tmux -S ~/.local/share/AgentsToolkit/tmux/<name>`
(0700): `/run/user/<uid>` disappears when nothing of the user runs (measured), `/tmp/tmux-<uid>` is subject to
`systemd-tmpfiles` age cleaning (inferred, not waited for). Debian on a real logind system: **not measured** (its
default is also `KillUserProcesses=no`: inferred from the package build options).

---

## D. The agents' installers as the service user, no terminal (VM)

Commands exactly as the tray uses on Linux (`InstallPlans.OwnInstaller`), run as
`exec sh -c 'timeout 900 sh -c "<cmd>"; echo agents-toolkit-exit:$?'` over `ssh -T` (BatchMode, key) as `agents-toolkit`:

| Agent | Command | Exit / time | Landed | Size | `--version` (absolute path) | Dotfiles |
|---|---|---|---|---|---|---|
| Claude Code | `curl -fsSL https://claude.ai/install.sh \| bash` | 0 / 33.4 s | `~/.local/bin/claude` → `~/.local/share/claude/versions/2.1.341`; also `~/.claude`, `~/.claude.json`, `~/.npm` | 287 MB | `2.1.341 (Claude Code)` | none changed (prints a PATH hint) |
| Codex | `curl -fsSL https://chatgpt.com/codex/install.sh \| sh` | 0 / 9.6 s | `~/.local/bin/codex` → `~/.codex/packages/standalone/current/bin/codex` (musl build; with `codex-resources/bwrap`, `codex-path/rg`) | 467 MB | `codex-cli 0.175.0` | PATH block appended to `~/.bashrc` |
| Antigravity | `curl -fsSL https://antigravity.google/cli/install.sh \| bash` | 0 / 5.7 s | `~/.local/bin/agy` | 313 MB | `1.5.28` | `export PATH=…` appended to `~/.profile` |

Home grew from 91 MB (the server package) to 1,156 MB. All three ran headless with no prompt (Codex's "Start Codex now?"
is skipped without `/dev/tty`; `CODEX_NON_INTERACTIVE=1` also skips it under a terminal — from its script). None needs
node, npm or unzip. From the scripts: curl or wget, bash (Claude, Antigravity), sh, tar + gzip (Codex, Antigravity),
sha256sum / sha512sum, mktemp, awk, sed; jq and zstd are optional for Claude's. Claude's script refuses to run as root
under sudo from another user (`SUDO_USER` set).

PATH for a non-interactive ssh command (login shell bash, `TERM=dumb`):

| Form | claude | codex | agy |
|---|---|---|---|
| `ssh host claude --version` (PATH = `/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin:/usr/games:/usr/local/games:/snap/bin`) | `bash: line 1: claude: command not found` | **ran the VM's system-wide npm copy** `/usr/local/bin/codex` (0.172.0) | not found |
| `ssh host 'bash -lc "… --version"'` (`~/.profile` puts `~/.local/bin` first) | 2.1.341 | 0.175.0 | 1.5.28 |
| `sh -c 'command -v …'` | not found | `/usr/local/bin/codex` | not found |
| `$HOME/.local/bin/<agent> --version` | 2.1.341 | 0.175.0 | 1.5.28 |

Ubuntu's `~/.bashrc` returns early for non-interactive shells, so Codex's PATH block there has no effect over ssh.

| Sandbox check (as `agents-toolkit`) | Result |
|---|---|
| `bwrap --ro-bind / / true` | rc 0 (bubblewrap 0.11.1; `kernel.apparmor_restrict_unprivileged_userns = 1`; profile `bwrap-userns-restrict` present) |
| `bwrap … --unshare-user --unshare-pid --unshare-net --die-with-parent true` | rc 0 |
| `codex sandbox -- sh -c '…'` (this version has no `linux` subcommand and no `--full-auto` for it), no sign-in | PASS: runs; writes to `$HOME` and `/tmp` fail (`Read-only file system`), network blocked, `NoNewPrivs: 1`, `Seccomp: 2`. It ran the **system** `bwrap` (process list: `bwrap --as-pid-1 --new-session --die-with-parent --ro-bind / / … --unshare-user …` then `codex-linux-sandbox`) |
| Left behind in `/tmp` after the account was deleted | `/tmp/codex-daemon-<uid>`, `/tmp/codex-bwrap-synthetic-mount-targets-<uid>` (owned by the deleted uid) |

### The plan's package list (step 5), fresh base images, as root without a terminal

`DEBIAN_FRONTEND=noninteractive apt-get -y -q --no-install-recommends -o DPkg::Lock::Timeout=300 install tmux git bubblewrap ca-certificates curl procps <libssl>`
after `apt-get update`:

| OS | libssl | Added packages / time | Versions (tmux, git, bwrap, curl) |
|---|---|---|---|
| Debian 12 slim | `libssl3` (not installed before) | 35 / 165 s | 3.3a, 2.39.5, 0.8.0, 7.88.1 |
| Debian 13 slim | `libssl3t64` (already present) | 44 / 55 s | 3.5a, 2.47.3, 0.12.0, 8.14.1 |
| Ubuntu 22.04 | `libssl3` (present) | 26 / 21 s | 3.2a, 2.34.1, 0.6.1, 7.81.0 |
| Ubuntu 24.04 | `libssl3t64` (present) | 31 / 17 s | 3.4, 2.43.0, 0.9.0, 8.5.0 |
| Ubuntu 26.04 | `libssl3t64` (present) | 41 / 62 s | 3.6, 2.53.0, 0.11.1, 8.18.0 |

- `apt-get install libssl3` on Debian 13, Ubuntu 24.04 and 26.04 selects `libssl3t64` (simulation: `Inst libssl3t64 …`), so
  **the one name `libssl3` works on all five**.
- After the list every image had bash, tar, gzip, sha256sum, sha512sum, mktemp, curl, ps, tmux, git, bwrap, script,
  flock; no wget, unzip, xz, zstd, jq (none needed). `tmux-256color` terminfo present on all five; locales only `C`,
  `C.utf8`, `POSIX`.
- **Transient `Hash Sum mismatch`** from the Ubuntu archive on this network: `apt-get update` failed on the first try for
  24.04, 26.04 and 22.04 (index files), once even on a `.deb` during install (22.04, exit 100); a plain retry after a few
  seconds succeeded every time.
- On the VM, `apt-get install tmux` with the same flags added `libevent-core-2.1-7t64` + `tmux` in 6 s (no lock wait).

---

## Recommendations for R3

### Elevation protocol

One ssh call per root step, password login through askpass, design (f) above. The wrapper decides:

1. **Root login** (`id -u` = 0): run the script directly, `</dev/null`. The password line is read and dropped.
2. **Passwordless sudo** (`sudo -n true` succeeds): `sudo -n sh <script> </dev/null`.
3. **Sudo with a password**: `printf '%s\n' "$pw" | sudo -k -S -p '' sh -c 'exec sh "$1" </dev/null' agents-toolkit-setup <script>`.
   `-k`: sudo always reads the line, even with a valid timestamp; `exec </dev/null`: nothing the script runs can read a
   leftover password line; `-p ''`: no prompt text (sudo-rs still prints one empty line on stderr — ignore it).
4. **No sudo** (exit 93): tell the user to use a root login or install sudo. Possible later: `su -c` with root's password
   (A5) in the same shape.
5. **Refused**: no script output and exit 1; classify from stderr:
   `is not in the sudoers file` / `I'm sorry … I'm afraid I can't do that` → not allowed;
   `incorrect password attempt` / `Authentication failed` / `no password was provided` / `Authentication required but not attempted` → wrong password;
   `you must have a tty to run sudo` → requiretty (offer a root login).
   Ignore the lecture and `unknown setting` lines.

Use the same wrapper with a one-line script (`id -u`) as the probe of step 3 of the plan: it proves the password and the
rights before anything is installed (classic sudo cannot tell "not in sudoers" from "needs a password" with `-n` alone).

### Script delivery

- stdin = `<password>\n` + the script (UTF-8, LF); the command line = the fixed wrapper + byte count + SHA-256. Reads
  exactly N bytes: no dependence on stdin EOF. Exit code in-band (`agents-toolkit-exit:N` printed by the wrapper's EXIT
  trap; `RemoteExit.Read` already parses it). `SshProcess.RunAsync` needs a variant that writes this payload first;
  closing stdin after the write or keeping it open both worked.
- Never put the password in the command line, the script, a file or the environment (measured: not in any process's argv
  or environ on the server).
- Long steps: consider running the root script detached on the server (`setsid`, log + status file) and following it, so a
  Windows ssh session that ends early does not stop an install halfway (observed once).

### Prompt handling (askpass)

- `AskpassPrompts` is right for every prompt seen; it also answers `Current password:` of an expired account (harmless).
  Consider refusing prompts containing `one-time`, `OTP` or `verification` as well (inferred risk).
- Prefer `PreferredAuthentications=password,keyboard-interactive`: the first prompt is then the client's own
  `<user>@<host>'s password: `, the same on every server (both orders measured to work).
- Map ssh stderr: `Permission denied (` → authentication refused (255); `Password change required but no TTY available` /
  `Your password has expired` → expired password (exit 1, ask the user to change it in a terminal); `Host key verification
  failed.` / `REMOTE HOST IDENTIFICATION HAS CHANGED` → host key.
- A wrong password costs two failed authentications per connection when both methods are allowed (fail2ban).

### Packages and apt

- List: `tmux git bubblewrap ca-certificates curl procps libssl3` (`libssl3` resolves to `libssl3t64` where needed), plus
  **`sudo` when it is missing** (decision 12's sudoers rule needs it; a root-login Debian has none). Not needed: node,
  unzip, wget. `bubblewrap` stays: Codex's sandbox used the system `bwrap`.
- `export DEBIAN_FRONTEND=noninteractive`; `apt-get -y -q --no-install-recommends -o DPkg::Lock::Timeout=300 install …`;
  `apt-get update` first (slim images have no lists); retry update and install 3–5 times with a pause on `Hash Sum
  mismatch` / `Failed to fetch`. Inferred: `NEEDRESTART_MODE=a` for Ubuntu servers with needrestart.

### Server part files

- After unpacking, `chmod 755` the backend, the CLI and `createdump` (the Windows-built archive has no executable bits);
  the packaging script should also write numeric owner 0 (`--owner=0 --group=0 --numeric-owner`) and the modes.
- Create the service user with `useradd -m -s /bin/bash agents-toolkit` (Ubuntu 26.04's `useradd` default shell is
  `/bin/sh`; home mode 0750 from `HOME_MODE`).
- Install the agents as the service user in a separate ssh call with the user's key (measured path), not under sudo.

### PATH

Start agents by absolute path (`$HOME/.local/bin/<agent>`) or set `PATH=$HOME/.local/bin:$PATH` in the tmux session's
environment. A plain ssh command does not see `~/.local/bin`, and a system-wide copy can shadow it.

### tmux socket and linger

- Socket: `tmux -S ~/.local/share/AgentsToolkit/tmux/<name>` (0700 folder), not `/run/user/<uid>` and not `/tmp`.
- On Debian/Ubuntu defaults (`KillUserProcesses=no`) sessions survive the last logout without linger (measured, Ubuntu).
- To survive an admin's `KillUserProcesses=yes` too: setup runs `loginctl enable-linger agents-toolkit` (root), and R5 starts
  the tmux server with `systemd-run --user --scope --quiet tmux …` (only that combination survived). Clean runs
  `loginctl disable-linger`. Inferred: with `KillUserProcesses=yes` a relay-started backend in the session scope is killed
  when that ssh session ends; R5's backend kept by a runner needs the same treatment.

### Clean

`loginctl terminate-user agents-toolkit` before `userdel -r`; also remove `/tmp/codex-daemon-<uid>`,
`/tmp/codex-bwrap-synthetic-mount-targets-<uid>`, `/tmp/tmux-<uid>`. The installers' dotfile edits live in the
service user's home and go with it.

---

## Not measured

macOS as the local side; Debian on a real logind system (C); OpenSSH for Windows 10.x (only 9.5p2 here); the win11 VM
(not needed); FIDO PIN, OTP and agent-confirm prompts; Codex's sandbox without system bubblewrap (it ships its own);
`systemd-run --user` on a minimal Debian server without `dbus-user-session`; installers under `ssh -t`; arm64; sign-ins
(out of scope); needrestart; `systemd-tmpfiles` cleaning a tmux socket in `/tmp`.
