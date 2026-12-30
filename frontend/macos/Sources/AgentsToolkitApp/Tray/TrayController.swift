import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit

/// The menu-bar icon over the backend: a click opens the card under it, a right click the menu. The sessions are scanned
/// every 10 s, every 3 s while an agent works or waits for the user, every 2 s while the card is open (then in detail:
/// recent sessions and folders too), and at once when the card opens or the backend's state changed (`ScanTimer`); the
/// icon shows them (`TrayIconPlayer`).
@MainActor
final class TrayController: NSObject {
    /// A click on the icon this soon after the card closed itself is the click that closed it.
    private static let reopenGuard: TimeInterval = 0.3

    let backend: RemoteBackend
    let actions: AppActions
    let model: CardModel
    let windows: AppWindows
    let panel: CardPanel
    private let statusItem: NSStatusItem
    private let icon = TrayIconPlayer()
    private var finished = FinishedTurns.none
    private(set) var snapshot: SessionsSnapshot?
    /// The folder mappings: `folders.list` at the start and after a reconnect, then each `folders.changed`.
    private var mappings = FolderMappings.none
    /// This computer and the stored servers (`machines.list`, then `machines.changed`).
    var machines: [Machine] = []
    private var scanning: Task<Void, Never>?
    private var timer = ScanTimer()
    private var showAfterScan = false
    /// Set by the engine: the tray menu goes to it instead of on screen.
    var engineMenu: (([MenuEntry]) -> Void)?

    init(backend: RemoteBackend) {
        self.backend = backend
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        actions = AppActions(backend: backend)
        model = CardModel(actions: actions)
        windows = AppWindows(backend: backend, actions: actions)
        panel = CardPanel(model: model)
        super.init()
        actions.hideCard = { [weak self] in self?.panel.hide() }
        actions.openMemoryWindow = { [weak self] in self?.windows.memory.show() }
        actions.showHistory = { [weak self] in self?.windows.showHistory() }
        actions.showSettings = { [weak self] page in self?.windows.showSettings(page) }
        actions.showMethods = { [weak self] agent, id in self?.windows.showMethods(of: agent, accountId: id) }
        windows.lastSnapshot = { [weak self] in self?.snapshot }
        actions.launchApps = { [weak self] in self?.model.launchApps }
        actions.onLaunchStarted = { [weak self] id in self?.model.launchStarted(id) }
        actions.onLaunchAnswered = { [weak self] id in self?.model.launchSettled(id) }
        windows.settings.onLaunchAppsChanged = { [weak self] apps in
            self?.model.launchApps = apps
            self?.applyLast()
        }
    }

    /// - Parameter showCard: open the card once the first scan is in (`--show`).
    func start(showCard: Bool = false) {
        showAfterScan = showCard
        if let button = statusItem.button {
            icon.attach(to: button)
            button.target = self
            button.action = #selector(iconClicked)
            button.sendAction(on: [.leftMouseUp, .rightMouseUp])
            button.setAccessibilityIdentifier("TrayIcon")
        }
        backend.onStateChanged = { [weak self] in
            self?.applyLast()
            self?.windows.stateChanged()
            // A server's answer with news raises state.changed: its agents and subscriptions come with the next scan.
            self?.wakeScanner()
        }
        backend.onHelperSilent = { [weak self] silence in self?.actions.tellHelperSilent(silence) }
        backend.onPromptNotTyped = { [weak self] untyped in self?.actions.tellPromptNotTyped(untyped) }
        backend.onLaunchSettled = { [weak self] settled in self?.launchSettled(settled) }
        backend.onReconnected = { [weak self] in
            self?.model.forgetLaunches()
            self?.refreshFolders()
            self?.refreshMachines()
        }
        backend.onFoldersChanged = { [weak self] change in
            guard let self else { return }
            keep(mappings.changed(change.folders))
        }
        // The shared memory's store: a download's progress, a start, a stop, a failure (Settings › Memory).
        backend.onMemoryChanged = { [weak self] info in self?.windows.settings.memory.show(info) }
        // The shared toolkit: each pass, its start, the setting (Settings › Agents › Shared toolkit).
        backend.onToolkitChanged = { [weak self] info in self?.windows.settings.toolkit.show(info) }
        scanning = Task { [weak self] in await self?.scanLoop() }
        refreshLaunchApps()
        refreshFolders()
        wireMachines()
    }

    /// The folder mappings as the backend has them (`folders.list`); a `folders.changed` that came meanwhile wins.
    func refreshFolders() {
        let asked = mappings.changes
        Task { [weak self, backend] in
            do {
                let folders = try await backend.api.folders.list()
                guard let self else { return }
                keep(mappings.listed(folders, askedAt: asked))
            } catch {
                ClientLog.shared.error("folders: the mappings could not be read: \(error.localizedDescription)")
            }
        }
    }

    /// The mappings kept, and the session lines' marks for them shown.
    private func keep(_ next: FolderMappings) {
        guard next != mappings else { return }
        mappings = next
        model.folders = next.folders
        foldersShown(next.folders)
        applyLast()
    }

    /// The launch methods the backend found (a scan a few seconds old will do): the tiles' icons and "Launch in" menus,
    /// and the settings' Method page, follow them.
    func refreshLaunchApps() {
        Task { [weak self, backend] in
            do {
                let apps = try await backend.api.launch.apps(fresh: false)
                self?.windows.settings.showLaunchApps(apps)
            } catch {
                ClientLog.shared.error("launch: the apps could not be read: \(error.localizedDescription)")
            }
        }
    }

    /// A launch the card waited on came out: "New agent" stops looking busy once none is left.
    private func launchSettled(_ settled: LaunchSettled) {
        ClientLog.shared.information("launch: \(settled.launch) \(settled.settlement.rawValue)")
        model.launchSettled(settled.launch)
    }

    func stop() {
        scanning?.cancel()
        panel.hide()
        icon.stop()
        NSStatusBar.system.removeStatusItem(statusItem)
    }

    @objc func iconClicked() {
        if NSApp.currentEvent?.type == .rightMouseUp {
            showMenu()
        } else {
            toggleCard()
        }
    }

    /// A click on the icon: the card opens, or closes when it is open.
    func toggleCard(force: Bool = false) {
        if panel.isVisible {
            panel.hide()
        } else if force || Date().timeIntervalSince(panel.closedAt) > Self.reopenGuard {
            showCard()
        }
    }

    func showCard() {
        guard let button = statusItem.button, let window = button.window else { return }
        let anchor = window.convertToScreen(button.convert(button.bounds, to: nil))
        panel.show(under: anchor, on: window.screen)
        wakeScanner()
        refreshLaunchApps()
    }

    /// The right-click menu: on screen, or handed to the engine.
    func showMenu() {
        let entries = model.trayMenu()
        if let engineMenu {
            engineMenu(entries)
            return
        }
        guard let button = statusItem.button else { return }
        MenuPresenter.shared.build(entries).popUp(positioning: nil, at: NSPoint(x: 0, y: button.bounds.height + 4),
                                                 in: button)
    }

    /// What the icon shows now (the engine's `tray.state`).
    var iconState: (tooltip: String?, look: TrayLook) {
        (statusItem.button?.toolTip, icon.shown ?? TrayLook(sessions: 0))
    }

    private func scanLoop() async {
        while !Task.isCancelled {
            timer.starting()
            await scan()
            // The Add subscription window waits for scans (an install, a sign-in) as an open card does.
            let active = snapshot?.sessions.contains { $0.status == .busy || $0.status == .waiting } ?? false
            timer.scanned(at: .now, cardOpen: panel.isVisible || windows.machines.isAddingSubscription, active: active)
            await waitUntilDue()
        }
    }

    func scan() async {
        let open = panel.isVisible
        let query = SessionsQuery(detailed: open, recentSessions: CardModel.recentSessionCount,
                                  recentFolders: CardModel.recentFolderCount)
        do {
            let scan = try await backend.api.sessions.scan(query: query)
            snapshot = scan
            finished = finished.next(scan.sessions, seen: panel.isVisible)
            applyLast()
            windows.scanned()
            if showAfterScan {
                showAfterScan = false
                showCard()
            }
        } catch {
            ClientLog.shared.error("tray: the scan failed: \(error.localizedDescription)")
        }
    }

    func applyLast() {
        guard let snapshot else { return }
        model.apply(snapshot, state: backend.state)
        windows.settings.knownFolders(model.recentFolders)
        windows.settings.launchFolders(model.recentFolders, uses: model.folderUses)
        let look = TrayLook(sessions: snapshot.sessions.count, working: snapshot.sessions.filter(\.working).count,
                            waiting: snapshot.sessions.filter { $0.status == .waiting }.count, finished: finished.count)
        icon.show(look)
        statusItem.button?.toolTip = model.texts.tooltip(look)
        if panel.isVisible, let button = statusItem.button, let window = button.window {
            DispatchQueue.main.async { [panel] in
                panel.fit(under: window.convertToScreen(button.convert(button.bounds, to: nil)), on: window.screen)
            }
        }
    }

    /// Waits until the timer's scan is due: its pause, or less when the card opens or the state changed.
    private func waitUntilDue() async {
        while !timer.isDue(at: .now), !Task.isCancelled {
            try? await Task.sleep(for: .milliseconds(200))
        }
    }

    func wakeScanner() {
        timer.wake()
    }
}
