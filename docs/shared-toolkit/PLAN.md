# Shared toolkit: one set of skills, rules, agents and MCP servers for every subscription

Today a subscription's folder holds its own skills, rules, subagents and MCP servers. The sync with a master copies
them inside one agent kind, and **Copy to another agent…** copies them once between kinds. This plan replaces the
one-off copy with a set kept in step: the **shared toolkit**. It is off at first. Enabling it merges what the
connected subscriptions have into one set, asks **A or B** where two of them hold different entries of one name,
and from then on carries every change made in any connected folder (by a person or by an agent) into all the others,
on this computer and on servers.

## Decisions

### Made by the user (2026-12-17, question menu)

| # | Decision |
|---|----------|
| U1 | The toolkit holds **skills, rules, agents (subagents) and MCP servers**. The instructions files (`CLAUDE.md`, `AGENTS.md`, `GEMINI.md`) are not part of it; inside one agent the sync with the master still carries them. |
| U2 | Off by default. The first enable merges the connected subscriptions; a conflict is settled by choosing one variant (A or B; one of the variants when there are more). |
| U3 | After the merge the sync is **two-way and automatic**: an entry added, changed or removed in any connected folder goes into the toolkit and on to every other connected folder, with a backup of what is replaced or removed. One entry changed differently in two folders is a conflict, settled by A or B on the toolkit's page. |
| U4 | A subscription takes part by its own flag, **Connect to shared toolkit**, on by default (as Connect to common memory). The first enable lists the subscriptions, ticked, and any can be unticked. A new subscription is connected from the start. |
| U5 | **Servers take part from the start**: a server's subscriptions follow the toolkit through the relay. What would not run on the other OS is not written there and the preview says so. **Changed 2026-12-30** ([server-access](../server-access/PLAN.md)): a server only receives, and only the entries the user ticked for a launch there. |
| U6 | **Copy to another agent…** and the sources list of the Add subscription window are removed: the toolkit replaces them. The sync with a master stays for the rest (settings, instructions, commands, output styles, prompts). |
| U7 | Unticking a subscription, or disabling the toolkit, leaves every folder as it is: what came from the toolkit stays the folder's own. Nothing is removed. |
| U8 | No per-entry exclusions in the first version: whatever a connected folder holds is shared. Left out automatically: the tray's own entries (the `ai-memory` and `agents-toolkit` MCP servers, the skill about the latter) and what the transfer already never copies (skills synced from claude.ai, `.trash`, `.system`). |

### Technical, proposed with this plan

| # | Decision | Why |
|---|----------|-----|
| K1 | The toolkit is stored on this computer in `<data>/toolkit/`: each entry in the neutral form the transfer already reads (`PortableItem`), plus the newest native text the entry had in each agent kind. | One place that holds the agreed set lets a folder that was offline (a server, a subscription unticked for a while) catch up, and the natives keep what one agent's format has and the neutral form drops (an agent's `model`, a Claude rule's own frontmatter keys). |
| K2 | A ledger (`<data>/toolkit/ledger.json`) keeps, per folder (machine, subscription) and per entry, the hash of the native entry as the tray last read or wrote it there, or "not here" with the reason. | The ledger tells a change made in a folder apart from the tray's own write and from a lossy conversion, so a rule converted into Codex's `AGENTS.md` block and read back never counts as an edit (no ping-pong). |
| K3 | A **pass** compares every connected folder with the ledger and the toolkit: changed in one folder → taken and written to the others; equal changes in several → taken once; different changes, or a change against a removal → a conflict, and that entry is frozen everywhere until it is settled; a new entry → added everywhere; a removed one → removed everywhere. | The rules of U3, applied per entry, so one conflict blocks one entry and nothing else. |
| K4 | A pass runs at the backend's first client, when the toolkit or a subscription's flag is switched, when the list of subscriptions changes, after a sync with the master, and two seconds after the last file event in a connected folder (`FileSystemWatcher` on the entries' folders and files). A server's folders are compared when its link comes up, every minute while it is linked, and at every pass of this computer's changes (decided in K5: no watch runs on a server). | Watching gives the "automatic" of U3 without polling; the pass at start covers changes made while the tray was not running. |
| K5 | A pass that would remove more than 5 entries, or a whole kind, from one folder's change does not run: it becomes one conflict, "removed in <subscription>": remove everywhere, or put back into that folder. | A wiped folder, a reinstalled agent or a server folder made anew must not empty every other subscription. |
| K6 | An entry the target agent will not honour (`Unsupported`, `Protected` in the transfer's notes) or that will not run on the target's OS is not written there and is marked "not here" in the ledger; its absence there is not a removal. OS check for MCP servers: a stdio command that is a Windows path (drive letter, UNC, `.exe` / `.cmd` / `.bat`, `cmd`) is not for Linux or macOS; an absolute POSIX path is not for Windows. Skills are copied as they are. | U5 asks for the mark, and a server's MCP list with a `C:\` command would only fail at every start. |
| K7 | Writing an entry into an agent of the kind it came from writes its native text; into another kind, the neutral form is written over the folder's own file of that entry, whose other settings stay (built into the subagents' stores in K1). A folder that lacks the entry gets the toolkit's native of its kind when there is one, else the neutral form. | A copy inside one kind loses nothing (as the transfer does today); an edit made in another kind changes what the agents share and keeps what only this kind understands (a Claude agent's `model` and `tools`, a Codex agent's `[features]`). |
| K8 | Backups go to `<data>/sync-backups/toolkit-<time>/<machine>/<subscription>/` (on a server, its own data folder), one folder per pass that replaced or removed something; folders older than 30 days are removed at the backend's start. | Automatic two-way sync makes backups often; without a limit they would grow with every edit. |
| K9 | Disabling the toolkit forgets its set and its ledger (backups stay). Enabling it again is a new first merge of the folders, which already hold everything. Ticking a subscription while the toolkit is on opens the same merge for that one folder (its conflicts, its changes). | The folders are the truth after a pause; a stale set would bring back removed entries. |
| K10 | Subagents become a fourth portable kind (`ToolkitKind.Agents`): Claude Code `agents/<name>.md`, Codex `agents/<name>.toml`, Antigravity `config/agents/<name>.md` (and `<name>/agent.md` when reading). Neutral form: name, description, instructions. Across kinds `model`, `tools` and the other keys are not carried and the preview says so. | All three agents read custom subagents now (formats below); the model names and tool names differ per provider. |
| K11 | The sync with a master leaves out the toolkit's kinds when the source or the target is connected: Claude Code's `skills`, `rules`, `agents` and `mcpServers`; Codex's `skills` and `agents`, the `[mcp_servers.*]` tables of `config.toml` (the rest of the file is copied, the target's tables kept) and the rules block of `AGENTS.md` (the rest copied, the target's block kept); Antigravity's `mcp_config.json`. | A mirror from an unconnected master would otherwise remove the target's shared entries, and the next pass would carry those removals everywhere. |
| K12 | The transfer's code becomes the toolkit's: the stores and formats move from `Services/Subscriptions/Transfer` into `Services/Toolkit`, `TransferKind` becomes `ToolkitKind` (Skills, Rules, Agents, Servers), and what only the removed features used goes (`SubscriptionTransfer`, `InstructionsStore`, the `Instructions` kind). The protocol version becomes 5: methods are removed. | Layering of AGENTS.md; a client of version 4 would call methods that are gone. |
| K13 | A server's subscriptions follow the toolkit of one computer: the server keeps the install id of the computer whose toolkit linked it first, until that toolkit is disabled, and another computer's toolkit leaves that server's folders alone and says whose they follow. | Two computers with their own sets would undo each other's writes on a shared server. |

## Formats of the subagents

From the agents' documentation, checked 2026-12-17, and confirmed live in K1 (below).

| Agent | Global folder | File | Required | Other keys (not carried across kinds) |
|---|---|---|---|---|
| Claude Code | `<folder>/agents/` | `<name>.md`, YAML frontmatter, the body is the system prompt | `name`, `description` | `tools`, `disallowedTools`, `model`, `permissionMode`, `mcpServers`, `hooks`, `skills`, `memory`, `color`… |
| Codex | `<CODEX_HOME>/agents/` | `<name>.toml`, one agent a file; the `name` key names it, not the file | `name`, `description`, `developer_instructions` | `model`, `model_reasoning_effort`, `model_reasoning_summary`, `model_verbosity`, `features.*`, `skills.*`; `sandbox_mode` and `mcp_servers` follow the parent |
| Antigravity CLI | `<gemini dir>/config/agents/` | `<name>.md` or `<name>/agent.md`, one level deep; YAML frontmatter, the body is the system prompt | `name`, `description` | `tools`, `model` (`inherit`, `flash`, `pro`), `excludeDefaultComponents`, `mainAgent`, `subagent`, `commandExecutionPolicy`, `mcpServers`, `skills`, `rules`… |

Claude Code reads `agents/` recursively, and in all three agents the `name` inside the file names the agent, not the
file. Codex's `developer_instructions` is a multi-line string. Sources:
[Codex subagents](https://learn.chatgpt.com/docs/agent-configuration/subagents.md),
[Antigravity custom subagents](https://antigravity.google/docs/subagents/), Claude Code's subagents documentation.

## What the user sees

- **Settings › Agents › Toolkit**, beside Memory: the switch **Shared toolkit**, then (when on) the counts per kind,
  the connected subscriptions with their machines and the last pass, and **Conflicts** when there are any. Help texts
  stay one line; buttons say what they do.
- **First enable** opens a sheet over the settings window (as `docs/settings-sheets`): 1 Subscriptions (ticked; a
  server that is not linked joins when it is), 2 Conflicts (per entry: its kind and name, the variants with their
  subscription, agent and date, the text of each to read; **Choose <subscription> for all** for the rest),
  3 Changes (per subscription: what is added, replaced, removed, and what is not written there and why),
  4 Apply. The switch is on only after Apply.
- **A conflict after the merge**: a row on the Toolkit page and a mark on its item in the settings tree; **Resolve**
  opens a sheet with both variants and **Keep A** / **Keep B** (or "Remove everywhere" / "Keep <subscription>'s" for a
  conflict with a removal, K5).
- **Connect to shared toolkit** in the subscription's properties sheet and in the Add subscription window (ticked,
  shown while the toolkit is on). Ticking it later opens the merge sheet for that subscription (K9).
- **Gone**: Copy to another agent… on the Subscriptions toolbar and its sheet; the sources list of the Add
  subscription window.

## Protocol

| Call | What |
|---|---|
| `toolkit.info` | state: enabled, counts per kind, connected subscriptions, conflicts, last pass, busy, last error |
| `toolkit.mergePreview` | for the first enable or one subscription being ticked: variants, conflicts, changes per subscription |
| `toolkit.enable` (`choices`) / `toolkit.disable` | the first merge with the chosen variants; off (K9) |
| `toolkit.conflict` / `toolkit.resolve` (`conflictId`, `variantId`) | one conflict's variants with their texts; settling it |
| `subscriptions.setSharedToolkit` (`id`, `on`, `choices`) | the flag; `choices` when ticking merges a folder |
| `toolkit.changed` | notification after every pass and every change of state |
| `machine.toolkit.read`, `machine.toolkit.apply` | a server's connected folders read as entries with their hashes; writes, removals and their backups there |
| `machine.subscriptions.setSharedToolkit` | a server subscription's flag |
| machine state | per connected folder a fingerprint of its toolkit entries, published with `machine.state.changed` |
| removed | `subscriptions.transferPreview`, `subscriptions.transfer`, `sources` of `subscriptions.addWithFolder`, and their `machine.*` calls |

Settings: `general_settings.shared_toolkit` (off) and `accounts.shared_toolkit` (on for every row, the existing ones
included): one migration, schema 12.

## Stages

Windows first, with the backend, the server part and the e2e; then the macOS and Linux clients. A commit per finished
stage, local; nothing is pushed until asked.

| Stage | What | Done when |
|---|---|---|
| K1 | Subagents as a portable kind: three stores, `TomlLite` multi-line strings, notes for the keys not carried. A live check on scratch folders (sign-in copies with the user's OK): each agent lists or runs a subagent the store wrote. | Round trips Claude Code → Codex → Antigravity → Claude Code in unit tests with Cyrillic text; the three live checks. |
| K2 | Core `Services/Toolkit`: the set on disk, the ledger, the merge (variants, conflicts, choices), the pass (K3, K5, K6, K7), backups and their limit (K8). | Unit tests: merge of three folders of three kinds, a conflict frozen and settled, an edit carried, a removal carried, the mass-removal guard, a lossy conversion that is not an edit, the OS check, non-ASCII text everywhere. |
| K3 | Settings and the old features: the two flags and the migration, the master sync's exclusions (K11), a new connected subscription filled from the toolkit, the transfer and the sources removed from Core, Backend, Protocol (version 5) and the C# client, the stores moved into `Services/Toolkit` (K12). | Core, Persistence, Backend, Protocol tests; no reference to the transfer left. |
| K4 | Backend `Toolkit/`: the host that watches the connected folders and runs passes (K4), the API and the notification, the endpoints, `docs/protocol`. | Backend tests with scratch agent folders (`BackendOptions.Agents`); a change in one folder reaches the others within seconds. |
| K5 | Servers: the machine contract's toolkit part, the server part's watch and fingerprint, passes at link and on change, the owner of a server (K13), backups on the server. | The Docker remote tests; one run on the App Sandbox Ubuntu VM: an edit there reaches this computer and back, a change made while the link is down arrives after it, a Windows-only MCP server is not written there. |
| K6 | Windows client: the Toolkit page, the merge sheet, the conflict sheet, the flag in the properties sheet and in the Add subscription window, the removal of Copy to another agent… and of the sources; sandbox stand-ins; e2e area `14-shared-toolkit` (KIT cases), SUB-47 and SUB-48 removed; the Windows manual plan. | WinUI tests; e2e 04 and 14 green on the win11 VM; screenshots of the new page and sheets. |
| M | macOS client: the same, ported (Swift). | `swift test` and e2e 04, 14 green on the Mac. |
| L | Linux client: the same, ported (Python, GTK 4). | pytest, pyright, ruff; e2e 04, 14 green on the Ubuntu VM. |
| D | README, AGENTS.md (the toolkit in the data folder and among the files the tray writes), `docs/architecture` and `data-flow.md`, `docs/decisions.md`, the three manual plans, CHANGELOG (Unreleased). | — |

## State of the stages

**K1: done on Windows.**

- `TransferKind.Agents` (Domain), `PortableAgent` (name, description, instructions, `Extras`), `IAgentFileFormat`,
  `AgentFilesStore`; formats `MarkdownAgentFormat` (Claude Code: `agents/**/*.md`; Antigravity:
  `config/agents/<name>.md` and `<name>/agent.md`) and `CodexAgentFormat` (`agents/*.toml`). Each agent's
  `Portable` hands its store out.
- An agent is found by the `name` in its file, so the file that holds it is replaced whatever it is called; a file
  that gives no name or description is no agent and is left alone; a new agent whose file name is taken by such a
  file gets a numbered file.
- `Frontmatter.Text` reads a key as a YAML scalar (plain with commas, quoted with escapes, `|` and `>` blocks), since
  the old comma-split reading cut a description at its first comma. `Frontmatter.Rewrite` and Codex's writer change
  only the carried keys and give a text back unchanged when it already says all of it, so an unchanged agent never
  counts as an edit.
- `TomlLite.Read` reads a whole file (multi-line strings, headers, each key's span) for Codex's agents. The servers'
  tables still refuse multi-line strings: they are cut from `config.toml` line by line.
- The Windows client's copy form offers its four kinds by a list of its own (`TransferEditor.Offered`): subagents
  are not offered there, and the form goes in K3 anyway. The macOS and Linux clients never ask for them.
- Tests: Core 1295, Protocol 38, WinUI 471, all green; the new ones carry Cyrillic text.
- Live check on Windows, no sign-in and no model call: a probe agent with a Cyrillic description was written by the
  stores into a scratch Claude Code folder, then read there and converted into a scratch Codex home and a scratch
  Antigravity folder. Claude Code 2.1.351 (`CLAUDE_CONFIG_DIR`) lists it among the agents `--agent` accepts and
  starts with it up to "Not logged in"; Codex 0.178.0 (`CODEX_HOME`, `codex debug prompt-input`) puts it with its
  description beside `default` and `explorer` in what the model sees, so the model can spawn it by name; the
  Antigravity CLI 1.5.32 (`--gemini_dir`, `agy agents`) lists it.

**K2: done on Windows.**

- Core `Services/Toolkit`. `ToolkitPlanner` is pure: the state (the set and the ledger) and the folders' snapshots
  come in, a plan comes out (the set's changes, each folder's writes and removals, the marks known without a write,
  the open conflicts). `ToolkitSync` reads the folders, plans, saves the set's entries, asks each folder for its
  part, records the answers in the ledger and saves the state, one pass at a time. A folder that cannot be read or
  reached is left out and keeps its marks.
- A folder is `IToolkitFolder`: `LocalToolkitFolder` works through the agent's stores; a server's comes in K5. Each
  store got `Remove` and `NativeFormat`. Fixed on the way: Claude Code's rules in subfolders were found by name but
  replaced as a new file at the top; the rule's own file is now replaced, removed and backed up.
- An entry has two hashes: the native one (any edit) and the neutral one (what another agent takes; the same for
  the copies of one entry in three kinds). A mark keeps the native hash a folder held and the set's neutral hash it
  matched (`Base`); an entry is an edit when its native hash differs from its mark.
- The options of an entry (`KeyOptions`): each different edit, the set's own value when an edit or a removal was
  made against an older one (a folder that was offline, a subscription joining), and the removal. Edits with one
  neutral value are one option whose texts are put together, unless two of them hold different texts in one format
  (an edit of a Claude agent's `model` in two Claude folders): then each is its own option. A variant's id is a hash
  of its value and texts, so a choice still names it at the next pass.
- Conflicts are not stored: the ledger is not moved for a conflicted entry, so every pass finds the conflict again
  and a choice settles it when its variant is still there. A conflict with a folder that is offline goes quiet until
  the folder is back, then comes up again as its edit against the set.
- The first merge and a subscription joining run with `merge`: nothing is written while a conflict is open, and the
  toolkit's files are not even made.
- Files: `<data>/toolkit/state.json` (the set's keys and origins, the ledger) and `items/<hash of the key>.json`
  (the entry as `ItemJson`, which a server's part will get too, and its texts). Backups:
  `<sync-backups>/toolkit-<yyyyMMdd-HHmmss>/<folder id>/`, removed after 30 days by `ToolkitBackups.Prune`.
- Tests (Core 1328, all green; the backend solution builds): a merge of three agents gives every folder every entry
  and the next pass changes nothing (no round trip counts as an edit); a merge conflict waits for a choice and backs
  up what it replaced; an edit reaches every folder and a Codex agent keeps its `model`; a removal; two different
  edits frozen until chosen; the mass removal (restore and remove); a Windows program and an SSE server not written
  to a Linux Codex folder and not asked again; an offline folder catching up, and its own edit against a newer value
  as a conflict; a subscription joining; copies of one agent in two kinds that merge while two Claude texts conflict;
  the OS check, the entries' JSON, the files, the backups; every store's removal.

**K3: done on Windows.**

- Removed: `subscriptions.transferPreview`, `subscriptions.transfer`, `sources` of `subscriptions.addWithFolder` and
  their `machine.*` calls, from Core to the C# client; the Windows client's Copy to another agent… (its sheet, editor,
  texts) and the Add subscription window's sources; `SubscriptionTransfer`, the instructions' store and
  `ManagedBlocks`; `TransferReport` and `TransferChange`; the e2e spec of SUB-47 and SUB-48 and their page objects;
  SUB-47 and SUB-48 in the Windows manual plan. `BackendProtocol.Version` is 5. The macOS and Linux clients kept
  their copy until stages M and L: a client of 4 is told the backend is of another version.
- Moved (K12): the stores and formats are in `Services/Toolkit` (`Abstractions`, `Claude`, `Codex`, `Antigravity`,
  `Formats`, `Helpers`, `Models`, `Stores`; the toolkit's own files in `Files`), and `Domain/Toolkit` holds
  `ToolkitKind` (Skills, Rules, Agents, Servers), `ToolkitNote` and `ToolkitNoteKind` (without `shadowed`, which only
  the copy's several sources had).
- Settings: `general_settings.shared_toolkit` (off) and `accounts.shared_toolkit` (on, the rows of before too; the
  migration's default for `accounts` is set to true by hand, as for `shared_memory`), schema 12; `AppConfig`,
  `Account`, `AccountsState.SetSharedToolkit`, `ISubscriptionsService.SetSharedToolkit`.
- K11: `IAgentSubscriptions.BesideToolkit`, the agent's copies without the toolkit's kinds: Claude Code without
  `skills`, `rules`, `agents` and `mcpServers`; Codex without `skills`, with `config.toml` and `AGENTS.md` copied
  whole but for the `[mcp_servers.*]` tables and the rules block, which stay as the target has them
  (`PartsKeptSyncItem` with `CodexServerParts`, `CodexRulesParts`); Antigravity without `mcp_config.json`. The
  subscriptions service takes them for a sync with the master when the toolkit is enabled and either side is
  connected, and for a new subscription (its seed choices, its copy) when it is to be connected:
  `AddWithFolderAsync(…, sharedToolkit)`, `SeedChoices(agent, sharedToolkit)`. The toolkit's next pass fills the new
  folder (K4).
- Tests: Core 1314, Persistence 113, Backend 159, Protocol 37, WinUI 464, all green; e2e type-checks.

**K4: done on Windows.**

- Backend `Toolkit/`: `ToolkitHost` runs a pass at the backend's first client, when the setting or this computer's
  subscriptions (or their switches) change, and two seconds after the last change in a connected folder's toolkit
  paths (`ToolkitWatch`: a watched folder with everything below it, a file in its folder, a path not there yet by
  its nearest folder for the name it will take); one pass at a time, and one asked during another follows it once.
  `ToolkitFolders` gives this computer's connected subscriptions' folders (`local/<subscription>`), leaving out a
  folder that is not there, as the shared memory does. Old backups are pruned at the first client.
- API (`IToolkitApi`, `docs/protocol/methods.md`, Toolkit): `toolkit.info`, `toolkit.mergePreview` (the first merge
  while disabled; a subscription joining while enabled), `toolkit.enable` (the first merge with the choices, then the
  setting; nothing written while a conflict has no choice), `toolkit.disable`, `toolkit.resolve`, the notification
  `toolkit.changed`; `subscriptions.setSharedToolkit` joins a subscription of this computer as a merge and refuses
  while a conflict has no choice. A server's subscription is refused as `unsupported` until K5. The models are in
  `Domain/Toolkit`; `NotHereReason` moved there from Core.
- Core: each store names what to watch (`Watched`), the preview says what each folder holds (added or replaced) and
  can run as a first merge on leftover files (`fresh`), `ToolkitTexts` writes a variant's value out for a person,
  `ISettingsService.SetSharedToolkit`.
- Tests: the host over scratch Claude Code and Codex folders (the first merge previewed, refused without a choice,
  enabled with it; an edit of a rule in the Claude folder reaching Codex's `AGENTS.md` through the watch; disabling;
  a subscription joining once its conflict is chosen and leaving); the protocol's JSON. Core 1314, Backend 162,
  Protocol 38, WinUI 464, MAUI UI 255, all green.

**K5: code done on Windows; the runs against a real server are open.**

- Machine contract `IMachineToolkit` (`docs/protocol/relay.md`, Toolkit): `machine.toolkit.folders`, `read`, `apply`,
  `check`, `claim`, `setEnabled`, and `machine.subscriptions.setSharedToolkit`. The server's part is
  `LocalMachineToolkit`: Core's `ToolkitFolders` (moved from the backend) with the server's own OS and backups; the
  label of a backup must be a pass's time and the subscription one of the machine's, or the call is refused. An entry
  travels as `ItemJson` in `Domain/Toolkit`'s wire types (`ToolkitWire`); a skill's file path that would leave its
  folder is refused.
- Backend: `RemoteToolkitFolder` reads and writes a server's folder through its link (a lost link or a refusal is an
  `IOException`, so a pass leaves the folder out); `ServerToolkitFolders` takes the linked servers that follow this
  computer's toolkit (asked once per link; the owner a server keeps is the first computer that asked, K13), tells each
  that a toolkit follows it (K11 on the server), and takes the subscriptions it calls connected. `ToolkitHost` passes
  over this computer's folders and the servers', runs one when a link comes up and every minute while a server is
  linked, tells the servers when the toolkit is disabled, and joins a server's subscription as a merge
  (`subscriptions.setSharedToolkit` with its `machineId`).
- Tests: the contract through a real local channel (a Linux machine's folder listed, read with a Cyrillic skill and
  written; a Windows program not written there; a backup label that is no time and an unknown subscription refused;
  the first claim kept; the switch set); a skill's path out of its folder refused. Core 1321, Backend 165, Protocol 38.
- Open: the Docker remote test and the run on the App Sandbox Ubuntu VM (an edit on the server reaching this computer
  and back, a change made while the link is down arriving after it). A server that follows another computer's
  toolkit is only logged; the Windows page shows it in K6.
- Changed after K6: a look before the toolkit is enabled (the first merge's preview, and the first merge until it is
  done) asks a server whose toolkit it follows through the read-only `machine.toolkit.owner` and writes nothing
  there; the servers are claimed once the first merge is done. Disabled by its owner, a server lets the owner go
  (`setEnabled false` drops it), so the next computer that links it claims it: K13's "first" counts from there.
- Runs: `RealRemoteToolkitTests` on the App Sandbox Ubuntu VM passed (3.7 min): set up with Claude Code, the preview
  wrote nothing there and listed the Windows-only MCP server as not for that OS, the merge brought each side's skill
  to the other, an edit there arrived in 46 s (the minute's poll) and one here at once, a skill made there while the
  link was down arrived with the new link, disabling let the server go; the full clean left no difference of the
  tray's. `RemoteToolkitTests`, the same against a Docker server, passed (the server's edit in 38 s). Backend 166
  with the owner's contract test.

**K6: done on Windows.**

- Settings › Agents › Shared toolkit (`Components/Toolkit`): the switch (ticking it opens the first merge's sheet;
  unticking saves at once), what the toolkit holds and when it last checked, every subscription of every machine with
  its own box and what the last pass found of its folder (not read, entries not written, a server that follows
  another computer's toolkit: `ToolkitInfo.foreign`), and the open conflicts with **Resolve…**. While conflicts wait,
  a dot follows **Shared toolkit** in the settings tree, and **Agents** while that section is closed.
- One sheet for the three merges (`toolkit-merge`): **Conflicts** (a radio button per variant, the chosen one's text
  under them), **Changes** (per folder, a line per entry with why it is not written there and what its agent will
  not honour), then **Turn on**, **Connect** or, for the open conflicts alone, **Apply** with no steps. When the
  folders changed meanwhile, the sheet comes back to **Conflicts** with what is open now.
- The Add subscription window has **Connect to shared toolkit** (ticked, shown while the toolkit is on); the master's
  items are asked again when it moves, since a connected folder gets the toolkit's kinds from the toolkit
  (`subscriptions.seedChoices` with `sharedToolkit`). The new folder joins at a pass right after it is made.
- Changed from the plan: the subscriptions' boxes live on the Toolkit page instead of each subscription's properties
  sheet (one place shows them all, a server's included); the first merge's sheet has no Subscriptions step (the boxes
  are ticked on the page before the switch); **Choose <subscription> for all** is left out of v1.
- Tests: WinUI 479 (the page, the sheet's three modes, the Add window's switch and its seed list, the tree's order and
  search), Protocol 38, Backend 165, MAUI UI 255. E2e area `14-shared-toolkit` (KIT-01 to KIT-07) with
  `04-subscriptions` and `06-settings`: 25 tests green on the win11 VM. The Windows manual plan
  `14-shared-toolkit.md`; the screenshots `settings-toolkit-dark.png` and `settings-toolkit-sheet-dark.png` (the
  screenshot run shows made-up facts and ignores `toolkit.changed`).

**M: done on macOS.**

- The Swift client at protocol 5: the toolkit's models (`Models/Toolkit.swift`, in `WireTypes`), `ToolkitAPI`,
  `toolkit.changed`, `subscriptions.setSharedToolkit`, the two flags, `sharedToolkit` on `seedChoices` and
  `addWithFolder`; the transfer, its sheet, Copy to another agent… and a new folder's sources gone. The fixtures
  carry the new flag, and five new ones come from the C# types themselves.
- Settings › Agents › Shared toolkit (`ToolkitModel`, `ToolkitPageView`) and one sheet for the three merges
  (`ToolkitMergeSheet`, `ToolkitMergeSheetView`), ported from the Windows view models with the same ids; a dot after
  the page in the tree while conflicts wait (the macOS tree does not fold its sections). The Add subscription window
  has Connect to shared toolkit and asks the master's items again when it moves. The texts come from the Windows
  resx (`ToolkitTexts.swift`, `Texts+Toolkit.swift`).
- Tests on the Mac: `swift test` 59 protocol and 238 presentation tests green; e2e areas 04, 06 and 14 green there
  (14: 7 of 7; the order of a conflict's variants on screen is now read top to bottom, as the Mac engine lists rows in
  no set order). The macOS manual plan has area 14; SUB-47 and SUB-48 are gone from it. The screenshots render the
  page and the sheet from a debug bundle (a test bundle has no backend of its own and would start the installed one).

**L: done on Linux.**

- The Python client at protocol 5 (`protocol/models/toolkit.py`, `ToolkitApi`, `toolkit_changed`, the two flags,
  `shared_toolkit` on `seed_choices` and `add_with_folder`); the transfer, its sheet, its editor and a new folder's
  sources gone. The fixtures (`tests/fixtures/protocol.json`) carry the new flag and the toolkit's samples as the
  macOS ones hold them.
- `presentation/toolkit` (`ToolkitViewModel`, `ToolkitMergeSheet`, `ToolkitActions`), the settings' `ToolkitPart`
  with the folders' names and the tree's dot, the Add subscription window's switch that asks the master's items
  again, `text_toolkit.py` and the texts from the Windows resx; the GTK page (`pages_toolkit.py`) and sheet
  (`toolkit_sheet.py`). The memory switch's help, which the transfer's part held, has a part of its own.
- Checks on the App Sandbox Ubuntu VM: pytest 1574 passed, pyright 0 errors, ruff check and format clean; e2e areas
  04, 06 and 14 there: 23 passed, 2 skipped as before (SUB-46, SET-42). The Linux manual plan has area 14; SUB-47 and
  SUB-48 are gone from it.

**D: done.**

- README (the feature list and agents on a server), AGENTS.md (the toolkit's files and what the tray writes),
  `docs/architecture/README.md` (a section of its own) and `data-flow.md` (`<data>/toolkit`, the backups, the agents'
  folders), `docs/decisions.md` (a Shared toolkit section; the copy between agents gone), CHANGELOG (Unreleased: the
  shared toolkit in place of the copy, which never shipped), the three manual plans and their index.

## To settle inside the stages

- Codex rewrites `config.toml` as a whole when it saves it: a pass that writes an `[mcp_servers.*]` table at the same
  moment can lose one of the two writes. K2/K4: write by replacing the file, read it back, and let the next pass see
  what is there (a lost write shows as a difference again, not as an edit).
- Claude Code writes `.claude.json` often (counters, projects): the watch on it must compare the `mcpServers` hash and
  ignore the rest (K4).
- Where else a new conflict shows: decided in K6, a dot in the settings tree (on Shared toolkit, and on Agents while
  closed); the card shows nothing.
- Skills that hold scripts for one OS: copied as they are (U8 has no exclusions); worth a note in the preview if K5
  finds such skills common.

## Limits, by decision

- MCP servers' variables and headers (tokens among them) are written into every connected folder, servers included,
  as the transfer did. The preview of the first merge says so.
- A server's folders follow the toolkit only while its link is up; changes on either side meet at the next link.
- An entry one agent will not honour, or one that will not run on a machine's OS, is simply not there; it is not
  converted into something else.
- The toolkit is per computer, like the shared memory's store: a second computer of the same person has its own.
