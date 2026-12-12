import Foundation

/// The folders left out of "New agent in" (C#'s HiddenFolders), AppConfig.hiddenFolders: left out of the card's folder
/// menu, the tray's submenu and the default folder's choices, and unticked in Settings › Launch › Folders; the default
/// folder itself never is. Folders compare without a trailing separator and case aside; at most `maxFolders` are kept.
public enum HiddenFolders {
    public static let maxFolders = 200

    /// A folder without a trailing separator: "/home/user/site/" and "/home/user/site" are one folder.
    public static func key(_ folder: String) -> String {
        var trimmed = folder
        while let last = trimmed.last, last == "/" || last == "\\" { trimmed.removeLast() }
        return trimmed.isEmpty ? folder : trimmed
    }

    public static func same(_ first: String, _ second: String) -> Bool {
        key(first).lowercased() == key(second).lowercased()
    }

    /// Each folder by its key, once, case aside, the first `maxFolders`.
    public static func create(_ folders: [String]) -> [String] {
        var seen = Set<String>()
        let kept = folders.map(key).filter { seen.insert($0.lowercased()).inserted }
        return Array(kept.prefix(maxFolders))
    }

    public static func contains(_ hidden: [String], _ folder: String) -> Bool {
        hidden.contains { same($0, folder) }
    }

    public static func hide(_ hidden: [String], _ folder: String) -> [String] {
        contains(hidden, folder) ? hidden : create(hidden + [folder])
    }

    public static func show(_ hidden: [String], _ folder: String) -> [String] {
        hidden.filter { !same($0, folder) }
    }

    /// By value, order and case aside.
    public static func equal(_ first: [String], _ second: [String]) -> Bool {
        Set(first.map { key($0).lowercased() }) == Set(second.map { key($0).lowercased() })
    }
}
