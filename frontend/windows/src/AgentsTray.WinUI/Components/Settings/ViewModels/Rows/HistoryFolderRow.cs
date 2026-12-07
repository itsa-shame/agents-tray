using System.Windows.Input;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the history's project folders: pinned (its tab first), shown (unticked = hidden from the history),
///     the folder.
/// </summary>
public sealed record HistoryFolderRow(
    string Folder,
    bool IsPinned,
    bool IsShown,
    ICommand TogglePin,
    ICommand ToggleShown);