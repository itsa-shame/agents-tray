// The protocol's methods (docs/protocol/methods.md), kept in step with the C# API interfaces by hand.

import Foundation

/// The backend's API: one struct per area, each method one call on the channel.
public struct BackendAPI: Sendable {
    public let connection: ConnectionAPI
    public let machines: MachinesAPI
    public let sessions: SessionsAPI
    public let subscriptions: SubscriptionsAPI
    public let settings: SettingsAPI
    public let installations: InstallationsAPI
    public let launch: LaunchAPI
    /// This computer's browsers and their profiles (BrowsersAPI.swift).
    public let browsers: BrowsersAPI
    /// The folder mappings (FoldersAPI.swift).
    public let folders: FoldersAPI
    /// The shared memory's store on this computer (MemoryAPI.swift).
    public let memory: MemoryAPI
    /// The shared toolkit (ToolkitAPI.swift).
    public let toolkit: ToolkitAPI

    public init(rpc: any RpcCalling) {
        memory = MemoryAPI(rpc: rpc)
        toolkit = ToolkitAPI(rpc: rpc)
        connection = ConnectionAPI(rpc: rpc)
        machines = MachinesAPI(rpc: rpc)
        sessions = SessionsAPI(rpc: rpc)
        subscriptions = SubscriptionsAPI(rpc: rpc)
        settings = SettingsAPI(rpc: rpc)
        installations = InstallationsAPI(rpc: rpc)
        launch = LaunchAPI(rpc: rpc)
        browsers = BrowsersAPI(rpc: rpc)
        folders = FoldersAPI(rpc: rpc)
    }
}

/// AgentsToolkit.Protocol.BackendProtocol
public struct ConnectionAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// hello
    public func hello(_ hello: BackendHello) async throws -> BackendWelcome {
        try await rpc.call(BackendMethod.hello, params: hello)
    }

    /// backend.exit
    public func exit() async throws {
        try await rpc.perform(BackendMethod.exit, params: nil)
    }
}

/// AgentsToolkit.Protocol.Api.IMachinesApi
public struct MachinesAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// machines.list
    public func list() async throws -> [Machine] {
        try await rpc.call(BackendMethod.machinesList, params: nil)
    }

    /// machines.hostKey
    public func hostKey(address: String, port: Int) async throws -> HostKeyOffer {
        try await rpc.call(BackendMethod.machinesHostKey, params: MachinesHostKeyParams(address: address, port: port))
    }

    /// machines.trustHostKey
    public func trustHostKey(address: String, port: Int, fingerprint: String) async throws -> HostKeyOffer {
        try await rpc.call(BackendMethod.machinesTrustHostKey, params: MachinesTrustHostKeyParams(address: address, port: port, fingerprint: fingerprint))
    }

    /// machines.publicKeys
    public func publicKeys() async throws -> [PublicKeyFile] {
        try await rpc.call(BackendMethod.machinesPublicKeys, params: nil)
    }

    /// machines.createKey
    public func createKey() async throws -> PublicKeyFile {
        try await rpc.call(BackendMethod.machinesCreateKey, params: nil)
    }

    /// machines.probe
    public func probe(login: SetupLogin) async throws -> MachineProbe {
        try await rpc.call(BackendMethod.machinesProbe, params: MachinesProbeParams(login: login))
    }

    /// machines.setUp
    public func setUp(run: String, session: String, request: SetupRequest) async throws -> MachineRunOutcome {
        try await rpc.call(BackendMethod.machinesSetUp, params: MachinesSetUpParams(run: run, session: session, request: request))
    }

    /// machines.update
    public func update(run: String, machineId: String) async throws -> MachineRunOutcome {
        try await rpc.call(BackendMethod.machinesUpdate, params: MachinesUpdateParams(run: run, machineId: machineId))
    }

    /// machines.clean
    public func clean(run: String, machineId: String? = nil, session: String? = nil, data: CleanData) async throws -> MachineRunOutcome {
        try await rpc.call(BackendMethod.machinesClean, params: MachinesCleanParams(run: run, machineId: machineId, session: session, data: data))
    }

    /// machines.remove
    public func remove(machineId: String) async throws {
        try await rpc.perform(BackendMethod.machinesRemove, params: MachinesRemoveParams(machineId: machineId))
    }

    /// machines.rename: a stored server's name changed here; the machine as stored now.
    public func rename(machineId: String, name: String) async throws -> Machine {
        try await rpc.call(BackendMethod.machinesRename, params: MachinesRenameParams(machineId: machineId, name: name))
    }

    /// machines.cancel
    public func cancel(run: String) async throws -> Bool {
        try await rpc.call(BackendMethod.machinesCancel, params: MachinesCancelParams(run: run))
    }

    /// machines.endSession
    public func endSession(session: String) async throws {
        try await rpc.perform(BackendMethod.machinesEndSession, params: MachinesEndSessionParams(session: session))
    }
}

/// AgentsToolkit.Protocol.Api.ISessionsApi
public struct SessionsAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// sessions.scan
    public func scan(query: SessionsQuery) async throws -> SessionsSnapshot {
        try await rpc.call(BackendMethod.sessionsScan, params: SessionsScanParams(query: query))
    }

    /// sessions.history
    public func history(excludeIds: [String], max: Int) async throws -> [RecentSession] {
        try await rpc.call(BackendMethod.sessionsHistory, params: SessionsHistoryParams(excludeIds: excludeIds, max: max))
    }

    /// sessions.recentFolders
    public func recentFolders(max: Int) async throws -> [String] {
        try await rpc.call(BackendMethod.sessionsRecentFolders, params: SessionsRecentFoldersParams(max: max))
    }

    /// sessions.focus
    public func focus(machineId: String? = nil, pid: Int) async throws -> SessionFocusOutcome {
        try await rpc.call(BackendMethod.sessionsFocus, params: SessionsFocusParams(machineId: machineId, pid: pid))
    }

    /// sessions.stop
    public func stop(stop: SessionStop) async throws -> SessionStopOutcome {
        try await rpc.call(BackendMethod.sessionsStop, params: SessionsStopParams(stop: stop))
    }

    /// sessions.attach: a terminal here attached again to a server's detached session, answered as a launch (a started
    /// one names its launch, then `launch.settled` comes for it)
    public func attach(machineId: String?, pid: Int) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.sessionsAttach, params: SessionsAttachParams(machineId: machineId, pid: pid))
    }
}

/// AgentsToolkit.Protocol.Api.ISubscriptionsApi
public struct SubscriptionsAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// subscriptions.rename
    public func rename(machineId: String? = nil, id: String, name: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsRename, params: SubscriptionsRenameParams(machineId: machineId, id: id, name: name))
    }

    /// subscriptions.setDefault
    public func setDefault(machineId: String? = nil, id: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsSetDefault, params: SubscriptionsSetDefaultParams(machineId: machineId, id: id))
    }

    /// subscriptions.remove
    public func remove(machineId: String? = nil, id: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsRemove, params: SubscriptionsRemoveParams(machineId: machineId, id: id))
    }

    /// subscriptions.deleteFolder
    public func deleteFolder(machineId: String? = nil, agent: AgentKind, id: String) async throws {
        try await rpc.perform(BackendMethod.subscriptionsDeleteFolder, params: SubscriptionsDeleteFolderParams(machineId: machineId, agent: agent, id: id))
    }

    /// subscriptions.seedChoices (sharedToolkit: the new subscription is to be connected to the shared toolkit, which
    /// then brings its kinds instead of the copy)
    public func seedChoices(machineId: String? = nil, agent: AgentKind, sharedToolkit: Bool = true) async throws -> [SeedItem] {
        try await rpc.call(BackendMethod.subscriptionsSeedChoices, params: SubscriptionsSeedChoicesParams(machineId: machineId, agent: agent, sharedToolkit: sharedToolkit))
    }

    /// subscriptions.addWithFolder (sharedMemory: Connect to common memory; sharedToolkit: Connect to shared toolkit)
    public func addWithFolder(machineId: String? = nil, agent: AgentKind, name: String, items: [SeedItem], sharedMemory: Bool = true, sharedToolkit: Bool = true) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsAddWithFolder, params: SubscriptionsAddWithFolderParams(machineId: machineId, agent: agent, name: name, items: items, sharedMemory: sharedMemory, sharedToolkit: sharedToolkit))
    }

    /// subscriptions.setSharedMemory: a subscription's Connect to common memory
    public func setSharedMemory(machineId: String? = nil, id: String, connected: Bool) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsSetSharedMemory, params: SubscriptionsSetSharedMemoryParams(machineId: machineId, id: id, connected: connected))
    }

    /// subscriptions.setSharedToolkit: a subscription's box on the Toolkit page; connected while the toolkit is on,
    /// its folder joins as a merge with the choices made for its conflicts
    public func setSharedToolkit(machineId: String? = nil, id: String, connected: Bool, choices: [String: String]? = nil) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsSetSharedToolkit, params: SubscriptionsSetSharedToolkitParams(machineId: machineId, id: id, connected: connected, choices: choices))
    }

    /// subscriptions.setMaster
    public func setMaster(machineId: String? = nil, id: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsSetMaster, params: SubscriptionsSetMasterParams(machineId: machineId, id: id))
    }

    /// subscriptions.syncPreview (items nil: every item of the agent)
    public func syncPreview(machineId: String? = nil, id: String, direction: SyncDirection, items: [SeedItem]? = nil) async throws -> SyncReport {
        try await rpc.call(BackendMethod.subscriptionsSyncPreview, params: SubscriptionsSyncParams(machineId: machineId, id: id, direction: direction, items: items))
    }

    /// subscriptions.sync
    public func sync(machineId: String? = nil, id: String, direction: SyncDirection, items: [SeedItem]) async throws -> SyncReport {
        try await rpc.call(BackendMethod.subscriptionsSync, params: SubscriptionsSyncParams(machineId: machineId, id: id, direction: direction, items: items))
    }
}

/// AgentsToolkit.Protocol.Api.ISettingsApi
public struct SettingsAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// settings.apply
    public func apply(draft: SettingsDraft) async throws {
        try await rpc.perform(BackendMethod.settingsApply, params: SettingsApplyParams(draft: draft))
    }

    /// settings.setLanguage
    public func setLanguage(language: Language) async throws {
        try await rpc.perform(BackendMethod.settingsSetLanguage, params: SettingsSetLanguageParams(language: language))
    }

    /// settings.setTerminal
    public func setTerminal(terminal: TerminalTarget) async throws {
        try await rpc.perform(BackendMethod.settingsSetTerminal, params: SettingsSetTerminalParams(terminal: terminal))
    }

    /// settings.setHotkey
    public func setHotkey(action: HotkeyAction, hotkey: Hotkey?) async throws {
        try await rpc.perform(BackendMethod.settingsSetHotkey, params: SettingsSetHotkeyParams(action: action, hotkey: hotkey))
    }

    /// settings.setTileLook
    public func setTileLook(machineId: String? = nil, id: String, look: TileLook) async throws {
        try await rpc.perform(BackendMethod.settingsSetTileLook, params: SettingsSetTileLookParams(machineId: machineId, id: id, look: look))
    }

    /// settings.showAllTiles
    public func showAllTiles() async throws {
        try await rpc.perform(BackendMethod.settingsShowAllTiles, params: nil)
    }

    /// settings.setSubscriptionView
    public func setSubscriptionView(view: TileMode) async throws {
        try await rpc.perform(BackendMethod.settingsSetSubscriptionView, params: SettingsSetSubscriptionViewParams(view: view))
    }

    /// settings.pinFolder
    public func pinFolder(folder: String?) async throws {
        try await rpc.perform(BackendMethod.settingsPinFolder, params: SettingsPinFolderParams(folder: folder))
    }

    /// settings.setDefaultAgent
    public func setDefaultAgent(agent: AgentKind) async throws {
        try await rpc.perform(BackendMethod.settingsSetDefaultAgent, params: SettingsSetDefaultAgentParams(agent: agent))
    }

    /// settings.setHistoryFolders
    public func setHistoryFolders(folders: HistoryFolders) async throws {
        try await rpc.perform(BackendMethod.settingsSetHistoryFolders, params: SettingsSetHistoryFoldersParams(folders: folders))
    }

    /// settings.setHiddenFolders: the folders left out of "New agent in" as a whole, saved at once.
    public func setHiddenFolders(folders: [String]) async throws {
        try await rpc.perform(BackendMethod.settingsSetHiddenFolders, params: SettingsSetHiddenFoldersParams(folders: folders))
    }

    /// settings.togglePinnedSession
    public func togglePinnedSession(session: RecentSession) async throws {
        try await rpc.perform(BackendMethod.settingsTogglePinnedSession, params: SettingsTogglePinnedSessionParams(session: session))
    }

    /// settings.setSubscriptionConfig
    public func setSubscriptionConfig(machineId: String? = nil, agent: AgentKind, accountId: String, choice: String?) async throws {
        try await rpc.perform(BackendMethod.settingsSetSubscriptionConfig, params: SettingsSetSubscriptionConfigParams(machineId: machineId, agent: agent, accountId: accountId, choice: choice))
    }

    /// settings.setVersionPref
    public func setVersionPref(machineId: String? = nil, agent: AgentKind, pref: AgentVersionPref) async throws {
        try await rpc.perform(BackendMethod.settingsSetVersionPref, params: SettingsSetVersionPrefParams(machineId: machineId, agent: agent, pref: pref))
    }

    /// settings.setSubscriptionLaunch
    public func setSubscriptionLaunch(machineId: String? = nil, agent: AgentKind, accountId: String, appId: String?) async throws {
        try await rpc.perform(BackendMethod.settingsSetSubscriptionLaunch, params: SettingsSetSubscriptionLaunchParams(machineId: machineId, agent: agent, accountId: accountId, appId: appId))
    }

    /// settings.agentToken: the text of a saved token for the tray's MCP server, which the user copies.
    public func agentToken(id: String) async throws -> AgentTokenText {
        try await rpc.call(BackendMethod.settingsAgentToken, params: SettingsAgentTokenParams(id: id))
    }
}

/// AgentsToolkit.Protocol.Api.IInstallationsApi
public struct InstallationsAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// installations.snapshot
    public func snapshot(machineId: String? = nil) async throws -> VersionsSnapshot {
        try await rpc.call(BackendMethod.installationsSnapshot, params: MachineParams(machineId: machineId))
    }

    /// installations.scan
    public func scan(machineId: String? = nil, agent: AgentKind) async throws -> AgentInstalls {
        try await rpc.call(BackendMethod.installationsScan, params: InstallationsScanParams(machineId: machineId, agent: agent))
    }

    /// installations.cachedFeed (`machineId`: whose backend downloads it; nil = this computer, not sent)
    public func cachedFeed(machineId: String? = nil, agent: AgentKind) async throws -> AgentFeed? {
        try await rpc.call(BackendMethod.installationsCachedFeed,
                           params: InstallationsCachedFeedParams(machineId: machineId, agent: agent))
    }

    /// installations.feed (`machineId`: whose backend downloads it; nil = this computer, not sent)
    public func feed(machineId: String? = nil, agent: AgentKind, refresh: Bool) async throws -> AgentFeed {
        try await rpc.call(BackendMethod.installationsFeed,
                           params: InstallationsFeedParams(machineId: machineId, agent: agent, refresh: refresh))
    }

    /// installations.installMethods
    public func installMethods(machineId: String? = nil, agent: AgentKind) async throws -> [InstallMethod] {
        try await rpc.call(BackendMethod.installationsInstallMethods, params: InstallationsInstallMethodsParams(machineId: machineId, agent: agent))
    }

    /// installations.planInstall
    public func planInstall(machineId: String? = nil, agent: AgentKind, method: InstallMethod) async throws -> SwitchPlan {
        try await rpc.call(BackendMethod.installationsPlanInstall, params: InstallationsPlanInstallParams(machineId: machineId, agent: agent, method: method))
    }

    /// installations.planSwitch
    public func planSwitch(install: AgentInstall, version: String) async throws -> SwitchPlan {
        try await rpc.call(BackendMethod.installationsPlanSwitch, params: InstallationsPlanSwitchParams(install: install, version: version))
    }

    /// installations.planUninstall
    public func planUninstall(install: AgentInstall) async throws -> SwitchPlan {
        try await rpc.call(BackendMethod.installationsPlanUninstall, params: InstallationsPlanUninstallParams(install: install))
    }

    /// installations.setFreeze
    public func setFreeze(machineId: String? = nil, agent: AgentKind, frozen: Bool) async throws -> AgentInstalls {
        try await rpc.call(BackendMethod.installationsSetFreeze, params: InstallationsSetFreezeParams(machineId: machineId, agent: agent, frozen: frozen))
    }
}

/// AgentsToolkit.Protocol.Api.ILaunchApi
public struct LaunchAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// launch.launch
    public func launch(request: LaunchRequest) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchLaunch, params: LaunchLaunchParams(request: request))
    }

    /// launch.cancel: a waiting call by its request's callId, or a launch whose agent has not opened by its id.
    public func cancelLaunch(id: String) async throws -> Bool {
        try await rpc.call(BackendMethod.launchCancel, params: LaunchCancelParams(id: id))
    }

    /// launch.install
    public func install(machineId: String? = nil, agent: AgentKind, method: InstallMethod) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchInstall, params: LaunchInstallParams(machineId: machineId, agent: agent, method: method))
    }

    /// launch.switch
    public func `switch`(install: AgentInstall, version: String) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchSwitch, params: LaunchSwitchParams(install: install, version: version))
    }

    /// launch.uninstall
    public func uninstall(install: AgentInstall) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchUninstall, params: LaunchUninstallParams(install: install))
    }

    /// launch.openFolder
    public func openFolder(folder: String) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchOpenFolder, params: LaunchOpenFolderParams(folder: folder))
    }

    /// launch.openDataFolder
    public func openDataFolder() async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchOpenDataFolder, params: nil)
    }

    /// launch.automaticTerminal
    public func automaticTerminal() async throws -> String {
        try await rpc.call(BackendMethod.launchAutomaticTerminal, params: nil)
    }

    /// launch.apps
    public func apps(fresh: Bool) async throws -> LaunchAppsSnapshot {
        try await rpc.call(BackendMethod.launchApps, params: LaunchAppsParams(fresh: fresh))
    }

    /// launch.installHelper
    public func installHelper(appId: String) async throws -> HelperInstallOutcome {
        try await rpc.call(BackendMethod.launchInstallHelper, params: LaunchInstallHelperParams(appId: appId))
    }
}

/// A call whose only parameter names the machine (left out for this computer: `{}`).
private struct MachineParams: Encodable, Sendable {
    let machineId: String?

    enum CodingKeys: String, CodingKey {
        case machineId
    }
}

private struct MachinesHostKeyParams: Encodable, Sendable {
    let address: String
    let port: Int

    enum CodingKeys: String, CodingKey {
        case address
        case port
    }
}

private struct MachinesTrustHostKeyParams: Encodable, Sendable {
    let address: String
    let port: Int
    let fingerprint: String

    enum CodingKeys: String, CodingKey {
        case address
        case port
        case fingerprint
    }
}

private struct MachinesProbeParams: Encodable, Sendable {
    let login: SetupLogin

    enum CodingKeys: String, CodingKey {
        case login
    }
}

private struct MachinesSetUpParams: Encodable, Sendable {
    let run: String
    let session: String
    let request: SetupRequest

    enum CodingKeys: String, CodingKey {
        case run
        case session
        case request
    }
}

private struct MachinesUpdateParams: Encodable, Sendable {
    let run: String
    let machineId: String

    enum CodingKeys: String, CodingKey {
        case run
        case machineId
    }
}

/// A stored server's clean names the machine, a setup session's names the session; the other is left out.
private struct MachinesCleanParams: Encodable, Sendable {
    let run: String
    let machineId: String?
    let session: String?
    let data: CleanData

    enum CodingKeys: String, CodingKey {
        case run
        case machineId
        case session
        case data
    }
}

private struct MachinesRemoveParams: Encodable, Sendable {
    let machineId: String

    enum CodingKeys: String, CodingKey {
        case machineId
    }
}

private struct MachinesRenameParams: Encodable, Sendable {
    let machineId: String
    let name: String

    enum CodingKeys: String, CodingKey {
        case machineId
        case name
    }
}

private struct MachinesCancelParams: Encodable, Sendable {
    let run: String

    enum CodingKeys: String, CodingKey {
        case run
    }
}

private struct MachinesEndSessionParams: Encodable, Sendable {
    let session: String

    enum CodingKeys: String, CodingKey {
        case session
    }
}

private struct SessionsScanParams: Encodable, Sendable {
    let query: SessionsQuery

    enum CodingKeys: String, CodingKey {
        case query
    }
}

private struct SessionsHistoryParams: Encodable, Sendable {
    let excludeIds: [String]
    let max: Int

    enum CodingKeys: String, CodingKey {
        case excludeIds
        case max
    }
}

private struct SessionsRecentFoldersParams: Encodable, Sendable {
    let max: Int

    enum CodingKeys: String, CodingKey {
        case max
    }
}

private struct SessionsFocusParams: Encodable, Sendable {
    let machineId: String?
    let pid: Int

    enum CodingKeys: String, CodingKey {
        case machineId
        case pid
    }
}

private struct SessionsStopParams: Encodable, Sendable {
    let stop: SessionStop

    enum CodingKeys: String, CodingKey {
        case stop
    }
}

private struct SessionsAttachParams: Encodable, Sendable {
    let machineId: String?
    let pid: Int

    enum CodingKeys: String, CodingKey {
        case machineId
        case pid
    }
}

private struct SubscriptionsRenameParams: Encodable, Sendable {
    let machineId: String?
    let id: String
    let name: String

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
        case name
    }
}

private struct SubscriptionsSetDefaultParams: Encodable, Sendable {
    let machineId: String?
    let id: String

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
    }
}

private struct SubscriptionsRemoveParams: Encodable, Sendable {
    let machineId: String?
    let id: String

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
    }
}

private struct SubscriptionsDeleteFolderParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let id: String

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case id
    }
}

private struct SubscriptionsSeedChoicesParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let sharedToolkit: Bool

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case sharedToolkit
    }
}

private struct SubscriptionsSetMasterParams: Encodable, Sendable {
    let machineId: String?
    let id: String

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
    }
}

private struct SubscriptionsSyncParams: Encodable, Sendable {
    let machineId: String?
    let id: String
    let direction: SyncDirection
    let items: [SeedItem]?

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
        case direction
        case items
    }
}

private struct SubscriptionsAddWithFolderParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let name: String
    let items: [SeedItem]
    let sharedMemory: Bool
    let sharedToolkit: Bool

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case name
        case items
        case sharedMemory
        case sharedToolkit
    }
}

private struct SubscriptionsSetSharedMemoryParams: Encodable, Sendable {
    let machineId: String?
    let id: String
    let connected: Bool

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
        case connected
    }
}

private struct SubscriptionsSetSharedToolkitParams: Encodable, Sendable {
    let machineId: String?
    let id: String
    let connected: Bool
    let choices: [String: String]?

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
        case connected
        case choices
    }
}

private struct SettingsApplyParams: Encodable, Sendable {
    let draft: SettingsDraft

    enum CodingKeys: String, CodingKey {
        case draft
    }
}

private struct SettingsSetLanguageParams: Encodable, Sendable {
    let language: Language

    enum CodingKeys: String, CodingKey {
        case language
    }
}

private struct SettingsSetTerminalParams: Encodable, Sendable {
    let terminal: TerminalTarget

    enum CodingKeys: String, CodingKey {
        case terminal
    }
}

private struct SettingsSetHotkeyParams: Encodable, Sendable {
    let action: HotkeyAction
    let hotkey: Hotkey?

    enum CodingKeys: String, CodingKey {
        case action
        case hotkey
    }
}

private struct SettingsSetTileLookParams: Encodable, Sendable {
    let machineId: String?
    let id: String
    let look: TileLook

    enum CodingKeys: String, CodingKey {
        case machineId
        case id
        case look
    }
}

private struct SettingsSetSubscriptionViewParams: Encodable, Sendable {
    let view: TileMode

    enum CodingKeys: String, CodingKey {
        case view
    }
}

private struct SettingsPinFolderParams: Encodable, Sendable {
    let folder: String?

    enum CodingKeys: String, CodingKey {
        case folder
    }
}

private struct SettingsSetDefaultAgentParams: Encodable, Sendable {
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case agent
    }
}

private struct SettingsSetHiddenFoldersParams: Encodable, Sendable {
    let folders: [String]

    enum CodingKeys: String, CodingKey {
        case folders
    }
}

private struct LaunchCancelParams: Encodable, Sendable {
    let id: String

    enum CodingKeys: String, CodingKey {
        case id
    }
}

private struct SettingsSetHistoryFoldersParams: Encodable, Sendable {
    let folders: HistoryFolders

    enum CodingKeys: String, CodingKey {
        case folders
    }
}

private struct SettingsTogglePinnedSessionParams: Encodable, Sendable {
    let session: RecentSession

    enum CodingKeys: String, CodingKey {
        case session
    }
}

private struct SettingsSetSubscriptionConfigParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let accountId: String
    let choice: String?

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case accountId
        case choice
    }
}

private struct SettingsSetVersionPrefParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let pref: AgentVersionPref

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case pref
    }
}

private struct SettingsAgentTokenParams: Encodable, Sendable {
    let id: String
}

private struct SettingsSetSubscriptionLaunchParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let accountId: String
    let appId: String?

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case accountId
        case appId
    }
}

private struct LaunchAppsParams: Encodable, Sendable {
    let fresh: Bool

    enum CodingKeys: String, CodingKey {
        case fresh
    }
}

private struct LaunchInstallHelperParams: Encodable, Sendable {
    let appId: String

    enum CodingKeys: String, CodingKey {
        case appId
    }
}

private struct InstallationsScanParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
    }
}

private struct InstallationsCachedFeedParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
    }
}

private struct InstallationsFeedParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let refresh: Bool

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case refresh
    }
}

private struct InstallationsInstallMethodsParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
    }
}

private struct InstallationsPlanInstallParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let method: InstallMethod

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case method
    }
}

private struct InstallationsPlanSwitchParams: Encodable, Sendable {
    let install: AgentInstall
    let version: String

    enum CodingKeys: String, CodingKey {
        case install
        case version
    }
}

private struct InstallationsPlanUninstallParams: Encodable, Sendable {
    let install: AgentInstall

    enum CodingKeys: String, CodingKey {
        case install
    }
}

private struct InstallationsSetFreezeParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let frozen: Bool

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case frozen
    }
}

private struct LaunchLaunchParams: Encodable, Sendable {
    let request: LaunchRequest

    enum CodingKeys: String, CodingKey {
        case request
    }
}

private struct LaunchInstallParams: Encodable, Sendable {
    let machineId: String?
    let agent: AgentKind
    let method: InstallMethod

    enum CodingKeys: String, CodingKey {
        case machineId
        case agent
        case method
    }
}

private struct LaunchSwitchParams: Encodable, Sendable {
    let install: AgentInstall
    let version: String

    enum CodingKeys: String, CodingKey {
        case install
        case version
    }
}

private struct LaunchUninstallParams: Encodable, Sendable {
    let install: AgentInstall

    enum CodingKeys: String, CodingKey {
        case install
    }
}

private struct LaunchOpenFolderParams: Encodable, Sendable {
    let folder: String

    enum CodingKeys: String, CodingKey {
        case folder
    }
}

/// What the backend sends without being asked.
public enum BackendNotification: Sendable {
    case stateChanged(PublishedState)
    case scriptFailed(ScriptFailure)
    case helperSilent(HelperSilence)
    case launchSettled(LaunchSettled)
    case promptNotTyped(UntypedPrompt)
    case machinesProgress(MachineProgress)
    case machinesChanged(MachinesChange)
    case foldersChanged(FoldersChange)
    case memoryChanged(MemoryInfo)
    case toolkitChanged(ToolkitInfo)

    /// The notification a message is, read from its line; nil for a method this client does not know.
    public static func decode(method: String, line: Data, using decoder: JSONDecoder) throws -> Self? {
        switch method {
        case BackendMethod.stateChanged:
            return .stateChanged(try decoder.decode(RpcParamsEnvelope<PublishedState>.self, from: line).params)
        case BackendMethod.scriptFailed:
            return .scriptFailed(try decoder.decode(RpcParamsEnvelope<ScriptFailure>.self, from: line).params)
        case BackendMethod.helperSilent:
            return .helperSilent(try decoder.decode(RpcParamsEnvelope<HelperSilence>.self, from: line).params)
        case BackendMethod.launchSettled:
            return .launchSettled(try decoder.decode(RpcParamsEnvelope<LaunchSettled>.self, from: line).params)
        case BackendMethod.promptNotTyped:
            return .promptNotTyped(try decoder.decode(RpcParamsEnvelope<UntypedPrompt>.self, from: line).params)
        case BackendMethod.machinesProgress:
            return .machinesProgress(try decoder.decode(RpcParamsEnvelope<MachineProgress>.self, from: line).params)
        case BackendMethod.machinesChanged:
            return .machinesChanged(try decoder.decode(RpcParamsEnvelope<MachinesChange>.self, from: line).params)
        case BackendMethod.foldersChanged:
            return .foldersChanged(try decoder.decode(RpcParamsEnvelope<FoldersChange>.self, from: line).params)
        case BackendMethod.memoryChanged:
            return .memoryChanged(try decoder.decode(RpcParamsEnvelope<MemoryInfo>.self, from: line).params)
        case BackendMethod.toolkitChanged:
            return .toolkitChanged(try decoder.decode(RpcParamsEnvelope<ToolkitInfo>.self, from: line).params)
        default:
            return nil
        }
    }
}
