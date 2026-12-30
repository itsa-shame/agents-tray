# S4 and S5 findings for R6: Mutagen driven by the tray, and the history exchange

Measured 2026-12-11 for [the plan](../PLAN.md) (its rows S4 and S5). The scripts and raw logs of the runs are not kept in
the repository. Every row says where it was run.
"Measured" = seen in a run; "Inferred" = reasoned from Mutagen's source (v0.18.1) or from neighbouring measurements, not
run.

Systems:

| Name | What |
|---|---|
| Windows host | Windows 11, OpenSSH for Windows 9.5p2 (`System32\OpenSSH`), Git for Windows 2.56 (system `core.autocrlf=true`, as its installer sets it), git-lfs 3.8; Docker Desktop |
| Server container | `debian:12-slim` with `openssh-server`, git 2.39.5, the service user `agents-toolkit` with a throwaway key; port 22 published on 127.0.0.1 |
| Linux local side | a `debian:12-slim` container with `openssh-client`, on a Docker network with the server container |
| macOS local side | a Mac (arm64, macOS 26), Mutagen's darwin build and the product's sh shim in a temp folder, the server container reached through an ssh reverse tunnel |
| Mutagen | 0.18.1 (the latest release; February 2025), the official archives, each run with its own `MUTAGEN_DATA_DIRECTORY` in a scratch folder (never `~/.mutagen`, never a daemon of the account) |
| Shim | a measuring program put where `MUTAGEN_SSH_PATH` points, as `ssh(.exe)` and `scp(.exe)`: it logs what it gets, then runs the system's ssh with `-F <a tray-like configuration> -o BatchMode=yes` |
| Repositories | made up by a script: 300 text files in nested folders, a `.gitignore` (`bin/ obj/ *.log .env node_modules/`), ignored build output, a `.env`, `scripts/run.sh` committed as 100755; a CRLF variant; and a shallow clone (`--depth 1`) of a public open-source repository, django (7,138 files) |

---

## The release (measured)

`v0.18.1` is still the latest release (no newer tag, no pre-release after it). Each archive is `mutagen_<os>_<arch>_v0.18.1.tar.gz`
from `https://github.com/mutagen-io/mutagen/releases/download/v0.18.1/` and holds two files: the CLI (`mutagen`,
`mutagen.exe`; 13 – 14 MB) and `mutagen-agents.tar.gz` (97 MB: the agent for every platform; the CLI takes the
server's one out of it when it installs its agent). The six the tray needs, downloaded and checked against the release's
`SHA256SUMS` (all six `OK`):

| Archive | Bytes | SHA-256 |
|---|---|---|
| `mutagen_windows_amd64_v0.18.1.tar.gz` | 102,386,176 | `3e237e77f69959ed520a0f877330a431507bb0a85d9da7919764ba0c87b702c7` |
| `mutagen_windows_arm64_v0.18.1.tar.gz` | 101,881,128 | `9ac53447e46f019be9d37f49c00eeed8635966b885ed29ef06b3ff19afdee532` |
| `mutagen_darwin_amd64_v0.18.1.tar.gz` | 102,340,208 | `7d06f7d8fcfe90bc7e55cc834a2f2f20c2e0af9ea9bc35911fc4341ad56a9bbf` |
| `mutagen_darwin_arm64_v0.18.1.tar.gz` | 101,929,802 | `6f810416d9e5fc4fd5e18431146f8b3c5a2056ba5a24f76c1e66da86eb3257e2` |
| `mutagen_linux_amd64_v0.18.1.tar.gz` | 102,172,827 | `7735286c778cc438418209f24d03a64f3a0151c8065ef0fe079cfaf093af6f8f` |
| `mutagen_linux_arm64_v0.18.1.tar.gz` | 101,769,445 | `bcba735aebf8cbc11da9b3742118a665599ac697fa06bc5751cac8dcd540db8a` |

The product's installer against GitHub (R6, Windows host): the first attempt stalled at 86 of 97 MiB after about three
minutes (no bytes for a minute: a download problem); the next resumed from the part file with a range request and was
done in 1.4 s, the hash checked. GitHub's file host answers ranges (`206`).

## S4. Mutagen driven by a program

### What Mutagen gives its ssh (measured, Windows host; the source agrees)

`MUTAGEN_SSH_PATH` names a folder; Mutagen looks for `ssh` and `scp` there only (with `.exe` on Windows), else in its own
list (on Windows Git for Windows' and MSYS folders before `System32\OpenSSH`, so a user's Git ssh would win). With the
folder set it never looks elsewhere.

| Call | Arguments | Working folder |
|---|---|---|
| Every remote command | `-oConnectTimeout=5 -oServerAliveInterval=10 -oServerAliveCountMax=1 [-p <port>] [<user>@]<host> <command>` (one string) | the daemon's |
| The agent's copy | `-C -oConnectTimeout=5 -oServerAliveInterval=10 -oServerAliveCountMax=1 [-P <port>] <file name> [<user>@]<host>:<name>` | the folder of the extracted agent (the daemon's temp folder) |

The commands of a first connection, in order: `.mutagen/agents/0.18.1/mutagen-agent synchronizer --log-level=info`
(bash: "No such file or directory", exit 127), `uname -s -m`, the copy as `.mutagen-agent<uuid>`, `chmod +x
.mutagen-agent<uuid>` (when the local side is Windows), `./.mutagen-agent<uuid> install`, the agent again (its stdin and
stdout are the session's channel from then on). Its environment adds `SSH_ASKPASS=<mutagen>`, `SSH_ASKPASS_REQUIRE=force`,
`DISPLAY=mutagen`, `MUTAGEN_PROMPTER`, `LC_ALL=C` to the daemon's own; with `BatchMode=yes` ssh never asks.

What the exit code decides (source): 126 and 127, or "ommand not found" in stderr, after a failed handshake → install
the agent; any other code → "unable to handshake" and no install. `uname`, `chmod` and `install` fail Mutagen on any
non-zero code; the copy on scp's. So an ssh that loses the remote code (Windows' ssh.exe crashing at exit, S1b and R2)
would stop the agent's install.

The shim (measured): a program with stdin and stdout inherited by the real ssh (not copied) and only stderr read works
for the agent's channel. 240 runs of Windows' ssh.exe as Mutagen runs it (stdin the null device or a pipe, exit 0 and
127) kept every code in this run; the remote code is still taken from a marker line the shim appends to the remote
command on stderr (`<command>; printf 'agents-toolkit-exit:%d\n' "$?" >&2`), stripped before stderr reaches Mutagen. The
copy needs no `scp` program: `ssh … "cat > '<name>' && [ $(wc -c < '<name>') -eq <bytes> ]"` with the file on stdin,
the exit code reported the same way. A Windows `.exe` that is the tray's CLI: an application host in a subfolder whose
embedded application path is `..\agents-toolkit-cli.dll` (the SDK's `CreateAppHost` task with a relative path; measured
with a scratch program: the host in `sub\` ran the DLL one folder up, and its process name was the host's). On macOS and
Linux two sh scripts do it (`exec /usr/bin/ssh -F <config> -o BatchMode=yes "$@"`, the same for scp): ssh's own exit code
is reliable there (measured on the Linux side).

### The daemon (measured, Windows host)

| What | Seen |
|---|---|
| Own data folder | `MUTAGEN_DATA_DIRECTORY` holds `daemon/daemon.lock`, `daemon/daemon.sock` (on Windows a file naming a random named pipe, `\\.\pipe\mutagen-ipc-<uuid>`), `sessions/`, `forwarding/`; `~/.mutagen` was never made |
| Autostart | every CLI command starts a daemon when none answers (detached, with the calling process's environment), unless `MUTAGEN_DISABLE_AUTOSTART=1`; then the command fails after 0.5 s: "unable to connect to daemon: connection timed out (is the daemon running?)" |
| `daemon run` as a child | answers within 0.6 s; logs to its stdout (`[I]`, `[E]` lines per session); `daemon stop` ends it with 0 in 30 ms |
| A second daemon on the same folder | exits 1 at once: "unable to acquire daemon lock" |
| A crash (`kill`) | the lock and pipe files stay; the next `daemon run` starts at once (the lock is the OS's file lock); sessions resume by themselves |
| Two data folders | two daemons side by side, each with its own pipe and sessions |
| Idle with a watched tree | 30,000 files + 1 GB watched, 60 s idle: daemon 0.00 s CPU, 86 MB working set (two sessions); the server's agent 0 s CPU, 15 MB resident |

### State in machine form (measured; field names from the source)

`mutagen sync list --template '{{ json . }}' [<name>]` prints a JSON array of sessions: `identifier`, `name`, `labels`,
`creationTime`, `mode`, `ignore {paths, vcs}`, `paused`, `status`, `lastError`, `successfulCycles`, `conflicts` (`root`,
`alphaChanges` / `betaChanges`: `path`, `old` / `new` entries with `kind` (`file`, `directory`, `symlink`, `untracked`,
`problematic`, `phantom-directory`), `digest`, `executable`), `excludedConflicts`, and per endpoint (`alpha`, `beta`):
`protocol`, `host`, `path`, `connected`, `scanned`, `directories`, `files`, `symbolicLinks`, `totalFileSize`,
`scanProblems` / `transitionProblems` (`path`, `error`), `stagingProgress` (`path`, `receivedSize`, `expectedSize`,
`receivedFiles`, `expectedFiles`, `totalReceivedSize`). Statuses: `disconnected`, `halted-on-root-emptied`,
`halted-on-root-deletion`, `halted-on-root-type-change`, `connecting-alpha`, `connecting-beta`, `watching`, `scanning`,
`waiting-for-rescan`, `reconciling`, `staging-alpha`, `staging-beta`, `transitioning`, `saving`. Right after `create` the
counts are absent until the first scan. A first pass is done when `successfulCycles` ≥ 1; `sync flush <name>` waits for
a full cycle and returns (25 ms on an idle session).

### Creating, changing and ending sessions (measured)

| What | Seen |
|---|---|
| `create` with the agent's install | 10.3 s the first time on a server (copy 0.46 s, the rest 0.13 s a command); 0.2 – 0.4 s once the agent is there |
| Labels, names | `--label agents-toolkit-mapping=<id> --name <name>` kept and listed |
| `--ignore-vcs` | `.git` folders stay on their side; **a submodule's `.git` file was copied**, and git on the server then failed on everything ("not a git repository: lib/sub/../../.git/modules/lib/sub"). With an extra pattern `.git` (files and folders) the submodule's files arrive, its `.git` file stays local, and the server's `git status` is clean |
| Changing ignores | no edit command: `flush`, `terminate`, `create` again (0.3 s). The new session has no ancestor: what one side has the other gets; a file that differs on the two sides is a conflict. A pattern removed merged both sides' formerly ignored folders (`bin/` of each side ended up on both); a pattern added left each side's copy as it was |
| `pause` / `resume` | immediate; changes made meanwhile are taken up by the next cycle |
| A big first pass | 30,000 small files + one 1 GB file to the container: 178 s; `stagingProgress` while staging (`receivedFiles` 6,000 of 30,002 while the 1 GB file came in, `totalReceivedSize` growing) |

### Permissions, executable bits, symlinks (measured, Windows → Linux)

Files made from Windows arrive 0600, folders 0700 (Mutagen's portable defaults); a script made on Windows has no
executable bit there. `chmod +x` on the server is kept through later edits from Windows (0700 after an edit). A file made
executable on the server and edited from Windows keeps its bit. A relative symlink made on the server arrived on
Windows; an absolute one is a scan problem (`invalid symbolic link: target is absolute`) and stays on its side.
From macOS the same: new files arrive 0600, an executable one 0700, a file made 0755 on the server arrives 0700, a
relative symlink arrives as it is.

### Timings (measured; each "arrived" includes about 60 – 90 ms of `docker exec` polling)

| | Windows local side | Linux local side | macOS local side |
|---|---|---|---|
| New file here → there | median 98 ms (7 runs) | 184 – 194 ms (5 runs, over ssh polling) | median 82 ms (10 runs, 53 – 103) |
| New file there → here | median 127 ms; with a `flush` right after: 133 ms | 8.7 s for the first file in a new session's root (Mutagen's 10 s poll on a Linux side); a flush brings it at once | median 41 ms (10 runs; the first 9.6 s, the same poll) |

macOS (arm64, Mutagen's darwin build from the pinned archive, no quarantine attribute when not downloaded by a
browser, 105 MB unpacked) used the product's sh shim and reached the Debian container through a reverse tunnel: the
daemon answered 0.6 s after `daemon run`, `sync create` took 0.28 s (the agent already on the server), an idle `flush`
56 ms, 60 s idle 0 % CPU and 26 MB RSS, `daemon stop` 32 ms with no process left. The tunnel closed: `connecting-beta`
at once (a closed connection, not a silent one); back in about 4 s after the tunnel returned. A both-created conflict
was reported and resolved by moving this side's file aside, as on Windows.

### A lost connection and a server restart (measured, Windows local side)

| What | Session's report | Back |
|---|---|---|
| The server frozen 40 s (`docker pause`) | `connecting-beta`, `beta.connected` false, `lastError` "beta polling error: unable to receive poll response…" after 11.7 s | 12 s after the thaw |
| The agent killed on the server | `connecting-beta` at once | 0.3 s |
| The server restarted (`docker restart`) | `connecting-beta` | 14.9 s after the restart |
| The network cut 30 s | `connecting-beta` after 19.7 s; a file made here meanwhile | 5.3 s after the network was back; the file arrived |

The session resumes by itself every time; nothing has to be done by the program.

### Conflicts in two-way-safe (measured)

| Shape | Mutagen | Resolved by moving the losing side aside |
|---|---|---|
| Both edited | a conflict, `alphaChanges` / `betaChanges` with `old` and `new` digests | yes, at once |
| Both created | a conflict, `old` null on both | yes |
| File here, folder there | a conflict, `new.kind` `directory` on one side | yes |
| Edited here, deleted there (and the reverse) | **no conflict**: the edit wins, the deleted side gets the edited file back | — |

Moving the losing side's file aside (a rename into a backup folder on its own machine) and a `flush`: the conflict was
gone in the same cycle and the winner's content was on both sides.

## S5. The history exchange (measured, Windows host and the server container; a prototype of the exchange)

Each side keeps its `.git`; branches, tags and `HEAD` go by `git push` / `git fetch` over the shim (`GIT_SSH` = the shim,
`GIT_SSH_VARIANT=ssh`; git passes `-o SendEnv=GIT_PROTOCOL` as two words, which the shim must read as an option and its
value). Three states per ref: the value at the last exchange (base), here, there. One side changed → the other moves
(objects pushed into the server's `refs/agents-tray/in/<n>` or fetched into a hidden local namespace, then `update-ref
<ref> <new> <old>` with the old value as a guard, `reset --mixed` when it is the checked-out branch; the temporary refs
deleted). Both changed → diverged, nothing moves.

| Case | Seen |
|---|---|
| First exchange | a fresh `git init` on the server has an unborn `HEAD` → `master` (git 2.39 without `init.defaultBranch`): counted as no value, so the server takes `HEAD` from here. Push 0.34 s, the server's moves 0.7 s (each git through `docker exec`) |
| Executable bits | the server's `git status` showed ` M scripts/run.sh` (the file is 0600, git says 100755). `chmod u+x` on the files git records as 100755 that lack the bit: status clean, the script runs, and the bit survives later edits from Windows |
| A commit here, uncommitted work there | the server's branch moved; its uncommitted edit stayed and shows on both sides |
| A commit there, uncommitted work here | the local branch moved, `reset --mixed`; `git status` here lists only the local work in progress |
| A branch made and checked out here / a checkout there | `HEAD` and the branch moved to the other side; the files came with Mutagen; both statuses equal |
| An amend here (not a fast-forward), the server unchanged | the server's branch moved (the guard is the base) |
| Both commit at once | diverged: reported, nothing moved, both commits kept where they were |
| Staged changes here when a commit comes from there | the branch move resets the index: the staged new file became untracked (nothing lost) — the plan's note confirmed |
| Tags | made here, made there (annotated), deleted here: each reached the other side |
| A rebase open | `rebase-merge` in the git folder: the exchange waits (also `rebase-apply`, `MERGE_HEAD`, `CHERRY_PICK_HEAD`, `REVERT_HEAD`) |
| The race: a commit there and the exchange at once, no flush | the local status was already clean (Mutagen had brought the files within the exchange's 0.5 s); the exchange flushes first all the same |
| Hooks | `pre-receive`, `update`, `post-receive`, `reference-transaction` and `post-checkout` made executable on the server: none ran (`receive-pack` and every git of the exchange with `-c core.hooksPath=<empty>`) |
| CRLF working tree, server with `core.autocrlf=true` | status clean on both sides (but the exec bit, above); a commit made there of a CRLF file stored LF |
| CRLF switched to LF here (`core.autocrlf=false`, `core.eol=lf`, `git rm -r --cached .`, `reset --hard`) | the files have LF; both statuses clean |
| django, shallow, cloned on Windows | the clone had a CRLF working tree (Git for Windows' system `autocrlf=true`; `git ls-files --eol`: 4,550 `w/crlf`, 0.6 s to list); first pass 29.6 s, first push 1.35 s (12 MB pack; the server needs `receive.shallowUpdate=true`), the server shallow too. Without `autocrlf=true` there: 4,550 files listed as modified; with it: only the executable bits |
| Submodule | see S4: with `.git` ignored as a file too, the submodule's files arrive and the server's status is clean; its history is not exchanged (the superproject's gitlink is) |
| Linked worktree | mapped on its own it is a repository like any other: every branch of the shared repository and the worktree's `HEAD` went to the server |
| LFS | git-lfs here, none there: the LFS file reads as modified on the server (content against the pointer); the push sends no LFS objects (no hook runs) |
| Identity | the server's repository got `user.name` / `user.email` from the local repository's configuration: its commits carry the user's identity, as an agent's commits here do |
| `safe.directory` | not needed: the copy belongs to the service user, who runs every git there |

## What contradicts the plan, and what was taken instead

- **Decision 18, the ignore list.** Git's ignored paths now (`git ls-files --others --ignored --exclude-standard
  --directory`, each anchored) miss what git will ignore later: a build folder made after the mapping
  (`src/app2/bin/`) and a new `src/app2/.env` were copied to the server within a second; the listing also names whole
  folders whose files happen to be ignored now (`src/web/`), which would hide files added there later. The same session
  with git's rules translated to Mutagen's patterns (`bin/`, `.env`…) kept both here. Taken: the list given to Mutagen is
  git's ignore rules (every `.gitignore` of the folder, `info/exclude`, the user's `core.excludesFile`) translated to
  Mutagen's syntax (with the tracked files' exceptions below), then the mapping's own patterns; the review shows those
  rules and the paths git ignores now.
- **Git's rules hit tracked files** (found on the real machine with django in R6, not in S5's prototype): a rule ignores
  only untracked files, Mutagen's patterns every file, so django's tracked `tests/.coveragerc` (rule `tests/.coverage*`)
  stayed off the server and its status said ` D tests/.coveragerc`. Taken: after git's rules come exceptions for the
  tracked files a rule matches (`git ls-files --cached --ignored --exclude-standard`): `!/<file>`, and for a folder on
  the way that the rules ignore (`git check-ignore --no-index`) `!/<folder>/` then `/<folder>/*`, since Mutagen, like
  git, does not look inside an ignored folder (checked on the Mac: `!/bin/keep.txt` alone did not bring back
  `bin/keep.txt` under `bin/`; `!/tests/.coveragerc` alone did).
- **Decision 17**: `--ignore-vcs` is not enough (a submodule's `.git` file): the pattern `.git` is always added.
- Nothing else: Mutagen two-way-safe, the download with a pinned hash, the own data folder, the ssh through the tray's
  configuration, three states per ref and no automatic merge all held.

## Not measured

- A laptop's sleep, an IDE open on a watched tree; on macOS a silent drop (only a closed tunnel was tried there).
- A real network: the server was a container on 127.0.0.1 (the VM run of the stage measures the product's path again).
- Windows' ssh.exe crashing at exit under Mutagen: it did not crash in these runs; the marker stays (S1b, R2 saw it).
