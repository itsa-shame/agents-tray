using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of Settings › Launch › Folders: shown in "New agent in" (unticked = hidden), the folder, when an agent last
///     started there as far as the tray knows ("—" when it does not). The default folder is always shown.
/// </summary>
public sealed record LaunchFolderRow(
    string Folder,
    bool IsDefault,
    bool IsShown,
    DateTimeOffset? LastUsed,
    string LastUsedText,
    ICommand ToggleShown)
{
    public bool CanHide => !IsDefault;
}
