import AgentsToolkitProtocol
import Foundation

/// A subscription's row on the tiles page.
public struct TileSettingsRow: Sendable, Hashable, Identifiable {
    public let id: String
    public let name: String
    public let agent: AgentKind
    public let isShown: Bool
    public let color: TileColor
    public let isSelected: Bool
    public let isMatch: Bool
}

/// A project folder's row on the history page.
public struct HistoryFolderRow: Sendable, Hashable, Identifiable {
    public let folder: String
    public let isPinned: Bool
    public let isShown: Bool

    public var id: String { folder }
}

/// The tiles page (how the card shows the subscriptions; each subscription's tile shown or hidden, its background) and
/// the history page (project folders pinned or hidden).
extension SettingsModel {
    // MARK: Tiles

    /// The view as drafted or saved; nil: by the number of subscriptions.
    public var shownView: TileMode? { draft.view.map { $0.mode } ?? config?.subscriptionView }

    public func chooseView(_ view: TileMode?) {
        change { $0.with(view: ViewChoice(mode: view)) }
    }

    public var tileRows: [TileSettingsRow] {
        let selected = selectedTileRowId
        return tiles.map { tile in
            let look = shownLook(tile.key)
            return TileSettingsRow(id: tile.key, name: tile.listName, agent: tile.agent, isShown: !look.hidden,
                                   color: look.color, isSelected: tile.key == selected,
                                   isMatch: isHit(SettingsKey.tile(tile.key)))
        }
    }

    public var selectedTileRowId: String? {
        if let id = selectedTileId, tiles.contains(where: { $0.key == id }) { return id }
        return tiles.first?.key
    }

    public var selectedTileColor: TileColor { selectedTileRowId.map { shownLook($0).color } ?? .none }

    public var tileBackgroundLabel: String {
        guard let id = selectedTileRowId, let tile = tiles.first(where: { $0.key == id }) else { return "" }
        return Texts.format(texts.tileBackgroundField, tile.listName)
    }

    public var canShowAllTiles: Bool { tileRows.contains { !$0.isShown } }

    public func selectTileRow(_ id: String) {
        selectedTileId = id
    }

    public func toggleTile(_ id: String) {
        selectedTileId = id
        let look = shownLook(id)
        changeTile(id, TileLook(hidden: !look.hidden, color: look.color))
    }

    public func chooseTileColor(_ color: TileColor) {
        guard let id = selectedTileRowId else { return }
        changeTile(id, TileLook(hidden: shownLook(id).hidden, color: color))
    }

    public func showAllTiles() {
        let hidden = tiles.filter { shownLook($0.key).hidden }
        change { draft in
            var looks = draft.tiles ?? [:]
            for tile in hidden { looks[tile.key] = TileLook(hidden: false, color: shownLook(tile.key).color) }
            return draft.with(tiles: looks)
        }
    }

    func shownLook(_ id: String) -> TileLook {
        config.map { draft.lookOf($0, id) } ?? TileLook()
    }

    private func changeTile(_ id: String, _ look: TileLook) {
        change { draft in
            var looks = draft.tiles ?? [:]
            looks[id] = look
            return draft.with(tiles: looks)
        }
    }

    // MARK: History

    var shownHistory: HistoryFolders { draft.history ?? config?.history ?? HistoryFolders() }

    public var historyRows: [HistoryFolderRow] {
        let history = shownHistory
        var seen = Set<String>()
        return ((history.pinned ?? []) + (history.hidden ?? []) + addedFolders + knownFolders)
            .map(HistoryFolders.key)
            .filter { seen.insert($0.lowercased()).inserted }
            .map { HistoryFolderRow(folder: $0, isPinned: history.isPinned($0), isShown: !history.isHidden($0)) }
    }

    public func toggleFolderPin(_ folder: String) {
        let history = shownHistory
        change { $0.with(history: history.isPinned(folder) ? history.unpin(folder) : history.pin(folder)) }
    }

    public func toggleFolderShown(_ folder: String) {
        let history = shownHistory
        change { $0.with(history: history.isHidden(folder) ? history.show(folder) : history.hide(folder)) }
    }

    public func addHistoryFolder() {
        Task {
            guard let folder = await actions?.pickFolder(texts.chooseFolder) else { return }
            addedFolders.append(HistoryFolders.key(folder))
        }
    }
}
