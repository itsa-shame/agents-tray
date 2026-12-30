import AgentsToolkitProtocol
import Foundation

/// How Settings › Launch › Folders orders its table (C#'s LaunchFolderSort).
public enum LaunchFolderSort: Sendable {
    /// As "New agent in" lists them: the default folder, the last, the recent ones, then the hidden ones.
    case recent
    case folderAscending
    case folderDescending
    /// The latest use first; folders without a known use after them, in the menu's order.
    case usedNewest
    /// The earliest use first; folders without a known use after them, in the menu's order.
    case usedOldest
}

/// A row of Settings › Launch › Folders: shown in "New agent in" (unticked = hidden), the folder, when an agent last
/// started there as far as the tray knows ("—" when it does not). The default folder is always shown.
public struct LaunchFolderRow: Sendable, Hashable, Identifiable {
    public let folder: String
    public let isDefault: Bool
    public let isShown: Bool
    public let lastUsed: Date?
    public let lastUsedText: String

    public var id: String { folder }
    public var canHide: Bool { !isDefault }
}

/// The table's orders (C#'s LaunchFolderSorts): each keeps the menu's order for ties.
public enum LaunchFolderSorts {
    public static func apply(_ rows: [LaunchFolderRow], _ sort: LaunchFolderSort) -> [LaunchFolderRow] {
        let indexed = Array(rows.enumerated())
        func stable(_ before: (LaunchFolderRow, LaunchFolderRow) -> Bool?) -> [LaunchFolderRow] {
            indexed.sorted { first, second in before(first.element, second.element) ?? (first.offset < second.offset) }
                .map(\.element)
        }
        switch sort {
        case .recent:
            return rows
        case .folderAscending:
            return stable { first, second in
                let order = first.folder.localizedCaseInsensitiveCompare(second.folder)
                return order == .orderedSame ? nil : order == .orderedAscending
            }
        case .folderDescending:
            return stable { first, second in
                let order = first.folder.localizedCaseInsensitiveCompare(second.folder)
                return order == .orderedSame ? nil : order == .orderedDescending
            }
        case .usedNewest, .usedOldest:
            let newest = sort == .usedNewest
            return stable { first, second in
                switch (first.lastUsed, second.lastUsed) {
                case let (first?, second?): first == second ? nil : (newest ? first > second : first < second)
                case (.some, .none): true
                case (.none, .some): false
                case (.none, .none): nil
                }
            }
        }
    }
}

extension SettingsModel {
    static let noDate = "—"

    /// The folders "New agent in" knows (the default one, the last and the recent ones, the hidden ones), each shown or
    /// hidden there, narrowed by the table's search and in its order.
    public var launchFolderRows: [LaunchFolderRow] {
        guard let saved = config else { return [] }
        let hidden = shownHiddenFolders
        let pinned = draft.folder.map { $0.folder } ?? saved.pinnedFolder
        let shown = AppConfig(language: saved.language, home: saved.home, terminal: saved.terminal,
                              terminalApp: saved.terminalApp, defaultAgent: saved.defaultAgent, pinnedFolder: pinned,
                              lastFolder: saved.lastFolder, hotkeys: saved.hotkeys,
                              subscriptionView: saved.subscriptionView, tiles: saved.tiles, history: saved.history,
                              pinnedSessions: saved.pinnedSessions, versions: saved.versions,
                              launchConfigs: saved.launchConfigs, launchMethods: saved.launchMethods,
                              stopAction: saved.stopAction, agentTokens: saved.agentTokens, hiddenFolders: hidden,
                              telemetry: saved.telemetry)
        let filter = launchFolderFilter.trimmingCharacters(in: .whitespaces).lowercased()
        let now = Date()
        let rows = FolderChoices.known(shown, recentFolders: recentLaunchFolders).enumerated().compactMap { index, folder in
            guard filter.isEmpty || folder.lowercased().contains(filter) else { return nil as LaunchFolderRow? }
            let used = folderUses[HiddenFolders.key(folder).lowercased()]
            return LaunchFolderRow(folder: folder, isDefault: index == 0,
                                   isShown: index == 0 || !HiddenFolders.contains(hidden, folder), lastUsed: used,
                                   lastUsedText: used.map {
                                       Texts.format(texts.ago, Formatting.duration(from: $0, to: now, texts))
                                   } ?? Self.noDate)
        }
        return LaunchFolderSorts.apply(rows, launchFolderSort)
    }

    /// The search leaves no folder.
    public var hasNoLaunchFolderMatch: Bool {
        launchFolderRows.isEmpty && !launchFolderFilter.trimmingCharacters(in: .whitespaces).isEmpty
    }

    /// The folder column's header with its sort mark (▲ or ▼ while the table is sorted by it).
    public var folderColumnText: String {
        let mark = launchFolderSort == .folderAscending ? " ▲" : launchFolderSort == .folderDescending ? " ▼" : ""
        return texts.columnFolder + mark
    }

    /// The last-use column's header with its sort mark (▼ newest first, ▲ oldest first).
    public var useColumnText: String {
        let mark = launchFolderSort == .usedNewest ? " ▼" : launchFolderSort == .usedOldest ? " ▲" : ""
        return texts.columnLastUsed + mark
    }

    public func sortLaunchFoldersByFolder() {
        launchFolderSort = launchFolderSort == .folderAscending ? .folderDescending : .folderAscending
    }

    public func sortLaunchFoldersByUse() {
        launchFolderSort = launchFolderSort == .usedNewest ? .usedOldest : .usedNewest
    }

    /// A row's check box: shows or hides the folder in "New agent in" (the default folder stays shown).
    public func toggleLaunchFolder(_ folder: String) {
        guard let saved = config else { return }
        let defaultFolder = (draft.folder.map { $0.folder } ?? saved.pinnedFolder) ?? saved.lastFolder ?? saved.home
        guard !FolderChoices.same(defaultFolder, folder) else { return }
        let hidden = shownHiddenFolders
        let changed = HiddenFolders.contains(hidden, folder)
            ? HiddenFolders.show(hidden, folder) : HiddenFolders.hide(hidden, folder)
        change { $0.with(hidden: changed) }
    }

    /// The recent folders "New agent in" offers and when an agent last started in each on this computer, by folder key.
    public func launchFolders(_ recent: [String], uses: [String: Date]) {
        if recent != recentLaunchFolders { recentLaunchFolders = recent }
        let keyed = Dictionary(uses.map { (HiddenFolders.key($0.key).lowercased(), $0.value) },
                               uniquingKeysWith: { max($0, $1) })
        if keyed != folderUses { folderUses = keyed }
    }

    var shownHiddenFolders: [String] { draft.hidden ?? config?.hiddenFolders ?? [] }
}
