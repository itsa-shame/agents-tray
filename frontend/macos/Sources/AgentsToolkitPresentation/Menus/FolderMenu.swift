import AgentsToolkitProtocol
import Foundation

/// A folder of the card's "New agent in" menu: the default one first (bold, never hidden).
public struct FolderMenuRow: Identifiable {
    public let index: Int
    public let folder: String
    public let isDefault: Bool
    public let start: @MainActor () -> Void
    /// Leaves the folder out of "New agent in" (saved at once); nil for the default folder.
    public let hide: (@MainActor () -> Void)?

    public var id: Int { index }
}

/// The card's "New agent in" menu (C#'s FolderMenuModel): the folders to start in, which a search narrows and each of
/// which but the default can be hidden, then the rest of the menu (Choose folder…, the default folder, a tile's
/// configuration and launch method). Ids as on Windows: the search `folder-search`, a folder's row `folder:<n>` and
/// its hide button `folder-hide:<n>`, n being its place in the whole list.
public struct FolderMenuModel {
    public let folders: [FolderMenuRow]
    public let rest: [MenuEntry]
    public let searchPlaceholder: String
    public let hideTip: String
    public let noMatch: String

    /// The folders the search leaves (case aside, anywhere in the path), the ones hidden meanwhile left out.
    public func matching(_ query: String, hidden: Set<String>) -> [FolderMenuRow] {
        let text = query.trimmingCharacters(in: .whitespaces).lowercased()
        return folders.filter { !hidden.contains($0.folder) && (text.isEmpty || $0.folder.lowercased().contains(text)) }
    }
}

extension CardMenus {
    /// The card's "New agent in": the folders with a search over them and a hide button on each but the default one,
    /// then the rest (as `folders` has it after its folders).
    public static func folderMenu(_ config: AppConfig, texts: Texts, recentFolders: [String],
                                  start: @escaping @MainActor (String) -> Void,
                                  choose: @escaping @MainActor () -> Void,
                                  hide: @escaping @MainActor (String) -> Void,
                                  actions: any CardActions, configurations: [MenuEntry]? = nil,
                                  launchMethods: [MenuEntry]? = nil) -> FolderMenuModel
    {
        var rows: [FolderMenuRow] = []
        for (index, folder) in FolderChoices.startIn(config, recentFolders: recentFolders).enumerated() {
            let startHere: @MainActor () -> Void = { start(folder) }
            var hideHere: (@MainActor () -> Void)?
            if index > 0 { hideHere = { @MainActor in hide(folder) } }
            rows.append(FolderMenuRow(index: index, folder: folder, isDefault: index == 0, start: startHere,
                                      hide: hideHere))
        }
        let all = folders(config, texts: texts, recentFolders: recentFolders, start: start, choose: choose,
                          actions: actions, configurations: configurations, launchMethods: launchMethods)
        // The rest: what follows the folders and their separator.
        let rest = Array(all.dropFirst(rows.count + 1))
        return FolderMenuModel(folders: rows, rest: rest, searchPlaceholder: texts.searchFolders,
                               hideTip: texts.hideFolder, noMatch: texts.noFolderMatches)
    }
}
