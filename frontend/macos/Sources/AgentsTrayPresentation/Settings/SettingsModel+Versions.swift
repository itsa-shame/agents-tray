import AgentsTrayProtocol
import Foundation

/// The Installations page: an agent's installs (the tray's radio drafts which one it runs), switching one to another
/// version, installing an agent without installs, removing an install, and freezing the agent's own updates (drafted).
/// Plans, feeds and install methods are asked of the backend once each and kept.
extension SettingsModel {
    private static let rescanEvery: TimeInterval = 5
    private static let retryFeedAfter: TimeInterval = 60

    public var versionAgentOptions: [(agent: AgentKind, text: String)] {
        Self.agentOrder.map { agent in
            (agent, snapshot.of(agent).isEmpty ? "\(agent.displayName) (\(texts.notInstalledMark))" : agent.displayName)
        }
    }

    public var shownVersionAgent: AgentKind {
        if let versionAgent { return versionAgent }
        let found = foundVersionAgents
        if let config, found.contains(config.defaultAgent) { return config.defaultAgent }
        return found.first ?? .claude
    }

    var foundVersionAgents: [AgentKind] {
        Self.agentOrder.filter { !snapshot.of($0).isEmpty || installed.contains($0) }
    }

    var foundOrAllAgents: [AgentKind] {
        let found = foundVersionAgents
        return found.isEmpty ? Self.agentOrder : found
    }

    public func chooseVersionAgent(_ agent: AgentKind) {
        versionAgent = agent
        switchInstall = nil
        targetVersion = nil
        installMethod = nil
        updateVersions()
        ensureFeed(agent, refresh: false)
    }

    /// The tray's radio: drafts the install the tray runs.
    public func chooseInstall(_ executable: String) {
        let agent = shownVersionAgent
        let installs = snapshot.of(agent)
        let saved = config.map { installs.chosen($0) } ?? installs.defaultInstall
        switchInstall = executable
        change { draft in
            var choices = draft.versions ?? VersionChoices()
            choices = saved.map { AgentInstalls.samePath($0.executable, executable) } == true
                ? choices.withoutInstall(agent) : choices.withInstall(agent, executable)
            return draft.with(versions: .some(choices.isEmpty ? nil : choices))
        }
    }

    public func selectInstall(_ executable: String) {
        switchInstall = executable
        targetVersion = nil
        updateVersions()
    }

    public func chooseTarget(_ version: String) {
        targetVersion = version
        updateVersions()
    }

    public func chooseInstallMethod(_ method: InstallMethod) {
        installMethod = method
        updateVersions()
    }

    public func rescan() {
        plans = [:]
        refreshVersions(force: true)
    }

    public func switchVersion() {
        guard let install = versions.selected, let target = versions.target, versions.canSwitch else { return }
        Task { await switchTo(install, target) }
    }

    public func installAgent() {
        guard let method = versions.installMethod, versions.canInstall else { return }
        let agent = shownVersionAgent
        Task { await tell { try await self.api.launch.install(agent: agent, method: method) } }
    }

    public func uninstall() {
        guard let install = versions.selected, versions.canUninstall, let actions else { return }
        let name = install.agent.displayName
        Task {
            guard await actions.confirm(Texts.format(texts.uninstallTitle, name),
                                        Texts.format(texts.uninstallText, name, install.executable),
                                        accept: texts.uninstallConfirm, cancel: texts.cancel)
            else { return }
            await tell { try await self.api.launch.uninstall(install: install) }
        }
    }

    public func toggleFreeze() {
        let agent = shownVersionAgent
        guard versions.canFreeze else { return }
        let next = !versions.freezeChecked
        change { draft in
            var choices = draft.versions ?? VersionChoices()
            choices = next == snapshot.freeze(agent).isFrozen ? choices.withoutFreeze(agent) : choices.withFreeze(agent, next)
            return draft.with(versions: .some(choices.isEmpty ? nil : choices))
        }
    }

    public func switchBack() {
        guard let tray = versions.tray, let pinned = config?.versions[shownVersionAgent]?.pinned, versions.canSwitchBack
        else { return }
        Task { await switchTo(tray, pinned) }
    }

    public func keepVersion() {
        guard let version = versions.tray?.version else { return }
        pinVersion(shownVersionAgent, version)
    }

    func refreshVersions(force: Bool) {
        if !scanning && (force || Date().timeIntervalSince(scannedAt) > Self.rescanEvery) {
            Task { await scanVersions() }
        }
        for agent in Self.agentOrder { _ = methodsOf(agent) }
        ensureFeed(shownVersionAgent, refresh: force)
    }

    func rescanVersionsNow() {
        if scanning {
            rescanPending = true
            return
        }
        Task { await scanVersions() }
    }

    func forgetVersionPicks() {
        plans = [:]
        switchInstall = nil
        targetVersion = nil
        installMethod = nil
    }

    func applyFreezes(_ choices: VersionChoices) async {
        let freezes = choices.freezes ?? [:]
        freezesInFlight = freezes
        snapshot = snapshot.withFreezes(freezes)
        updateVersions()
        for (agent, frozen) in freezes {
            do {
                let installs = try await api.installations.setFreeze(agent: agent, frozen: frozen)
                let tray = config.flatMap { installs.chosen($0) } ?? installs.defaultInstall
                let state = frozen ? "frozen at " + (tray?.version ?? "?") : "thawed"
                ClientLog.shared.information("versions: " + agent.rawValue + " updates " + state)
                savePref(agent) { AgentVersionPref(install: $0.install, pinned: frozen ? tray?.version : nil) }
            } catch {
                await actions?.alert(texts.actionError, error.localizedDescription)
            }
        }
        freezesInFlight = nil
        rescanVersionsNow()
    }

    func updateVersions() {
        let agent = shownVersionAgent
        let input = VersionsPageInput(
            agent: agent, installs: snapshot.of(agent), freeze: snapshot.freeze(agent),
            saved: config?.versions[agent] ?? AgentVersionPref(), draftInstall: draft.versions?.installOf(agent),
            draftFreeze: draft.versions?.freezeOf(agent), switchInstall: switchInstall, target: targetVersion,
            feed: feeds[agent]?.view ?? .none, plan: { [weak self] in self?.planSwitch($0, $1) }, texts: texts,
            installMethods: methodsOf(agent), installChoice: installMethod,
            installPlan: { [weak self] in self?.planInstall(agent, $0) },
            uninstallPlan: { [weak self] in self?.planUninstall($0) })
        versions = VersionsPage.build(input)
    }

    private func scanVersions() async {
        scanning = true
        if let scanned = try? await api.installations.snapshot() {
            snapshot = freezesInFlight.map { scanned.withFreezes($0) } ?? scanned
            scannedAt = Date()
            updateVersions()
        }
        scanning = false
        if rescanPending {
            rescanPending = false
            await scanVersions()
        }
    }

    private func ensureFeed(_ agent: AgentKind, refresh: Bool) {
        Task {
            var known = feeds[agent]
            if known?.view.loading == true { return }
            if known == nil, let cached = try? await api.installations.cachedFeed(agent: agent) {
                if feeds[agent] == nil {
                    known = (FeedView(feed: cached), .distantPast)
                    setFeed(agent, known!.view, at: .distantPast)
                }
            }
            let fresh = known?.view.feed?.isFresh(Date()) ?? false
            let failedLately = known?.view.error != nil
                && Date().timeIntervalSince(known?.at ?? .distantPast) < Self.retryFeedAfter
            if refresh || (!fresh && !failedLately) { await loadFeed(agent, refresh: refresh, previous: known?.view.feed) }
        }
    }

    private func loadFeed(_ agent: AgentKind, refresh: Bool, previous: AgentFeed?) async {
        setFeed(agent, FeedView(feed: previous, loading: true), at: Date())
        do {
            let feed = try await api.installations.feed(agent: agent, refresh: refresh)
            setFeed(agent, FeedView(feed: feed), at: Date())
        } catch {
            setFeed(agent, FeedView(feed: previous, error: error.localizedDescription), at: Date())
        }
    }

    private func setFeed(_ agent: AgentKind, _ view: FeedView, at: Date) {
        feeds[agent] = (view, at)
        updateVersions()
    }

    private func planSwitch(_ install: AgentInstall, _ version: String) -> SwitchPlan? {
        let api = api
        return plan("switch|\(install.executable)|\(install.version ?? "")|\(version)") {
            try await api.installations.planSwitch(install: install, version: version)
        }
    }

    private func planUninstall(_ install: AgentInstall) -> SwitchPlan? {
        let api = api
        return plan("uninstall|\(install.executable)|\(install.version ?? "")") {
            try await api.installations.planUninstall(install: install)
        }
    }

    private func planInstall(_ agent: AgentKind, _ method: InstallMethod) -> SwitchPlan? {
        let api = api
        return plan("install|\(agent.rawValue)|\(method.rawValue)") {
            try await api.installations.planInstall(agent: agent, method: method)
        }
    }

    /// A plan as known, else nil while the backend is asked (the page is built again when it answers).
    private func plan(_ key: String, _ ask: @escaping @Sendable () async throws -> SwitchPlan) -> SwitchPlan? {
        if let known = plans[key] { return known }
        if planning.insert(key).inserted {
            Task {
                let result = (try? await ask()) ?? .unsupported(SwitchPlan.Unsupported(reason: .unknownInstall))
                planning.remove(key)
                plans[key] = result
                updateVersions()
            }
        }
        return nil
    }

    private func methodsOf(_ agent: AgentKind) -> [InstallMethod]? {
        if let methods = installMethods[agent] { return methods }
        let key = "methods|\(agent.rawValue)"
        if planning.insert(key).inserted {
            let api = api
            Task {
                let methods = (try? await api.installations.installMethods(agent: agent)) ?? []
                planning.remove(key)
                installMethods[agent] = methods
                updateVersions()
            }
        }
        return nil
    }

    private func switchTo(_ install: AgentInstall, _ version: String) async {
        let started = await tell { try await self.api.launch.switch(install: install, version: version) }
        if started, config?.versions[install.agent]?.pinned != nil { pinVersion(install.agent, version) }
    }

    private func pinVersion(_ agent: AgentKind, _ version: String) {
        savePref(agent) { AgentVersionPref(install: $0.install, pinned: SemanticVersion.parse(version)?.description) }
    }

    private func savePref(_ agent: AgentKind, _ change: (AgentVersionPref) -> AgentVersionPref) {
        let pref = change(config?.versions[agent] ?? AgentVersionPref())
        let api = api
        Task {
            do {
                try await api.settings.setVersionPref(agent: agent, pref: pref)
            } catch {
                await actions?.alert(texts.actionError, error.localizedDescription)
            }
        }
    }

    /// A terminal's outcome, told when it did not start; true when it did.
    @discardableResult
    private func tell(_ request: () async throws -> LaunchOutcome) async -> Bool {
        let outcome: LaunchOutcome
        do {
            outcome = try await request()
        } catch {
            outcome = .failed(LaunchOutcome.Failed(error: error.localizedDescription))
        }
        let detail: String? = switch outcome {
        case .started: nil
        case .agentNotFound(let missing): missing.command
        case .claudeNotFound: ""
        case .folderMissing(let missing): missing.folder
        case .cliMissing(let missing): missing.path
        case .appMissing(let missing): missing.appId
        case .helperMissing(let missing): missing.name
        case .failed(let failed): failed.error
        case .folderNotMapped(let missing): missing.review.localFolder
        }
        guard let detail else { return true }
        await actions?.alert(texts.launchError, detail)
        return false
    }
}
