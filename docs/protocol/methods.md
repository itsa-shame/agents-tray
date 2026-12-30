# Methods

The backend's methods, by area: `area.method`, the C# API's method name without `Async`, in camelCase. Parameters are
named (`params` is an object of them, see [README](README.md#messages)); types link to [types.md](types.md). A call
about what belongs to a machine names the machine ([README](README.md#machines)). The
connection's own methods (`hello`, `backend.exit`), the CLI's `launch.settings` and the notifications are in the
[README](README.md); the CLI's `askpass.password` in [relay.md](relay.md#the-clis-askpass-question).

## Machines

### `machines.list`

The machines agents run on: this computer first (id `local`, its host name), then the servers added in the settings, in
the order they were added ([README](README.md#machines)), each server with its `connection`
([MachineConnection](types.md#machineconnection): connecting, connected, unreachable with the reason, needs update; left
out before the backend's first client said hello).

Parameters: none.

Result: [Machine](types.md#machine)[].

### Adding, updating and cleaning a server

How a client sets a server up without any ssh of its own (`docs/remote-agents/PLAN.md`, Setting a machine up): read and
confirm the host key (`machines.hostKey`, `machines.trustHostKey`), list the user's public keys or make one
(`machines.publicKeys`, `machines.createKey`), probe with the setup login (`machines.probe`: the facts, the
existing-install dialog's data, and a session that holds the password), then run `machines.setUp` with that session. A
server part already there (`existing`) is updated in place when it is this install's and not newer, else cleaned first
with `machines.clean` through the same session (the session stays open after a successful clean for the setUp that
follows). A stored server is updated and cleaned with the key alone (`machines.update`, `machines.clean` with its id).

A run (setUp, update, clean) is named by an id the client chooses (`run`: letters, digits, `_`, `-`, 1 to 64), answers
when it has ended (minutes: packages and agents' installers take their time) and reports each step meanwhile as
`machines.progress` ([MachineProgress](types.md#machineprogress), to every client). It does not end with the connection
that asked; `machines.cancel` ends it (a job it started on the server runs on to its end and the next run follows it).
Its outcome's `failure` says why, typed ([SetupFailureReason](types.md#setupfailurereason)); its texts are raw, scrubbed
of the password. Only one run at a time works on a session, a stored server or an address (`busy`). The password lives
in the backend's memory only: it is forgotten when setUp ends (whatever the result), a clean through the session fails,
the run is cancelled, `machines.endSession` is called, or after 30 minutes. When the stored servers change, and when a
server's connection changes, the backend sends `machines.changed` ([MachinesChange](types.md#machineschange)).

A screenshot run (`--demo`) sets no server up: these methods fail with `unsupported`. A call
whose values do not read (an address ssh would misread, a run id in use, a public key that is not one) fails with
`invalidArgument`.

### `machines.hostKey`

The server's host key as it presents it now; nothing is trusted.

| Parameter | Type |
|---|---|
| `address` | string |
| `port` | integer |

Result: [HostKeyOffer](types.md#hostkeyoffer).

### `machines.trustHostKey`

Reads the key again and trusts it (the tray's own known hosts) when it is still the one of `fingerprint`; else the offer
of what the server presents now, untrusted.

| Parameter | Type |
|---|---|
| `address` | string |
| `port` | integer |
| `fingerprint` | string: as `machines.hostKey` gave it |

Result: [HostKeyOffer](types.md#hostkeyoffer).

### `machines.publicKeys`

The user's public keys (`~/.ssh/*.pub`), by file name.

Parameters: none.

Result: [PublicKeyFile](types.md#publickeyfile)[].

### `machines.createKey`

A new ed25519 key pair without a passphrase in `~/.ssh` (made 0700 when missing), named `id_ed25519_agents_toolkit`, then
`_2`, `_3`…: no file is ever overwritten.

Parameters: none.

Result: [PublicKeyFile](types.md#publickeyfile).

### `machines.probe`

Logs in with the setup login: the server's facts without elevation, then a root step that proves the rights. A login
that reaches root opens a session.

| Parameter | Type |
|---|---|
| `login` | [SetupLogin](types.md#setuplogin) |

Result: [MachineProbe](types.md#machineprobe).

### `machines.setUp`

Sets the session's server up: packages, the service user with the public key, linger, the root helper and its rule,
this tray's server part, the agents chosen, the build recorded, the check (the service user's key, relay, hello with the
build), then the machine stored (with the id of a stored server of the same address and port, else one made from the
name). The session ends with it.

| Parameter | Type |
|---|---|
| `run` | string: the run's id |
| `session` | string: the probe's session |
| `request` | [SetupRequest](types.md#setuprequest) |

Result: [MachineRunOutcome](types.md#machinerunoutcome).

### `machines.update`

Updates a stored server to this tray's build with the key alone: the service user's look (the server part must be this
install's), the archive, the root helper's update through the sudoers rule (packages, the build recorded), the check;
the machine stored with its new build.

| Parameter | Type |
|---|---|
| `run` | string: the run's id |
| `machineId` | string: a stored server |

Result: [MachineRunOutcome](types.md#machinerunoutcome).

### `machines.clean`

Cleans a server by the root helper: through a stored server's sudoers rule with the key (`machineId`), or through a
setup session's login (`session`: another install's server part, a broken one, one whose helper is gone), then confirms
it is gone and forgets the machine here (with `session`, also a stored server of the same address and port). Packages
the install added that something else came to need are kept and named.

| Parameter | Type |
|---|---|
| `run` | string: the run's id |
| `machineId` | string (optional): a stored server |
| `session` | string (optional): a setup session; when given, the clean runs through it |
| `data` | [CleanData](types.md#cleandata) |

Result: [MachineRunOutcome](types.md#machinerunoutcome).

### `machines.remove`

Forgets a stored server here (its folder mappings, its SSH configuration entry, and the tray's known-hosts lines of its
address and port unless another stored server shares them); nothing on the server changes.

| Parameter | Type |
|---|---|
| `machineId` | string |

Result: `null`.

### `machines.rename`

Changes a stored server's name here: trimmed, 1 to 40 characters, one line (`invalidArgument` otherwise, or for an id no
stored server has). Its id, its SSH configuration entry, its link and the server itself stay as they are; the tiles and
sessions name it by the new name at once. `machines.changed` follows. A server's backend and a screenshot run refuse it
(`unsupported`).

| Parameter | Type |
|---|---|
| `machineId` | string: a stored server |
| `name` | string |

Result: [Machine](types.md#machine): the server as stored now, with its `connection`.

### `machines.cancel`

Cancels a run: the ssh of its step ends, the run answers `cancelled`.

| Parameter | Type |
|---|---|
| `run` | string |

Result: boolean: whether a run of that id was going on.

### `machines.endSession`

Ends a setup session and forgets its password (the client closed the Add form). An unknown session is no error.

| Parameter | Type |
|---|---|
| `session` | string |

Result: `null`.

## Sessions

### `sessions.scan`

Reads every agent now (the client decides how often: the card asks more often while it is open). The local backend's
answer holds every server's part too ([README](README.md#a-servers-data)): this computer's part is never held back for a
server, so a server's part is the one it had when this computer's was ready (`servers[].readAt`, `stale`), and each scan
starts the next read of every connected server.

| Parameter | Type |
|---|---|
| `query` | [SessionsQuery](types.md#sessionsquery) |

Result: [SessionsSnapshot](types.md#sessionssnapshot).

### `sessions.history`

Up to `max` finished sessions per agent, newest first, without `excludeIds`; with every connected server's (stamped
with its machine) as far as they came while this computer's were read, all newest first.

| Parameter | Type |
|---|---|
| `excludeIds` | string[] |
| `max` | integer |

Result: [RecentSession](types.md#recentsession)[].

### `sessions.recentFolders`

The folders Claude Code was used in last (its history file), before the first detailed scan.

| Parameter | Type |
|---|---|
| `max` | integer |

Result: string[].

### `sessions.focus`

Asks the runner of the session whose process is `pid` on this computer (the CLI that started it from the tray, see
[runner.md](runner.md)) to select its terminal tab. A session started outside the tray has none: not handled, and the
client looks for the session's window itself. A handled outcome with a `window` leaves bringing that window to the front
to the client (on Windows only the process with the user's last input may). A server's session in the tray's tmux
is shown by a terminal here, its local runner ([runner.md](runner.md#a-servers-session)): the backend asks that runner
(Windows: its tab selected, its window named); where the runner cannot select it (macOS, Linux) the outcome is not
handled and names the runner's process here (`localPid`), whose terminal the client brings forward as it does for a
session of this computer. A server's session no terminal here shows is not handled and has no `localPid` (a detached
one is attached instead: [`sessions.attach`](#sessionsattach)); the client never looks for a server's pid here.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `pid` | integer |

Result: [SessionFocusOutcome](types.md#sessionfocusoutcome).

### `sessions.stop`

Ends a session's process and every process it started: through the session's runner when it has one (its terminal then
closes), else the process tree from one snapshot. The stop's `machineId` names the session's machine: a server's stop
goes to that server's backend, whose runner ends the agent's process group, so its tmux session ends and the local
terminal's ssh with it; once stopped (or no longer running) there, the local runner that showed it is told to end as a
success too (its tab closes, a stuck ssh is ended).

| Parameter | Type |
|---|---|
| `stop` | [SessionStop](types.md#sessionstop) |

Result: [SessionStopOutcome](types.md#sessionstopoutcome).

### `sessions.attach`

A terminal here that attaches again to a server's session in the tray's tmux which no terminal shows
([ActiveSession](types.md#activesession) `detached`: closed, its connection lost, this computer restarted): the
subscription's launch method opens the local runner as for a launch ([`launch.launch`](#launchlaunch)) with the
session's launch and no folder's copy, so it joins the running session and starts nothing new; its folder here is the
local folder mapped to the session's folder there, else the home folder. Answered `started` with the session's launch
id; `launch.settled` follows when its runner attaches. A session that ended meanwhile: the terminal says so and keeps its
window until Enter.

| Parameter | Type |
|---|---|
| `machineId` | string: the server ([README](README.md#machines)) |
| `pid` | integer: the session's process there |

Result: [LaunchOutcome](types.md#launchoutcome). Errors: `invalidArgument` for this computer's session, a pid the
server's last scan did not show, or a session the tray did not start (no `launch`); `machineUnavailable` when the
server is not connected.

## Subscriptions

A server's subscriptions live in its own database: these calls go to its backend, and the answer's state (`value`) is
that server's, stamped. The default subscription is the local user's choice: `subscriptions.setDefault` with a server's
`machineId` saves it here (the server must be connected and list the subscription; else `notFound`), and the published
`default*AccountId` holds its key ([README](README.md#machines)).

### `subscriptions.rename`

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string |
| `name` | string |

Result: [AccountsChange](types.md#accountschange).

### `subscriptions.setDefault`

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string |

Result: [AccountsChange](types.md#accountschange).

### `subscriptions.remove`

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string |

Result: [AccountsChange](types.md#accountschange).

### `subscriptions.deleteFolder`

Deletes a removed subscription's folder.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `id` | string |

Result: `null`.

### `subscriptions.seedChoices`

What the agent's master (`subscriptions.setMaster`) can copy into a new subscription's folder. While the shared
toolkit is enabled there and the new subscription is to be connected to it, the toolkit's kinds (skills, rules,
subagents, MCP servers) are left out: the toolkit brings them.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `sharedToolkit` | boolean (optional): whether the new subscription is to be connected to the shared toolkit; absent or null = true |

Result: [SeedItem](types.md#seeditem)[].

### `subscriptions.addWithFolder`

A subscription in a folder of its own, of any agent (Claude's is a `CLAUDE_CONFIG_DIR` with a full sign-in), with the
chosen items of the agent's master copied in; the folder also gets the app's status line and the agent's update
freeze.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `name` | string |
| `items` | [SeedItem](types.md#seeditem)[] |
| `sharedMemory` | boolean (optional): whether the new subscription is connected to the shared memory; absent or null = true |
| `sharedToolkit` | boolean (optional): whether the new subscription is connected to the shared toolkit; absent or null = true. Connected while the toolkit is enabled, its folder gets the toolkit's entries at a pass right after the copy |

Result: [AccountsChange](types.md#accountschange).

### `subscriptions.setMaster`

Makes the subscription its agent's master on its machine: the subscription a new one copies its folder's items from
(`subscriptions.seedChoices`, `subscriptions.addWithFolder`) and the sync compares with. One per agent and machine;
the agent's main one until another is made the master, and again when the master is removed.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string |

Result: [AccountsChange](types.md#accountschange).

### `subscriptions.setSharedMemory`

Connects the subscription to the shared memory or takes it off ([Account](types.md#account)'s `sharedMemory`;
`docs/shared-memory/PLAN.md`). While shared memory is enabled on this computer and the store's build is in place
([Memory](#memory)), the backend keeps the store's entries in the folder of every connected subscription of this
computer: its MCP server (a stdio bridge that reads the store's address and token from the store's data folder, so
neither is written into an agent's file) and its lifecycle hooks; for Antigravity also the permission for the
server's tools. A change of the switch writes or removes them at once; so do enabling and disabling shared memory, a
new subscription, and a sync with the master. Entries that are not the tray's stay: a folder with an MCP server
`ai-memory` of the user's own is left as it is. A server's subscription keeps its switch on the server.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string |
| `connected` | boolean |

Result: [AccountsChange](types.md#accountschange); `notFound` for an id the machine has not.

### `subscriptions.setSharedToolkit`

Connects the subscription to the shared toolkit or takes it off ([Account](types.md#account)'s `sharedToolkit`;
`docs/shared-toolkit/PLAN.md`, U4, U7, K9). Taken off, its folder keeps what it holds and the toolkit forgets its
ledger. Connected while the toolkit is disabled, only the switch changes. Connected while it is enabled, the folder
joins as a merge first: preview it with [`toolkit.mergePreview`](#toolkitmergepreview) (`joining` = this id), then send
a choice for every conflict; while one has none nothing changes and the call is refused. A server's subscription is
refused as `unsupported` until servers take part (stage K5).

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string |
| `connected` | boolean |
| `choices` | object (optional): variant ids by conflict id |

Result: [AccountsChange](types.md#accountschange); `notFound` for an id the machine has not; `invalidArgument` while a
joining folder's conflict has no choice.

### `subscriptions.syncPreview`

What a sync of the subscription with its agent's master would change: the chosen items of the source mirrored into
the target. Nothing is written.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string: the subscription, not the master |
| `direction` | [SyncDirection](types.md#syncdirection) |
| `items` | [SeedItem](types.md#seeditem)[] (optional): the items to compare, by `key`; absent or null = all the agent's items (the result's `items` lists them) |

Result: [SyncReport](types.md#syncreport) without a `backupFolder`. Errors: `invalidArgument` for the master itself or
an unknown id; `storage` when an item cannot be read (a settings file that is not JSON) or holds more
than 5000 files or 200 MB.

### `subscriptions.sync`

Mirrors the chosen items between the subscription and its agent's master, as `subscriptions.syncPreview` shows: the
target gets what the source has and loses what the source lacks. Each file replaced or removed is copied first into a
new folder under the data folder's `sync-backups/`, named `<yyyyMMdd-HHmmss>-<agent>-<target id>`. Then the app's
status line is put back into the target's settings and the target takes the agent's update freeze. Skills synced from
claude.ai, Claude's `skills/.trash` and Codex's `skills/.system` are never compared, copied or removed.

Parameters: as `subscriptions.syncPreview`. Result: [SyncReport](types.md#syncreport). Errors: as
`subscriptions.syncPreview`; `storage` when a write fails (what was written before stays, the backup holds the rest).

## Settings

### `settings.apply`

OK / Apply in the settings: every drafted change in one save. The draft holds this computer's settings: a
drafted launch configuration of another machine (its `machineId`) refuses the whole draft.

| Parameter | Type |
|---|---|
| `draft` | [SettingsDraft](types.md#settingsdraft) |

Result: `null`.

### `settings.setLanguage`

| Parameter | Type |
|---|---|
| `language` | [Language](types.md#language) |

Result: `null`.

### `settings.setTerminal`

| Parameter | Type |
|---|---|
| `terminal` | [TerminalTarget](types.md#terminaltarget) |

Result: `null`.

### `settings.setHotkey`

| Parameter | Type |
|---|---|
| `action` | [HotkeyAction](types.md#hotkeyaction) |
| `hotkey` | [Hotkey](types.md#hotkey) \| null |

Result: `null`.

### `settings.setTileLook`

Saved here, also for a server's tile (the machine must be stored; its key names it in `tiles`).

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `id` | string |
| `look` | [TileLook](types.md#tilelook) |

Result: `null`.

### `settings.showAllTiles`

Parameters: none.

Result: `null`.

### `settings.setSubscriptionView`

| Parameter | Type |
|---|---|
| `view` | [TileMode](types.md#tilemode) |

Result: `null`.

### `settings.pinFolder`

New agents start in `folder`; null = in the last folder.

| Parameter | Type |
|---|---|
| `folder` | string \| null |

Result: `null`.

### `settings.setDefaultAgent`

| Parameter | Type |
|---|---|
| `agent` | [AgentKind](types.md#agentkind) |

Result: `null`.

### `settings.setHistoryFolders`

| Parameter | Type |
|---|---|
| `folders` | [HistoryFolders](types.md#historyfolders) |

Result: `null`.

### `settings.setHiddenFolders`

The folders left out of "New agent in" as a whole ([AppConfig](types.md#appconfig) `hiddenFolders`), saved at once: the
card's folder menu hides one, Settings › Launch › Folders sends them with its draft instead.

| Parameter | Type |
|---|---|
| `folders` | string[] |

Result: `null`.

### `settings.togglePinnedSession`

| Parameter | Type |
|---|---|
| `session` | [RecentSession](types.md#recentsession): the pin keeps its `machineId` (a stored server's session can be pinned) |

Result: `null`.

### `settings.setSubscriptionConfig`

A server's subscription chooses among the server's launch configurations ([ServerSettings](types.md#serversettings)):
saved there, by its backend.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `accountId` | string |
| `choice` | string \| null |

Result: `null`.

### `settings.setVersionPref`

A server's version choices are saved there, by its backend.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `pref` | [AgentVersionPref](types.md#agentversionpref) |

Result: `null`.

### `settings.setSubscriptionLaunch`

The subscription's own launch method (a [LaunchApp](types.md#launchapp)'s `id`), or `null` so it follows the default
([LaunchMethods](types.md#launchmethods)). A code that is not one clears it too. Saved here, also for a server's
subscription (the local terminal its sessions will open in), by its key.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `accountId` | string |
| `appId` | string \| null |

Result: `null`.

### `settings.agentToken`

The text of a saved token for the tray's MCP server ([docs/mcp-tokens](../mcp-tokens/PLAN.md)), which the user copies into
another program. The only call that gives it: [AppConfig](types.md#appconfig) `agentTokens` has the tokens without their
texts. Error: `invalidArgument` for a token that is not saved.

| Parameter | Type |
|---|---|
| `id` | string |

Result: [AgentTokenText](types.md#agenttokentext).

## Installations

A server's installs, version lists, plans and freezes are its backend's: the call goes there, and installs come back
stamped with the machine. Its freeze is written on the server, where its runner and its terminals read it.

### `installations.snapshot`

Every agent's installs and freeze.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |

Result: [VersionsSnapshot](types.md#versionssnapshot).

### `installations.scan`

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |

Result: [AgentInstalls](types.md#agentinstalls).

### `installations.cachedFeed`

The version list as last downloaded (kept on disk), without a download.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine whose backend downloads it; absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |

Result: [AgentFeed](types.md#agentfeed) \| null.

### `installations.feed`

The version list, downloaded when the cached one is old or `refresh` asks.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine whose backend downloads it; absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `refresh` | boolean |

Result: [AgentFeed](types.md#agentfeed).

### `installations.installMethods`

The ways the agent can be installed on this system.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |

Result: [InstallMethod](types.md#installmethod)[].

### `installations.planInstall`

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `method` | [InstallMethod](types.md#installmethod) |

Result: [SwitchPlan](types.md#switchplan).

### `installations.planSwitch`

| Parameter | Type |
|---|---|
| `install` | [AgentInstall](types.md#agentinstall) |
| `version` | string |

The install's `machineId` names its machine.

Result: [SwitchPlan](types.md#switchplan).

### `installations.planUninstall`

| Parameter | Type |
|---|---|
| `install` | [AgentInstall](types.md#agentinstall) |

Result: [SwitchPlan](types.md#switchplan).

### `installations.setFreeze`

Freezes or thaws the agent's own updates; the agent's installs as scanned after the change.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `frozen` | boolean |

Result: [AgentInstalls](types.md#agentinstalls).

## Launch

### `launch.launch`

The agent in the subscription's launch method ([LaunchMethods](types.md#launchmethods): its own, else the default, else
the system's terminal). A terminal opens with the CLI's `run`; an IDE opens the folder and its helper starts `run` in its
terminal ([ide-helpers.md](ide-helpers.md)). A sign-in never opens an IDE: it takes the system's terminal. The request's `machineId` names the machine the
agent runs on (the subscription's). On a server a sign-in (`signIn`) runs in a terminal here through `ssh -t`
([Terminals on a server](#terminals-on-a-server)). Any other launch on a server starts the agent there
(`docs/remote-agents/PLAN.md`, Launching): the local folder's mapping to that server is found ([Folders](#folders)); a
folder without one is answered `folderNotMapped` with its review and nothing starts (the client answers the review with
`folders.map`, then launches again); while this computer has something a server could have (the shared toolkit, the
shared memory, agents opening others), a request without `access` is answered `accessNotGiven` with the offer and nothing
starts (the client asks and launches again with the answer, which holds until the session has ended); the call then waits for the mapping's first pass and its first history exchange
(`folders.changed` carries the progress meanwhile; a large folder takes its time once; a request with a `callId` can be
given up meanwhile with [`launch.cancel`](#launchcancel)), the server's own launch
configuration of the subscription is taken when the request names none, and the subscription's launch method here (by its key,
`<machineId>/<id>`) opens the local runner, `run --machine <id> --launch <launch id> --new --server-cwd <copy>`
([runner.md](runner.md#a-servers-session)), which attaches to the launch's new tmux session there. Answered `started`
with the launch id (`launch.settled` follows); `folderMissing` for a local folder that is not there, `agentNotFound`
when the server's last scan does not have the agent installed; a server that is not connected is `machineUnavailable`
and nothing opens here.

| Parameter | Type |
|---|---|
| `request` | [LaunchRequest](types.md#launchrequest) |

Result: [LaunchOutcome](types.md#launchoutcome): `appMissing` when the method's app is gone, `helperMissing` when the
IDE lacks the tray's helper.

### `launch.openSession`

A session an agent asks for ([docs/open-session](../open-session/PLAN.md)): launched as `launch.launch` does, then the
prompt is pasted into the agent's input by the session's runner ([`runner.type`](runner.md#runnertype)), and sent only
with `send`. The call answers once the prompt's fate is known, or after 45 s with `waiting`; the backend then goes on trying for 10
minutes from the session's start. A prompt longer than the agent's input shows is written to `<data>/prompts/<id>.md`,
kept a week, and the input names the file. Errors: `invalidArgument` for an empty prompt, one above 100,000 characters or
a sign-in; `failed` when agents have opened 5 sessions within 10 minutes; `unsupported` when the token does not allow
it, or is missing or deleted; `storage` when the prompt's file cannot be written. A prompt that does
not get in is told to every client too (`launch.promptNotTyped`).

With a server's `machineId` the folder is this computer's, as for `launch.launch`, and must have its copy there
(`folderNotMapped` otherwise, nothing opened). The server's part makes the session in the tray's tmux and types the
prompt ([`machine.launches.openSession`](relay.md#the-machine-protocol)); a terminal here attaches at once. When that
terminal cannot open, the session stays on the card, detached. The limit of 5 is the server's own.

| Parameter | Type |
|---|---|
| `request` | [LaunchRequest](types.md#launchrequest) |
| `prompt` | string |
| `token` | string: the asking agent's token ([docs/mcp-tokens](../mcp-tokens/PLAN.md)) |
| `send` | boolean, optional (false): send the prompt once it stands in the input; otherwise the user does |

Result: [OpenedSession](types.md#openedsession).

### `launch.runHeadless`

An agent run without a terminal for another one, as the subscription's launch with its configuration: `claude -p`,
`codex exec`, `agy -p`, the prompt through standard input. Answered at once with the run started. The backend stays while a
run goes on, and ends its runs when it exits. Errors: as for [`launch.openSession`](#launchopensession), and `failed` when
3 runs go on already or 20 were started within an hour; `invalidArgument` when the caller is itself inside a run;
`unsupported` when the token does not allow it, or is missing or deleted. With a server's `machineId` the run goes on there, in the folder's copy (`failed` without one), within the server's own limits.

| Parameter | Type |
|---|---|
| `request` | [LaunchRequest](types.md#launchrequest) without `resumeSessionId` |
| `prompt` | string |
| `token` | string: the asking agent's token |
| `caller` | integer, optional: the process that asks (an agent's MCP server) |

Result: [HeadlessRun](types.md#headlessrun).

### `launch.headlessRun`

A run now, or as it ended when that is within `waitSeconds` (at most 60). An ended run is kept for 6 hours while the
backend runs; an unknown one is `invalidArgument`.

| Parameter | Type |
|---|---|
| `id` | string |
| `waitSeconds` | integer, optional (0) |

Result: [HeadlessRun](types.md#headlessrun).

### `launch.stopHeadless`

Ends a run with everything it started and answers once it has ended; one that has ended stays as it is.

| Parameter | Type |
|---|---|
| `id` | string |

Result: [HeadlessRun](types.md#headlessrun).

### `launch.install`

On a server, the server's CLI through `ssh -t`, as `launch.switch` and `launch.uninstall` (the install's `machineId`).

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `method` | [InstallMethod](types.md#installmethod) |

Result: [LaunchOutcome](types.md#launchoutcome).

### `launch.switch`

| Parameter | Type |
|---|---|
| `install` | [AgentInstall](types.md#agentinstall) |
| `version` | string |

Result: [LaunchOutcome](types.md#launchoutcome).

### `launch.uninstall`

| Parameter | Type |
|---|---|
| `install` | [AgentInstall](types.md#agentinstall) |

Result: [LaunchOutcome](types.md#launchoutcome).

### `launch.openFolder`

The folder in the system's file manager.

| Parameter | Type |
|---|---|
| `folder` | string |

Result: [LaunchOutcome](types.md#launchoutcome).

### `launch.openDataFolder`

The backend's data folder in the file manager (created when missing).

Parameters: none.

Result: [LaunchOutcome](types.md#launchoutcome).

### `launch.automaticTerminal`

The Linux terminal agents start in while none is set: what an empty terminal field picks.

Parameters: none.

Result: string.

### `launch.apps`

The launch methods this machine has: the system's terminal first (even when its program is missing), the other
terminals found, then the IDEs with the state of the tray's helper in each. Files are read, nothing is started; a scan
is kept for a few seconds.

| Parameter | Type |
|---|---|
| `fresh` | boolean (optional, default `false`): scan again whatever the last scan's age |

Result: [LaunchAppsSnapshot](types.md#launchappssnapshot).

### `launch.installHelper`

The tray's helper installed into an IDE: the VS Code extension through the build's own `--install-extension` (it
loads in open windows at once), the JetBrains plugin copied into the IDE's plugins folder (loaded at its next start;
a jar the running IDE holds open on Windows fails until the IDE is closed). Takes seconds.

| Parameter | Type |
|---|---|
| `appId` | string: an IDE's [LaunchApp](types.md#launchapp) `id` |

Result: [HelperInstallOutcome](types.md#helperinstalloutcome).

### `launch.cancel`

A launch given up. A [`launch.launch`](#launchlaunch) call that still waits, named by its request's `callId` (a server's
launch waiting for its folder's first pass): the wait ends, a mapping whose first pass has not ended goes as with
`folders.unmap` without deleting the copy (the synchronization stops, the part copied stays on the server), and the call
fails `failed` with "The launch was cancelled." (the client that cancelled it shows nothing). A launch answered
`started` whose agent has not opened, named by its launch id: its pass is taken back, so a terminal that starts its
runner late runs nothing ([runner.md](runner.md)), and `launch.settled` says `dropped`. A client may cancel a call and
the launch it answered with, in either order.

| Parameter | Type |
|---|---|
| `id` | string: a request's `callId` or a launch id |

Result: boolean: false when neither is known (the call answered, or the launch settled, before the cancel came).

### Terminals on a server

A sign-in and a CLI's install, switch or uninstall on a server run in a terminal on this computer
(`docs/remote-agents/PLAN.md`, Launching): the local backend asks the server what it would run (the machine
protocol's `machine.commands.*`, [relay.md](relay.md#what-a-machines-terminals-would-run), which clients do not
speak), then opens a terminal (a sign-in: the subscription's launch method, by its
key; the others: the default method; an IDE or a method that is not here: the system's terminal) running
`ssh -F <the tray's SSH configuration> -t agents-toolkit-<id> -- <the command>`, the command POSIX-quoted: `cd` into the
service user's home, `env` with the command's variables, then the program by its absolute path (never the login shell's
PATH). The command's PATH puts the tray's `~/.local/bin` first, the Antigravity CLI's commands carry its freeze, and
Codex signs in through its remote flow (`run --sign-in --device-auth`). On Windows the terminal runs that ssh through
the CLI, `agents-toolkit-cli ssh -- <ssh's arguments>`, which ends with the server's exit code read from ssh's log
(Windows' own ssh crashes as it exits): the tab closes after a command that worked and stays until Enter after one that
failed. The server's next scan shows the result. A refusal of the server (no CLI, the agent not found, a bad request) is
the launch's outcome; a server that is
not connected or does not answer is `machineUnavailable`.

Closing such a terminal (or losing its connection) ends the command on the server too: sshd closes the command's pseudo
terminal and the hang-up ends it and what it started.

## Browsers

Chrome and Edge on this computer and their profiles (`docs/chrome-profiles/PLAN.md`). A subscription's profile is a
setting: [AppConfig](types.md#appconfig) `browsers`, changed through `settings.apply` (the draft's `browsers`). Claude in
Chrome pairs with the Claude Code session of the account it is signed in to, so a Claude subscription with a profile
starts with the browser tools on (`CLAUDE_CODE_ENABLE_CFC=1`); for Codex and Antigravity the profile is only opened.
Always this computer's browsers: no `machineId`.

### `browsers.list`

The browsers installed here (found on PATH, else where they install), each with the profiles of its `Local State`,
the default first, and whether Claude in Chrome is installed in each. Read when asked; nothing is written. No
parameters. Result: [BrowserInventory](types.md#browserinventory).

### `browsers.open`

The browser started on a profile (a folder that is not there yet is made by the browser). Parameters: `profile`
([BrowserProfile](types.md#browserprofile)). Result: [LaunchOutcome](types.md#launchoutcome): `started`, or `failed`
when the browser is not installed or did not start.

### `browsers.create`

A new profile for a subscription: the browser started on a new folder `AgentsToolkit-<accountId>` (numbered when taken),
for Claude with the extension's store page open. The client then drafts it as the subscription's profile. Parameters:
`browser` ([BrowserKind](types.md#browserkind)), `agent` ([AgentKind](types.md#agentkind)), `accountId` (string).
Result: [NewBrowserProfile](types.md#newbrowserprofile).

## Memory

The shared memory (`docs/shared-memory/PLAN.md`) is one store on this computer for every connected subscription and
agent: ai-memory in `<data>/memory`, downloaded when shared memory is first enabled (a pinned version, its SHA-256
checked) and run by the backend on a loopback port while the setting is on, from the backend's first client until the
backend ends. Its state comes as `memory.changed` ([MemoryInfo](types.md#memoryinfo), without `dataBytes`): a
download's progress (four times a second at most), a start, a stop, a failure. A store that ends by itself is started
again up to three times, five seconds apart, then left `failed` until it is enabled again.

### `memory.info`

The store as it stands, for a settings page, with its data folder's size (`dataBytes`: a walk of the folder). Nothing
is started, downloaded or changed. No parameters. Result: [MemoryInfo](types.md#memoryinfo). A screenshot run answers
the version alone.

### `memory.setEnabled`

Saves the setting ([AppConfig](types.md#appconfig)'s `sharedMemory`), then starts or stops the store. Enabling answers
at once, with the state the store is in then (`downloading` or `starting`); the rest follows as `memory.changed`.
Enabling a store that failed tries again; enabling one that runs changes nothing. Disabling stops the store and keeps
its build and its data. A screenshot run refuses as `unsupported`; a setting that cannot be saved is `storage`.

| Parameter | Type |
|---|---|
| `enabled` | boolean |

Result: [MemoryInfo](types.md#memoryinfo).

### `memory.clear`

Removes everything the store holds, by the store's own program: every page with its history, the sessions and
the observations of every agent and project, the servers' keys, and what its hooks still had queued; the tray
forgets what it imported (`<data>/memory/imports.json`) and the servers' key ids, so each connected server gets a
new key. The store is stopped for it and started again when shared memory is enabled; its configuration, its
port and its root token stay, and so do the agents' own files and their entries. No parameters. Result:
[MemoryInfo](types.md#memoryinfo) once that is done, with `dataBytes`. `failed` where the store is not installed
or its data could not be removed (the store is then started again as it was); a screenshot run refuses as
`unsupported`.

### `memory.importPreview`

What the agents' own memory on this computer holds, read from every subscription's folder by the agent's own reader
and grouped by agent, the store's project and the note's type:

- Claude Code: the notes in `projects/<project>/memory/*.md` (the index `MEMORY.md` is not a note).
- Codex: what its memory feature generates in `memories/` or `memories_v2/`: the handbook and the summary, and a
  summary per session in `rollout_summaries/`, which names its working folder in its first lines.
- Antigravity: the knowledge items its clients keep (`<client>/knowledge/<topic>/` with `metadata.json` and
  `artifacts/*.md`).

The project is the one the store gives the working folder the notes belong to, so an imported note lands where an
agent working in that folder looks; notes that are about no project have `_global`. Nothing is written. No
parameters. Result: [MemoryImportGroup](types.md#memoryimportgroup)[], by agent, then `_global` and the projects by
name, then by type; empty when there are no notes. Needs the
running store (`failed` otherwise); a screenshot run refuses as `unsupported`.

### `memory.import`

Writes the notes of the chosen groups into the store as pages `imported/<agent>/<note's name>.md` of their project
(`_global` for notes that are about no project): Claude Code's `feedback` notes as rules, everything else as
facts, tagged `<agent>-memory` and with the type; the page ends with a line that says where it is from and when
the note was written. The agents' files are only read. The tray keeps what it imported
(`<data>/memory/imports.json`: the note's file or folder and a hash of its page), so a note imported before is
written again only when it changed, over its page. Needs the running store (`failed` otherwise); a screenshot run
refuses as `unsupported`.

| Parameter | Type |
|---|---|
| `choices` | [MemoryImportChoice](types.md#memoryimportchoice)[] |

Result: [MemoryImportResult](types.md#memoryimportresult).

### `memory.pages`

Every page of every project for the memory's browser (`docs/memory-browser/PLAN.md`), the last changed first, with
who added and last changed each. With `query` only the pages that have every word of it somewhere in their title,
text, project or path, in any case and also inside a longer word; each then carries the text around the first match.
Everything is read from the store at the call. Needs the running store (`failed` otherwise); a screenshot run refuses
as `unsupported`, as it does the two calls below.

| Parameter | Type |
|---|---|
| `query` | string (optional) |

Result: [MemoryPageInfo](types.md#memorypageinfo)[].

### `memory.page`

A page's present text and its versions, newest first (200 at most). `failed` when the page is there no more.

| Parameter | Type |
|---|---|
| `workspace` | string |
| `project` | string |
| `path` | string |

Result: [MemoryPageText](types.md#memorypagetext).

### `memory.pageDiff`

What a version changed in the page's text against the one before it, line by line; empty for the first version and
for one that wrote the same text.

| Parameter | Type |
|---|---|
| `workspace` | string |
| `project` | string |
| `path` | string |
| `versionId` | string |

Result: [MemoryDiffLine](types.md#memorydiffline)[].

### `memory.savePage`

Writes a page's edited text over the version it was made from; its title, kind, tags and the rest stay. Recorded as
the user's. `conflict`, and nothing written, when the page was changed or removed since. `failed` for a page the store
writes itself (`canEdit` is false) and when the store refuses the text.

| Parameter | Type |
|---|---|
| `workspace` | string |
| `project` | string |
| `path` | string |
| `versionId` | string: `versionId` of the [MemoryPageText](types.md#memorypagetext) the edit started from |
| `body` | string: the whole text, its lines ended with a line feed |

Result: string, `saved` or `conflict`.

## Toolkit

The shared toolkit (`docs/shared-toolkit/PLAN.md`): one set of skills, rules, subagents and MCP servers kept in step
across the connected subscriptions while it is enabled. A pass reads every connected folder, takes what changed there
since the last one, writes it into the others (with a backup of what it replaces or removes), and leaves an entry
changed two ways as a conflict until a variant is chosen. Passes run at the backend's first client, when the setting
or the subscriptions change, and two seconds after a change in a connected folder's toolkit paths. Every pass, and its
start, comes as `toolkit.changed` ([ToolkitInfo](types.md#toolkitinfo)). A choice names a variant by its id under its
conflict's id: `{"skills/review": "0a1b2c3d4e5f6a7b"}`. A screenshot run keeps no toolkit and refuses every change as
`unsupported`.

### `toolkit.info`

The toolkit as the last pass left it. No parameters. Result: [ToolkitInfo](types.md#toolkitinfo).

### `toolkit.mergePreview`

What a merge would do, nothing written: while the toolkit is disabled, its first merge of every connected subscription
of this computer; while it is enabled, `joining` joining it. Result: [ToolkitPreviewInfo](types.md#toolkitpreviewinfo).

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the joining subscription's machine; absent or null = this computer |
| `joining` | string (optional): the subscription that would join; absent for the first merge |
| `choices` | object (optional): variants already chosen, by conflict id; their conflicts are settled in the preview |

### `toolkit.enable`

The first merge with the chosen variants, then the setting ([AppConfig](types.md#appconfig)'s `sharedToolkit`).
While a conflict has no choice nothing is written, the toolkit stays disabled and the answer lists the conflicts.
Result: [ToolkitMergeResult](types.md#toolkitmergeresult).

| Parameter | Type |
|---|---|
| `choices` | object: variant ids by conflict id |

### `toolkit.disable`

The setting off and the toolkit's set and ledger forgotten; every folder keeps what it holds, and enabling again is a
new first merge. The history stays and records the turning off. No parameters. Result: [ToolkitInfo](types.md#toolkitinfo).

### `toolkit.resolve`

A pass with the chosen variants: a conflict whose variant is still one of its options is settled and written
everywhere; one that changed meanwhile stays open. Result: [ToolkitInfo](types.md#toolkitinfo).

| Parameter | Type |
|---|---|
| `choices` | object: variant ids by conflict id |

### History

Every change of the set is a record of the toolkit's history (`docs/toolkit-history/PLAN.md`): a pass that took an
edit, addition or removal from a folder, the first merge, a subscription joining, a settled conflict, a restore, an
undo, the toolkit turned off, and the history's start (the set as it was when the history began or was cleared).
Records are kept 30 days. An entry is named `kind/name` (`skills/review`). [ToolkitInfo](types.md#toolkitinfo)'s
`lastChange` names the newest record: a client reloads what it shows of the history when it changes. A screenshot run
has an empty history and refuses the rest as `unsupported`; a refused request (a limit out of range, an unknown record
or entry, the toolkit off) is `invalidArgument`.

#### `toolkit.history`

A page of records, the newest first. Result: [ToolkitHistoryPageInfo](types.md#toolkithistorypageinfo).

| Parameter | Type |
|---|---|
| `before` | string (optional): the previous page's `next`; absent for the first page |
| `limit` | number (optional): 1 to 200; 50 when absent |
| `key` | string (optional): only the records that changed this entry |

#### `toolkit.change`

One record with each entry's diff: its parts that differ before and after the change. Result:
[ToolkitChangeInfo](types.md#toolkitchangeinfo).

| Parameter | Type |
|---|---|
| `id` | string: the record's id |

#### `toolkit.restore`

Puts the entry's value after the change back into the set (or takes it out, when the change removed it), then a pass
writes it into every connected folder with backups. A folder edited since its last pass meets it as a conflict.
Refused while the toolkit is off. Result: [ToolkitInfo](types.md#toolkitinfo).

| Parameter | Type |
|---|---|
| `id` | string: the record's id |
| `key` | string: an entry of that record |

#### `toolkit.undo`

Puts back each entry's value before the change where the set still holds what the change left; the others are left
as they are and listed. Refused for the history's start, for turning off, and while the toolkit is off. Result:
[ToolkitUndoResult](types.md#toolkitundoresult).

| Parameter | Type |
|---|---|
| `id` | string: the record's id |

#### `toolkit.clearHistory`

Forgets every record; the history starts again from the present set. No parameters. Result:
[ToolkitInfo](types.md#toolkitinfo).

## Folders

A folder mapping is a local folder and its copy on a server (`docs/remote-agents/PLAN.md`, Folders): Mutagen keeps the
files in step (two-way-safe), git the history (each side has its own `.git`; branches, tags and `HEAD` go by `git push` /
`git fetch` over the tray's ssh, three states per ref). Its state comes as `folders.changed`
([FolderState](types.md#folderstate)). What is not synchronized: `.git` (folders and files), git's ignore rules as
Mutagen's patterns (`gitIgnores`, which end with exceptions for the files git tracks although a rule matches them), then
the mapping's own patterns (`ignores`). The copy is `~/projects/<name>` of the
service user; a mapping lives as long as its machine or until `folders.unmap`. The history is exchanged after a pass
settles, at an agent's turn end, every 30 s, and on demand; a ref changed on both sides is a `diverged` problem and never
merged or moved by the tray. A folder that is not a repository is synchronized as plain files.

### `folders.list`

Every mapping, by machine, then local folder. Result: [FolderState](types.md#folderstate)[].

### `folders.mutagen`

Mutagen as this computer has it, for a settings page: its version, whether it is downloaded, its daemon and the daemon's
sessions. Read when asked (the session list is one run of Mutagen's `sync list`); nothing is started, downloaded or
changed, so before a first mapping it is neither installed nor running. No parameters. Result:
[MutagenInfo](types.md#mutageninfo). A screenshot run answers the version alone.

### `folders.map`

Without `answers`: the review of a new mapping ([FolderMapOutcome.Review](types.md#foldermapoutcomereview): git's rules, the
proposed own patterns, the paths git ignores now, the CRLF question), nothing stored; for a folder that has a mapping, that
mapping (`mapped`). With `answers`: the line endings settled (`lf`: the local repository switched to LF, refused as
`uncommittedChanges` while its tree has uncommitted changes; `crlf`: the copy's repository gets `core.autocrlf=true`), the
mapping stored, its copy made, and its preparation and first pass started in the background (`mapped`). A server that is
not connected is `machineUnavailable`.

| Parameter | Type |
|---|---|
| `machineId` | string: a stored server |
| `folder` | string: a local folder, a full path |
| `answers` | [FolderAnswers](types.md#folderanswers), optional |

Result: [FolderMapOutcome](types.md#foldermapoutcome).

### `folders.unmap`

Ends a mapping: its session ends (after a last flush when the server is reachable), the mapping is forgotten here and the
tray's refs under `refs/agents-tray/` of the local repository are removed. With `deleteCopy` the copy is deleted on the
server (the server must be connected: `machineUnavailable` otherwise, and nothing changes); without, it stays there.
`failed` when the session could not be ended: the mapping is gone, but the copy is kept, since a session still at work
would carry its deletion here. The local folder is never touched. An unknown mapping is `invalidArgument`.

| Parameter | Type |
|---|---|
| `machineId` | string |
| `folder` | string |
| `deleteCopy` | bool |

Result: null.

### `folders.setIgnores`

The mapping's own patterns replaced (each checked: `invalidArgument` names a pattern Mutagen would not read). The session
is flushed, then made again with the new list: what becomes ignored stays as it is on each side; what stops being
ignored is merged (a file that differs on the two sides becomes a conflict).

| Parameter | Type |
|---|---|
| `machineId` | string |
| `folder` | string |
| `ignores` | string[] |

Result: [FolderState](types.md#folderstate).

### `folders.resolve`

One conflict or diverged ref resolved ([FolderResolution](types.md#folderresolution)). A file conflict: the losing side's
path is moved aside on its own machine (never deleted), and a flush carries the kept side over. A diverged ref: the losing
side's ref is moved to the winner's value (its old value kept under `refs/agents-tray/kept/`), the checked-out branch's
index reset; to merge instead, merge the server's branch here (the exchange fetched it to
`refs/agents-tray/<machineId>/heads/<branch>`) and the next exchange moves the server forward. A path or ref the mapping
does not report is `invalidArgument`; a server that is not connected is `machineUnavailable`.

| Parameter | Type |
|---|---|
| `machineId` | string |
| `folder` | string |
| `resolution` | [FolderResolution](types.md#folderresolution) |

Result: [FolderState](types.md#folderstate).

### `folders.exchange`

The files flushed and the history exchanged now rather than at the next round. Result: [FolderState](types.md#folderstate).

| Parameter | Type |
|---|---|
| `machineId` | string |
| `folder` | string |
