using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>The keys of what a search can mark: a section, or one agent or shortcut row.</summary>
public static class SettingsKeys
{
    public const string Language = "language";
    public const string DataFolder = "dataFolder";
    public const string Subscriptions = "subscriptions";
    public const string DefaultFolder = "defaultFolder";
    public const string Terminal = "terminal";
    public const string TerminalApp = "terminalApp";
    public const string Shortcuts = "shortcuts";
    public const string TileView = "tileView";
    public const string Tiles = "tiles";
    public const string HistoryFolders = "historyFolders";
    public const string Installs = "installs";
    public const string Freeze = "freeze";
    public const string Configurations = "configurations";
    public const string Mcp = "mcp";
    public const string Telemetry = "telemetry";
    public const string Methods = "methods";
    public const string Machines = "machines";
    public const string FolderSync = "folderSync";
    public const string Mutagen = "mutagen";
    public const string Memory = "memory";
    public const string Toolkit = "toolkit";

    public static string Agent(string id)
    {
        return "agent:" + id;
    }

    /// <summary>A subscription's row on the tiles page.</summary>
    public static string Tile(string id)
    {
        return "tile:" + id;
    }

    public static string Shortcut(HotkeyAction action)
    {
        return "shortcut:" + Hotkeys.Code(action);
    }
}