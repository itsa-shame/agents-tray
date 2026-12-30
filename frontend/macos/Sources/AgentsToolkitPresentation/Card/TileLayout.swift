import AgentsToolkitProtocol

/// The subscriptions' layout in the chosen view, or by their number until one is chosen: up to `rowMax` tiles, up to
/// `twoRowsMax` icons, more the list. Tiles past `rowMax` turn pages of `rowMax`; icons past `twoRowsMax` scroll.
public struct TileLayout: Sendable, Hashable {
    public static let rowMax = 4
    public static let iconsPerRow = 8
    public static let twoRowsMax = 2 * iconsPerRow

    public let mode: TileMode
    /// How many tiles or icons each row holds, top to bottom; empty for the list.
    public let rows: [Int]

    private var total: Int { rows.reduce(0, +) }

    /// The icons are wider than the tile area, so they scroll sideways.
    public var scrolls: Bool { mode == .twoRows && total > Self.twoRowsMax }

    /// Tiles: pages of `rowMax`; icons and the list: one page.
    public var pageCount: Int { mode == .row && total > Self.rowMax ? (total + Self.rowMax - 1) / Self.rowMax : 1 }

    /// The view while none is chosen: the one the number fits without scrolling.
    public static func defaultView(_ count: Int) -> TileMode {
        count <= rowMax ? .row : count <= twoRowsMax ? .twoRows : .list
    }

    public static func of(count: Int, view: TileMode) -> TileLayout {
        if count <= 0 { return TileLayout(mode: view, rows: []) }
        switch view {
        case .row: return TileLayout(mode: .row, rows: [count])
        case .twoRows: return TileLayout(mode: .twoRows, rows: [(count + 1) / 2, count / 2].filter { $0 > 0 })
        default: return TileLayout(mode: .list, rows: [])
        }
    }

    /// The view to switch to once, when the number just grew past a limit of the current one; nil otherwise.
    public static func autoSwitch(previous: Int, count: Int, view: TileMode) -> TileMode? {
        if view == .list { return nil }
        if previous <= twoRowsMax && count > twoRowsMax { return .list }
        if view == .row && previous <= rowMax && count > rowMax { return .twoRows }
        return nil
    }

    public func pageOf(_ index: Int) -> Int {
        mode == .row ? clampPage(index / Self.rowMax) : 0
    }

    public func clampPage(_ page: Int) -> Int {
        min(max(page, 0), pageCount - 1)
    }

    /// The rows `page` shows: tiles a row of that page's items, icons all their rows, the list none.
    public func pageRows<T>(_ items: [T], page: Int) -> [[T]] {
        switch mode {
        case .row where !rows.isEmpty:
            return [Array(items.dropFirst(clampPage(page) * Self.rowMax).prefix(Self.rowMax))]
        case .twoRows:
            return split(items)
        default:
            return []
        }
    }

    public func split<T>(_ items: [T]) -> [[T]] {
        var start = 0
        return rows.map { length in
            defer { start += length }
            return Array(items.dropFirst(start).prefix(length))
        }
    }

    /// The list's search: every word of the query in the subscription's name, agent or plan, case aside.
    public static func matches(_ row: AccountRow, query: String) -> Bool {
        let text = [row.name, row.agent.displayName, row.planName].joined(separator: " ")
        return query.split(separator: " ").allSatisfy { text.localizedCaseInsensitiveContains($0) }
    }
}
