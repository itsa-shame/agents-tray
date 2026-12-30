using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

/// <summary>Settings › Launch › Folders' orders (<see cref="LaunchFolderSort" />); each keeps the menu's order for ties.</summary>
public static class LaunchFolderSorts
{
    public static IEnumerable<LaunchFolderRow> Apply(IEnumerable<LaunchFolderRow> rows, LaunchFolderSort sort)
    {
        return sort switch
        {
            LaunchFolderSort.FolderAscending => rows.OrderBy(row => row.Folder, StringComparer.OrdinalIgnoreCase),
            LaunchFolderSort.FolderDescending => rows.OrderByDescending(row => row.Folder, StringComparer.OrdinalIgnoreCase),
            LaunchFolderSort.UsedNewest => rows.OrderBy(row => row.LastUsed is null)
                .ThenByDescending(row => row.LastUsed),
            LaunchFolderSort.UsedOldest => rows.OrderBy(row => row.LastUsed is null).ThenBy(row => row.LastUsed),
            _ => rows
        };
    }
}
