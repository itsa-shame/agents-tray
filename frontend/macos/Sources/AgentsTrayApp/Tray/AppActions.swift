import AgentsTrayPresentation
import AgentsTrayProtocol
import AppKit

/// What the card, its menus and the tray menu do, over the backend: launches (their outcome told when the agent did not
/// start), stopping a session, the settings the card changes, the windows. Questions go through `Dialogs`.
@MainActor
final class AppActions: CardActions {
    let backend: RemoteBackend
    /// Hides the card when a window of its own takes its place (the history, the settings).
    var hideCard: (() -> Void)?
    var showSettings: ((SettingsPage?, AgentKind?) -> Void)?
    /// Opens the settings on the Method page of a subscription.
    var showMethods: ((AgentKind, String) -> Void)?
    var showHistory: (() -> Void)?
    var focusSession: ((SessionRow) async -> Bool)?
    /// The launch methods the app knows (names in the messages).
    var launchApps: (() -> LaunchAppsSnapshot?)?
    /// An agent's launch was answered as started, with its id: the card waits for `launch.settled`.
    var onLaunchStarted: ((String) -> Void)?

    init(backend: RemoteBackend) {
        self.backend = backend
    }

    var texts: Texts { Texts.for(backend.state.config.language) }

    private var config: AppConfig { backend.state.config }

    // MARK: Terminals and folders

    func newAgent(_ tile: AccountRow, folder: String?) {
        launch(tile.newAgentRequest(folder: folder ?? config.defaultFolder))
    }

    /// The agent on its default subscription, on that subscription's machine (a server's is refused there for now).
    func newAgent(folder: String?, agent: AgentKind) {
        let account = backend.state.accounts.defaultFor(agent)
        launch(LaunchRequest(folder: folder ?? config.defaultFolder, accountId: account?.id ?? AppActions.mainId(agent),
                             agent: agent, machineId: account?.machineId))
    }

    func chooseFolderAndStart(_ tile: AccountRow?) {
        Task {
            guard let folder = await Dialogs.shared.pickFolder(title: texts.chooseFolder) else { return }
            if let tile {
                newAgent(tile, folder: folder)
            } else {
                newAgent(folder: folder, agent: AgentKind.launchDefault(config.defaultAgent, installed: AgentKind.ordered))
            }
        }
    }

    /// A Claude session resumes on the default subscription when that is on the session's machine, else on that
    /// machine's main one; a Codex or Antigravity one in the folder of the subscription that holds it.
    func resume(_ recent: RecentRow) {
        let claude = backend.state.accounts.defaultFor(.claude)
        let account = recent.agent.hasFolders
            ? recent.accountId ?? AppActions.mainId(recent.agent)
            : claude.flatMap { SubscriptionKeys.sameMachine($0.machineId, recent.machineId) ? $0.id : nil }
            ?? AppActions.mainId(.claude)
        launch(LaunchRequest(folder: recent.cwd, accountId: account, resumeSessionId: recent.sessionId,
                             agent: recent.agent, machineId: recent.machineId))
    }

    /// The session's runner first (`sessions.focus`: it brings its own terminal forward where it can), else the tab is
    /// looked for here (AgentActions.FocusAsync).
    func focus(_ session: SessionRow) {
        // A server's session has no window here yet: nothing to look for (a pid here would be another process).
        guard session.isLocal else { return }
        Task {
            let handled = await runnerFocused(session.machineId, session.pid)
            var focused = handled
            if !focused { focused = await focusSession?(session) ?? false }
            ClientLog.shared.information("focus: pid \(session.pid) \(focused ? "brought forward" : "not found") "
                + "through \(handled ? "its runner" : "a window search")")
            if !focused { await Dialogs.shared.alert(texts.windowNotFound, session.title) }
        }
    }

    private func runnerFocused(_ machineId: String?, _ pid: Int) async -> Bool {
        do {
            return try await backend.api.sessions.focus(machineId: machineId, pid: pid).handled
        } catch {
            ClientLog.shared.warning("focus: the runner of pid \(pid) could not be asked: \(error.localizedDescription)")
            return false
        }
    }

    func stop(_ session: SessionRow) {
        Task {
            let texts = texts
            guard await Dialogs.shared.confirm(texts.stopTitle, Texts.format(texts.stopText, session.title),
                                               accept: texts.stopSession, cancel: texts.cancel)
            else { return }
            do {
                if case .failed(let failed) = try await backend.api.sessions.stop(stop: session.stop) {
                    await Dialogs.shared.alert(texts.actionError, failed.error)
                }
            } catch {
                ClientLog.shared.error("stop: pid \(session.pid): \(error.localizedDescription)")
                await Dialogs.shared.alert(texts.actionError, error.localizedDescription)
            }
        }
    }

    func openFolder(_ path: String) {
        run(texts.actionError) { [backend] in try await backend.api.launch.openFolder(folder: path) }
    }

    func openDataFolder() {
        run(texts.actionError) { [backend] in try await backend.api.launch.openDataFolder() }
    }

    func signIn(_ agent: AgentKind) {
        launch(LaunchRequest(folder: config.defaultFolder, accountId: AppActions.mainId(agent), agent: agent,
                             signIn: true))
    }

    func openSetupToken() {
        run(texts.launchError) { [backend] in try await backend.api.launch.setupToken() }
    }

    // MARK: Settings changed from the card

    func setSubscriptionView(_ view: TileMode) {
        change { [backend] in try await backend.api.settings.setSubscriptionView(view: view) }
    }

    func pinFolder(_ folder: String?) {
        change { [backend] in try await backend.api.settings.pinFolder(folder: folder) }
    }

    func choosePinnedFolder() {
        Task {
            if let folder = await Dialogs.shared.pickFolder(title: texts.chooseFolder) { pinFolder(folder) }
        }
    }

    func togglePinned(_ recent: RecentRow) {
        change { [backend] in try await backend.api.settings.togglePinnedSession(session: recent.session) }
    }

    func setTileLook(_ tile: AccountRow, _ look: TileLook) {
        change { [backend] in
            try await backend.api.settings.setTileLook(machineId: tile.machineId, id: tile.id, look: look)
        }
    }

    func showAllTiles() {
        change { [backend] in try await backend.api.settings.showAllTiles() }
    }

    func setTileConfig(machineId: String?, agent: AgentKind, accountId: String, choice: String?) {
        change { [backend] in
            try await backend.api.settings.setSubscriptionConfig(machineId: machineId, agent: agent,
                                                                 accountId: accountId, choice: choice)
        }
    }

    func setTileLaunch(machineId: String?, agent: AgentKind, accountId: String, appId: String?) {
        change { [backend] in
            try await backend.api.settings.setSubscriptionLaunch(machineId: machineId, agent: agent,
                                                                 accountId: accountId, appId: appId)
        }
    }

    func setLanguage(_ language: Language) {
        change { [backend] in try await backend.api.settings.setLanguage(language: language) }
    }

    func setHistoryFolders(_ folders: HistoryFolders) {
        change { [backend] in try await backend.api.settings.setHistoryFolders(folders: folders) }
    }

    func addClaude(name: String, token: String) async -> String? {
        do {
            let change = try await backend.api.subscriptions.addWithToken(name: name, token: token)
            return change.error.map(texts.errorText)
        } catch {
            ClientLog.shared.error("subscriptions: add failed: \(error.localizedDescription)")
            return error.localizedDescription
        }
    }

    // MARK: Questions

    func alert(_ title: String, _ message: String) async {
        await Dialogs.shared.alert(title, message)
    }

    func confirm(_ title: String, _ message: String, accept: String, cancel: String) async -> Bool {
        await Dialogs.shared.confirm(title, message, accept: accept, cancel: cancel)
    }

    func choose(_ title: String, _ message: String, buttons: [String], cancel: String) async -> String? {
        await Dialogs.shared.choose(title, message, buttons: buttons, cancel: cancel)
    }

    func pickFolder(_ title: String) async -> String? {
        await Dialogs.shared.pickFolder(title: title)
    }

    // MARK: Windows and menus

    func openSettings(_ page: SettingsPage?) {
        hideCard?()
        showSettings?(page, nil)
    }

    func openMethods(agent: AgentKind, accountId: String) {
        hideCard?()
        showMethods?(agent, accountId)
    }

    func openFolderForm(_ agent: AgentKind) {
        hideCard?()
        showSettings?(.subscriptions, agent)
    }

    func openHistory() {
        hideCard?()
        showHistory?()
    }

    func showMenu(_ entries: [MenuEntry], window: String) {
        MenuPresenter.shared.show(entries, window: window)
    }

    func exit() {
        AppDelegate.quitSoon()
    }

    // MARK: Helpers

    /// The id of an agent's main subscription.
    static func mainId(_ agent: AgentKind) -> String {
        switch agent {
        case .codex: "codex"
        case .antigravity: "antigravity"
        default: "main"
        }
    }

    /// Every agent's launch (New agent, its folders, a tile's menu, the tray menu, Resume): one answered as started
    /// with an id is waited on until its agent opens.
    private func launch(_ request: LaunchRequest) {
        run(texts.launchError) { [backend, weak self] in
            let outcome = try await backend.api.launch.launch(request: request)
            if case .started(let started) = outcome, let id = started.launchId { self?.onLaunchStarted?(id) }
            return outcome
        }
    }

    /// A settings change: saved by the backend, then published; a failure is told.
    func change(_ work: @escaping @MainActor () async throws -> Void) {
        Task {
            do {
                try await work()
            } catch {
                ClientLog.shared.error("settings: a change failed: \(error.localizedDescription)")
                await Dialogs.shared.alert(texts.actionError, error.localizedDescription)
            }
        }
    }

    /// A terminal or file-manager request; what went wrong, if anything, is told.
    private func run(_ errorTitle: String, _ request: @escaping @MainActor () async throws -> LaunchOutcome) {
        Task {
            let outcome: LaunchOutcome
            do {
                outcome = try await request()
            } catch {
                outcome = .failed(LaunchOutcome.Failed(error: error.localizedDescription))
            }
            await tell(outcome, errorTitle: errorTitle)
        }
    }

    /// An IDE launch no plugin took (`launch.helperSilent`).
    func tellHelperSilent(_ silence: HelperSilence) {
        let texts = texts
        let name = launchApps?().map { texts.appName($0, silence.appId) } ?? silence.appId
        ClientLog.shared.warning("launch: no helper of \(silence.appId) took the launch in \(silence.folder)")
        Task { await Dialogs.shared.alert(texts.launchError, Texts.format(texts.helperSilentText, name)) }
    }

    /// A launch method gone, or an IDE without the plugin: said, with the way to the Method page.
    private func tellMethod(_ message: String) async {
        let texts = texts
        ClientLog.shared.warning("launch: \(message)")
        if await Dialogs.shared.confirm(texts.launchError, message, accept: texts.openMethodSettings,
                                        cancel: texts.cancel)
        {
            openSettings(.method)
        }
    }

    private func tell(_ outcome: LaunchOutcome, errorTitle: String) async {
        let texts = texts
        switch outcome {
        case .appMissing(let missing):
            var apps = launchApps?()
            if apps?.find(missing.appId) == nil { apps = try? await backend.api.launch.apps(fresh: false) }
            let name = apps.map { texts.appName($0, missing.appId) } ?? missing.appId
            return await tellMethod(Texts.format(texts.appMissingText, name))
        case .helperMissing(let missing):
            return await tellMethod(Texts.format(texts.helperMissingText, missing.name))
        default:
            break
        }
        let (title, detail): (String, String) = switch outcome {
        case .started: ("", "")
        case .agentNotFound(let missing): (Texts.format(texts.agentNotFound, missing.agent.displayName), missing.command)
        case .claudeNotFound: (texts.claudeNotFound, "")
        case .folderMissing(let missing): (errorTitle, missing.folder)
        case .cliMissing(let missing): (errorTitle, missing.path)
        case .failed(let failed): (errorTitle, failed.error)
        case .appMissing, .helperMissing: ("", "")
        }
        guard !title.isEmpty else { return }
        ClientLog.shared.warning("launch: \(title) \(detail)")
        await Dialogs.shared.alert(title, detail)
    }
}
