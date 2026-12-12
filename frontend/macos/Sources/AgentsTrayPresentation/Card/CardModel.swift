import AgentsTrayProtocol
import Foundation
import Observation

/// A tile as the card draws it: the subscription, whether it is the selected one, its background.
public struct TileItem: Sendable, Hashable, Identifiable {
    public let row: AccountRow
    public let isSelected: Bool
    public let tint: TileColor
    /// Drawn as a small icon (two rows of icons) rather than a tile.
    public let isIcon: Bool
    /// A launch from this tile waits for its folder's first copy to a server: how far, 0 to 100; nil for none.
    public var progress: Double?

    /// The subscription's key: two machines' `main` are two tiles.
    public var id: String { row.key }
}

/// The card's content: a tile per subscription (limit rings around the agent's mark, the selected tile's details;
/// "New agent" starts the selected tile's agent), the running sessions and the recent ones.
@MainActor
@Observable
public final class CardModel {
    /// The recent finished sessions the card lists (pins included).
    public static let recentSessionCount = 5
    /// The recent folders the card's folder menus offer.
    public static let recentFolderCount = 8

    public private(set) var texts = Texts.english
    public private(set) var tiles: [TileItem] = []
    public private(set) var tileRows: [[TileItem]] = []
    public private(set) var listTiles: [TileItem] = []
    public private(set) var tileMode = TileMode.row
    public private(set) var tilePage = 0
    public private(set) var pageCount = 1
    public private(set) var hiddenTileCount = 0
    public internal(set) var sessions: [SessionRow] = []
    public private(set) var recent: [RecentRow] = []
    public private(set) var recentFolders: [String] = []
    public private(set) var sessionSummary = ""
    public private(set) var error: String?
    public private(set) var defaultFolder = ""
    public private(set) var folderPinned = false
    public private(set) var launchName = ""
    public private(set) var hasAgents = true
    /// The launch methods found: each tile shows its own one's icon (set by the app; the next apply shows it).
    public var launchApps: LaunchAppsSnapshot?
    /// The folder mappings: a server's session line marks its folder's copy (set by the app; the next apply shows it).
    public var folders: [FolderState] = []
    /// The agents' launches whose agent has not opened yet: "New agent" looks busy while there is any.
    public private(set) var launches = PendingLaunches.none
    /// The machines as the backend last told them: a server's tile and rows name it (set by the app; the next apply
    /// shows it).
    public var machines: [Machine] = []
    /// "New agent" can start the selected tile's agent: its machine can be reached.
    public internal(set) var canStartAgent = true
    /// Under the launch line while a launch on a server waits for its folder's first copy ("Copying to build box: files:
    /// 120 of 300"); else why the selected server cannot be reached; "" otherwise.
    public internal(set) var launchNote = ""
    /// Detached sessions a terminal is being attached to (machine and pid), since when.
    var attaching: [String: Date] = [:]
    /// A launch on a server on its way (its placeholder id until the call returns).
    var launchWait: LaunchWait?

    public var isLaunching: Bool { !launches.isEmpty }

    /// The list's search box: the lines keep the subscriptions whose name, agent or plan hold every word.
    public var tileQuery = "" {
        didSet { listTiles = tileMode == .list ? tiles.filter { TileLayout.matches($0.row, query: tileQuery) } : [] }
    }

    public var selectedTile: AccountRow? { tiles.first { $0.isSelected }?.row }
    public var allTilesHidden: Bool { hiddenTileCount > 0 && tiles.isEmpty }

    /// The Claude form ("+" → Claude) in place of the card's content.
    public private(set) var adding = false
    public var addName = ""
    public var addToken = ""
    public private(set) var addError: String?
    public private(set) var addBusy = false

    /// The installed agents and the signed-in ones, the state the menus are built from.
    public private(set) var installed: [AgentKind] = []
    public private(set) var signedIn: [AgentKind] = []
    public private(set) var state: PublishedState?

    public private(set) weak var actions: (any CardActions)?
    var rows: [AccountRow] = []
    private var looks: TileLooks = [:]
    private var selectedKey: String?
    private var chosenView: TileMode?
    private var lastCount: Int?
    private var recentSessions: [RecentSession] = []
    /// Drops the launches past their time when the oldest one's comes.
    private var launchExpiry: Task<Void, Never>?

    public init(actions: any CardActions) {
        self.actions = actions
    }

    public func apply(_ snapshot: SessionsSnapshot, state: PublishedState) {
        let texts = Texts.for(state.config.language)
        let accounts = state.accounts
        let showAgent = snapshot.installed.count > 1
        self.texts = texts
        self.state = state
        installed = snapshot.installed
        signedIn = snapshot.signedIn
        hasAgents = snapshot.anyAgent
        defaultFolder = state.config.defaultFolder
        folderPinned = state.config.pinnedFolder != nil
        chosenView = state.config.subscriptionView
        looks = state.config.tiles

        let all = CardTiles.rows(snapshot, state: state, texts: texts, showAgent: showAgent, apps: launchApps,
                                 machines: machines)
        let shown = all.filter { !looks.isHidden($0.key) }
        hiddenTileCount = all.count - shown.count
        show(shown)

        attaching = freshAttaches(snapshot)
        sessions = snapshot.sessions.map { session in
            var row = CardRows.session(session, texts: texts, accounts: accounts, showAgent: showAgent,
                                       now: snapshot.now, folders: folders, machineName: machineName(session.machineId))
            row.attaching = session.isDetached && attaching[Self.attachKey(session.machineId, session.pid)] != nil
            return row
        }
        let working = snapshot.sessions.filter(\.working).count
        sessionSummary = texts.sessionSummary(working: working, idle: snapshot.sessions.count - working)
        error = snapshot.error == nil ? nil : texts.readError
        if snapshot.detailed {
            recentSessions = snapshot.recent
            recentFolders = snapshot.recentFolders
        }

        let running = Set(snapshot.sessions.map(\.sessionId))
        recent = RecentList.compose(recentSessions, pins: state.config.pinnedSessions, runningIds: running,
                                    count: Self.recentSessionCount)
            .map {
                CardRows.recent($0.session, texts: texts, now: snapshot.now, showAgent: showAgent, pinned: $0.pinned,
                                accounts: accounts, places: places)
            }
    }

    /// A tile's look as saved, for its menu; `key` is the tile's subscription key (`TileItem.id`).
    public func look(of key: String) -> TileLook {
        looks.look(for: key)
    }

    public func select(_ key: String) {
        selectedKey = key
        show(rows)
    }

    /// A dot or an arrow under the tiles: that page (the selection stays).
    public func goToPage(_ page: Int) {
        guard page >= 0, page < pageCount, page != tilePage else { return }
        tilePage = page
        show(rows)
    }

    /// The view menu: shows the subscriptions as `view` and saves the choice.
    public func chooseView(_ view: TileMode) {
        chosenView = view
        show(rows)
        actions?.setSubscriptionView(view)
    }

    public func newAgent(folder: String? = nil) {
        if let tile = selectedTile, tile.isAvailable { actions?.newAgent(tile, folder: folder) }
    }

    public func resume(_ row: RecentRow) { actions?.resume(row) }

    /// A click on a session: a detached server's session gets a terminal attached (the row looks busy until one shows
    /// it); any other is brought forward.
    public func focus(_ row: SessionRow) {
        if row.isServer && row.detached {
            guard !row.attaching else { return }
            markAttaching(row)
        }
        actions?.focus(row)
    }

    public func stop(_ row: SessionRow) { actions?.stop(row) }

    public func togglePinned(_ row: RecentRow) { actions?.togglePinned(row) }

    public func openFolder(_ path: String) { actions?.openFolder(path) }

    public func openSettings(_ page: SettingsPage? = nil) { actions?.openSettings(page) }

    public func openHistory() { actions?.openHistory() }

    // The launches waited on until their agent opens.

    /// A launch answered as started with its id (`launchId`).
    public func launchStarted(_ id: String, now: Date = Date()) {
        launches = launches.started(id, at: now)
        watchLaunchExpiry()
    }

    /// `launch.settled`: its agent opened, its IDE launch was dropped, or its time is up.
    public func launchSettled(_ id: String, now: Date = Date()) {
        launches = launches.settled(id, at: now)
        clearLaunchWait(id)
        watchLaunchExpiry()
    }

    /// The backend's connection was made again: the launches it watched are not coming.
    public func forgetLaunches() {
        launches = .none
        watchLaunchExpiry()
    }

    /// The safety net: launches past `PendingLaunches.maxAge` go.
    public func pruneLaunches(now: Date = Date()) {
        let kept = launches.pruned(now: now)
        if kept != launches { launches = kept }
        watchLaunchExpiry()
    }

    // The card's menus: their data (shown natively by the views) and, for the test engine, showing them.

    /// "+": which agent to add a subscription for.
    public func addMenu() -> [MenuEntry] {
        guard let actions else { return [] }
        return CardMenus.addSubscription(installed: installed, signedIn: signedIn, actions: actions) {
            [weak self] in self?.startAdd()
        }
    }

    public func viewMenu() -> [MenuEntry] {
        guard let actions else { return [] }
        return CardMenus.views(current: tileMode, hidden: hiddenTileCount, texts: texts,
                               choose: { [weak self] in self?.chooseView($0) }, actions: actions)
    }

    /// A right click on a tile (`key`: its subscription key).
    public func tileMenu(_ key: String) -> [MenuEntry] {
        guard let actions, let state, let row = rows.first(where: { $0.key == key }) else { return [] }
        return CardMenus.tile(row, look: look(of: key), configs: state.launchConfigs(on: row.machineId, agent: row.agent),
                              texts: texts, actions: actions, launchMethods: launchMenu(key))
    }

    /// A tile's "Launch in" entries: its own launch method; nil while the apps are not known.
    public func launchMenu(_ key: String) -> [MenuEntry]? {
        guard let actions, let state, let apps = launchApps, let row = rows.first(where: { $0.key == key }) else {
            return nil
        }
        return CardMenus.tileLaunch(apps, methods: state.config.launchMethods, agent: row.agent,
                                    machineId: row.machineId, accountId: row.id, texts: texts, actions: actions)
    }

    /// The configuration in the selected tile's details.
    public func configMenu(_ key: String) -> [MenuEntry] {
        guard let actions, let state, let row = rows.first(where: { $0.key == key }) else { return [] }
        return CardMenus.tileConfig(state.launchConfigs(on: row.machineId, agent: row.agent), agent: row.agent,
                                    machineId: row.machineId, accountId: row.id, texts: texts, actions: actions)
    }

    /// The arrow beside New agent: the selected tile's agent in another folder.
    public func foldersMenu() -> [MenuEntry] {
        guard let actions, let state, let tile = selectedTile else { return [] }
        return CardMenus.folders(state.config, texts: texts, recentFolders: recentFolders,
                                 start: { actions.newAgent(tile, folder: $0) },
                                 choose: { actions.chooseFolderAndStart(tile) }, actions: actions,
                                 configurations: configMenu(tile.key), launchMethods: launchMenu(tile.key))
    }

    /// The menu-bar icon's menu.
    public func trayMenu() -> [MenuEntry] {
        guard let actions, let state else { return [] }
        return CardMenus.tray(state.config, texts: texts, installed: installed, recentFolders: recentFolders,
                              actions: actions) { actions.openSettings(.subscriptions) }
    }

    /// Hands a menu to the app (the engine takes it while it drives).
    public func present(_ menu: [MenuEntry]) {
        actions?.showMenu(menu, window: "card")
    }

    // The Claude form.

    public func startAdd() {
        addName = ""
        addToken = ""
        addError = nil
        adding = true
    }

    public func cancelAdd() {
        addName = ""
        addToken = ""
        addError = nil
        adding = false
    }

    public func getToken() { actions?.openSetupToken(machineId: nil) }

    public func confirmAdd() {
        guard let actions, !addBusy else { return }
        addBusy = true
        Task {
            let error = await actions.addClaude(name: addName, token: addToken, machineId: nil)
            addBusy = false
            addError = error
            if error == nil { cancelAdd() }
        }
    }

    /// Keeps the selected tile across refreshes; without one (or when it is gone) the default tile, else the first. The
    /// page moves to the selected tile's only when the selection or the view changes.
    func show(_ rows: [AccountRow]) {
        self.rows = rows
        let selected = rows.first { $0.key == selectedKey } ?? rows.first { $0.isDefault } ?? rows.first
        let selectionMoved = selected?.key != selectedKey
        selectedKey = selected?.key

        let layout = TileLayout.of(count: rows.count, view: viewFor(rows.count))
        tiles = rows.map {
            TileItem(row: $0, isSelected: $0.key == selectedKey, tint: looks.look(for: $0.key).color,
                     isIcon: layout.mode == .twoRows, progress: launchProgress(of: $0))
        }
        if selectionMoved || layout.mode != tileMode {
            tilePage = selected.flatMap { tile in rows.firstIndex { $0.key == tile.key } }.map(layout.pageOf) ?? 0
        }
        tilePage = layout.clampPage(tilePage)
        pageCount = layout.pageCount
        tileRows = layout.pageRows(tiles, page: tilePage)
        tileMode = layout.mode
        listTiles = layout.mode == .list ? tiles.filter { TileLayout.matches($0.row, query: tileQuery) } : []
        launchName = selected?.launchName ?? ""
        canStartAgent = selected?.isAvailable == true
        showLaunchNote(selected)
    }

    /// Wakes at the oldest launch's expiry to drop it (nothing waits while no launch is waited on).
    private func watchLaunchExpiry() {
        launchExpiry?.cancel()
        guard let expiry = launches.nextExpiry else {
            launchExpiry = nil
            return
        }
        let delay = max(0, expiry.timeIntervalSinceNow)
        launchExpiry = Task { [weak self] in
            try? await Task.sleep(for: .seconds(delay))
            guard !Task.isCancelled else { return }
            self?.pruneLaunches()
        }
    }

    /// The chosen view, else the one the number fits; past a limit of that view, the next view once, saved.
    private func viewFor(_ count: Int) -> TileMode {
        var view = chosenView ?? TileLayout.defaultView(count)
        if let previous = lastCount, let next = TileLayout.autoSwitch(previous: previous, count: count, view: view) {
            view = next
            chosenView = next
            actions?.setSubscriptionView(next)
        }
        lastCount = count
        return view
    }
}
