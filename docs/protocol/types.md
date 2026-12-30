# Types

Every type the methods, the hello and the notifications carry, as the backend writes it ([README](README.md#json)):
field names on the wire, their types, whether a null is left out, and what they mean. `integer` is a JSON number
without a fraction (64-bit range), `number` a double, `date-time` and `time span` strings
([README](README.md#json)); `X[]` is an array, `map<K, V>` an object whose keys are `K` (enum keys as their values).

## Enums

### `AccountError`

Why a change to the subscriptions was refused.

| Value |
|---|
| `nameRequired` |
| `nameTooLong` |
| `nameTaken` |
| `notFound` |
| `mainImmutable` |

### `AgentKind`

The coding-agent CLIs the tray knows: Claude Code, OpenAI Codex CLI and Google Antigravity CLI.

| Value |
|---|
| `claude` |
| `codex` |
| `antigravity` |

### `AutomationPermission`

What macOS (TCC, "Automation") answers about the app sending Apple events to a terminal app.

| Value |
|---|
| `granted` |
| `denied` |
| `notDetermined` |
| `notRunning` |
| `noAnswer` |
| `failed` |

### `BrowserKind`

A browser the tray opens a subscription's profile in: the two Claude in Chrome supports.

| Value |
|---|
| `chrome` |
| `edge` |

### `ExistingInstallKind`

What a server part found by a probe is to this tray (its install record): set up again in place when it is this install's, else only cleaned.

| Value |
|---|
| `current` |
| `older` |
| `newer` |
| `incomplete` |
| `foreign` |
| `broken` |

`current`: this install's, of this build; `older`: this install's, of another build that is not newer (set up again = updated in place); `newer`: of a newer build than this tray (clean only); `incomplete`: this install's, no build recorded (a setup cut short, or a clean that kept data: set up again finishes it); `foreign`: another tray install's (clean only); `broken`: a record that does not read (clean only).

### `FolderActivity`

What a folder mapping's synchronization is doing ([FolderState](#folderstate)). A client words a mapping by its
problems first, then its conflicts, then this.

| Value |
|---|
| `preparing` |
| `firstPass` |
| `inStep` |
| `syncing` |
| `paused` |
| `stopped` |

`preparing` (not synchronizing yet: `preparing` says what it waits for), `firstPass` (the copy is being filled,
`progress`; a launch there waits for it), `inStep` (both sides hold the same files, but the ignored ones and the
conflicts), `syncing` (a change on its way after the first pass), `paused` (the server cannot be reached: changes wait on
each side), `stopped` (nothing runs for this mapping; a problem says why).

### `FolderConflictKind`

The shape of a [FolderConflict](#folderconflict). An edit on one side against a deletion on the other is no
conflict: the edit wins and the deleted side gets the file back.

| Value |
|---|
| `bothChanged` |
| `bothCreated` |
| `kindsDiffer` |
| `other` |

`bothChanged` (a file both sides changed since the last pass), `bothCreated` (a path both sides made, with different
contents), `kindsDiffer` (a file on one side, a folder or a link on the other).

### `FolderEntryKind`

What a path is on one side of a conflict ([FolderSide](#folderside)).

| Value |
|---|
| `missing` |
| `file` |
| `directory` |
| `symlink` |
| `other` |

`other`: something the synchronization does not carry (a device, a socket, an unreadable entry).

### `FolderKeep`

Which side's version a [FolderResolution](#folderresolution) keeps.

| Value |
|---|
| `local` |
| `server` |

`local`: this computer's; the server's version is moved aside there (a diverged ref: the server's ref is moved to this
computer's value). `server`: the reverse.

### `FolderPreparation`

What a `preparing` mapping waits for ([FolderState](#folderstate)).

| Value |
|---|
| `download` |
| `connecting` |
| `history` |

`download` (Mutagen being downloaded, once per tray install; `progress` has the bytes), `connecting` (the
synchronization session being made; the first time on a server Mutagen installs its agent there), `history` (git being
set up in the copy and the history sent there).

### `FolderProblemKind`

Why a mapping does not synchronize, or what it could not carry ([FolderProblem](#folderproblem)).

| Value |
|---|
| `download` |
| `unsupported` |
| `daemon` |
| `session` |
| `connection` |
| `scan` |
| `transition` |
| `halted` |
| `gitMissing` |
| `history` |
| `diverged` |
| `historyWaits` |

`download` (Mutagen could not be downloaded, or not with the pinned hash), `unsupported` (no Mutagen build for this
system: only Windows, macOS and Linux on x64 and arm64), `daemon` (Mutagen's daemon could not be started), `session` (the
session could not be made or resumed), `connection` (the session lost the server and tries again), `scan` / `transition`
(a `path` could not be read / written on one side; an absolute symbolic link is a scan problem), `halted` (Mutagen
stopped because one side's folder was emptied, deleted or replaced), `gitMissing` (no git here: the files are
synchronized, the history is not), `history` (the exchange failed; it is tried again), `diverged` (a `ref` changed on both
sides: nothing moves until it is resolved), `historyWaits` (a rebase, merge, cherry-pick or revert is open on one side).

### `FolderRefusal`

Why `folders.map` made no mapping ([FolderMapOutcome.Refused](#foldermapoutcomerefused)).

| Value |
|---|
| `folderMissing` |
| `lineEndingsNeeded` |
| `uncommittedChanges` |
| `invalidIgnore` |
| `gitFailed` |

`lineEndingsNeeded` (the working tree has CRLF endings and the answers chose `none`), `uncommittedChanges` (`lf` chosen
while the tree has uncommitted changes), `invalidIgnore` (a pattern Mutagen would not read; the detail names it),
`gitFailed` (git failed in the local repository; its message in the detail).

### `HotkeyAction`

What a global shortcut does.

| Value |
|---|
| `toggleCard` |
| `newAgent` |
| `history` |

### `HotkeyModifiers` (flags)

| Value | Bit |
|---|---|
| `none` | 0 |
| `win` | 1 |
| `ctrl` | 2 |
| `alt` | 4 |
| `shift` | 8 |

### `InstallMethod`

How an agent got onto the machine: each way its official documentation (or its package managers) knows.

| Value |
|---|
| `native` |
| `npm` |
| `bun` |
| `legacyLocal` |
| `homebrew` |
| `winGet` |
| `systemPackage` |
| `standalone` |
| `script` |
| `other` |

### `Language`

| Value |
|---|
| `en` |
| `ru` |

### `LaunchAppKind`

What kind of app a launch method opens.

| Value | Meaning |
|---|---|
| `terminal` | A terminal emulator: the CLI runs in a new window or tab of it |
| `vsCode` | A VS Code build (Code, Insiders, VSCodium, Cursor): its integrated terminal, through the tray's extension |
| `jetBrains` | A JetBrains IDE: its integrated terminal, through the tray's plugin |
| `neovim` | LazyVim (Neovim with a LazyVim config; the method's name is LazyVim): a Snacks terminal in its bottom panel, through the tray's plugin (Neovim itself runs in a terminal) |

### `LaunchHelperState`

Whether an IDE has the tray's helper a launch in it needs.

| Value | Meaning |
|---|---|
| `notNeeded` | A terminal |
| `missing` | Not installed: a launch would open the folder and nothing else |
| `outdated` | Installed, older than the one the backend carries |
| `installed` | The backend's version is installed (a JetBrains IDE loads it after its next start) |

### `LaunchSettlement`

How a launch the clients wait on came out ([LaunchSettled](#launchsettled)).

| Value | Meaning |
|---|---|
| `opened` | The agent's runner attached: the agent opened in its terminal or IDE |
| `dropped` | The IDE launch was withdrawn: no helper picked it up, or the helper refused or failed it |
| `timedOut` | No runner attached in time; the agent may still open later |

### `LimitWindow`

| Value |
|---|
| `fiveHour` |
| `weekly` |
| `monthly` |

### `LineEndingChoice`

What a folder mapping does about a working tree with CRLF line endings (decision 19 of
`docs/remote-agents/PLAN.md`), asked once.

| Value |
|---|
| `none` |
| `lf` |
| `crlf` |

`none` (nothing asked: an LF tree, a folder without git), `lf` (the local repository was switched to LF: its own
`core.autocrlf=false`, `core.eol=lf`, the files checked out again), `crlf` (the tree keeps CRLF; the server's repository
has `core.autocrlf=true`).

### `MachineConnectionState`

How the local backend's link to a server stands ([MachineConnection](#machineconnection)).

| Value |
|---|
| `connecting` |
| `connected` |
| `unreachable` |
| `needsUpdate` |

`connecting` (`ssh … relay` and the hello, the first time or again after a loss), `connected` (its data is in the answers), `unreachable` (it could not be reached or refused the login: `problem` says why, `retryAt` when it is tried again), `needsUpdate` (its server part is of another build or protocol: `machines.update`, after which it connects again).

### `MemoryProblem`

Why the shared memory's store is not running ([MemoryInfo](#memoryinfo)).

| Value |
|---|
| `unsupported` |
| `download` |
| `hashMismatch` |
| `install` |
| `setup` |
| `start` |

`unsupported` (the store publishes no build for this system), `download` (the download failed or was cut short; the part kept goes on at the next try), `hashMismatch` (what came is not the pinned archive and was thrown away), `install` (the archive could not be unpacked), `setup` (the store's data folder could not be made or configured), `start` (the store did not start, does not answer, or stopped by itself).

### `MemoryState`

Where the shared memory's store stands ([MemoryInfo](#memoryinfo)).

| Value |
|---|
| `off` |
| `downloading` |
| `starting` |
| `running` |
| `failed` |

`off` (shared memory is not enabled), `downloading` (the pinned build is on its way: `downloadedBytes` of `downloadBytes`), `starting` (the data folder is prepared and the store is starting), `running` (it answers at `url`), `failed` (enabled, but not running: `problem` and `error` say why).

### `RootAccess`

How the setup login reaches root on the server, as the probe found it.

| Value |
|---|
| `root` |
| `sudoNoPassword` |
| `sudoPassword` |

### `ServerArchitecture`

The architectures the server part is built for (`uname -m` x86_64, aarch64).

| Value |
|---|
| `x64` |
| `arm64` |

### `ServerProblem`

Why a server's part could not be reached through `ssh … relay`.

| Value |
|---|
| `sshMissing` |
| `hostKeyUnknown` |
| `hostKeyChanged` |
| `authenticationFailed` |
| `unreachable` |
| `notInstalled` |
| `otherProtocol` |
| `otherBuild` |
| `failed` |

`sshMissing` (this computer has no ssh), `hostKeyUnknown`, `hostKeyChanged`, `authenticationFailed` (the key was refused), `unreachable`, `notInstalled` (the login worked, there is no server part), `otherProtocol` and `otherBuild` (the server part needs an update: `needsUpdate`), `failed` (anything else; `detail` says what).

### `SessionStatus`

| Value |
|---|
| `unknown` |
| `busy` |
| `idle` |
| `waiting` |

### `SetupAuth`

How the setup login proves itself.

| Value |
|---|
| `password` |
| `keyFile` |
| `sshConfig` |

`password`: ssh asks the tray's CLI for it (askpass), sudo gets it on stdin; `keyFile`: a private key on this computer, with an optional sudo password; `sshConfig`: what the user's own SSH configuration and agent offer for that host, with an optional sudo password.

### `SetupFailureReason`

Why a host-key read, a probe or a run failed. The failure's `detail` is the raw text behind it (scrubbed of the password), never a sentence for the user: the client words the reason.

| Value |
|---|
| `sshMissing` |
| `hostKeyUnknown` |
| `hostKeyChanged` |
| `authenticationFailed` |
| `passwordExpired` |
| `unreachable` |
| `sudoMissing` |
| `sudoPasswordNeeded` |
| `wrongPassword` |
| `notAllowed` |
| `requireTty` |
| `unsupportedOs` |
| `unsupportedArchitecture` |
| `oldGlibc` |
| `lowSpace` |
| `serviceUserTaken` |
| `foreignInstall` |
| `newerInstall` |
| `brokenInstall` |
| `notInstalled` |
| `archiveMissing` |
| `archiveDamaged` |
| `stepFailed` |
| `buildMismatch` |
| `verifyFailed` |
| `helperRefused` |
| `sessionExpired` |
| `busy` |
| `cancelled` |
| `failed` |

The ssh ones (`hostKeyUnknown`… `unreachable`) as for a relay ([relay.md](relay.md)); `passwordExpired`: change it in a terminal first; `sudoMissing`: not root and no sudo (use root); `sudoPasswordNeeded`: a key login gave no sudo password; `wrongPassword`, `notAllowed`, `requireTty`: sudo's refusals; `unsupportedOs` (Debian 12+, Ubuntu 22.04+), `unsupportedArchitecture`, `oldGlibc` (2.34+), `lowSpace` (2 GiB under /home); `serviceUserTaken`: an account `agents-toolkit` no record explains; `foreignInstall`, `newerInstall`, `brokenInstall`: only a clean helps; `notInstalled`: no server part of this tray (update, clean); `archiveMissing`: this tray carries no server archive for the architecture; `archiveDamaged`: its SHA-256 differed on arrival; `stepFailed`: a step's script failed (the detail is its output's end); `buildMismatch`, `verifyFailed`: the check after the install; `helperRefused`: the root helper did not run without a password (clean with a setup login); `sessionExpired`: probe again; `busy`: another run works on that session, server or address; `cancelled`: `machines.cancel` (a job already started on the server runs to its end).

### `SetupStep`

The steps of a setup, an update and a clean, in the order a setup runs them.

| Value |
|---|
| `probe` |
| `prepare` |
| `packages` |
| `serviceUser` |
| `linger` |
| `helper` |
| `upload` |
| `agent` |
| `record` |
| `verify` |
| `clean` |
| `confirm` |

A setup: `prepare` (the install record), `packages`, `serviceUser` (and its key), `linger`, `helper` (and its sudoers rule), `upload` (the server part), `agent` (one per agent), `record` (the build), `verify`. An update: `probe` (the service user's look), `upload`, `record`, `verify`. A clean: `clean`, `confirm`.

### `StepState`

Where a step of a run is.

| Value |
|---|
| `running` |
| `done` |
| `skipped` |
| `unavailable` |
| `failed` |

`running` (with `output`: a line it printed, one line a notification), `done`, `skipped` (nothing to do), `unavailable` (the server cannot have it: linger without systemd; the run goes on), `failed` (with `failure`; the run ends).

### `StopAction`

What Stop closes besides ending the agent: its tab, or the whole window that holds it (an IDE's window, closed by
its plugin; Windows Terminal's window with every tab in it). Elsewhere each agent has a window of its own.

| Value |
|---|
| `closeTab` |
| `closeWindow` |

### `SwitchBlock`

Why an install cannot be moved to another version from the app.

| Value |
|---|
| `homebrewKeepsNewest` |
| `systemPackage` |
| `unknownInstall` |
| `toolMissing` |

### `SyncChangeKind`

What a sync does to one file (or value) of the target.

| Value | Meaning |
|---|---|
| `added` | The source has it, the target not yet. |
| `replaced` | Both have it, with different contents: the source's replaces the target's. |
| `removed` | Only the target has it: the mirror removes it. |

### `SyncDirection`

Which way a sync with the agent's master copies (Settings › Subscriptions' Take from / Give to master).

| Value | Meaning |
|---|---|
| `fromMaster` | The master's items into the chosen subscription's folder. |
| `toMaster` | The chosen subscription's items into the master's folder. |

### `TerminalTarget`

| Value |
|---|
| `newWindow` |
| `newTab` |

### `TileColor`

A subscription tile's background: none, or one of a few soft tints.

| Value |
|---|
| `none` |
| `red` |
| `orange` |
| `yellow` |
| `green` |
| `teal` |
| `blue` |
| `purple` |
| `pink` |
| `gray` |

### `TileMode`

How the subscriptions are drawn above the selected one's details; the block keeps one size in every view.

| Value |
|---|
| `row` |
| `twoRows` |
| `list` |

### `ToolkitKind`

A kind of entries the shared toolkit keeps in step across the connected subscriptions (`docs/shared-toolkit/PLAN.md`);
its passes take them in this order.

| Value | Meaning |
|---|---|
| `skills` | Skill folders (the Agent Skills format all three agents read). |
| `rules` | Rules: a file each for Claude Code and Antigravity, a block of `AGENTS.md` for Codex. |
| `agents` | Subagents: a file each (`agents/*.md`, `agents/*.toml`, `config/agents/*.md`). |
| `servers` | MCP servers. |

### `ToolkitNoteKind`

What will not be the same under the target agent, for a client to word.

| Value | Meaning | `detail` |
|---|---|---|
| `agentOnlyFields` | A skill's frontmatter, or an MCP server's entry, has settings only its own agent reads; they are not carried. | their names, separated by `, ` |
| `shellInjection` | A skill runs a shell command as it loads (Claude Code's `` !`…` ``); another agent gets the text. |  |
| `agentVariables` | A skill takes arguments Claude Code's way (`$ARGUMENTS`, `${CLAUDE_…}`). |  |
| `codexMetadata` | A skill carries Codex's `agents/openai.yaml`, which only Codex reads. |  |
| `scopeLost` | A rule will be read more often than where it comes from: one for some files in Codex's one file (its files named in a line), one Antigravity loads on demand anywhere else. |  |
| `tooLarge` | Longer than the target agent reads: a rule file for Antigravity, `AGENTS.md` for Codex from this entry on. | the limit in bytes |
| `unsupported` | The target agent cannot have it (an SSE server outside Claude Code). |  |
| `protected` | The target has an entry of that name that a copy does not replace (a skill its account syncs from claude.ai). |  |

### `ToolkitVariantKind`

What choosing a conflict's variant does.

| Value | Meaning |
|---|---|
| `value` | The entry takes this value everywhere. |
| `removed` | The entry is removed everywhere. |
| `restore` | After a folder lost many entries at once: they are put back into that folder. |

### `ToolkitChangeKind`

| Value | Meaning |
|---|---|
| `added` | The folder gets an entry it has not got. |
| `replaced` | The folder's entry of that name is replaced (a backup is kept). |
| `removed` | The folder's entry is taken out (a backup is kept). |

### `NotHereReason`

Why a folder does not hold an entry of the toolkit.

| Value | Meaning |
|---|---|
| `unsupported` | The folder's agent cannot have it (an SSE server for Codex). |
| `protected` | The folder keeps an entry of that name that is not the toolkit's to replace (a skill synced from claude.ai). |
| `otherOs` | It would not run on the folder's machine (a program named by a Windows path, on Linux). |

### `ToolkitHistoryCause`

What made a recorded change of the toolkit's set.

| Value | Meaning |
|---|---|
| `started` | The history began, or was cleared: every entry the set held then. |
| `pass` | An edit, addition or removal in a connected folder, carried to the others. |
| `merge` | The first merge when the toolkit was turned on. |
| `join` | A subscription joined the toolkit that was on. |
| `resolve` | A conflict was settled. |
| `restore` | An entry's version was put back (`toolkit.restore`). |
| `undo` | A change was undone (`toolkit.undo`). |
| `off` | The toolkit was turned off; no entries. |

### `ToolkitHistoryChange`

| Value |
|---|
| `added` |
| `changed` |
| `removed` |

### `ToolkitTextKind`

Which part of an entry a text of its diff is.

| Value | Meaning |
|---|---|
| `file` | A skill's file; the name is its path in the skill. |
| `body` | A rule's text. |
| `instructions` | A subagent's instructions. |
| `settings` | The entry's fields, one per line; an MCP server's variables and headers as their names and `••••` with 4 hex of the value's SHA-256. |
| `native` | The entry as one agent writes it; the name is the agent's format. |
| `hiddenNative` | An MCP server as one agent writes it, only as `••••` and 8 hex of its SHA-256: it holds the values. |

### `ToolkitDiffLineKind`

| Value |
|---|
| `context` |
| `added` |
| `removed` |

## Closed hierarchies

### `FolderMapOutcome`

What `folders.map` came to.

| `kind` | Case |
|---|---|
| `review` | [FolderMapOutcome.Review](#foldermapoutcomereview) |
| `mapped` | [FolderMapOutcome.Mapped](#foldermapoutcomemapped) |
| `refused` | [FolderMapOutcome.Refused](#foldermapoutcomerefused) |

### `LaunchOutcome`

What starting a terminal came to: started, or why not (the service has logged it).

| `kind` | Case |
|---|---|
| `started` | [LaunchOutcome.Started](#launchoutcomestarted) |
| `folderMissing` | [LaunchOutcome.FolderMissing](#launchoutcomefoldermissing) |
| `cliMissing` | [LaunchOutcome.CliMissing](#launchoutcomeclimissing) |
| `agentNotFound` | [LaunchOutcome.AgentNotFound](#launchoutcomeagentnotfound) |
| `appMissing` | [LaunchOutcome.AppMissing](#launchoutcomeappmissing) |
| `helperMissing` | [LaunchOutcome.HelperMissing](#launchoutcomehelpermissing) |
| `failed` | [LaunchOutcome.Failed](#launchoutcomefailed) |
| `folderNotMapped` | [LaunchOutcome.FolderNotMapped](#launchoutcomefoldernotmapped) |
| `accessNotGiven` | [LaunchOutcome.AccessNotGiven](#launchoutcomeaccessnotgiven) |

### `SessionStopOutcome`

What stopping a session did.

| `kind` | Case |
|---|---|
| `notRunning` | [SessionStopOutcome.NotRunning](#sessionstopoutcomenotrunning) |
| `stopped` | [SessionStopOutcome.Stopped](#sessionstopoutcomestopped) |
| `failed` | [SessionStopOutcome.Failed](#sessionstopoutcomefailed) |

### `SwitchPlan`

How an install moves to another version.

| `kind` | Case |
|---|---|
| `run` | [SwitchPlan.Run](#switchplanrun) |
| `replaceAgy` | [SwitchPlan.ReplaceAgy](#switchplanreplaceagy) |
| `removeFiles` | [SwitchPlan.RemoveFiles](#switchplanremovefiles) |
| `unsupported` | [SwitchPlan.Unsupported](#switchplanunsupported) |

## Objects

### Account

A subscription of Claude, Codex or Antigravity. The main one of each agent is its CLI's own login and folder (~/.claude or CLAUDE_CONFIG_DIR; CODEX_HOME or ~/.codex; ~/.gemini). The others each have a folder of their own in the app's data folder (`AppPaths.FolderFor`; Claude's as its CLAUDE_CONFIG_DIR, Codex's as its CODEX_HOME, Antigravity's as its --gemini_dir), where their own sign-in, settings and sessions live.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  |  |
| `name` | string |  |  |
| `isMain` | boolean |  |  |
| `createdAt` | date-time |  |  |
| `agent` | [AgentKind](#agentkind) |  |  |
| `isMaster` | boolean |  | The agent's master on its machine: a new subscription copies its folder's items from it, the sync compares with it (`subscriptions.setMaster`). One per agent and machine; a client that finds none of an agent marked (a server of an earlier version) treats the main one as the master. |
| `sharedMemory` | boolean |  | Connected to the shared memory (`subscriptions.setSharedMemory`): while shared memory is enabled on its machine, the store's entries are kept in its folder. True until it is switched off, and when left out. |
| `sharedToolkit` | boolean |  | Connected to the shared toolkit (`subscriptions.setSharedToolkit`): while the toolkit is enabled, its folder's skills, rules, subagents and MCP servers are kept in step with the other connected folders. True until it is switched off, and when left out. |
| `machineId` | string | yes | The machine the subscription belongs to; left out for this computer. Ids are unique within a machine. |

### AccountUsage

The known limits of a subscription or agent login, newest values first observed at `ObservedAt`. A scan's `usage` keys it by its subscription's key ([README](README.md#machines)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `accountId` | string |  |  |
| `windows` | [UsageWindow](#usagewindow)[] |  |  |
| `observedAt` | date-time |  |  |
| `plan` | string | yes | The plan the source reported (Codex, Antigravity); Claude's comes from its credentials. |
| `machineId` | string | yes | The machine of the subscription; left out for this computer. |

### AccountsChange

A change to the subscriptions: the new state, or why the change was refused.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `value` | [AccountsState](#accountsstate) | yes |  |
| `error` | [AccountError](#accounterror) | yes |  |

### AccountsState

Every subscription, with the default one of each agent: `DefaultAccountId` for Claude (the name it always had in accounts.json), `DefaultCodexAccountId` and `DefaultAntigravityAccountId`. Ids are unique across agents; names are unique within an agent. Every change returns a new state, or why it was refused (`AccountsChange`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `accounts` | [Account](#account)[] |  | This computer's, then every server's the backend has ([README](README.md#a-servers-data)), each with its `machineId`. |
| `defaultAccountId` | string |  | The default Claude subscription: the subscription's key: its id, `<machineId>/<id>` for a server's ([README](README.md#machines)). One not listed (a server's while it is not) means this computer's main one. |
| `defaultCodexAccountId` | string |  | The same for Codex. |
| `defaultAntigravityAccountId` | string |  | The same for Antigravity. |

### ActiveSession

A running agent session as the card shows it.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `pid` | integer |  |  |
| `sessionId` | string |  |  |
| `title` | string |  |  |
| `status` | [SessionStatus](#sessionstatus) |  |  |
| `cwd` | string |  |  |
| `accountId` | string |  |  |
| `contextPercent` | integer | yes |  |
| `usedTokens` | integer | yes |  |
| `windowTokens` | integer | yes |  |
| `model` | string | yes |  |
| `startedAt` | date-time |  |  |
| `procStart` | integer | yes |  |
| `agent` | [AgentKind](#agentkind) |  |  |
| `machineId` | string | yes | The machine the session runs on; left out for this computer. With `pid` it names the session. |
| `launch` | string | yes | A server's session that runs in the tray's tmux: the launch that started it (32 hex digits), which names its tmux session and the local terminal that shows it (a server's backend sets it from the session's runner, [runner.md](runner.md#a-servers-session)) |
| `detached` | boolean | yes | `true` for a server's session in the tray's tmux that no terminal here shows (closed, its connection lost, this computer restarted): a click attaches one again ([`sessions.attach`](methods.md#sessionsattach)); left out otherwise, never `false` |
| `headless` | boolean | yes | `true` for an agent another one runs without a terminal ([`launch.runHeadless`](methods.md#launchrunheadless)): no window to bring forward; [`sessions.stop`](methods.md#sessionsstop) ends the run. A run the agent's own files do not tell of has the run's id as its `sessionId` and the prompt's first line as its title. Left out otherwise, never `false` |

### AgentFeed

One agent's version list and when it was fetched.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  |  |
| `list` | [VersionList](#versionlist) |  |  |
| `fetchedAt` | date-time |  |  |

### AgentInstall

One install of an agent: how it was installed, the file the tray would run, its version (null when unknown), the versions kept on disk next to it (Claude's versions folder, Codex's releases, the app's Antigravity backups) and its package id (npm package, Homebrew cask or WinGet id).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  |  |
| `method` | [InstallMethod](#installmethod) |  |  |
| `executable` | string |  |  |
| `version` | string | yes |  |
| `keptVersions` | string[] |  |  |
| `packageId` | string | yes |  |
| `machineId` | string | yes | The machine the install is on; left out for this computer. |

### AgentInstalls

Every install of one agent found on the machine, in the order they were found.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  |  |
| `installs` | [AgentInstall](#agentinstall)[] |  |  |
| `onPath` | string | yes | What a terminal runs for the agent's command: the first match on PATH, or null. |
| `daemonVersion` | string | yes |  |
| `machineId` | string | yes | The machine the installs were found on; left out for this computer. |

### AgentLaunchConfigs

One agent's configurations in their order, the agent's default (null = none: a plain launch) and each subscription's own choice (`Subscriptions`: a configuration's id, or `NoneChoice`; a subscription not listed follows the agent's default).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `items` | [LaunchConfig](#launchconfig)[] |  |  |
| `defaultId` | string | yes |  |
| `subscriptions` | map&lt;string, string&gt; |  |  |
| `machineId` | string | yes | The machine whose agent these configurations launch; left out for this computer. |

### AgentVersionPref

One agent's choices on the versions page: the install the tray runs (its executable; null = the one the locator picks) and the version its updates were frozen at (null = not frozen by the app), which tells when it moved on anyway.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `install` | string | yes |  |
| `pinned` | string | yes |  |

### AppConfig

The app's settings, stored in the settings database (AgentsToolkit.Persistence): the plain values in general_settings, each collection in a table of its own. The stored servers and folder mappings are not on the wire ([README](README.md#json)): `machines.list` gives the machines.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `language` | [Language](#language) |  |  |
| `home` | string |  | The user's home folder: where agents start until a folder is pinned or used. Not saved. |
| `terminal` | [TerminalTarget](#terminaltarget) |  | Windows Terminal: a new window or a tab of the last window. |
| `terminalApp` | string | yes | Linux: the terminal emulator to start agents in; null picks one (see LinuxTerminals). |
| `defaultAgent` | [AgentKind](#agentkind) |  | The agent "New agent" starts; the card's agent switch changes it. |
| `pinnedFolder` | string | yes | Where new agents always start; null = the last folder. |
| `lastFolder` | string | yes | The folder a new agent was last started in from the app. |
| `hotkeys` | [Hotkeys](#hotkeys) |  |  |
| `subscriptionView` | [TileMode](#tilemode) | yes |  |
| `tiles` | map&lt;string, [TileLook](#tilelook)&gt; |  | By the subscription's key: its id, `<machineId>/<id>` for a server's ([README](README.md#machines)). |
| `history` | [HistoryFolders](#historyfolders) |  |  |
| `hiddenFolders` | string[] |  | Folders left out of "New agent in" (the card's folder menu, the tray's submenu, the default folder's choices) and unticked in Settings › Launch › Folders; the default folder itself never is. |
| `telemetry` | string[] |  | The agents' telemetry switches left on, by id: `claude-telemetry` (`DISABLE_TELEMETRY`), `claude-error-reports` (`DISABLE_ERROR_REPORTING`), `codex-analytics` (`-c analytics.enabled=false`). Every switch not listed is off: a launch from the tray sets the variable or passes the option. Unknown ids are dropped. |
| `pinnedSessions` | [PinnedSession](#pinnedsession)[] |  |  |
| `versions` | map&lt;[AgentKind](#agentkind), [AgentVersionPref](#agentversionpref)&gt; |  |  |
| `launchConfigs` | map&lt;[AgentKind](#agentkind), [AgentLaunchConfigs](#agentlaunchconfigs)&gt; |  |  |
| `launchMethods` | [LaunchMethods](#launchmethods) |  | Where agents start: the default launch method and each subscription's own. |
| `stopAction` | [StopAction](#stopaction) |  | What Stop closes besides the agent; `closeTab` by default. |
| `sharedMemory` | boolean |  | Shared memory is wanted on this computer: the backend runs the store while it is set. Changed by [`memory.setEnabled`](methods.md#memorysetenabled), not by `settings.apply`; false when left out. |
| `sharedToolkit` | boolean |  | The shared toolkit is enabled on this computer. Changed by [`toolkit.enable`](methods.md#toolkitenable) and [`toolkit.disable`](methods.md#toolkitdisable), not by `settings.apply`; false when left out. |
| `agentTokens` | [AgentToken](#agenttoken)[] |  | The tokens for the tray's MCP server: what this computer's agents may do with other agents ([docs/mcp-tokens](../mcp-tokens/PLAN.md)); without their texts. |
| `browsers` | [SubscriptionBrowser](#subscriptionbrowser)[] |  | Each subscription's browser profile, by its key. A Claude subscription of this computer with one starts with Claude in Chrome on. |

### AgentToken

A token for the tray's MCP server. A subscription is in one of them at most: the first that names it keeps it. A new
token gets its text when the draft that holds it is saved ([`settings.agentToken`](methods.md#settingsagenttoken)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | Made by the client with the token (32 hexadecimal digits) and never used again. |
| `name` | string |  | At most 32 characters. |
| `allowed` | object |  | `open` (boolean): open sessions with a prompt; `send` (boolean): also send that prompt, nothing without `open`; `headless` (boolean): run agents without a terminal. |
| `subscriptions` | string[] |  | The ids of this computer's subscriptions whose settings the tray writes it into. |
| `skill` | boolean |  | Their agents also get the skill that tells when and how to use the server (`agents-toolkit` among a subscription's skills); false when left out. |

### AgentTokenText

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `token` | string |  | The token itself. |
| `entry` | string |  | The tray's MCP server with the token as JSON (`mcpServers`); empty while the token allows nothing. |

### BackendHello

What a client says first: the protocol it speaks, who it is (for the backend's log) and its build.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `protocol` | integer |  |  |
| `client` | string |  |  |
| `build` | string | yes |  |

### BackendInfo

What a client learns about the backend once: the data folder it keeps (shown in the settings, opened from them), and whether its changes are saved (false when the settings database could not be read, or for made-up data).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `dataDir` | string |  |  |
| `savesChanges` | boolean |  |  |

### BackendWelcome

The backend's answer to `BackendHello`: its protocol, its build (`BackendBuild`), what it is, and its state now.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `protocol` | integer |  |  |
| `info` | [BackendInfo](#backendinfo) |  |  |
| `state` | [PublishedState](#publishedstate) |  |  |
| `build` | string | yes |  |


### BrowserInventory

The browsers found on this computer (`browsers.list`); none when neither is installed.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `browsers` | [InstalledBrowser](#installedbrowser)[] |  | Chrome, then Edge. |

### BrowserProfile

A browser profile: the browser and the profile's folder under its user data folder (`Default`, `Profile 2`, …), as
`--profile-directory` takes it: one path segment, no separators or control characters.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `browser` | [BrowserKind](#browserkind) |  |  |
| `folder` | string |  |  |

### BrowserProfileInfo

A profile of an installed browser as its `Local State` lists it.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | string |  | The profile's folder (`--profile-directory`). |
| `name` | string |  | The name the browser shows for it. |
| `hasClaudeExtension` | boolean |  | Claude in Chrome is installed in it (its sign-in cannot be read). |
### CleanData

The data a clean removes besides the server part: the clean dialog's checkboxes, all ticked by default. With all three the service user and its home go too; with fewer the account stays with what was left unticked, and the install record stays as `cleaned`.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `signIns` | boolean |  | The agents' sign-ins and the server part's subscriptions and database. |
| `transcripts` | boolean |  | The agents' sessions and transcripts, the status records. |
| `projects` | boolean |  | The copies of local folders (`~/projects`). |

### CopyRefs

A repository's refs as the history exchange compares them (`machine.copies.refs`, the machine protocol: [relay.md](relay.md#a-machines-copies)): `HEAD`,
`refs/heads/*` and `refs/tags/*` → an object id, or for a `HEAD` on a branch `ref:<branch>`. A `HEAD` on a branch with no
commit yet is left out.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `refs` | map<string, string> |  |  |
| `busy` | string | yes | What is open in the repository (`rebase-merge`, `rebase-apply`, `MERGE_HEAD`, `CHERRY_PICK_HEAD`, `REVERT_HEAD`): the exchange waits. |

### CopySetup

How a server's copy is set up (`machine.copies.prepare`, the machine protocol: [relay.md](relay.md#a-machines-copies)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `repository` | bool |  | Git in the copy (`git init` when missing). |
| `lineEndings` | [LineEndingChoice](#lineendingchoice) |  | `crlf`: the copy's repository gets `core.autocrlf=true`. |
| `userName` | string | yes | The identity the copy's commits carry: the local repository's `user.name`. |
| `userEmail` | string | yes | Its `user.email`. |

### CrlfFacts

A repository whose working tree has CRLF endings git stores as LF ([FolderReview](#folderreview)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `files` | integer |  | How many files git converts (`git ls-files --eol`: `i/lf w/crlf`). |
| `uncommitted` | bool |  | The tree has uncommitted changes: `lf` is refused until they are committed. |

### DefaultChoice

The default subscription or login: its tile's id and its agent.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | The subscription's key: its id, `<machineId>/<id>` for a server's ([README](README.md#machines)). |
| `agent` | [AgentKind](#agentkind) |  |  |

### EnvVariable

An environment variable a configuration sets for the agent's process.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `name` | string |  |  |
| `value` | string |  |  |

### ExistingInstall

A server part a probe found, by its install record (the data of the existing-install dialog).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ExistingInstallKind](#existinginstallkind) |  |  |
| `build` | string | yes | The build it records; left out when none is recorded. |
| `userCreated` | boolean |  | Its setup created the service user (a full clean removes it). |
| `packagesAdded` | string[] |  | The packages its setup added, dependencies included. |

### FolderAnswers

The user's answers to a [FolderReview](#folderreview) (`folders.map`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `ignores` | string[] |  | The mapping's own patterns. |
| `lineEndings` | [LineEndingChoice](#lineendingchoice) |  | `lf` or `crlf` when the review had `crlf` facts, else `none`. |

### FolderConflict

A path the two sides changed in different ways: both kept as they are until it is resolved (`folders.resolve`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `path` | string |  | Relative to the folder, `/` between its parts. |
| `kind` | [FolderConflictKind](#folderconflictkind) |  |  |
| `local` | [FolderSide](#folderside) |  | This computer's side. |
| `server` | [FolderSide](#folderside) |  | The server's side. |

### FolderMapOutcome.Mapped

The mapping is stored (or was already); its first pass goes on in the background.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | [FolderState](#folderstate) |  | Its state now. |

### FolderMapOutcome.Refused

No mapping was made and nothing was changed.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `reason` | [FolderRefusal](#folderrefusal) |  |  |
| `detail` | string |  | The raw text behind it (the pattern, git's message). |

### FolderMapOutcome.Review

Asked without answers: what the mapping would do. Nothing was stored or run.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | [FolderReview](#folderreview) |  |  |

### FolderPin

Where new agents start: always `Folder`, or the last used folder when it is null.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | string | yes |  |

### FolderProblem

A mapping's problem, typed ([FolderState](#folderstate)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [FolderProblemKind](#folderproblemkind) |  |  |
| `detail` | string |  | The raw text behind it (Mutagen's or git's); never prose. |
| `path` | string | yes | The path a `scan` or `transition` problem is about. |
| `ref` | string | yes | The ref a `diverged` problem is about (`HEAD`, `refs/heads/main`…). |
| `local` | string | yes | A diverged ref's value here (an object id, or `ref:<branch>` for a `HEAD`); left out when it is not there. |
| `server` | string | yes | Its value on the server, the same way. |

### FolderProgress

How far a download or a pass has come ([FolderState](#folderstate)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `files` | integer |  | Files so far (0 for a download). |
| `bytes` | integer |  | Bytes so far. |
| `totalFiles` | integer | yes | Of how many, when known. |
| `totalBytes` | integer | yes | Of how many bytes, when known. |

### FolderResolution

How one conflict is resolved (`folders.resolve`): a file conflict by its `path`, or a diverged ref by its `ref` (exactly
one of the two). The losing side's version is moved aside, never deleted: a file into a backup folder on its own
machine (here `<data>/folders/aside/<mapping>/<time>/`, on the server `~/.local/share/AgentsToolkit/folders/aside/<copy>/<time>/`),
a ref's value under `refs/agents-tray/kept/<ref>` in that side's repository.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `keep` | [FolderKeep](#folderkeep) |  |  |
| `path` | string | yes | A conflict's `path`. |
| `ref` | string | yes | A diverged problem's `ref`. |

### FolderReview

What a new mapping would do, for the user to confirm before the first pass (`folders.map` without answers).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `machineId` | string |  |  |
| `localFolder` | string |  |  |
| `repository` | bool |  | The folder is a git repository: its history is exchanged too. |
| `gitIgnores` | string[] |  | Git's ignore rules as Mutagen's patterns, then exceptions for the files git tracks although a rule matches them (shown, not edited; empty without git). |
| `ignores` | string[] |  | The proposed own patterns: none for a repository, the default list for a folder without git. |
| `ignoredNow` | string[] |  | The paths git ignores now (folders end with `/`), at most 200. |
| `crlf` | [CrlfFacts](#crlffacts) | yes | The working tree has CRLF endings git converts: the answers must choose `lf` or `crlf`. |

### FoldersChange

The mappings changed (the notification `folders.changed`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folders` | [FolderState](#folderstate)[] |  | As `folders.list` gives them now. |

### FolderSide

One side of a [FolderConflict](#folderconflict): what its path is there now.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [FolderEntryKind](#folderentrykind) |  |  |
| `digest` | string | yes | A file's content hash (hex). |
| `executable` | bool |  | A file with the executable bit (where the side's file system keeps one). |

### FolderState

A folder mapping as the clients see it (`folders.list`, `folders.changed`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `machineId` | string |  | The server of the copy. |
| `localFolder` | string |  | The folder on this computer, as the mapping keys it. |
| `serverFolder` | string |  | The copy on the server (a full POSIX path). |
| `activity` | [FolderActivity](#folderactivity) |  |  |
| `preparing` | [FolderPreparation](#folderpreparation) | yes | What a `preparing` mapping waits for. |
| `progress` | [FolderProgress](#folderprogress) | yes | The download's or the pass's progress, while one goes on. |
| `conflicts` | [FolderConflict](#folderconflict)[] |  |  |
| `problems` | [FolderProblem](#folderproblem)[] |  |  |
| `gitIgnores` | string[] |  | What git ignores in the folder, as Mutagen's patterns, with the tracked files' exceptions at the end (read again when a `.gitignore` changes); empty without git. |
| `ignores` | string[] |  | The mapping's own patterns, after git's (additions; exceptions start with `!`). |
| `lineEndings` | [LineEndingChoice](#lineendingchoice) |  |  |
| `repository` | bool |  | The folder is a git repository: its history is exchanged. |
| `exchangedAt` | date-time | yes | When the history was last exchanged (checked both ways), whether or not a ref moved. |
| `syncedAt` | date-time | yes | When the files were last brought in step by a pass that moved something. Kept from run to run in the data folder (`folders/marks.json`), not in the settings. |
| `syncedFrom` | [FolderSource](#foldersource) | yes | Which side that pass's changes came from. Mutagen keeps no record of it: the side is the one that was not receiving (this computer's receiving is seen in Mutagen's staging folder); a deletion alone moves no content and is told as `local`. |
| `historyMovedAt` | date-time | yes | When an exchange last moved a ref (a commit, a branch, a tag). |
| `historyMovedFrom` | [FolderSource](#foldersource) | yes | Which side's history that exchange brought to the other. |

### FolderSource

Which side of a folder mapping a synchronized change came from: `local` (this computer's folder), `server` (the copy),
`both` (both sides changed in the same pass).

### FreezeState

Whether an agent's updates are frozen, and the files or keys that say so (for the settings page's help).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `isFrozen` | boolean |  |  |
| `places` | string[] |  |  |

### HelperInstallOutcome

What installing the tray's helper into an IDE came to (`launch.installHelper`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `state` | [LaunchHelperState](#launchhelperstate) |  | The helper's state in the IDE afterwards. |
| `restartNeeded` | boolean |  | The IDE loads it only after its next start (a JetBrains IDE). |
| `error` | string | yes | Why it failed (the IDE's own words when it gave any); null when it was installed. |

### HelperSilence

An IDE launch no helper picked up in time (`launch.helperSilent`): the IDE opened the folder, the agent did not start.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `appId` | string |  | The IDE's [LaunchApp](#launchapp) `id`. |
| `folder` | string |  |  |
| `launch` | string | yes | The launch's id (`started`'s `launchId`). |

### HistoryFolders

Config `history` on the wire: project folders the session history treats apart. A pinned folder's tab comes right after "All", in pin order; a hidden folder leaves the history with its sessions; a folder is pinned or hidden, never both.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `pinned` | string[] | yes |  |
| `hidden` | string[] | yes |  |

### HostKeyOffer

A server's host key as it presents it now, for the user to confirm before the first login.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `address` | string |  |  |
| `port` | integer |  |  |
| `trusted` | boolean |  | The tray's or the user's known hosts trust it already. |
| `keyType` | string | yes | `ssh-ed25519`, `ecdsa-sha2-nistp256`…; left out when no key came. |
| `fingerprint` | string | yes | As ssh shows it: `SHA256:` and base64. |
| `failure` | [SetupFailure](#setupfailure) | yes | Why no key came. |

### Hotkey

A global shortcut: modifiers and one key, written as Windows writes them ("Win+Ctrl+Alt+Shift+A"). It needs Ctrl, Alt or Win: Shift alone would only change what a key types.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `modifiers` | [HotkeyModifiers](#hotkeymodifiers) |  |  |
| `key` | string |  |  |

### Hotkeys

The global shortcuts (config `hotkeys`); each action has at most one, and no two share one.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `toggleCard` | [Hotkey](#hotkey) | yes |  |
| `newAgent` | [Hotkey](#hotkey) | yes |  |
| `history` | [Hotkey](#hotkey) | yes |  |

### InstalledBrowser

A browser found on this computer and its profiles, the default one first.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `browser` | [BrowserKind](#browserkind) |  |  |
| `profiles` | [BrowserProfileInfo](#browserprofileinfo)[] |  |  |

### LaunchApp

An app found on this machine that agents can start in (a launch method): a terminal or an IDE.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | Its code, what the settings store: lower-case words joined by dashes, one per app on every system (`windows-terminal`, `console`, `mac-terminal`, `iterm2`, `ghostty`, `wezterm`, `kitty`, `alacritty`, `linux-terminal`, a Linux emulator's program name, `vscode`, `vscode-insiders`, `vscodium`, `cursor`, a JetBrains IDE: `rider`, `idea`, `webstorm`, `pycharm`, `clion`, `goland`, `phpstorm`, `rubymine`, `rustrover`, `datagrip`, `dataspell`, `aqua`, else `jetbrains-<product code>`). |
| `kind` | [LaunchAppKind](#launchappkind) |  |  |
| `name` | string |  | Its own name, as the system shows it ("Windows Terminal", "Rider 2026.3"); `linux-terminal`'s is the terminal Launch › Terminal resolves to. |
| `path` | string |  | The program the backend starts, or the app bundle (macOS). |
| `icon` | string | yes | Where a client reads the app's icon: an executable, an app bundle, an image file (a JetBrains IDE's SVG), or a name in the icon theme (Linux); null = the client's own glyph for the kind. |
| `version` | string | yes | The app's version when the scan read one. |
| `helper` | [LaunchHelperState](#launchhelperstate) |  |  |
| `restartPending` | boolean | yes | True while the IDE has not loaded the plugin `launch.installHelper` just put in (a JetBrains IDE loads it at its next start; until a helper of it attaches): the Method page shows a yellow sign asking for a restart. A launch in it waits and opens once the IDE is back. |

### LaunchAppsSnapshot

The launch methods this machine has (`launch.apps`), in the order the settings list them: the system's terminal first, then the other terminals, then the IDEs.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `apps` | [LaunchApp](#launchapp)[] |  |  |
| `systemId` | string |  | The system's terminal (`windows-terminal`, `mac-terminal`, `linux-terminal`): the method of a launch while no default is chosen; listed in `apps` even when its program is missing. |

### LaunchArgument

A flag a configuration passes to the agent: `--model opus`, or a switch without a value (`--verbose` ).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `flag` | string |  |  |
| `value` | string | yes |  |

### LaunchCommand

What a backend would run in a terminal for a sign-in or a CLI's install, switch or uninstall, without opening one (`machine.commands.*`, the machine protocol: [relay.md](relay.md#what-a-machines-terminals-would-run)): the command, or why there is none. One of the two is there.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `spec` | [ProcessStartSpec](#processstartspec) | yes | The program by its absolute path, its arguments, the variables it needs, its folder (the home folder). |
| `refusal` | [LaunchOutcome](#launchoutcome) | yes | Why there is no command (`cliMissing`, `agentNotFound`, `failed`). |

### LaunchConfig

A named launch configuration of one agent, like an IDE's run configuration: its flags in order and its environment variables. Compared by value.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  |  |
| `name` | string |  |  |
| `arguments` | [LaunchArgument](#launchargument)[] |  |  |
| `environment` | [EnvVariable](#envvariable)[] |  |  |

### LaunchMethodChoice

A subscription's own launch method instead of the default.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  |  |
| `accountId` | string |  | The subscription's key: its id, `<machineId>/<id>` for a server's ([README](README.md#machines)). |
| `appId` | string |  | A [LaunchApp](#launchapp) `id`. |

### LaunchMethods

Where agents start (Settings › Launch › Method): the default method and each subscription's own. Codes only: whether the app is there is the scan's business. A launch on a subscription uses its own choice, else `defaultId`, else the system's terminal ([LaunchAppsSnapshot](#launchappssnapshot) `systemId`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `defaultId` | string | yes | The default method's code; null = the system's terminal. |
| `subscriptions` | [LaunchMethodChoice](#launchmethodchoice)[] |  | One per subscription at most, by agent then id. |

### LaunchOutcome.AgentNotFound

The agent's executable is nowhere (Windows, Linux; on macOS the CLI looks again with a full PATH).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  |  |
| `command` | string |  |  |

### LaunchOutcome.AppMissing

The launch method (a terminal or an IDE) is not on this machine any more.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `appId` | string |  |  |

### LaunchOutcome.CliMissing

The tray's CLI, which the terminal runs, is not where it should be.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `path` | string |  |  |

### LaunchOutcome.Failed

The terminal did not start, or the request was not one a terminal could take.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `error` | string |  |  |

### LaunchOutcome.FolderMissing

The folder the agent was to start in is gone.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | string |  |  |

### LaunchOutcome.FolderNotMapped

A launch on a server in a folder that has no copy there yet: nothing was started. The client confirms the review
(`folders.map` with answers) and launches again.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `review` | [FolderReview](#folderreview) |  |  |

### LaunchOutcome.AccessNotGiven

A launch on a server without the user's word on what the server may have of this computer's: nothing was started. The
client asks and launches again with the answer (`access` of [LaunchRequest](#launchrequest)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `offer` | [ServerAccessOffer](#serveraccessoffer) |  |  |

### LaunchOutcome.HelperMissing

The IDE lacks the tray's helper (Settings › Launch › Method installs it).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `appId` | string |  |  |
| `name` | string |  | The IDE's name, for the message. |

### LaunchOutcome.Started

The terminal or the IDE took the launch.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `launchId` | string | yes | Names the launch in `launch.settled`, which tells when its agent opened; an agent's launch (`launch.launch`) has one, the other terminals (a sign-in, an install) none. |

### LaunchSettled

A launch answered as started has come out (`launch.settled`): its agent opened, its IDE launch was dropped, or its time is up. A terminal's launch settles when a runner of its agent, subscription and folder attaches (the oldest such launch first), an IDE's when the runner of its launch id does.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `launch` | string |  | The launch's id, as `started`'s `launchId` gave it. |
| `settlement` | [LaunchSettlement](#launchsettlement) |  |  |

### OpenedSession

A session opened for an agent with a prompt ([`launch.openSession`](methods.md#launchopensession)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `launch` | [LaunchOutcome](#launchoutcome) |  | What the launch came to. |
| `prompt` | string | yes | `sent`: it stood in the input and Enter was pressed on it; `typed`: the input shows it; `folded`: the input holds it behind the agent's placeholder; `waiting`: not typed yet, the tray goes on trying; `notTyped`: the session opened, the prompt did not get in; `notOpened`: no session opened in time; `unsupported`: the session's runner cannot type (no pseudo terminal could be made). Left out when nothing was started. |
| `promptFile` | string | yes | The file that holds a prompt too long for the input (on the session's machine). |
| `ticket` | string | yes | The machine protocol's: names the session to `machine.launches.prompt`, on a server its tmux session too ([relay.md](relay.md#the-machine-protocol)). Left out in what a client is answered. |

### UntypedPrompt

A prompt that did not get into the input of the session opened for it (`launch.promptNotTyped`): the clients offer it to
copy.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  |  |
| `accountId` | string |  | The subscription. |
| `folder` | string |  | The session's folder, on its machine. |
| `outcome` | string |  | `notTyped`, `notOpened` or `unsupported`, as [OpenedSession](#openedsession) `prompt`. |
| `prompt` | string |  | The whole prompt, also when the input was to name its file. |
| `machineId` | string | yes | The session's machine; left out for this computer. |

### HeadlessRun

An agent run without a terminal ([`launch.runHeadless`](methods.md#launchrunheadless)).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | 32 hex digits. |
| `agent` | [AgentKind](#agentkind) |  |  |
| `accountId` | string |  | The subscription. |
| `folder` | string |  |  |
| `startedAt` | date-time |  |  |
| `state` | string |  | `running`, `done`, `failed`, `stopped` (on request), `timedOut` (an hour). |
| `endedAt` | date-time | yes |  |
| `sessionId` | string | yes | The agent's session, which can be resumed in a terminal. |
| `answer` | string | yes | The final answer of a run that is `done`. |
| `error` | string | yes | Why there is none. |

### ServerAccessOffer

What a server could have of this computer's, asked before an agent starts there (`docs/server-access/PLAN.md`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `machineId` | string |  | The server. |
| `servers` | array of [OfferedServer](#offeredserver) |  | The shared toolkit's MCP servers, in alphabetical order. |
| `guides` | integer |  | How many skills, rules and subagents the shared toolkit holds. |
| `memory` | boolean |  | The shared memory is on here. |
| `agentSessions` | boolean |  | Agents may open or run others here. |
| `last` | [ServerAccessAnswer](#serveraccessanswer) |  | The answer to the server's last question, without what is not offered any more. |

### ServerAccessAnswer

What the user lets a server have for one launch.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `servers` | array of string |  | MCP servers of the shared toolkit, by name. |
| `guides` | boolean |  | The shared toolkit's skills, rules and subagents. |
| `memory` | boolean |  | The shared memory. |
| `agentSessions` | boolean |  | Its agents may open and run others there. |

### OfferedServer

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `name` | string |  |  |
| `hasSecrets` | boolean |  | It has variables or headers, or its arguments or address look as if they held a key. The values are never told. |

### LaunchRequest

Start an agent in `Folder`, optionally resuming a session. The subscription (`AccountId`) matters for Claude and Codex; Antigravity uses its own login.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | string |  |  |
| `accountId` | string |  |  |
| `resumeSessionId` | string | yes |  |
| `agent` | [AgentKind](#agentkind) |  |  |
| `signIn` | boolean |  | Run the agent's sign-in instead (Codex: `codex login`; Antigravity: `agy`, which asks itself). |
| `configId` | string | yes | The agent's launch configuration (flags, variables) the CLI looks up in the settings; null = none. |
| `machineId` | string | yes | The machine the agent runs on (the subscription's); left out for this computer. |
| `callId` | string | yes | The client's id of this call, which [`launch.cancel`](methods.md#launchcancel) names while the call waits (a server's launch, for its folder's first copy); left out for a call that is not cancelled. |
| `ticket` | string | yes | The backend's own (`run --ticket`); a client leaves it out. |
| `access` | [ServerAccessAnswer](#serveraccessanswer) | yes | A launch on a server: what the user lets the server have of this computer's for it; left out while nobody was asked (`accessNotGiven`). |

### Machine

A machine agents run on: this computer (`id` `local`, always there, never stored), or a Debian or Ubuntu server added in the settings and reached over SSH ([README](README.md#machines)). Whether it is this computer is not written: a client compares the id with `local`.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | `local`, or a server's id: lower-case letters, digits and dashes, at most 40. |
| `name` | string |  | This computer's host name, a server's name as it was given. |
| `endpoint` | [SshEndpoint](#sshendpoint) | yes | How the tray reaches the server; left out for this computer. |
| `knownBuild` | string | yes | The build of the server part last found there (`<Version>+<commit>`); left out while none is known, and for this computer. |
| `connection` | [MachineConnection](#machineconnection) | yes | How the local backend's link to the server stands now; left out for this computer, before the backend's first client, and never stored. |
| `memory` | [MachineMemory](#machinememory) | yes | The server's part of the shared memory as it last answered; left out for this computer, before a server's first answer and while it is not connected, and never stored. |

### MachineMemory

What a server has of the shared memory ([relay.md](relay.md#the-shared-memory-on-a-server)): its agents are clients
of the store on the local computer.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `version` | string | yes | The store's build unpacked on the server; left out for none. |
| `connected` | boolean |  | The server holds the store's address and its own key. |
| `reachable` | boolean |  | The store answered through the link's port when the server was last asked. |
| `archive` | string | yes | The release archive of the server's system, by its file name (`ai-memory-linux-x86_64.tar.gz`); left out where the store publishes none for it. |
| `error` | string | yes | Why the last step for this server failed (an upload, a key, the link), as raw text; left out when none did. |

A client words it in a line: connected with the build, linked while the store does not answer there, not connected
(the build is there, the link is not), or nothing of it there.

### MemoryRoute

A folder on a server whose sessions belong to a project of the shared memory (`machine.memory.connect`,
`machine.memory.setRoutes`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | string |  | The folder copy on the server, absolute. |
| `project` | string |  | The project's name in the store, as the local folder has it. |

### ToolkitInfo

The shared toolkit as this computer has it (`toolkit.info`, `toolkit.changed`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `enabled` | boolean |  | The setting. |
| `busy` | boolean |  | A pass is going on. |
| `counts` | [ToolkitCount](#toolkitcount)[] |  | The set's entries of each kind. |
| `folders` | [ToolkitFolderInfo](#toolkitfolderinfo)[] |  | The connected subscriptions' folders the last pass took. |
| `conflicts` | [ToolkitConflictInfo](#toolkitconflictinfo)[] |  | What waits for a choice. |
| `foreign` | string[] |  | The linked servers, by machine id, whose folders follow another computer's toolkit: the passes here leave them out. |
| `lastPass` | string (date-time) | yes | When the last pass ended. |
| `error` | string | yes | Why the last pass could not run at all (the toolkit's own files). |
| `lastChange` | string | yes | The id of the newest record of the history; a client reloads the history it shows when this changes. |

### ToolkitCount

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ToolkitKind](#toolkitkind) |  |  |
| `count` | integer |  |  |

### ToolkitFolderInfo

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | string |  | The folder's id: `local/<subscription>` on this computer, `<machine>/<subscription>` on a server. |
| `machineId` | string | yes | The server; null for this computer. |
| `accountId` | string |  | The subscription. |
| `unread` | string | yes | Why the last pass left it out. |
| `failed` | integer |  | Entries it could not write at the last pass; the next one tries again. |

### ToolkitConflictInfo

What a pass cannot decide alone: an entry with different values, a value against its removal, or a folder that lost
more than five entries (or a whole kind) at once.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | The entry's `kind/name`, or `removed:<folder>`. |
| `variants` | [ToolkitVariantInfo](#toolkitvariantinfo)[] |  |  |
| `kind` | [ToolkitKind](#toolkitkind) | yes | The entry's kind; null for a mass removal. |
| `name` | string | yes | The entry's name; null for a mass removal. |
| `removedIn` | string | yes | The folder that lost the entries. |
| `keys` | string[] |  | A mass removal's entries as `kind/name`. |

### ToolkitVariantInfo

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | Names it in a choice; the same while what it holds is the same. |
| `folders` | string[] |  | The folders that hold or made it; `toolkit` for the set's own value. |
| `kind` | [ToolkitVariantKind](#toolkitvariantkind) |  |  |
| `text` | string | yes | The value to read: its own text, or its form written out. |

### ToolkitPreviewInfo

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `conflicts` | [ToolkitConflictInfo](#toolkitconflictinfo)[] |  | What needs a choice before the merge writes anything. |
| `changes` | [ToolkitFolderChanges](#toolkitfolderchanges)[] |  | What each folder would get. |
| `unread` | [ToolkitFolderInfo](#toolkitfolderinfo)[] |  | The folders left out, with why. |

### ToolkitFolderChanges

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `folder` | string |  | The folder's id. |
| `changes` | [ToolkitChange](#toolkitchange)[] |  | By kind, then by name. |

### ToolkitChange

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ToolkitKind](#toolkitkind) |  |  |
| `name` | string |  |  |
| `change` | [ToolkitChangeKind](#toolkitchangekind) |  |  |
| `notHere` | [NotHereReason](#notherereason) | yes | Why it would not be written there after all. |
| `notes` | [ToolkitNote](#toolkitnote)[] |  | What the folder's agent would not honour of it. |

### ToolkitMergeResult

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `done` | boolean |  | False when a conflict had no choice: nothing was written. |
| `conflicts` | [ToolkitConflictInfo](#toolkitconflictinfo)[] |  | The conflicts still open. |
| `info` | [ToolkitInfo](#toolkitinfo) | yes | The toolkit after the merge. |

### ToolkitHistoryPageInfo

A page of the toolkit's history (`toolkit.history`), the newest record first.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `records` | [ToolkitHistoryRecordInfo](#toolkithistoryrecordinfo)[] |  |  |
| `next` | string | yes | The next page's `before`; left out on the last page. |

### ToolkitHistoryRecordInfo

A recorded change of the toolkit's set.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | `yyyyMMdd-HHmmss-fff-nnn` in UTC; ids sort as the records were made. |
| `time` | string (date-time) |  | When it was recorded. |
| `cause` | [ToolkitHistoryCause](#toolkithistorycause) |  |  |
| `entries` | [ToolkitHistoryEntryInfo](#toolkithistoryentryinfo)[] |  | By kind, then by name; empty for `off`. |
| `folders` | [ToolkitHistoryFolder](#toolkithistoryfolder)[] |  | The folders the entries came from, with their names then. |

### ToolkitHistoryEntryInfo

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ToolkitKind](#toolkitkind) |  |  |
| `name` | string |  |  |
| `change` | [ToolkitHistoryChange](#toolkithistorychange) |  |  |
| `origins` | string[] |  | The ids of the folders it came from; empty when the user made it (a restore, an undo) or it is not known. |

### ToolkitHistoryFolder

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | `local/<subscription>` or `<server>/<subscription>`. |
| `subscription` | string |  | The subscription's name when the change was recorded. |
| `machine` | string | yes | The server's name then; left out for this computer. |

### ToolkitChangeInfo

One record with each entry's diff (`toolkit.change`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `record` | [ToolkitHistoryRecordInfo](#toolkithistoryrecordinfo) |  |  |
| `entries` | [ToolkitEntryChangeInfo](#toolkitentrychangeinfo)[] |  |  |
| `canUndo` | boolean |  | `toolkit.undo` would do something: the toolkit is on, the record is a change, and an entry is still as it left it. |

### ToolkitEntryChangeInfo

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ToolkitKind](#toolkitkind) |  |  |
| `name` | string |  |  |
| `change` | [ToolkitHistoryChange](#toolkithistorychange) |  |  |
| `texts` | [ToolkitTextDiff](#toolkittextdiff)[] |  | The entry's parts that differ, by text kind then name. |
| `canRestore` | boolean |  | `toolkit.restore` can put its value after the change back. |
| `inUndo` | boolean |  | `toolkit.undo` takes it: the set still holds what the change left. |

### ToolkitTextDiff

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ToolkitTextKind](#toolkittextkind) |  |  |
| `name` | string |  | A skill file's path, an agent's format, or the part's name (`body`, `instructions`, `settings`). |
| `change` | [ToolkitHistoryChange](#toolkithistorychange) |  | The part was added, changed or removed. |
| `hunks` | [ToolkitDiffHunk](#toolkitdiffhunk)[] |  | The changed lines with 3 unchanged lines around them. |
| `binary` | boolean |  | A file that is no text: only its sizes are told. |
| `oldSize` | integer | yes | The binary file's size before, in bytes. |
| `newSize` | integer | yes | The binary file's size after, in bytes. |
| `onlyLineEndings` | boolean |  | The lines are the same; only their endings changed. |

### ToolkitDiffHunk

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `oldStart` | integer |  | The first line's number before, from 1. |
| `newStart` | integer |  | The first line's number after, from 1. |
| `lines` | [ToolkitDiffLine](#toolkitdiffline)[] |  |  |

### ToolkitDiffLine

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ToolkitDiffLineKind](#toolkitdifflinekind) |  |  |
| `text` | string |  | The line without its ending. |

### ToolkitUndoResult

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `info` | [ToolkitInfo](#toolkitinfo) |  | The toolkit after the undo's pass. |
| `left` | string[] |  | The entries changed again after the change (`kind/name`), left as they are. |

### MemoryInfo

The shared memory's store as this computer has it (`memory.info`, `memory.setEnabled`, `memory.changed`): one store
for every connected subscription, downloaded when shared memory is first enabled and run by the backend in the tray's
own data folder.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `version` | string |  | The store's version the tray uses. |
| `enabled` | boolean |  | The setting: shared memory is wanted on this computer. |
| `state` | [MemoryState](#memorystate) |  |  |
| `installed` | boolean |  | Whether that version is downloaded and unpacked here. |
| `executable` | string |  | Where its program is (or will be); empty where the store has no build for this system. |
| `dataFolder` | string |  | Its data folder: the pages, the index, the token. |
| `url` | string | yes | The store's address on this computer while it runs (loopback only). |
| `downloadedBytes` | integer | yes | The download's bytes so far, while `downloading`. |
| `downloadBytes` | integer | yes | The download's size, while `downloading`. |
| `dataBytes` | integer | yes | The data folder's size; only `memory.info` measures it. |
| `problem` | [MemoryProblem](#memoryproblem) | yes | Why it is `failed`. |
| `error` | string | yes | The store's or the system's own words for the failure. |

### MemoryImportGroup

Notes of an agent's own memory that can be imported into the shared memory (`memory.importPreview`): the notes of
one type that one agent keeps for one project, counted.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  | Whose notes they are. |
| `project` | string |  | The store's project the notes would go to: the one the store gives their working folder; `_global` for notes that are about no project (a page there is found from every project). |
| `type` | string |  | The agent's type of the notes. Claude Code: `user`, `feedback`, `project`, `reference`; Codex: `summary`, `handbook`, `session`; Antigravity: `knowledge`; `other` for notes that name none. |
| `notes` | integer |  | How many notes there are. |
| `new` | integer |  | How many of them were not imported yet, or changed since they were. |

### MemoryImportChoice

A group chosen for `memory.import`, as [MemoryImportGroup](#memoryimportgroup) names it.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `agent` | [AgentKind](#agentkind) |  |  |
| `project` | string |  |  |
| `type` | string |  |  |

### MemoryImportResult

What `memory.import` did.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `written` | integer |  | Pages written into the store. |
| `unchanged` | integer |  | Notes left alone: imported before, and the same since. |
| `failed` | integer |  | Notes the store did not take. |
| `error` | string | yes | What the store said about the first note it did not take. |

### MemoryPageInfo

A page of the shared memory in the browser's list (`memory.pages`). `workspace`, `project` and `path` name it.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `workspace` | string |  | The store's workspace. |
| `project` | string |  | The project; `_global` for what holds in every project. |
| `path` | string |  | The page's path in its project: `facts/ports.md`. |
| `title` | string |  |  |
| `kind` | string |  | The store's kind: `fact`, `rule`, `decision`, `gotcha`, `session`, `lint-report`…; empty when it has none. |
| `added` | timestamp |  | When its first version was written. |
| `addedBy` | [MemoryWriter](#memorywriter) |  |  |
| `changed` | timestamp |  | When its present version was written; the same as `added` for a page never changed. |
| `changedBy` | [MemoryWriter](#memorywriter) |  |  |
| `versions` | integer |  | How many versions the store keeps. |
| `snippet` | string | yes | The text around a search's first match; absent without a search and for a match outside the text. |

### MemoryWriter

Who wrote a version of a page, as far as it is known.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | string |  | `unknown` (nobody recorded it), `agent`, `import` (the tray's import of an agent's notes), `user` (in the tray's memory browser), `store` (its upkeep). |
| `agent` | [AgentKind](#agentkind) | yes | The agent; of an import, the one whose notes they were. |
| `accountId` | string | yes | The subscription it ran under. |
| `sessionId` | string | yes | Its session. |
| `machineId` | string | yes | The server it ran on; absent for this computer. |

### MemoryPageText

A page opened (`memory.page`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `body` | string |  | The page's Markdown, without the store's frontmatter. |
| `versions` | [MemoryPageVersion](#memorypageversion)[] |  | Newest first. |
| `versionId` | string |  | The version `body` is of; `memory.savePage` names it. |
| `canEdit` | boolean |  | False for the store's own reports, which it writes anew every day. |

### MemoryPageVersion

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  | The store's id of the version. |
| `time` | timestamp |  | When it was written. |
| `writer` | [MemoryWriter](#memorywriter) |  |  |
| `characters` | integer |  | How long its text is. |

### MemoryDiffLine

A line of `memory.pageDiff`.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | string |  | `context`, `added`, `removed`, or `gap`: unchanged lines left out between two changes. |
| `text` | string |  | The line without its ending; empty for `gap`. |

### MutagenInfo

Mutagen as this computer has it (`folders.mutagen`): the tool the folder mappings' files are kept in step with. The tray
downloads its pinned version on first use and runs its daemon in its own data folder.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `version` | string |  | The version the tray uses. |
| `installed` | boolean |  | Whether that version is downloaded and unpacked here. |
| `executable` | string |  | Where its program is (or will be). |
| `dataFolder` | string |  | Its data folder: the daemon's lock and channel, the sessions, what a side receives. |
| `daemonRunning` | boolean |  | Whether the tray's daemon runs now (it runs while a mapping exists). |
| `sessions` | [MutagenSessionInfo](#mutagensessioninfo)[] |  | The daemon's sessions as Mutagen lists them; empty without a daemon. |
| `error` | string | yes | Why the sessions could not be read. |

### MutagenSessionInfo

One of the daemon's sessions in Mutagen's own words, with the mapping it keeps in step.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `name` | string |  | The session's name. |
| `identifier` | string |  | Mutagen's id of it (`sync_…`). |
| `status` | string |  | Its status as Mutagen names it (`watching`, `scanning`, `staging-beta`…); shown as it is. |
| `machineId` | string | yes | The mapping's machine; left out for a session no mapping owns (it is ended at the next round). |
| `localFolder` | string | yes | The mapping's folder on this computer. |
| `paused` | boolean |  |  |
| `serverConnected` | boolean |  | Whether Mutagen's side on the server is connected. |
| `successfulCycles` | integer |  | The synchronization cycles that ended well since the session was made. |
| `conflicts` | integer |  |  |
| `localFiles`, `localBytes` | integer |  | What this computer's side counted at its last scan. |
| `serverFiles`, `serverBytes` | integer |  | What the server's side counted at its last scan. |
| `lastError` | string | yes | The last error Mutagen reports for the session. |

### MachineConnection

How the local backend's link to a server stands now (`machines.list`, `machines.changed`; [README](README.md#a-servers-data)). While it is not `connected` the server's subscriptions and their last usage stay in the answers and its sessions do not.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `state` | [MachineConnectionState](#machineconnectionstate) |  |  |
| `since` | date-time |  | When the link came into this state. |
| `problem` | [ServerProblem](#serverproblem) | yes | Why it is `unreachable` or `needsUpdate`. |
| `detail` | string | yes | The raw text behind the problem (ssh's message, the builds); never prose, never a secret. |
| `build` | string | yes | The server part's build when it is not this tray's (`needsUpdate`). |
| `retryAt` | date-time | yes | When the backend tries again (`unreachable`, `needsUpdate`). |

### MachineProbe

What the setup login found on a server, and the setup session it opened (setUp and clean name it; the password is sent once). A login that did not get through or reach root has a `failure` and no `session`; a server the tray cannot set up as it is (an old OS, another install's server part) has both.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `session` | string | yes | The setup session (30 minutes at most). |
| `failure` | [SetupFailure](#setupfailure) | yes | Why it cannot be set up as it is. |
| `osId` | string | yes | `ID` of /etc/os-release. |
| `osVersion` | string | yes | `VERSION_ID`. |
| `osName` | string | yes | `PRETTY_NAME`. |
| `cpu` | string | yes | `uname -m`. |
| `architecture` | [ServerArchitecture](#serverarchitecture) | yes | Left out for one the server part is not built for. |
| `rootAccess` | [RootAccess](#rootaccess) | yes | Left out when the login does not reach root. |
| `freeMegabytes` | integer |  | Free space under /home, MiB. |
| `glibc` | string | yes | `2.36`. |
| `systemd` | boolean |  | systemd runs (linger is possible). |
| `missingPackages` | string[] |  | What setup would add (sudo too when missing). |
| `existing` | [ExistingInstall](#existinginstall) | yes | A server part already there. |

### MachineProgress

A step of a run as it goes (the notification `machines.progress`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `run` | string |  | The run's id, as the client chose it. |
| `step` | [SetupStep](#setupstep) |  |  |
| `state` | [StepState](#stepstate) |  |  |
| `agent` | [AgentKind](#agentkind) | yes | The agent of an `agent` step. |
| `output` | string | yes | A line the step printed (raw, scrubbed of the password). |
| `failure` | [SetupFailure](#setupfailure) | yes | Why the step failed (`failed`). |

### MachineRunOutcome

How a setup, an update or a clean ended. Whether it succeeded is not written: it did when there is no `failure`.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `machine` | [Machine](#machine) | yes | The machine as stored now (setup, update); left out after a clean and on failure. |
| `failure` | [SetupFailure](#setupfailure) | yes |  |
| `keptPackages` | string[] |  | Packages the install added that a clean kept, because something else came to need them. |

### MachinesChange

The stored servers changed (the notification `machines.changed`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `machines` | [Machine](#machine)[] |  | As `machines.list` gives them now. |

### NewBrowserProfile

A new profile made for a subscription (`browsers.create`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `profile` | [BrowserProfile](#browserprofile) | yes | The profile the browser was started with; null when it could not start. |
| `outcome` | [LaunchOutcome](#launchoutcome) |  | `started`, or why not. |

### PinnedSession

A finished session pinned to the top of Recent, with what showing and resuming it needs when it is no longer among the newest sessions: its agent, subscription (Codex, Antigravity), title, folder and last activity at pin time.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `id` | string |  |  |
| `agent` | [AgentKind](#agentkind) |  |  |
| `accountId` | string | yes |  |
| `title` | string |  |  |
| `cwd` | string |  |  |
| `lastActivity` | date-time |  |  |
| `machineId` | string | yes | The machine the session ran on; left out for this computer. With `id` it names the pin. |

### ProcessStartSpec

A process to start. Arguments are passed one by one (ProcessStartInfo.ArgumentList quotes them); an environment value of null removes the variable.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `fileName` | string |  |  |
| `arguments` | string[] |  |  |
| `environment` | map&lt;string, string \| null&gt; |  |  |
| `workingDirectory` | string | yes |  |

### PublicKeyFile

A public key of the user's (`~/.ssh/*.pub`), which setup authorizes for the service user.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `path` | string |  | The `.pub` file. |
| `type` | string |  | `ssh-ed25519`… |
| `fingerprint` | string |  | As ssh shows it. |
| `comment` | string | yes | The key line's comment. |
| `identityFile` | string | yes | The private key beside it, which the stored machine names; left out when there is none (an agent holds the key). |

### PublishedState

The settings and subscriptions as the backend publishes them (`state.changed`, the welcome): the subscriptions without their protected tokens, which only the backend and the CLI read.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `config` | [AppConfig](#appconfig) |  | This computer's settings. |
| `accounts` | [AccountsState](#accountsstate) |  | This computer's subscriptions, then every server's the backend has. |
| `servers` | [ServerSettings](#serversettings)[] |  | The own settings of each server whose subscriptions are listed. |

### RecentSession

A finished session that can be resumed.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `sessionId` | string |  |  |
| `title` | string |  |  |
| `cwd` | string |  |  |
| `lastActivity` | date-time |  |  |
| `agent` | [AgentKind](#agentkind) |  |  |
| `machineId` | string | yes | The machine the session ran on (resuming runs there); left out for this computer. |
| `accountId` | string | yes |  |
| `promptText` | string |  |  |
| `contextPercent` | integer | yes |  |
| `usedTokens` | integer | yes |  |
| `windowTokens` | integer | yes |  |
| `model` | string | yes |  |

### RefMove

One ref moved by the exchange, guarded by its old value (`machine.copies.moveRefs`): `update-ref <ref> <to> <from>`.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `ref` | string |  | `HEAD`, `refs/heads/…`, `refs/tags/…`. |
| `from` | string | yes | The value it must have now; left out: it must not exist. |
| `to` | string | yes | The value it gets; left out: it is deleted. A `HEAD` takes `ref:<branch>` or an object id. |

### RefMovesOutcome

What became of a set of [RefMove](#refmove)s.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `moved` | string[] |  | The refs moved. |
| `refused` | string[] |  | The refs whose old value had changed meanwhile: left as they were. |

### ScriptFailure

macOS: osascript could not open the terminal for a launch that had already been reported as started. What macOS answers about the permission tells a refusal or an unanswered question apart from any other failure.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `permission` | [AutomationPermission](#automationpermission) |  |  |
| `error` | string |  |  |

### SeedItem

Something a subscription's folder can take from another's (a new one's from the master, a sync with the master): a file or a folder at `RelativePath`, without the child named `SkipChild`; Claude's `claude-mcp` is the `mcpServers` value of `.claude.json`. Keys: `claude-settings`, `claude-instructions`, `claude-rules`, `claude-skills`, `claude-agents`, `claude-commands`, `claude-output-styles`, `claude-mcp`; `codex-config`, `codex-instructions`, `codex-skills`, `codex-prompts`, `codex-rules`; `agy-settings`, `agy-mcp`.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `key` | string |  | Names the item for the texts and the form. |
| `relativePath` | string |  |  |
| `isFolder` | boolean |  |  |
| `skipChild` | string | yes |  |

### ServerScan

A server's part of a scan ([SessionsSnapshot](#sessionssnapshot) `servers`): what it has installed and signed in, its Claude plan, its error, when it was read. Its sessions, usage and recent sessions are in the snapshot's own lists, stamped with the machine.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `machineId` | string |  |  |
| `readAt` | date-time |  | When the server's part was read (this computer's clock). |
| `installed` | [AgentKind](#agentkind)[] |  | The agents installed on the server. |
| `signedIn` | [AgentKind](#agentkind)[] |  |  |
| `mainPlan` | string | yes | The server's main Claude subscription's plan, from its credentials there. |
| `plans` | map&lt;string, string&gt; |  | The server's signed-in Claude subscriptions in folders of their own, by id (as `SessionsSnapshot` `plans`). |
| `error` | string | yes | Why the server's sessions could not be read. |
| `stale` | boolean |  | The part is an earlier read: the server did not answer by the time this computer's part was ready, or it is not connected now (then the snapshot holds none of its sessions). |

### ServerSettings

A server's own settings as the local backend publishes them ([PublishedState](#publishedstate) `servers`): what lives in the server's database and a client needs for that server's subscriptions and installs.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `machineId` | string |  |  |
| `launchConfigs` | map&lt;[AgentKind](#agentkind), [AgentLaunchConfigs](#agentlaunchconfigs)&gt; |  | The server's launch configurations, each with its `machineId`; their `subscriptions` by the server's subscription ids. |
| `versions` | map&lt;[AgentKind](#agentkind), [AgentVersionPref](#agentversionpref)&gt; |  | The server's version choices. |

### SessionFocusOutcome

The backend's part of bringing a session forward.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `handled` | boolean |  | the session's runner selected its terminal tab; false when it has none or could not (the client then looks for the session's window itself) |
| `window` | integer | yes | the window the client brings to the front (Windows: its handle); null when nothing is left to bring |
| `localPid` | integer | yes | a server's session that a terminal here shows, not selected by the backend (macOS, Linux): the process here (its local runner) whose terminal the client brings forward as for a session of this computer |

### SessionStop

A running session to stop: its process, checked to be the same one the card showed (its start), and the processes it started.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `pid` | integer |  |  |
| `procStart` | integer | yes |  |
| `startedAt` | date-time |  |  |
| `sessionId` | string | yes |  |
| `machineId` | string | yes | The session's machine; left out for this computer. |

### SessionStopOutcome.Failed

The terminal did not start, or the request was not one a terminal could take.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `error` | string |  |  |

### SessionStopOutcome.NotRunning

The session's process is gone already, or another process has its id now: nothing was ended.

No fields.

### SessionStopOutcome.Stopped

The session's process ended, and `Ended` of the `Started` processes it started.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `ended` | integer |  |  |
| `started` | integer |  |  |

### SessionsQuery

What a scan returns: the running sessions and limits always; with `Detailed` also up to `RecentSessions` recent finished sessions and `RecentFolders` recent folders.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `detailed` | boolean |  |  |
| `recentSessions` | integer |  |  |
| `recentFolders` | integer |  |  |

### SessionsSnapshot

One scan of every agent as a client shows it: the running sessions (or why they could not be read), each subscription's limits, the agents installed and signed in; with `Detailed` also the recent finished sessions and folders (the open card's Recent and folder menus).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `sessions` | [ActiveSession](#activesession)[] |  |  |
| `error` | string | yes |  |
| `usage` | map&lt;string, [AccountUsage](#accountusage)&gt; |  | Every listed machine's, by the subscription's key: its id, `<machineId>/<id>` for a server's ([README](README.md#machines)). |
| `mainPlan` | string | yes | This computer's main Claude subscription's plan. |
| `recent` | [RecentSession](#recentsession)[] |  |  |
| `recentFolders` | string[] |  |  |
| `detailed` | boolean |  |  |
| `now` | date-time |  |  |
| `installed` | [AgentKind](#agentkind)[] |  | This computer's. |
| `signedIn` | [AgentKind](#agentkind)[] |  | This computer's. |
| `plans` | map&lt;string, string&gt; |  | This computer's signed-in Claude subscriptions in folders of their own, by id, with their plan (`oauthAccount.planDisplayName` of the folder's `.claude.json`; "" when it gives none). One not listed is not signed in. A server's are in its part. |
| `servers` | [ServerScan](#serverscan)[] |  | Each server's part, in the order the servers were added ([README](README.md#a-servers-data)). |

### SettingsDraft

Settings changed in the settings window and not saved yet, like an IDE's: Apply and OK save them all at once, Cancel and closing the window drop them. Null = unchanged; a value equal to the saved one counts as unchanged (`Against`). Subscriptions themselves (add, rename, remove, sign in) are not drafted: they have their own confirmations. `Tiles` holds only the tiles whose look was changed, so a change made meanwhile from the card (hiding a tile) is not undone by saving the draft.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `language` | [Language](#language) | yes |  |
| `default` | [DefaultChoice](#defaultchoice) | yes |  |
| `folder` | [FolderPin](#folderpin) | yes |  |
| `terminal` | [TerminalTarget](#terminaltarget) | yes |  |
| `hotkeys` | [Hotkeys](#hotkeys) | yes |  |
| `view` | [ViewChoice](#viewchoice) | yes |  |
| `tiles` | map&lt;string, [TileLook](#tilelook)&gt; | yes | By the subscription's key: its id, `<machineId>/<id>` for a server's ([README](README.md#machines)). |
| `history` | [HistoryFolders](#historyfolders) | yes |  |
| `versions` | [VersionChoices](#versionchoices) | yes |  |
| `launch` | map&lt;[AgentKind](#agentkind), [AgentLaunchConfigs](#agentlaunchconfigs)&gt; | yes |  |
| `terminalApp` | [TerminalAppChoice](#terminalappchoice) | yes |  |
| `methods` | [LaunchMethods](#launchmethods) | yes |  |
| `stop` | [StopAction](#stopaction) | yes |  |
| `agentTokens` | [AgentToken](#agenttoken)[] | yes | [AppConfig](#appconfig) `agentTokens`, as a whole. |
| `hidden` | string[] | yes | The hidden folders as a whole ([AppConfig](#appconfig) `hiddenFolders`). |
| `telemetry` | string[] | yes | The telemetry switches left on, as a whole ([AppConfig](#appconfig) `telemetry`). |
| `browsers` | [SubscriptionBrowser](#subscriptionbrowser)[] | yes | The subscriptions' browser profiles, as a whole ([AppConfig](#appconfig) `browsers`). |

### SetupFailure

Why a host-key read, a probe or a run failed.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `reason` | [SetupFailureReason](#setupfailurereason) |  |  |
| `detail` | string |  | The raw text behind it (ssh's or the server's last lines), scrubbed of the password; never prose. |
| `step` | [SetupStep](#setupstep) | yes | The step it failed in. |

### SetupLogin

The setup login of the Add machine form (root or a sudo user): used for one probe, held in memory for the session it opens, never stored. The backend never logs or prints its password.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `address` | string |  | A host name or an IP address. |
| `port` | integer |  |  |
| `user` | string |  |  |
| `auth` | [SetupAuth](#setupauth) |  |  |
| `identityFile` | string | yes | The private key's full path, for `keyFile`. |
| `password` | string | yes | The login's password (`password`), or a key login's sudo password; one line. |

### SetupRequest

What the Add machine form asks of a setup beyond its session's login.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `name` | string |  | The machine's name (at most 40). |
| `publicKey` | string |  | The `.pub` file to authorize (`machines.publicKeys`). |
| `agents` | [AgentKind](#agentkind)[] |  | The agents' CLIs to install. |
| `agentsSudo` | boolean | yes | The agents may use sudo without a password (`NOPASSWD: ALL` for the service user, `docs/remote-agents/PLAN.md` decision 24); left out or false: only the root helper's `packages`. |

### SshEndpoint

How the tray reaches a server over SSH once it is set up: never a key's content or a password.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `address` | string |  | A host name or an IP address. |
| `port` | integer |  | 22 unless set. |
| `user` | string |  | The user it logs in as (the service user, `agents-toolkit`). |
| `identityFile` | string | yes | The private key's full path on this computer; left out = the SSH agent or the user's SSH configuration. |

### SubscriptionBrowser

A subscription's browser profile, one entry of [AppConfig](#appconfig) `browsers`.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `accountId` | string |  | The subscription's id. |
| `profile` | [BrowserProfile](#browserprofile) |  |  |
| `machineId` | string | yes | The subscription's machine; left out for this computer's. |

### SwitchPlan.RemoveFiles

An agent's own installer has no uninstaller: the CLI removes these files and folders itself ( UninstallPlans).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `paths` | string[] |  |  |

### SwitchPlan.ReplaceAgy

The Antigravity CLI's script install: the app downloads the build, checks its hash and swaps the binary.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `executable` | string |  |  |

### SwitchPlan.Run

The method's own command (run in a terminal, so its questions and progress show).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `spec` | [ProcessStartSpec](#processstartspec) |  |  |

### SwitchPlan.Unsupported

The app cannot do it: why, and the missing tool when that is the reason.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `reason` | [SwitchBlock](#switchblock) |  |  |
| `tool` | string | yes |  |

### SyncChange

One change a sync with the master makes in the target folder.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `itemKey` | string |  | The item it belongs to ([SeedItem](#seeditem) `key`). |
| `path` | string |  | Where, relative to the folder, with `/` between the parts (`skills/review/SKILL.md`); a value inside a file is named after the file and the value (`.claude.json › mcpServers`). |
| `kind` | [SyncChangeKind](#syncchangekind) |  |  |

### SyncReport

What a sync with the master changes (`subscriptions.syncPreview`) or changed (`subscriptions.sync`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `changes` | [SyncChange](#syncchange)[] |  | By item in the agent's order, then added and replaced by path, then removed by path. |
| `backupFolder` | string | yes | Where the replaced and removed files were copied first; left out for a preview and when nothing was replaced or removed. |
| `items` | [SeedItem](#seeditem)[] |  | Every item of the agent, in its order: what a sync form offers to tick (not only those compared). |

### TerminalAppChoice

The Linux terminal emulator typed in the settings: `App`, or null to pick one automatically (`Resolve`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `app` | string | yes |  |

### TileLook

How one subscription's tile looks: hidden from the card or shown, and its background.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `hidden` | boolean |  |  |
| `color` | [TileColor](#tilecolor) |  |  |

### ToolkitNote

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `kind` | [ToolkitNoteKind](#toolkitnotekind) |  |  |
| `detail` | string | yes | What the kind names: see [ToolkitNoteKind](#toolkitnotekind). |

### UsageWindow

One limit of a subscription; `Group` names a model pool (Antigravity), null otherwise.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `window` | [LimitWindow](#limitwindow) |  |  |
| `group` | string | yes |  |
| `state` | [WindowState](#windowstate) |  |  |

### VersionChoices

The versions page's drafted choices on the wire: the install each agent should run (its executable) and agents whose updates should be frozen (`true`) or thawed (`false`).

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `installs` | map&lt;[AgentKind](#agentkind), string&gt; | yes |  |
| `freezes` | map&lt;[AgentKind](#agentkind), boolean&gt; | yes |  |

### VersionList

The versions an agent can be switched to, newest first, with its channels where it has them.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `versions` | string[] |  |  |
| `latest` | string | yes |  |
| `stable` | string | yes |  |

### VersionsSnapshot

One scan of the machine: every agent's installs and whether its updates are frozen.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `installs` | [AgentInstalls](#agentinstalls)[] |  |  |
| `freezes` | map&lt;[AgentKind](#agentkind), [FreezeState](#freezestate)&gt; |  |  |

### ViewChoice

How the card shows the subscriptions: `Mode`, or by their number when it is null.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `mode` | [TileMode](#tilemode) | yes |  |

### WindowState

A rate-limit window as the card shows it; a window past its reset time reads as reset.

| Field | Type | Left out when null | Meaning |
|---|---|---|---|
| `percent` | number |  |  |
| `resetsAt` | date-time | yes |  |
| `isReset` | boolean |  |  |
