import AgentsToolkitProtocol
import Foundation

/// A tab of the history: every folder (`folder` nil) or one project folder.
public struct SearchTab: Sendable, Hashable, Identifiable {
    public let folder: String?
    public let label: String
    public let count: Int
    public let isSelected: Bool
    public var isPinned = false

    public var id: String { folder ?? "all" }
}

/// What the history shows for a query, a tab and a page.
public struct SearchResults: Sendable {
    public let tabs: [SearchTab]
    /// The selected tab's matches on the page, newest first.
    public let results: [RecentSession]
    /// Every match of the selected tab.
    public let total: Int
    public var page = 0
    public var pageCount = 1
}

/// Searches finished sessions: every term of the query appears (case and accents ignored) in the title, the folder, the
/// prompts or the agent's name. Tabs are the project folders: the pinned ones right after "All" in pin order (shown
/// even without matches), then the others by their newest session, hidden without matches unless selected. A hidden
/// folder leaves the history with its sessions. The selected tab's matches come in pages.
public enum SessionSearch {
    public static func terms(_ query: String) -> [String] {
        query.split(whereSeparator: \.isWhitespace).map(String.init)
    }

    public static func matches(_ session: RecentSession, terms: [String]) -> Bool {
        terms.allSatisfy { term in
            [session.title, session.cwd, session.promptText, session.agent.displayName].contains { contains($0, term) }
        }
    }

    public static func view(_ sessions: [RecentSession], query: String, folder: String?, pageSize: Int, allLabel: String,
                            page: Int = 0, folders: HistoryFolders = HistoryFolders()) -> SearchResults
    {
        let visible = sessions.filter { !folders.isHidden($0.cwd) }
        let selected = folder.flatMap { folders.isHidden($0) ? nil : HistoryFolders.key($0) }
        let terms = terms(query)
        let matched = visible.filter { matches($0, terms: terms) }
        var counts: [String: Int] = [:]
        for session in matched { counts[HistoryFolders.key(session.cwd).lowercased(), default: 0] += 1 }

        let all = folderTabs(visible)
        let pinned = (folders.pinned ?? []).compactMap { pin in all.first { same($0.key, pin) } }
        var tabs = [SearchTab(folder: nil, label: allLabel, count: matched.count, isSelected: selected == nil)]
        tabs += pinned.map { tab($0, counts, selected, pinned: true) }
        tabs += all.filter { folder in
            !pinned.contains { same($0.key, folder.key) }
                && (counts[folder.key.lowercased()] != nil || selected.map { same($0, folder.key) } == true)
        }.map { tab($0, counts, selected, pinned: false) }

        let shown = matched.filter { session in selected.map { same(HistoryFolders.key(session.cwd), $0) } ?? true }
            .sorted { $0.lastActivity > $1.lastActivity }
        let size = max(1, pageSize)
        let pageCount = max(1, (shown.count + size - 1) / size)
        let current = min(max(page, 0), pageCount - 1)
        var results = SearchResults(tabs: tabs, results: Array(shown.dropFirst(current * size).prefix(size)),
                                    total: shown.count)
        results.page = current
        results.pageCount = pageCount
        return results
    }

    private static func tab(_ folder: (key: String, label: String), _ counts: [String: Int], _ selected: String?,
                            pinned: Bool) -> SearchTab
    {
        var tab = SearchTab(folder: folder.key, label: folder.label, count: counts[folder.key.lowercased()] ?? 0,
                            isSelected: selected.map { same($0, folder.key) } ?? false)
        tab.isPinned = pinned
        return tab
    }

    private static func contains(_ text: String, _ term: String) -> Bool {
        text.range(of: term, options: [.caseInsensitive, .diacriticInsensitive]) != nil
    }

    private static func same(_ first: String, _ second: String) -> Bool {
        HistoryFolders.key(first).caseInsensitiveCompare(HistoryFolders.key(second)) == .orderedSame
    }

    /// Every folder once, by its newest session first; its label is its name, or its parent and name when another
    /// folder has the same name.
    private static func folderTabs(_ sessions: [RecentSession]) -> [(key: String, label: String)] {
        var newest: [String: (key: String, date: Date)] = [:]
        for session in sessions {
            let key = HistoryFolders.key(session.cwd)
            let lower = key.lowercased()
            if let known = newest[lower], known.date >= session.lastActivity { continue }
            newest[lower] = (newest[lower]?.key ?? key, session.lastActivity)
        }
        let ordered = newest.values.sorted { $0.date > $1.date }.map(\.key)
        var nameCounts: [String: Int] = [:]
        for key in ordered { nameCounts[folderName(of: key).lowercased(), default: 0] += 1 }
        return ordered.map { key in
            let name = folderName(of: key)
            return (key, (nameCounts[name.lowercased()] ?? 0) > 1 ? tail(key, name) : name)
        }
    }

    /// The folder's last two segments as the path spells them ("Projects/site").
    private static func tail(_ folder: String, _ name: String) -> String {
        let parent = folder.dropLast(name.count + 1)
        guard let slash = parent.lastIndex(where: { $0 == "/" || $0 == "\\" }) else { return name }
        return String(folder[folder.index(after: slash)...])
    }
}

/// The page numbers a pager shows (0-based): the first, the last, the current one and its neighbours, nil for a gap.
public enum Pager {
    public static func pages(current: Int, count: Int) -> [Int?] {
        if count <= 1 { return [0] }
        let shown = Set([0, count - 1] + [current - 1, current, current + 1].filter { $0 >= 0 && $0 < count }).sorted()
        var pages: [Int?] = []
        var previous: Int?
        for page in shown {
            if let last = previous, page - last == 2 {
                pages.append(last + 1)
            } else if let last = previous, page - last > 2 {
                pages.append(nil)
            }
            pages.append(page)
            previous = page
        }
        return pages
    }
}

extension HistoryFolders {
    /// A folder without a trailing separator, so "/site/" and "/site" are one folder.
    public static func key(_ folder: String) -> String {
        var trimmed = folder
        while trimmed.hasSuffix("/") || trimmed.hasSuffix("\\") { trimmed.removeLast() }
        return trimmed.isEmpty ? folder : trimmed
    }

    public func isPinned(_ folder: String) -> Bool {
        (pinned ?? []).contains { Self.key($0).caseInsensitiveCompare(Self.key(folder)) == .orderedSame }
    }

    public func isHidden(_ folder: String) -> Bool {
        (hidden ?? []).contains { Self.key($0).caseInsensitiveCompare(Self.key(folder)) == .orderedSame }
    }

    /// Pinned after the others (a hidden folder is shown again).
    public func pin(_ folder: String) -> HistoryFolders {
        HistoryFolders(pinned: (pinned ?? []) + [folder], hidden: without(hidden, folder))
    }

    public func unpin(_ folder: String) -> HistoryFolders {
        HistoryFolders(pinned: without(pinned, folder), hidden: hidden ?? [])
    }

    /// Hidden (a pinned folder is unpinned).
    public func hide(_ folder: String) -> HistoryFolders {
        HistoryFolders(pinned: without(pinned, folder), hidden: (hidden ?? []) + [folder])
    }

    public func show(_ folder: String) -> HistoryFolders {
        HistoryFolders(pinned: pinned ?? [], hidden: without(hidden, folder))
    }

    private func without(_ folders: [String]?, _ folder: String) -> [String] {
        (folders ?? []).filter { Self.key($0).caseInsensitiveCompare(Self.key(folder)) != .orderedSame }
    }
}
