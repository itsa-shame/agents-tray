import AgentsToolkitProtocol
import Foundation

/// Settings › Launch › Method, laid out like Configurations: a select of the subscriptions ("All subscriptions" first),
/// then the table of the apps agents can start in (asked of the backend when the page shows) with the picked one's
/// method checked: the default for all of them, or a subscription's own ("Default (…)" follows the default). Drafted
/// like the other choices. An IDE needs the tray's plugin: "Install Plugin" installs it, and OK / Apply wait while a
/// chosen IDE lacks it (only while the draft changes the methods).
extension SettingsModel {
    /// The methods the page shows: the drafted ones, else the saved ones.
    public var shownMethods: LaunchMethods { draft.methods ?? config?.launchMethods ?? .none }

    /// The apps are not known yet: the page says it is looking.
    public var isSearchingApps: Bool { launchApps == nil }

    public var methodScopeOptions: [MethodOption] { MethodsPage.scopeOptions(tiles, texts) }

    /// The select's value: the picked subscription while it is still listed, else all of them.
    public var shownMethodScope: String {
        methodScopeOptions.contains { $0.value == methodScope } ? methodScope : MethodsPage.allScope
    }

    public var isAllMethodScope: Bool { shownMethodScope == MethodsPage.allScope }

    public var methodRows: [MethodRow] {
        guard let apps = launchApps else { return [] }
        return MethodsPage.rows(apps, shownMethods, scope: shownMethodScope, texts, installing: installingApps,
                                notes: installNotes)
    }

    /// The radio column's header: the default for all subscriptions, a subscription's own choice otherwise.
    public var methodChoiceColumn: String { isAllMethodScope ? texts.columnDefault : texts.methodColumnChosen }

    /// What the table sets, under it.
    public var methodTableHelp: String { isAllMethodScope ? texts.methodHelp : texts.methodSubscriptionsHelp }

    /// What the last installs said ("restart WebStorm…"), one line each, under the table.
    public var methodNotes: String {
        methodRows.map(\.note).filter { !$0.isEmpty }.joined(separator: "\n")
    }

    /// The chosen IDE that lacks the plugin, when one blocks saving.
    public var methodBlockedBy: LaunchApp? {
        draft.methods == nil ? nil : MethodsPage.blockedBy(launchApps, shownMethods)
    }

    public var methodBlockedText: String {
        methodBlockedBy.map { Texts.format(texts.methodSaveBlocked, texts.appName($0)) } ?? ""
    }

    /// The select: the table then shows (and sets) the default method or that subscription's own.
    public func chooseMethodScope(_ scope: String) {
        methodScope = scope
    }

    /// The page on `agent`'s subscription `accountId` (a tile's "Edit launch methods…").
    public func showMethodsOf(_ agent: AgentKind, _ accountId: String) {
        methodScope = MethodsPage.keyOf(agent, accountId)
        select(.method)
    }

    /// A row's radio: the default for all subscriptions (the system's terminal stores none), else the picked
    /// subscription's own ("Default (…)" clears it).
    public func chooseMethod(_ id: String) {
        if let subscription = MethodsPage.parseKey(shownMethodScope) {
            changeMethods(shownMethods.withSubscription(subscription.agent, subscription.accountId,
                                                        id == MethodsPage.inheritRowId ? nil : id))
        } else {
            changeMethods(shownMethods.withDefault(launchApps.map { id == $0.systemId ? nil : id } ?? id))
        }
    }

    /// The apps from the backend (`fresh`: a new scan, as when the page opens or a plugin went in). A new scan asked
    /// while an answer is on its way runs after it, so the newest answer is the one shown.
    public func refreshLaunchApps(fresh: Bool) {
        guard !loadingApps else {
            rescanApps = rescanApps || fresh
            return
        }
        loadingApps = true
        let api = api
        Task {
            if let apps = try? await api.launch.apps(fresh: fresh) { showLaunchApps(apps) }
            loadingApps = false
            if rescanApps {
                rescanApps = false
                refreshLaunchApps(fresh: true)
            }
        }
    }

    /// The card's own answer (or the page's) about the apps: the page and the blocking follow it.
    public func showLaunchApps(_ apps: LaunchAppsSnapshot) {
        guard launchApps != apps else { return }
        launchApps = apps
        onLaunchAppsChanged?(apps)
    }

    public func installHelper(_ appId: String) {
        guard !installingApps.contains(appId) else { return }
        installingApps.insert(appId)
        let api = api
        Task {
            let outcome: HelperInstallOutcome
            do {
                outcome = try await api.launch.installHelper(appId: appId)
            } catch {
                outcome = HelperInstallOutcome(state: .missing, restartNeeded: false,
                                               error: error.localizedDescription)
            }
            installingApps.remove(appId)
            let name = launchApps.map { texts.appName($0, appId) } ?? appId
            installNotes[appId] = outcome.error.map { Texts.format(texts.pluginInstallFailed, $0) }
                ?? (outcome.restartNeeded ? Texts.format(texts.pluginRestartNote, name) : "")
            refreshLaunchApps(fresh: true)
        }
    }

    /// Stop closes the agent's tab (the default).
    public var stopClosesTab: Bool { shownStopAction == .closeTab }

    /// Stop closes the whole window that holds the agent (an IDE's).
    public var stopClosesWindow: Bool { shownStopAction == .closeWindow }

    /// A radio of "When Stop ends an agent": drafted like the other choices.
    public func chooseStopAction(_ action: StopAction) {
        change { $0.with(stop: action) }
    }

    /// Agents may open sessions of other agents (docs/open-session/PLAN.md); off until ticked.
    public var agentsOpenSessions: Bool { shownAgentSessions.open }

    /// Agents may run other agents without a terminal; off until ticked.
    public var agentsRunHeadless: Bool { shownAgentSessions.headless }

    public func toggleAgentsOpenSessions() {
        let shown = shownAgentSessions
        change { $0.with(agentSessions: AgentSessions(open: !shown.open, headless: shown.headless)) }
    }

    public func toggleAgentsRunHeadless() {
        let shown = shownAgentSessions
        change { $0.with(agentSessions: AgentSessions(open: shown.open, headless: !shown.headless)) }
    }

    /// What agents may do with others as the page shows it: drafted, else saved.
    private var shownAgentSessions: AgentSessions { draft.agentSessions ?? config?.agentSessions ?? .none }

    /// The Stop setting the page shows: the drafted one, else the saved one.
    private var shownStopAction: StopAction { draft.stop ?? config?.stopAction ?? .closeTab }

    private func changeMethods(_ methods: LaunchMethods) {
        change { $0.with(methods: methods) }
    }
}
