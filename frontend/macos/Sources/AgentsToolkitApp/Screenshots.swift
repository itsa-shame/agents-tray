import AgentsToolkitPresentation
import AgentsToolkitProtocol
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
            try await renderRemote(backend, snapshot: snapshot, apps: apps, name: "dark", full: true, to: folder)
            try await renderRemote(backend, snapshot: snapshot, apps: apps, name: "light", full: true, to: folder)

            try await backend.api.settings.setLanguage(language: .ru)
            let russian = try await scan(backend)
            model.apply(russian, state: backend.state)
            try render(CardView(model: model), appearance: .darkAqua, to: folder.appendingPathComponent("card-ru.png"))
            try await renderRemote(backend, snapshot: russian, apps: apps, name: "ru", full: true, to: folder)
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

        let none = NoActions()
        let settings = SettingsModel(actions: none, api: backend.api, machines: none, folders: none, memory: none,
                                     toolkit: none)
        settings.apply(backend.state, info: backend.info, snapshot: snapshot)
        settings.showLaunchApps(apps)
        for page in [SettingsPage.subscriptions, .versions, .configurations, .tiles, .method, .mcp] {
            settings.select(page)
            if page == .configurations { settings.selectConfig(settings.shownAgentConfigs.items.first?.id) }
            if page == .mcp, let token = settings.shownTokens.first { settings.selectToken(token.id) }
            try await Task.sleep(for: .seconds(page == .versions ? 3 : 0.5))
            try render(SettingsView(model: settings), appearance: .darkAqua, size: AppWindows.settingsSize,
                       to: folder.appendingPathComponent("settings-\(page.rawValue.lowercased())-dark.png"))
        }
        settings.editToken()
        if let sheet = settings.sheet {
            try render(SheetFrame(sheet: sheet, model: settings), appearance: .darkAqua, size: NSSize(width: 640, height: 480),
                       to: folder.appendingPathComponent("settings-token-sheet-dark.png"))
            sheet.close()
        }
        // The shared toolkit over made-up facts (NoActions reads them), then its conflict in the sheet.
        settings.select(.toolkit)
        try await Task.sleep(for: .seconds(0.5))
        try render(SettingsView(model: settings), appearance: .darkAqua, size: AppWindows.settingsSize,
                   to: folder.appendingPathComponent("settings-toolkit-dark.png"))
        settings.toolkit.openResolve()
        if let sheet = settings.sheet as? ToolkitMergeSheet {
            if let conflict = sheet.conflicts.first, let variant = conflict.variants.first {
                sheet.choose(conflict.conflictId, variant.variantId)
            }
            try render(SheetFrame(sheet: sheet, model: settings), appearance: .darkAqua, size: NSSize(width: 640, height: 480),
                       to: folder.appendingPathComponent("settings-toolkit-sheet-dark.png"))
            sheet.close()
        }
        // The history's sheet over the made-up history (NoActions reads it), its newest change open.
        settings.toolkit.openHistory()
        try await Task.sleep(for: .seconds(0.5))
        if let history = settings.sheet as? ToolkitHistorySheet {
            try render(SheetFrame(sheet: history, model: settings), appearance: .darkAqua, size: NSSize(width: 640, height: 480),
                       to: folder.appendingPathComponent("settings-toolkit-history-dark.png"))
            history.close()
        }
    }

    static func render(_ view: some View, appearance: NSAppearance.Name, size fixed: NSSize? = nil,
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
        let working = TrayLook(sessions: 3, working: 1)
        let states = [TrayLook(sessions: 0).still, TrayLook(sessions: 3).still, working.at(0), working.at(8), working.at(9),
                      TrayLook(sessions: 12, working: 1, waiting: 1).still, TrayLook(sessions: 2, finished: 1).still]
        let scales: [CGFloat] = [1, 2, 3]
        let cell: CGFloat = 64
        let view = NSView(frame: NSRect(x: 0, y: 0, width: cell * CGFloat(states.count), height: cell * 6))
        for (row, dark) in [false, true].enumerated() {
            for (line, scale) in scales.enumerated() {
                for (column, state) in states.enumerated() {
                    let image = TrayIcon.image(state)
                    let side = TrayIcon.size * scale
                    let tile = NSImageView(frame: NSRect(x: CGFloat(column) * cell + 8,
                                                         y: CGFloat(row * 3 + line) * cell + 8, width: side, height: side))
                    tile.image = image
                    tile.imageScaling = .scaleProportionallyUpOrDown
                    tile.contentTintColor = dark ? .white : .black
                    view.addSubview(tile)
                    let lamp = TrayLampView(frame: tile.frame)
                    lamp.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
                    lamp.look = state
                    view.addSubview(lamp)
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

/// The screenshots' card and windows: their buttons do nothing.
@MainActor
final class NoActions: CardActions, MachinesActions, FoldersActions, MemoryActions, ToolkitActions {
    func newAgent(_ tile: AccountRow, folder: String?) {}
    func cancelLaunches(_ ids: [String]) {}
    func setHiddenFolders(_ folders: [String]) {}
    func newAgent(folder: String?, agent: AgentKind) {}
    func chooseFolderAndStart(_ tile: AccountRow?) {}
    func resume(_ recent: RecentRow) {}
    func focus(_ session: SessionRow) {}
    func stop(_ session: SessionRow) {}
    func openFolder(_ path: String) {}
    func openDataFolder() {}
    func openMemoryBrowser() {}
    func signIn(_ agent: AgentKind, machineId: String?) {}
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
    func listBrowsers() async -> BrowserInventory { .none }
    func openBrowser(_ profile: BrowserProfile) {}
    func createBrowserProfile(browser: BrowserKind, agent: AgentKind, accountId: String) async -> BrowserProfile? { nil }
    func setBrowserProfile(accountId: String, profile: BrowserProfile) {}
    func alert(_ title: String, _ message: String) async {}
    func confirm(_ title: String, _ message: String, accept: String, cancel: String) async -> Bool { false }
    func choose(_ title: String, _ message: String, buttons: [String], cancel: String) async -> String? { nil }
    func pickFolder(_ title: String) async -> String? { nil }
    func openSettings(_ page: SettingsPage?) {}
    func openMethods(agent: AgentKind, accountId: String) {}
    func openAddSubscription(_ agent: AgentKind) {}
    func openHistory() {}
    func showMachine(_ machineId: String) {}
    func showFolder(machineId: String, localFolder: String) {}
    func showMenu(_ entries: [MenuEntry], window: String) {}
    func exit() {}

    // The folders' screens: the Mutagen page reads nothing here (its screenshot shows made-up facts).
    func mutagen() async throws -> MutagenInfo { MutagenInfo(version: "") }

    // The Toolkit page: the made-up toolkit; nothing is written.
    func toolkitInfo() async throws -> ToolkitInfo { DemoToolkit.on(now: Date()) }
    func toolkitPreview(machineId: String?, joining: String?, choices: [String: String]?) async throws -> ToolkitPreviewInfo {
        ToolkitPreviewInfo()
    }
    func enableToolkit(choices: [String: String]) async throws -> ToolkitMergeResult { ToolkitMergeResult(done: false) }
    func disableToolkit() async throws -> ToolkitInfo { ToolkitInfo() }
    func resolveToolkit(choices: [String: String]) async throws -> ToolkitInfo { DemoToolkit.on(now: Date()) }
    func setSharedToolkit(machineId: String?, id: String, connected: Bool, choices: [String: String]?) async throws -> String? {
        nil
    }
    func toolkitHistory(before: String?, limit: Int, key: String?) async throws -> ToolkitHistoryPageInfo {
        DemoToolkitHistory.page(now: Date())
    }
    func toolkitChange(id: String) async throws -> ToolkitChangeInfo { DemoToolkitHistory.change(now: Date()) }
    func restoreToolkit(id: String, key: String) async throws -> ToolkitInfo { DemoToolkit.on(now: Date()) }
    func undoToolkit(id: String) async throws -> ToolkitUndoResult { ToolkitUndoResult(info: DemoToolkit.on(now: Date())) }
    func clearToolkitHistory() async throws -> ToolkitInfo { DemoToolkit.on(now: Date()) }

    // The Memory page: nothing is read or switched here.
    func memoryInfo() async throws -> MemoryInfo { MemoryInfo(version: "") }
    func setMemoryEnabled(_ enabled: Bool) async throws -> MemoryInfo { MemoryInfo(version: "") }
    func cleanMemory() async throws -> MemoryInfo? { nil }
    func memoryImportPreview() async throws -> [MemoryImportGroup] { [] }
    func importMemory(_ choices: [MemoryImportChoice]) async throws -> MemoryImportResult {
        MemoryImportResult(written: 0, unchanged: 0, failed: 0)
    }

    // The machines' screens.
    let progress = RunProgressFeed()
    var thisBuild: String { "0.11.0+0000000" }
    func hostKey(address: String, port: Int) async throws -> HostKeyOffer { throw BackendError(.unsupported, "") }
    func trustHostKey(address: String, port: Int, fingerprint: String) async throws -> HostKeyOffer {
        throw BackendError(.unsupported, "")
    }
    func publicKeys() async throws -> [PublicKeyFile] { [] }
    func createKey() async throws -> PublicKeyFile { throw BackendError(.unsupported, "") }
    func probe(_ login: SetupLogin) async throws -> MachineProbe { MachineProbe() }
    func setUp(run: String, session: String, request: SetupRequest) async throws -> MachineRunOutcome {
        MachineRunOutcome()
    }
    func update(run: String, machineId: String) async throws -> MachineRunOutcome { MachineRunOutcome() }
    func clean(run: String, machineId: String?, session: String?, data: CleanData) async throws -> MachineRunOutcome {
        MachineRunOutcome()
    }
    func cancel(run: String) async -> Bool { false }
    func endSession(_ session: String) {}
    func rename(machineId: String, name: String) async -> String? { nil }
    func remove(_ machine: Machine) async {}
    func pickKeyFile() async -> String? { nil }
    func openAddMachine() {}
    func openClean(_ machine: Machine) {}

    // The folder screens.
    func mapFolder(machineId: String) async {}
    func unmap(_ folder: FolderState) async {}
    func setIgnores(_ folder: FolderState, _ ignores: [String]) async -> String? { nil }
    func resolve(_ folder: FolderState, _ resolution: FolderResolution) async {}
    func exchange(_ folder: FolderState) async {}
}
