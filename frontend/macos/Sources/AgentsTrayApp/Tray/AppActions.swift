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
    /// Brings the terminal of a process here forward (its tty's tab); true when one was.
    var focusTerminal: ((Int) async -> Bool)?
    /// The launch methods the app knows (names in the messages).
    var launchApps: (() -> LaunchAppsSnapshot?)?
    /// An agent's launch was answered as started, with its id: the card waits for `launch.settled`. A server's launch
    /// call is marked so too while it is pending, under a placeholder id (ServerLaunch).
    var onLaunchStarted: ((String) -> Void)?
    /// A server's launch call returned: its placeholder (the id `onLaunchStarted` had) is no longer waited on.
    var onLaunchAnswered: ((String) -> Void)?

    init(backend: RemoteBackend) {
        self.backend = backend
    }

    var texts: Texts { Texts.for(backend.state.config.language) }

    private var config: AppConfig { backend.state.config }

    // MARK: Terminals and folders

    func newAgent(_ tile: AccountRow, folder: String?) {
        launch(tile.newAgentRequest(folder: folder ?? config.defaultFolder))
    }

    /// The agent on its default subscription, on that subscription's machine.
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

    /// A click on a session's line (SessionFocusPlan): a server's detached session gets a terminal attached again;
    /// otherwise the backend is asked first (`sessions.focus`: the session's runner brings its terminal forward where it
    /// can), then the tab of this computer's session, or of the local runner showing a server's, is looked for here.
    func focus(_ session: SessionRow) {
        switch SessionFocusPlan.first(session) {
        case .attach:
            ClientLog.shared.information("focus: \(Self.name(session)) is detached: attaching a terminal")
            startLaunch { [backend] in
                try await backend.api.sessions.attach(machineId: session.machineId, pid: session.pid)
            }
        case .askBackend:
            Task {
                let outcome = await askBackend(session)
                await follow(SessionFocusPlan.after(outcome, row: session), session)
            }
        }
    }

    private func askBackend(_ session: SessionRow) async -> SessionFocusOutcome? {
        do {
            return try await backend.api.sessions.focus(machineId: session.machineId, pid: session.pid)
        } catch {
            ClientLog.shared.warning("focus: the runner of \(Self.name(session)) could not be asked: "
                + error.localizedDescription)
            return nil
        }
    }

    private func follow(_ next: SessionFocusPlan.FollowUp, _ session: SessionRow) async {
        switch next {
        case .done:
            ClientLog.shared.information("focus: \(Self.name(session)) brought forward through its runner")
        case .nothing:
            ClientLog.shared.information("focus: \(Self.name(session)) is shown by no terminal here")
        case .findTerminal(let pid):
            let focused = await focusTerminal?(pid) ?? false
            let through = pid == session.pid ? "a window search" : "a window search for local pid \(pid)"
            ClientLog.shared.information("focus: \(Self.name(session)) \(focused ? "brought forward" : "not found") "
                + "through \(through)")
            if !focused { await Dialogs.shared.alert(texts.windowNotFound, session.title) }
        }
    }

    /// A session as the log names it: its pid, after its server.
    private static func name(_ session: SessionRow) -> String {
        session.isLocal ? "pid \(session.pid)" : "server \(session.machineId ?? "") pid \(session.pid)"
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

    /// Every agent's launch (New agent, its folders, a tile's menu, the tray menu, Resume). A server's call may wait
    /// for its folder's first pass: "New agent" looks busy meanwhile, through a placeholder launch.
    private func launch(_ request: LaunchRequest) {
        let placeholder = ServerLaunch.waitsOnServer(request) ? ServerLaunch.placeholderId() : nil
        if let placeholder { onLaunchStarted?(placeholder) }
        let texts = texts
        startLaunch(placeholder: placeholder) { [backend] in
            try await Self.launchMappingTheFolder(request, backend: backend, texts: texts)
        }
    }

    /// `launch.launch`; a folder without a copy on the server is mapped first with the review's defaults, unattended,
    /// then launched again once (that call waits for the first pass).
    private static func launchMappingTheFolder(_ request: LaunchRequest, backend: RemoteBackend, texts: Texts)
        async throws -> LaunchOutcome
    {
        let first = try await backend.api.launch.launch(request: request)
        guard let review = ServerLaunch.review(in: first) else { return first }

        ClientLog.shared.information("launch: \(review.localFolder) has no copy on \(review.machineId): mapping it")
        let mapped = try await backend.api.folders.map(machineId: review.machineId, folder: review.localFolder,
                                                       answers: ServerLaunch.answers(to: review))
        switch ServerLaunch.afterMap(mapped, review: review, texts: texts) {
        case .launchAgain:
            ClientLog.shared.information("launch: \(review.localFolder) mapped on \(review.machineId): launching again")
            return try await backend.api.launch.launch(request: request)
        case .tell(let outcome):
            return outcome
        }
    }

    /// A launch, or a terminal attached again to a server's session: one answered as started with an id is waited on
    /// until its agent opens; what went wrong is told as a launch's. A placeholder the call was marked under is settled
    /// once it returns, after its own launch is marked.
    private func startLaunch(placeholder: String? = nil,
                             _ request: @escaping @MainActor () async throws -> LaunchOutcome)
    {
        run(texts.launchError) { [weak self] in
            defer { if let placeholder { self?.onLaunchAnswered?(placeholder) } }
            let outcome = try await request()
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
        case .folderNotMapped(let missing): (errorTitle, missing.review.localFolder)
        case .appMissing, .helperMissing: ("", "")
        }
        guard !title.isEmpty else { return }
        ClientLog.shared.warning("launch: \(title) \(detail)")
        await Dialogs.shared.alert(title, detail)
    }
}
