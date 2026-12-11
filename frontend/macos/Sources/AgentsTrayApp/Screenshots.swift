import AgentsTrayPresentation
import AgentsTrayProtocol
import AppKit
import SwiftUI

/// `--screenshots <folder>`: the card over made-up data (the backend's `--demo`, its made-up launch methods too) drawn off
/// screen into PNG files, light, dark and Russian, the history and settings pages, and the menu-bar icon's states; then
/// the app exits. Needs no screen access, so it runs in a locked
/// session too.
@MainActor
enum Screenshots {
    static func run(folder: URL, backend: RemoteBackend) async {
        do {
            try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
            let model = CardModel(actions: NoActions())
            let snapshot = try await scan(backend)
            let apps = try await backend.api.launch.apps(fresh: false)
            model.launchApps = apps
            model.apply(snapshot, state: backend.state)
            try render(CardView(model: model), appearance: .aqua, to: folder.appendingPathComponent("card-light.png"))
            try render(CardView(model: model), appearance: .darkAqua, to: folder.appendingPathComponent("card-dark.png"))
            try await renderWindows(backend, snapshot: snapshot, apps: apps, to: folder)

            try await backend.api.settings.setLanguage(language: .ru)
            model.apply(try await scan(backend), state: backend.state)
            try render(CardView(model: model), appearance: .darkAqua, to: folder.appendingPathComponent("card-ru.png"))
            try renderIcons(to: folder.appendingPathComponent("tray-icons.png"))
            ClientLog.shared.information("screenshots: written to \(folder.path)")
        } catch {
            ClientLog.shared.error("screenshots: \(error.localizedDescription)")
        }
    }

    private static func scan(_ backend: RemoteBackend) async throws -> SessionsSnapshot {
        try await backend.api.sessions.scan(query: SessionsQuery(detailed: true, recentSessions: CardModel.recentSessionCount,
                                                                 recentFolders: CardModel.recentFolderCount))
    }

    /// The history and the settings' pages with tables, at their windows' sizes.
    private static func renderWindows(_ backend: RemoteBackend, snapshot: SessionsSnapshot, apps: LaunchAppsSnapshot,
                                      to folder: URL) async throws
    {
        let history = HistoryModel(actions: NoActions())
        history.begin(.english)
        history.apply(backend.state)
        history.load(try await backend.api.sessions.history(excludeIds: snapshot.sessions.map(\.sessionId),
                                                            max: HistoryModel.sessionCount),
                     texts: .english, now: Date(), showAgent: true)
        try render(HistoryView(model: history), appearance: .darkAqua, size: AppWindows.historySize,
                   to: folder.appendingPathComponent("history-dark.png"))

        let settings = SettingsModel(actions: NoActions(), api: backend.api)
        settings.apply(backend.state, info: backend.info, snapshot: snapshot)
        settings.showLaunchApps(apps)
        for page in [SettingsPage.subscriptions, .versions, .configurations, .tiles, .method] {
            settings.select(page)
            if page == .configurations { settings.selectConfig(settings.shownAgentConfigs.items.first?.id) }
            try await Task.sleep(for: .seconds(page == .versions ? 3 : 0.5))
            try render(SettingsView(model: settings), appearance: .darkAqua, size: AppWindows.settingsSize,
                       to: folder.appendingPathComponent("settings-\(page.rawValue.lowercased())-dark.png"))
        }
    }

    private static func render(_ view: some View, appearance: NSAppearance.Name, size fixed: NSSize? = nil,
                               to file: URL) throws
    {
        let host = NSHostingView(rootView: view.background(Color(nsColor: .windowBackgroundColor)))
        let window = NSWindow(contentRect: NSRect(x: -20_000, y: -20_000, width: CardStyle.width, height: 800),
                              styleMask: .borderless, backing: .buffered, defer: false)
        window.appearance = NSAppearance(named: appearance)
        window.contentView = host
        host.layoutSubtreeIfNeeded()
        let size = fixed ?? host.fittingSize
        window.setContentSize(size)
        host.frame = NSRect(origin: .zero, size: size)
        host.layoutSubtreeIfNeeded()
        try write(host, to: file)
    }

    /// Every badge state at 1×, 2× and 3×, light and dark, side by side.
    private static func renderIcons(to file: URL) throws {
        let states = [(0, 0), (3, 0), (3, 3), (12, 2), (2, 0), (2, 1)]
        let scales: [CGFloat] = [1, 2, 3]
        let cell: CGFloat = 64
        let view = NSView(frame: NSRect(x: 0, y: 0, width: cell * CGFloat(states.count), height: cell * 6))
        for (row, dark) in [false, true].enumerated() {
            for (line, scale) in scales.enumerated() {
                for (column, state) in states.enumerated() {
                    let image = TrayIcon.image(sessions: state.0, working: state.1)
                    let side = TrayIcon.size * scale
                    let tile = NSImageView(frame: NSRect(x: CGFloat(column) * cell + 8,
                                                         y: CGFloat(row * 3 + line) * cell + 8, width: side, height: side))
                    tile.image = image
                    tile.imageScaling = .scaleProportionallyUpOrDown
                    tile.contentTintColor = dark ? .white : .black
                    view.addSubview(tile)
                }
            }
            let band = NSView(frame: NSRect(x: 0, y: CGFloat(row * 3) * cell, width: view.frame.width, height: cell * 3))
            band.wantsLayer = true
            band.layer?.backgroundColor = (dark ? NSColor(white: 0.12, alpha: 1) : NSColor(white: 0.93, alpha: 1)).cgColor
            view.addSubview(band, positioned: .below, relativeTo: nil)
        }
        try write(view, to: file)
    }

    private static func write(_ view: NSView, to file: URL) throws {
        guard let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds) else {
            throw BackendError(.failed, "no bitmap for \(file.lastPathComponent)")
        }
        view.cacheDisplay(in: view.bounds, to: bitmap)
        guard let png = bitmap.representation(using: .png, properties: [:]) else {
            throw BackendError(.failed, "no PNG for \(file.lastPathComponent)")
        }
        try png.write(to: file)
    }
}

/// The screenshots' card: its buttons do nothing.
@MainActor
private final class NoActions: CardActions {
    func newAgent(_ tile: AccountRow, folder: String?) {}
    func newAgent(folder: String?, agent: AgentKind) {}
    func chooseFolderAndStart(_ tile: AccountRow?) {}
    func resume(_ recent: RecentRow) {}
    func focus(_ session: SessionRow) {}
    func stop(_ session: SessionRow) {}
    func openFolder(_ path: String) {}
    func openDataFolder() {}
    func signIn(_ agent: AgentKind) {}
    func openSetupToken() {}
    func setSubscriptionView(_ view: TileMode) {}
    func pinFolder(_ folder: String?) {}
    func choosePinnedFolder() {}
    func togglePinned(_ recent: RecentRow) {}
    func setTileLook(_ tile: AccountRow, _ look: TileLook) {}
    func showAllTiles() {}
    func setTileConfig(machineId: String?, agent: AgentKind, accountId: String, choice: String?) {}
    func setTileLaunch(machineId: String?, agent: AgentKind, accountId: String, appId: String?) {}
    func setLanguage(_ language: Language) {}
    func setHistoryFolders(_ folders: HistoryFolders) {}
    func addClaude(name: String, token: String) async -> String? { nil }
    func alert(_ title: String, _ message: String) async {}
    func confirm(_ title: String, _ message: String, accept: String, cancel: String) async -> Bool { false }
    func choose(_ title: String, _ message: String, buttons: [String], cancel: String) async -> String? { nil }
    func pickFolder(_ title: String) async -> String? { nil }
    func openSettings(_ page: SettingsPage?) {}
    func openMethods(agent: AgentKind, accountId: String) {}
    func openFolderForm(_ agent: AgentKind) {}
    func openHistory() {}
    func showMenu(_ entries: [MenuEntry], window: String) {}
    func exit() {}
}
