// The protocol's methods (docs/protocol/methods.md), kept in step with the C# API interfaces by hand.

import Foundation

/// The backend's API: one struct per area, each method one call on the channel.
public struct BackendAPI: Sendable {
    public let connection: ConnectionAPI
    public let sessions: SessionsAPI
    public let subscriptions: SubscriptionsAPI
    public let settings: SettingsAPI
    public let installations: InstallationsAPI
    public let launch: LaunchAPI

    public init(rpc: any RpcCalling) {
        connection = ConnectionAPI(rpc: rpc)
        sessions = SessionsAPI(rpc: rpc)
        subscriptions = SubscriptionsAPI(rpc: rpc)
        settings = SettingsAPI(rpc: rpc)
        installations = InstallationsAPI(rpc: rpc)
        launch = LaunchAPI(rpc: rpc)
    }
}

/// AgentsTray.Protocol.BackendProtocol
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

/// AgentsTray.Protocol.Api.ISessionsApi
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
    public func focus(pid: Int) async throws -> SessionFocusOutcome {
        try await rpc.call(BackendMethod.sessionsFocus, params: SessionsFocusParams(pid: pid))
    }

    /// sessions.stop
    public func stop(stop: SessionStop) async throws -> SessionStopOutcome {
        try await rpc.call(BackendMethod.sessionsStop, params: SessionsStopParams(stop: stop))
    }
}

/// AgentsTray.Protocol.Api.ISubscriptionsApi
public struct SubscriptionsAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// subscriptions.rename
    public func rename(id: String, name: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsRename, params: SubscriptionsRenameParams(id: id, name: name))
    }

    /// subscriptions.setDefault
    public func setDefault(id: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsSetDefault, params: SubscriptionsSetDefaultParams(id: id))
    }

    /// subscriptions.remove
    public func remove(id: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsRemove, params: SubscriptionsRemoveParams(id: id))
    }

    /// subscriptions.deleteFolder
    public func deleteFolder(agent: AgentKind, id: String) async throws {
        try await rpc.perform(BackendMethod.subscriptionsDeleteFolder, params: SubscriptionsDeleteFolderParams(agent: agent, id: id))
    }

    /// subscriptions.seedChoices
    public func seedChoices(agent: AgentKind) async throws -> [SeedItem] {
        try await rpc.call(BackendMethod.subscriptionsSeedChoices, params: SubscriptionsSeedChoicesParams(agent: agent))
    }

    /// subscriptions.addWithFolder
    public func addWithFolder(agent: AgentKind, name: String, items: [SeedItem]) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsAddWithFolder, params: SubscriptionsAddWithFolderParams(agent: agent, name: name, items: items))
    }

    /// subscriptions.addWithToken
    public func addWithToken(name: String, token: String) async throws -> AccountsChange {
        try await rpc.call(BackendMethod.subscriptionsAddWithToken, params: SubscriptionsAddWithTokenParams(name: name, token: token))
    }
}

/// AgentsTray.Protocol.Api.ISettingsApi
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
    public func setTileLook(id: String, look: TileLook) async throws {
        try await rpc.perform(BackendMethod.settingsSetTileLook, params: SettingsSetTileLookParams(id: id, look: look))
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

    /// settings.togglePinnedSession
    public func togglePinnedSession(session: RecentSession) async throws {
        try await rpc.perform(BackendMethod.settingsTogglePinnedSession, params: SettingsTogglePinnedSessionParams(session: session))
    }

    /// settings.setSubscriptionConfig
    public func setSubscriptionConfig(agent: AgentKind, accountId: String, choice: String?) async throws {
        try await rpc.perform(BackendMethod.settingsSetSubscriptionConfig, params: SettingsSetSubscriptionConfigParams(agent: agent, accountId: accountId, choice: choice))
    }

    /// settings.setVersionPref
    public func setVersionPref(agent: AgentKind, pref: AgentVersionPref) async throws {
        try await rpc.perform(BackendMethod.settingsSetVersionPref, params: SettingsSetVersionPrefParams(agent: agent, pref: pref))
    }

    /// settings.setSubscriptionLaunch
    public func setSubscriptionLaunch(agent: AgentKind, accountId: String, appId: String?) async throws {
        try await rpc.perform(BackendMethod.settingsSetSubscriptionLaunch, params: SettingsSetSubscriptionLaunchParams(agent: agent, accountId: accountId, appId: appId))
    }
}

/// AgentsTray.Protocol.Api.IInstallationsApi
public struct InstallationsAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// installations.snapshot
    public func snapshot() async throws -> VersionsSnapshot {
        try await rpc.call(BackendMethod.installationsSnapshot, params: nil)
    }

    /// installations.scan
    public func scan(agent: AgentKind) async throws -> AgentInstalls {
        try await rpc.call(BackendMethod.installationsScan, params: InstallationsScanParams(agent: agent))
    }

    /// installations.cachedFeed
    public func cachedFeed(agent: AgentKind) async throws -> AgentFeed? {
        try await rpc.call(BackendMethod.installationsCachedFeed, params: InstallationsCachedFeedParams(agent: agent))
    }

    /// installations.feed
    public func feed(agent: AgentKind, refresh: Bool) async throws -> AgentFeed {
        try await rpc.call(BackendMethod.installationsFeed, params: InstallationsFeedParams(agent: agent, refresh: refresh))
    }

    /// installations.installMethods
    public func installMethods(agent: AgentKind) async throws -> [InstallMethod] {
        try await rpc.call(BackendMethod.installationsInstallMethods, params: InstallationsInstallMethodsParams(agent: agent))
    }

    /// installations.planInstall
    public func planInstall(agent: AgentKind, method: InstallMethod) async throws -> SwitchPlan {
        try await rpc.call(BackendMethod.installationsPlanInstall, params: InstallationsPlanInstallParams(agent: agent, method: method))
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
    public func setFreeze(agent: AgentKind, frozen: Bool) async throws -> AgentInstalls {
        try await rpc.call(BackendMethod.installationsSetFreeze, params: InstallationsSetFreezeParams(agent: agent, frozen: frozen))
    }
}

/// AgentsTray.Protocol.Api.ILaunchApi
public struct LaunchAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// launch.launch
    public func launch(request: LaunchRequest) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchLaunch, params: LaunchLaunchParams(request: request))
    }

    /// launch.setupToken
    public func setupToken() async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchSetupToken, params: nil)
    }

    /// launch.install
    public func install(agent: AgentKind, method: InstallMethod) async throws -> LaunchOutcome {
        try await rpc.call(BackendMethod.launchInstall, params: LaunchInstallParams(agent: agent, method: method))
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
    let pid: Int

    enum CodingKeys: String, CodingKey {
        case pid
    }
}

private struct SessionsStopParams: Encodable, Sendable {
    let stop: SessionStop

    enum CodingKeys: String, CodingKey {
        case stop
    }
}

private struct SubscriptionsRenameParams: Encodable, Sendable {
    let id: String
    let name: String

    enum CodingKeys: String, CodingKey {
        case id
        case name
    }
}

private struct SubscriptionsSetDefaultParams: Encodable, Sendable {
    let id: String

    enum CodingKeys: String, CodingKey {
        case id
    }
}

private struct SubscriptionsRemoveParams: Encodable, Sendable {
    let id: String

    enum CodingKeys: String, CodingKey {
        case id
    }
}

private struct SubscriptionsDeleteFolderParams: Encodable, Sendable {
    let agent: AgentKind
    let id: String

    enum CodingKeys: String, CodingKey {
        case agent
        case id
    }
}

private struct SubscriptionsSeedChoicesParams: Encodable, Sendable {
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case agent
    }
}

private struct SubscriptionsAddWithFolderParams: Encodable, Sendable {
    let agent: AgentKind
    let name: String
    let items: [SeedItem]

    enum CodingKeys: String, CodingKey {
        case agent
        case name
        case items
    }
}

private struct SubscriptionsAddWithTokenParams: Encodable, Sendable {
    let name: String
    let token: String

    enum CodingKeys: String, CodingKey {
        case name
        case token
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
    let id: String
    let look: TileLook

    enum CodingKeys: String, CodingKey {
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
    let agent: AgentKind
    let accountId: String
    let choice: String?

    enum CodingKeys: String, CodingKey {
        case agent
        case accountId
        case choice
    }
}

private struct SettingsSetVersionPrefParams: Encodable, Sendable {
    let agent: AgentKind
    let pref: AgentVersionPref

    enum CodingKeys: String, CodingKey {
        case agent
        case pref
    }
}

private struct SettingsSetSubscriptionLaunchParams: Encodable, Sendable {
    let agent: AgentKind
    let accountId: String
    let appId: String?

    enum CodingKeys: String, CodingKey {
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
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case agent
    }
}

private struct InstallationsCachedFeedParams: Encodable, Sendable {
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case agent
    }
}

private struct InstallationsFeedParams: Encodable, Sendable {
    let agent: AgentKind
    let refresh: Bool

    enum CodingKeys: String, CodingKey {
        case agent
        case refresh
    }
}

private struct InstallationsInstallMethodsParams: Encodable, Sendable {
    let agent: AgentKind

    enum CodingKeys: String, CodingKey {
        case agent
    }
}

private struct InstallationsPlanInstallParams: Encodable, Sendable {
    let agent: AgentKind
    let method: InstallMethod

    enum CodingKeys: String, CodingKey {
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
    let agent: AgentKind
    let frozen: Bool

    enum CodingKeys: String, CodingKey {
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
    let agent: AgentKind
    let method: InstallMethod

    enum CodingKeys: String, CodingKey {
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
        default:
            return nil
        }
    }
}
