# Data flow

How data moves between the agents, the CLI, the backend and the clients, and what the app keeps outside the
repository. The parts in two pictures: [README.md](README.md); the wire: [the protocol](../protocol/README.md).

## What the agents write

```
claude --writes--> <config dir>/sessions/<pid>.json                 pid, sessionId, cwd, busy|idle, name, procStart
       --writes--> <config dir>/projects/<cwd-as-dashes>/<id>.jsonl  ai-title, usage, cwd
       --runs----> agents-toolkit-cli statusline (stdin: rate_limits, context_window, session_id)
                     --> <data>/status/<sessionId>.json
codex  --writes--> <CODEX_HOME>/sessions/YYYY/MM/DD/rollout-<time>-<threadId>.jsonl
                     session_meta (id, cwd), turn_context (model), token_count (usage, window, rate_limits),
                     item_completed UserMessage (prompts); session_index.jsonl (/rename names)
agy    --runs----> agents-toolkit-cli statusline --agent antigravity, through cmd /c | sh -c
                     (stdin: conversation, title, cwd, state, pending confirmation, context, quota)
                     --> <data>/antigravity/<conversationId>.json, with the agy ancestor's pid and --gemini_dir
```

The config dir is `~/.claude` for the main Claude subscription and `<data>/claude/<id>` for the others; `CODEX_HOME`
is `~/.codex` (or the user's own) and `<data>/codex/<id>`; `--gemini_dir` is agy's default and `<data>/agy/<id>`.

## Launching an agent

- **"New agent"** opens a terminal running `agents-toolkit-cli run [--cwd <folder>] [--agent …] [--account <id>]
  [--resume <id>] [--config <id>]`:
  - Windows: `wt.exe -w new new-tab -d <folder> <cli> run …`;
  - macOS: osascript, Terminal's "do script" with `printf '<clear>' && cd '<folder>' && exec '<cli>' 'run' …`;
  - Linux: `<terminal> [-e|--|…] <cli> run --cwd <folder> …`, no shell in between.
- **Another launch method**: a terminal of the scan (conhost, WezTerm, Alacritty; iTerm2, Ghostty, kitty) runs the
  same command. An IDE gets the folder from its launcher; its helper, attached to the backend's channel, receives
  `ide.open` and opens a terminal tab running `run --launch <id>`. A one-time pass in `<data>/ide/launches/<id>`
  keeps a tab the IDE restores from starting the agent again; a launch no helper takes in 3 minutes is dropped.
- **A server's subscription**: the folder's copy on the server first (a folder mapping), then the method runs
  `run --machine <id> --launch <id> --new --server-cwd <copy>`, which wraps `ssh -t … agents-toolkit-cli attach` there;
  `attach` runs the server's `run --server-launch` in the tray's tmux session ([runner.md](../protocol/runner.md)).
- **A session an agent asks for** (`launch.openSession`): the same launch with `--ticket <id>`; the runner that brings
  the ticket gets the prompt and pastes it. On a server `attach --new --detached` makes the tmux session, the server's
  part types the prompt, and a terminal here attaches ([open-session](../open-session/PLAN.md)).
- **`run`** asks the running backend for the launch's settings (`launch.settings`); with no backend, no answer within
  1 s or a backend without its database it reads them from the database. It drops inherited agent-session variables
  (Windows), finds the agent and starts it:
  - Claude: `CLAUDE_CODE_OAUTH_TOKEN` cleared, `AGENTS_TOOLKIT_ACCOUNT` set, `CLAUDE_CONFIG_DIR` for a folder
    subscription; a launch marker `launches/<claudePid>.json`;
  - Codex: `codex [resume <id>]` with `CODEX_HOME` for a folder subscription;
  - Antigravity: `agy [--conversation <id>]` with `--gemini_dir` and `SSH_CONNECTION` for a folder subscription;
  - a launch configuration's flags and variables, checked again; the install chosen in Installations.
- **While the agent runs**, `run` is its runner ([runner.md](../protocol/runner.md)): in a job object on Windows,
  attached to the backend (`runner.attach`, again every 2 s without one), answering `runner.focus`, `runner.stop`
  and `runner.type`.
  After a stop the backend asked for it exits 0; on macOS `runner.end` lets the backend close Terminal's window.
- **Focus and stop of an IDE launch** go to its helper (`ide.focus`, `ide.close`).

## Scans

- The client asks for a scan every 10 s, every 2 s while the card is open. Each installed agent is read by its own
  scanner: Claude's session files, process probe, transcripts, status records and launch markers; Codex's processes
  matched to rollouts in every Codex folder; Antigravity's status records and agy processes. Limits are added per
  subscription. With the card open, the recent sessions and folders come too.
- The history window reads every agent's finished sessions once on opening (up to 500 per agent) and filters in
  memory: hidden folders left out, pinned folders first, pages of 30.
- Recent puts pinned sessions first, in the places of others; a pin not among the newest shows what it remembers.
- Installations: every install is found at start (logged as "versions: …") and every 5 s while the page is shown;
  version lists come from the feeds, cached an hour. Install, switch and uninstall run in a terminal through
  `agents-toolkit-cli install | switch | uninstall`, which scans again and acts only on what it finds.

## Settings

- A change (card, menus, settings OK / Apply) is one unit of work: the mappers write the differences from the stored
  rows in one transaction, then the state changes and is published. A failed save leaves the state as it was.
- The database is encrypted as a whole (SQLite3 Multiple Ciphers, ChaCha20-Poly1305, a random 256-bit key). The first
  start makes it and its key; the plain `agents-tray.db` of 0.13.0 and before is copied into it, checked and deleted.
  The key is kept by Windows for the user (DPAPI, `settings.key`), in macOS's Keychain or Linux's Secret Service (item
  `AgentsToolkit` / `settings-key`), and in `settings.key` (0600) where there is no such store: a server, a session over ssh.
- Without its key the database is refused and left as it is: the backend runs on the defaults and saves nothing.
  `agents-toolkit-cli settings-export <file>` writes a plain copy.
- At start the database is migrated only when `user_version` is below the schema version; a damaged file is moved to
  `settings.db.corrupt-<time>` (a damaged plain one to `agents-tray.db.corrupt-<time>`). The 0.8.0 JSON files are
  imported once and renamed.

## Rules the scans follow

- **A session's subscription**: Claude: launch marker, else the status record's `AGENTS_TOOLKIT_ACCOUNT`, else main.
  Codex: the subscription whose folder is the process's `CODEX_HOME` (unreadable: main; a folder of
  no subscription: none). Antigravity: the folder in the status record or on the command line (none: main).
- **A Codex process and its thread**, within one Codex folder: `codex resume <id>` on the command line, else the
  newest process of the thread's folder started before the thread, else the newest thread written since the process
  started. No thread yet: a `codex-<pid>` row.
- **Title**: the user's session name, else the ai-title, else the last prompt's first line, else a derived name,
  else the folder.
- **Resume folder**: the transcript's first `cwd` (read from its first 2 MB), else its newest.
- **Context**: the status line when there is one, else an estimate from the transcript's last usage.
- **Alive**: Windows compares `procStart` with the process's start; macOS and Linux require the process to have
  started before the session.

## Files outside the repository

Never commit them and never reset them without asking. `<data>` is `%LOCALAPPDATA%\AgentsToolkit`,
`~/Library/Application Support/AgentsToolkit` or `~/.local/share/AgentsToolkit`.

| Path | Holds |
|---|---|
| `<data>/settings.key` | the database's key where a file keeps it (Windows: encrypted by DPAPI) |
| `<data>/settings.db` (+ `-wal`, `-shm`) | the settings and subscriptions (encrypted SQLite, `user_version` = the schema version). Rows about a server's subscriptions carry its `machine_id`; this computer's carry `local`. Servers keep name, address, port, user and identity file path, never a key or a password |
| `<data>/claude/<id>/`, `<data>/codex/<id>/`, `<data>/agy/<id>/` | a subscription's own agent folder: its sign-in, sessions, history and copied settings; deleted only when the subscription is removed with "delete folder" |
| `<data>/sync-backups/` | what a sync with the master replaced or removed; `toolkit-<yyyyMMdd-HHmmss>/<folder>/`: what a pass of the shared toolkit replaced or removed in each folder, kept 30 days |
| `<data>/status/`, `<data>/antigravity/`, `<data>/launches/` | status-line records (pruned after 14 days), launch markers |
| `<data>/logs/` | `app-`, `backend-` and `cli-yyyyMMdd.log`: a new file each day and at 1 MB, 7 of each kind kept; never tokens |
| `<data>/instance/`, `<data>/backend/` | the client's and the backend's lock and channel (a 0600 socket in a 0700 folder; on Windows a named pipe `\\.\pipe\AgentsToolkit-<16 hex>`, current user only) |
| `<data>/versions/` | version feeds (an hour), `--version` answers, downloads, replaced agy binaries (five kept) |
| `<data>/ide/launches/` | the IDE launches' one-time passes |
| `<data>/ssh/` | the tray's own `config` (a Host entry per server, then an Include of `~/.ssh/config`) and `known_hosts`, read by every ssh it starts with `-F`. The user's `~/.ssh` files are never written |
| `~/.ssh/id_ed25519_agents_toolkit` (`_2`…) + `.pub` | a key pair the tray made on request, under a name no file had |
| `<data>/install-id` | this install's id, which every server's install record names |
| `<data>/mutagen/` | Mutagen 0.18.1, downloaded on first use and checked against its SHA-256, with its own data folder (never `~/.mutagen`); its daemon runs as the backend's child while a mapping exists |
| `<data>/folders/` | a conflict's losing side moved aside (`aside/`, kept until removed by hand); `no-hooks/` for git |
| `refs/agents-tray/` in a mapped repository | a server's value of a diverged branch, and values a resolution replaced; removed on unmap |
| `<data>/bin/agents-toolkit-cli` | macOS: the CLI copied from the bundle at start, so terminals keep one path across updates |
| `<data>/config.json.imported`, `accounts.json.imported` | the 0.8.0 settings, never read again (rename back to return to 0.8.0) |
| the install's `server/` folder | the server part's two archives (x64, arm64) that setup sends to a server; written by the installers only |
| `~/.claude/settings.json`, `~/.gemini/antigravity-cli/settings.json` | the `statusLine` pointing at this CLI (backup `settings.json.bak-agents-toolkit-*`); Claude's `env.DISABLE_AUTOUPDATER` when frozen |
| Codex's `config.toml` and `app-server-daemon/settings.json` | the update check and the daemon's updater, when frozen |
| `AGY_CLI_DISABLE_AUTO_UPDATE` | the Antigravity freeze: HKCU\Environment, `~/.config/environment.d/agents-tray.conf` or a marked block in `~/.zprofile` |
| VS Code's extensions folder, a JetBrains IDE's plugins folder | the tray's IDE plugins, installed from Settings › Launch › Method |
| a Chrome or Edge profile `AgentsToolkit-<id>` | a browser profile the tray made for a subscription |
| `<data>/prompts/` | prompts too long for an agent's input, a file each, kept a week ([open-session](../open-session/PLAN.md)) |
| the agents' settings of a subscription that has a token | an MCP server named `agents-toolkit` (`agents-toolkit-cli mcp` with the token in `AGENTS_TOOLKIT_TOKEN`; Settings › Agents › MCP server), removed with the token; on a server in every subscription's settings, `mcp --server` without a token, while the computer that links it allows it. A copy between subscriptions leaves the entry out; one of the user's own under that name is left alone |
| `skills/agents-toolkit/SKILL.md` of a subscription whose token brings the skill | (Antigravity `config/skills/`) when and how to use that server; brought up to date with the app, removed with the token. A copy between subscriptions and the shared toolkit leave it out; a skill of the user's own under that name is left alone |
| `<data>/memory/` | the shared memory: the store's pinned build (`<version>/`, downloaded when shared memory is first turned on), its data (`data/`: the pages, the index, the token), its home (`home/`, kept empty), `servers.json` (the port and the key's id per server, never a key), `imports.json` (which notes of Claude Code were imported) and `writes.jsonl` (which agent, subscription and session wrote which version of a page) |
| the agents' settings of a connected subscription | the entries named `ai-memory`: an MCP server in `.claude.json`, Codex's `config.toml` and Antigravity's `mcp_config.json`, hooks in Claude's `settings.json`, Codex's `hooks.json` and Antigravity's `hooks.json`, and Antigravity's permission for the server's tools. Written while shared memory is on and the subscription is connected, removed otherwise; an entry of the user's own under that name is left alone |
| `<data>/toolkit/` | the shared toolkit ([docs/shared-toolkit](../shared-toolkit/PLAN.md)): `state.json` (the set's entries by kind and name with their hashes, and what each folder held at the last pass) and `items/` (each entry's value in a form no agent owns, by its hash); written only while the toolkit is on, kept when it is turned off. On a server: `owner`, the install id of the computer whose toolkit the server follows |
| `<data>/toolkit-history/` | the shared toolkit's history ([docs/toolkit-history](../toolkit-history/PLAN.md)): `records/<yyyyMMdd-HHmmss-fff-nnn>.json` (a change each: its cause, the entries with their values' hashes before and after, the folders it came from with their names then), `values/<sha256>.json` (each value once, MCP servers' variables and headers included in plain text, as the set and the agents' configs keep them) and `head.json` (each entry's value after the newest record). Records older than 30 days and the values no record names go at the backend's start; kept when the toolkit is turned off; Clear history removes it. Only on the computer that keeps the toolkit |
| `<data>/server-access.json` | what the user let each server have ([docs/server-access](../server-access/PLAN.md)): the last answer and what the running launches were given, names only, never a key |
| the agents' folders of a connected subscription | while the shared toolkit is on: skills (`skills/<name>/`, Antigravity `config/skills/`), rules (Claude's `rules/`, Antigravity's `config/rules/`, the marked block of Codex's `AGENTS.md`), subagents (Claude's `agents/`, Codex's `agents/*.toml`, Antigravity's `config/agents/`) and MCP servers (`mcpServers` of `.claude.json` and `mcp_config.json`, the `[mcp_servers.*]` tables of Codex's `config.toml`), each written in the agent's own form; the instructions files and the tray's own `ai-memory` server are never touched |
| on a server with shared memory | under the service user: the store's build and a data folder with the address and the server's own key (`~/.local/share/AgentsToolkit/memory/`), and `~/.ai-memory.toml` with a route per folder copy |
| on a set-up server | the service user `agents-toolkit` (its home holds the server part, the agents' CLIs, the tray's tmux and the folders' copies under `projects/`), the root helper and its sudoers rule, the install record `/var/lib/agents-toolkit-remote/install.json`, linger for the user. A full clean removes all of it and the packages the record names |
| login keychain (macOS) | the "Agents Toolkit Local Signing" identity of a source install; `deploy-macos.sh --remove-signing-identity` removes it |
| macOS TCC | the Automation grant for Terminal and iTerm2; `tccutil reset AppleEvents app.agentstoolkit.tray` forgets it |
