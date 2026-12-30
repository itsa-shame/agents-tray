import AgentsToolkitProtocol
import Foundation

/// A node of the settings tree: a section (listing its pages) or a page.
public struct SettingsNode: Sendable, Hashable {
    public let page: SettingsPage
    public let parent: SettingsPage?
    public let depth: Int
    public let isGroup: Bool
}

/// The settings tree, like an IDE's: sections with pages under them, in navigation order. A page with settings of its
/// own can have pages under it too (Machines). Pages macOS lacks (the terminal ones) are left out, and the shortcuts
/// page where global shortcuts are not offered.
public enum SettingsTree {
    private static let definitions: [(page: SettingsPage, parent: SettingsPage?, isGroup: Bool)] = [
        (.appearance, nil, true), (.language, .appearance, false), (.tiles, .appearance, false),
        (.system, .appearance, false),
        (.agents, nil, true), (.subscriptions, .agents, false), (.versions, .agents, false),
        (.configurations, .agents, false), (.telemetry, .agents, false), (.memory, .agents, false), (.toolkit, .agents, false),
        (.mcp, .agents, false),
        (.machines, nil, false), (.folderSync, .machines, false), (.mutagen, .machines, false),
        (.launch, nil, true), (.method, .launch, false), (.folders, .launch, false),
        (.history, nil, false), (.shortcuts, nil, false)
    ]

    public static func nodes(shortcuts: Bool) -> [SettingsNode] {
        let available = definitions.filter { $0.page != .shortcuts || shortcuts }
        return available.filter { definition in
            !definition.isGroup || available.contains { $0.parent == definition.page }
        }.map { SettingsNode(page: $0.page, parent: $0.parent, depth: $0.parent == nil ? 0 : 1, isGroup: $0.isGroup) }
    }

    /// The sections above `page`, its parent first.
    public static func ancestors(_ nodes: [SettingsNode], _ page: SettingsPage) -> [SettingsPage] {
        var result: [SettingsPage] = []
        var parent = nodes.first { $0.page == page }?.parent
        while let id = parent {
            result.append(id)
            parent = nodes.first { $0.page == id }?.parent
        }
        return result
    }

    /// The sections above the page and the page, top first (the breadcrumbs).
    public static func path(_ nodes: [SettingsNode], _ page: SettingsPage) -> [SettingsPage] {
        nodes.contains { $0.page == page } ? ancestors(nodes, page).reversed() + [page] : []
    }

    public static func firstPage(_ nodes: [SettingsNode]) -> SettingsPage {
        nodes.first { !$0.isGroup }?.page ?? .subscriptions
    }

    public static func title(_ t: Texts, _ page: SettingsPage) -> String {
        switch page {
        case .appearance: t.settingsAppearance
        case .language: t.languageMenu
        case .tiles: t.settingsTiles
        case .system: t.settingsSystem
        case .agents: t.settingsAgents
        case .subscriptions: t.subscriptions
        case .versions: t.settingsVersions
        case .configurations: t.settingsConfigurations
        case .telemetry: t.settingsTelemetry
        case .memory: t.settingsMemory
        case .toolkit: t.settingsToolkit
        case .mcp: t.settingsMcp
        case .machines: t.settingsMachines
        case .folderSync: t.settingsFolderSync
        case .mutagen: t.settingsMutagen
        case .launch: t.settingsLaunch
        case .method: t.settingsMethod
        case .folders: t.settingsFolders
        case .history: t.settingsHistory
        case .shortcuts: t.hotkeysTitle
        }
    }
}

/// The keys of the settings the search can hit, so a page marks its hits.
public enum SettingsKey {
    public static let language = "language"
    public static let dataFolder = "dataFolder"
    public static let subscriptions = "subscriptions"
    public static let defaultFolder = "defaultFolder"
    public static let shortcuts = "shortcuts"
    public static let tileView = "tileView"
    public static let tiles = "tiles"
    public static let historyFolders = "historyFolders"
    public static let installs = "installs"
    public static let freeze = "freeze"
    public static let configurations = "configurations"
    public static let methods = "methods"
    public static let machines = "machines"
    public static let folderSync = "folderSync"
    public static let mutagen = "mutagen"
    public static let memory = "memory"
    public static let toolkit = "toolkit"
    public static let mcp = "mcp"
    public static let telemetry = "telemetry"

    public static func agent(_ id: String) -> String { "agent:" + id }
    public static func tile(_ id: String) -> String { "tile:" + id }
}

/// What a query keeps: the pages shown in the tree (with their sections), the pages hit, the keys hit.
public struct SettingsMatch: Sendable {
    public let pages: [SettingsPage]
    public let hits: [SettingsPage]
    public let keys: Set<String>
}

/// The settings search: every word of the query in a page's or a setting's texts, in both languages.
public enum SettingsSearch {
    public struct Entry: Sendable {
        let page: SettingsPage
        let key: String?
        let text: String
    }

    public static func index(_ nodes: [SettingsNode], subscriptions: [(id: String, name: String)]) -> [Entry] {
        nodes.flatMap { entries($0.page, subscriptions) }
    }

    public static func match(_ nodes: [SettingsNode], _ index: [Entry], query: String) -> SettingsMatch {
        let all = nodes.map(\.page)
        let terms = fold(query).split(whereSeparator: \.isWhitespace).map(String.init)
        if terms.isEmpty { return SettingsMatch(pages: all, hits: all, keys: []) }

        let hits = index.filter { entry in terms.allSatisfy { fold(entry.text).contains($0) } }
        let hitPages = Set(hits.map(\.page))
        // A section that matched brings its pages (a page with pages under it, like Machines, does not: each of them
        // has settings of its own to match by); every hit brings the sections above it.
        let sections = Set(nodes.filter { $0.isGroup && hitPages.contains($0.page) }.map(\.page))
        let found = Set(all.filter { page in
            hitPages.contains(page) || SettingsTree.ancestors(nodes, page).contains(where: sections.contains)
        })
        let kept = found.union(found.flatMap { SettingsTree.ancestors(nodes, $0) })
        return SettingsMatch(pages: all.filter(kept.contains), hits: all.filter(found.contains),
                             keys: Set(hits.compactMap(\.key)))
    }

    public static func fold(_ text: String) -> String {
        text.lowercased().replacingOccurrences(of: "ё", with: "е")
    }

    private static func entries(_ page: SettingsPage, _ subscriptions: [(id: String, name: String)]) -> [Entry] {
        var entries = [Entry(page: page, key: nil, text: both { "\(SettingsTree.title($0, page)) \(titleWords($0, page))" })]
        func add(_ key: String, _ text: (Texts) -> String) { entries.append(Entry(page: page, key: key, text: both(text))) }
        switch page {
        case .language:
            add(SettingsKey.language) { "\($0.languageMenu) \($0.languageName) \($0.searchWordsLanguage)" }
        case .tiles:
            add(SettingsKey.tileView) {
                "\($0.tileViewTitle) \($0.viewAuto) \($0.viewAutoDetail) \($0.viewTiles) \($0.viewIcons) \($0.viewList) \($0.searchWordsTileView)"
            }
            add(SettingsKey.tiles) {
                "\($0.tilesTitle) \($0.tilesHelp) \($0.columnShown) \($0.columnBackground) \($0.showAllTiles) \($0.searchWordsTiles)"
            }
            entries += subscriptions.map { Entry(page: page, key: SettingsKey.tile($0.id), text: $0.name) }
        case .system:
            add(SettingsKey.dataFolder) { "\($0.dataFolder) \($0.dataFolderHelp) \($0.openButton) \($0.searchWordsDataFolder)" }
        case .subscriptions:
            add(SettingsKey.subscriptions) {
                "\($0.subscriptions) \($0.subscriptionsHelp) \($0.addClaudeSubscription) \($0.renameAccount) \($0.removeAccount) \($0.searchWordsAgents)"
            }
            entries += subscriptions.map { Entry(page: page, key: SettingsKey.agent($0.id), text: $0.name) }
        case .versions:
            add(SettingsKey.installs) {
                "\($0.installsField) \($0.installsHelp) \($0.versionTitle) \($0.switchField) \($0.columnMethod) \($0.installTitle) \($0.installField) \($0.uninstallButton) \($0.searchWordsVersions)"
            }
            add(SettingsKey.freeze) { "\($0.updatesTitle) \($0.freezeUpdates)" }
        case .configurations:
            add(SettingsKey.configurations) {
                "\($0.configurationsField) \($0.configurationsHelp) \($0.argumentsField) \($0.environmentField) \($0.addFlag) \($0.searchWordsConfigurations)"
            }
        case .telemetry:
            add(SettingsKey.telemetry) { "\($0.telemetryField) \($0.searchWordsTelemetry)" }
        case .memory:
            add(SettingsKey.memory) {
                "\($0.memoryHelp) \($0.memoryEnable) \($0.memoryStateField) \($0.memoryDataField) \($0.memoryImportTitle) \($0.memoryImportFind) \($0.memoryImportRun) \($0.searchWordsMemory)"
            }
        case .toolkit:
            add(SettingsKey.toolkit) {
                "\($0.toolkitHelp) \($0.toolkitEnable) \($0.toolkitSubscriptionsField) \($0.toolkitConflictsTitle) \($0.searchWordsToolkit)"
            }
        case .mcp:
            add(SettingsKey.mcp) {
                "\($0.tokensField) \($0.agentsOpenSessions) \($0.agentsSendPrompts) \($0.agentsRunHeadless) \($0.searchWordsMcp)"
            }
        case .machines:
            add(SettingsKey.machines) {
                "\($0.machinesField) \($0.machinesHelp) \($0.addMachine) \($0.cleanMachine) \($0.updateMachine) \($0.searchWordsMachines)"
            }
        case .folderSync:
            add(SettingsKey.folderSync) {
                "\($0.machineFoldersField) \($0.machineFoldersHelp) \($0.addFolderMapping) \($0.unmapFolder) \($0.exchangeNow) \($0.conflictsField) \($0.ignoresField) \($0.searchWordsFolderSync)"
            }
        case .mutagen:
            add(SettingsKey.mutagen) {
                "\($0.mutagenHelp) \($0.mutagenSessionsField) \($0.mutagenDaemonField) \($0.searchWordsMutagen)"
            }
        case .method:
            add(SettingsKey.methods) {
                "\($0.methodScopeField) \($0.methodScopeAll) \($0.methodsField) \($0.methodHelp) \($0.installPlugin) \($0.methodSubscriptionsHelp) \($0.stopActionField) \($0.searchWordsMethod)"
            }
        case .folders:
            add(SettingsKey.defaultFolder) {
                "\($0.defaultFolderMenu) \($0.lastUsedFolder) \($0.alwaysFolder) \($0.chooseFolder) \($0.searchWordsFolders)"
            }
        case .history:
            add(SettingsKey.historyFolders) {
                "\($0.historyFoldersTitle) \($0.historyFoldersHelp) \($0.columnPinned) \($0.columnShown) \($0.addHistoryFolder) \($0.searchWordsHistory)"
            }
        case .shortcuts:
            add(SettingsKey.shortcuts) { "\($0.hotkeysTitle) \($0.hotkeysHelp) \($0.searchWordsShortcuts)" }
        default:
            break
        }
        return entries
    }

    private static func titleWords(_ t: Texts, _ page: SettingsPage) -> String {
        switch page {
        case .appearance: t.searchWordsAppearance
        case .system: t.searchWordsSystem
        case .launch: t.searchWordsLaunch
        default: ""
        }
    }

    private static func both(_ text: (Texts) -> String) -> String {
        "\(text(.english)) \(text(.russian))"
    }
}

extension SettingsDraft {
    public static let none = SettingsDraft()

    public var isEmpty: Bool { self == .none }

    /// The draft without what equals the saved settings; `savedDefault` is the default tile's id.
    public func against(_ config: AppConfig, savedDefault: String?) -> SettingsDraft {
        let tiles = self.tiles?.filter { config.tiles.look(for: $0.key) != $0.value }
        return SettingsDraft(
            language: language == config.language ? nil : language,
            default: `default`.flatMap { $0.id == savedDefault ? nil : $0 },
            folder: folder.flatMap { $0.folder == config.pinnedFolder ? nil : $0 },
            terminal: terminal == config.terminal ? nil : terminal,
            hotkeys: hotkeys == config.hotkeys ? nil : hotkeys,
            view: view.flatMap { $0.mode == config.subscriptionView ? nil : $0 },
            tiles: tiles?.isEmpty == false ? tiles : nil,
            history: history == config.history ? nil : history,
            versions: versions?.against(config.versions),
            launch: launch == config.launchConfigs ? nil : launch,
            terminalApp: terminalApp.flatMap { $0.app == config.terminalApp ? nil : $0 },
            methods: methods == config.launchMethods ? nil : methods,
            stop: stop == config.stopAction ? nil : stop,
            agentTokens: agentTokens.flatMap { $0.isSame(as: config.agentTokens) ? nil : $0 },
            hidden: hidden.flatMap { HiddenFolders.equal($0, config.hiddenFolders) ? nil : $0 },
            telemetry: telemetry.flatMap { TelemetrySwitches.equal($0, config.telemetry) ? nil : $0 },
            browsers: browsers.flatMap { Set($0) == Set(config.browsers) ? nil : $0 })
    }

    /// A tile's look as the settings show it: the drafted one, else the saved one.
    public func lookOf(_ config: AppConfig, _ id: String) -> TileLook {
        tiles?[id] ?? config.tiles.look(for: id)
    }
}
