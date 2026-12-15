# AGENTS.md — Agents tray

Guide for agents (and people) changing this repository. User-facing documentation, including
installation, is `README.md`; both files and the code comments are English (the app's texts are
English and Russian).

## What this is

A tray app for coding agents — Claude Code, OpenAI Codex CLI and Google Antigravity CLI — on
Windows, macOS and Linux: an agents panel (launch agents, subscriptions with 5-hour/weekly limits)
and a list of every active session of every agent (title, working/idle, context fill).

The repository is moving from one cross-platform MAUI app to a backend with a native client per OS
(`docs/native-clients/PLAN.md`). Its top level:

```
backend\      src\ (Domain, Core, Persistence, MachineHost: one machine's side, Backend + BackendHost: the backend
              process, ServerHost: a server's process, Cli), tests\ (their unit and integration tests);
              AgentsTray.Backend.slnx: these projects and common\
frontend\     the clients, one per OS: windows\ (WinUI 3 without MAUI, NativeAOT: src\ AgentsTray.WinUI, tests\
              AgentsTray.WinUI.Tests), macos\ (a Swift package), linux\ (Python on GTK 4 + libadwaita); maui\ (the
              MAUI UI library, its test engine and their tests: no head is left; the clients port its view models,
              texts and marks); AgentsTray.Frontend.slnx: the .NET projects of the clients and what they build on:
              common\ (but its tests), Domain and Core (referenced), Cli and BackendHost (copied beside a Debug app)
              with Backend and Persistence, the sandbox
common\       what the backend and the clients share: Transport (local channels), Protocol (the API, its JSON-RPC),
              Client (the C# client that starts and talks to the backend), Protocol.Tests; Directory.Build.props: the
              build properties of every .NET project and the product's <Version> (backend\, frontend\ and e2e\sandbox\
              import it from their own Directory.Build.props)
e2e\          the end-to-end harness: the Playwright project at the top, sandbox\ (the stand-ins and their tests)
docs\         the backend's protocol (protocol\: what each client implements), the architecture in two pictures
              (architecture\: local.svg = one computer, remote.svg = an agent on a server; a change to the parts or to
              what talks to what updates them), the manual test plans and the harness's docs (testing\), README
              screenshots, plans
scripts\      build, publish, package and install scripts; assets\ the app icon
plugins\      the IDE plugins the tray installs (docs/protocol/ide-helpers.md), each a project of its own with its
              tests and README: vscode\ (the VS Code extension: TypeScript bundled by esbuild, mocha unit tests,
              integration tests in a real VS Code through @vscode/test-cli, npm run package: build\agents-tray-
              launcher.vsix), jetbrains\ (the JetBrains plugin: Java on the IntelliJ Platform Gradle Plugin, JUnit unit
              tests and platform tests, gradlew buildPlugin: build\distributions\agents-tray-launcher.zip), nvim\ (the
              LazyVim plugin: Lua with no build, plugin\ lua\ loader\ doc\ VERSION, LazyVim only (Snacks
              terminal, picker, keys, lualine); tests in headless Neovim: nvim -l
              tests/run.lua); the
              publish scripts build both (scripts\build-ide-plugins.ps1 / .sh) and the backend carries the packages
```

Every .NET project is in one of the two solutions; a project both need (Core, common\) is in both. CI and the scripts build projects by path, not a solution.

The projects:

```
backend\src\AgentsTray.Domain     net10.0, no references: the domain models, with the rules that belong to the values themselves
  Ids, ValueChecks        session and subscription ids (a new subscription's id from its name); the checks a stored value
                          passes (full path, trimmed, cut)
  Agents\                 AgentKind (claude | codex | antigravity): codes, names, command names, login ids, which keep
                          folders; AgentLaunchNames (the variables and the flag the tray starts an agent with)
  Accounts\               Account (name length, the setup-token check; Key), AccountsState (a default per agent by key,
                          reserved ids; its changes: add with a token or a folder, rename, remove, default (SetDefaultTo:
                          a server's subscription too), each a new state or an AccountError, as an AccountsChange;
                          WithServer: a server's subscriptions after this computer's, stamped; Find by machine and id,
                          FindKey), DefaultAccount, SubscriptionKeys + SubscriptionKey (a subscription across machines: its
                          id here, `<machineId>/<id>` on a server; what tile looks, launch-method choices, defaults and a
                          scan's usage are keyed by), ITokenProtector (the port Core's DPAPI / AES-GCM protectors fill),
                          SeedItem + SubscriptionFolder (a folder subscription's seed, folder)
  Config\                 AppConfig + its items (GeneralSettings, HotkeyBinding + Hotkey/Hotkeys: parse, format, Windows key
                          codes, checks; AccountTileLook + TileLooks, TileColor; HistoryFolder(s), PinnedSession(s),
                          AgentVersionPref(s), AgentVersionSetting), Language, TerminalTarget, TileMode (the subscription
                          view) and the codes they are stored as; Draft\: SettingsDraft (OK / Apply: the drafted
                          changes, Against the saved config, ApplyTo it) and its choices (DefaultChoice, FolderPin,
                          ViewChoice, TerminalAppChoice, VersionChoices: installs and freezes), FolderChoices (folder
                          menu lists); Machines\ (docs/remote-agents/PLAN.md): Machine (this computer, MachineIds.Local
                          `local`, never stored; or a server: SshEndpoint (address, port, user, identity file path, each
                          checked as ssh would read it), known build, its link's Connection (never stored); CheckedName:
                          a server's name as setup and a rename store it, trimmed, 1 to 40, one line), MachineIds (IsLocal: null or `local`; a server's
                          id from its name), StoredMachines (config's servers, this computer left out), FolderMapping
                          (+ FolderMappingKey: machine, local folder, server folder, ignores, LineEndingChoice, the refs
                          of the last exchange) + FolderMappings. What belongs to a machine carries its MachineId (null =
                          this computer): ActiveSession, RecentSession, Account, AccountUsage, AgentInstall(s),
                          AgentLaunchConfigs, SessionStop, LaunchRequest
  Machines\               what setting a server up carries (docs/remote-agents/PLAN.md, R3): SetupLogin (address, port,
                          user, SetupAuth password | keyFile | sshConfig, identity file, password; never printed),
                          HostKeyOffer, PublicKeyFile, MachineProbe (the facts, RootAccess, ServerArchitecture, the
                          session, ExistingInstall + ExistingInstallKind), SetupRequest, CleanData, MachineRunOutcome,
                          MachineProgress (SetupStep, StepState), SetupFailure + SetupFailureReason (typed; the detail is
                          raw text), MachinesChange, RunIds; a server's link (R4): MachineConnection +
                          MachineConnectionState (connecting, connected, unreachable, needs update), ServerProblem
  Folders\                folder mappings as the clients see them (docs/remote-agents/PLAN.md, R6): FolderState (activity:
                          preparing, first pass, in step, syncing, paused, stopped; progress, conflicts with each side's
                          facts, typed problems, git's rules and the own patterns, line endings), FoldersChange, FolderReview
                          (+ CrlfFacts) and FolderAnswers, FolderMapOutcome (review | mapped | refused: FolderRefusal),
                          FolderResolution + FolderKeep, FolderIgnores (.git always, the default list for a folder without
                          git, what Mutagen reads); a server's copies: CopySetup, CopyRefs, RefMove, RefMovesOutcome
  Launch\                 LaunchConfig (+ arguments, variables), AgentLaunchConfigs (per agent, per subscription),
                          LaunchConfigs, the keys and items the repositories hand out, LaunchPresets, LaunchQuery +
                          LaunchSettings (what one launch reads, from the app's state or the database); LaunchRequest,
                          LaunchOutcome, LaunchCommand (what a machine's terminal would run, or why not: a server's answer
                          for a sign-in or a CLI's install), AutomationPermission + ScriptFailure (macOS: osascript failed
                          after a launch);
                          Configurations\: KnownFlags (each CLI's --help flags, documented variables, reserved ones),
                          LaunchConfigRules (checks, command line), TrayVariables (what the tray sets itself), FlagSpec,
                          EnvSpec, LaunchProblem: what the configuration editor checks while it types; Methods\:
                          launch methods (docs/launch-methods/PLAN.md): LaunchApp (a terminal or an IDE found here: code,
                          kind, name, path, icon, version, helper state), LaunchAppIds (the codes, a JetBrains product's
                          code), LaunchAppsSnapshot (the apps, the system's terminal), LaunchMethods (the default and each
                          subscription's own, LaunchMethodChoice), HelperInstallOutcome, HelperSilence
  Sessions\               what a client shows of the sessions: SessionsSnapshot (one scan: sessions or the error, limits per
                          subscription, installed and signed-in agents; with Detailed the recent sessions and folders),
                          SessionsQuery, ActiveSession, RecentSession, AccountUsage + UsageWindow + WindowState +
                          LimitWindow, SessionStatus, ServerScan (a server's part of a scan: installed, signed in, plan,
                          when read, stale); SessionStop + SessionStopOutcome (stopping one)
  Installations\          AgentInstall(s) (+ InstallMethod, UpdateOwner), VersionsSnapshot (every agent's installs and
                          freeze, FreezeState), AgentFeed + VersionList (a version list, fresh for an hour), SwitchPlan
                          (what a switch, install or uninstall runs, or SwitchBlock: why it cannot)
  Processes\              ProcessStartSpec (a process to start: arguments one by one, variables to set or remove),
                          ShellQuote (POSIX quoting)
  Versions\               SemanticVersion
common\AgentsTray.Transport  net10.0, no references: local channels between processes of one user: ILocalTransport +
                          ILocalListener, NamedPipeTransport (Windows: a pipe named after its folder, current user only),
                          UnixSocketTransport (a socket file, folder 0700, socket 0600), LocalTransports.For. The app's
                          instance channel and the backend's channel are each one
common\AgentsTray.Protocol  net10.0, references Domain: the backend as a client sees it (docs/native-clients/PLAN.md).
                          IBackend: IBackendState (the settings and subscriptions as last published, BackendInfo, Changed
                          after the save) + one asynchronous API per area: IMachinesApi (this computer, then the stored
                          servers; adding, updating and cleaning a server: host key, public keys, probe, setUp, update,
                          clean, remove, rename (R7), cancel, endSession; Progress and Changed), ISessionsApi (scan, history, recent folders, focus, stop), ISubscriptionsApi,
                          ISettingsApi, IInstallationsApi (snapshot, scans, feeds, plans, freeze), ILaunchApi (the
                          terminals, ScriptFailed; the `*Command` methods a server's backend answers); IFoldersApi (folder
                          mappings: list, map, unmap, setIgnores, resolve, exchange, Changed; the copies' methods a server's
                          backend answers); a call about what
                          belongs to a machine names it (a `machineId` parameter first, or the id the value it takes
                          carries; null = this computer); protocol 4: settings and a scan's usage name a subscription by
                          its key, IBackendState.Servers (each server's own settings: ServerSettings), BackendStateViews
                          (a machine's launch configurations and version choices);
                          BackendException + BackendErrorCode (storage, token protection, network, invalid argument,
                          failed, machine unavailable, unavailable) in place of Core's exceptions. On the wire
                          (BackendProtocol: the method names, the version, the backend's folder and socket): JSON-RPC
                          2.0, one message per line, named parameters; Rpc\: RpcConnection, RpcParams, and a server's
                          methods as classes (IRpcEndpoint: a method's name and what answers it; RpcEndpoint<TResult>
                          and RpcEndpoint as their base; RpcEndpoints: the table by name, an unknown method otherwise);
                          Json\: ProtocolJson (camelCase, enums as strings,
                          nulls and computed properties left out), DomainWire (Domain's immutable collections),
                          DomainPolymorphism (SwitchPlan, LaunchOutcome, SessionStopOutcome with a "kind"),
                          WireOmissions (AppConfig's stored servers and folder mappings never written, ignored when
                          read); Rpc\: RpcConnection (either end: requests handled on the reading thread in the order
                          they came, what a handler sends goes before its answer, waiting calls fail as unavailable when
                          the peer goes), LineReader, RpcParams, RpcErrorCodes; Models\: BackendHello / BackendWelcome
                          (protocol, build, the state), PublishedState (the subscriptions without their tokens, the servers'
                          own settings), ServerSettings, BackendInfo; BackendBuild (the build a client restarts a backend of
                          another one by). MachineProtocol: what a backend asks of a machine it reaches (a server's
                          part, through the relay), version 1: machine.hello (MachineHello / MachineWelcome: protocol,
                          build, MachineState), machine.state.changed, and one method per call of the machine contract
                          (machine.scans.*, sessions.stop, subscriptions.*, installations.*, settings.*, commands.*,
                          copies.*); no call names a machine and no value carries a machine id; the same RpcConnection
                          and JSON. RunnerProtocol and IdeProtocol: what a runner and an IDE helper say on a channel
common\AgentsTray.Client    net10.0, Protocol + Transport: RemoteBackend (IBackend over a connector: the state mirrored from
                          the welcome and state.changed, a lost connection made again through the connector, or not, for a
                          server's link, which its ServerConnection makes again; Completion),
                          IBackendConnector (how each connection is made: BackendConnector for the local channel, the
                          backend's SshRelayConnector for a server), BackendConnector (BackendChannel, then hello; a
                          backend of another protocol or build told to exit and started again), BackendChannel (the
                          channel as a stream, else the backend started and waited for; DetachStdio: the started backend
                          gets none of this process's standard streams, for relay), BackendHandshake (hello),
                          BackendClientOptions, BackendExecutable; Api\: one proxy per API (RemoteMachinesApi included).
                          The tray app and the CLI use it (a server is reached through MachineHost's proxy instead)
backend\src\AgentsTray.MachineHost  net10.0, Core + Persistence + Protocol + Transport: one machine's work as a backend
                          asks it, for this computer (in the backend's process) and for a server (in agents-tray-server).
                          The contract: IMachineHost and its parts, IMachineState (the published MachineState, Changed),
                          IMachineScans (scan, history), IMachineSessions (stop), IMachineSubscriptions,
                          IMachineInstallations, IMachineSettings (a subscription's launch configuration, a version
                          choice), IMachineCommands (what the machine's terminals would run), IMachineCopies (the copies
                          of another computer's folders); a call names no machine. Local\: this machine's side over
                          Core's services (LocalMachineHost and one LocalMachine* per part: a change on the caller's
                          thread, reads and scans off it, Core's failures as BackendException) and its registration,
                          LocalMachineServices.AddLocalMachine(LocalMachineOptions): the state, Core's services and the
                          parts, each TryAdd, so a host registers first what differs where it runs (the opened state,
                          the token protector, IHttpText, the installation service, the session source, IRunnerDesktop).
                          Rpc\: the contract on
                          the wire: Endpoints\ (a class per method of the machine protocol, MachineXxxEndpoint, each made
                          with the part it calls), MachineEndpoints.Of(machine) (the table of them over one machine) and
                          MachineServer (a machine on its channel: hello, the methods, machine.state.changed to every
                          backend that said hello, runner.attach; IdleSince: no backend and no runner; refused calls
                          logged); Remote\: RemoteMachineHost (the other end: hello over a stream, the state mirrored,
                          each part a call; tells the machine's protocol and build, the caller judges). What both
                          sides run on: Errors\BackendErrors (Core's failures as BackendException), State\OpenedState
                          (the database, else the defaults in memory), Sessions\ (ISessionSource, LiveSessionSource,
                          SessionStopper: the session's runner, else the process tree), Runners\ (RunnerRegistry,
                          AttachedRunner, RunnerActions over Core's IRunnerDesktop: a desktop's launch service, a
                          server's NoRunnerDesktop), Hosting\ (InstanceLock: one process per folder; IdleLifetime: asked
                          to exit, stopped, or no company for 3 s, 30 s when none came; RpcEndpointServices:
                          AddRpcEndpoints(assembly) registers every endpoint class it finds by reflection, and the table
                          over them)
backend\src\AgentsTray.Backend    net10.0: the Protocol's API over Core, Persistence and MachineHost, served by the
                          backend process (BackendHost); a desktop's only: a server runs agents-tray-server (ServerHost).
                          BackendFactory.Open(BackendOptions: OS, CLI path, demo, InstanceDir) builds one service
                          provider (Microsoft.Extensions.DependencyInjection, every part a singleton) and the
                          LocalBackend that owns it; Composition\: the registrations, BackendServices (this computer's
                          machine through MachineHost's AddLocalMachine, the launch service, the SSH layer, the published
                          state, the API classes), ServerLinkServices (the links, the SSH configuration, setup, the folder
                          mappings, launches on servers) and DemoServices (a screenshot run's made-up state, sessions and
                          installs instead of the server links: what an API takes of those is null there). LocalBackend:
                          the root of the provider: the APIs, LocalMachine, Remote
                          (Core's SSH layer), Start (housekeeping, the installs logged, the SSH configuration written,
                          off the caller's thread), AnswerLaunch (the CLI's `launch` question, from the saved state only);
                          a folder per feature, each with its API class (one per API of the Protocol) and, where the
                          feature is a machine's, the server's part of it (ServerMachine*): Subscriptions\, Installations\,
                          Settings\ (SettingsApi: the local user's choices about a machine are saved here, a machine's
                          own go to its part), Sessions\, Launch\, Folders\, Machines\; what belongs to a machine is asked
                          of that machine's part (MachineHosts), a change is made on the caller's thread, saved before it
                          is published; MachinesApi: this computer by its host name, then config's servers, the setup
                          methods over Core's ServerSetupService, refused as Unsupported in a screenshot run, a run not
                          bound to the connection that asked; State\MergedState (the
                          published state: this computer's, every server's subscriptions and own settings after it);
                          Machines\ (R4, docs/protocol/README.md "A server's data"): MachineLinks (one ServerConnection per
                          stored server from the first client's hello on, kept in step with the stored servers, closed at
                          the exit), ServerConnection (connecting, connected, unreachable with its problem, needs update;
                          made again at once after a loss, then 1 s – 60 s, 5 min while it needs an update, woken by an
                          update; its ServerData: what the server published, its last scans and history, the sessions
                          dropped when lost; it reads the server's state and scans from the link's host itself),
                          ServerStamps (a server's answers stamped with its machine), ServerScanPart, MachineRouter (which
                          machine an id names: this computer, a stored server on its link, or machineUnavailable for a
                          server not connected and an unknown id), MachineHosts (the named machine's part:
                          Subscriptions(machineId), Installations, Settings, Sessions; Local), ServerMachineHost (a stored
                          server on one link: each call to the link's IMachineHost with a time limit, the server's typed
                          errors, no answer or a lost link as machineUnavailable, its answers stamped and what goes there
                          unstamped; its parts, each in its feature's folder: ServerMachineSubscriptions, Installations,
                          Settings, Sessions, Commands in Launch\, Copies in Folders\); Launch\: LaunchApi, LaunchWatch,
                          ServerTerminals (a sign-in, setup-token, a CLI's install, switch or
                          uninstall on a server: its LaunchCommand through ssh -t in a local terminal, the subscription's
                          or the default launch method's), ServerLaunches (R5, R6: an agent on a server: the folder's
                          mapping (none: the launch answers folderNotMapped with its review), its first pass waited for
                          through IFolderSync, the launch's pass, the launch method running run --machine; sessions.attach
                          of a detached session); Machines\ again: IServerConnector, SshConfigSync (the tray's SSH
                          configuration written
                          at the start and when the stored servers change), ServerConnector + SshRelayConnector +
                          ServerLink (the local side of a server: `ssh … relay`, machine.hello, machine protocol and build
                          checked, MachineHost's RemoteMachineHost over the ssh process; a server part from before the
                          machine protocol answers the hello with an error: another protocol, it needs an update;
                          failures MachineUnavailable with a ServerConnectException + ServerProblem inside;
                          docs/protocol/relay.md); MachineStore (Core's IMachineStore over the settings: a setup saves a
                          server, a clean or a remove forgets it with its folder mappings), MachinesWatch
                          (machines.changed when the stored servers change; MachinesApi also when a link's state does),
                          ServerVerifier (setup's check through ServerConnector: key login, relay, hello, build);
                          Folders\ (R6, docs/protocol/methods.md Folders): FolderSync (one FolderWorker per stored
                          mapping, made and ended with the settings; a loop reading the daemon's sessions every 1 – 2 s,
                          ending sessions no mapping has, publishing folders.changed; FolderSync.Requests: the launch's
                          wait, map, unmap, setIgnores, resolve, exchange, Mutagen's facts for folders.mutagen),
                          FolderMarks (when a mapping's files and history last moved and from which side, kept in
                          <data>/folders/marks.json: Mutagen keeps no record of a pass's direction, so the worker reads it
                          with Core's SyncPasses from where files were being received), FolderWorker + FolderWork (a mapping: Mutagen
                          ready, the copy prepared, the session made, the history exchanged after a flush every 30 s, at
                          a turn's end and on demand, git's rules followed), HistoryExchange (one exchange: refs both
                          sides, objects pushed and fetched, guarded moves, the base kept without publishing), MutagenHost
                          (the download, the shim, the daemon), FolderReviews, FolderContext, TurnEnds (a server's agent
                          ending its turn, from the scans), IFolderSync (what a launch on a server asks of the mappings;
                          NoFolderSync for tests of the launch path); Sessions\: SessionsApi (marks a server's session in
                          tmux that no local runner shows as detached), ScanMerge (this computer's scan and history with
                          the servers' parts), ServerScanPart; Ide\: IdeHelperHub (the attached IDE helpers, the launches
                          waiting for one, ide.open/focus/close); Demo\: DemoData (made-up sessions, history, state),
                          DemoVersions, DemoInstallationService (screenshots); the client protocol's methods are
                          endpoint classes, one a method, in each feature's Endpoints\ (SubscriptionsRenameEndpoint:
                          the parameters read by name, one API call; askpass.password, the CLI's askpass question, in
                          Machines\Endpoints), found by reflection (RpcEndpointServices.AddRpcEndpoints in
                          Composition); Rpc\: MachineParameter (a call's machineId), BackendServer (a connection per
                          client, hello and exit, runner.attach (a runner is no client: no notifications, no company),
                          state.changed and launch.scriptFailed to every client, machines.progress and machines.changed
                          too, counts its clients; a setup, update or clean that goes on keeps it)
backend\src\AgentsTray.BackendHost  agents-tray-backend [--cli <path>] [--instance <folder>] [--demo]: the backend
                          process. MachineHost's InstanceLock (<data>/backend/backend.lock: one per data folder), the
                          channel (<data>/backend/backend.sock, a named pipe on Windows), BackendServer, BackendLifetime
                          (MachineHost's IdleLifetime: ends when a client asks, or 3 s after its last client went, 30 s
                          when none came); logs to backend-*.log. Started by the tray app (beside the CLI; on macOS from
                          the bundle's Contents/Helpers), never on a server
backend\src\AgentsTray.ServerHost  agents-tray-server [--cli <path>] [--instance <folder>]: the server part's process
                          (docs/protocol/relay.md), started on a server by the CLI's relay; references MachineHost only
                          (no Backend, no Client). ServerPart.Services: a service provider of AddLocalMachine wired for a
                          server (the token key in a file, no runner desktop, the terminals' commands with its PATH;
                          without OpenSSL token protection and downloads refuse); ServerPart.Start: housekeeping, the
                          installs logged, the agents' status lines set. Program: the data folder 0700 before the log,
                          InstanceLock, OpenSSL checked, `~/.local/bin` first on PATH, the database before the channel,
                          MachineServer on <data>/backend/backend.sock (the server's runners attach there), IdleLifetime
                          (a backend that said hello or a runner keeps it), StopSignals: SIGTERM / SIGINT stop it cleanly;
                          logs to server-*.log
backend\src\AgentsTray.Core       net10.0, the logic over the domain models + file access, fully unit-tested. A feature is a
                          service with its interface (I<Feature>Service), used by the backend (BackendFactory) and the
                          CLI (its Program builds what a command needs); what is particular to an agent is a part the
                          agent hands out (IAgent: Installation, Subscriptions, StatusLine, CreateSessions), so no service
                          branches on the agent's kind
  Platform\               HostOs + Host: the OS it runs on, the home folder, full-path rules and the PATH separator per OS;
                          Machine: the machine as Core reads it where environment variables cannot redirect it (known
                          folders, the user environment store, URLs, absolute program paths, registry, which processes
                          are the user's agents): this machine, or a test build's sandbox (SandboxFile, UrlRewrite,
                          ProcessScope; docs/testing/harness); OpenSsl (whether .NET's cryptography can work: on Linux
                          libssl loads, else the first encryption or HTTPS call aborts the process), MissingLibraryException
                          (a part refused instead: the backend answers it as Unsupported)
  Paths\                  AppPaths: the app's data folder per OS and what lives in it (database, status records, logs,
                          the instance folder, subscription folders, the versions page's files, the tray's SSH files
                          ssh/config + ssh/known_hosts, a server's token.key)
  IO\                     SharedFile (a write replaces the file in one step, a read survives a concurrent replace),
                          PrivateFolder (0700, made or narrowed) + PrivateFile (0600 from its creation, replaced in one
                          step, CreateNew; IsOwnerOnly), RealPath (a path with every link and junction resolved; Same:
                          two spellings of one folder), TailReader (the end of a file others append to), JsonRead
                          (lenient reading of other programs' JSON), JsonOptions (the app's own JSON)
  Processes\              ICommandRunner + ProcessCommandRunner (a helper command run to completion, secrets through
                          stdin; CommandResult), ProcessEnvironment
  Instance\               the tray app's single instance (SingleInstance: the lock file, serving the channel on a
                          Transport; IInstanceRequests + InstanceMessage) and InstanceClient (a second start, the test
                          engine's exit); Protocol\: InstanceProtocol (show / exit, one line), LaunchWire (the answer to
                          the CLI's launch question, which the backend gives as launch.settings)
  Logging\                AppLogging: Serilog rolling files app-yyyyMMdd.log / cli-yyyyMMdd.log (daily and at 1 MB, 7
                          kept, shared by several processes), read through Microsoft.Extensions.Logging (ILogger<T>);
                          WriteFile adds the same file to a configuration of the caller's (the sandbox emulator's)
  Services\<Feature>\     the service and its interface at the top; Abstractions\ (the part an agent implements),
                          Models\ (records, enums, exceptions), Helpers\ (static helpers) and a folder per group of the
                          rest
    Agents\               IAgentsService + AgentsService (one agent of each kind, made once); Abstractions\: IAgent
                          (kind, command name, FindExecutable, IsSignedIn and its parts), AgentBase (the executable
                          search in one order: the installers' own files, PATH, then the package managers' folders);
                          Models\: AgentMachine (OS, LocatorFolders, PATH)
      Claude\ Codex\ Antigravity\   ClaudeAgent / CodexAgent / AgyAgent with their paths (ClaudePaths, CodexPaths,
                          AntigravityPaths) and parts: *Installation (own installer, npm package, cask, WinGet id,
                          feed, the scan of its installs), *Subscriptions (the main folder, what a new subscription's
                          folder copies), *StatusLine (Claude, agy: settings file, saving an input), *Sessions (live
                          sessions + limits, recent and all finished sessions, folders, records to prune);
                          CodexCommandLine / AgyCommandLine (an agent process's arguments: interactive or background,
                          the session it resumes, agy's --gemini_dir)
    Sessions\             ISessionsService + SessionsService (one scan of every agent read: sessions, limits, installed
                          and signed-in agents; housekeeping), IHistoryService + HistoryService (Recent, the search's
                          history, recent folders); Abstractions\: IAgentSessions; Models\: AgentScan + SessionSources
                          (what a part reads with), ActiveSession, the scanners' records; Helpers\: context math,
                          SessionAssembler, RecentFolders, LaunchMarkerStore; Usage\: UsageAggregator (limits per
                          subscription)
      Claude\             session files, transcripts (+ cache), scanner, recent sessions
      Codex\              rollout reader (meta, first prompt, tail facts, rate limits), rollout files, thread names, scanner
      Antigravity\        scanner (status records + agy processes + last_conversations.json)
      Processes\          working folder / arguments / parent / environment variables of another process
                          (PEB | /proc | libproc+sysctl), process lister, CommandLineArgs, ancestry (the agent behind a
                          helper), process probes
    StatusLine\           IStatusLineService + StatusLineService (the agents with a status line: their settings file,
                          saving an input, never throwing); Abstractions\: IAgentStatusLine; Records\: what the status
                          lines write and the scans read (Claude: StatusLineParser, StatusStore; agy: AgyStatusParser,
                          AgyStatusStore); Editors\: status lines in the agents' settings.json (ClaudeSettingsEditor,
                          AgySettingsEditor; StatusLineFile: add / remove with a backup, for the CLI and the macOS app)
    Subscriptions\        ISubscriptionsService + SubscriptionsService (add with a token or a folder, rename, remove,
                          default, master, sync with the master (preview, mirror with a backup in <data>/sync-backups),
                          delete a folder, FoldersOf); Abstractions\: IAgentSubscriptions; Folders\:
                          FolderSubscriptions (the copies every agent shares; an agent names its items and what it
                          keeps in a folder: the status line), SubscriptionFolders, StatusLineSetting, FolderSeed
                          (delete); Sync\: SyncItem (FileSyncItem, TreeSyncItem with children to skip, JsonKeySyncItem:
                          Claude's mcpServers in .claude.json), SubscriptionSync (seed: what the target lacks; compare;
                          mirror); Models\: ClaudeHome, CodexHome; Protection\: DPAPI |
                          AES-GCM + Keychain / Secret Service key, or on a server (TokenProtectors.ForServer) the
                          FileKeySource (<data>/token.key, 0600; one others may read is refused); RefusingTokenProtector
                          (OpenSSL missing); Helpers\: plan labels
    Remote\               IRemoteService + RemoteService: the SSH layer of remote agents (docs/remote-agents/PLAN.md,
                          docs/protocol/relay.md); every ssh it builds reads the tray's configuration (-F), the user's
                          own SSH files are never written. Config\: SshConfigText (one Host entry per server,
                          agents-tray-<id>, then Match all + an Include of the user's ~/.ssh/config: the user's file for
                          every host, the tray's values first), SshConfigValue (quoting, %%,
                          forward slashes; null for what ssh cannot read back), SshConfigWriter (<data>/ssh/config, 0600,
                          written when its text would change); Ssh\: SshExecutable (System32\OpenSSH, /usr/bin, PATH),
                          SshCommandLine (Batch: the relay's ssh, never asking; WithPassword: the setup login through the
                          askpass helper; WithKey: a key file or the user's configuration, never asking), SshProcess (no window, stdio redirected, stderr kept and logged, closed input
                          then a kill after the timeout; RunAsync: a command to its end, stdin open until ssh exits;
                          RunStreamingAsync: a setup step, stdin written, stdout line by line, the exit code from its last
                          line: SshRun; logged stderr scrubbed) +
                          SshProcessStream (the process as one two-way stream), RemoteExit (a reporting command's exit
                          code from its last line), SshExitLog (Windows: ssh's log in a file at DEBUG1, the server's
                          "Exit status N" when ssh crashed at its exit), SshFailures (exit code and messages -> SshFailureKind); HostKeys\:
                          HostKeyScanner (the key ssh
                          negotiates, read with -F none, accept-new into a throwaway file, every login method off; not
                          ssh-keyscan), HostKeyLines (known_hosts lines, the blob checked against its type,
                          SHA256 fingerprints), KnownHostsFile (the tray's known_hosts: a confirmed key replaces the
                          host's lines); Askpass\: AskpassVault (setup passwords in memory by a random reference, until
                          the ticket is disposed or 30 min), AskpassEnvironment (SSH_ASKPASS = the CLI, force, the
                          reference, the backend's folder), AskpassPrompts (a login's password prompt only); Models\:
                          SshTarget, SshLogin, SshUserFiles, RemoteCommand (Exec: exec + POSIX-quoted words; Reporting:
                          run by sh, its exit code as the last line; Of: a server's LaunchCommand, cd + env + the program by
                          its absolute path), SshCommandLine.Terminal (ssh -t for a terminal), ServerLayout (the service
                          user, .local/lib/agents-tray/current/agents-tray-cli, .local/bin first on PATH), HostKey,
                          HostKeyScan, SshFailure,
                          SshException, AskpassTicket; Helpers\: SshAddresses
    ServerSessions\       a server's sessions in the tray's tmux (docs/protocol/relay.md, attach): Tmux\ (TrayTmux:
                          the socket and configuration under the data folder and tmux's command lines; TmuxConfiguration:
                          the embedded tmux.conf, versioned, written when it differs; UserScope: systemd-run --user
                          --scope; AttachEnvironment: no TMUX, a UTF-8 locale, a TERM the server describes;
                          StyledUnderlines: whether the runner's terminal draws curly and coloured underlines, by
                          WT_SESSION / VTE_VERSION when no TERM_PROGRAM names another one: attach --styled-underlines,
                          tmux -T usstyle for that client; tmux.conf claims usstyle for nobody, S3 part H),
                          AttachCommands (the local runner's ssh command, the server's run in the session),
                          ServerProjects (~/projects/<name> of the service user, 0700)
    FolderSync\           folder mappings' parts (docs/remote-agents/PLAN.md, R6; measurements/s4-s5-folders.md): Mutagen\
                          (MutagenRelease: 0.18.1, each system's archive and SHA-256; MutagenFiles: <data>/mutagen;
                          MutagenDownload: resumable, the sandbox's URLs; MutagenInstaller: the override folder or the
                          download, the hash, two files unpacked; MutagenDaemon: `daemon run` as the backend's child, a
                          kill-on-close job on Windows, a left-over daemon stopped first; MutagenCli: never autostarting,
                          never the user's global configuration, two-way-safe, ignores from a YAML file; MutagenJson:
                          `sync list` in machine form; SshShim: the sh scripts on macOS and Linux, the CLI's mutagen-ssh
                          on Windows; MutagenVariables; SessionNames), Git\ (GitRunner: no hooks, no prompt, C messages;
                          GitRepository: refs, open operations, guarded moves, the index after a move; GitIgnores +
                          GitIgnoreRules: git's rules as Mutagen's patterns; GitTrackedExceptions: the tracked files
                          a rule matches brought back after the rules; GitLineEndings: CRLF facts, the switch to LF;
                          GitTransport: push into the copy's refs/agents-tray/in/, fetch into refs/agents-tray/<machine>/;
                          GitExecutable), History\ (RefExchange: three states per ref; ExchangePlan, DivergedRef),
                          Copies\ (ServerCopies: a server backend's copies, git set up, refs moved, paths set aside, removed;
                          ExecutableBits: git's 100755 files given their bit), Helpers\ (SessionStates: a Mutagen session
                          as the clients' state; SetAside: a conflict's losing side moved aside), Models\
    ServerSetup\          IServerSetupService + ServerSetupService: setting a server up, updating and cleaning it
                          (docs/remote-agents/PLAN.md, R3); runs off the caller's thread, one per session, server and
                          address, each step reported (Progress), its outcome typed. Scripts\: the server-side POSIX sh
                          scripts, embedded (wrapper.sh: one root step = one ssh call, the password line and the script on
                          stdin, sudo -k -S -p '' fed the line only; lib.sh: marks, the install record, packages, jobs;
                          probe, root-check, prepare, packages, service-user, linger, install-helper, agent, upload;
                          agents-tray-remote.sh: the root helper, update and clean); Steps\: ScriptSource, StepScripts
                          (composition: preamble + lib + step; the helper with its lib and, through a setup login, its
                          arguments), StepParameter (each value checked by its name's pattern), RootWrapper (command +
                          payload), UploadCommand, StepOutput + StepMark (agents-tray-<kind>: lines), SshProcessRunner;
                          Flows\: SetupRun (a run: progress, cancel, the password scrubber; a step's ssh with lost
                          sessions tried again, typed failures), SetupTarget (setup login, service user, stored server),
                          StepLimits, ProbeFlow, SetUpFlow + SetUpPlan, UpdateFlow, CleanFlow, SharedSteps (archive,
                          upload, helper update, verify, the service user's look), SetupContext; Probe\: ProbeFacts,
                          ServerSupport (Debian 12+, Ubuntu 22.04+, x86_64/aarch64, glibc 2.34+, 2 GiB); Records\:
                          InstallRecord, ExistingInstalls (current, older, newer, incomplete, foreign, broken), InstallId
                          (<data>/install-id); Archives\: ServerArchives (server/ beside the backend, the macOS
                          bundle's Contents/Resources/server, or AGENTS_TRAY_SERVER_PACKAGES) + ServerArchive; Keys\:
                          PublicKeys (~/.ssh/*.pub), KeyMaker
                          (ssh-keygen, a free name); Sessions\: SetupSessions + SetupSession (the login and its password
                          ticket, 30 min); Failures\: StepFailures (ssh's, the wrapper's and sudo's refusals by their
                          measured texts), SecretScrubber, SetupFailedException; Abstractions\: IServerVerifier,
                          IMachineStore, ISshRunner
    Launch\               ILaunchService + LaunchService (the terminals the app opens: an agent through run, setup-token,
                          install / switch / uninstall, a folder, any command (OpenCommand: ssh -t to a server); ScriptFailed
                          for osascript); Commands\MachineCommands (what this machine's terminals would run for a sign-in,
                          setup-token, an install, switch or uninstall, as a LaunchCommand: a server answers the local
                          backend with it; Codex signs in with --device-auth); Run\:
                          RunPlanner (what `run` starts: the chosen install, a subscription's token or folder, the
                          configuration checked again; RunRequest in, refusals as RunRefusedException); Commands\: agent
                          commands (resume flags, a launch configuration's flags and variables), FolderCommand, shell
                          quoting; Terminals\: terminal commands per OS (wt / osascript+Terminal / Linux terminals; run,
                          setup-token, switch) and AppTerminals (the other terminals: conhost, WezTerm, Alacritty;
                          iTerm2 by AppleScript, Ghostty, kitty, WezTerm, Alacritty through the login shell); Apps\: the
                          launch methods found (LaunchAppScanner over TerminalApps, VsCodeBuilds, JetBrainsInstalls
                          (product-info.json), DesktopEntries (Linux icons), Executables; LaunchApps: the scan kept 3 s,
                          a screenshot run's made-up apps); Ide\: the IDE helpers (IdeHelpers: ids, version, state;
                          IdeRequest: a launch in an IDE; IIdeHelpers: the attached helpers (the backend's IdeHelperHub);
                          IdeLaunchPasses: one-time passes; IdeCommands: the IDE's launcher on a folder,
                          --install-extension; IdeHelperInstaller: the .vsix and the ZIP the install carries); Focus\: session
                          focus (macOS tty + AppleScript, Hyprland);
                          Helpers\:
                          ProcessLauncher, HelperCopy (the CLI the macOS bundle carries -> <data>/bin when missing or
                          older, by rename), AutomationConsent (--request-automation: macOS's Terminal / iTerm2
                          permission per target, read, asked once if undecided, osascript fallback); Models\: TrayCli
                          (the CLI's path), the terminals' requests
    Installations\        IInstallationService + InstallationService (what the versions page and the CLI's switch,
                          install, uninstall and versions use: scans one at a time, feeds, plans, freeze;
                          the backend's DemoInstallationService for screenshots); Abstractions\: IAgentInstallation (what an
                          agent brings: FeedSource, InstallerScripts, its scan into a ScanContext); Scan\: InstallScanner
                          (the agent's installs, then the rest of PATH) + InstallFinders + ToolFinder, CachedVersionProbe
                          (--version once per file), VersionFiles; Feeds\: VersionFeeds (npm / GitHub tags / agy
                          manifest + winget-pkgs, an hour), FeedParsers, HttpText (RefusingHttpText while OpenSSL is
                          missing); Plans\: SwitchPlans (each method's
                          command), InstallPlans (installing an agent: its own installer, npm, Homebrew, WinGet),
                          UninstallPlans (removing an install: the package manager's command, or an own installer's
                          files, only inside home), AgyBinarySwap (download, hash, backup, swap); Freeze\: UpdateFreeze
                          (+ the agents' update settings, the user environment); Helpers\: LaunchChoice
    Settings\             ISettingsService + SettingsService (each settings change saved, then published; a failed save
                          is logged and thrown); State\: AppState (settings + subscriptions in use, save-then-publish
                          through an ISettingsStore: the database's, or UnsavedSettingsStore); the draft and its choices
                          are Domain's (Config\Draft\)
backend\src\AgentsTray.Persistence  net10.0: the settings database <data>/agents-tray.db (SQLite, EF Core 10); references Core
                          (and through it Domain, whose models the repositories hand out); neither knows EF Core
  AppDatabase             open, migrate unless user_version = SchemaVersion (logged: from, to, duration), WAL, move a
                          damaged file aside
  AppStorage              open + import + read the aggregates (AppConfig, AccountsState), for the app and the CLI
  DatabaseSettingsStore   Core's ISettingsStore over units of work (AppState saves through it)
  AppDbContext, StorageGuard, StorageException (an IOException), AppDbContextDesignFactory (dotnet ef)
  Entities\<Feature>\     one entity per table (Settings, History, Versions, Launch, Accounts, Machines: machines,
                          folder_mappings with its ignores and exchanged refs as JSON columns); each converts itself:
                          To<Model>() reads it into the domain item and checks each value (ValueChecks; a value that is
                          not valid falls back or drops the item, as config.json reading did), static From(<model>)
                          writes one
  Configurations\<Feature>\  one IEntityTypeConfiguration per entity; SnakeCaseNames (columns, keys, indexes)
  Repositories\           IRepository<TItem,TKey> (FindAll, FindById, Create, Update, Delete; Create/Update write over a
                          key), IOrderedRepository (Reorder), IUnitOfWork (+ factory, one SaveChanges per Commit),
                          EntityRepository / OrderedEntityRepository (the EF base: keys, positions); <Feature>\ one
                          interface and its repository per entity (the key and the entity's To<Model>/From)
  Mapping\                AppConfigMapper / AccountsMapper (aggregate <-> repositories: reading rules; writing = ItemSync,
                          the fewest creates / updates / deletes / one reorder against what is stored),
                          LaunchSettingsMapper (what one launch reads)
  Legacy\                 config.json / accounts.json of 0.8.0 and before: the old readers and JsonImport (once, then
                          renamed *.imported)
  Migrations\             EF Core migrations (InitialCreate, AddLaunchMethods, AddStopAction, AddMachines: schema 4,
                          AddMachineKeys: schema 5, a machine column in the keys of tile_looks, launch_methods,
                          pinned_sessions and in default_accounts, which lost its foreign key; earlier rows are this
                          computer's)
backend\src\AgentsTray.Cli        agents-tray-cli: statusline [--agent claude|antigravity] | run [--agent …] [--sign-in [--device-auth]]
                          [--config <id>] [--launch <id>] [--machine <id> [--new --server-cwd <folder>]] [--server-launch <id>]
                          | switch --agent … --install <path> --to <version> | install --agent …
                          --method … | uninstall --agent … --install <path> | setup-token --claude <path> | versions |
                          install-statusline |
                          uninstall-statusline (both with [--agent claude|antigravity]) | relay | attach <launch id> [--new
                          --cwd <folder>] [agent words] | askpass <prompt> | --help
  Commands\               Command (base: name, usage lines, CommandWindow, options, flags and positionals,
                          PrivateDataFolder; reads the Arguments, reports a CommandFailure with its ExitCodes, ignores
                          Ctrl+C and waits for Enter where the window asks; RunVisibly for an install method's command),
                          one class per command; RelayCommand (on a server, through ssh: the server part's channel, starting
                          agents-tray-server when none listens, bytes both ways, nothing else on stdout;
                          docs/protocol/relay.md), AttachCommand (on a server, through ssh -t: joins or, with --new,
                          creates the launch's session in the tray's tmux, whose program is the server's run
                          --server-launch; the tmux server in a systemd-run --user --scope where it can; exit 4 for a
                          session that is gone; errors on stderr only), AskpassCommand (ssh's SSH_ASKPASS: Program comes here whenever
                          AGENTS_TRAY_ASKPASS is set and no command is named; prints the backend's password for that
                          reference, nothing else), SshCommand (Windows, and Linux with --keep: a server's terminal
                          command, ssh run with SshExitLog, the tab closed after it worked and kept until Enter after a
                          failure or with --keep), SetupTokenCommand (Windows, Linux: claude setup-token in this terminal,
                          then Enter, so the token stays on screen; the token is never read or logged, the end is 0)
  Shim\                   Windows: the CLI as Mutagen's and git's ssh and scp, started from its mutagen-ssh\ folder
                          (ssh.exe and scp.exe there are application hosts the project makes with the SDK's CreateAppHost
                          task, running ..\agents-tray-cli.dll): WindowsSshShim (the system's ssh with -F and BatchMode,
                          stdin and stdout handed on, the remote command's exit code from a marker line on stderr; scp as
                          ssh … cat with the size checked), ShimArguments, ShimEntry (no log of its own)
  Relay\                  ByteRelay (stdin -> channel, channel -> stdout, each chunk flushed, until either side closes),
                          RelayEnd
  Runner\                 run as the session's runner (docs/protocol/runner.md): RunnerSession (attaches to the backend
                          while the agent runs, tries again every 2 s, serves runner.focus / runner.stop, says runner.end
                          after the requests it still serves), IRunnerPlatform (Windows\WindowsRunnerPlatform: the run in
                          a JobObject before the agent starts, ConsoleTabFocus over UiAutomation; Unix\UnixRunnerPlatform:
                          stop through the runner's process group, ProcessTable (Linux: /proc through ProcTable, no ps
                          needed; macOS: ps); PortableRunnerPlatform when
                          neither can be set up: attach only), SessionProcesses (what a stop ends), RunnerLog (its lines
                          to cli-*.log only, never the agent's terminal); Remote\: ServerSessionRun (run --machine: the
                          local runner of a server's session wrapping ssh -t … attach, docs/protocol/runner.md "A
                          server's session"), RemoteRunnerPlatform (the system's platform over ssh; a stop after ssh
                          ended still counts)
  PlainConsole            the printing commands' stdout / stderr on the raw descriptors on macOS and Linux (no terminfo
                          keypad_xmit ahead of the text); run and switch keep System.Console
  LoggingConfiguration    every line to cli-*.log and, except for the status line, to the terminal as plain text
                          (warnings and errors on stderr)
frontend\maui\src\AgentsTray.UI   net10.0 MAUI library (Controls package, no UseMaui) shared by the Windows and macOS heads;
                          the Linux client ports its logic and generates its text tables from Resources\Strings*.resx
  AgentsTrayApp, Startup  the Application (theme resources, Styles); Startup + StartupOptions: switches --show, --exit,
                          --screenshots, --render-icons, --request-automation; single instance
  Components\<Component>\ a window or a layer shared by windows: its XAML views at the top, ViewModels\ (the view models
                          and their row and editor items), Models\ (records and enums), Helpers\ (static builders: plain
                          .NET, read from Core, unit-tested)
    Card\                 CardPage + SubscriptionsView + LimitView (the card shows Domain's SessionsSnapshot, which the
                          TrayController asks the backend for); ViewModels\: CardViewModel (+ ICardActions), tile /
                          session / page items, RowCommands; Models\: the rows (LimitRow, LimitGroup,
                          AccountRow, SessionRow, RecentRow), RecentEntry; Helpers\: CardRows (texts/values the card
                          shows), TileLayout, RecentList
    History\              HistoryPage (panel window) + SearchView (also the card's search) + RecentRowView (the card's
                          recent rows too); ViewModels\: SessionSearchViewModel, RecentItem, SearchTabItem, PagerItem;
                          Models\: SearchTab, SearchResults; Helpers\: SessionSearch (query terms, folder tabs, results),
                          Pager
    Settings\             SettingsPage (panel window) + SettingsView; ViewModels\: SettingsViewModel (+ .Configurations,
                          .Draft, .History, .Hotkeys, .Navigation, .Search, .Subscriptions, .Tiles, .Versions),
                          ISettingsActions, Rows\ (list items: subscriptions, installs, shortcuts, tiles, navigation,
                          launch configurations), Editors\ (rename, add subscription / folder, flag and variable rows);
                          Models\: SettingsPageId, SettingsNode, SettingsKeys + SettingsEntry + SettingsMatch,
                          SettingsHighlight, ShortcutGroup, the versions page's records, TerminalSetting; Helpers\:
                          SettingsTree + SettingsSearch (settings pages, index, matches), ShortcutTree, VersionsPage
    Tips\                 SessionTipView + TipLayer + HoverTip (the session rows' own tips); Models\: SessionTip,
                          TipFact; Helpers\: SessionTooltips
    Menus\                MenuLayer + MenuRows (the card's and the history window's menus); Models\: MenuFrame;
                          Helpers\: MenuPlacement (where the app's own menus open)
  Common\                 ObservableObject (the view models' base), ValueList (a list with value equality),
                          ElementCapture (a control's PNG: the --screenshots run, the test engine's screenshot)
    Controls\             LimitRings, AgentMarkView, CardButton, Glyph, RadioMark, RadioRow, ShrinkRow (a row whose
                          marked labels end in "…" instead of overflowing), ReversibleStack (a vertical stack arranged
                          bottom-up on demand: the card's sections), MatchLabel, SelectBox + SelectPopupLayer, behaviours…
    Shell\                TrayController (+ .History, .Settings, .Sizing, .Screenshots), AgentActions (the card's and
                          menu's actions over the services: dialogs, texts, nothing of the agents' own), TrayMenus,
                          PanelTitleBars
    Platform\             IPlatformShell: what each head implements, MenuEntry; CardDirection: upward from a tray at the
                          bottom, downward from one at the top
    Hosting\              AgentsTrayHosting (UseAgentsTray), AppServices: RemoteBackend connected before the UI is built
                          (the backend started from IPlatformShell.BackendPath when none runs; a screenshot run starts a
                          made-up one in a temp folder of its own) as IBackend; the dialogs. The UI reaches the backend
                          only through IBackend (UI.Tests' ArchitectureTests: no Core service, no database, no backend
                          type); TrayController.Exit tells the backend to exit
    Text\                 Plural, Formatting (durations, token counts), MiddleEllipsis (the Windows head's labels)
  Design\                 plain .NET, no MAUI types, so the heads and the tests use it as is: Palette (theme + accent ->
                          tokens), TileTints (a tile colour's tint per theme), RobotMark, AgentMarks + SvgPathData/
                          SvgPathSimplifier, RingArc (tiles), RowFit (widths of a row that must not grow past its space:
                          ShrinkRow), TrayIconRaster, PngEncoder, IconPreview; with the theme resources, Icons
  Resources\              Texts: every text the app shows, English and Russian from Strings.resx / Strings.ru.resx,
                          embedded under fixed names and picked by the app's language setting, not the culture;
                          SettingsTexts: AppState.Texts / ISettingsService.Texts in the chosen language; Styles.xaml
frontend\maui\src\AgentsTray.TestEngine  net10.0 MAUI library, only in a test build (-p:TestEngine=true): the end-to-end harness's
                          engine (docs/testing/harness), in the solution's layers. TestEngineHosting.UseTestEngine,
                          EngineStarter at the top; Commands\ the JSON-RPC methods (UiCommands, ShellCommands,
                          AppCommands; Models\ WaitCondition, WaitCheck); Services\ Engine (found, checked, acted,
                          journaled), Ui\ (VisualTree, ElementFinder: AutomationId paths, ElementProps, ModelProps, Taps:
                          a recognizer's internal SendTapped, Inputs, Selects, Hovers; Models\ UiTarget), Shell\
                          (EngineShell: the head's IPlatformShell made drivable, EngineDialogs, PendingAnswers, MenuData),
                          Recording\ InputRecorder (a person's input from the controls' events), Diagnostics\ TreeDump,
                          Models\ (EngineOptions, EngineException, RpcErrorCodes); Storage\ ActionJournal
                          (ui-actions.jsonl), EngineAnnouncement (engine.json), Models\ JournalEntry; Channel\ JSON-RPC
                          over the instance transports (ControlServer, ControlSession, CommandTable, RpcParams);
                          Helpers\ UiThread, RpcJson. Screenshots through the UI's ElementCapture
e2e\sandbox\AgentsTray.Sandbox    sandbox-emulator (net10.0 exe, never in a release): what the end-to-end harness puts into a sandbox
                          in place of the real programs, playing the one its file is named after (Emulators\
                          EmulatorRoles), in the solution's layers. Emulators\ the played programs (Agents\ Claude,
                          Codex, Agy + ScriptedAgent: the hub's steps; Tools\ wt, xdg-terminal-exec, osascript, winget,
                          security, secret-tool): arguments in, output through the logger; Services\<Feature>\ (+
                          Models\) their logic: installers, sign-ins, setup-token, updater, status lines, terminal
                          launch, WinGet's source and portable packages; Storage\ the files they keep (the agents'
                          folders, session files, rollouts, the key ring, the sandbox's home and user environment);
                          Clients\ Hub (the hub client), Net (the hub's copy of the internet), Backends (model calls
                          with limits, telemetry); Helpers\ (EmulatorVersion: every build reads its version from its
                          own end; command lines, files, piped processes); Logging\ EmulatorLogging: the program's
                          output on the terminal as the real one prints it (Information on stdout, Warning+ on stderr,
                          secrets and prompts through TerminalOutput), everything plus a Debug trace in
                          <sandbox>/logs/emulator-<role>-*.log (AppLogging's format, never a secret). Takes Domain and
                          Core's infrastructure (Logging, IO, Platform, the sandbox's user-environment file), never the
                          app's knowledge of the agents (Core\Services): it writes the agents' formats as the agents
                          do (docs/testing/harness/agents.md); Sandbox.Tests' ArchitectureTests keeps it so. Remote
                          agents (docs/testing/harness/remote.md): Tools\ ssh, ssh-keygen, tmux, mutagen; Storage\Servers
                          (a fake server: <sandbox>/s/<n>/ with its scenario server.json, state.json, calls.jsonl, the
                          service user's home h/); Services\Ssh (command line, -F configuration, known hosts, askpass,
                          logins), ServerSide (the server's shell: the commands the tray sends, played or run there),
                          ServerSetup (the setup scripts' protocol played from the scenario), ServerBackend (the relay's
                          one seam: the real server part of this build on macOS and Linux, the machine protocol's answers played with
                          the protocol's own models on Windows; references Protocol for it), Tmux (sessions in host
                          processes out of the caller's job or group), Mutagen (a two-way-safe copy on this disk, its
                          daemon and list)
frontend\windows\src\AgentsTray.WinUI  the Windows client (agents-tray.exe; net10.0-windows10.0.19041.0, WinUI 3 without
                          MAUI, Windows App SDK carried, unpackaged, published with NativeAOT; root namespace AgentsTray.WinUI,
                          see Traps). Program.Main (the single instance before WinUI starts), App (logging, the backend,
                          TrayController). Common\ (Mvvm: RelayCommand; Controls: the card's controls, x:Bind's functions
                          in Ui, Hover, Tap/Submit, BindableItems; Platform: IPlatformShell and the menu model; Shell:
                          TrayController with its partials Menus, History, Settings, Panels, Machines (the machines, the
                          runs' progress, the Add machine, Clean and folder review windows), Screenshots(.Machines),
                          AgentActions (+ .Machines, .Folders: remote agents' calls), TrayMenus, ContentDialogs,
                          OpenWindows; Demo\: made-up servers for --screenshots), Components\ (Card, History, Settings,
                          Tips, Menus, and remote agents' Machines: Settings › Machines, Add machine, a run's steps, Clean;
                          Folders: the pages under Machines (Folder sync: a server's folders, a mapping's details with
                          its last synchronization and side; Mutagen: the tool's facts) and the review before a first
                          copy — docs/remote-agents/ui.md: XAML views
                          over the view models), Design\, Resources\ (Theme.xaml, the texts; Texts.Machines/.Folders word
                          remote agents' kinds) — view models, texts and drawing math copied from the MAUI UI
                          (docs/native-clients/PLAN.md, stage W), remote agents' written here first (R7) for the macOS and
                          Linux clients to port; Platform\ (Windows: the shell, CardWindow, PanelWindow, the tray icon and
                          its Win32 menu, global shortcuts, terminal focus through UI Automation's COM API, screen geometry,
                          theme, the folder and file pickers). TestEngine\ only in a test build (-p:TestEngine=true): the
                          e2e engine on WinUI's tree (the MAUI engine's protocol, locators, window names and journal). A
                          Debug build copies the CLI, the backend and the CLI's mutagen-ssh\ssh.exe and scp.exe beside the
                          app (the build fails when either shim is missing)
frontend\macos            the macOS client: a Swift package (tools 6.0, macOS 14, Swift 6 strict concurrency; built with
                          `swift build`, not part of a .NET solution) and its bundle (Bundle\Info.plist,
                          scripts\build-app.sh: the app, the icon, the backend and the CLI in Contents\Helpers, a
                          release also the server part's archives in Contents\Resources\server, of the same build
                          string; an ad-hoc signature)
  AgentsTrayProtocol      the protocol client (docs/protocol): Models\ (the wire models; WireTypes: each by name), Api\
                          (BackendProtocol: the version and method names; BackendAPI: the typed calls), Wire\
                          (flags, TimeSpan, dates), Rpc\ (RpcConnection, an actor: JSON-RPC over one line per message),
                          Transport\ (Unix sockets), Client\ (AppPaths, BackendConnector: start or reuse the backend,
                          restart it when its build differs; RemoteBackend: state and notifications on the main actor),
                          Logging\ (ClientLog: <data>/logs/app-*.log)
  AgentsTrayPresentation  what the views show, without AppKit: Text\ (Texts: every text in both languages, by the MAUI
                          UI's resx keys), Design\ (Marks: the marks' paths), Domain\ (the rules over the protocol's
                          models; LaunchData: the agents' known flags, the presets), Card\ (CardModel, rows, tiles, tips, CardActions: what the card asks of the app),
                          Menus\ (menus as data: MenuEntry, CardMenus), History\, Settings\ (SettingsModel: the tree,
                          the draft, OK / Apply / Cancel, each page; launch and version rules), Machines\ (remote
                          agents: Settings › Machines, Add machine, a run's steps, Clean; MachinesActions: what they ask
                          of the app), Folders\ (the review before a first copy, a mapping's details), Text\RemoteTexts
                          (+Russian: remote agents' keys of Strings.resx), Texts+Machines / +FolderScreens
                          (docs/remote-agents/ui.md)
  AgentsTrayApp           the app: AppDelegate (single instance over a socket in the data folder, --show / --exit, the
                          helper and status lines from the bundle, the backend), Tray\ (TrayController: NSStatusItem, the
                          scan loop; AppActions), Card\ (CardPanel, an NSPanel with SwiftUI content), Windows\
                          (PanelWindow: the history and the settings), Settings\, History\, Controls\ (ControlRegistry:
                          `.control(id…)` on every control the e2e specs reach; menus, dialogs), Mac\ (SessionFocus,
                          AutomationRequest, HelperSetup, SingleInstance), TestEngine\ (debug builds only,
                          AGENTS_TRAY_TEST_ENGINE: the MAUI engine's protocol over the registry), Screenshots
                          (--screenshots, made-up data)
                          Remote agents: Machines\ and Folders\ (the views; PasswordBox: the password's
                          NSSecureTextField, owned by the window's holder, never by a model), Windows\MachineWindows
                          (Add machine, Clean, the folder review), Tray\AppActions+Machines / +Folders,
                          TrayController+Machines, Screenshots\ (DemoMachines: made-up servers for macos-remote-*.png)
  Tests\                  AgentsTrayProtocolTests (Fixtures\: the protocol's samples, round-tripped; JSON-RPC against a
                          socket server),
                          AgentsTrayPresentationTests (texts, plurals, the card's rows; remote agents' models over
                          MachineFakes)
frontend\linux            the Linux client (docs/native-clients/linux.md; its conventions in frontend\linux\README.md): Python
                          ≥ 3.12 on GTK 4 + libadwaita through PyGObject ≥ 3.50 (asyncio on GLib's loop), distribution
                          packages only, a client of agents-tray-backend like the others; each module a port of the C#
                          file its docstring names. pyproject.toml (pytest, pyright strict, ruff; no run-time dependencies);
                          launcher\ agents-tray (shell: python3 -E -s agents-tray.py) + agents-tray.py
  src\agents_tray\        app.py + startup.py (--show, --exit, --render-icons, --ui-test-control; --screenshots parsed, not
                          ported; the single instance, GTK's display backend and renderer settled before Gtk is imported),
                          paths.py (Core's AppPaths), logs.py (app-*.log in Serilog's text format)
    instance\             one client per user and data folder: flock on <data>/instance/app.lock (the lock a .NET
                          client takes too) + app.sock, show / exit
    protocol\             models\ (the types of docs/protocol, a module per area: enums, accounts, config, launch, installs,
                          sessions, machines; the package re-exports them) + api.py (its methods), _wire.py (their JSON), rpc.py (JSON-RPC 2.0, a
                          line per message; BackendError), connector.py (the channel, else the backend started detached
                          and waited for; hello; one of another protocol or build retired; variables the client set for
                          itself kept from it), backend.py (the API's areas, the state mirror, the notifications)
    domain\               the C# Domain's rules over the protocol's models (accounts, tile looks, history folders, launch
                          configurations and rules, hotkeys, versions…; machines.py: a server's name, address, port and
                          login checks; folders.py: the folder marks, what wants resolving, the own patterns' check)
    presentation\         what the UI library computes without drawing: view models (card, history, settings, shell
                          actions), card rows, menus and their placement, tips, texts (strings_en/ru.py: by the resx keys;
                          text_machines.py, text_folders.py word remote agents' kinds), formatting; no gi. Remote agents
                          (R9, ports of the WinUI client's R7, docs/remote-agents/ui.md): machines\ (Settings › Machines,
                          Add machine as a flow in mixins, a run's steps, Clean; MachinesActions), folders\ (the review,
                          a mapping's details, states; FoldersActions), card\view_model_machines.py + recent_places.py
                          (a server's tiles, sessions and Recent rows), card\card_scans.py (the card's scans one at
                          a time, one asked for during a scan run right after it: state.changed of a server's first
                          answer; a scan when a server connects), settings\vm_machines.py (the machine select),
                          shell\agent_actions_machines.py + _folders.py (the calls, the review before a first copy)
    design\               palette, tile tints, ring arcs, agent and robot marks, icons, the tray icon's raster, PNG
    ui\                   GTK: TrayApplication (Adw.Application, NON_UNIQUE), TrayController (+ menus, panels,
                          controller_machines.py: the machines, the runs' progress and the windows `add-machine`,
                          `clean-machine`, `folder-review`), LinuxShell (+ the key file picker), CardWindow, PanelWindow,
                          the card and settings views (settings\pages_machines.py, machine_select.py), machines\ (Add
                          machine, Clean, a run's steps, their CSS), folders\ (the review, a mapping's details), history,
                          MenuLayer and TipLayer (overlays), AdwDialogs, the theme's CSS
    tray\                 StatusNotifierItem + DBusMenu over Gio.DBus; layout.py (stable menu ids), menu_properties.py
    platform\             placement.py (top_left, direction, panel_is_light, prefers_x11), x11.py (work area,
                          USPosition + XMoveWindow, wait until managed, skip hints: ctypes on GTK's display),
                          display_backend.py (X11 on GNOME, the cairo renderer), theme.py (Adw.StyleManager),
                          focus.py (Hyprland)
    testengine\           the e2e harness's engine, a port of AgentsTray.TestEngine (protocol 1, same methods and
                          journal; gtk\ the widget tree, driver, recorder); staged only into test builds
  tests\                  pytest, mirroring src\agents_tray (fixtures\protocol.json: the C# samples); pure modules on
                          any OS, GTK tests skip without gi, the instance's on Windows
assets\appicon.svg        the app icon of every client (the macOS bundle's AppIcon.icns made by
                          frontend\macos\scripts\make-icon.sh: drawn by AppKit on the macOS icon grid, render-icon.swift,
                          not Quick Look, whose thumbnail put the 64 px drawing in a corner; on Linux the icon theme's file
                          hicolor/scalable/apps/agents-tray.svg in the install folder, which the desktop entry names);
                          assets\appicon.ico the same drawing at 16 to 256 px, the Windows client's ApplicationIcon
backend\tests\AgentsTray.Domain.Tests   the domain models on their own: agent codes, subscriptions (AccountsState's changes), shortcuts,
                          version prefs, semantic versions, the settings draft and its choices, history pins, recent
                          sessions, the versions snapshot, machines (ids, SSH endpoints, stored servers, folder
                          mappings) and the machine ids on sessions and launch configurations
backend\tests\AgentsTray.Backend.Tests   the backend's own parts: the made-up backend of screenshots (Demo), Core's failures as
                          BackendException (Errors), the machine router and machines.list, the stored servers and
                          machines.changed, the check's reasons, the setup API refused without the setup service, the SSH
                          configuration's sync,
                          what the local side accepts of a server's welcome (Machines), the server's launch API (Api),
                          the protocol end to end (Rpc: the client and the server over a real channel, the made-up backend
                          behind it; every method served; a call without a machine id is this computer's, one naming
                          an unknown machine is refused and changes nothing; the askpass question), the machine protocol
                          end to end (Machines\MachineProtocolTests: a made-up machine on a real local channel
                          through MachineServer and RemoteMachineHost), the links to servers (Machines\MachineLinksTests over FakeServers,
                          made-up backends standing for the servers: connected from the first client, states, merged
                          state and scans, routing, a hanging server holding nothing back, two machines with `main`), the
                          host's lifetime rule and switches (Lifetime), folder mappings' turn ends and their API's
                          refusals (Folders)
common\AgentsTray.Protocol.Tests   every model the protocol carries written and read back (Json)
backend\tests\AgentsTray.Core.Tests   xUnit (net10.0; Windows-only checks return early elsewhere): the agents and their parts,
                          the services (subscriptions, settings, launch and run planning, sessions and history, status
                          lines, installations' feeds and plans, server setup: the scripts' composition and parameters,
                          the wrapper, ssh's and sudo's refusals by their measured texts, the probe, records, archives,
                          keys, sessions, and the flows against a scripted server (FakeSsh): retries, cancel, scrubbing;
                          folder sync: Mutagen's release, install (a made-up archive) and resumable download (a loopback
                          server), its CLI's command lines and list, the sessions' states, git's rules as patterns, the
                          three-state exchange, real git in scratch repositories: refs, guarded moves, CRLF, a copy)
                          on scratch folders, and everything under them;
                          Services\<Feature>\ mirrors Core's features, the other folders Core's top (Platform, Paths,
                          Processes, Instance, Logging)
backend\tests\AgentsTray.Persistence.Tests   the database on temp files: schema, constraints, entities and
                          repositories, mapping and its round trips, the import, the 0.8.0 readers, a schema 3 database
                          migrated, a schema 4 one whose rows stay this computer's and take a server's beside them
                          (SchemaUpgradeTests); InMemory\ the repositories over lists (ItemSync's tests)
frontend\windows\tests\AgentsTray.WinUI.Tests  the Windows client's copy of the UI tests (the logic it copied:
                          design, the components' builders, texts, menus), remote agents' view models and helpers
                          (Components\Machines: Add machine's steps over FakeMachineActions, the run's steps, Clean, the
                          Machines page; Components\Folders: states, patterns, the review, a mapping's details;
                          Card\ServerRowsTests; Resources\RemoteTextsTests: every kind worded in both languages) and its
                          ArchitectureTests; starts no XAML
frontend\maui\tests\AgentsTray.UI.Tests  mirrors the UI's folders: Design (palette, marks, rings, row widths, SVG paths, tile tints,
                          the tray icon raster), Components\ Card (card rows, tiles, recent list), History (session
                          search), Settings (settings tree and search, shortcuts, versions page), Tips (session tips),
                          Menus (menu placement), Platform (the macOS card's place under its
                          icon), Text (plurals, formatting, middle ellipsis) and Resources (every text and help in both
                          languages, the state's texts); ArchitectureTests (the UI uses no Core service, no database type,
                          and of the backend only what opens it)
backend\tests\AgentsTray.Cli.Tests    the CLI: Arguments, the Command base (failures, exit codes, Enter), PlainConsole, uninstall's file
                          removal (links as junctions on Windows), run's question to the backend (FakeBackend: answered,
                          silent, unusable, none), the runner (RunnerSession on FakeBackend: attach, requests, a backend
                          that comes later or goes, a refused attach; SessionProcesses; /proc's table), the relay's
                          copying (Relay), and the built CLI run as a process on a scratch home (usage, argument errors,
                          status line, run's settings from a backend or the database, relay to a FakeBackend, askpass)
backend\tests\AgentsTray.Cli.IntegrationTests   switch's download of an Antigravity build (hash, archive, 404) from an nginx
                          container (Testcontainers): needs a Docker engine that runs Linux containers
backend\tests\AgentsTray.Remote.IntegrationTests   remote agents against a real sshd (trait Needs=Docker; CI: remote.yml on
                          Linux runners; RemoteSessionsTests and FolderSyncTests only on Windows, a pseudo console):
                          the server part published for linux-x64 once per run and packed as setup sends it (or the
                          archives in AGENTS_TRAY_SERVER_PACKAGES, the product's own variable); setup through the
                          backend's API (TestBackend: a desktop backend of this build on scratch folders, served on a
                          scratch channel, driven by the C# client; SetupServer: a fresh Debian 12 / 13, Ubuntu 22.04 /
                          24.04 / 26.04 image with sshd, sudo (classic, none, sudo-rs) and setup logins with a throwaway
                          password; ServerSnapshot before and after): a full setup, a second one in place, an update from
                          an older-looking build, a partial and a full clean back to the first state; every login kind
                          and refusal; root without sudo; a cut apt picked up; another package manager holding dpkg's
                          lock (BusyDpkg); a step ended by a signal; another install's server part cleaned through a
                          setup login; sudo-rs; the vendors' installers with AGENTS_TRAY_TEST_AGENTS=1. R4's
                          RemoteAgentsTests: a server set up as above, then through the local backend's API its
                          subscriptions, installs, usage and sessions merged; Claude switched, uninstalled and installed and
                          setup-token and Codex's sign-in run, each through the terminal the backend would open (recorded,
                          never shown: TestBackend.Terminals) run here by ServerTerminal (its ssh with -tt); AgentStandIns
                          (POSIX stand-ins for claude, codex and curl on the server); the server's backend killed, its part
                          missing, the container frozen, another build (OlderBuild) → machines.update; this computer's scans
                          under 2 s throughout; the machine removed. RemoteSessionsTests (R5, ubuntu:22.04 and 26.04:
                          tmux 3.2a and 3.6): through the local backend's API and the real local runner in a Windows
                          pseudo console (PseudoConsole: ConPTY, no window; SessionDriver, LocalTerminal), an agent (an
                          interactive claude stand-in) started there, typed into and read back through tmux, its ssh
                          killed (detached, the agent alive), attached again (the same screen), focused, a second
                          session of the subscription, the server's backend killed under both, one ending by itself, one
                          stopped from here (process group, tmux session and local runner gone); a launch while the
                          server is unreachable starts nothing; a setup-token terminal closed leaves nothing there.
                          FolderSyncTests (R6, debian:12-slim and ubuntu:26.04, the real Mutagen): a made-up repository
                          mapped through the API (the review, the first pass), edits each way, ignored output staying on
                          its side, a .gitignore change, the executable bit, commits and branches each way with clean
                          statuses, diverged history reported and resolved, conflicts of three shapes resolved, the server
                          frozen and back, a launch waiting for its first pass and an agent's turn's file arriving, the
                          backend restarted, CRLF kept and switched, unmap keeping and deleting the copy, the machine
                          removed or cleaned with its sessions; TestRepo, FolderDriver. RealFolderSyncTests (Needs=Server):
                          a shallow clone of a public repository on a real machine, timings, a cut connection.
                          RealServerTests
                          (trait Needs=Server, does nothing unless AGENTS_TRAY_TEST_SERVER, _LOGIN, _PASSWORD and _KEY name
                          a real Debian/Ubuntu machine with systemd and a sudo login; _LOG mirrors its log to a file):
                          the same API flow on that machine through RealServer (root looks through the setup wrapper,
                          host keys in a scratch file), JobWatch (jobs, units, linger as they happen), cuts (logind's
                          terminate-user, this process's ssh killed), and a snapshot compare that fails only on the
                          tray's traces (RealServerChecks); RealRemoteAgentsTests (R4) and RealRemoteSessionsTests (R5: each
                          real agent, not signed in, in the tray's tmux there through the local runner in a pseudo
                          console: its ssh killed, every login of the service user ended, the tmux server in a
                          `systemd-run --user --scope`, attached again with the same screen, stopped) on the same
                          variables. R2's: a
                          Debian 12 / Ubuntu 22.04 / 24.04 / 26.04 image with openssh-server, the service user with a
                          throwaway key and the part hand-installed, a password user; from this computer through the
                          system's ssh: an untrusted host key refused, the key read and trusted, hello and sessions.scan
                          through relay, the server part (data folder 0700, a refusal logged, the end without company,
                          SIGTERM), a password login through the CLI as ssh's askpass helper. Needs Docker with Linux
                          containers and OpenSSH's client
e2e\sandbox\AgentsTray.Sandbox.Tests   mirrors the Sandbox's folders: the roles, the key stores' output byte for byte,
                          session files, rollouts, status lines, rate limits, sign-ins and setup-token on a captured
                          terminal (TerminalCapture: the real loggers), the updater's switches, wt's and WinGet's command
                          lines, WinGet manifests and version lists, the user's Path, the version trailer, file
                          replacement; Logging (stdout / stderr / file, secrets, prompts); ArchitectureTests (no app
                          service, no other layer); Services\ the remote stand-ins driven by the tray's own Core code
                          (SshCommandLine, HostKeyScanner, RootWrapper, StepScripts, the readers StepOutput, ProbeFacts,
                          StepFailures, MutagenJson, SessionStates) and the protocol's RpcConnection: ssh's logins and
                          refusals, every setup script told apart, a whole setup, cut and failed steps, the played
                          backend, tmux sessions with the emulator as their host, the sync cycle and its conflicts
frontend\maui\tests\AgentsTray.TestEngine.Tests  the test engine's plain parts, in its folders: switches, params, waits, model values,
                          journal, menus, pending answers, hovers
e2e                 Playwright (TypeScript, pnpm, Node 24): the test build started in a sandbox per test and driven
                          through its engine (docs/testing/harness/README.md, Layout); specs\NN-<area>\ (the tests of
                          docs/testing/<os>/NN-<area>.md, tagged with their cases: @SES-09, @P1; specs\harness\ record
                          mode; remote-server.spec.ts the remote stand-ins through the backend's API), fixtures\ (hub,
                          sandbox, app + the page objects; remote.ts: server, backend), pages\ (card, history, settings and
                          its Installations / Configurations / Subscriptions pages), services\ (engine: protocol 1's
                          client and locators; clients: the app under test per OS (windows, macos, linux: build, CLI,
                          data folder, stand-ins, launch, what differs) + TrayClient over the engine; hub: /control + /sink + /net, net\backends the agents' model
                          APIs, net\sources the install sources, replay, emulator builds per version; sandbox: folders,
                          environment, the real npm and WinGet's stand-in, terminal and key-store stand-ins, commands;
                          agents: specs, installs by their own scripts, npm or WinGet, sessions by hand; remote: a fake
                          server's scenario, state, calls and tmux sessions, the sandbox's ssh and Mutagen stand-ins and
                          server archives, the API helpers (addMachine, mapFolder…); backend: the backend alone as a
                          JSON-RPC client of its channel), helpers\
                          (db over node:sqlite, logs, records, net records, platform paths, waits, the plans' case
                          catalog), data\, reporters\cases-coverage.ts (pnpm cases), scripts\build-app.mjs
scripts\install.ps1 | install-macos.sh | install-linux.sh   build from this clone, then deploy
scripts\publish-windows.ps1 | publish-macos.sh   dotnet publish of the app + CLI + backend into one folder (Linux: the
                          package and source installers stage the client and publish the CLI and the backend beside it;
                          macOS: the CLI and the backend inside the bundle, Contents/Helpers, signed with it); the
                          deploy scripts wait for the backend to go with the app before they replace it, and end a
                          Mutagen daemon of the tray's own (its executable under <data>/mutagen/) that a killed backend
                          left (on Windows a job ends it with the backend anyway). Each also
                          builds the server part of remote agents, x64 and arm64, with package-linux-server.sh from the
                          same checkout (decision 23 of docs/remote-agents/PLAN.md): server\ beside the backend
                          (Windows, Linux: app/server in the package, server/ in the source installer's folder), the
                          macOS bundle's Contents/Resources/server (build-app.sh, release only, AGENTS_TRAY_BUILD = the
                          bundle's build string; sealed by the bundle's signature, which a data file among the helpers
                          would not be). publish-windows.ps1 runs the script through Git for Windows' bash (bin\bash.exe
                          beside git.exe, never `bash` from PATH, which may be WSL's) and stops with a clear error
                          without it: one script writes the archive's layout, modes and owner on every OS
scripts\stage-linux-client.sh  [--test-engine] <folder>: the Linux client into an app folder: agents_tray (testengine\ only
                          with --test-engine, for e2e\scripts\build-app.mjs), the launcher, the icon under hicolor\
scripts\deploy.ps1 | deploy-macos.sh | deploy-linux.sh   install a published folder (default: app\ beside the script;
                          deploy-macos.sh: --source, only the source installer runs it); the Windows and Linux release
                          archives carry theirs as install.ps1 / install.sh; deploy-linux.sh first checks the Linux
                          client's packages with one python3 import and, when one is missing, prints the apt / dnf /
                          pacman command and stops, and compiles the client's bytecode after copying, and drops the
                          server/ copy of the older install it keeps (only the install in use sends it); server\ comes,
                          goes on update and on uninstall with the rest (deploy.ps1 removes every old file first;
                          macOS: inside the bundle); deploy.ps1 and
                          deploy-macos.sh also uninstall; deploy-macos.sh puts the app into /Applications (sudo only
                          for the bundle, when needed; an update swaps the new bundle in by rename, the old one put
                          back if that fails, and a bundle with another identifier is never touched), removes 0.7.0's
                          ~/Applications copy, signs the bundle with the
                          local identity "Agents Tray Local Signing" (made once in the login keychain; ad hoc without
                          it; --ad-hoc, --remove-signing-identity) and has macOS ask about Terminal (open … --args
                          --request-automation) before it starts the app
scripts\package-windows.ps1 | package-macos.sh | package-linux.sh   release archives: app + install script (macOS: only
                          "Agents Tray.app", its helper inside), each with the server part's two archives (above)
scripts\package-linux-server.sh  [out] [x64|arm64]: the server part of remote agents,
                          agents-tray-server-<version>-linux-<arch>.tar.gz: the backend and the CLI self-contained
                          (-p:IdePlugins=false: no IDE plugins), no client, no desktop entry, no install script; owner 0,
                          the executables 0755 and the rest 0644 whatever OS builds it (GNU tar --mode per entry; bsdtar
                          after a chmod of each kind, without macOS metadata); AGENTS_TRAY_BUILD sets the build string
                          (else the SDK's <Version>+<commit>); in a tag run the tag is any OS's <os>/<Version>; called by
                          every publish / package script and the source installers (above); setup sends it
scripts\publish-release.ps1  CI only (PowerShell 7; runs in Windows PowerShell 5.1 too): archives + .sha256 -> the
                          version's one GitHub release vX.Y.Z (the first OS's run creates it, which tags its commit; the
                          others add their archives; an archive of the same name is replaced); its text, written again
                          each time: the version's section of CHANGELOG.md + a table of the three archives
                          (`-NotesFor X.Y.Z` prints it without GitHub)
scripts\prune-artifacts.ps1  CI only: the repository keeps only the newest artifact of each platform
.github\workflows\ci.yml  tags win/X.Y.Z | linux/X.Y.Z | mac/X.Y.Z (and manual runs) only: select picks the OS, then its
                          chain build -> package on a tag, with the IDE plugins built once a run on Linux (job
                          ide-plugins: the same files for every OS, and only Linux has Gradle's cache; the package
                          jobs download them, AGENTS_TRAY_PREBUILT_PLUGINS=1 makes build-ide-plugins take them as
                          they are); the tests (and the IDE plugins' tests) only in a manual run,
                          build -> tests -> package, where a failed test stops the package: they are run on the
                          developer's machines before a tag (archive + smoke install; Linux's tests also run the client's
                          pytest, pyright and ruff, its smoke install the client's packages
                          first; Windows' smoke install checks server\ and mutagen-ssh\ssh.exe + scp.exe;
                          macOS: a check of the bundle, its signature and helper; every package job then checks
                          the server part in its package (one bash step, anchored: both archives, their tar listing:
                          three executables 0755, the rest 0644, owner 0; the folder from the smoke step as SERVER_DIR)
                          and Linux's that the package's x64 one answers machine.hello through relay) on GitHub-hosted runners;
                          publish puts the three archives into the version's release vX.Y.Z (no separate server
                          artifact: every package carries the server part); the remote integration tests: remote.yml
.github\workflows\remote.yml  the remote integration tests on GitHub-hosted ubuntu-24.04 runners, by hand (inputs classes,
                          filter) only: prepare builds the x64 server part once
                          (package-linux-server.sh, artifact remote-server-part) and caches Mutagen's pinned archive
                          (version and SHA-256 from MutagenRelease.cs); one job per class (RelayTests, SetupFlowTests,
                          SetupLoginTests, SetupRecoveryTests, RemoteAgentsTests), Needs=Docker&Needs!=Server&Needs!=Internet,
                          AGENTS_TRAY_SERVER_PACKAGES / AGENTS_TRAY_MUTAGEN_ARCHIVES; on failure the trx and leftover logs
                          as remote-tests-<class>
.github\workflows\e2e.yml the e2e suite by hand (input os): Windows on windows-2025, Linux on ubuntu-26.04 with the
                          harness image's packages (the Python client's PyGObject 3.50+, libadwaita, Xvfb, D-Bus, git),
                          macOS on xcode-27; e2e/test-results as e2e-<os> on failure
docs\screenshots\         README images, made-up data: --screenshots of the Windows client, macos-* of the macOS
                          one's; linux-* the GNOME card captured on a backend started with --demo
```

## Data flow

```
claude (any terminal) --writes--> ~/.claude/sessions/<pid>.json   (pid, sessionId, cwd, status busy|idle, name, procStart)
                      --writes--> ~/.claude/projects/<cwd-as-dashes>/<sessionId>.jsonl   (ai-title, usage, cwd)
                      --runs----> agents-tray-cli statusline  (stdin JSON: rate_limits, context_window, session_id)
                                     --> <data>/status/<sessionId>.json

codex (TUI process) --writes--> <CODEX_HOME>/sessions/YYYY/MM/DD/rollout-<time>-<threadId>.jsonl
                      (session_meta: id, cwd; turn_context: model; event_msg: task_started/task_complete,
                       token_count with last_token_usage, model_context_window and rate_limits; item_completed
                       UserMessage = prompts) and session_index.jsonl (/rename names); CODEX_HOME is ~/.codex
                       (or the user's CODEX_HOME) for the main Codex subscription, <data>/codex/<id> for the others
agy (TUI process)     --runs----> cmd /c | sh -c  agents-tray-cli statusline --agent antigravity  (stdin JSON:
                      conversation_id/title, cwd, agent_state, tool_confirmation_pending, context_window, quota)
                                     --> <data>/antigravity/<conversationId>.json  (+ pid of the agy ancestor and its
                                         --gemini_dir: <data>/agy/<id> for a subscription besides the main one)

tray "New agent" -> terminal running: agents-tray-cli run [--cwd <folder>] (--account <id> | --agent codex [--account <id>] |
                    --agent antigravity) [--resume <sid>]
   Windows: wt.exe -w new new-tab -d <folder> <cli> run …
   macOS:   osascript (Terminal.app "do script" with argv) "printf '<clear>' && cd '<folder>' && exec '<cli>' 'run' …"
            (screen and scrollback cleared first: login's "Last login" and the command the window shows twice)
   Linux:   <terminal> [-e|--|…] <cli> run --cwd <folder> …   (no shell in between)
   a server's subscription (docs/protocol/runner.md, A server's session): the folder's copy on the server
            (launch.prepareFolder, a folder mapping), then the method below runs agents-tray-cli run --machine <id>
            --launch <id> --new --server-cwd <copy> …, which wraps ssh -t … agents-tray-cli attach <launch> --new …
            there; attach runs the server's run --server-launch <launch> in the tray's tmux session of that launch
   another launch method (the subscription's own, else the default; LaunchService.StartWithMethod): a terminal of
            AppTerminals (conhost / WezTerm / Alacritty; iTerm2, Ghostty, kitty, WezTerm, Alacritty) or a Linux emulator
            by its program; an IDE: the launch (run --cwd <folder> --launch <id>) waits in the backend's IdeHelperHub,
            then the IDE's launcher on the folder; the IDE's helper (JSON-RPC on the backend's channel: ide.attach,
            ide.folders, ide.tabClosed) gets ide.open once it has the folder open and opens a terminal tab running
            it; a launch no helper opened in 3 minutes is dropped (launch.helperSilent). With the launch goes a
            one-time pass (<data>/ide/launches/<id>), which run --launch uses up first: a tab an IDE restores and runs
            again finds none, starts nothing and ends with 0. Sign-ins never open an IDE.
   sessions.focus / sessions.stop of an IDE launch: ide.focus / ide.close (Stop = close the window,
            AppConfig.StopAction) to the helper that runs it; runner.stop carries closeWindow, and a Windows runner in a
            Windows Terminal tab posts WM_CLOSE to that tab's window once the run ended.
   run: asks the running backend for the launch's settings (BackendLaunchSettings -> `launch.settings` over JSON-RPC
        -> LocalBackend.AnswerLaunch: LaunchSettings.From the state in use, as LaunchWire's JSON); no backend (the CLI
        never starts one), a backend that could not read the database (its state is not the saved one) or no answer
        within 1 s -> reads them from the database
        (LaunchSettingsMapper: the agent's version row, the subscription's row, the agent's configurations when
        --config is given)
        drops inherited agent-session variables (Windows), finds the agent (IAgent.FindExecutable); Claude: sets
        CLAUDE_CODE_OAUTH_TOKEN (non-main) and AGENTS_TRAY_ACCOUNT, writes launches/<claudePid>.json;
        Codex: `codex [resume <id>]`, with CODEX_HOME=<data>/codex/<id> for a subscription besides the main
        one (`codex login` with --sign-in); Antigravity: `agy [--conversation <id>]`, with --gemini_dir=<data>/agy/<id>
        and SSH_CONNECTION (login kept in a file there) for a subscription besides the main one; waits. While the agent
        runs, run is the session's runner (docs/protocol/runner.md): Windows puts it in a job object before the agent
        starts; it attaches to the backend's channel (runner.attach; every 2 s while there is no backend), the backend
        keeps it while that connection is open and asks it runner.focus / runner.stop (macOS, Linux: stop only, through
        its process group); a stop the backend asked for ends run with 0, so Windows Terminal closes the tab (it keeps a
        tab whose program failed); run's last request, runner.end, lets the backend close macOS Terminal's window of a run
        that ended with 0 (MacTerminalCommands.CloseWhenDone)

TrayController every 10 s (2 s while the card is open), loading on a background thread:
   IBackend.Sessions.ScanAsync -> LiveSessionSource -> SessionsService -> each agent read (installed, or Claude either way) by its sessions part:
                     Claude: SessionScanner (live session files + process probe + transcript facts + status
                     record + launch marker); Codex: CodexSessionScanner (codex processes ↔ rollouts, per Codex
                     folder: SubscriptionsService.FoldersOf); Antigravity: AgySessionScanner (per folder: live status
                     records + other agy processes); each with its limits (UsageAggregator: Claude records, Codex
                     rate_limits, Antigravity quota, per subscription); card open: HistoryService (recent sessions
                     of the agents read + recent folders)
   -> CardViewModel (rows) and the tray icon (TrayIconRaster -> IPlatformShell.UpdateTray)

"History" in the Recent header -> its own window (every system) + HistoryService.History once, on a background thread (up to 500 finished sessions per
   agent, without the active ones; Claude title + first/last prompt, Codex name or first prompt, Antigravity
   title) -> SessionSearchViewModel; typing, tabs and pages filter in memory (SessionSearch): hidden project folders
   (config history) left out, pinned ones' tabs right after "All", pages of 30 (Pager: the ends, the current page and
   its neighbours, gaps as "…")
Recent = RecentList.Compose(the newest finished sessions, config pinnedSessions, the running ids): pins first, in
   the places of the others; a pin not among the newest shows what it remembers (title, folder, agent, subscription)

startup (background) -> InstallationService.Snapshot -> app-*.log ("versions: …"); the card counts a found agent as installed
Settings › Agents › Installations -> scan every 5 s while shown + VersionFeeds (cached an hour) -> VersionsPage (Core)
   "Switch…" -> terminal: agents-tray-cli switch --agent … --install <path> --to <version> (the CLI scans again and
                only moves an install it finds; prints the method's command, runs it, reads the version back, waits)
   "Install…" (an agent without installs) -> terminal: agents-tray-cli install --agent … --method … (the CLI plans the
                method's command again with its own PATH, prints and runs it, scans for the agent, says what it found, waits)
   "Uninstall…" (the selected install, after a question) -> terminal: agents-tray-cli uninstall --agent … --install <path>
                (the CLI scans again and removes only an install it finds: the package manager's command, or the own
                installer's files, each checked to lie inside home; scans again, says whether it is gone, waits)
card without any agent executable (SessionsSnapshot.AnyAgent false: no agent finds its executable) -> no launch line, no tiles,
   "Open Installations" -> the settings on that page
   OK / Apply with a freeze -> UpdateFreeze (off the UI thread) -> agent_versions.pinned
Launch -> LaunchRequest.ConfigId = the subscription's configuration (its own, else the agent's default) -> run --config
   <id> -> the CLI gets it from the running app (else the settings database), checks it again (LaunchConfigRules) and adds its flags and
   variables (AgentCommand.For; Codex: resume <flags> <id>); the chosen install (agent_versions.install) when it exists
Settings change (card, menus, settings OK/Apply) -> AppState.UpdateConfig / UpdateAccounts -> a unit of work:
   AppConfigMapper / AccountsMapper write the differences from the stored rows, Commit (one transaction) -> then the
   state changes and Changed fires; a failed save (StorageException) leaves the state as it was
Start (app or CLI) -> AppStorage.Open: AppDatabase.Migrate (EF only when user_version < SchemaVersion; a file that is
   not a database -> agents-tray.db.corrupt-<time>, a new one) -> JsonImport when config.json / accounts.json exist
   and the database lacks their part (one IMMEDIATE transaction, then *.imported)
```

Account of a session: launch marker > status record (AGENTS_TRAY_ACCOUNT) > main (Claude); Codex: the
subscription whose folder is the process's CODEX_HOME (read from its environment; without the variable
~/.codex; an unreadable environment counts as the main subscription; a folder of no subscription: no
account, no threads); Antigravity: the subscription whose folder is the agent's --gemini_dir (in its status record,
else on its command line; none = the main subscription; a folder of no subscription = no account).
Codex process ↔ thread, within the process's Codex folder: `codex resume <id>` on the command line > the
newest process of the thread's folder that started before the thread > for a process left without one,
the newest thread of its folder written since it started (resumed from the picker). No thread yet (no
prompt): a `codex-<pid>` row. Recent and history merge every Codex folder; each row keeps its
subscription, and Resume runs there.
Title: user-set session name > ai-title > first line of last prompt > derived name > folder.
Resume folder: the first `cwd` of the transcript (read from its first 2 MB), else the newest one.
Context: status line (exact) > transcript estimate (last main-thread usage / model window).
Alive: Windows compares procStart (a FILETIME) with the process start; macOS/Linux, where procStart's
format is unknown, require the process to have started before the session (`startedAt`).

State outside the repository (never commit, never reset without asking). `<data>` is
`%LOCALAPPDATA%\AgentsTray`, `~/Library/Application Support/AgentsTray` or `~/.local/share/AgentsTray`:

| Path | Holds |
|---|---|
| `<data>/agents-tray.db` (+ `-wal`, `-shm`) | the settings and subscriptions (SQLite; `user_version` = the schema version). `general_settings` (one row: language, terminal, terminal_app (Linux), default_agent, pinned_folder, last_folder, subscription_view, launch_app, stop_action), `hotkeys`, `tile_looks`, `history_folders`, `pinned_sessions`, `agent_versions`, `launch_methods` (a subscription's own launch method; the default is `general_settings.launch_app`; these three and `default_accounts` carry a `machine_id`, `local` for this computer's rows, a server's id for the local user's choices about that server's subscriptions and sessions), `launch_agents` (an agent listed; not listed = the presets) + `launch_configs` + `launch_arguments` + `launch_variables` + `launch_choices`, `accounts` (this computer's; Claude tokens DPAPI-encrypted on Windows, `v1:` AES-GCM on macOS/Linux), `default_accounts` (no foreign key: a default may be a server's), `machines` (the servers: name, address, port, user, identity file path, known build; never a key or a password; this computer has no row) + `folder_mappings` (machine, local folder, server folder, ignores, line endings, exchanged refs; removed with their machine); `__EFMigrationsHistory`. A file that is not a database is moved to `agents-tray.db.corrupt-<time>` |
| `<data>/ssh/` | the tray's own SSH files (docs/protocol/relay.md; 0700): `config` (0600: one Host entry per stored server, `agents-tray-<id>`, then `Match all` and an Include of `~/.ssh/config` (the user's file for every host); written by the backend at its start and when the servers change, none while there never was a server; read by every ssh the tray starts with `-F`), `known_hosts` (0600: host keys confirmed for the servers, read before the user's `~/.ssh/known_hosts`); a host-key read's throwaway file lives here for a moment. The user's own `~/.ssh` files are never written |
| `<data>/token.key` | a server part's subscription token key (64 hex digits, 0600), there instead of a key ring; a desktop has none |
| `<data>/install-id` | this tray install's id (32 hex digits, written once): the owner every server's install record names; a server part of another id is another install's (clean only) |
| `~/.ssh/id_ed25519_agents_tray` (`_2`, `_3`…) + `.pub` | a key pair `machines.createKey` made (ssh-keygen, no passphrase) under a name no file had; the tray writes nothing else in `~/.ssh` |
| on a set-up server | the service user `agents-tray` (home: `.local/lib/agents-tray/<build>/` + `current`, `.local/share/AgentsTray/` (with `tmux/`: the tray's tmux socket `sessions` and `tmux.conf`, written by `attach`), `.local/bin/` the agents' CLIs, `projects/<name>-<id>/` the copies of local folders (each with its own `.git`; `~/.local/share/AgentsTray/folders/aside/` what a conflict's resolution moved aside there; `~/.mutagen/` Mutagen's agent, put there by Mutagen), `.local/lib/agents-tray/dotfiles` what the installers changed, `jobs/` its jobs), the agents' status lines (`~/.claude/settings.json`, Antigravity's settings when it is there) naming the server's CLI through `current`, written by the server's backend at its start, the root helper `/usr/local/lib/agents-tray-remote/agents-tray-remote`, its rule `/etc/sudoers.d/agents-tray-remote`, the install record `/var/lib/agents-tray-remote/install.json` (+ `packages-before`), root's jobs `/run/agents-tray-remote/jobs/` (until a clean or a reboot), linger for the service user. A full clean removes all of it and the packages the record names |
| `<data>/mutagen/` | Mutagen (docs/remote-agents/PLAN.md, decision 16), downloaded on first use and checked against its pinned SHA-256: `0.18.1/` (`mutagen(.exe)`, `mutagen-agents.tar.gz`, `installed`), `data/` (its own `MUTAGEN_DATA_DIRECTORY`: the daemon's lock and channel, the sessions; never `~/.mutagen`), `staging/` (a download in progress, resumed), `configs/` (a new session's ignore file for a moment), `ssh/` (macOS, Linux: the ssh and scp scripts adding `-F <data>/ssh/config`). The daemon runs as the backend's child while a mapping exists |
| `<data>/folders/` | `aside/<copy>/<time>/…` (a conflict's losing side here, moved aside, kept until removed by hand), `no-hooks/` (empty: every git of the exchange runs with it as its hooks folder) |
| `refs/agents-tray/` in a mapped repository | `<machine>/heads/…` the server's value of a diverged branch (to merge from), `kept/<time>/…` a value a resolution replaced; removed for that machine on unmap. The copy has `in/` (the exchange's objects, emptied after each move) and `kept/` |
| `<data>/ide/` | the IDE launches' one-time passes (docs/protocol/ide-helpers.md; the helpers talk JSON-RPC on the backend's channel): `launches/<id>` (one-time passes: `run --launch <id>` uses one up, so a terminal an IDE restores starts nothing) |
| `~/.vscode/extensions/agentstray.agents-tray-launcher-<version>/` (and Insiders', VSCodium's, Cursor's folders) | the VS Code extension, installed from Settings › Launch › Method through the build's `--install-extension` |
| `<IDE plugins folder>/agents-tray-launcher/lib/agents-tray-launcher.jar` | the JetBrains plugin, unpacked from its ZIP by Settings › Launch › Method (`%APPDATA%\JetBrains\<IDE><version>\plugins`, `~/Library/Application Support/JetBrains/<IDE><version>/plugins`, `~/.local/share/JetBrains/<IDE><version>`) |
| `<data>/config.json.imported`, `accounts.json.imported` | the settings files of 0.8.0 and before, imported once into the database and renamed; never read again (rename back to return to 0.8.0) |
| `<data>/versions/` | feeds.json (version lists, an hour; Antigravity builds seen), probes.json (`--version` answers by file size and time), staging/ (downloads), antigravity/<version>/ (replaced agy binaries, five kept) |
| `~/.claude/settings.json` `env.DISABLE_AUTOUPDATER` | written by "Freeze updates" for Claude Code (backup `settings.json.bak-agents-tray-*`, one a day) |
| every Codex folder's `config.toml` `check_for_update_on_startup`, `app-server-daemon/settings.json` `updater.autoUpdateEnabled` | written by "Freeze updates" for Codex (the daemon's only where its package is installed) |
| `AGY_CLI_DISABLE_AUTO_UPDATE` in HKCU\Environment / `~/.config/environment.d/agents-tray.conf` / a marked block in `~/.zprofile` | written by "Freeze updates" for the Antigravity CLI |
| `<data>/codex/<id>/` | the Codex folder (CODEX_HOME) of a Codex subscription besides the main one: its sign-in, sessions, history, copied config; deleted only when the subscription is removed with "delete folder" |
| Keychain / Secret Service item `AgentsTray` / `token-key` | the AES key (macOS/Linux) |
| `<data>/status/`, `launches/` | status-line records (pruned after 14 days), launch markers |
| `<data>/instance/` | `app.lock` (single instance); `app.sock` (macOS/Linux: the instance channel; folder 0700, socket 0600). On Windows the channel is the named pipe `\\.\pipe\AgentsTray-<16 hex>` (from the SHA-256 of the instance folder's path), open to the current user only |
| `<data>/backend/` | `backend.lock` (one backend per data folder); `backend.sock` (macOS/Linux: the backend's channel; folder 0700, socket 0600). On Windows the channel is the named pipe `\\.\pipe\AgentsTray-<16 hex>` of this folder |
| `<data>/logs/app-yyyyMMdd.log`, `backend-yyyyMMdd.log`, `cli-yyyyMMdd.log` | logs: a new file each day and at 1 MB (`app-20261202_001.log`), the last 7 of each kind kept; the CLI's file holds what its terminal showed; never tokens |
| `<data>/bin/agents-tray-cli` | the CLI on macOS: copied by the app at its start from the bundle's `Contents/Helpers` when missing or of another size or time (`MacHelperSetup`, `HelperCopy`), so terminals and settings keep one path across updates and moves |
| `server/` of the install: `%LOCALAPPDATA%\Programs\AgentsTray\server\`, `~/.local/lib/agents-tray/<install>/server/` (the install in use only), `Agents Tray.app/Contents/Resources/server/` | the server part's two archives, `agents-tray-server-<version>-linux-x64.tar.gz` and `…-arm64.tar.gz` (decision 23), which setup and update send to a server (`ServerArchives`; `AGENTS_TRAY_SERVER_PACKAGES` names another folder); put there by the installers with the rest of the install, never written by the app |
| `<data>/antigravity/` | Antigravity status-line records, one per conversation (pruned after 14 days) |
| `<data>/agy/<id>/` | the folder (--gemini_dir) of an Antigravity subscription besides the main one: its login (`antigravity-cli/antigravity-oauth-token`), conversations, settings with the status line; deleted only when the subscription is removed with "delete folder" |
| `~/.claude/settings.json` | `statusLine` = this CLI (installer; on macOS the app, each time it copies its helper; backup `settings.json.bak-agents-tray-*`) |
| `~/.gemini/antigravity-cli/settings.json` | `statusLine` = this CLI `statusline --agent antigravity`, `stack_with_default` (installer or, on macOS, the app as above, when agy is installed; backup as above) |
| login keychain: identity `Agents Tray Local Signing` (self-signed certificate; non-exportable key named "Imported Private Key" by `security import`, whose access list lets codesign use it) + its user trust setting for code signing | written once by deploy-macos.sh (macOS, installs from source), reused by every such install, kept on uninstall; `deploy-macos.sh --remove-signing-identity` or `security delete-identity -t -c "Agents Tray Local Signing"` removes it |
| macOS TCC: Automation of Terminal / iTerm2 by `app.agentstray.tray` | macOS's own (System Settings → Privacy & Security → Automation), stored with the designated requirement of the signature it was granted to; `tccutil reset AppleEvents app.agentstray.tray` forgets it |

## Platform shells

Each client has a shell of its own for what differs per desktop: the Windows client's `IPlatformShell`
(frontend\windows) for what lies outside its windows (tray, theme, shortcuts, focus, picker), its windows placing
themselves (`CardWindow`, `PanelWindow`); the Swift client's AgentsTrayApp (frontend\macos), the same behaviour without
the MAUI layer; the Linux client's `LinuxShell` (Python, `frontend/linux/src/agents_tray/ui/shell.py`) for its own
TrayController (`ui/controller.py`), with the same members in Python's spelling (`history_in_window`,
`tray_menu_opens_card`, `show_card`, `pick_folder`…). The MAUI UI library's `IPlatformShell` (AgentsTray.UI/Platform) is
what the retired heads implemented.

| | Windows (`WindowsShell`) | macOS (Swift client) | Linux (`LinuxShell`, Python) |
|---|---|---|---|
| Tray | `Shell_NotifyIcon` v4 on a hidden top-level Win32 window (also gets theme broadcasts) | NSStatusItem (`TrayController`), a template image drawn from the sessions (`TrayIcon`) | StatusNotifierItem + DBusMenu over Gio.DBus (`tray/`), introspectable; registers again whenever the watcher's name appears; takes the panel's xdg-activation token for the card; no session bus: no icon, logged |
| Menu | Win32 `TrackPopupMenuEx`, uxtheme #135/#136 for dark mode | NSMenu built from the menu model (`MenuPresenter`), popped up under the status item | DBusMenu; the panel draws it, AboutToShow asks the controller for a fresh one (waits up to 1 s); GNOME's AppIndicator extension opens it on a click and sends Activate (the card) on a double click, so on Linux it starts with "Open card" (`tray_menu_opens_card`; the extension sends an activation token before the item's click, which gives the card the focus); a host without dbusmenu that asks for a context menu gets the card |
| Card | `CardWindow`, a WinUI window: its own OverlappedPresenter without a title bar, not in switchers, always on top, DWM round corners, `FlyoutAcrylic` (acrylic that stays active without the focus); hidden, never closed | an NSPanel (`CardPanel`): borderless, non-activating, pop-up-menu level, MoveToActiveSpace + Stationary + FullScreenAuxiliary, not in the window cycle; the menus' material with round corners; hides on Esc, a second click or when it stops being key (`resignKey`); SwiftUI content (`CardView`) | an undecorated, non-resizable `Adw.Window` (`ui/card_window.py`), 380 wide and as tall as its content's natural height within the work area (GTK measures it); on X11 placed under the clicked icon and kept out of the dock and switchers (skip-taskbar / skip-pager hints), else the compositor places it; hidden when it loses the focus (not while a dialog, picker or the add form is up) and on Esc (an open menu backs out first, then the add form closes) |
| History, settings | `PanelWindow`s (WinUI windows without minimize or maximize), centred in the work area of the tray's monitor, Mica when transparency is on, dark caption per theme, the robot mark as their icon, Esc closes | `PanelWindow`s: titled NSWindows with SwiftUI content, 720×600 / 860×620, centred, the system's title; Esc and Cmd+W close; opening one hides the card | `Adw.Window`s (`ui/panel_window.py`): `Adw.ToolbarView` + `Adw.HeaderBar` (libadwaita's frame), 720×600 / 800×560, also their minimum; GNOME centres new windows; Esc through a key controller backs out of a menu, popup or editor, then closes; the close button closes as Esc does (`ui/controller_panels.py`) |
| Shortcuts | RegisterHotKey on the tray's hidden window (WM_HOTKEY, `GlobalHotkeys`); recorded with a low-level keyboard hook (`HotkeyRecorder`) | none (Carbon hot keys untested; the settings tree leaves the page out) | none (Wayland): bind `agents-tray --show` in the compositor |
| Card menus ("+", the arrow's folders, the view button, a tile's, a history tab's) | WinUI's MenuFlyout (`CardMenus`), built from the same menu model | native: SwiftUI `Menu` / NSMenu from the same menu model (`CardMenus`, `MenuEntriesView`) | the app's own (`ui/menu_layer.py`, an overlay over the page; see Decisions) |
| Card dialogs | WinUI's `ContentDialog`s (`ContentDialogs`) over the card or the active settings window | the system's alerts and open panel | `Adw.AlertDialog` inside the card or the active settings window (`ui/dialogs.py`); the folder picker is `Gtk.FileDialog` (the portal's where there is one) |
| No maximize | card and panel windows subclassed (`NoMaximize`): non-client double clicks and SC_MAXIMIZE swallowed | the card is a borderless panel; panel windows have no zoom, a minimum size | — |
| Place | work-area corner next to the tray (`Shell_NotifyIconGetRect`) | AppKit points throughout: centred under the status item's button on its screen, kept inside the visible frame, its height fitted to the content again after every scan (`CardPanel.fit`) | X11 (GNOME runs the client on XWayland, `placement.prefers_x11`): `placement.top_left` under the icon from Activate's (x, y), in the monitor's work area; WM_NORMAL_HINTS with USPosition and an XMoveWindow through GTK's display before the map, and once more when the window manager has it (`platform/x11.py`, ctypes). Wayland: the compositor |
| Direction (`CardDirectionFor`, asked before every show) | downward when the taskbar is at the top (`MonitorArea.Edge`, the edge `CardOrigin` places by); a taskbar on the left or right keeps its tray at the bottom: upward | always downward (the menu bar) | X11: from the clicked icon's half of the work area (`CardWindow.direction` → `placement.direction`, the side `top_left` places on); without a click or on Wayland downward |
| Theme | registry: AppsUseLightTheme, EnableTransparency, DWM AccentColor, SystemUsesLightTheme | the system's appearance and accent through SwiftUI, live | `Adw.StyleManager`: dark or light, the accent where libadwaita reports one (1.6+), no transparency, followed live; the panel by desktop (`placement.panel_is_light`: GNOME's top bar is always dark) |
| Focus | `sessions.focus`: the session's runner selects its own tab and names the window, the client activates it; a session without a runner (started outside the tray): AttachConsole → host window, UIA selects the WT tab; either way a title several tabs share is replaced by a unique one for a moment to tell the tab | `sessions.focus` first (a macOS runner brings nothing forward: not handled), then `ps -o tty=` → AppleScript over Terminal/iTerm2 tabs (`SessionFocus`) | `sessions.focus` first (not handled on Linux), then ancestors of the pid ∩ `hyprctl clients` → `focuswindow pid:` (`platform/focus.py`, off the main loop) |
| Permissions | none | TCC Automation for Terminal (new agents) and iTerm2 (focus): asked at the first use, or by the source installer right after installing (`--request-automation`, `AutomationRequest` in Mac\); kept across updates only by the local signing identity of a source install (the archive's ad-hoc app may be asked again after an update) | none |

## Design code

Windows 11 look on WinUI tokens: Segoe UI Variable Text (caption 12, body 14, subtitle 20; strong
text in Segoe UI Semibold), 4 px grid, radius 4 for controls and 2 for bars, 4 px meters, 28 px icon
buttons, WinUI text/control/stroke colours for light and dark. The accent comes from the desktop,
shaded like the Windows 11 palette and softened toward the surface by `AccentSoftness` 0.25.
Colours come from `UI/Design/Palette.cs` and are published by `UI/Design/ThemeResources.cs` as
`<Token>Color` / `<Token>Brush` resources; XAML uses `DynamicResource` only. Sizes and text styles:
`UI/Design/Styles.xaml`. Never hard-code colours or sizes in views; add a token. The Linux client ports the same
tokens (`design/palette.py`, the CSS in `ui/theme.py`) and the app-drawn controls (`ui/controls.py`).

Controls are drawn by the app (CardButton, Meter, Glyph): native buttons and progress bars look too
different on WinUI, Catalyst and GTK. Icons are 12×12 stroke paths (`UI/Design/Icons.cs`).

The card is cut into sections by dividers across its whole width: the launch line, subscriptions, active sessions,
recent sessions and a footer with the gear. Under a tray at the top (`CardDirection.Downward`: macOS's menu bar, GNOME's
top bar, a taskbar at the top) the card opens downward, mirrored: the footer with the gear first, next to the tray, the
launch line last and the title strip at the very bottom (`TitleStripAtBottom`; the content's padding flips to 10 above,
6 below; the strip keeps 6 under it and puts its mark at its right end, after the session summary). On Windows the title strip stays on top (`IPlatformShell.CaptionFixedOnTop`: the top 32 px are the window
caption, which takes no clicks, see Traps), and only the sections reverse. Rows of `CardPage`'s grids are switched by
triggers on `OpensDownward` / `TitleStripAtBottom`; the sections are `ReversibleStack`s, each with its divider, which
ends up on the far side; a section's inside keeps its order, and the card keeps its height. Each section header carries its section's actions on the right
(subscriptions: the view menu and "+"; active sessions: their number; recent: "History"). Spacings follow a golden
scale, 4 · 6 · 10 · 16 · 26 (twice the Fibonacci numbers, each about φ times the one before): rows sit 6 in from the
card's edge with their content 10 further in, and headers, the launch line, the tiles and the details take the same
10, so every text starts and every button ends on one line 16 from each edge (content width 348). Splits within it
follow φ too: a limit's label and percentage take 133 (348 / φ²), 82 : 51 between them; model pools sit in two
columns of 166, label and percentage taking 103 (166 / φ). The tokens are in `Styles.xaml` ("the card's grid").

Subscriptions are 76 px square tiles (`SubscriptionsView`): the agent's 22 px mark (`AgentMarkView`) inside
two 3 px rings in a 48 px square (`LimitRings`; outer 5-hour, inner weekly or else monthly; track in TrackFill, fill
in accent / caution / critical, round caps, clockwise from the top; under a 40 px box the rings get 2 px and the gap
1 px, so the mark keeps room). The view is chosen in the view menu of the section header or on the settings' tiles
page (tiles, icons, list or by number; config `subscriptionView`); by number `TileLayout` (Core, tested) picks up to 4
tiles, 5 to 16 square 37 px icons in two rows (8 fit a row, the longer first; 30 px rings, no name, the default's dot
in the corner), more a search box over a list. When the number grows past a limit of the current view (tiles past 4,
tiles or icons past 16) the card switches to the next view once and saves it; a view chosen afterwards stays until a
limit is crossed again. Tiles and icons are spread across the 348 width (gaps 14 and 7). Tiles past 4 turn pages of
4: dots (the current one in the accent) between two arrows under them; the page stays where it was turned and moves
to the selected tile's page only when the selection or the view changes. Icons past 16 scroll sideways under
`ScrollStrip`, the app's own 8 px scroll bar in a 14 px row that takes the pointer (a drag anywhere moves the thumb, a
click beside it pages; WinUI hides its own bar until the pointer comes near). The pages and the scroll bar share that
row, kept in every view, so the block keeps its size: the tile area is 76 + 14 high, and the list takes the height
of the tiles and the details together, the details staying in the layout unseen (mark, name, plan, both rings'
percentages; the search wants every word in the name, agent or plan). Names that do not fit end in "…": rows of a
name with its marks or plan are `ShrinkRow`s (the marked labels give way, the last first), and the details header keeps
the configuration button to `ConfigButtonMaxWidth`, so in Russian too the name keeps at least 83 of the 348.

A tile can be hidden and given a background (config `tiles`, by subscription id: `TileLooks`, Domain, tested): from its
menu (right click: hide, background, tile settings) or the settings' tiles page (a table of every subscription with a
check box and a background swatch; the selected row's colours under it). A hidden tile leaves the card only: the
settings, the sessions and the tray menu keep its subscription; the view menu offers "Show hidden tiles (n)". The
colour fills a disc up to the tile's (or icon's) outer ring, under the inner ring and the agent's mark
(`LimitRings.Tint`); a list line puts the same disc behind its mark, and the settings' swatches are circles. The
colours are Windows' accent hues at a partial alpha (`TileColors`: 72 on light, 96 on dark), published as
`TileTint<Colour>Brush` and set from code as resources (`TileTint.Color` / `.Fill`), never on an element with hover or
selection triggers (a value set from code would outrank them). Turning a page slides the new tiles in by 26 from the
side it was turned to while they fade in (180 ms, `SubscriptionsView`). Claude's mark keeps its own colour (`AgentMarks`,
published as a resource like the palette), Codex and Antigravity use the text colour, so they turn white on dark and
black on light. A 6 px accent dot marks the default tile; the selected tile (the one "New agent" starts) and the
selected history tab get a 16×3 accent bar, which stays in the layout transparent so nothing shifts. The selected
tile's details list each window as label, percentage and reset time (`LimitView`, no bar: the rings are the bars);
model pools (Antigravity) stand side by side, each with its name and the time to the reset alone, so its details are
about as tall as one pool's. Every tile's details sit in one grid cell, only the selected one opaque and taking input,
so the area is as tall as the longest and switching tiles never resizes the card.

The settings window follows an IDE's (JetBrains): on the left a search box and the pages (12 px icon,
title, a 3×16 accent bar and strong text on the selected one, hover fill), a divider, on the right the
page under its title (subtitle size). Choices are `RadioRow`s (hover row, a radio mark drawn like
WinUI's — `RadioMark`: accent ring and dot when checked — text and an optional middle-truncated
detail); a search marks hits with the accent area behind the words (`MatchLabel`, start-aligned so the
mark hugs the text). A shortcut is a standard button showing its keys (accent while recording) with ×
beside it, kept in the layout when hidden so the boxes line up. In the card (narrow) the pages become
tabs above the page (`SettingsView.InWindow`).

The tree's Agents section has three pages: Subscriptions (below), Installations (the agent select listing every agent,
one without installs marked "(not installed)"; the installs table with the tray's radio and a PATH mark, under it what
removing the selected install runs or removes (or why it cannot) with "Uninstall…"; the version
select with "Switch…" and the line saying what it runs or why it cannot, or, for an agent without installs, the install
method select (its own installer first, "(recommended)") with "Install…" and the line saying what it runs or why it
cannot; the freeze; built in Core by `VersionsPage`) and Configurations (the configurations table with the default's radio, the
subscriptions with their own choice, the selected configuration's name, flags and variables as rows whose editors
live across refreshes, so typing never rebuilds a row, the command line it adds, its problems, and the variables the
tray sets itself, read-only, tagged "session only"). A select can show a placeholder ("Add flag…") and a list wider
than itself; a long list scrolls and opens where there is more room.

The agents page is an IDE's table setting: a select picks the agent type, then a bordered table with a
toolbar ("+ − ✎"), column headers (default, name, plan) and rows (the default's `RadioMark`, a selection
fill under the hover fill; a double click renames). A rename turns the row into a text box with Save and
Cancel (the caret goes in, `FocusOnShowBehavior`); a new subscription's form is a control-filled box with a
hairline (`TreeForm`) under the table — Claude's (name, token) or Codex's (name, then a check box per item
to copy from the main Codex folder: `RadioRow` with `IsCheckBox`, drawn by `CheckMark` like WinUI's). A form
that opens is scrolled into sight as a whole once laid out (`ScrollReveal`), only when it opens: the
view models raise their flags on every refresh.

CardButton takes every colour from resources, "no fill" included: `HitFillBrush` (black at 1/255)
is invisible yet makes the whole box take the pointer, and a resource never outranks the hover fill
the way a value set from code does (that kept icon and text buttons from showing any hover).

The card is 380 wide, sized to its content up to the screen height. Its top is a 32 px title strip
drawn like a Windows 11 title bar (16 px mark, title in caption size, the session summary right;
nothing clickable: the window caption on Windows, see Traps); every panel starts below it. A card that opens downward
has it at the bottom instead, except on Windows. Under it the launch line (above the strip at the bottom when the card
opens downward): what "New agent" starts and the default folder (a pin when pinned), then the buttons.
The mark is a robot head with big
antennas: `UI/Design/RobotMark` holds its geometry, both as XAML path data (header) and as the
inside test the tray icon rasterizer uses. In the tray icon the session-count badge takes the place
of the right antenna's ball (a badge in the bottom-right corner hid an eye at 16 px), separated by a
transparent ring; digits are drawn as rounded strokes (no font). Preview every state with
`agents-tray --render-icons <folder>`.

## Decisions

| Decision | Why |
|---|---|
| A native client per OS, no MAUI head left; the MAUI UI library stays as the clients' reference | Each MAUI head fought its framework: the Windows one was the heaviest process, the Linux one on the GTK4 backend from dotnet/maui-labs (experimental) needed a workaround for nearly every control (gestures, sizes, layout, labels, quitting), and Mac Catalyst brought its scenes, iPad scaling and interpreter-only dynamic code. Each gave way to a native client (rows below, `docs/native-clients/PLAN.md`). The UI library (`frontend/maui/src/AgentsTray.UI`) keeps the view models the clients port and the texts and marks the clients carry copies of. |
| Linux: a native client in Python on GTK 4 + libadwaita through PyGObject (`frontend/linux`), a client of the same backend over the same JSON-RPC | GTK is the desktop's own toolkit, garbage-collected Python keeps the code close to the C# it ports, `Gio.DBus` in the same library serves the tray, and PyGObject 3.50+ runs asyncio on GLib's main loop. Qt (PySide6), Tk, wxPython (GTK 3), Toga, Kivy, web views and the like were ruled out: no tray, no placed borderless panel, a drawing engine of their own, or a heavy runtime. Each module is a port of a named C# file with its numbers and test cases, so behaviour stays the MAUI client's. Cost: a second implementation of the UI logic to keep in step; the protocol models and the texts are generated, the rest is ported by hand. |
| Linux client: distribution packages only at run time (Python ≥ 3.12, PyGObject ≥ 3.50, GTK 4, libadwaita, pycairo); no pip, no venv | Nothing to download or build at install, updates come with the system, no PyPI supply chain at run time. `deploy-linux.sh` checks them with one `python3` import and prints the apt / dnf / pacman command; the launcher runs `python3 -E -s`, so the user's `PYTHON*` variables and user site-packages stay out. Cost: a distribution with PyGObject 3.50 (Ubuntu 26.04 and later; 24.04's 3.48 is too old). The backend and the CLI stay self-contained .NET in the archive. |
| The protocol is described in `docs/protocol` and each client implements it by hand; nothing is generated (the texts, marks and launch rules the Swift and Python clients carry are kept in step by hand too) | The contracts are settled (protocol 1), and the two generators (C# tools walking `ProtocolJson`'s metadata, one per client) cost more than the code they wrote: they needed the .NET SDK beside Python and Swift, bound each client's sources to C#'s reflection (the Linux one broke when the protocol's JSON moved to compile-time metadata), and a reader still had to learn the wire from generated code. The document names every method, type, field and JSON rule; a protocol change updates the C# side, the document and each client in one change (`docs/protocol/README.md`). Nothing compares a client with C# automatically any more: the samples' JSON (C#'s tests pin it, the clients' fixtures are copies of it) and the e2e suite, which drives each client against the real backend, show a mismatch. |
| Protocol 3: what belongs to a machine (sessions, subscriptions, installs, launch configurations, usage) carries a `machineId`, absent for this computer (whose id is `local`); a call about it names the machine, and one the backend cannot act on is refused with `machineUnavailable` before anything runs | Remote agents (`docs/remote-agents/PLAN.md`, decision 7): the clients talk to the local backend only, which answers for every machine. Leaving this computer's id out keeps every local value as it was on the wire. Refusing instead of falling back means a call meant for a server is never done here. The settings draft stays this computer's (its launch configurations are refused for another machine). |
| Protocol 4: the local backend merges every stored server's subscriptions, own settings, usage, installs and sessions into its answers (stamped with the machine) and routes a call naming a server to that server's backend (`MachineRouter`); a setting or a map names a subscription by its key, the id here and `<machineId>/<id>` on a server | A subscription's id is unique within its machine only (every server has a `main`), so tile looks, launch-method choices, defaults and usage keyed by id collided; the key keeps this computer's values as they were (stored rows and the wire), and the meaning changed for an older client, hence the version. What lives in a server's database (subscriptions, launch-configuration and version choices, installs, freezes) is changed there; the local user's choices about a server (its tiles' looks, launch methods, the default, pins) are saved here and go when the server is forgotten. An answer about this computer never waits for a server: each scan starts the next read of every server and takes the server's part as it stands (`readAt`, `stale`); while a server is unreachable its subscriptions and last usage stay, its sessions do not (nothing can act on them). |
| On a server a sign-in, `claude setup-token` and a CLI's install, switch or uninstall run in a terminal here through `ssh -t`, the command being the server's own (`machine.commands.*`: absolute paths, its PATH with `~/.local/bin` first, the Antigravity freeze, Codex's `--device-auth`) | The server has no desktop and its CLIs need a person at a terminal (links to open, codes to paste, sudo or installer questions); the server knows its own paths and choices, so the local side only wraps them. An SSH login's PATH lacks `~/.local/bin` and may hold a machine's own copy of a CLI first (an npm Codex in `/usr/local/bin`); a freeze in `~/.config/environment.d` reaches no SSH login, so the commands carry what they need. The server's backend also writes the agents' status lines to its own CLI (no installer runs there), so a server's limits come as on a desktop. |
| A server's part is reached by the system's `ssh` running `agents-tray-cli relay` there, with the tray's own SSH configuration (`<data>/ssh/config`, `-F`): a Host entry per server, then `Match all` and an `Include` of the user's `~/.ssh/config` (inside a `Host` block it would belong to that block only); the machine's proxy (`RemoteMachineHost`) talks to it over the ssh process (`ServerConnector`) | No port is opened anywhere, and the relay, the terminals and Mutagen share one description of a server (docs/remote-agents/PLAN.md, decisions 6 and 8). ssh takes the first value per keyword, so the tray's entries win for its hosts and the user's file adds a jump host or an agent; the user's files are never written. The relay's ssh never asks (`BatchMode`); the server's backend must be of this protocol and build, else the server part needs an update. Every ssh child gets a kill timeout, and a command whose result matters reports its exit code in its output (`RemoteCommand.Reporting`): the Windows client now and then crashes at exit and loses it (see Traps). |
| Remote agents' screens (R7, Windows first; docs/remote-agents/ui.md): Settings › Machines as a top-level page (a table of machines, the selected server's details and folders), a server's subscriptions and CLIs on the existing Subscriptions and Installations pages through a Machine select, Add machine / Clean / a folder's review as windows of their own, the password only in the view's box | The settings are a fixed tree of pages with tables; one implementation of each table serves every machine. Flows with forms, long lists and minutes of output need a window, not a dialog over the card. The password is read at the probe's call and cleared after it and on close (decision 10), so no view model holds it. A server's version choices are drafted like this computer's and written by OK / Apply with calls naming the server (they live in its database). The only protocol change: `machines.rename`. |
| A server runs a process of its own, `agents-tray-server` (started by relay), not the backend in a server mode: it answers the machine protocol (`MachineProtocol`: one method per call of the machine contract, no machine ids) over the same machine code the backend runs in its own process for its own computer (`AgentsTray.MachineHost`); the token key in a 0600 file, alive while a backend or a runner is attached, a clean stop on SIGTERM, the database opened before the channel, the data folder 0700, refused calls logged; OpenSSL checked at the start | The backend had two modes in one program: half of the clients' protocol was refused on a server, a third of the classes took null for what the other mode lacked, and the server-only calls sat in the protocol the clients read. The machine contract names exactly what a backend asks of a machine, so the server part needs no desktop code and no client protocol, and the backend has one mode. The logic is not written twice: both sides run MachineHost's local side over Core (decision 5's reason holds). A runner keeps the server part because sessions on a server outlive every connection |
| Setup passwords reach ssh through the CLI as `SSH_ASKPASS` (`SSH_ASKPASS_REQUIRE=force`), which asks the local backend by a random reference (`askpass.password`); the backend keeps the password in memory for the setup run only | The Windows client starts only an executable as its helper (S1), and ssh hands the helper nothing but the prompt; the reference in the environment keeps the password off command lines, disks and logs. The CLI answers only a login's password prompt, never a passphrase or a host key question. |
| A server's host key is read through ssh itself (`-F none`, `accept-new` into a throwaway known-hosts file, every login method off), not ssh-keyscan; a confirmed key goes into the tray's `known_hosts` | The key shown is the one ssh negotiates and checks later; the Windows ssh-keyscan (9.5) offers a key exchange it does not support and got no key from current servers. |
| The servers and folder mappings are stored with the settings (`AppConfig.Machines`, `FolderMappings`; tables `machines`, `folder_mappings`, schema 4) but kept off the wire (`WireOmissions`) | They save through the same unit of work and migrations as every other setting. `machines.list` gives the clients the machines with this computer first, which is never stored; the folder mappings, with the refs each exchange records, are the backend's business, so `state.changed` does not carry them. |
| A server is added, updated and cleaned through the backend's API (`machines.hostKey`, `trustHostKey`, `publicKeys`, `createKey`, `probe`, `setUp`, `update`, `clean`, `remove`, `cancel`, `endSession`; `machines.progress`, `machines.changed`): the probe opens a setup session that holds the password in the backend's memory, a run reports its steps and ends with a typed outcome | The three clients stay free of ssh (docs/remote-agents/PLAN.md, decision 7) and word every reason in their own texts (the API carries `SetupFailureReason` and raw, scrubbed output, never prose). The password travels once, to the probe, and is forgotten when setUp ends, a clean through the session fails, the run is cancelled, the session is ended or after 30 minutes. A run is not bound to the connection that asked; `machines.cancel` ends it. |
| One root step is one ssh call: the command is a fixed wrapper with the script's size and SHA-256, stdin is the password line and then the script; the wrapper runs it directly (root), with `sudo -n`, or feeds the line to `sudo -k -S -p ''` only, the script's stdin `/dev/null` | Measured on Debian 12/13 and Ubuntu 22.04–26.04 with classic sudo and sudo-rs (docs/remote-agents/measurements/s1b-s6.md, design f): the password is in no command line, file or environment, a passwordless rule never runs it as a command, a wrong password eats no script lines, and the wrapper's exit codes and marks tell sudo's refusal from the script's own failure. |
| Long steps (packages, each agent's installer, the helper's update and clean) run as detached jobs on the server, named by a token per run; the same step run again follows its job; a step whose session was lost is tried again up to 3 times, never one ssh itself refused | A Windows ssh session sometimes ends early (S1b), and apt must not stop halfway. Every step is idempotent, so a repeated setup repairs or updates a server part in place. |
| The server's install record names this tray install (`<data>/install-id`) and every package the install added, dependencies included (installed list after apt minus a snapshot taken once per job); a clean purges exactly those with `dpkg --purge` passes and keeps one something else came to need; a partial clean keeps the account with the data left unticked and the record as `cleaned` | Nothing the installer did not add is removed, and a version apt raised as a dependency is never downgraded. Another install's record (another id) is offered for a clean only. Without the `cleaned` record the account a partial clean leaves would read as someone else's, refusing every later setup. |
| The server part's archive comes from this computer: `server/` beside the backend (the macOS bundle: `Contents/Resources/server`) or `AGENTS_TRAY_SERVER_PACKAGES`, sent over ssh's stdin with its SHA-256 and installed under the tray's own build | Decision 23: no download, no address of the project in the product; 40 MB through Windows ssh.exe's stdin arrived whole 10 of 10 times. Every package carries both archives, built from the same checkout as the tray (its build string, which setup compares through hello); about +77 MB a package. In the bundle under Resources: sealed by the bundle's signature, which a data file among the helpers would not be. |
| Linux client: GTK's cairo renderer unless `GSK_RENDERER` is set; the client's value is not passed to the backend | A tray card needs no GPU, and the GL / Vulkan renderers' driver memory nearly doubled the client's: measured with the card open (PSS) 172 MB with the GPU renderer, 91 MB with cairo (the MAUI GTK head: 287 MB); the backend, about 100–120 MB, either way. The backend starts the agents' terminals, which would inherit the variable (`connector.keep_from_backend`). |
| Linux client: a subscription's tile and list line show their tooltip in the card's tip layer, not GTK's | GTK 4 places the tooltip of a widget taller than 48 px at the pointer (`gtk_tooltip_position`; the tip area does not move it), so over a 76 px tile it lay on the tile's own name, which libadwaita's see-through tooltip let show through. The tip layer puts a plain text card (`TextTipView`) under the tile, above it without room, after the same 0.5 s; the text stays the widget's `tooltip-text` with GTK's tooltip off, as the test engine reads it. Small buttons keep GTK's tooltip: GTK places theirs under them. |
| Linux client: the card's dialogs are `Adw.AlertDialog`s inside the card window | The card keeps the focus while it asks, so it does not hide, and no second toplevel needs a place from the compositor; the settings window gets its dialogs the same way while it is active. |
| Linux client: the GApplication is NON_UNIQUE; one client per user and data folder through its own lock (`instance/`: flock on `app.lock`, `app.sock`) | GTK's uniqueness hands a second start to whatever process owns the application id on the session bus (the MAUI head's start ran the backend's startup again there). The app's lock is per data folder (each e2e sandbox has its own), needs no bus, and a .NET client's `FileShare.None` lock and the flock see each other. |
| The macOS client in Swift (AppKit and SwiftUI), not MAUI on Mac Catalyst | Native panel, menus and windows without Catalyst's scenes, its 77 % iPad scaling and its interpreter-only dynamic code; 17–18 MB footprint against the Catalyst head's 99–101 MB, the backend the same (`docs/native-clients/macos.md`). The price is a second language: what the client needs of the C# side (the protocol, the texts, the marks, the launch rules) is written again in Swift and kept in step by hand (`docs/protocol` for the protocol). |
| The Swift test engine speaks the MAUI engine's protocol | The e2e specs, page objects and journal drive every client unchanged. Controls carry ids through `.control(id…)`, which registers them (texts, state, model, actions) only in a debug build with AGENTS_TRAY_TEST_ENGINE; menus and dialogs reach the engine as data. The card stays listed while hidden, its controls judged by their own views, as in the MAUI engine. |
| UI library without UseMaui (Controls package only) | It builds without the MAUI workload, so its tests run on any runner (the Linux CI job has no workload). Made so for the Linux MAUI head, now gone. |
| The Windows client has a `Program.Main` of its own (`DISABLE_XAML_GENERATED_MAIN`); the single instance is settled before WinUI starts | A second start (`agents-tray --show`, `--exit`) hands over its message and leaves before any XAML is loaded; the first one then starts WinUI with the dispatcher's synchronization context. The MAUI Windows head kept the generated Main and settled the instance in `App.OnLaunched`, so every second start brought up WinUI first. |
| Platform code behind each client's shell; pure parts in Core, the UI library or plain modules | The command builders and parsers (Core) and the placement math stay unit-testable on any OS. The Linux client keeps the split: `LinuxShell` and `platform/x11.py` over plain modules without gi (`platform/placement.py`, `tray/layout.py`), tested by pytest anywhere. |
| Tray icon rasterized in Core (4×4 supersampling, stroke digits) | Same pixels on Windows and Linux: HICON on Windows, ARGB32 IconPixmap for StatusNotifierItem (the Linux client's port, `design/tray_icon_raster.py`). No graphics stack per platform. The Swift client draws its template image itself (`TrayIcon`). |
| Single instance via lock file + Unix domain socket | One mechanism on all three OSes (named events do not exist on Unix); `--show` and `--exit` travel over it. The Linux client speaks the same words over the same files (`instance/`); the Swift client keeps a socket in the data folder too (`SingleInstance`). |
| A Claude subscription besides the main one: a folder of its own (`<data>/claude/<id>` as `CLAUDE_CONFIG_DIR`, signed in with `claude auth login`), or a `claude setup-token` token in `CLAUDE_CODE_OAUTH_TOKEN` on the main folder; a folder is a non-main Claude subscription without a token (docs/subscription-folders/PLAN.md) | A token is inference-only: Remote Control, Claude in Chrome and cloud sessions refuse it. Claude Code keeps a login per configuration folder (on macOS a Keychain entry keyed to the folder); its `.claude.json` there tells the sign-in and plan (`oauthAccount`) without a process. No new column: every stored Claude subscription so far has a token. Sessions are never copied between folders: a transcript names the account that owns it, and Claude Code asks or refuses when another continues it; the tray reads every folder and resumes in the session's own. |
| One master subscription per agent and machine (`accounts.is_master`, schema 8); a new folder copies the ticked items from it (skills and rules ticked at first); Settings › Subscriptions syncs a subscription with it either way by hand: a mirror of the chosen items after a preview, what is replaced or removed backed up first | The user's choice (2026-12-15): no continuous sync; one reference per agent, changed only on purpose. Skills synced from claude.ai (a `.bucket-*` file), Claude's `skills/.trash` and Codex's `skills/.system` are never copied or removed; the tray's status line and the update freeze are put back after a copy. A Claude token cannot be the master: it has no folder. |
| macOS/Linux tokens: AES-GCM, key in Keychain (`security`) / Secret Service (`secret-tool`) | The key reaches the store over stdin (`security -i`, `secret-tool store`), never a command line; the security tool creates the item, so app and CLI read it without a prompt. |
| Limits from the status line, not `/api/oauth/usage` | Documented input, no token handling, no extra requests. Cost: data only while a session runs on that account. |
| Codex: processes + rollouts, no hooks | Nothing to configure and no hook trust to approve (Codex silently skips untrusted user hooks until `/hooks` approves them). Cost: no "needs approval" state (Codex does not persist approval requests), status lags a rollout write. |
| Codex limits from rollouts, not `codex app-server` / `wham/usage` | The same documented-input rule as Claude: nothing runs in the background, no tokens read. |
| Antigravity: its status-line command | The only official feed of state, title, context and quota; its session files are internal SQLite/protobuf. Its FAQ forbids wrapping `agy` in third-party apps, so the app never runs `agy` in the background (no `agy -p /usage`). |
| Codex subscriptions as a Codex folder (`CODEX_HOME`) each: the main one is Codex's own, the others `<data>/codex/<id>` | Codex has no per-process token like `CLAUDE_CODE_OAUTH_TOKEN`: its login lives in its folder's `auth.json` (or a keyring entry keyed by that folder), and `codex login --with-access-token` writes that file, so a folder per subscription is the only way to run several at once. Cost: sessions, history and config are per subscription — the card merges sessions and history, and the config is copied once when the subscription is added. |
| A new subscription folder starts with plain copies the user ticks (Codex: config.toml, AGENTS.md, skills without `.system`, prompts, rules; Antigravity: settings.json, mcp_config.json, plus the status line always) | Codex rewrites config.toml by replacing the file (a project's trust, `/model`), which turns a link into a copy without a word; Windows symlinks need Developer Mode; Codex's SQLite state cannot be shared at all. A folder kept from a removed subscription keeps its own items. |
| A Codex session's subscription comes from CODEX_HOME in the process's environment | Folder and start time alone give a thread to the wrong process when two subscriptions work in one folder, and sessions started by hand count too. The environment is read like the folder and command line (PEB, /proc, KERN_PROCARGS2); only the asked variable is kept, and its value is never logged. |
| Removing a Codex or Antigravity subscription asks: keep its folder or delete it | The folder holds the subscription's sign-in and session history; keeping it lets the same name pick them up again. Deleting touches only `<data>/codex/<id>` or `<data>/agy/<id>` (a link loses the link only). |
| Antigravity subscriptions as a folder each (`--gemini_dir`, `<data>/agy/<id>`) with `SSH_CONNECTION` set | agy keeps its login in one credential-store entry per OS user (`gemini:antigravity`, not tied to its folder) and has no setting for another; it keeps the login in a file in its folder when it detects an SSH session (`SSH_CONNECTION`/`SSH_CLIENT`/`SSH_TTY`), and `--gemini_dir` (parsed, not in its help) moves that folder. Tested on Windows: the second login landed in the file, the main entry was not written. Cost: undocumented (an update may break it); agy and the commands it runs see an SSH session; a folder opened by hand without the variable may migrate its login into the shared entry. Patching agy or hooking its credential calls was weighed and left out (an unsigned binary that its updater replaces; DLL injection that antivirus software flags). The add form states the risk to the Google account. |
| No Gemini CLI | Enterprise-only since 2026-06-18; personal accounts moved to the Antigravity CLI. |
| An agent counts as installed when its executable is found, Claude included; only installed agents get tiles | The same search as "New agent" (`IAgent.FindExecutable`, kept a minute), so a tile always starts something. A data folder left by an uninstalled agent, or Claude counting always, showed tiles that started nothing. Agents not installed stay out of the card's tiles, "+", the tray menu and the settings' subscription tables; their subscriptions stay in the files and return with a new install. "New agent" without a tile starts the default agent while it is installed, else the first installed one (`AgentKinds.LaunchDefault`), which also gets the default tile's mark. |
| Linux terminals run the CLI directly (`run --cwd`) | No shell quoting at all; each terminal only differs in how it takes a command (`-e`, `--`, `start --`). |
| macOS/Linux do not drop CLAUDE_CODE_* variables | Agents start in a new terminal with a fresh login shell; settings from the shell profile look the same as inherited ones. |
| Card dialogs are alerts and an in-card panel, not extra windows | One window per platform: the Windows client's are WinUI ContentDialogs over the card, the Linux client's libadwaita's alerts inside the card; the card stays open while a dialog or picker is up. The Swift client asks with the system's alerts and open panel instead. |
| Subscriptions as tiles with limit rings around the agent's mark | Limits at a glance for every login; the mark tells the agent apart. The separate agent page this replaced was dropped. |
| Subscription views: square tiles in a row, square icons in two rows, a searchable list; any view for any number (the view menu, the settings' tiles page), switched once when a limit is reached; tiles past four turn pages, icons past sixteen scroll; the block keeps its size | With several subscriptions per agent the row outgrew the card. Tiles while four fit, icons for up to sixteen, then a list with a search, where finding one beats scrolling; some prefer a view whatever the number, so it is a choice, and reaching a limit changes it once instead of on every refresh. Pages keep the big tiles whole and say how many there are; a thin scroll bar was hard to grab. |
| Hidden tiles and tile backgrounds, per subscription (config `tiles`) | Not every subscription needs watching, and colours tell same-named ones apart ("Main" of three agents). Hiding is only the card's: the settings list every subscription, so a hidden one comes back there or from the view menu. The colour fills the disc inside the outer ring, not the whole tile: it marks the tile without competing with the rings, and the hue at a partial alpha sits on acrylic in either theme. |
| The card in sections, actions in their headers, spacing on a golden scale | One right edge for every button and number, one left edge for every text, and dividers between sections replace the loose "+" column, the margin differences and the footer that ran into the list. |
| The card's order follows the tray's side of the screen: from a tray at the bottom the launch line on top and the gear at the bottom, from a tray at the top the reverse (`CardDirection`) | The gear, the card's own settings, sits next to the tray icon the card came from, and "New agent" at the far end, whichever edge the tray is on; the card is mirrored whole, the title strip included, except on Windows, where the top 32 px are the window caption (no clicks), so the strip stays there and the gear comes right under it. The direction is the shell's (each knows where its tray is) and is asked before every show, since a taskbar or panel can move; the screenshots use it too, so a macOS run shows the reversed card. Only the arrangement changes (`ReversibleStack`, grid rows), so no view is rebuilt. |
| The arrow next to "New agent" opens a menu, not an in-card panel | Picking a folder must not resize the card; the same entries as the tray's (`TrayMenus.Folders`). |
| The Windows client is WinUI 3 without MAUI, published with NativeAOT; its view models, texts and drawing math are copied from the MAUI UI, not shared | The MAUI head was the heaviest process (about 340 MB private, 190 MB private working set): WinUI's XAML, the GPU stack, MAUI's layer, the JIT and the runtime. Without MAUI and the JIT, a fresh client measured 72 MB private working set at rest against 128 MB (82 against 136 with the card open) on the same machine; WinUI's XAML and the GPU driver are most of the rest. The copy kept the MAUI client untouched while it still served macOS and Linux, and lets the Windows client drop MAUI's types. NativeAOT asks: x:Bind only, the protocol's JSON on source generation (`ProtocolJsonContext`, `RpcArgs`), UI Automation through COM, partial classes for what reaches WinRT (see Traps). |
| The card's menus are drawn by the app on Linux (`MenuLayer` in the MAUI UI, `ui/menu_layer.py` in the Python port); the Windows client uses WinUI's MenuFlyout, which fits the card, the Swift client AppKit's menus; the tray icon's menu stays native everywhere | The native menus fitted none of the MAUI heads: Catalyst's action sheet ran across the screen as one row of buttons, GTK's grew past the screen and ignored Esc, both flattened the submenus, and each looked like its toolkit, not the card. The layer opens at the pointer (tracked over the page), placed inside the page by `MenuPlacement` (Core, tested: to the pointer's left or above it without room, a long list scrolls); a submenu replaces the list under a row that goes back; Esc goes back, then closes; a click beside it closes it; the chosen entry runs after it closed. It lives in the card, so a click on another app hides the card with it (nothing holds the card open). Closed, the layer is hidden, never input-transparent. The Swift client's menus are native: AppKit's have submenus, Esc and the system's look, built from the same menu model. |
| Default folder = pinned (`defaultFolder`), else the last new agent's folder (`lastFolder`), else home | Starting where one last worked needs no setting; a pin keeps one project fixed. The pin keeps the documented `defaultFolder` key, so a hand-set value stays pinned. Resumes and sign-ins do not move the last folder (their folder was not chosen); a last folder that is gone is forgotten on load, a pinned one is kept (starting there says it is gone). The lists come from `FolderChoices` (Core, tested). |
| "New agent" starts the selected tile; the settings set the default | Picking what to start is one click on its tile; the default (config `defaultAgent` + default subscription) still drives the tray menu, "Resume" of Claude sessions and the tile selected at start, and is chosen rarely, so it moved from a "Use" button on the tiles to the settings. The request comes from `AccountRow.NewAgentRequest`. |
| Settings in a panel window (every system); opened from the tray menu and a gear in the card's footer | The settings need more room than the card (`IPlatformShell.SettingsInWindow`; the history has its own switch, `HistoryInWindow`: a window on every system now); the gear sits outside the card's scrolling, beside "…", since the title strip cannot take clicks. Windows draws the panel windows' title bar (MAUI's TitleBar with the mark: no packaged icon); macOS keeps its own (`PanelTitleBars.For`); the Linux client's are libadwaita's header bars (`ui/panel_window.py`). |
| On GNOME the app runs on X11 (XWayland), so that the card opens under the tray icon | Wayland gives a window no position and GNOME has no layer-shell, so Mutter centred the card. On X11 a window may say where it goes: before every map the card's WM_NORMAL_HINTS get USPosition and its position (`platform/x11.py`, libX11 and GTK's X11 functions through ctypes, since GTK 4 wraps neither), through GTK's own display connection so that they arrive before GTK's map request. GTK rewrites them without a position in an idle right after the map, usually before Mutter reads them, so after `present()` the main loop waits until Mutter has taken the window on (WM_STATE Normal, `x11.wait_until_managed`, a few ms, at most 200) and moves it once more: GTK has drawn nothing yet, and Mutter shows an X11 window only with its first frame, so the card appears at its place at once (checked with an X11 event watcher: no move after the map). JetBrains Toolbox does the same on GNOME (an X11 window with USPosition). The place is `placement.top_left` (plain Python, tested): under the click the panel reports with Activate, in the monitor's work area; the top right without one. Chosen in `app.main` before Gtk is imported (`display_backend.choose`: `Gdk.set_allowed_backends("x11")`), only on a GNOME Wayland session with `DISPLAY` and without a `GDK_BACKEND` of the user's; Hyprland keeps Wayland and its window rules. The card also gets X11's skip-taskbar and skip-pager hints, so it stays out of the dock and the switchers. Costs: X11 rendering (softer on a fractionally scaled screen) and X11 focus rules (the panel's activation token goes in as the startup id; the card is the active window after a click). |
| Installs removed from Settings › Agents › Installations: the package manager's own command, or exactly an own installer's files | Removing an agent belongs next to installing it. Package managers have their uninstall command (run visibly, like an install); the agents' own installers have none, so the CLI removes what their documentation or maintainers name (`UninstallPlans`, tested): Claude Code's launcher and versions folder, Codex's `packages/standalone` and its link (Windows: `Programs\OpenAI\Codex`), the Antigravity CLI's binary (Windows: `%LOCALAPPDATA%\agy`). Every path comes from the rescanned install and the scan's environment and must lie inside home or `%LOCALAPPDATA%` without being one of them or holding one (`IsRemovable`, checked again before each delete); links go, never their targets. Settings, sign-ins and sessions stay; a distribution package or an unknown install is left to the user. The app asks before it starts. |
| Agents installed from Settings › Agents › Installations, with a choice of method; a card without any agent shows only the way there | A fresh machine had nothing to start and "New agent" only opened a terminal saying the agent was not found. Each method the agent's documentation gives (its own installer first, then npm, Homebrew on macOS, WinGet on Windows; `InstallPlans`, tested) runs in a visible terminal through `agents-tray-cli install`, like a switch: its questions and progress in sight, no administrator rights asked by the app, nothing from outside on a command line. The CLI looks the tools up again in the terminal's PATH. The card's check is the same `IAgent.FindExecutable` "New agent" uses, cached a minute. |
| Settings laid out like an IDE's: pages on the left, a search that keeps pages with a hit and marks it | Room for more settings than one scrolling page holds; the search finds a setting without knowing its page. Every term must appear in one entry (label, help, options and keywords in both languages, so either language finds it), case and ё/е aside; the index and the matching are plain .NET in the UI's Presentation (`SettingsSearch`), tested. The page with a hit is selected only when the current one has none, and the page is shown whole, with the hits marked, as IDEs do. |
| Subscriptions are managed on the settings' agents page, a table per agent type: rename, remove, add, sign in | One place for the default and the names; the select shows which agent a subscription belongs to and "+" what adding means there (Claude: a token; Codex and Antigravity: the main sign-in, then another folder). Rows bind to shared editor objects (`RenameEditor`, `AddSubscriptionEditor`, `AddFolderEditor`) held by their items, so the rename happens in the row and the forms sit under the table without cross-scope bindings, and typing never rebuilds the table; every subscription has a name of its own; Esc stops an edit before it closes the window; confirmations and errors go to the settings window while it is the active one (`ICardHost.DialogPage`), not to the card. The card keeps "+" and remove for quick use. |
| The card's "+" and the tray menu's **Add subscription ▸** open the **Add subscription** window for an agent (any of the three): the machine, the agent's install where it is missing, a new server's setup inside it (Add machine's own view model through `AddMachineEmbedding`), then the subscription there | Adding for a server or for an agent not installed yet needs no detour through the settings; one setup implementation; the window, not the card, holds forms and waits (docs/remote-agents/ui.md, Add subscription, U22–U27) |
| The settings also show the language, the data folder, the Windows Terminal target and, on Linux, the terminal emulator | They existed only in the tray menu or in config.json; the pages give them a place. The Linux emulator got its page (Launch → Terminal, a field whose empty hint names the terminal picked automatically) when the settings moved into the database, which is not edited by hand. |
| Settings and subscriptions in SQLite through EF Core 10 with migrations, behind repositories | One store for the app and the CLI with transactions (a save is all or nothing), a schema that evolves by migrations instead of hand-written JSON compatibility, and validation kept per value on read. The repositories (CRUD per entity, a unit of work per save) keep EF Core out of the domain: the app and the CLI see `AppConfig`, `AccountsState` and their items. Cost: about 5.5 MB of EF Core and a native SQLite per platform, and EF Core's start in a CLI process that cannot ask the app (see the next two rows). |
| The CLI skips EF Core's migration step when `user_version` already equals `AppDatabase.SchemaVersion`, imports only while a JSON file is there, and `run` reads only what the launch needs | `run` starts every agent; an unconditional `Migrate()` and import check cost about 360 ms per start. With them skipped, `run` without the app costs about 280 ms more than with the JSON files (Windows, ReadyToRun, median of 21: 403 ms): EF Core builds its model, a context and the first query. |
| No EF Core compiled model | It saved about 65 ms (339 ms instead of 403) only where `run` reads the database itself, which a launch from the tray no longer does (next row), and once at the app's start; it had to be regenerated with every schema change, and its generated static constructor (the model built on a thread it joins) hung the Mac Catalyst app under Mono. |
| `run` asks the running app for the launch's settings over the instance channel and reads the database only when no app answers | A launch from the tray finds the app running, which holds the settings in memory: answered from there, `run` loads no EF Core and costs what it did with the JSON files (Windows, ReadyToRun, median of 21: 0.8.0 122 ms, app answering 121 ms, database about 400 ms). Run by hand without the app it still works, from the database. The answer is read with the checks of a database row, so it is what the CLI would have read itself (a test compares both for the same saved state); an answer of another shape, about another subscription, or later than 1 s sends the CLI to the database with a warning; an app still starting, of an earlier version, or running without its database (its state is not the saved one) sends it there without one. The protected token travels as stored; the channel is the current user's only. |
| The instance channel is a named pipe on Windows and a Unix domain socket on macOS and Linux, behind one interface in Core | Each OS's own mechanism for a local channel with a per-user boundary: the pipe with `PipeOptions.CurrentUserOnly` (only the current user opens it, a client talks only to a pipe the current user made) and `FirstPipeInstance` (a pipe of the name made first by another process is refused); the socket in a 0700 folder, 0600 itself. A client looks the pipe up in `\\.\pipe\` before connecting: connecting waits for a missing pipe as long as for a busy one, and the listener keeps one free instance waiting so a client meets a busy pipe only for a moment. The installers' `--exit` goes through the installed (older) executable, so an update from a version that used a socket on Windows still reaches the running app. |
| The domain models live in AgentsTray.Domain, which references nothing | One place for what the settings, subscriptions and launch configurations are, with the rules of the values themselves (codes, parsing, ids, the checks a stored value passes, the presets); Core (the logic over them: scanning, launching, versions, the card), Persistence and the heads build on it. Conversions to Core types live with the Core type (`RecentSession.ToPinnedSession` / `From`), and what needs the OS stays behind a port (`ITokenProtector`). The references are Domain ← Core ← Persistence ← UI / CLI. |
| The database lives in its own project, AgentsTray.Persistence; Core keeps the one port the state saves through (`ISettingsStore`) | Core stays free of EF Core and SQLite, and a reference shows which code may touch the database (the UI and the CLI, not Core). Entities, configurations and repositories sit in folders per feature (Settings, History, Versions, Launch, Accounts). An entity converts itself: `To<Model>()` returns the domain item after checking each value (the checks in Domain's `ValueChecks`, which the CLI also applies to the app's answer about a launch), `From(<model>)` builds the entity; a repository adds only the key. The demo state and a run without its database save through `UnsavedSettingsStore`; the in-memory repositories serve tests only. |
| The 0.8.0 files are imported once and renamed, not deleted | The database needs no hand edits, and renaming back returns to 0.8.0. A file that comes back while the database has its part is ignored, so an older version's writes never overwrite newer settings. |
| Global shortcuts with RegisterHotKey; recording through a low-level keyboard hook | RegisterHotKey is the documented API and reports a shortcut another app holds. Recording must see Win+… combinations and keep them from the shell (Start menu, Win+E) and from other apps, wherever the focus is, which the window's key events cannot; the hook swallows every key while recording, ends on the first non-modifier key (Esc alone cancels), stops after 15 s or when the settings window loses focus, and after the chord waits at most 2 s for the modifiers' key-ups. Shortcuts need Ctrl, Alt or Win; the action ↔ id mapping and the key names are in Core (`Hotkey`, `HotkeyKeys`), tested. |
| Agent marks: Claude's from Simple Icons (CC0, taken from claude.ai), Codex's and Antigravity's drawn for this project; all simplified to absolute `M L C Z` in Core | Nothing in the repository carries a third-party licence or notice duty: Simple Icons is CC0, and OpenAI and Google publish their logos under brand rules, not a licence. The drawn marks are plain shapes (a rounded square with a `>_` prompt, a rising arch) that only name the agent. One path each in a 24×24 box, no image files per theme. Exported SVG uses the compact grammar (`4.7174-2.6471.079`, arc flags written together as in `013.046`) that XAML path parsers do not all read alike, and MAUI draws some arcs wrong (see Traps); `SvgPathData` parses it and `SvgPathSimplifier` resolves relative and shorthand commands and turns arcs into cubic curves, all unit-tested (the Linux client draws the same paths from its port, `design/svg_path_data.py`, `design/svg_path_simplifier.py`). |
| PolyForm Noncommercial 1.0.0 licence | Anyone may use, change and share the code for noncommercial purposes; commercial use needs the licensor's permission; the software comes as is and the licensor is not liable for its use. The text is the official one (SPDX `PolyForm-Noncommercial-1.0.0`); the licensor is the person named in its `Required Notice` line. |
| An installed agent's main tile shows before it is signed in; "+" signs it in until then | "New agent" on the main tile starts the agent, which asks for its sign-in itself, so hiding the tile left an installed agent unreachable from the card. Signed in = `auth.json` in Codex's own folder; for Antigravity its history, conversations, summaries or token file exist (its keyring entry is not read); either way limit data seen counts too. "+" opens `codex login` / `agy` in a terminal, then adds subscriptions (the settings' form). A subscription besides the main one was added on purpose, so its tile shows before its first limits arrive. |
| The card corrects its height from the laid-out page | AppWindow's client-size readback right after a resize is off by the caption height in some states, and MAUI's title bar can take 32 px; comparing the page's real height with the wanted one and resizing once by the difference works whatever ate the pixels (`TrayController.Sizing`, also used for screenshots). |
| Session history in its own centred window on every system | Room for the folder tabs and long titles, and it stays open while terminals come and go. macOS kept it in the card (fixed height 560, or the screen's) until the settings window proved a second Catalyst scene; the history then opened the same way, and the Swift client keeps both in windows of their own (`PanelWindow`). The in-card panel stays in the code for a shell without windows. A panel that opens in a window is not kept in the card as well (`CardPage` empties its host): a second view bound to the same view model answers every change. |
| History in pages of 30; project folders pinned (tab first) or hidden (out of the history) per folder (config `history`), from a tab's menu or the settings' history page | A long history scrolled too far and its counter said only "N more"; pages say where you are. Some folders deserve a fixed place, others (scratch folders, experiments) only clutter the tabs and the results; hiding is the history's alone, Recent keeps them. |
| Session rows show a tip of their own on hover; the history resumes a session with a click on its row | A row has room for one line of details. MAUI's tooltip is plain text of any width, so the app draws its own (`SessionTipView` on a `TipLayer` over the page, shown by `HoverTip` after 0.5 s): a fixed 320 wide card in sections (the title in strong text, agent · subscription · state, the context with a real bar, the prompts, labelled facts, the folder), every field cut to its lines with "…". The layer asks for no room, so a tip never makes the card taller, and a tip is placed from its laid-out size (MAUI measures a view that has just been made visible again wrongly). The content comes from Core (`SessionTooltips`, tested); finished sessions carry their last context and model from the transcript, rollout or status record. In the history window resuming is what a row is for, so the whole row does it and the play button goes; the card keeps its button (bar and play triangle), since a click there is easy to make by accident. |
| Sessions pinned to the top of Recent (config `pinnedSessions`, with title, folder, agent and subscription) | A session one returns to often should not sink under newer ones. The pin keeps what resuming needs, so an old session stays one click away without reading the whole history; pins take the places of other sessions, so the card keeps its height unless there are more pins than places. |
| The search reads every session once per opening and filters in memory | Typing stays instant; the reading reuses the transcript and rollout caches. Prompts beyond the first and last (Claude) or the first (Codex) would mean reading whole transcripts; Antigravity keeps its prompts in internal SQLite, so only its title is searched. |
| `--screenshots` renders the backend's DemoData off-screen | README images without personal data and without driving the desktop. The Windows and macOS clients: the Linux client parses the switch but has no screenshot run yet, so its README card is a screen capture of the client on a backend started with --demo (its own XDG_DATA_HOME). |
| Right click = menu; session actions: go to window, open folder, stop, resume | Platform conventions; the management a running session needs without switching to it. |
| The CLI's run is the session's runner, attached to the backend while the agent runs | The process that started the agent knows its console, its window and every process below it, so the backend asks it instead of searching: no AttachConsole juggling, no walk over every window, and new requests are a method each. The runner connects to the backend (not the reverse): the open connection is the heartbeat (the system closes it however the runner ends), no folder or pipe per runner to find or clean; it never starts or retires a backend (an old runner must not stop a new backend) and keeps none running. |
| Launch methods: a terminal or an IDE per subscription (its own, else the default, else the system's terminal), chosen in Settings › Launch › Method; a tile's corner shows its app's own icon | The terminals and IDEs a machine has differ, and so does where a person wants each subscription's agents. Only apps the scan finds are offered (files read, nothing started); no default stored keeps the system's terminal, so older settings launch as before. The icon comes from the system (exe thumbnail, the package's logo for Windows Terminal, NSWorkspace, the icon theme, a JetBrains IDE's SVG): no logos in the repository (docs/launch-methods/PLAN.md). |
| An IDE runs the agent's CLI in its own terminal through a helper of ours (VS Code extension, JetBrains plugin) that reads request files in `<data>/ide/` | Neither IDE can be told from outside to run a command in its terminal (VS Code's CLI only opens folders, its one hook is a `runOn: folderOpen` task in a workspace file, off by default; a JetBrains IDE's CLI only opens projects). Files work for an open window and for one the launch opens, need no port or URL scheme, and one contract serves both helpers; a claim is a rename, so two windows never both start one. The CLI stays the runner, so focus, stop, subscriptions and configurations work as in a terminal. VS Code asks to trust a folder before a terminal may start there; a JetBrains IDE loads the plugin after a restart. |
| The IDE plugins are projects of their own on each family's standard tooling (VS Code: TypeScript, @vscode/test-cli, vsce; JetBrains: the IntelliJ Platform Gradle Plugin against IntelliJ IDEA Community 2024.3), the backend installing the packages they build | Real tests: VS Code's integration tests run a real VS Code, the JetBrains platform tests a real (headless) IDE, and the plugin verifier checks the API across IDE releases; the compile-only stubs hid that the classic terminal call the 1.0.0 plugin used does not exist in 2024.3. The cost (Node and a JDK in the publish builds, a 1 GB platform download cached by CI) stays out of the .NET builds: a build without a toolchain leaves that plugin out with a warning. |
| Saving the settings waits while a chosen IDE lacks the plugin (OK / Apply disabled, "Install Plugin" beside it) | A launch there would open the IDE and nothing else. Only a draft that changes the methods is held back, so other settings still save. |
| Focus of a session in an IDE: the helper shows its tab, the runner names the IDE's window (the ancestor's window titled with the folder), the client brings it forward | Windows lets only the process with the user's last input take the foreground; the backend's IDE launcher alone only flashes the taskbar, and one VS Code process owns every VS Code window. |
| Windows Stop through the runner's job object; run ends with 0 after it | The runner joins a job object before it starts the agent, so the agent and everything it starts are in it from the first instruction, orphans too (a tree snapshot misses a process whose parent ended); breaking away stays allowed, and closing the job ends nothing. Windows Terminal keeps a tab whose program exited with a non-zero code ("[process exited with code …]"), which a killed agent always had; the runner exits 0 after a stop it was asked for, so the tab closes. A session without a runner is still stopped by the process tree below. |
| macOS and Linux Stop through the runner's process group; macOS closes the window of a run that ended with 0 | The process group is the Unix job object: the agent and what it starts stay in it, orphans too, and a Linux terminal starts the runner as its leader. On macOS the runner replaces the shell of a Terminal tab and `login` leads the group, so the runner's ancestors are never ended, and a runner whose group holds other commands of the shell that ran it offers no stop. Terminal's default profile keeps a window whose command ended ("[Process completed]"); the runner tells the backend how the run ended (`runner.end`) and the backend, which already has the Automation permission to open Terminal windows, closes the window after a run that ended with 0, once nothing runs in it. A failed run keeps its window and its last output, as on Windows. |
| A title several tabs share is replaced for a moment to find the tab | Agents name their tabs alike ("✳ Claude Code" in every Claude tab), so a title often fits several tabs and the first one was selected, wrongly. The console (the runner's own, or the session's through AttachConsole) takes a unique title until its tab shows it (WT takes about 150 ms), that tab is selected and the title goes back. Tabs are found with a tab-item condition the terminal evaluates, not by reading every element. |
| Stop = the session's process tree from one snapshot, after a confirm and an alive check | No PID reuse accidents (a child must have started after its parent); MCP servers and shells go with the session. .NET's Kill(entireProcessTree) walked the tree while ending it and left a `!` shell command running on Windows; `ProcessTree.KillOrder` (Core, tested) collects the tree first, spares the tray itself (started from a terminal inside the session), then each process is ended. |
| Releases are archives attached to one GitHub release per version, an archive per platform; Windows and Linux with the published app and the platform's deploy script as `install.ps1` / `install.sh`, macOS with only the app; no package feed | Installing needs no SDK, clone, package manager or administrator rights, and a release costs no package storage. One deploy script per platform serves both the archive and the source installer, so there is one install path (parking or versioned folders, status line, start) to maintain. Updating = running a newer archive's script (macOS: replacing the app). |
| The macOS archive holds only `Agents Tray.app`; the CLI rides inside it (`Contents/Helpers`, the place Apple gives helper tools, sealed by the bundle's signature) and the app installs it, and the status lines, itself at start | A Mac app is dragged into Applications; a script beside it, and a CLI next to the bundle, were extra steps to run in Terminal. At every start (`HelperSetup`, so not for `--screenshots` or `--request-automation`) a background task compares `<data>/bin/agents-tray-cli` with the bundled one by size and modification time and copies it when it differs: bytes only (no quarantine mark), mode 755, the bundled time kept, written beside it and renamed over it (running agents keep the old file; a signed binary never changes in place). Only after a copy (first start, update) are the status lines written, Claude Code's always and the Antigravity CLI's when its folder or `agy` is there, through the helper's own `install-statusline` (`StatusLineFile`): a deliberately removed status line returns only with the next update, like install.sh did, and somebody else's is never replaced. Costs, accepted: the archive's app is ad hoc, so macOS may ask about Terminal again after an update, and a browser download needs "Open Anyway" (or `xattr -dr com.apple.quarantine`) once (an app still marked and moved with `mv` then runs translocated, from a read-only copy: harmless, the helper is copied from wherever the bundle runs); no `--no-statusline`, `--autostart` or uninstall without a clone (README gives the steps). The source installer keeps the local signing identity, sudo handling and the install-time Terminal question. |
| Windows archive: the client NativeAOT, the CLI and the backend framework-dependent (they need the .NET 10 Runtime, checked by `deploy.ps1`); Linux and macOS archives self-contained (Linux: the backend and the CLI; the client runs on the distribution's Python and GTK) | The .NET runtime is a common, one-command install on Windows (winget) and the helpers share it; the client needs none, which keeps the always-running process small. Linux distributions and macOS have no such standard runtime package, so those archives carry their own. |
| Builds only from tags, one OS per tag: `win/X.Y.Z`, `linux/X.Y.Z`, `mac/X.Y.Z`, the version equal to `<Version>`; all OSes of a version publish into one release, `vX.Y.Z` | A pushed commit never becomes a release by itself, and a fix for one OS ships without building (and paying for) the others. One release per version keeps the releases page at one entry per version instead of three with the same text. The first OS to publish creates it on its run's commit (GitHub tags that commit `vX.Y.Z`; an existing `vX.Y.Z` tag is kept), so another OS's archive may come from a later commit: its own tag says which. An archive of the same name is replaced, so moving one OS's tag to a new build refreshes just its archive; the text (CHANGELOG section + archives table) is written again at every publish. The `select` job checks the tag before any build starts. |
| CI: the Linux build and the Windows chain (tests, package, publish) do not depend on each other | A Windows release does not wait for the Linux runner, and a broken Linux build does not hold it back. |
| CI on GitHub-hosted runners, only for tags (and manual runs); per OS a chain of jobs build -> package, the OSes independent; the tests (`ci.yml`'s unit and plugin tests, `remote.yml`, `e2e.yml`) run by hand only | No own machine has to be up for a release, and pushes cost no runner minutes. Separate jobs show which stage of which OS broke and can be re-run alone; one OS never waits for another. The tests are run on the developer's machines before a tag (the unit suites, the container suite, the end-to-end suite on each OS), so a tag would only pay for them a second time; a manual run still has them for a check on a clean machine. |
| The SDK + workload folder cached; a chain's build job saves it, its tests and package jobs restore it; NuGet packages not cached | A hosted runner starts empty, so the SDK goes into its own folder that is restored whole (keyed by the SDK and workload set versions): measured on Windows, 12 s instead of 65 s. A tag run reads only its own and the default branch's caches, so the build job fills it for the rest of the chain. Restoring the 1.2 GB NuGet set from the cache took as long as downloading it. |
| macOS on the `xcode-27` image with Xcode 27.2 | Chosen for the maui-maccatalyst workload of SDK 10.0.404, which needed Xcode 27.2; the Swift client (tools 6.0) builds with any Xcode from 16 on, so a GA image will do. macOS minutes cost ten times Linux ones in a private repository, another reason to run CI only for tags. |
| Every platform job installs its archive into a scratch home (`HOME` / `-Target`) as a smoke test; the macOS job, whose archive has no script, checks that it holds only the app, that the app has its executable and helper and a signature that verifies (`--deep --strict`), and that the helper writes a status line into a scratch home; the Linux job installs the client's packages first and checks that the installed client package imports | Catches a broken archive or install script before a release; the GUI is not started (no display on the runner), so the app's own helper setup is covered by Core tests (`HelperCopy`, `StatusLineFile`) and a run on a Mac. |
| The workflows use only GitHub's own actions (`actions/*`); Gradle's caches go through `actions/cache`, not `gradle/actions/setup-gradle` | The repository's Actions policy allows only actions created by GitHub. A workflow that names any other action is refused as a whole before a job starts (`startup_failure`), as the first 0.10.0 tags were. |
| CI keeps one artifact per platform, the newest; older ones are deleted after each upload | Artifacts count against the account's storage in a private repository; every release keeps its files. Artifacts of runs still in progress and of failed tag runs stay, so a publish job can still download (or re-run with) its own. |
| The source installer puts the macOS app into `/Applications`; sudo only for the steps that write the bundle there, and only when the folder or an older bundle is not the user's; the script refuses to run as root | Where Finder, Spotlight and Launchpad users look for an app. An administrator can usually write `/Applications` without a password; otherwise one prompt covers replacing the bundle (its quarantine mark and signature are dealt with as the user in a temporary copy first, see below). The login item and the app's process stay the user's (as root, HOME would be root's), and so do the CLI and the status lines the app writes. 0.7.0's `~/Applications` copy is quit and removed and its login item repointed, so one copy remains. `--apps <folder>` installs elsewhere (a test into a scratch home). |
| Uninstall removes the Startup shortcut only when it points at that install's exe | A test install into another `-Target` once took the real autostart shortcut with it. |
| macOS asks about Terminal right after a source install: deploy-macos.sh starts `open -n -W -g <app> --args --request-automation --answers <file>` before the app itself, then waits until that instance has gone before it opens the app | The question ("wants access to control Terminal") came at the first "New agent" or "Go to window", in the middle of work; granting it silently needs MDM. The switch is handled before the single instance (works while the app runs, never shows the card). It calls AEDeterminePermissionToAutomateTarget in the app's own process, first without asking (granted, denied, undecided, not running), then with `askUserIfNeeded` only for an undecided target: macOS names the app (started through LaunchServices it is its own responsible process), no Apple event reaches the terminal, and the answer is exact. Only running targets can be asked; Terminal is not started for it (that opens a window), iTerm2 only when installed. Where the function cannot be loaded or gives an unexpected status, an osascript child sends `count windows` (attributed to the app the same way). Answers go to app-*.log and, a line per target, into deploy-macos.sh's `--answers` file (the app's stdout cannot carry them, see Traps); the script says "if macOS asks", since only the app knows whether it will. Not over SSH or without a terminal: nobody may see the question. When an agent's osascript later fails anyway (refused, or the question timed out), the app follows it to its end and says so (`AutomationConsent.FromLaunchFailure`). |
| The source install signs with a self-signed identity of its own, "Agents Tray Local Signing", made once in the login keychain; the release archive stays ad hoc | TCC keeps the Terminal grant with the designated requirement of the signature it was given to. An ad-hoc signature's requirement is its cdhash, so every update asked again. codesign's implicit requirement for a non-Apple certificate whose subject has no Organization is `identifier "app.agentstray.tray" and certificate leaf = H"<SHA-1 of the certificate>"` (Security's DRMaker: the leaf's hash; with an O and a one-certificate chain it says `certificate root`, the same certificate): no cdhash, identical for every signing with it, so updates keep the grant. Creation: LibreSSL (`/usr/bin/openssl`: RSA 2048, CN only, digitalSignature, codeSigning, CA:FALSE, 3650 days, a PKCS#12 that `security import` reads) in a `mktemp -d` folder under `umask 077`, removed on exit; `security import -x -T /usr/bin/codesign` (the key's access list then lets codesign use it without asking, and it gets no partition list: verified on macOS 26, so no `set-key-partition-list` and no keychain password); `add-trusted-cert -r trustRoot -p codeSign` for the user (a password dialog, once). Signing happens as the user in a temporary copy, by the identity's SHA-1 (no ambiguity), `--timestamp=none`, then sudo copies it into /Applications (sudo cannot use the user's keychain); the copy is verified and signed ad hoc where it lives if it does not verify. Any failure (SSH, a cancelled dialog, no login keychain) signs ad hoc with a warning and never fails the install; an identity that is not valid any more is replaced. Cost: codesign may use the key without a prompt, so a program running as the user could run codesign to sign itself as the app and inherit its Terminal grant, as with any signing key kept on the machine. CI has no identity. |
| Every install an agent's documentation describes is found at start, versions read from the installers' files | Agents get installed several ways at once (native and npm, standalone and npm, a WinGet copy) and only one runs from a terminal; the tray shows them all and lets one be the tray's. Reading files costs nothing; only the Antigravity CLI (no version anywhere on disk) and unknown binaries are run with `--version`, once per file, with the updaters off. |
| Version lists from public feeds when the page opens, an hour in a cache | A switch needs versions the disk does not hold. npm for Claude Code (with its channels), Codex's GitHub tag refs (650 KB; its npm document is 5.8 MB, its releases list 16 MB), the Antigravity CLI's manifest (latest only) plus winget-pkgs. Nothing runs in the background. |
| A switch runs the install method's own command in a visible terminal, through `agents-tray-cli switch` | The documented command for each method, its questions (sudo, UAC, consent) and errors in sight; the CLI scans again and moves only an install it finds, so a path from the app cannot be anything else. |
| Antigravity CLI versions switched by swapping its binary: winget-pkgs URLs and seen manifests, hash checked, the old binary kept | Google publishes no way to pick a version (its script refuses a reinstall, the manifest names the latest only). The user chose this unofficial path; a kept binary makes going back download-free. |
| Freeze = `DISABLE_AUTOUPDATER` (Claude), the update check and the daemon's updater (Codex), `AGY_CLI_DISABLE_AUTO_UPDATE` (agy, also in the user environment); the state is read back from those places | The documented switches. `DISABLE_UPDATES` would block `claude install` too; `autoUpdates: false` in `~/.claude.json` is ignored on native installs (the installer writes it with `autoUpdatesProtectedForNative`). agy has no setting, so a run from the user's own terminal needs the variable in the user environment. |
| Launch configurations per agent, chosen per subscription, run with `run --config <id>` | Like an IDE's run configurations: several named sets, one the agent's default, a subscription free to use another. The CLI reads them from the settings database, so no flag or value travels through wt/osascript quoting, and checks them again before use. |
| Known flags from each CLI's `--help`, other flags allowed; flags the tray sets and shell characters refused | The help texts give descriptions and value kinds (a switch, a value, a choice, an optional value joined with `=`); an npm `.cmd` launcher re-parses the line in cmd.exe, so `" & \| < > ^ % !` cannot reach it. |
| Presets fill an agent's configurations until it has its own; none is the default | Useful sets are there from the start without changing any launch; an agent's emptied list is kept, so they do not come back. |
| The tray's own variables shown read-only on the configurations page | A configuration cannot set them, and the Antigravity CLI's `SSH_CONNECTION` changes how agy behaves: the page says what each is for and that it lasts only the session. |

## Traps found

- **Windows OpenSSH at exit.** The client (9.5) logs "close - IO is still pending on closed socket" when its channel
  ends and now and then crashes there, after the remote command's output has arrived (exit -1073741819 = 0xC0000005, or
  -1073740940 = 0xC0000374, heap corruption), whether its stdin was closed early or kept open: 4 of the first 6 password
  logins of the integration runs. Its exit code is lost then, so a command whose result matters reports it in-band
  (`RemoteCommand.Reporting`: run by sh, the last line `agents-tray-exit:<code>`, read by `SshProcess.RunAsync` /
  `RemoteExit`), `SshFailures` also reads the shell's "not found" under a crash code, a command's ssh keeps its stdin
  open until it exits, and every ssh child is killed after a timeout.
- **Windows ssh-keyscan (9.5)** fails against current servers with "choose_kex: unsupported KEX method
  sntrup761x25519-sha512@openssh.com" and prints no key; ssh itself negotiates fine. Host keys are read through ssh
  (`HostKeyScanner`).
- **The root helper's job is a copy of the script that started it.** Through a setup login the helper's text gets its
  arguments as a line in place of `# @args`; that line must leave a run with `--job` alone
  (`[ "${1:-}" = --job ] || set -- …`), or the job would start itself again and follow itself for ever.
- **Git Bash's file modes.** It calls every `.dll` executable and an ELF file not, so tar's `X` (and `-x` tests) follow
  the file name, not the content: `package-linux-server.sh` gives each entry its mode by name.
- **macOS: the runtime pack's files come out of NuGet executable.** A linux-x64 publish on a Mac had 213 of its 236
  files 0755, which `chmod -R u=rwX,go=rX` keeps: `package-linux-server.sh` sets 0755 / 0644 on each kind exactly before
  bsdtar packs, and keeps macOS metadata out (`COPYFILE_DISABLE`, `--no-mac-metadata --no-xattrs --no-acls
  --no-fflags`). macOS's bash is 3.2 (no `mapfile`, empty arrays need `${a[@]+"${a[@]}"}` under `set -u`): only the GNU
  tar branch, which macOS's own tar (bsdtar) never takes, uses `mapfile`.
- **A process's ancestry ends at sshd's listener.** The full clean asked by the service user's own session removes the
  account once that session ended; waiting for every spared ancestor would wait on root's sshd listener for ever, so
  only the service user's own processes count.
- **A login while the account goes.** A full clean's confirmation logs in as the service user until the key is refused;
  a login that lands while the helper removes the account has its processes stopped (a lost session, not "permission
  denied"), and one that lands between the stop and `userdel` keeps the account in use. The helper expires the account
  first and tries `userdel` again; the confirmation takes a lost session for "not gone yet".
- **apt raises versions of packages already there** when something it installs needs a newer one (libssl3t64 on Ubuntu
  24.04). A clean does not downgrade them; the integration tests compare packages by name and state and report
  versions apart.
- **Debian 11's mirrors are gone**: `apt-get update` fails in a debian:11 image, so the unsupported-OS case runs on a
  Debian 12 container whose `/etc/os-release` says 11.
- **Each test class publishing the server part** at the same time collides in the projects' obj folders: the container
  tests share one through the collection `ServerCollection`.
- **`Machine` twice.** `AgentsTray.Core.Platform.Machine` (this computer as Core reads it) and
  `AgentsTray.Domain.Config.Machines.Machine` (a place agents run): a file that imports both namespaces aliases the
  second (`using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;`).
- **A backend started by relay** must get none of relay's standard streams (`BackendClientOptions.DetachStdio`): they
  are the SSH channel, and a backend holding them keeps ssh's session open after relay ended.
- **Process streams read and written directly** (`StandardOutput.BaseStream`, `StandardInput.BaseStream`) are not
  closed by `Process.Dispose`; `SshProcess` closes them itself.
- **Test images and apt.** A mirror answered "Hash Sum mismatch" now and then while the integration tests' images were
  built; their apt step tries five times.
- **Inherited session environment (Windows).** A process started from inside a Claude Code session
  carries `CLAUDECODE`, `CLAUDE_PID`, `CLAUDE_CODE_SESSION_ID`, `CLAUDE_CODE_CHILD_SESSION`… A claude
  started with them believes it is a child session ("Transcript saving is off", no session file).
  Codex sets `CODEX_THREAD_ID`, `CODEX_SANDBOX`… for its tools, Antigravity `ANTIGRAVITY_*` and
  `PLUGIN_ROOT`/`PLUGIN_DATA`. Windows Terminal passes the caller's environment to the new tab.
  `ClaudeCommand.VariablesToDrop` removes them all (unless set persistently) in the CLI and the app;
  the installer starts the app through `explorer.exe`.
- **Codex rollouts are paginated since 0.169:** no `user_message`/`agent_message` events; prompts are
  `event_msg` `item_completed` with a `UserMessage` item (whose text may carry a "## My request:"
  preamble). `token_count.rate_limits` holds the last limit family Codex heard of — keep only
  `limit_id` `codex`; tell windows apart by `window_minutes` (under a day 5-hour, under 20 days weekly,
  longer monthly: the free plan has only a 43200-minute window); `used_percent` can pass 100. A rollout is
  created lazily (first prompt); old ones may become `.jsonl.zst` (skipped). Day folders use local time.
- **npm's codex on Windows** is `codex.cmd` → `node codex.js` → `codex.exe` (a child; node stays). The
  scanner lists `codex.exe`; `run` starts the shim (ids are checked, so the .cmd re-parse is safe).
- **A process's folder on Windows** is only in its PEB: `WindowsProcessInspector` reads
  `RTL_USER_PROCESS_PARAMETERS` (CurrentDirectory 0x38, CommandLine 0x70, Environment 0x80 with
  EnvironmentSize 0x3F0) with query-limited + VM-read rights. The folder ends with `\` (trimmed). The
  environment is the one the process started with (UTF-16 `NAME=value` entries; `=C:=C:\…` entries have no
  name). 32-bit targets are skipped.
- **macOS KERN_PROCARGS2** carries the environment after the arguments, up to an empty string (Apple's
  own `executable_path=…` strings follow it); untested on a Mac — an unreadable environment counts as the
  main Codex subscription.
- **Antigravity runs the status-line command through `cmd /c` (Windows) / `sh -c`**, at most every
  300 ms, killed after 5 s, disabled after 30 failures; the helper finds `agy` as the first ancestor
  of that name. `agy` also runs as `--bg-updater`, `--hub` (IDE), `acp`, `remote-control` and in print
  mode — `CodexCommandLine` / `AgyCommandLine` drop those. Homebrew's cask runs it as `antigravity`.
- **agy's login store** is one credential entry per OS user: Windows Credential Manager
  `gemini:antigravity` (user `antigravity`), the macOS Keychain and the Secret Service the same pair. A file
  (`<gemini dir>/antigravity-cli/antigravity-oauth-token`) is used when agy detects SSH, WSL, a container,
  Termux or no D-Bus session — the log says "Using file-based token storage because SSH session detected".
  `agy --version` returns before flags are parsed (an unknown flag passes); check a flag with `agy <flag> help`.
  agys, a third-party profile switcher for macOS/Linux, strips the SSH variables because in SSH mode agy probes
  the terminal and escape sequences can leak into the output.
- **AppWindow.ResizeClient without a title bar** makes the client 31 px taller than asked (it still
  counts a caption); `CardWindow.ResizeClientExactly` measures and takes the difference back off.
- **Shapes.Path is sealed** (MAUI); Glyph, MarkView and AgentMarkView wrap one in a ContentView. In WinUI code `Path`
  also means System.IO.Path: the Windows client's controls alias it.
- **A namespace `AgentsTray.Windows`** (or `AgentsTray.App.Windows`) would hide WinRT's `Windows.*`, hence the Windows
  client's root namespace `AgentsTray.WinUI`.
- **Arcs on Windows:** MAUI flattens an SVG arc whose radius is a hair too small for its end point
  (the spec says to scale it up) into NaN; Direct2D then fails with `D2DERR_BAD_NUMBER` (0x88990011)
  and the app dies with 0xC000027B in Microsoft.UI.Xaml.dll. An earlier Codex mark had such an arc,
  hence `SvgPathData.Simplify` (arcs become cubic curves before XAML sees them; the Windows client's `Icons.Parse`
  too); keep it for any mark.
- **A value set from code outranks a DynamicResource** (MAUI's setter specificity): after
  `Fill = brush`, a later `SetDynamicResource(Fill…)` changes nothing. AgentMarkView fills from
  resources only (`ThemeResources.MarkFillKey`).
- **GNOME's AppIndicator extension** reads the item's methods from `Introspect` (without `Activate` there it never
  activates), opens the menu on a click, sends `Activate` on a double click and `SecondaryActivate` on a middle click, and
  hands an xdg-activation token over first (`ProvideXdgActivationToken`; the card passes it to GTK as its startup id so
  it may take the focus). GNOME's top bar is dark in the light style too: a mark drawn for the app theme was invisible.
  It merges an updated menu layout into the items it has by id and keeps properties the new item lacks: with ids numbered
  afresh on every rebuild a separator became "Language ›" and "Add subscription…" got the language's check mark. It also
  sends `AboutToShow` for a submenu as it opens, and a rebuild then recreated the items and closed the submenu. The Linux
  client's `DBusMenu` (`tray/dbus_menu.py`) keeps one id per item and set of properties (its key; the ids from
  `tray/layout.py`, tested), sends `LayoutUpdated` only when the layout changed, and rebuilds only for the root. The path
  of keys joins levels and counts repeats with control characters: with "/" and "#1", an item named "proj#1" took the id
  of a second "proj".
- **PyGObject initializes GTK when `Gtk` is imported.** GTK's display backend (X11 on GNOME) and `GSK_RENDERER` must be
  settled before anything imports `Gtk`: `app.main` decides them first, and `platform/display_backend.py` imports only
  `Gdk`. The single instance is settled even earlier, in plain Python (`startup.prepare`), so a second start never opens
  a display.
- **GLib names the program after `argv[0]`**, which for the Linux client is `python3`: the windows' WM_CLASS then does not
  match the desktop entry's `StartupWMClass` (`app.agentstray.tray`). `app.main` calls `GLib.set_prgname` with the
  application id before GTK starts.
- **The Linux client's process name is `python3`.** `pgrep agents-tray` (by name) misses it; the installer and the test
  plans match the command line (`pgrep -f`, `agents-tray.py`), which is why the launcher runs the install folder's
  `agents-tray.py` by its full path.
- **asyncio on GLib's loop** goes through `asyncio.set_event_loop_policy(GLibEventLoopPolicy())`, deprecated in Python
  3.14 (removal planned for 3.16), and PyGObject offers no other way so far; check it when the distributions move on.
- **A start with --show on Linux** showed the card before the new window's first activation and deactivation had
  passed, which hid it again; the Linux client shows it 500 ms later (`STARTUP_SHOW_DELAY`, as the MAUI client's
  `StartupShowDelay`).
- **GTK selects a selectable label whole when the focus passes through it** (a step of a window that hides the focused
  control moves the focus on to the next one): the Linux client's selectable texts stay out of the focus chain and drop
  a click's selection when the focus leaves (`ui/machines/form.unselect_on_blur`); each Add machine step focuses what
  it asks for.
- **A widget's own drawing (Gtk.WidgetPaintable) starts where it first draws something**, so a capture of a window's
  page lost its top padding and background; the Linux engine draws the window and cuts it to the page, and draws a
  control whole over the page's colour (`testengine/gtk/driver.py`). A widget that changed since its last frame has no
  drawing until the next one: the capture waits a few frames.
- **A Gtk.Entry takes no `gtk_widget_activate`** (its inner Gtk.Text does), so the Linux engine's `fill` with `submit`
  emits the entry's own `activate` when `activate()` does nothing.
- **Reinstall pruning (Linux).** `cp -a` gives every timestamped install folder the archive's mtime, so pruning by time
  removed the folder just installed; the installer keeps the two newest by name and never the one `current` points at.
- **Archives packed on Windows** (GNU tar in Git Bash) lose the executables' mode bits (the CLI, the backend, the
  client's launcher); `install.sh` sets them.
- **Linux CLI path:** `Environment.ProcessPath` resolves the `current` symlink; the installer passes
  `--command-path` so the status line survives later installs.
- **Maximize on Windows.** A double click on the card's top edge maximized it although the presenter
  says IsMaximizable = false (the caption region or the top border take it as a title-bar double
  click). `NoMaximize` subclasses the card and the panel windows and swallows WM_NCLBUTTONDBLCLK and
  SC_MAXIMIZE (kept in the Windows client's CardWindow and PanelWindow).
- **Caption strip over the card's top (Windows).** MAUI extends AppWindow's title bar, and Windows
  App SDK keeps a child window (class `InputNonClientPointerSource`, "Non Client Input Sink Window")
  over the top 32 px of the client, with or without a title bar; it answers HTCAPTION, so the upper
  half of "New agent" and its arrow (then at y 16–48) ignored clicks — on the 36 px arrow that was
  half the button. Tried without effect on real clicks: `TitleBarHeightOption.Collapsed` (hides only
  the caption buttons), an empty Caption region, a Passthrough region over the whole client (the sink
  keeps its 364×32 window region; MAUI also clears Passthrough while its title bar is hidden), and
  subclassing the sink to answer HTTRANSPARENT (WM_NCHITTEST probes then say -1, clicks still drag).
  Turning `AppWindow.TitleBar.ExtendsContentIntoTitleBar` off brings back a 31 px system caption with
  a close button. So the card's top is a 32 px title strip (`CaptionHeight`: mark and title, nothing
  clickable) that also drags the card; everything that takes clicks starts below it. The Windows client does not extend
  the title bar and keeps the strip (`CaptionFixedOnTop`); whether the sink is still there without MAUI was not
  checked with real clicks.
- **Running from bin\Debug.** The app starts agents through `agents-tray-cli` next to it, which the
  app project never built: a copy left there from an older build answered "Unexpected argument:
  --agent". A Debug build of the Windows client builds the CLI and the backend and copies them beside the app
  (`CopyHelpersNextToApp` in AgentsTray.WinUI.csproj); releases get all three from `publish-windows.ps1`. The CLI's
  `mutagen-ssh\ssh.exe` and `scp.exe` (Mutagen's ssh and scp: scp installs its agent on a server) go too, by name from
  the CLI's own output: a test build once came out with ssh.exe alone (the earlier wildcard over the helpers' folders),
  and a folder's first copy then failed. The client's target, the CLI's own build and publish (`CheckSshShimOutput`,
  `CheckSshShimPublish`) and `publish-windows.ps1` now fail when either is missing; a CLI test checks its test output.
- **A nested WinUI view whose x:Bind getter throws while it has no view model** (the pattern of SubscriptionsView,
  MachinesPage) must get it before its first layout: a view model made later (Add machine's Clean first) gets its view
  made then (`CleanHost.Child = new CleanMachineView { ViewModel = … }`), not one declared in the XAML.
- **NativeAOT publish of the Windows client:** the IL compiler finds the MSVC linker through vswhere, which it calls from
  PATH; without the Visual Studio Installer folder there, the link command came out as "'vswhere.exe' is not recognized…"
  glued to link.exe's path (exit 123). `publish-windows.ps1` puts the folder on PATH.
- **An unpackaged WinUI publish needs `EnableMsixTooling`:** without it the publish leaves out `agents-tray.pri` and the
  compiled XAML, and the first window fails with a XamlParseException. Its message only says "XAML parsing failed";
  C#/WinRT puts WinRT's own text in `Exception.Data["RestrictedDescription"]` ("Cannot locate resource from
  'ms-appx:///Components/Card/CardView.xaml'"), which App logs with every unhandled exception.
- **Lists for XAML under NativeAOT.** `ItemsControl.ItemsSource` set to a view model's `List<T>` failed with
  ArgumentException (E_INVALIDARG): C#/WinRT has no bindable-vector table for a generic .NET list in an AOT build. It
  generates one for a partial, non-generic class of the project: every ItemsSource goes through `controls:Ui.Items`
  (`BindableItems`). Likewise anything else handed to WinRT (a command: `RelayCommand`) must be a partial class of the
  project, or "Failed to create a CCW for object of type … for interface …" follows.
- **`AppWindow.Presenter is OverlappedPresenter` is false under NativeAOT** (the JIT build says true): the card kept its
  title bar and its maximize button. CardWindow and PanelWindow create their own `OverlappedPresenter` and set it.
- **WinUI's DesktopAcrylicBackdrop follows the window's activation:** a card shown without the focus (`--show` from
  another process, the test engine) lost its acrylic and looked dimmed under its veil. The card's `FlyoutAcrylic` runs a
  DesktopAcrylicController with `IsInputActive` always true, as the system's flyouts look; the panel windows keep the
  standard Mica, which turns solid while they are inactive, as other windows do. The card's WinUI theme is set once the
  view exists (theme applied before it left WinUI's own controls dark in the light theme).
- **x:Bind binds static properties, not constants**: the Windows client's `Icons` are static get-only properties.
- **XAML resources keep their types:** a `ColumnDefinition.Width` from an `x:Double` resource compiles and fails at run
  time ("Double cannot be assigned to GridLength"); column widths are `GridLength` resources.
- **Two attached properties of the same name on one element** (`Tap.Command` and `DoubleTap.Command`) break the XAML
  compiler: the double click's are `DoubleTap.Action` / `DoubleTap.Argument`.
- **WinUI builds what a change just showed in its next layout pass** (a settings page's rows); MAUI built it at once, and
  the specs ask right after the change. The Windows test engine runs `UpdateLayout` on the windows before it looks.
  A control an action took out of the window throws COMException on every property; the engine reports it detached.
- **WinUI cannot raise Tapped from code:** what a click on a non-button does is `controls:Tap.Command` (and
  `Submit.Command` for Enter), which the test engine runs; buttons are clicked through their UI Automation peers.
- **The Windows client's test project** gets the Windows App SDK's start-up sources a second time (they are in the
  client's assembly already, CS0436); they are turned off there (`WindowsAppSdk*Initialize`).
- **`$PSScriptRoot` is empty in parameter defaults** under Windows PowerShell 5.1 (`deploy.ps1`
  `-Source` defaulted to a broken path); set such defaults in the script body.
- **GNU tar in Git Bash** reads `C:/…` as `host:path`; give it `/c/…` paths when running the package
  scripts on Windows.
- **Reinstall while agents run.** Each agent keeps `agents-tray-cli` (and its DLLs) loaded. Windows
  parks files in use in `.replaced\`; Linux installs into a new folder and moves the `current`
  symlink; on macOS the app replaces the single-file CLI in `<data>/bin` by rename.
- **Foreground lock (Windows).** Only the foreground process may activate windows. A tray click grants
  it; a second start calls `AllowSetForegroundWindow(ASFW_ANY)` before it signals; focusing a session
  retries `SetForegroundWindow` after an empty `SendInput`. A `--show` started from a background
  process cannot bring the card to the front.
- **New tray icons start in the overflow** (`^`) on Windows; the app does not promote its own icon.
- PowerShell 5.1 `Start-Process -Wait` can hang on a GUI app; use `-PassThru` and `WaitForExit(timeout)`.
- C# raw interpolated strings: n `$` allow at most n-1 consecutive literal braces.
- **System.Text.Json source generation and records.** The generated constructor delegate of a positional record also
  sets every init-only property, so one the JSON leaves out arrives as null, not as its initializer's value
  (`AppConfig.Machines` / `FolderMappings` coalesce null in their `init`). Removing a property from a record's
  `JsonTypeInfo` in a modifier unbinds the constructor ("Each parameter in the deserialization constructor … must
  bind"), and a property without a setter is still read through that delegate: `WireOmissions` switches the property
  off instead (`ShouldSerialize` false, a converter that skips the value).
- `TreatWarningsAsErrors` is on for every project; MAUI XAML uses the SourceGen inflator.
- **Core, Persistence and UI tests on Linux and macOS:** tests whose data uses Windows paths such as
  `D:\Projects\site` fail there (session files, transcripts, recent sessions, card rows, session search, the 0.8.0
  config reader: 40 of Core's 616, 2 of Persistence's 91, 12 of the UI's 267). They carry
  `[Trait("Paths", "Windows")]`; CI runs everything on Windows and `--filter "Paths!=Windows"` for these three
  projects on Linux and macOS. Making their data OS-neutral would let them run everywhere. A new test with Windows
  paths in its data needs the trait too.
- **Unix domain socket paths** may have 104 characters at most on macOS, and its temp folder is long;
  `TempDir` keeps its folder name short (`att-` + 12 hex digits).
- **Setting a Windows user variable blocks.** `Environment.SetEnvironmentVariable(…, User)` broadcasts
  WM_SETTINGCHANGE to every top-level window and waits; on the UI thread the settings froze for seconds, showed the old
  freeze state and took the next click on it as a second freeze. Freezes are written off the UI thread, and the page
  shows the applied state at once, kept over scans that race the write (`VersionsSnapshot.WithFreezes`).
- **Claude Code's `autoUpdates: false`** in `~/.claude.json` does not stop a native install: the native installer writes
  it together with `autoUpdatesProtectedForNative: true` to turn the old npm updater off. Only `DISABLE_AUTOUPDATER`
  (or `DISABLE_UPDATES`, which also blocks `claude install`) stops it.
- **Codex's app-server daemon updates itself** (`~/.codex/packages/app-server-daemon`, hourly on the latest channel)
  even when the CLI comes from npm and never does; its own settings switch it off.
- **The Antigravity CLI's install script refuses to reinstall** and has no version parameter; its update manifest names
  the latest build only, and its updater writes into the folder its executable lives in, a package manager's copy too.
- **A Windows Terminal process owns several windows**: a tool that drives them must pick one by its exact title.
- **MAUI 10 pads layouts by the safe area** (`SafeAreaEdges` Container for every Layout), and a Mac Catalyst window with
  a hidden title bar counts the window-control strip at its top as unsafe: the card's root grid was pushed down under
  an empty strip with the traffic lights. Styles.xaml sets SafeAreaEdges None for every Layout; a layout with an
  explicit Style does not get that implicit one. The page pads too: `CardPage` left a band of about 30 pt above the
  card (the height correction learnt 40) until it got `SafeAreaEdges="None"` itself.
- **HorizontalStackLayout measures every child with unlimited width** and Grid measures Auto columns the same way, so a
  label there never truncates, whatever its LineBreakMode: it runs under its neighbours. Labels that must end in "…"
  sit in a star column, a `ShrinkRow`, or carry a MaximumWidthRequest (iOS clamps the measure with it).
- **WinUI has no middle ellipsis.** `LineBreakMode.MiddleTruncation` becomes an end ellipsis, so paths lost the
  folder's name (W1). The Windows client fits such a TextBlock with `controls:Ellipsis.Middle` (Common\Text's
  MiddleEllipsis); the MAUI Windows head did it with `MiddleEllipsisLabels`, which fitted a label's TextBlock text to the width MAUI gave
  the label (`Label.Width`; the TextBlock's ActualWidth is its current text's width, which shrank the text at every fit),
  measured by a TextBlock in the same font; the label's Text stays whole. Text and font changes are followed on the
  TextBlock (property callbacks): mapper entries appended for `Text` were dropped when MAUI Controls replaced its own
  Text mapping, so a label whose text changed later (the launch line after pinning) kept the end ellipsis.
- **TCC Automation, ad-hoc signatures and SSH (macOS).** Verified on a Mac (macOS 26.6). macOS stores "may control Terminal" with the designated requirement of the
  signature it was granted to; an ad-hoc signature's requirement is its cdhash, so every new build asked again (System
  Settings still lists the app, but the entry no longer matches). Not reliable either way: on 2026-11-30 (macOS 26.6.2)
  an ad-hoc update was let through without a question while TCC still held the old build's cdhash requirement, so the
  docs say "may ask again". TCC charges a process to its
  responsible process: the app run straight from a shell in Terminal counts as Terminal (Terminal does not disclaim its
  children), so deploy-macos.sh starts `--request-automation` with `open`, never as `"<app>/Contents/MacOS/agents-tray"`.
  AEDeterminePermissionToAutomateTarget returns -600 for a target that is not running and -1744 when it would have to
  ask; osascript reports a refusal as `(-1743)`. Over SSH the login keychain belongs to another security session ("User
  interaction is not allowed" for import, key use and unlock), trust settings need a GUI authorization, and a question
  appears on a screen nobody may watch: deploy-macos.sh then creates no identity and asks nothing (an identity made earlier
  is still used; when its key cannot be reached it signs ad hoc). With the screen locked, codesign in Terminal waits for
  a keychain dialog nobody can answer: the install hangs until someone unlocks the Mac.
- **The key of an imported PKCS#12 (macOS).** `security import` names it "Imported Private Key" whatever the bag's
  friendly name (only the certificate gets that name), with the public key's hash as its label attribute; `-T
  /usr/bin/codesign` puts codesign into its access list, and on macOS 26 it gets no partition list, so codesign uses it
  without asking (tried over SSH, where a prompt cannot appear). `set-key-partition-list -l "<identity>"` finds nothing
  ("SecItemCopyMatching: The specified item could not be found"), `-a` takes no hash, and `-l "Imported Private Key"`
  would change every key imported that way; the installer sets no partition list.
  `security find-certificate -c` matches part of a name (`-c "Apple Root CA"` also finds "Apple Root CA - G3"), so the
  script compares the exact label. A PKCS#12 from OpenSSL 3 (AES, PBKDF2) is refused by some `security import`
  versions; `/usr/bin/openssl` is LibreSSL, whose defaults (3DES, RC2-40, SHA-1 MAC) it reads. `codesign --force`
  drops the old signature's entitlements: the installed app has none, which is fine without the hardened runtime.
- **.NET's console on macOS and Linux** sends the terminal's keypad_xmit (`ESC[?1h ESC=`, from terminfo) before its
  first write and never takes it back: installer lines printed by the CLI started with it. The CLI's printing commands
  write to the raw descriptors (`PlainConsole`); `run` and `switch` keep System.Console.
- **LaunchServices right after an app's exit (macOS).** `open "<app>"` just after `open -n -W` returned (or after
  `--exit`) can be handed to the exiting instance: `_LSOpenURLsWithCompletionHandler() failed with error -600` and no
  app runs. deploy-macos.sh waits until no process runs the app's executable, then opens it and checks that it runs, five
  tries.
- **`NSApp.terminate` from a main-actor task hangs (Swift client).** `--exit` and `--screenshots` quit from inside a
  `Task` on the main actor, and termination waited for that actor's queue: the app never ended. It quits through
  `perform(#selector(NSApplication.terminate(_:)), with: nil, afterDelay: 0)` (`AppDelegate.quitSoon`).
- **SwiftUI in a window that is not drawn** (the hidden card, a locked screen) may hold back its view updates, so a
  control's registry entry lagged behind the model. The test engine lays out every listed window before it reads the
  registry.
- **A control registers again only when its snapshot changes** (`ControlModifier`: id, texts, enabled, state, model, a
  select's options; closures are not compared). A select whose options came in later kept offering the old list until
  the options joined the snapshot: whatever the engine reads must be in it.
- **"Click wallpaper to reveal desktop" (macOS 14+, on by default)** sweeps windows past the screen's edges, and a window
  with the `Transient` collection behaviour ("hidden by Exposé") stays swept: the click that hid the card left it there,
  and the next show opened it above the menu bar. The move is the window server's alone: AppKit's frame, `app-*.log` and
  System Events (which asks the app) all still said "under the icon", so no move notification came either. Only
  `CGWindowListCopyWindowInfo` (e.g. through `osascript -l JavaScript`) showed it. The card is `Stationary` ("unaffected
  by Exposé") instead.

- **Mutagen starts a daemon from any command** when none answers, with that command's environment, unless
  `MUTAGEN_DISABLE_AUTOSTART=1`; and every `sync create` reads `~/.mutagen.yml` unless `--no-global-configuration`. The
  tray sets both, so its daemon is always the backend's child with the tray's variables.
- **`--ignore-vcs` skips `.git` folders, not `.git` files**: a submodule's or a worktree's `.git` file was copied to the
  server, and git there then failed on everything ("not a git repository"). The pattern `.git` is always first.
- **Git's ignored paths are not git's rules**: `ls-files --ignored` names what is ignored now (and whole folders whose files
  happen to be ignored); a build folder or a `.env` made later would be copied. The mappings give Mutagen git's rules,
  translated (a subfolder's `.gitignore` anchored there), and show the paths only in the review.
- **Mutagen copies Windows' files 0600 without the executable bit**; git on the server then lists every executable script
  as changed. The server's copy gives git's 100755 files their bit after each exchange; Mutagen keeps a bit set there.
- **Git for Windows checks out CRLF by default** (`core.autocrlf=true` in its system configuration): most Windows
  repositories ask decision 19's question. The server's git with `core.autocrlf=true` reads them as clean.
- **Git Bash converts arguments that start with `/`** (`--ignore /bin/` became `C:/Program Files/Git/usr/bin/`) when it runs
  a Windows program: measuring Mutagen from Git Bash needs `MSYS_NO_PATHCONV=1`. The product passes its arguments directly.
- **A named pipe lingers after its server in the same process**: a test that starts a backend again on the same instance
  folder could not listen ("access denied"); the folder tests give the second backend another channel.
- **`claude setup-token` ends as soon as it printed the token**, and the token is shown once. Windows Terminal's default
  `closeOnExit` closes a tab whose command ended with 0, and a Linux terminal emulator closes with its command, so a
  window running Claude directly took the token away before it could be read (0.11.1 and earlier, Windows and Linux).
  The CLI's `setup-token` runs it and waits for Enter; a server's goes through the CLI's `ssh --keep` on Linux as on
  Windows. macOS' Terminal keeps the window itself.

## Testing and verification

```powershell
dotnet test backend\tests\AgentsTray.Domain.Tests
dotnet test backend\tests\AgentsTray.Core.Tests --collect:"XPlat Code Coverage"
dotnet test backend\tests\AgentsTray.Persistence.Tests
dotnet test backend\tests\AgentsTray.Backend.Tests
dotnet test common\AgentsTray.Protocol.Tests
dotnet test frontend\windows\tests\AgentsTray.WinUI.Tests -p:Platform=x64
dotnet test frontend\maui\tests\AgentsTray.UI.Tests
dotnet test backend\tests\AgentsTray.Cli.Tests
dotnet test frontend\maui\tests\AgentsTray.TestEngine.Tests
dotnet test e2e\sandbox\AgentsTray.Sandbox.Tests
dotnet test backend\tests\AgentsTray.Cli.IntegrationTests   # needs Docker with Linux containers
dotnet test backend\tests\AgentsTray.Remote.IntegrationTests   # needs Docker with Linux containers and OpenSSH's client;
                                                             # publishes and packs the linux-x64 server part once (or
                                                             # AGENTS_TRAY_SERVER_PACKAGES=<folder of the archives>);
                                                             # relay on 4 images, setup on 5 + the cases, R4's flow
                                                             # (RemoteAgentsTests, ~6 min), R5's sessions on
                                                             # ubuntu:22.04 and 26.04 (RemoteSessionsTests, Windows
                                                             # only: a pseudo console; ~2 min each), R6's folders on
                                                             # debian:12-slim and ubuntu:26.04 (FolderSyncTests, Windows
                                                             # only; ~4 min each; Mutagen's archive from
                                                             # AGENTS_TRAY_MUTAGEN_ARCHIVES, else downloaded), ~65 min;
                                                             # AGENTS_TRAY_TEST_AGENTS=1 adds the vendors' installers
                                                             # (1.1 GB of downloads, ~8 min more)
cd e2e; pnpm install; pnpm test                             # end-to-end: builds the test build, runs the specs
pnpm exec playwright test specs/harness/remote-server.spec.ts   # the remote stand-ins through the backend's API
dotnet build frontend\windows\src\AgentsTray.WinUI -p:Platform=x64   # the Windows client (no workload)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\install.ps1 -Target <scratch> -NoStatusLine -NoStart
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\deploy.ps1 -Uninstall -Target <scratch>
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\package-windows.ps1 -OutDir <scratch>   # Windows archive
bash scripts/package-linux.sh /c/<scratch> x64                                              # Linux archive (any OS)
bash scripts/package-linux-server.sh /c/<scratch> x64                                       # the server part (any OS;
                                                             # the publish and package scripts call it for x64 and arm64)
agents-tray --show                                           # open the card of the running app
agents-tray --screenshots docs\screenshots                   # regenerate the Windows README images; the macOS app's
                                                             # run into a scratch folder, its card-*.png kept as
                                                             # macos-card-*.png
                                                             # (macos-remote-*.png: a selection, named as written)
```

```bash
# the Linux client, in frontend/linux (any OS; the setup in frontend/linux/README.md, CI's in ci.yml)
.venv/bin/python -m pytest                   # unit tests; GTK ones skip without gi, the instance's on Windows
.venv/bin/python -m pyright                  # strict
.venv/bin/python -m ruff check && .venv/bin/python -m ruff format --check
# on Linux, from source: AGENTS_TRAY_BIN = a folder with agents-tray-cli and agents-tray-backend
AGENTS_TRAY_BIN=<bin> PYTHONPATH=src python3 -m agents_tray
bash scripts/stage-linux-client.sh --test-engine <folder>   # the client with its e2e engine (build-app.mjs does this)
```

```bash
# macOS, in Terminal on the Mac
swift test --package-path frontend/macos                  # the Swift client's tests
bash frontend/macos/scripts/build-app.sh <folder> debug   # Agents Tray.app with its helpers (AGENTS_TRAY_TEST_BUILD=1: the e2e build)
open -n -W "/Applications/Agents Tray.app" --args --request-automation   # the Terminal question; answers in app-*.log
codesign -d -r- "/Applications/Agents Tray.app"          # identifier + certificate leaf = H"…" (ad hoc: cdhash H"…")
security find-identity -v -p codesigning                 # "Agents Tray Local Signing" listed = valid
tccutil reset AppleEvents app.agentstray.tray            # forget the grant, to see the question again
```

- The LazyVim plugin needs no build: `nvim --headless --clean -l tests/run.lua` in `plugins/nvim` runs its tests (Neovim
  0.10+; `sh scripts/ci-linux.sh` downloads one on Linux); the backend's publish carries its `plugin/ lua/ doc/ VERSION`
  as `plugins/agents-tray-launcher.nvim/`.
- The IDE plugins: `npm ci && npm test && npm run test:integration && npm run package` in `plugins/vscode` (Node 22+;
  the integration tests download VS Code into `.vscode-test/`), `./gradlew test buildPlugin` in `plugins/jetbrains` (a
  JDK 17+ as `JAVA_HOME` runs Gradle, a JetBrains IDE's own jbr does; it compiles with JDK 21, installed or downloaded,
  and downloads the IDE platform, about 1 GB, into `~/.gradle` once). `scripts/build-ide-plugins.ps1` / `.sh` build both
  before the backend's publish, which carries the packages (`plugins/` beside the backend; the macOS bundle:
  `Contents/Resources/plugins`). A change of a plugin raises its version and `IdeHelpers.Version` together (a Core
  test compares them); installed older plugins then count as outdated and the Method page offers to update them.
- The remote screens by hand (`docs/testing/windows/12-remote-agents.md`): a test build (`-p:TestEngine=true`) with
  `AGENTS_TRAY_SANDBOX` (its own home and data folder), `AGENTS_TRAY_SERVER_PACKAGES` and `AGENTS_TRAY_MUTAGEN_ARCHIVES`,
  the launch method **Console window** (Windows Terminal starts its tabs outside the sandbox), and a throwaway sudo login
  on the server. A server's session gets a row only once its agent has written a transcript: an agent on its sign-in or
  first-run screen has none, here as on this computer.
- The Linux client's remote screens (`docs/testing/linux/12-remote-agents.md`): a test build staged by
  `e2e/scripts/build-app.mjs` and started in the harness's sandbox (`test.use({ remote: true })` for the fake server; for
  a real one the sandbox's own home, `AGENTS_TRAY_SERVER_PACKAGES` and `AGENTS_TRAY_MUTAGEN_ARCHIVES` in the app's
  environment, and a terminal app set that runs its command with the caller's environment, Ptyxis on Ubuntu: the
  sandbox's xdg-terminal-exec only records it). This computer can be the server through `localhost`; SSH dropped on the
  loopback makes it unreachable for the tray only, with `iptables` and `ip6tables` both (`localhost` is `::1` too).
- Setting a server up from a Debug run (the IDE, `dotnet run`, a clone's build, a debug macOS bundle): the backend has
  no `server/` beside it, so `machines.setUp` fails before any step (`machines.update` after its probe step) with
  `archiveMissing` (step `upload`; the detail names the archive the server's architecture needs, e.g.
  `…/server/agents-tray-server-*-linux-arm64.tar.gz`). Build the archives from the same checkout and name their
  folder for the backend: `bash scripts/package-linux-server.sh <folder> x64` (and `arm64`), then
  `AGENTS_TRAY_SERVER_PACKAGES=<folder>` in the environment of the client or the backend (a client passes its
  environment to the backend it starts; a backend already running keeps its own: exit it first). The archive's build
  string must be the backend's: a Debug backend and the script both take the SDK's `<Version>+<commit>` of the same
  checkout; a macOS bundle's backend has build-app.sh's, so set `AGENTS_TRAY_BUILD` to the bundle's `AgentsTrayBuild`
  (Info.plist) for the script, or setup's check fails with `buildMismatch`.
- Folder mappings from a Debug run or in tests: Mutagen is downloaded (102 MB) into `<data>/mutagen` on the first mapping;
  `AGENTS_TRAY_MUTAGEN_ARCHIVES=<folder>` names a folder holding the pinned archive (`mutagen_<os>_<arch>_v0.18.1.tar.gz`,
  the release's own file; its SHA-256 is checked all the same) instead. On Windows the CLI's build puts `mutagen-ssh\ssh.exe`
  and `scp.exe` beside it (and so beside every project that references it): Mutagen's ssh. A backend's daemon runs only
  while it has a mapping, under its own data folder; `mutagen` commands of a person's own never see it.
- Unit tests that run real processes give them generous limits (30 s), not tight upper bounds: a busy machine can take
  seconds to start a process or report its exit; a test that needs a time window uses a fake TimeProvider.
- Remote agents in the e2e harness (docs/testing/harness/remote.md): `test.use({ remote: true })` puts the ssh,
  ssh-keygen and Mutagen stand-ins and the server part's archives into the sandbox; the `server` fixture is a fake server
  (a scenario the stand-ins follow), `backend` the sandbox's backend alone as a JSON-RPC client. The server's part is
  the real agents-tray-server of the test build on macOS and Linux and played on Windows.
- The remote screens' specs (docs/testing/harness/remote.md, The screens' specs): `specs/12-remote-agents/` (REM-01 …
  REM-25 of the plans), page objects `pages/machines/`, `pages/folders/`, `pages/settings/machines-page.ts`; the `api`
  fixture is the app's own backend as a second client (a server added, a folder mapped where the window is not the
  case). On Windows the tests of a server's sign-in, installs and freeze skip (the played backend has none); a client's
  ids and values the specs read are listed there under "What a client must expose".
- Changing the settings schema (an entity or its configuration): add a migration and raise
  `AppDatabase.SchemaVersion` to the number of migrations; tests fail on each step left out
  (`Every_model_change_has_a_migration`, `The_schema_version_counts_the_migrations_and_is_kept_in_the_file`).
  dotnet-ef is a local tool (`dotnet-tools.json`):

  ```powershell
  dotnet tool restore
  dotnet ef migrations add <Name> --project backend/src/AgentsTray.Persistence --startup-project backend/src/AgentsTray.Persistence --output-dir Migrations
  ```

- Reading the settings database: `sqlite3 <data>/agents-tray.db` (macOS has it; `winget install SQLite.SQLite`,
  `apt install sqlite3`); quit the app before editing rows.
- Manual test plans, one per OS, for a person or an agent with computer use: `docs/testing/` (`windows/`, `macos/`,
  `linux/`; case format and run rules in its README). A feature change updates its cases in all three plans.
- The macOS client builds only on a Mac (Swift, AppKit).
  The Linux client's plain modules are tested on any OS, but its GTK parts run only on Linux with the client's packages
  and a StatusNotifierItem host (run on Ubuntu 26.04, GNOME on Wayland, with its AppIndicator extension).
- Status line by hand: pipe a JSON with `session_id` into `agents-tray-cli statusline`; the record
  appears in `status/`. For Antigravity pipe the documented example payload (with `conversation_id`
  and `cwd`) into `agents-tray-cli statusline --agent antigravity`; it lands in `antigravity/`. Both
  print nothing and always exit 0.
- Tests that drive the desktop (mouse, focus, full-screen screenshots) interfere with whoever is
  using the machine; ask first and capture only the card's region. `--screenshots` (the MAUI client) keeps the window
  off-screen but takes the focus for a few seconds.
- Test data uses neutral names and paths (`C:\Users\user`, `/home/user`, `D:\Projects\site`, made-up
  session ids); keep personal names, machine names and real ids out of the repository.

## Conventions

- Commit only when asked; no AI attribution lines.
- Ask before changing system or Claude Code settings beyond the status line (autostart, tray promotion).
- Keep `README.md` and this file in step with the code.
- In Core a feature lives in `Services\<Feature>\`: the service and its interface at the top, `Abstractions\` for the
  part an agent implements, `Models\` for records, enums and exceptions, `Helpers\` for static helpers, a folder per
  group of the rest (`Scan\`, `Plans\`, `Terminals\`, an agent's folder…); what is not a feature (platform, paths,
  IO, processes, instance, logging) stays at Core's top, and what only one head or only the UI uses lives there
  (`AutomationRequest` in the Mac head, `CardDirection` in the UI). The app's texts are the UI's (`UI\Resources\`),
  not Core's: Core returns values and kinds, the UI words them. A feature's tests are in
  `backend\tests\AgentsTray.Core.Tests\Services\<Feature>\`, the rest mirror Core's top folders.
- In the UI a window, or a layer that several windows share, is a component in `Components\<Component>\`: its XAML
  views at the top, `ViewModels\` for the view models and the items their lists bind to, `Models\` for records and
  enums, `Helpers\` for static builders (plain .NET, unit-tested); what the components share is in `Common\`
  (controls, shell, platform interface, hosting, demo data, text helpers), the look in `Design\`, the texts and
  styles in `Resources\`. XAML refers to each namespace with one prefix everywhere (`card`, `cardvm`, `cardmodels`,
  `history`, `historyvm`, `settingsvm`, `rows`, `editors`, `tips`, `tipmodels`, `menus`, `controls`, `design`,
  `resources`). The UI's tests mirror its folders.
- In the backend a feature lives in a folder of `AgentsTray.Backend` named after it (`Subscriptions\`, `Sessions\`,
  `Launch\`, `Folders\`, `Machines\`…): its API class, the server's part of it (`ServerMachine<Feature>`) and what
  only it uses. What a machine does for a backend, on this computer or on a server, is `AgentsTray.MachineHost`'s:
  the contract at its top, this machine's side in `Local\`. A call of the contract names no machine; a new one is
  added to the interface, to `Local\`, to `MachineProtocol` with its endpoint class in `Rpc\Endpoints\` and to
  `Remote\`, and to `docs/protocol/relay.md`.
- A JSON-RPC method of a server is a class, one a method (`IRpcEndpoint` in `AgentsTray.Protocol`: the method's
  name and what answers it; `RpcEndpoint<TResult>` writes a result as its declared type, `RpcEndpoint` answers
  null). It sits in its feature's `Endpoints\` folder, is named after the protocol's constant
  (`BackendProtocol.SubscriptionsRename` → `SubscriptionsRenameEndpoint`; a machine's with the `Machine` prefix),
  takes what it calls through its constructor, reads its parameters by name and makes one call. Nothing lists
  the classes: `AddRpcEndpoints(assembly)` finds them by reflection, and `RpcEndpoints` refuses two of one name
  at the start. A new client method: the constant, the API's method, its endpoint class, the client's call, and
  `docs/protocol`.
- One top-level type per file, named after it (a private nested type stays in its owner); the namespace follows the
  folder (`AgentsTray.Core.Services.Launch.Terminals` for `backend\src\AgentsTray.Core\Services\Launch\Terminals\`, the
  Windows client's root namespace being `AgentsTray.WinUI`).
- The Linux client (`frontend/linux`, Python) has conventions of its own, in `frontend/linux/README.md`: port, don't
  redesign (each module names the C# file it comes from and keeps its behaviour, numbers and test cases); Python's
  spelling of the C# names; immutable data (frozen dataclasses, `dataclasses.replace`); pyright strict; no gi below
  `ui/`, `tray/`, `platform/` and `app.py`; asyncio on GLib's main loop, work started through `presentation.tasks.spawn`;
  `protocol/models/` and `api.py` follow `docs/protocol`, `strings_*.py` the UI's `Strings*.resx` keys.
- The protocol: a change to a method, a type or a JSON rule updates the C# side, `docs/protocol` and the macOS and
  Linux clients (their models, their fixtures) in the same change (`docs/protocol/README.md`, Changing the protocol).
- Member order in a type: properties first, then the fields (constants and static fields with them), then the
  constructors, the finalizer / `Dispose`, then the methods and the rest; within a group the written order stays. Files
  are brought to this order when they are touched.
- Core reads the machine through `Machine.Current` wherever an environment variable cannot redirect the read: a known
  folder (`GetFolderPath`), the registry, a URL written into the code, an absolute program path, the process list. A
  new read of that kind goes through `Machine`, or the end-to-end sandbox leaks onto the real machine.
- A control a test or the journal needs carries an `AutomationId` by the rules in `docs/testing/harness/ui-ids.md`
  (role in kebab-case, a row's domain key after `:`, never translated text or an index); renaming one changes the
  specs in the same commit.
- Before a release tag, add the version's section to `CHANGELOG.md` (what changed, for users); the release shows it.
