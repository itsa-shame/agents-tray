# Methods

The backend's methods, by area: `area.method`, the C# API's method name without `Async`, in camelCase. Parameters are
named (`params` is an object of them, see [README](README.md#messages)); types link to [types.md](types.md). A call
about what belongs to a machine names the machine ([README](README.md#machines)). The
connection's own methods (`hello`, `backend.exit`), the CLI's `launch.settings` and the notifications are in the
[README](README.md); the CLI's `askpass.password` in [relay.md](relay.md#the-clis-askpass-question).

## Machines

### `machines.list`

The machines agents run on: this computer first (id `local`, its host name), then the servers added in the settings, in
the order they were added ([README](README.md#machines)).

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
the run is cancelled, `machines.endSession` is called, or after 30 minutes. When the stored servers change the backend
sends `machines.changed` ([MachinesChange](types.md#machineschange)).

A server's backend and a screenshot run (`--demo`) set no server up: these methods fail with `unsupported`. A call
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

A new ed25519 key pair without a passphrase in `~/.ssh` (made 0700 when missing), named `id_ed25519_agents_tray`, then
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

Reads every agent now (the client decides how often: the card asks more often while it is open).

| Parameter | Type |
|---|---|
| `query` | [SessionsQuery](types.md#sessionsquery) |

Result: [SessionsSnapshot](types.md#sessionssnapshot).

### `sessions.history`

Up to `max` finished sessions per agent, newest first, without `excludeIds`.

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

Asks the runner of the session whose process is `pid` on the machine `machineId` (the CLI that started it from the tray, see
[runner.md](runner.md)) to select its terminal tab. A session started outside the tray has none: not handled, and the
client looks for the session's window itself. A handled outcome with a `window` leaves bringing that window to the front
to the client (on Windows only the process with the user's last input may).

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `pid` | integer |

Result: [SessionFocusOutcome](types.md#sessionfocusoutcome).

### `sessions.stop`

Ends a session's process and every process it started: through the session's runner when it has one (its terminal then
closes), else the process tree from one snapshot. The stop's `machineId` names the session's machine.

| Parameter | Type |
|---|---|
| `stop` | [SessionStop](types.md#sessionstop) |

Result: [SessionStopOutcome](types.md#sessionstopoutcome).

## Subscriptions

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

Deletes a removed Codex or Antigravity subscription's folder.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `id` | string |

Result: `null`.

### `subscriptions.seedChoices`

What the agent's main folder can copy into a new subscription's folder.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |

Result: [SeedItem](types.md#seeditem)[].

### `subscriptions.addWithFolder`

A Codex or Antigravity subscription in a folder of its own, with the chosen items copied in.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `name` | string |
| `items` | [SeedItem](types.md#seeditem)[] |

Result: [AccountsChange](types.md#accountschange).

### `subscriptions.addWithToken`

A Claude subscription with its setup token (kept protected).

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `name` | string |
| `token` | string |

Result: [AccountsChange](types.md#accountschange).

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

### `settings.togglePinnedSession`

| Parameter | Type |
|---|---|
| `session` | [RecentSession](types.md#recentsession): a pin keeps no machine, so only this computer's sessions are pinned |

Result: `null`.

### `settings.setSubscriptionConfig`

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `accountId` | string |
| `choice` | string \| null |

Result: `null`.

### `settings.setVersionPref`

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `pref` | [AgentVersionPref](types.md#agentversionpref) |

Result: `null`.

### `settings.setSubscriptionLaunch`

The subscription's own launch method (a [LaunchApp](types.md#launchapp)'s `id`), or `null` so it follows the default
([LaunchMethods](types.md#launchmethods)). A code that is not one clears it too.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |
| `agent` | [AgentKind](types.md#agentkind) |
| `accountId` | string |
| `appId` | string \| null |

Result: `null`.

## Installations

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
| `agent` | [AgentKind](types.md#agentkind) |

Result: [AgentFeed](types.md#agentfeed) \| null.

### `installations.feed`

The version list, downloaded when the cached one is old or `refresh` asks.

| Parameter | Type |
|---|---|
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
agent runs on (the subscription's).

| Parameter | Type |
|---|---|
| `request` | [LaunchRequest](types.md#launchrequest) |

Result: [LaunchOutcome](types.md#launchoutcome): `appMissing` when the method's app is gone, `helperMissing` when the
IDE lacks the tray's helper.

### `launch.setupToken`

A terminal running `claude setup-token`, for a new Claude subscription.

| Parameter | Type |
|---|---|
| `machineId` | string (optional): the machine ([README](README.md#machines)); absent or null = this computer |

Result: [LaunchOutcome](types.md#launchoutcome).

### `launch.install`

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
