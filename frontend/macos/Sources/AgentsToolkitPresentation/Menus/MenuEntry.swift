import AgentsToolkitProtocol

/// A menu as data. The app shows it natively (NSMenu); while the test engine drives, its commands become the
/// window's `menu-item:<id>` controls.
public enum MenuEntry {
    case command(MenuCommand)
    case submenu(String, [MenuEntry])
    case separator

    public static func command(_ text: String, id: String? = nil, isDefault: Bool = false, isChecked: Bool = false,
                               isEnabled: Bool = true, run: @escaping @MainActor () -> Void) -> MenuEntry
    {
        .command(MenuCommand(text: text, isDefault: isDefault, isChecked: isChecked, isEnabled: isEnabled, id: id,
                             run: run))
    }
}

public struct MenuCommand {
    public let text: String
    public var isDefault = false
    public var isChecked = false
    public var isEnabled = true
    /// What the entry stands for, never its translated text (`claude`, `tiles`): `menu-item:<id>` for the engine.
    public var id: String?
    public let run: @MainActor () -> Void
}

/// The pages of the settings, as the tree and the engine name them (`settings-nav:<page>`).
public enum SettingsPage: String, Sendable, CaseIterable {
    case appearance = "Appearance"
    case language = "Language"
    case tiles = "Tiles"
    case system = "System"
    case agents = "Agents"
    case subscriptions = "Subscriptions"
    case versions = "Versions"
    case configurations = "Configurations"
    case telemetry = "Telemetry"
    case memory = "Memory"
    case toolkit = "Toolkit"
    case mcp = "Mcp"
    case machines = "Machines"
    case folderSync = "FolderSync"
    case mutagen = "Mutagen"
    case launch = "Launch"
    case method = "Method"
    case folders = "Folders"
    case history = "History"
    case shortcuts = "Shortcuts"
}
