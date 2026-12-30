import AgentsToolkitProtocol
import Foundation
import Observation

/// A row of the settings tree.
public struct SettingsNavItem: Sendable, Hashable, Identifiable {
    public let page: SettingsPage
    public let title: String
    public let depth: Int
    public let isGroup: Bool
    public let isExpanded: Bool
    public let isSelected: Bool
    /// Something there waits for a choice (the shared toolkit's conflicts): a dot after the title.
    public var hasMark = false

    public var id: SettingsPage { page }
}

/// The settings, like an IDE's: a tree of pages with a search, a draft of changes that Apply or OK saves at once and
/// Cancel drops; subscriptions and installs have their own confirmations and are not drafted.
@MainActor
@Observable
public final class SettingsModel {
    // The window.
    public private(set) var texts = Texts.english
    public private(set) var nav: [SettingsNavItem] = []
    public private(set) var selectedPage: SettingsPage
    public private(set) var sectionCrumb: SettingsPage?
    public private(set) var pageCrumb: SettingsPage?
    public private(set) var match = SettingsMatch(pages: [], hits: [], keys: [])
    public var query = "" { didSet { updateSearch() } }
    public private(set) var draft = SettingsDraft.none
    /// The draft Apply sent: the pages keep showing it until the saved settings arrive with it (no flash of the old
    /// value in between); Apply stays off while nothing else is drafted.
    private var applying = SettingsDraft.none
    /// Something is drafted and nothing blocks saving it (a chosen IDE without the tray's plugin does).
    public var canApply: Bool { ((!draft.isEmpty && draft != applying) || !serverVersions.isEmpty) && canSave }
    /// Nothing blocks saving the draft: OK is enabled.
    public var canSave: Bool { methodBlockedBy == nil }
    public var hasResults: Bool { !match.pages.isEmpty }
    /// Closes the window (set by the app).
    public var close: (() -> Void)?
    /// The sheet over the window (SettingsModel+Sheets); nil while none is open.
    public internal(set) var sheet: (any SettingsSheet)?
    /// "+" on Subscriptions: the Add subscription window for an agent, a machine offered first (set by the app).
    public var openAddSubscription: ((AgentKind, String?) -> Void)?

    // The state the pages show.
    public private(set) var config: AppConfig?
    public private(set) var dataFolder = ""
    public private(set) var tiles: [AccountRow] = []
    public private(set) var installed: [AgentKind] = []
    public private(set) var signedIn: [AgentKind] = []

    // Tiles and history.
    var selectedTileId: String?
    var knownFolders: [String] = []
    /// Settings › Launch › Folders: the recent folders the card knows and when an agent last started in each.
    var recentLaunchFolders: [String] = []
    var folderUses: [String: Date] = [:]
    /// The folders table's search: folders whose path holds it, case aside.
    public var launchFolderFilter = ""
    public internal(set) var launchFolderSort = LaunchFolderSort.recent
    var addedFolders: [String] = []

    // Subscriptions.
    public internal(set) var agentType: AgentKind?
    public internal(set) var selectedRowId: String? { didSet { loadBrowsersIfNeeded() } }
    /// The sync with the master in its sheet: the subscription's key while it is open.
    public internal(set) var syncKey: String?
    var syncDirection = SyncDirection.fromMaster
    public internal(set) var syncTitle = ""
    public internal(set) var syncHelp = ""
    /// The agent's items, ticked or not, as the preview listed them.
    public internal(set) var syncChoices: [(item: SeedItem, text: String, chosen: Bool)] = []
    var syncAll: [SyncChange] = []
    public internal(set) var syncLoaded = false
    public internal(set) var syncBusy = false
    public internal(set) var syncError: String?
    /// What the sync did; "" before.
    public internal(set) var syncDone = ""
    var syncDoneChanges: [SyncChange]?
    /// Why the last master change was refused.
    public internal(set) var subscriptionsError: String?
    /// The browsers found on this computer (SettingsModel+Browsers); read once a subscription of this computer is selected.
    public internal(set) var browsers = BrowserInventory.none
    var browsersRead = false
    var loadingBrowsers = false
    public internal(set) var creatingBrowserProfile = false

    // Installations.
    public internal(set) var versionAgent: AgentKind?
    public internal(set) var versions = VersionsPageModel()
    var snapshot = VersionsSnapshot(installs: [], freezes: [:])
    var feeds: [AgentKind: (view: FeedView, at: Date)] = [:]
    var plans: [String: SwitchPlan] = [:]
    var planning = Set<String>()
    var installMethods: [AgentKind: [InstallMethod]] = [:]
    var switchInstall: String?
    var targetVersion: String?
    var installMethod: InstallMethod?
    var scanning = false
    var rescanPending = false
    var scannedAt = Date.distantPast
    var freezesInFlight: [AgentKind: Bool]?

    // Configurations.
    public internal(set) var launchAgent: AgentKind?
    public internal(set) var selectedConfigId: String?
    public internal(set) var editorFor: String?
    public var configName = "" { didSet { if !fillingEditors && configName != oldValue { pushEditors() } } }
    public internal(set) var flagRows: [FlagRow] = []
    public internal(set) var envRows: [EnvRow] = []
    var fillingEditors = false

    // Launch methods.
    public internal(set) var launchApps: LaunchAppsSnapshot?
    /// The Method page's select: "All subscriptions" (`MethodsPage.allScope`) or a subscription's key.
    public internal(set) var methodScope = MethodsPage.allScope
    /// The Configurations page's subscription ("" for all of them).
    public internal(set) var configScope = MethodsPage.allScope
    var installingApps = Set<String>()
    var installNotes: [String: String] = [:]
    var loadingApps = false
    /// A new scan was asked while one was on its way: it runs right after.
    var rescanApps = false
    /// The apps changed (the card's tiles show their icons; set by the app).
    public var onLaunchAppsChanged: ((LaunchAppsSnapshot) -> Void)?

    // The MCP server's tokens (SettingsModel+Mcp).
    public internal(set) var selectedTokenId: String?
    /// What became of the last copy, until another token is selected or one is changed.
    public internal(set) var tokenNote = ""
    /// Puts a token on the clipboard, out of its history; false when it did not get there (set by the app).
    public var copySecret: ((String) -> Bool)?

    // Machines (SettingsModel+Machines).
    /// Settings › Machines.
    public let machinesPage: MachinesPageModel
    /// Settings › Machines › Folder sync.
    public let folderSync: FolderSyncModel
    /// Settings › Machines › Mutagen.
    public let mutagen: MutagenModel
    /// Settings › Agents › Memory.
    public let memory: MemoryModel
    /// Settings › Agents › Shared toolkit.
    public let toolkit: ToolkitModel
    /// This computer, then each stored server, as `machines.list` / `machines.changed` gave them.
    public internal(set) var allMachines: [Machine] = []
    /// The server the Subscriptions page shows; nil for this computer.
    var subsMachine: String?
    /// The server the Installations page shows; nil for this computer.
    var versionMachine: String?
    /// A server's drafted version choices (this computer's are in the draft), saved there by OK / Apply.
    var serverVersions: [String: VersionChoices] = [:]
    /// The last published state and scan: a server's version choices and what each machine has installed.
    var state: PublishedState?
    var scan: SessionsSnapshot?

    let actions: (any CardActions)?
    let api: BackendAPI
    let nodes: [SettingsNode]

    public init(actions: any CardActions, api: BackendAPI, machines: any MachinesActions, folders: any FoldersActions,
                memory: any MemoryActions, toolkit: any ToolkitActions, shortcuts: Bool = false) {
        self.memory = MemoryModel(actions: memory, texts: .english)
        self.toolkit = ToolkitModel(actions: toolkit, texts: .english)
        self.actions = actions
        self.api = api
        nodes = SettingsTree.nodes(shortcuts: shortcuts)
        selectedPage = SettingsTree.firstPage(nodes)
        machinesPage = MachinesPageModel(actions: machines, texts: .english)
        folderSync = FolderSyncModel(actions: folders, texts: .english)
        mutagen = MutagenModel(actions: folders, texts: .english)
        machinesPage.showPage = { [weak self] page, machineId in self?.showPage(page, machineId: machineId) }
        folderSync.openMachines = { [weak self] in self?.select(.machines) }
        self.memory.openSheet = { [weak self] sheet in self?.openSheet(sheet) }
        self.toolkit.openSheet = { [weak self] sheet in self?.openSheet(sheet) }
        self.toolkit.folderName = { [weak self] id in self?.toolkitFolderName(id) ?? id }
        self.toolkit.conflictsChanged = { [weak self] in self?.updateNav() }
        machinesPage.openSheet = { [weak self] sheet in self?.openSheet(sheet) }
        folderSync.openSheet = { [weak self] sheet in self?.openSheet(sheet) }
        updateSearch()
    }

    /// The saved state, published by the backend, and the last scan's subscriptions and agents.
    public func apply(_ state: PublishedState, info: BackendInfo, snapshot: SessionsSnapshot?) {
        config = state.config
        self.state = state
        let shownTexts = Texts.for(state.config.language)
        if shownTexts.language != texts.language || machinesPage.texts.language != shownTexts.language {
            machinesPage.showTexts(shownTexts)
            folderSync.showTexts(shownTexts)
            mutagen.showTexts(shownTexts)
            memory.showTexts(shownTexts)
            toolkit.showTexts(shownTexts)
        }
        texts = shownTexts
        dataFolder = info.dataDir
        if let snapshot {
            // Every machine's subscriptions, hidden tiles too (that is where they come back); each page takes the
            // machines it shows.
            tiles = CardTiles.rows(snapshot, state: state, texts: texts, showAgent: false, machines: allMachines)
            installed = snapshot.installed
            signedIn = snapshot.signedIn
            scan = snapshot
        }
        narrow(state.config)
        showSettings()
        if selectedPage == .versions { refreshVersions(force: false) }
        if selectedPage == .method { refreshLaunchApps(fresh: false) }
    }

    /// The window opens (or comes forward) on a page.
    public func open(page: SettingsPage?) {
        let shown = selectedPage
        if let page { select(page) }
        // The Method page shown again: the apps afresh (an IDE may have loaded its plugin since); a change of page
        // scans in `select`.
        if shown == .method, selectedPage == .method { refreshLaunchApps(fresh: true) }
    }

    /// The window closed: the draft and everything picked on the pages go.
    public func closed() {
        closeSheet()
        draft = .none
        applying = .none
        serverVersions = [:]
        selectedRowId = nil
        selectedTileId = nil
        selectedTokenId = nil
        tokenNote = ""
        addedFolders = []
        cancelEditing()
        machinesPage.cancelEditing()
        forgetVersionPicks()
        forgetBrowsers()
        installNotes = [:]
        methodScope = MethodsPage.allScope
        configScope = MethodsPage.allScope
        query = ""
        showSettings()
    }

    /// The project folders the history page offers: the card's recent ones and every folder the history read.
    public func knownFolders(_ folders: [String]) {
        var seen = Set(knownFolders.map { $0.lowercased() })
        let added = folders.map(HistoryFolders.key).filter { seen.insert($0.lowercased()).inserted }
        guard !added.isEmpty else { return }
        knownFolders += added
    }

    // MARK: Navigation

    public func select(_ page: SettingsPage) {
        guard page != selectedPage else { return updateNav() }
        selectedPage = page
        updateNav()
        if page == .versions { refreshVersions(force: false) }
        if page == .method { refreshLaunchApps(fresh: true) }
        if page == .folderSync { folderSync.refresh() }
        if page == .mutagen { Task { await mutagen.read() } }
        if page == .memory { Task { await memory.read() } }
        if page == .toolkit { Task { await toolkit.read() } }
    }

    func updateNav() {
        let kept = Set(match.pages)
        nav = nodes.filter { kept.contains($0.page) }.map { node in
            var item = SettingsNavItem(page: node.page, title: SettingsTree.title(texts, node.page), depth: node.depth,
                                       isGroup: node.isGroup, isExpanded: true, isSelected: node.page == selectedPage)
            item.hasMark = node.page == .toolkit && toolkit.hasConflicts
            return item
        }
        let path = SettingsTree.path(nodes, selectedPage)
        sectionCrumb = path.count > 1 ? path[path.count - 2] : nil
        pageCrumb = path.last
    }

    /// The pages right under a section (a section's page lists them).
    public func children(of page: SettingsPage) -> [SettingsPage] {
        nodes.filter { $0.parent == page && match.pages.contains($0.page) }.map(\.page)
    }

    public func isGroup(_ page: SettingsPage) -> Bool {
        nodes.first { $0.page == page }?.isGroup ?? false
    }

    func updateSearch() {
        let index = SettingsSearch.index(nodes, subscriptions: tiles.map { ($0.key, $0.launchName) })
        match = SettingsSearch.match(nodes, index, query: query)
        if let first = match.hits.first, !match.hits.contains(selectedPage) {
            selectedPage = first
            if first == .versions { refreshVersions(force: false) }
        }
        updateNav()
        followSearchToSubscription()
    }

    public func isHit(_ key: String) -> Bool { match.keys.contains(key) }

    // MARK: Draft

    /// The default tile's subscription key as saved (the card marks it); the draft's choice is compared with it.
    var savedDefaultId: String? { tiles.first { $0.isDefault }?.key }
    var shownDefaultId: String? { draft.default?.id ?? savedDefaultId }

    /// A choice on a page goes into the draft (a change back to the saved value leaves it).
    func change(_ change: (SettingsDraft) -> SettingsDraft) {
        let changed = change(draft)
        draft = config.map { changed.against($0, savedDefault: savedDefaultId) } ?? changed
        showSettings()
    }

    public func ok() {
        guard canSave else { return }
        applyDraft()
        close?()
    }

    public func applyChanges() {
        guard canSave else { return }
        applyDraft()
    }

    public func cancel() {
        close?()
    }

    /// Apply (and OK): the draft is saved. The pages keep showing it until the saved settings arrive with it, so the
    /// old value does not flash back in between; a refused save leaves it drafted, Apply on again.
    private func applyDraft() {
        let applied = draft
        let servers = serverVersions
        // The version choices are not kept: they are read back from the agents' files below.
        draft = applied.with(versions: .some(nil))
        applying = draft
        serverVersions = [:]
        if !applied.isEmpty { saveDraft(applied, sent: applying) }
        // A server's choices are its own settings: written there, each with the call that changes it.
        for (machineId, choices) in servers { Task { await applyServerVersions(machineId, choices) } }
        if let versions = applied.versions, !(versions.freezes ?? [:]).isEmpty {
            Task { await applyFreezes(versions) }
        } else if applied.versions != nil {
            rescanVersionsNow()
        }
        showSettings()
    }

    private func saveDraft(_ applied: SettingsDraft, sent: SettingsDraft) {
        let api = api
        let accounts = tiles
        Task {
            var saved = false
            do {
                try await api.settings.apply(draft: applied)
                saved = true
                // A drafted default is a subscription key: its id here, machine/id on a server.
                if let choice = applied.default,
                   accounts.first(where: { $0.agent == choice.agent && $0.isDefault })?.key != choice.id,
                   let key = SubscriptionKeys.split(choice.id)
                {
                    let change = try await api.subscriptions.setDefault(machineId: key.machineId, id: key.accountId)
                    if let refused = change.error {
                        saved = false
                        await actions?.alert(texts.errorText(refused), "")
                    }
                }
            } catch {
                saved = false
                await actions?.alert(texts.actionError, error.localizedDescription)
            }
            settleSaving(sent, saved: saved)
        }
    }

    /// The save of `sent` answered: a refusal turns Apply on again; a success narrows the draft by what the settings
    /// already hold. Nothing when another Apply or the window closing came first.
    private func settleSaving(_ sent: SettingsDraft, saved: Bool) {
        guard applying == sent else { return }
        if !saved {
            applying = .none
        } else if let config {
            narrow(config)
        }
        showSettings()
    }

    /// The saved settings arrived: what they already hold leaves the draft and the draft being saved.
    private func narrow(_ config: AppConfig) {
        draft = draft.against(config, savedDefault: savedDefaultId)
        applying = applying.against(config, savedDefault: savedDefaultId)
    }

    func showSettings() {
        updateSearch()
        updateSubscriptions()
        updateVersions()
        updateConfigurations()
        loadBrowsersIfNeeded()
    }

    // MARK: Language, system, folders

    public var shownLanguage: Language { draft.language ?? config?.language ?? .en }

    public func chooseLanguage(_ language: Language) {
        change { $0.with(language: language) }
    }

    public var folderPinned: Bool { (draft.folder.map { $0.folder } ?? config?.pinnedFolder) != nil }
    public var lastFolderText: String { config?.lastFolder ?? config?.home ?? "" }
    public var pinnedFolderText: String {
        (draft.folder.map { $0.folder } ?? config?.pinnedFolder) ?? config?.defaultFolder ?? ""
    }

    public func useLastFolder() { change { $0.with(folder: FolderPin(folder: nil)) } }

    public func pinFolder() {
        let folder = pinnedFolderText
        change { $0.with(folder: FolderPin(folder: folder)) }
    }

    public func chooseFolder() {
        Task {
            guard let folder = await actions?.pickFolder(texts.chooseFolder) else { return }
            change { $0.with(folder: FolderPin(folder: folder)) }
        }
    }

    public func openDataFolder() { actions?.openDataFolder() }
}

extension SettingsDraft {
    func with(language: Language? = nil, folder: FolderPin? = nil, view: ViewChoice? = nil, tiles: TileLooks? = nil,
              history: HistoryFolders? = nil, versions: VersionChoices?? = .none, launch: LaunchConfigs?? = .none,
              defaultChoice: DefaultChoice? = nil, methods: LaunchMethods? = nil,
              stop: StopAction? = nil, agentTokens: [AgentToken]? = nil, hidden: [String]? = nil, telemetry: [String]? = nil,
              browsers: [SubscriptionBrowser]?? = .none) -> SettingsDraft
    {
        SettingsDraft(language: language ?? self.language, default: defaultChoice ?? self.default,
                      folder: folder ?? self.folder, terminal: terminal, hotkeys: hotkeys, view: view ?? self.view,
                      tiles: tiles ?? self.tiles, history: history ?? self.history,
                      versions: versions ?? self.versions, launch: launch ?? self.launch, terminalApp: terminalApp,
                      methods: methods ?? self.methods, stop: stop ?? self.stop,
                      agentTokens: agentTokens ?? self.agentTokens, hidden: hidden ?? self.hidden,
                      telemetry: telemetry ?? self.telemetry, browsers: browsers ?? self.browsers)
    }
}
