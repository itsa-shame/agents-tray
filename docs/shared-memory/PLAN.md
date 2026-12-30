# Shared memory for every subscription and agent, and skills and rules across agent kinds

Two changes that meet in Settings › Subscriptions.

**Shared memory.** Each agent keeps its own memory in its subscription's folder: Claude Code's auto memory is
"machine-local" by its documentation, Codex's memories are off by default and generated per `CODEX_HOME`, the
Antigravity CLI has rules and a manual `/learn` but no memory across conversations. This plan gives all of them one
store on the local computer, [ai-memory](https://github.com/akitaonrails/ai-memory) (MIT): Markdown pages in a
git-versioned wiki, a SQLite index with FTS5, an MCP server and lifecycle hooks for the three agents. An agent on a
server reaches the same store through the tray's SSH link and only while that link is up; since 2026-12-30 also only
while a session runs there that the user let have the memory ([server-access](../server-access/PLAN.md)).

**Skills and rules across agent kinds.** The sync with a master copies items between subscriptions of one agent.
This plan adds a copy between agents of different kinds (Claude Code, Codex, Antigravity), with the conversions
their formats need.

Nothing here is implemented. The checks in [Measured](#measured) were run from a temporary folder and left nothing
installed.

## Decisions

### Shared memory

| # | Decision | Why |
|---|----------|-----|
| 1 | The store is an ai-memory server on the local computer, in `<data>/memory/` (`bin/`, `data/`), started by the backend as its child and stopped with it, bound to a loopback port the tray picks, protected by the bearer token its `init` makes. | A ready-made store that needs no model key by default; one writer per data folder is its own rule. Mutagen's daemon already lives the same way. |
| 2 | ai-memory is downloaded when shared memory is first enabled: a pinned version from its GitHub release, checked against the release's SHA-256. It is never in the tray's packages. A server's build (Linux x64 or arm64) is downloaded here too and uploaded over ssh. | The Windows archive is 30 MB (an 81 MB executable); packages stay as they are, and a server needs no access to GitHub. The same path as Mutagen. |
| 3 | The tray never runs `ai-memory setup`. It runs `init`, `serve`, and the installers with an explicit `--config-file`, always with `--data-dir` and `AI_MEMORY_HOME` pointing into `<data>/memory/`. | `setup` adds a PATH entry, a logon entry under `HKCU\…\Run` and wires every agent it detects in the home folder. The tray owns the lifecycle and writes only into subscription folders. |
| 4 | Settings › Agents › Memory has one switch, off at first: enabling it downloads and starts the store. Every subscription has **Connect to common memory**, on by default (`accounts.shared_memory`, a schema change). | One place to turn the feature on; a subscription whose sessions must stay out of the store is unticked on its own. |
| 5 | Connected means the tray keeps its own entries in the subscription's folder, as it keeps the status line: an MCP entry that runs `ai-memory mcp-bridge` over stdio, the lifecycle hooks, and for Antigravity the permission `mcp(ai-memory/*)`. Unticking removes them. A sync with the master puts them back or leaves them out by the target's own flag. | The stdio bridge stays alive while the store is away and answers again on the same process when it returns (measured), so an agent's MCP never goes to "failed". Antigravity's print mode denies an MCP tool without the permission (measured). |
| 6 | Codex's hooks are not trusted on the user's behalf: Codex asks once per folder (`/hooks`), and the tray says so where the option is ticked. The runner never passes `--dangerously-bypass-hook-trust`. | That flag lifts the review from every hook of the folder, the user's own included. |
| 7 | A server reaches the store through a reverse forward on the relay's ssh: `-R 127.0.0.1:<server port>:127.0.0.1:<store port>`, on the relay's command line only. No forward, no memory: the bridge answers an error within seconds, hooks queue their events on the server and deliver them when the link is back. | The relay is the one connection the tray keeps per server; the terminals' ssh must not try the same forward. A loopback port needs no change on the server; a Unix socket left by a lost connection blocks the next forward (measured). |
| 8 | A server gets a key of its own (`aim_…`, one ai-memory user per machine), kept in the service user's memory folder with mode 0600 as the `auth-token` and `auth-header` files the hooks read, and revoked when the machine is removed or cleaned. The root token stays on the local computer. | Hooks do not read the token from the environment (measured: 401, events stay queued). A key per server can be revoked alone. |
| 9 | A folder and its copy on a server are one project: for each copy the tray writes a route in the service user's home marker (`.ai-memory.toml`). The repository gets no file. | The copy has no git remote, so ai-memory would name it by its folder, `<slug>-<8 hex digits>` (measured: a second project appeared). |
| 10 | Full-text search only at first: embeddings and every model-backed feature of ai-memory (consolidation, bootstrap) are off in the tray's configuration. | The default configuration turned a local embedding model on by itself in the trial; a second download and its memory are a later, separate option. No feature may need a key. |
| 11 | The agents' own memories stay as they are: not disabled, not copied between folders. An import of Claude Code's memory files is a manual action with a preview on Settings › Memory, per project and per type; the files stay where they are. | Old notes are point-in-time; importing all of them would feed stale facts to every agent. |
| 12 | The server's build of ai-memory is the local one's version, updated with it. | One pinned version per tray release; hooks and MCP entries are written by that version's installers. |

### Skills and rules across agent kinds

| # | Decision | Why |
|---|----------|-----|
| T1 | Settings › Subscriptions gets **Copy to another agent…** for the selected subscription: the target is a subscription of another kind on the same machine. Items: skills, rules, instructions (unticked). | The master sync stays what it is, a mirror inside one kind. |
| T2 | The copy adds what the target lacks and replaces what has the same name, after a preview; nothing of the target's own is removed. Replaced entries go to `<data>/sync-backups/` first. | Each agent has skills and rules of its own that the other kind never had. |
| T3 | A skill is copied as its folder, unchanged. The preview notes what the target will not honour: Claude Code's own frontmatter keys (`allowed-tools`, `context`, `hooks`, `paths`…), its `` !`command` `` injection and `$ARGUMENTS`, Codex's `agents/openai.yaml`. Skills synced from claude.ai, `.trash` and `.system` stay out, as in the master sync. | All three read the Agent Skills format (`SKILL.md` with `name` and `description`); rewriting a skill's body would guess at its meaning. |
| T4 | Rules are converted: Claude Code `rules/*.md` and Antigravity `config/rules/*.md` map file to file (no `paths` ↔ `trigger: always_on`, `paths` ↔ `trigger: glob`); into Codex they become one block between markers in `AGENTS.md`, a section per rule, a scoped rule with its globs written out. Codex's `rules/` folder is its command approval policy and is not part of this. | Codex has no rule files, only `AGENTS.md`. |
| T5 | The preview warns about limits before anything is written: 24,000 bytes per Antigravity rule file, the size Codex reads of `AGENTS.md`. | A rule cut off silently is worse than one not copied. |
| T7 | The Add subscription window asks what the new folder starts with: skills, rules and MCP servers, from any number of existing subscriptions of the machine, of any kind, ticked one by one. The sources are applied in the order listed; where two carry an entry of the same name the first one's is kept, and the preview says so. MCP servers are a portable item too (Claude Code's `mcpServers`, Codex's `[mcp_servers]`, Antigravity's `mcp_config.json`): a stdio server as command, arguments and variables, a remote one as its address and headers. The tray's own entries are never copied. The window's copy from the master stays above that list: it carries what has no form another agent reads (settings, agents, commands, output styles), and an entry the folder has from the master is kept when a source carries one of the same name. | A new subscription rarely starts empty, and what it needs may live under another agent. |
| T6 | Core gets `Services/Subscriptions/Transfer/`: each agent hands out its portable items (skills and rules read into, and written from, neutral models), so no service branches on the agent's kind. API: `subscriptions.transferPreview`, `subscriptions.transfer`, and their `machine.*` calls for a server's subscriptions. | The layering of AGENTS.md; a server's subscriptions are copied on the server. |

## Measured

On a Windows 11 host (OpenSSH for Windows 9.5p2) with ai-memory 3.7.5, Claude Code 2.1.348, Codex 0.172.0 and the
Antigravity CLI 1.5.18; the server side was an Ubuntu 26.04 container and an Ubuntu 26.04 VM (OpenSSH 10.2).
Every agent ran one prompt from a temporary project with one-off settings; no agent's own configuration was changed.

| Check | Result |
|---|---|
| Native Windows build | runs; `--data-dir` and `AI_MEMORY_HOME` keep everything in one folder; `init` writes the token there |
| Server | `serve --transport http --bind 127.0.0.1:<port>`; `/healthz` open, `/mcp` answers 401 without the token |
| Storage | a page is Markdown with frontmatter (`kind`, `tags`, `tier`) under `wiki/<workspace>/<project>/`; the index is `db/memory.sqlite` |
| Bridge while the store is down | the process stays; a call fails in 2 s; after the store returns the same process answers in 6 ms |
| Hooks while the store is down | exit 0 (0.04 s; session start 4 s); events queue locally and arrive once the store is back |
| Claude Code, Codex, Antigravity on Windows | each called `memory_query` and its hooks were captured; Antigravity needed `permissions.allow: ["mcp(ai-memory/*)"]` |
| `ssh -R` to a loopback port | client commands, the bridge and hooks on the server reached the store |
| `ssh -R` to a Unix socket | works once; the next forward fails while the old socket file is there (`StreamLocalBindUnlink no`) |
| Token on the server | client commands take `AI_MEMORY_AUTH_TOKEN`; hooks need the `auth-token` / `auth-header` files in their data folder |
| Project of a server copy | a folder `demo-0a1b2c3d` became its own project beside `demo` |
| Codex on the Ubuntu VM through the forward | hooks ran, `memory_query` returned the page, nothing left queued |
| Windows ssh at exit | crashed after the session ended (0xC0000374, 0xC0000005) with complete output, as `docs/traps.md` describes |

| A key per machine | `user add-human --username <name> --json`, then `api-key add --username <name> --label <label> --json` answers `credential.id` and the `token` (`aim_…`, shown once); `api-key revoke <id> --yes`. `init` makes the pepper the keys need |
| A data folder that holds only `server_url` and the machine's key (`auth-token`, `auth-header`) | hooks are delivered (none refused), the bridge answers `memory_query` and `memory_write_page`. After the key is revoked the bridge answers an error and a hook's event stays queued. `status` and `write-page` are root-only (403): a server does not need them |
| Routes in the home marker (Linux build, in a container) | `$HOME/.ai-memory.toml` with `[routes.path."~/projects/<copy>"]`, `route_workspace`, `route_project` is found for the folder and below, with `~/` and with an absolute path; a folder without a route keeps its own name |
| The name of a local folder without a marker | no `upstream` or `origin` remote (none, another name, a local path): the folder's name as it is. Else the remote's identity `host/path` in lower case without scheme, user, port and `.git`, and the project is the path with `-` for `/` (`github.com/acme/api` → `acme-api`, `gitlab.example.com/group/sub/repo` → `group-sub-repo`); `upstream` before `origin`. `hook --check-capture` prints that identity without contacting the store |
| `write-page` as the import calls it | `--workspace default --project <name> --path imported/claude/<file>.md --kind rule\|fact --tag … --tag … --title … --body -` with the text on its input: written, the project made on first use, and `search --project <name>` finds the text; a second call with the same path replaces the page, and each write is a checkpoint of the wiki's git history. Without a running store it fails (`Error: writing page via server`, then the causes, numbered) |

Not measured: Claude Code and Antigravity on a server with a real sign-in (the VM's Claude sign-in had expired);
macOS.

## Stages

| Stage | What | Done when |
|---|---|---|
| M1 | The store on the local computer: download and checksum, `init`, the backend starts and stops it, a port and a configuration without models, Settings › Memory (enable, state, size), the state in the snapshot; a stand-in for ai-memory in the e2e sandbox. Windows client. | Enabling starts the store and a restart of the tray brings it back; disabling stops it; unit and e2e tests. |
| M2 | **Connect to common memory** per subscription: the flag and its migration, the three agents' entries written by the tray's own editors, put back after a sync, removed when unticked, the Codex review hint, in the Add subscription window too. | A session of each agent in a connected subscription reads and writes the store; an unticked one has no entry left. |
| T | Skills and rules across agent kinds (T1–T6): Core with tests, API and the machine contract, the Windows client's dialog with the preview. | A skill and a rule go Claude Code → Codex → Antigravity and back on test folders; replaced entries are in the backup. |
| M3 | Servers: upload of the build, a key per machine, the forward on the relay, the routes for copies, delivery of queued events after a reconnect, the state on Settings › Machines, clean and remove. | The Docker remote tests and one run on a real server: an agent there queries the store, the link is cut and restored, queued events arrive. |
| M4 | Import of Claude Code's memory files: preview by project and type, pages written with their kind and, in their text, the files' dates. | An imported project's notes are found by another agent's query; a second import changes nothing. |
| M7 | Import of every agent's own memory through one interface: Codex's generated memories and Antigravity's knowledge items beside Claude Code's notes. | The readers' tests, and MEM-08 on the three OSes. |
| M5 | macOS and Linux clients for M1, M2, T and M4, each built and tested on its target. | The shared e2e specs pass on the three OSes. |
| M6 | README, AGENTS.md, `docs/protocol`, `docs/architecture` (the sentence "no port is opened on either side" becomes loopback only), the three manual test plans, CHANGELOG. | — |

## State of the stages

**M1: done on Windows but for its end-to-end run.**

- Core `Services/Memory`: `MemoryRelease` (3.7.5 with the five archives' sizes and digests), `MemoryInstaller` (zip and
  tar.gz, whole, inside the version's folder), `MemoryConfigFile` and `MemorySetup` (the store's own `init`, then
  `bind`, `embedding_provider = "none"`, `backfill_on_start = false` as top-level keys), `MemoryServer`,
  `MemoryStore`. The download is `IO/PartFileDownload`, which Mutagen's uses too.
- The setting is `AppConfig.SharedMemory` (`general_settings.shared_memory`, schema 10).
- Backend `Memory/`: `MemoryHost` (runs the store while the setting is on, from the first client; three restarts five
  seconds apart), `MemoryApi`, `memory.info`, `memory.setEnabled`, `memory.changed`. The protocol stays 4: additions.
- The page is Settings › **Agents** › Memory on Windows (`Components/Memory`), fed by `memory.changed`.
- Tests: Core, Persistence, Backend, Protocol, the Windows client and the sandbox; `RealMemoryStoreTests` runs the real
  build when `AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES` names a folder with the pinned archive (passed on Windows).
- The e2e stand-in is the sandbox emulator as `ai-memory` (`test.use({ memoryStore: true })`); the cases are
  `docs/testing/windows/13-shared-memory.md` (MEM-01 to MEM-04), the specs `e2e/specs/13-shared-memory`.
- The end-to-end run passed on Windows (MEM-01, MEM-02, MEM-03, SET-10), and the page was looked at in a screenshot
  run. On macOS 26 (arm64) Core's memory tests pass too, `RealMemoryStoreTests` with the pinned macOS build: the
  unsigned program installs, starts, answers and stops there.
- Found on the way: the store keeps a lock file with its holder's process id (`data/.serve.lock.holder`), which a
  later stage can use to end a store left by a backend that was killed on macOS or Linux (on Windows a job ends it).

**M2: done on Windows.** The end-to-end run passed (MEM-05 with the stand-in store and the agents' stand-ins), and so
did a live check with the real store and the three real agents on Windows, each on a scratch folder the tray's code
had connected: Claude Code 2.1.348, Codex 0.172.0 (stdio bridge; `SessionStart`, `UserPromptSubmit`, `PreToolUse`,
`PostToolUse` and `Stop` ran through PowerShell) and the Antigravity CLI 1.5.18 (`--gemini_dir`; the permission let
the tool call through) each called `memory_query` and had their hooks captured.

- `Account.SharedMemory` (`accounts.shared_memory`, schema 11, true for the rows of before);
  `subscriptions.setSharedMemory` and `machine.subscriptions.setSharedMemory` (a server keeps its switch; its entries
  come with M3).
- The entries are written by the tray itself, not by the store's installers (decision 5 as first written named them):
  the installers take no folder to remove from, keep a backup beside every file they change, and their
  `uninstall` works on the agents they find in the home folder. Core `Services/Memory/Connection`: one editor per
  file (`ClaudeMemoryEntries`, `CodexMemoryEntries` and `CodexMemoryConfig`, `AgyMemoryEntries`), with the events and
  time limits ai-memory 3.7.5 writes. An entry is the tray's when its program is under `<data>/memory`, so another
  version's are replaced and a user's own ai-memory is never touched (`Foreign`, logged).
- No address and no token is in an agent's file: the bridge and the hooks get `--data-dir` and read both there. Codex
  gets the stdio bridge too, not the HTTP entry the store's installer writes.
- `MemoryConnections` reconciles every folder of this computer's subscriptions: at the backend's first client, once
  the build is in place, after a copy between folders, and whenever the switch, a subscription's own switch or the
  list of subscriptions changes. A folder that is not there (an agent never used) is left alone.
- Windows: the switch is under the Subscriptions table (**Connect to common memory**), with a line that says when
  nothing is written yet and, for Codex, that its hooks wait for `/hooks`.
- The switch is in a new subscription's form too (the Add subscription window, which the settings' "+" opens), ticked
  at first: `subscriptions.addWithFolder` takes `sharedMemory`.
- Not done: a mark for a folder that is `Foreign`; the Antigravity hook line for a data folder with a space
  (`call "…"`, not tried live).

**T: done on Windows.** The end-to-end run passed (SUB-47, SUB-48, with the other cases of the subscriptions area),
and the unit tests carry a skill, a rule, an MCP server and the instructions Claude Code → Codex → Antigravity →
Claude Code and compare what comes back.

- Core `Services/Subscriptions/Transfer`: an agent hands out a store per kind (`IAgent.Portable`): skills
  (`SkillFolderStore`), rules (`RuleFilesStore` with Claude Code's and Antigravity's frontmatter, `CodexRulesStore`
  for the block in `AGENTS.md`), MCP servers (`JsonServersStore`, `CodexServersStore` over the `[mcp_servers.*]`
  tables) and the instructions (`InstructionsStore`). `SubscriptionTransfer` plans and applies; it knows no agent.
- An entry read from an agent's folder keeps its own text beside the neutral form, so a copy between two folders of
  one agent (a new subscription's sources) loses nothing.
- `config.toml` is read by a reader of its own (`TomlLite`: keys, one-line strings, arrays, inline tables) and
  changed by whole tables, line by line; no TOML library came in. A server's table it does not understand (a string
  over several lines) is an error that names the server.
- Codex's rules are parts between marker lines inside one block of `AGENTS.md`; a person's text around the block is
  never changed, and the instructions' copy leaves the block (and a server's notes block) where it is.
- Settled here: an Antigravity rule is always written with a `trigger` (a workspace rule without one is discarded,
  and the global folder is not documented to differ); Codex reads 32 KiB of its instructions
  (`project_doc_max_bytes`), so the preview marks the rule from which `AGENTS.md` would be longer.
- An MCP server named `ai-memory` is never copied, the person's own included: the name is the shared memory's in
  every connected folder. A skill the target's account syncs from claude.ai is not replaced by one of the same
  name (`protected` in the report).
- API: `subscriptions.transferPreview`, `subscriptions.transfer`, `sources` and `sharedMemory` on
  `subscriptions.addWithFolder`, and the same three in the machine contract (a server copies among its own
  subscriptions).
- Windows: **Copy to another agent…** on the Subscriptions toolbar opens a form (since docs/settings-sheets/PLAN.md a sheet: the target, the
  kinds, the changes with what the target agent will not honour of each, Copy); a new subscription's form lists the
  machine's subscriptions as sources with what the ticked ones would copy.
- Checked live on Windows with Codex 0.172.0, the Antigravity CLI 1.5.32 and Claude Code, on scratch folders the
  transfer wrote from a Claude Code folder (a skill, a rule, a rule for some files, `CLAUDE.md`, a stdio MCP server).
  Codex answered with the markers of both rules from the block in `AGENTS.md`, of the instructions and of the skill
  in `skills/`, and called the server's tool. Antigravity answered with the markers of the rule in `config/rules`,
  of `GEMINI.md` and of the skill in `config/skills`, and called the server's tool from `config/mcp_config.json`.
  Claude Code's `mcp list` connected to both servers of a folder written from Codex's and Antigravity's entries,
  one of them rewritten from a table of `config.toml`. Not asked of a model: Claude Code reading a skill and a rule
  that came from another agent (they are written in its own format).

**M3: done on Windows, against a container and against a real server.** `RemoteMemoryTests` passes
(`AgentsToolkit.Remote.IntegrationTests`, Docker and the store's real builds through
`AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES`): a Debian 12 container set up by the setup flow, the store running on the test's
computer; seven to ten seconds after shared memory is enabled the server has the Linux build, its own key
(`aim_…`, mode 600, not the root token) and the forwarded address, and the store answers there. The store's program
on the server, run as the entries run it, starts a session through the hook, writes a page through the bridge (it
is in the wiki folder here) and finds it; after the relay's process is killed on the server a new link comes by
itself, the queue of the hooks drains and the query answers again; disabling removes the link's files and leaves
the build.

`RealRemoteMemoryTests` passes against a real machine (an Ubuntu 26.04 desktop with systemd and logind, named by
`RealServer`'s variables; 3.6 minutes with the setup and the clean). The machine is set up with Codex's CLI by the
setup flow, a repository whose remote is `https://github.com/acme/site.git` is mapped there with the real Mutagen,
and shared memory is enabled:

- Seven seconds later the server has the build, its own key (mode 600, not the root token) and the forwarded
  address, and the store answers there.
- The service user's `~/.ai-memory.toml` names the copy (`~/projects/site-<8 hex>`) with the project `acme-site`.
  A session started in the copy by the hook and a page written there by the bridge land on this computer under the
  project whose manifest says `acme-site`, and no project is named after the copy.
- Another program takes the forwarded port the moment the relay's ssh lets it go. The next link's ssh warns
  `remote port forwarding failed for listen port <port>`, the server part reports that the store does not answer,
  the backend picks another port and links again: about six seconds from the lost link to the one that works, and
  the bridge's query answers through the new port.
- The server's Codex folder has the store's MCP server in `config.toml` and its hooks in `hooks.json`, with the
  program's path on the server and neither an address nor a key.
- Disabling removes the key, the routes and those entries. The full clean then leaves the machine as its first
  snapshot had it.

What follows is how it was built.

- Not done: an agent's own CLI asking the store on a real server. The run drove the store's program as the entries
  name it and read the entries Codex's folder got; the service user has no sign-in, so no model was asked there.
- Found on the way, in the real-server tests' own parts: a setup that is not cut can run its root jobs between two
  looks of the job watch (the packages job took under six seconds), so "a root job was seen as a system unit" is
  required only of the cut setup, which holds that job on dpkg's lock. A run that breaks before its own clean leaves
  the machine set up: `RealServerLeftoverTests` (with `AGENTS_TOOLKIT_TEST_SERVER_LEFTOVER` set) removes the server part
  through the setup login and checks it gone.
- Found on the way: the store files a tool call under the project of the folder's session, so a call made before
  any session there goes to its fallback project; agents start a session first, and so does the test.
- Found on the way: a backend opened inside a test's process used the real agents' folders. `BackendOptions.Agents`
  now gives a test scratch ones (`docs/traps.md`).
- After a disconnect the tray's editors leave the containers they made when they were empty before (`{}` in a
  hooks file, an empty `permissions.allow`): harmless, and not told apart from a person's own empty file.

The parts, in the order they were built:

1. This computer keeps, per server, the port its forward listens on there and the id of its key
   (`<data>/memory/servers.json`); the key itself is kept only on the server.
2. The relay's ssh gets `-R 127.0.0.1:<server port>:127.0.0.1:<store port>` while shared memory is enabled here. A
   forward the server refuses does not end the relay: the server part reports that the store does not answer, and
   the next link takes another port.
3. The Linux build reaches a server as the server part's archive does: an ssh command of the service user that reads
   the archive from stdin and checks its SHA-256, into a staging file; the server part then installs it with the
   same `MemoryInstaller` and pinned digests as here.
4. The machine contract gets its memory part: the state (the build there, whether it is connected, whether the store
   answers through the forward), install from the staged archive, connect (the port, the key, the routes), the
   routes alone, disconnect.
5. On a server "connected" is a data folder that holds `server_url` and the key's two files, plus the routes in the
   service user's `~/.ai-memory.toml`; the entries in its subscriptions' folders are the same ones as here
   (`MemoryConnections`), enabled by that link instead of the server's own setting.
6. The backend follows each server's link: build, key (`user add-human`, `api-key add`; older keys of that machine
   revoked), connect, routes when the folder mappings change, disconnect and revoke when shared memory is disabled or
   the machine is removed or cleaned.
7. Settings › Machines shows the server's memory in a line: off, installing, connected, the store not reachable.

**M4: done on Windows.** The end-to-end run passed (MEM-07 with the stand-in store, which keeps a written page as a
file), and the call the tray makes was run against the real store (Measured).

- Core `Services/Memory/Import`: `ClaudeMemoryReader` reads `projects/<project>/memory/*.md` of a Claude folder
  without the index, with the type at the top of the frontmatter or under `metadata`. Claude Code's folder name
  cannot be turned back into a path, so the working folder comes from the project's newest session file (`cwd`), and
  the store's project from `MemoryProjectNames`, as for a server's routes: an imported note lands where an agent
  working in that folder looks. A project without a session file, or whose folder is gone, keeps a name of its own
  (the folder's last part, else Claude Code's folder name).
- `MemoryImport` writes a note as `imported/claude/<note file>.md` in the default workspace: `rule` for `feedback`,
  `fact` for the rest, the tags `claude-memory` and the type, the note's name as the title. The text is the
  description, the note, and a last line with the type and the day the file was written.
- `MemoryImportLedger` (`<data>/memory/imports.json`) keeps, per note file, the hash of the page it was written as:
  a second import writes nothing, a changed note is written over its page, and the preview counts what is new.
  Deleting `<data>/memory` forgets it with the store.
- A note the store does not take is counted and told with the program's error and its first cause; the others go on.
- Backend `Memory/MemoryImports` reads every Claude subscription's folder of this computer; `memory.importPreview`
  and `memory.import` need the running store and are refused otherwise.
- Windows: **Claude Code's own memory** on Settings › Memory while the store runs: Look for notes, a check box per
  project and type with the counts (none ticked), Import, a line with what was written.
- Not imported, by decision: notes on a server (its agents write to this computer's store through the link).
  Codex's and Antigravity's own memories were left out here and came with M7.

**M5: done.** The macOS client (Swift) and the Linux client (Python, GTK 4) have what the Windows client has: the
Memory page with the import, **Connect to common memory** under the subscriptions table, **Copy to another agent…**
with its form, a new subscription's sources and switch in the settings' form and in the Add subscription window, and
a server's memory line on Settings › Machines. On each target the client's own tests pass and so do the seven shared
e2e cases (MEM-01, 02, 03, 05, 07, SUB-47, SUB-48), on a Mac and on an Ubuntu 26.04 desktop.

- The protocol's models, calls and the `memory.changed` notification are in both clients; their fixtures carry the
  new samples. The samples of the settings and the subscriptions lacked `sharedMemory` since M1 and M2 and have it
  now (`docs/protocol/samples.md` and both clients' copies).
- The texts are the Windows client's, key by key, in both languages.
- The copy form's help names both subscriptions with their agents ("Main (Claude)", "Main (Codex)") in the three
  clients: the main subscriptions of two agents are both "Main".
- MEM-03 no longer reads **Try again** right after pressing it: the button is away while the try is on its way.
- The manual plans of macOS and Linux have the area (`13-shared-memory.md`) and SUB-47, SUB-48.
- Not done on macOS and Linux: MEM-04 and MEM-06 by hand (the tray restarted; a real server), as on Windows.

**M6: done.** `README.md` (what it does, a server's part), `AGENTS.md` (the store among the processes, the state
outside the repository), `docs/architecture` (the shared memory's parts; neither side opens a port to the network,
the server's one listens on loopback), `docs/architecture/data-flow.md` (the files outside the repository),
`docs/decisions.md` (the reasons in short), `CHANGELOG.md` (Unreleased). The protocol documents and the manual test
plans were written with their stages. The wiki is not updated: it follows a release.

**M7: done.** The import reads every agent's own memory through one interface, and Codex's memories and
Antigravity's knowledge items are imported beside Claude Code's notes. The clients' own tests pass on the three
targets, and so do the e2e cases MEM-07 and MEM-08.

- Core: `IAgentMemorySource` (`Services/Memory/Abstractions`) is handed out by `IAgent.OwnMemory`. It names the
  product, the note types in their order, and reads one folder into `AgentMemoryNote`s: the working folder the
  note is about (or none), a fallback project, the type, whether it is a rule, the page's name, title,
  description and text, where it is, when it was written. `MemoryImport` groups, places and writes notes without
  knowing whose they are; a page is `imported/<agent>/<name>.md`, tagged `<agent>-memory`.
- `ClaudeMemorySource` is the reader M4 had. `CodexMemorySource` reads `memories/` and `memories_v2/` of a Codex
  home (the newer file of a name counts): the handbook `MEMORY.md` and `memory_summary.md`, which are about no
  project, and `rollout_summaries/*.md`, whose first lines (`thread_id`, `updated_at`, `rollout_path`, `cwd`,
  `git_branch`, then an empty line) give the working folder and the time; `raw_memories.md`, the consolidation's
  diff and `skills/` are not notes. `AgyMemorySource` reads `knowledge/<topic>/` in the state folders of
  Antigravity's clients (`antigravity-cli`, `antigravity`, `antigravity-ide`): `metadata.json` (`title`,
  `summary`) and the Markdown files under `artifacts/`, one note a topic.
- A note about no project goes to the store's `_global` project: checked against the real store, a page written
  there with `write-page --project _global` comes back as `global_scope_hits` for a query from any project.
- The protocol's `MemoryImportGroup` and `MemoryImportChoice` carry `agent`; a row reads
  `<agent> · <project or "all projects"> · <type> · notes, new`, and its id is
  `memory-import:<agent>:<project>:<type>` on the three clients.
- The section on Settings › Memory is **Agents' built-in memories** with one line of help and the button **Scan for
  built-in memories**. The rows are in a box of a fixed height that scrolls on its own, under a filter (words a row
  must hold, in any order and letter case) and **Select all**, which ticks the rows shown and then reads **Clear
  selection**; `Ticked: <n> of <m>` counts the ticked rows the filter hides too, and Import takes them all.
- Found by the first import of real notes on Windows: the text went to the store's program in the console's code
  page, so every note with a character outside it was refused or written without those characters (of 327 notes,
  12 pure ASCII ones were right). `ProcessCommandRunner` now writes a command's input as UTF-8; its test and
  MEM-07 carry Cyrillic text. A ledger written by a build before the fix must be removed
  (`<data>/memory/imports.json`), or the damaged pages count as imported. The section also says when it is at
  work (`Scanning…`, `Importing…`): an import of hundreds of notes takes minutes, and nothing showed it.
- **Clean all…** under the store's facts (`memory.clear`): after a question, the store is stopped, emptied
  (pages with their history, the index with sessions, observations and the servers' keys, as its own
  `reset --confirm` does, which refuses while an agent's bridge runs; and the hooks' queue), and started again when shared memory is enabled.
  The tray forgets what it imported and the servers' key ids, so every connected server gets a new key. Checked
  against the real store on Windows (`RealMemoryStoreTests`), with a bridge open: the files stay in use for a moment after
  the stop, so the removal is tried again for a few seconds; the configuration, the port and the root
  token are the ones before. MEM-09 on the three OSes. Not checked: a connected server getting its new key after
  a clean (the code path is the one of a first link).
- Sources of the formats: Codex's layout from its documentation (the two folders, `[features] memories`) and its
  source (`codex-rs/memories/write/src/storage.rs` writes a summary's first lines); the knowledge items' layout
  from descriptions of Antigravity's app and IDE, since its documentation does not give it.
- Not checked against real data: no test machine has memories of Codex (its feature is off by default) or a
  knowledge item, so both readers ran on made-up folders of the documented shape. The layout inside
  `memories_v2/` is taken to be the one of `memories/`.
- Not imported: Antigravity's conversation summaries and the three agents' session histories (the store has its
  own `backfill` for those, not tried here).

Open after the stages:

- An agent's own CLI asking the store on a real server (M3): it needs a sign-in of the service user there.
- A subscription's own mark for an `ai-memory` entry the tray left alone because it is the user's.

## To settle inside the stages

- Settled for M3 (see Measured): the home marker's routes are `[routes.path."<copy>"]` tables; the route's project is
  the name the store gives the local folder, which the tray learns from the store's own `hook --check-capture` run in
  that folder (a marker's project, else the remote's identity without its host, else the folder's name); hooks and
  the bridge take a machine's `aim_` key from the credential files, and nothing a server runs needs `/admin`.
- Codex with the stdio bridge instead of the direct HTTP entry ai-memory writes for it by default, and its start
  while the store is away (Codex waits 10 s for an MCP server): M2.
- The Antigravity hook commands ai-memory writes on Windows carry unquoted paths; `<data>` has a space when the
  profile folder has one: M2 checks, and the tray writes that file itself if it must.
- Settled for M4: the store's `write-page` takes a path, a body, a title, a kind (`fact`, `rule`, `decision`,
  `gotcha`), tags, a tier, a workspace and a project, and no date. An imported note says when it was written in its
  text; a second import is kept from writing again by the tray's own record of what it imported.
- A forward refused because the server's port is taken (two local computers on one server): the port is chosen per
  link and stored with the server's memory configuration, not written into the agents' entries: M3.

## Limits, by decision

- A server has no memory while its link is down; a session there goes on without it.
- What one subscription's session writes is read by the others, so it reaches another provider's model. The
  per-subscription switch is the control.
- The store is on one computer. A second computer of the same person has a store of its own.
