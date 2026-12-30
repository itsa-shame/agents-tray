# Remote agents — the clients' screens

What the Windows client built in stage R7 of [PLAN.md](PLAN.md), for the macOS (R8) and Linux (R9) clients to port:
every screen and dialog of remote agents with its elements, states, texts and ids, the calls it makes and the
notifications it follows, and the choices R7 took where the plan left one open. The protocol is
[docs/protocol](../protocol/README.md); the manual cases are [12-remote-agents](../testing/windows/12-remote-agents.md).

Screenshots are made by `agents-toolkit --screenshots <folder>` from made-up data (the demo backend with two made-up
servers laid over it: `Common/Shell/Demo/DemoMachines.cs`) and live beside the README's in
[docs/screenshots](../screenshots) as `remote-*.png`.

## Where it lives in the Windows client

| Part | Files (`frontend/windows/src/AgentsToolkit.WinUI/`) |
|---|---|
| Settings › Machines | `Components/Machines/MachinesPage.xaml`, `ViewModels/MachinesViewModel.cs`, `MachineRow` |
| Settings › Machines › Folder sync | `Components/Folders/FolderSyncPage.xaml`, `ViewModels/FolderSyncViewModel.cs`, `FolderRow`, `FolderDetailsView.xaml`, `ViewModels/FolderDetailsViewModel.cs`, `Helpers/FolderTimes.cs` |
| Settings › Machines › Mutagen | `Components/Folders/MutagenPage.xaml`, `ViewModels/MutagenViewModel.cs`, `MutagenSessionRow` |
| Add machine | `Components/Machines/AddMachineView.xaml`, `ViewModels/AddMachineViewModel(.Server, .Access, .Check, .Install).cs` |
| Add subscription | `Components/Subscriptions/AddSubscriptionView.xaml`, `ViewModels/AddSubscriptionViewModel(.Machine, .Install, .Form, .Browser).cs`, `Helpers/WizardMachines.cs`; Add machine inside it through `Machines/ViewModels/AddMachineEmbedding.cs` |
| A run's steps | `Components/Machines/RunStepsView.xaml`, `ViewModels/RunViewModel.cs`, `RunStepRow.cs`, `Helpers/RunSteps.cs`, `Models/RunStep.cs` |
| Clean | `Components/Machines/CleanMachineView.xaml` (+ `CleanWindowView.xaml`), `ViewModels/CleanMachineViewModel.cs` |
| Folder review | `Components/Folders/FolderReviewView.xaml`, `ViewModels/FolderReviewViewModel.cs` |
| A mapping's details | `Components/Folders/FolderDetailsView.xaml`, `ViewModels/FolderDetailsViewModel.cs`, `ConflictRow`, `ProblemRow` |
| Words for kinds | `Components/Machines/Helpers/MachineStates.cs`, `ProbeFindings.cs`, `ExistingInstallChoices.cs`; `Components/Folders/Helpers/FolderStates.cs`, `IgnoreLines.cs`; `Resources/Texts.Machines.cs`, `Texts.Folders.cs` |
| The card | `Components/Card/ViewModels/CardViewModel.Machines.cs`, `Models/AccountRow.cs`, `SessionRow.cs`, `Helpers/CardRows.cs`, `FolderMarks.cs`, `CardView.xaml`, `SubscriptionsView.xaml` |
| Settings' machine select | `Components/Settings/ViewModels/SettingsViewModel.Machines.cs`, `.Subscriptions.cs`, `.Versions.cs` |
| Shell | `Common/Shell/AgentActions.Machines.cs`, `AgentActions.Folders.cs`, `TrayController.Machines.cs` (the windows), `TrayController.Subscriptions.cs` (Add subscription), `TrayController.Screenshots.Machines.cs`, `TrayController.Screenshots.Subscriptions.cs` |

Each view model is plain .NET (no XAML types) and has unit tests in `AgentsToolkit.WinUI.Tests` (`Components/Machines`,
`Components/Folders`, `Components/Card/ServerRowsTests`, `Resources/RemoteTextsTests`): port them with the code.

## Decisions taken in R7

The plan's decisions stand; these are the UI's own, each chosen as the nearest existing screen does it.

| # | Choice | Why |
|---|---|---|
| U1 | Settings › **Machines** is a top-level page after the Agents section, an IDE-like table ("+ − ✎") with the selected machine's details under it. Two pages are under it in the tree: **Folder sync** (a server's folders and the selected one's details) and **Mutagen** (the facts of the tool that keeps the files in step) | The settings are a tree of pages with tables (Subscriptions, Configurations); a per-server tree node would make the tree change with the data. The folders have a table, a mapping's facts, conflicts and patterns: under a server's details they made one page two screens long; Mutagen is read by a few and belongs beside the folders, not among them |
| U2 | A server's subscriptions and agents' CLIs are the existing **Subscriptions** and **Installations** pages with a **Machine** select (shown once a server is stored); the Machines page links to them with the server chosen | One implementation of each table, the same rules for every machine; "what these pages show for this computer, for that server" |
| U3 | A server's version choices (the install the tray runs, Freeze updates) are drafted like this computer's and written by OK / Apply, each with the call that changes it on the server (`settings.setVersionPref`, `installations.setFreeze` with the machine) | They live in the server's database (decision 4); `settings.apply`'s draft is this computer's. The page behaves the same for both |
| U4 | Add machine, Clean and the folder review are **windows of their own** (panel windows like the history and the settings), not dialogs | They hold forms, long lists and minutes of output; a content dialog over the card is too narrow |
| U5 | Add machine is a **step flow**: Server → Host key → Access → Check → Install, a step header across the top, Back / the step's action / Cancel at the bottom | The plan's order; each step has one decision |
| U6 | The **password** lives only in the view's password box (no reveal button). The view model reads it when it makes the probe's `SetupLogin` and clears the box when the probe returns, and when the window closes | Decision 10 and "never kept in a view model longer than the call needs"; the backend's session holds it afterwards |
| U7 | **Retry** after a failed setup probes again: the setup ended its session (and the password), so a password login goes back to the Server step with "Enter the password again to retry"; a key login re-probes at once | setUp ends its session whatever the result; setup is idempotent |
| U8 | A refused **login** (authentication, sudo, host key, unreachable, ssh missing) goes back to the Server step with the reason; a server that cannot be set up as it is stays on Check with the refusal | The first is fixed in the login's fields; the second is not fixed in this window |
| U9 | **Decision 20** is a box in the Check step: the kind's text and the Set up button relabelled (**Update in place** for this install's older part, **Set up again** for this build's or a half-done one); **Clean first…** always offered; another install's, a broken or a newer part can only be cleaned. Clean first shows the clean's choices in place and, once clean, Set up goes on through the same session | The session stays open after a clean that ended well (`docs/protocol/methods.md`) |
| U10 | **Clean**: the confirmation is the danger button that names the server ("Clean build box"); the three boxes are ticked by default, unticking shows what stays (caution colour) | Decision 21; the window itself is the question, a second dialog would ask twice |
| U11 | **Update…** runs in a sheet over the settings (its steps under why it is needed; docs/settings-sheets/PLAN.md); the button is the accent while the server part needs it, and closing the sheet leaves the run going | An update has four short steps and no choices; the page keeps its length |
| U12 | **Remove** asks first and says what it does not do ("nothing on the server changes… use Clean…") | Remove and Clean are easy to confuse |
| U13 | **Rename** is inline in the table (double click or ✎), as subscriptions are renamed; the name is checked here first (1–40, one line) and by `machines.rename` | New method `machines.rename` (protocol 4, no version change): the only protocol change of R7 |
| U14 | A server's **tile**: the server mark in the corner opposite the launch method's icon; the plan line, the tooltip and the launch name end with the machine's name; an unreachable machine's tile is drawn at 45 % and its details say why; **New agent** is disabled with the reason as its tooltip and under the launch line; the folder menu's entries say why instead of launching | The machine must be seen before a launch; the reason must be where the user looks |
| U15 | A server's **session row**: the server mark before the title, the machine's name first in the details; detached: a "cord pulled apart" mark in the caution colour and **Attach a terminal** (the console icon) instead of Go to window; while attaching, a ring until a terminal shows it (at most 45 s); Open folder opens the local folder the copy is of; a folder with conflicts or a diverged branch: the warning button **Resolve…** opens Settings › Machines on that folder | R5's open item: Attach as an action, a busy state, the machine and detached marks |
| U16 | The **folder review** replaces the silent defaults: git's rules and the paths git ignores now (shown), the own patterns (editable, the default list for a folder without git), the CRLF question with **Switch to LF (recommended)** preselected — CRLF preselected and LF disabled while the tree has uncommitted changes — then **Copy and start**. Cancel launches nothing and says nothing | Decisions 18, 19; "what stays local is seen before the first pass" |
| U17 | While a launch waits for its folder's **first copy**, the launching tile shows a bar and the launch line "Copying to build box: files: 120 of 300 · 3.4 MB of 12 MB" (or "Preparing the copy on build box…") until the launch call returns | The call waits for the first pass (R6); `folders.changed` carries the progress |
| U19 | A server session's **folder mark** comes right after the server's name in the details ("build box · files: conflicts · Claude · …"), "detached" stays last | The details end in "…" on a narrow card: the walk showed the mark cut off at the end (R6 put it last; the Linux and macOS clients follow this order when they take R7) |
| U20 | **Recent** and the history name a server's session by its server and the local folder its copy is of; **Resume** starts it through that local folder (the launch finds the copy by the mapping), and a session whose folder is no longer mapped says so (`ResumeNotMapped`) instead of launching | `launch.launch` on a server takes a local folder; the server path alone was refused as a missing folder |
| U21 | A run's **result** ("build box is set up.", the clean's result and kept packages) is above its steps | The output under the steps pushes the end of the window out of sight |
| U18 | The settings' **tiles** and **launch method** pages list a server's subscriptions too ("Main (build box)"), keyed by subscription key; the **configurations** page lists this computer's only | Tile looks and launch methods are this computer's choices by key (R4); a server's configurations are its own |

## Data the screens follow

| Notification / call | Who | What |
|---|---|---|
| `machines.list` at start, then `machines.changed` | shell → card, settings, Machines page, machine selects | The machines with `connection`; the card and the selects re-read the last scan with them |
| `machines.progress` | shell → every run's view model (filters by its run id) | A step's state and one output line each |
| `folders.list` at start, then `folders.changed` | shell → card (session marks, first-copy bar) and the Folder sync page | Every mapping's state |
| `folders.mutagen` when the Mutagen page shows and on Refresh | shell → Mutagen page | Mutagen's version, program, data folder, daemon and sessions |
| `sessions.scan` (2 s / 10 s) | card | A server's sessions (`machineId`, `launch`, `detached`), `servers[]` (installed, signed in, plan, stale) |
| `state.changed` | card, settings | Server subscriptions in `accounts` (stamped), `servers[]` settings (version prefs) |
| `launch.settled` | card | Ends "New agent"'s busy state; ends the first-copy bar for its launch |

## The card

![card](../screenshots/remote-card-dark.png) ![unreachable](../screenshots/remote-card-unreachable-dark.png)

| Element | Rule | Id (`ui-ids.md`) |
|---|---|---|
| Server tile | `Row.IsServer`: the server mark top-left (12 px), plan "Max 5x · build box", tooltip line "Runs on build box" (`MachineTip`) | `tile:<machine>/<id>`, its mark `tile-machine` |
| Unavailable tile | `Row.IsAvailable` false (the machine is not `connected`): opacity 0.45; details line `UnavailableText` ("build box is not connected: unreachable", `MachineNotConnected`) | `details-unavailable` |
| New agent | disabled while the selected tile is unavailable; tooltip = the reason | `card-new-agent` |
| Launch note | under the launch line: the first copy's progress (`LaunchCopying`, `LaunchPreparing`), else the unavailable reason; cut with "…", the whole text in its tooltip | `card-launch-note` |
| Launch bar | under the note while the launch waits for the first copy: 0–100 by bytes, else files; without a value while it prepares or no total is known (Windows) | `card-launch-progress` |
| Cancel launch | ✕ beside New agent while any launch is pending: the card stops waiting at once and calls `launch.cancel` for each (the call's `callId`, a started launch's id); on a server during the first copy the backend drops that unfinished mapping, the part copied stays (Windows) | `card-cancel-launch` |
| First-copy bar | a thin bar at the bottom of the launching tile, 0–100 by bytes, else files | `tile-progress` |
| Session row of a server | the server mark; details "build box · files: conflicts · Codex · … · detached" | `session:<id>` with `session-machine`, `session-detached`, `session-attaching` |
| Attach | detached rows: the console icon (`AttachSession`); a click on the row does the same; calls `sessions.attach`, then waits for `launch.settled` like a launch | `attach` |
| Go to window | this computer's rows and an attached server's (`sessions.focus` → the local runner) | `focus` |
| Open folder | this computer's folder, or the mapping's local folder (`FolderMarks.MappingOf`) | `open-folder` |
| Resolve | rows whose folder has conflicts or a diverged ref: opens Settings › Machines › Folder sync on that mapping | `resolve` |
| Stop | unchanged (`sessions.stop` with the machine) | `stop` |
| Recent row of a server | "build box · api · 2h ago" (the local folder's name, `RecentPlaces`); Resume through the mapping's local folder (`RecentRow.ResumeFolder`), `ResumeNotMapped` without one | `recent:<id>`, `resume` |

The launch: `launch.launch` → `folderNotMapped` → the review window → `folders.map` with the answers → `launch.launch`
again → `started` (the call returns after the first pass). A refusal of `folders.map` is told with its reason
(`RefusalText`). A server's launch carries its placeholder id as the request's `callId`; cancelled, its answer (the
`failed` "The launch was cancelled.", or a `started` launch, which is cancelled in turn) is not told. Cancelled while
the review window was open nothing is mapped; while `folders.map` ran, the new mapping is unmapped (copy kept).

## Settings › Machines

![machines](../screenshots/remote-machines-dark.png)

| Element | Rule | Calls | Id |
|---|---|---|---|
| Help | `MachinesHelp` | | |
| Table | columns Name · Address · State; this computer first as "This computer (host)"; a server's address `user@host[:port]`; the state coloured (connected normal, connecting accent, needs update / not checked caution, unreachable critical) | | `machines-rows`, rows `machine:<id>` with cells `name`, `address`, `state` |
| + | opens Add machine | | `machines-add` |
| − | a server: asks (`RemoveMachineTitle`, `RemoveMachineText`), then removes | `machines.remove` | `machines-remove` |
| ✎ / double click | a server: the name becomes a text box with Save and Cancel, checked (1–40, one line) | `machines.rename` | `machines-rename`, `machine-name`, `machine-name-save` |
| This computer | `ThisComputerHelp` (where its subscriptions and CLIs are) | | |
| Connection | state, then the problem with what to do and "(tries again at 12:03:50)" (`MachineStates.ProblemText`) | | `machine-connection`, `machine-problem` |
| Address, Key, Server part | `user@host[:port]`; the identity file, or "your SSH agent or SSH configuration"; the known build | | `machine-address`, `machine-key`, `machine-build` |
| Update | enabled while connected or needing an update; the accent while needed, with `UpdateHelp` (both builds); its steps inline | `machines.update` + progress | `machine-update`, `machine-update-help`, `machine-update-done`, `run-step:*` |
| Clean… | opens the Clean window | | `machine-clean` |
| Links | "Subscriptions on build box", "Agents' CLIs on build box", "Folders on build box": the pages with the server chosen | | `machine-subscriptions`, `machine-installs`, `machine-folders` |

## Settings › Machines › Folder sync

![folders](../screenshots/remote-folders-dark.png)

The page shows one server's folders. A card's conflict mark opens it on its mapping, the Machines page's "Folders on …" link on its server. The times are counted when the page shows and on every `folders.changed`.

| Element | Rule | Calls | Id |
|---|---|---|---|
| Help | `MachineFoldersHelp` | | |
| Without a server | `FolderSyncNoServers` and the link **Open Machines** | | `folder-sync-no-servers`, `folder-sync-machines` |
| Machine | a select of the stored servers (the first one at start); while the shown server is not connected, the note "build box is not connected: unreachable" with the problem (`MachineStates.Note`) | | `folder-sync-machine`, `folder-sync-machine-note` |
| Folders table | Folder here (its copy's path is in the details) · State (`FolderStates.Status`: paused first, then a problem, then conflicts, then the activity with progress) · Synchronized (`FolderTimes.SyncedShort`: "14:03, from the server", with the date when it is another day; a dash before the first synchronization); "+": pick a folder, the review, `folders.map` (enabled while the server is connected); "−": ends the selected mapping | `folders.map`, `folders.unmap` | `folders-rows`, rows `folder:<local folder>` (cell `synced`), `folders-add`, `folders-unmap`, `folders-empty` |
| Unmap | asks: Delete the copy (danger) / Keep the copy / Cancel, with `UnmapText` | `folders.unmap` (`deleteCopy`) | dialog |

The selected mapping's details (`FolderDetailsView`, id `folder-details`):

| Element | Rule | Calls | Id |
|---|---|---|---|
| State | `FolderStates.Status`, a bar during a download or the first pass | | `folder-state` |
| Copy on the server | the copy's path, selectable | | `folder-copy` (the facts' grid: `folder-facts`) |
| Files | `FolderTimes.Files`: "14:03 (2m ago), changes came from the server" (`syncedAt`, `syncedFrom`: this computer, the server, both sides); "nothing has been synchronized yet" before the first pass that moved something | | `folder-files` |
| Git history | `FolderTimes.History`: "13:40 (25m ago), branches and tags came from this computer; checked 1m ago" (`historyMovedAt`, `historyMovedFrom`, `exchangedAt`); "no branch or tag has moved yet"; for a folder without a repository, that only its files are kept in step | | `folder-history` |
| Line endings | "switched to LF" / "CRLF here; the server's git converts"; the row is left out when the review changed nothing | | `folder-line-endings` |
| Sync now | flush and exchange now | `folders.exchange` | `folder-exchange` |
| Open folder | the local folder | `launch.openFolder` | `folder-open` |
| Conflicts | a table: each conflict's path and kind (`ConflictText`), each diverged ref ("main moved on both sides…; to merge instead, merge refs/agents-tray/<machine>/heads/main here"); **Keep this computer's** / **Keep the server's** | `folders.resolve` (`path` or `ref`) | `folder-conflicts`, rows `conflict:<path>` / `diverged:<ref>` with `keep-local`, `keep-server` |
| Problems | each worded (`FolderProblemText`) with its raw detail under it | | `folder-problems`, rows `folder-problem:<kind>` |
| Own patterns | a text box, one pattern a line; Save is enabled while it differs from the saved list; a pattern that does not read (`FolderIgnores.IsValid`) is refused here, the backend's refusal shown the same way | `folders.setIgnores` | `folder-patterns`, `folder-save-patterns`, `folder-patterns-error` |
| Git's rules | read-only, monospace | | `folder-git-rules` |

## Settings › Machines › Mutagen

![mutagen](../screenshots/remote-mutagen-dark.png)

Facts only (`MutagenViewModel` over `folders.mutagen`): nothing on the page starts, stops or changes Mutagen. It is read when the page shows and on Refresh; a later answer replaces an earlier one.

| Element | Rule | Calls | Id |
|---|---|---|---|
| Help | `MutagenHelp`: what Mutagen does here, and that the tray's own copy leaves a Mutagen of the user's alone | | |
| Error | the backend's refusal (`ActionError` and its text), or why the sessions could not be read (`MutagenError`); the facts read before stay | | `mutagen-error` |
| Version | the pinned version; "0.18.1 (not downloaded yet)" before the first folder | `folders.mutagen` | `mutagen-version` |
| Daemon | "running" / "not running (it runs while a folder is synchronized)" | | `mutagen-daemon` |
| Program, Data folder | the paths, selectable | | `mutagen-program`, `mutagen-data` |
| Sessions table | Refresh over it; Folder (the mapping's local folder; "<name> (no folder in the tray)" for a session no mapping owns) · Server (its name) · State (Mutagen's own word; ", paused" or ", the server is not connected" in the caution colour; red with a last error or conflicts; busy unless `watching`) · Cycles; under each row its id, what each side counted ("here: 1204 files, 18.4 MB · server: …"), the conflicts and the last error | `folders.mutagen` | `mutagen-refresh`, `mutagen-sessions`, rows `mutagen-session:<name>` (line `detail`), `mutagen-empty` |

## The machine select (Subscriptions, Installations)

![subscriptions](../screenshots/remote-subscriptions-dark.png)

Shown once a server is stored: "This computer (host)", then each server; the installs table's label names the machine ("Found on build box:", `InstallsFieldOn`). The page then lists that machine's agents
(installed there or with a subscription there), its subscriptions and installs, and every call names the machine:
`subscriptions.rename/remove/addWithFolder/seedChoices/deleteFolder`, a sign-in's
`launch.launch` with `signIn`, `installations.snapshot/feed/cachedFeed/installMethods/planInstall`, `launch.install`,
`launch.switch/uninstall` (the install carries its machine). A server that is not connected shows its last data and a
caution note ("build box is not connected: unreachable. …"); its calls fail with `machineUnavailable`, told as an action
error. The default subscription drafted on a server's row is its key (`build-box/main`); OK sets it with
`subscriptions.setDefault` on that machine. Ids: `subscriptions-machine`, `subscriptions-machine-note`,
`versions-machine`, `versions-machine-note`.

## Add machine (window `add-machine`)

![server](../screenshots/remote-add-server-dark.png) ![host key](../screenshots/remote-add-hostkey-dark.png)
![access](../screenshots/remote-add-access-dark.png) ![check](../screenshots/remote-add-check-dark.png)
![existing](../screenshots/remote-add-existing-dark.png) ![install](../screenshots/remote-add-install-dark.png)
![failed](../screenshots/remote-add-failed-dark.png)

| Step | Elements | Calls | Ids |
|---|---|---|---|
| Server | Address (hint), Port (22), Login (+ `LoginHelp`), Sign in with: Password / Key file (+ path and Browse…, a file picker) / As in my SSH configuration; the password box labelled `PasswordField` or `SudoPasswordField`, `PasswordHelp`; `RetryNeedsPassword` after a probe used it. Next checks the values as ssh reads them (`AddressInvalid`, `PortInvalid`, `LoginInvalid`, `KeyFileMissing`) | `machines.hostKey` | `add-machine-address`, `-port`, `-login`, `add-machine-auth:Password|KeyFile|SshConfig`, `-key-file`, `-browse`, `-password`, `-password-again`, `-next` |
| Host key | `HostKeyText` (how to compare), type, fingerprint (selectable, monospace); a trusted key says so and the button reads Next; a key that changed meanwhile is shown again (`HostKeyMoved`) | `machines.trustHostKey` | `add-machine-key-type`, `-fingerprint`, `-key-trusted`, `-key-moved`, `-trust` |
| Access | Name in the tray (the address at first), the key for the agents' account (a select of `~/.ssh/*.pub`, ed25519 first; "(in the SSH agent)" without a private key file) and **New key pair**, `PublicKeyHelp`; the agents to install (ticked: the ones installed on this computer); decision 22's note in a box (`AgentsNote`) | `machines.publicKeys`, `machines.createKey` | `add-machine-name`, `-key`, `-new-key`, `-no-keys`, `add-machine-agent:Claude|Codex|Antigravity`, `-note`, `-check` |
| Check | "Checking the server…", then the findings: System, Administrator rights, Free in /home, Will install (packages, the server part, the agents); a refusal (`CheckRefused` + the reason's text + its detail); decision 20's box (`ExistingTitle` + the kind's text); Set up / Update in place / Set up again; Clean first… (the clean in place) | `machines.probe`; `machines.clean` with the session | `add-machine-findings`, `-refusal`, `-existing`, `-setup`, `-clean-first` |
| Install | `RunTakesMinutes` (while it runs) or the result above the steps, the run's steps (prepare, packages, agents' account and key, keep running after logout, maintenance helper, server part, one per agent, install record, check the connection), the output (Show output), Cancel; then "build box is set up." and Close, or the failure and Retry | `machines.setUp`, `machines.cancel` | `run-steps`, rows `run-step:<step>[:<agent>]`, `run-output`, `run-output-toggle`, `run-failure`, `add-machine-cancel-run`, `-retry`, `-done`, `-close` |

The busy line ("Reading the server's host key…", "Checking the server…") is `add-machine-busy`; an error with its
detail `add-machine-error`; Back `add-machine-back`. Closing the window (Esc, ×, Cancel, Close) ends an unused
session (`machines.endSession`) and empties the password box; a run in progress keeps the window (Esc does nothing) and
goes on in the backend if the window is closed by its ×.

## Add subscription (window `add-subscription`)

![machine](../screenshots/add-subscription-dark.png) ![new server](../screenshots/add-subscription-server-dark.png)

Opened for one agent by the card's "+" and by the tray menu's **Add subscription ▸**: both list Claude, Codex and
Antigravity whatever is installed ("Claude…", ids `menu-item:claude`, `codex`, `antigravity`). One window at a time: the
same agent's request brings it forward, another agent's replaces it unless a new server's setup runs there. Opening it
hides the card. The title is `AddClaudeSubscription` / `AddCodexSubscription` / `AddAntigravitySubscription`. While it
is open the shell scans as often as for an open card (2 s) and gives it every scan and every `machines.changed`
(`Show(MachineFacts)`): the waits below end on what a scan shows.

The header (`add-subscription-steps`, items `add-subscription-step:<step>` with `model.IsCurrent`, `model.IsDone`)
shows the path the choice takes, numbered along it:

| Path | Steps |
|---|---|
| the agent is there | Machine → Subscription |
| the agent is missing there | Machine → Agent ("Install Codex") → Subscription |
| a new server | Machine → Server → HostKey → Access → Check → Install → Subscription |

| Step | Elements | Calls | Ids |
|---|---|---|---|
| Machine | `MachineStepHelp`; a radio row each: **This computer (host)** (`ThisComputerOption`; `ThisComputer` before the machines are read), each stored server by name, **A new server…** (`NewServerOption`); under each a detail: the agent there (`AgentThere`, `AgentMissing`, or `ReadingMachine` while the scan has not said), for a server after its address (`user@host[:port] · …`); a server that is not connected is disabled with `MachineNotConnected`'s reason; the new server's `NewServerNote`. Until the person picks one, the first available machine with the agent is chosen, else this computer. Next is enabled for a new server, or for a machine that can be asked and whose agents are known | none | `add-subscription-machine:<id>` (`local` for this computer), `add-subscription-new-server`, `add-subscription-next` |
| Agent | `InstallAgentIntro` (the agent, the place: `OnThisComputer` / `OnMachine`); `InstallField`; the methods as radio rows (the first `InstallRecommended`, as Settings › Installations offers them: `InstallPicks`); the line under them (`InstallCommandHelp` with the command, or why it cannot run); **Install…**; then `WaitingForInstall` until the scan finds the agent there, and the window goes on by itself. Install can be pressed again. `ReadingInstallMethods` while they are read; `InstallMethodsFailed` (with the detail) or `InstallNoMethod` | `installations.installMethods`, `installations.planInstall`, `launch.install` (a terminal; a server's through `ssh -t`) | `add-subscription-install-intro`, `add-subscription-method:<InstallMethod>`, `add-subscription-install-help`, `add-subscription-install` |
| Server … Install | Add machine's own view model and view inside the window (`AddMachineEmbedding`): its header hidden (this window's names the steps), Back on Server returns to Machine, the window's agent ticked and disabled with `AgentRequiredNote`, and after "build box is set up." **Next** goes on to the subscription (Settings › Machines does not open). Everything else as in Add machine (U5–U9, U21): the password box, the session, Close / Cancel, Esc doing nothing while the setup runs. The steps are kept while the person goes back to Machine and returns; once the server is set up they are not (it is a stored server then) | Add machine's | Add machine's (`add-machine-*`), plus `add-machine-required-agent`, `add-machine-continue` |
| Subscription | first, while a server connects or its part of the scan has not come: `WaitingForMachine`. Then, for **Claude** and for **Codex / Antigravity signed in there**, the folder form (the agent's help, Antigravity's warning, Name, "Copy from <master>, the master <agent> subscription:" with what to copy; on a server, what that machine's master has), **Add and sign in**: the subscription gets a folder of its own, and its sign-in opens in a terminal (on a server through `ssh -t`, `run --sign-in`, Claude's `auth login`). **Not signed in there**: `SignInIntro`, Name (empty at first, the hint reads "Main"; a name typed is given to the main subscription there before the sign-in starts, a refusal — taken, too long — shows under the field and nothing starts; left empty, the name it has stays; `SignInNameHelp`), **Sign in**, then `WaitingForSignIn` until the scan sees the login, then `SignedInDone` and the last button reads Close. A subscription added on a server closes the window (the card shows its tile); one added on this computer goes on to its browser profile (`BrowserStepIntro`, **Browser profile** with Chrome's and Edge's profiles, **New profile**, the agent's help; **Done** saves it, Close skips it; docs/chrome-profiles/PLAN.md) | `subscriptions.seedChoices`, `subscriptions.addWithFolder` (then its sign-in), `subscriptions.rename` (the main subscription's name) and a sign-in's `launch.launch` — each with the machine | `add-subscription-folder-name`, `-folder-warning`, `-folder-error`, `seed:<key>`; `add-subscription-sign-in-intro`, `-sign-in-name`, `-sign-in-name-error`, `-sign-in`, `-signed-in`; `add-subscription-browser`, `-browser-profile`, `-new-browser-profile`, `-browser-help`; `add-subscription-add` |

The bottom row: **Back** (`add-subscription-back`; from Agent and Subscription to Machine), the step's action (Next,
Install…, Add / Add and sign in, Sign in) and **Cancel** / **Close** (`add-subscription-close`). The busy line with a
ring is `add-subscription-busy`, a step's error with its detail `add-subscription-error`. Closing the window ends a new
server's unused session and empties its password box, as Add machine's close does.

Decisions taken with it (the user's: a window with steps; a missing agent installed from the window; the tray menu's
entry the same window; every agent in "+"):

| # | Choice | Why |
|---|---|---|
| U22 | A **window of its own** with Add machine's size; a new server's steps are **Add machine's view model and view** inside it (`AddMachineEmbedding`), this window drawing the header for the whole path | One implementation of the setup's rules, texts and ids; the person sees one path from the agent to the subscription |
| U23 | "+" and the tray menu list **every agent**; the Machine step says where each is installed, and a missing one is **installed from the window** (this computer as a server) with the method Settings › Installations would pick | Adding a subscription for an agent that is only on a server, or nowhere yet, needs no detour through the settings |
| U24 | Signed in means **the scan's signed-in list** of that machine (Claude always); a main tile does not count | The main Codex and Antigravity tiles show before their sign-in (SUB-22): the old "+" read the scan too |
| U25 | The card's **inline Claude form is removed**; the tray menu's **Add subscription ▸** opens the same window; the card hides when it opens | One place to add a subscription for any machine; the card is a flyout and the window takes the focus |
| U26 | A **subscription added closes the window**; a **sign-in** shows its result and waits for Close; the setup's **Next** is the only way from a new server to its subscription | The terminal of a sign-in may still be finishing; a new server's result is worth reading before going on |
| U27 | While the window is open the scan runs **every 2 s** (an open card's rate) | Its waits (an install, a sign-in, a server connecting) end on a scan |

In the Windows client: `Components/Subscriptions/` (`AddSubscriptionView.xaml`, `ViewModels/AddSubscriptionViewModel(.Machine,
.Install, .Form).cs`, `MachineOption`, `MethodOption`, `WizardStepItem`, `Helpers/WizardMachines.cs`,
`Models/MachineFacts.cs`, `AddSubscriptionStep.cs`, `SubscriptionForm.cs`), `Components/Machines/ViewModels/AddMachineEmbedding.cs`,
`Components/Settings/Helpers/InstallPicks.cs` (the methods and the command, shared with Installations), the shell's
`TrayController.Subscriptions.cs` and `TrayMenus.AddSubscription`, the texts in `Resources/Texts.Subscriptions.cs`;
tests in `AgentsToolkit.WinUI.Tests/Components/Subscriptions`. The e2e page object is
`e2e/pages/subscriptions/add-subscription-window.ts` (its `server` is the Add machine page object over this window).

## Clean (window `clean-machine`)

![clean](../screenshots/remote-clean-dark.png) ![done](../screenshots/remote-clean-done-dark.png)

`CleanIntro` (what goes), "Also remove:" with **The agents' sign-ins and the server's subscriptions**, **Sessions and
their transcripts**, **Copies of local folders (~/projects)** — all ticked; all three: `CleanAllNote`; fewer:
`CleanKeepNote` (caution). The danger button "Clean build box" runs `machines.clean` with `machineId` (a stored server,
the helper with the key) or `session` (Add machine's Clean first). Then the steps (clean, confirm), Cancel, and
`CleanDone` with the kept packages (`CleanKeptPackages`), or the failure (`helperRefused`: clean through Add machine with
the setup login). Ids: `clean-intro`, `clean-sign-ins`, `clean-transcripts`, `clean-projects`, `clean-all-note`,
`clean-keep-note`, `clean-confirm`, `clean-cancel-run`, `clean-result`, `clean-kept`, `clean-close`.

## Folder review (window `folder-review`)

![review](../screenshots/remote-review-dark.png)

Opened by a launch's `folderNotMapped` and by the Machines page's "+". `ReviewIntro` (the folder and the server),
`ReviewRepository` / `ReviewPlainFolder`; git's rules and the paths git ignores now (read-only, "and more" at 200);
the own patterns (editable; the review's proposal: none for a repository, `FolderIgnores.Default` without git),
`IgnoresHelp` and `ReviewOwnHelp` (a `.env` git does not ignore is copied); for a CRLF tree `ReviewCrlfTitle`,
`ReviewCrlfText` (the number of files), **Switch this repository to LF (recommended)** with its detail, **Keep CRLF
here** with its detail, `ReviewCrlfUncommitted` while LF is refused; `ReviewFirstPassNote` for a launch. **Copy and
start** (a launch) / **Copy** (the settings) give `FolderAnswers` (patterns checked first); Cancel and the window's close
give nothing. Ids: `review-intro`, `review-git-rules`, `review-ignored-now`, `review-patterns`, `review-crlf`,
`review-crlf:Lf`, `review-crlf:Crlf`, `review-crlf-uncommitted`, `review-error`, `review-confirm`, `review-cancel`.

## Texts

Every text is in `Strings.resx` / `Strings.ru.resx` under the key named here; `Texts.Machines.cs` and
`Texts.Folders.cs` group them and word the kinds:

| Function | Kinds |
|---|---|
| `FailureText(SetupFailureReason)` | all 30 reasons: `FailSshMissing` … `FailFailed`, each with what to do |
| `ProblemText(ServerProblem, build)` | `ProblemSshMissing` … `ProblemFailed`; `otherBuild` / `otherProtocol` name the build |
| `ConnectionState(state?)` | `StateConnecting`, `StateConnected`, `StateUnreachable`, `StateNeedsUpdate`, `StateNotChecked` |
| `StepName(SetupStep, agent?)` | `RunStepProbe` … `RunStepConfirm`, `RunStepAgent` ("Install {0}") |
| `RootAccessText(RootAccess)` | `RootRoot`, `RootSudoNoPassword`, `RootSudoPassword` |
| `ExistingText(ExistingInstall, thisBuild)` | `ExistingCurrent`, `ExistingOlder`, `ExistingIncomplete`, `ExistingNewer`, `ExistingForeign`, `ExistingBroken` |
| `FolderProblemText(FolderProblem)` | `FolderProblemDownload` … `FolderProblemHistoryWaits` (a scan / transition problem names its path, a diverged one its ref) |
| `ConflictText(FolderConflictKind)` | `ConflictBothChanged`, `ConflictBothCreated`, `ConflictKindsDiffer`, `ConflictOther` |
| `RefusalText(FolderRefusal, detail)` | `RefusalFolderMissing`, `RefusalLineEndingsNeeded`, `RefusalUncommittedChanges`, `IgnoreInvalid`, `RefusalGitFailed` |
| `AddSubscriptionFor(agent)` | the window's title per agent (`Texts.Subscriptions.cs` holds the window's other texts) |
| `ConflictCount(n)` | `ConflictsOne`, `ConflictsFew`, `ConflictsMany` (Russian plurals) |
| `Formatting.Size(bytes)` | `SizeBytes`, `SizeKilobytes`, `SizeMegabytes`, `SizeGigabytes` (decimal units, a comma in Russian) |

The settings search finds the Machines page by `SearchWordsMachines` in both languages.

## The macOS client (R8)

The same screens, ids and texts in `frontend/macos` (Swift, AppKit + SwiftUI). Models and helpers in
`Sources/AgentsToolkitPresentation/` (no AppKit): `Machines/` (`MachinesPageModel(+Rename)`,
`AddMachineModel(+Server, +Access, +Check, +Install)`, `RunModel`, `RunSteps`, `CleanMachineModel`, `MachineStates`,
`ProbeFindings`), `Folders/` (`FolderSyncModel`, `FolderDetailsModel`, `FolderTimes`, `MutagenModel`,
`FolderReviewModel`, `FolderStates`), `Card/CardModel+Machines.swift`
and `RecentPlaces.swift`, `Settings/SettingsModel+Machines.swift`, `Domain/MachineRules.swift` and `FolderIgnores.swift`,
`Text/RemoteTexts(+Russian).swift` (the 268 keys of `Strings.resx` under the same names), `Texts+Machines.swift`,
`Texts+FolderScreens.swift`; their tests in `Tests/AgentsToolkitPresentationTests/` (`MachineFakes.swift` and a file per
model). Views in `Sources/AgentsToolkitApp/Machines/`, `Folders/`, `Settings/MachineSelect.swift`,
`Design/ServerMark.swift`; the windows in `Windows/MachineWindows.swift`; the shell in `Tray/AppActions+Machines.swift`,
`AppActions+Folders.swift`, `TrayController+Machines.swift`; screenshots in `Screenshots/DemoMachines.swift` and
`Screenshots+Machines.swift`. Where macOS differs, and why:

- The password is an `NSSecureTextField` owned by the Add machine window's holder, not by the SwiftUI view: SwiftUI drops
  the Server step's view when the flow moves on, and a field it owned went with its text before the probe read it. The
  model only gets a read and a clear function; the test engine reports the box's `isEmpty`, never its text.
- Remove, Unmap and Stop ask with an `NSAlert` (Remove and Delete the copy as its destructive button); the key file is an
  open panel starting in `~/.ssh` with hidden files shown.
- The bottom row is in macOS order: Back at the leading edge, Cancel / Close, then the step's action at the trailing
  edge as the default button.
- The server mark is the SF Symbol `server.rack` (on the session row and in a tile's corner; the icons view has no room
  for it, the tooltip names the machine there), the detached mark `powerplug` in the caution colour; the attaching ring
  is a small `ProgressView`.
- Rename edits in place of the name and address columns: the name column alone left its field too narrow.
- Folder sync and Mutagen are pages under Machines as on Windows (`Folders/FolderSyncPageView.swift`,
  `MutagenPageView.swift`); the tree has no chevrons to open and close, so the two rows are always shown under
  Machines. The Mutagen page is read by the settings model when the page is selected (`SettingsModel.select`).
- The folder review window is 640 × 780 so that the line-endings box shows without scrolling; Add machine is
  680 × 600, Clean 600 × 560.
- A run's result and failure are kept as what happened and worded when shown, so a language change rewords them.
- The test engine's `windows` reports each window's `number`: the engine's own `screenshot` draws a window's content
  without its background, so the walk captured windows with `screencapture -l <number>`.
- Add subscription (`Sources/AgentsToolkitPresentation/Subscriptions/`: `AddSubscriptionModel(+Machine, +Install, +Form)`,
  `WizardMachines`, `WizardItems`; `Settings/InstallPicks.swift`; views in `Sources/AgentsToolkitApp/Subscriptions/`; the
  window in `MachineWindows.showAddSubscription`): the model calls the backend through `BackendAPI` for the install
  methods, plans, seeds and another folder, as the settings do; the window owns the password holder of a new server's
  embedded Add machine, which registers its controls under `add-subscription` (no `controlWindow` of its own) and shows
  Back on its Server step. The install method rows are `InstallMethodOption` (`MethodOption` is the Method page's).

## For the macOS and Linux clients

- Port the view models and helpers with their tests; the views are each toolkit's own (an `NSWindow` / `Adw.Window` per
  window; the settings page in the existing settings).
- The password field must never be bound to model state: read it at the probe, clear it after the probe and on close
  (macOS `NSSecureTextField`, GTK `Gtk.PasswordEntry` without its peek icon).
- The key file picker: an open panel (macOS) / `Gtk.FileDialog` (Linux), starting in `~/.ssh`.
- Terminals opened for a server (sign-in, attach) come from the backend; nothing new in the clients.
- Add subscription: port `AddSubscriptionViewModel` (machine, install, embedded Add machine, form) with its tests; Add
  machine's own model and view go inside the window unchanged but for `AddMachineEmbedding` (no header of its own, Back
  on Server, the agent locked, Next after the setup). The card's inline Claude form goes; "+" and the tray menu list
  every agent. The same ids and texts (`Texts.Subscriptions.cs`'s keys).
- The Windows client copies the CLI's `mutagen-ssh\ssh.exe` and `scp.exe` beside its Debug build (the build fails
  without either); macOS and Linux have no shim to copy (the backend writes sh scripts).
- Ported to macOS and Linux with the Windows client's ids and texts: the hidden folders of "New agent in" (the card's
  folder menu with a search and a hide button: a popover of its own on macOS, the app-drawn menu's search row on Linux;
  Settings › Launch › Folders' table with its search and sorts), Add machine's **Agents may use sudo without a
  password**, the card's cancel of a launch and the first copy's bar, the run's output box (the window's free height,
  `OutputColorizer`, the copy buttons) and the telemetry check boxes at the bottom of Settings › Configurations.
  Windows' ssh crash at exit (the tab kept with "press Enter to restart") is Windows' only: the CLI's `ssh` command and
  the runner's log read are not needed elsewhere.

## The Linux client (R9)

The same screens, ids and texts in `frontend/linux` (Python, GTK 4 + libadwaita): view models and helpers in
`presentation/machines/`, `presentation/folders/`, `presentation/card/view_model_machines.py` (+ `recent_places.py`),
`presentation/settings/vm_machines.py`, the shell's `agent_actions_machines.py` and `agent_actions_folders.py`; views in
`ui/machines/`, `ui/folders/`, `ui/settings/pages_machines.py` and `machine_select.py`; the windows in
`ui/controller_machines.py`. Where Linux differs, and why:

- A server's folders are under its details on the Machines page (the table with the copy's path as its second
  column, the facts as one text, `folder-facts`): the Folder sync and Mutagen pages, the last synchronization and
  its side are not ported yet. The protocol models have them (`models/folders.py`: `FolderSource`, the marks of
  `FolderState`, `MutagenInfo`; `FoldersApi.mutagen`).
- The three windows are libadwaita windows (`PanelWindow`, named `add-machine`, `clean-machine`, `folder-review`) that
  GNOME places, as it does the settings and the history: the client cannot place a window on Wayland.
- The password is a `Gtk.PasswordEntry` without its peek icon; the test engine reports a password box's `isEmpty`, never
  its text, and journals a fill of it as `(hidden)`.
- A selectable text (the fingerprint, git's rules, a run's output) is left out of the keyboard's focus chain and drops
  its selection when it loses the focus a click gave it: GTK selects such a text whole when the focus passes through
  it, which showed the fingerprint highlighted. Each Add machine step puts the focus on what it asks for (Address,
  Trust, Check, Set up); the review on Copy and start.
- A select with nothing to offer (the Agent select of a server not connected yet) is blank, as WinUI's is: GTK's box
  would show its own "(None)" in the system's language. Sync now keeps its whole text; the copy's path beside it wraps.
- A server that becomes connected starts a scan at once (it starts the backend's read of the server; the answer that
  brings the server's agents raises `state.changed`, on which the card scans again) instead of waiting for the timer's
  next one (10 s with the card closed). A scan asked for while one runs is run once more right after it
  (`presentation/card/card_scans.py`): that `state.changed` can reach the client while the scan that started the
  server's read is still on its way. The timer's scan is dropped while one runs, as before.
- The test engine reports what the specs compare as WinUI's engine does: a card button's `kind` (`Accent`, `Standard`,
  …; Update is `Accent` while the server part needs it), the password box's `type` as `PasswordBox`; it fills a
  multi-line box (own patterns, a `Gtk.TextView`) through its buffer and reads it as the box's `text`.
- Unmap's question is an `Adw.AlertDialog` with the question's text under its title and three responses (Delete the
  copy as the destructive one, Keep the copy, Cancel), as the client's other questions.
- The card's attaching ring is a `Gtk.Spinner`; the detached mark and the server mark are the same stroke icons
  (`design/icons.py`: `SERVER`, `DETACHED`, `PENDING`).
- No `--screenshots` run on Linux: the `linux-remote-*.png` images are the test engine's captures of the windows in a
  sandbox against the harness's fake server (made-up data: build box at 203.0.113.10). They show the sandbox's own
  paths (`/tmp/at-e2e/…` for the key, the folder and the server's copy) and the test machine's name: the harness puts
  the person's home, the folders and the fake server's home under the sandbox, and on Linux the real server-mode backend
  reports the fake home's paths. Neutral paths need a screenshot mode of the client's own (a made-up backend, as
  `--screenshots` on Windows and macOS) or a harness run whose sandbox home is `/home/user` and whose played server
  names its home `/home/agents-toolkit` on Linux as on Windows.
- Add subscription (`presentation/subscriptions/`: `view_model.py` composed of `wizard_machine.py`,
  `wizard_install.py` and `wizard_form.py` over `wizard_base.py`, with `wizard_machines.py` and `models.py`;
  `presentation/settings/install_picks.py`; views in `ui/subscriptions/`; the window in
  `MachinesLink.open_add_subscription`) is a `PanelWindow` named `add-subscription`, 680 × 600, placed by GNOME as the
  other windows. A new server's Add machine is the same `AddMachineView` in the window's stack, so its controls keep
  their `add-machine-*` ids inside `add-subscription`. While the window is open the client scans every 2 s, as with the
  card open: the install, the sign-in and a new server's connection are waited for through the scan. The card it hides
  opens again at the next click on the tray icon: the 0.4 s guard against reopening is for a card that lost the focus
  to that click. The test engine reads a radio row (a `Gtk.CheckButton` holding its texts) as its first text, as WinUI
  reads a radio's content.

![machines](../screenshots/linux-remote-machines-dark.png) ![folder](../screenshots/linux-remote-folder-dark.png)
![card](../screenshots/linux-remote-card-dark.png) ![unreachable](../screenshots/linux-remote-card-unreachable-dark.png)
![access](../screenshots/linux-remote-add-access-dark.png) ![check](../screenshots/linux-remote-add-check-ru.png)
![review](../screenshots/linux-remote-review-dark.png) ![clean](../screenshots/linux-remote-clean-done-ru.png)
