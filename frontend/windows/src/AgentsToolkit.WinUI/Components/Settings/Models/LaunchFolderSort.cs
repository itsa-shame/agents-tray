namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>How Settings › Launch › Folders orders its table.</summary>
public enum LaunchFolderSort
{
    /// <summary>As "New agent in" lists them: the default folder, the last, the recent ones, then the hidden ones.</summary>
    Recent,

    FolderAscending,

    FolderDescending,

    /// <summary>The latest use first; folders without a known use after them, in the menu's order.</summary>
    UsedNewest,

    /// <summary>The earliest use first; folders without a known use after them, in the menu's order.</summary>
    UsedOldest
}
