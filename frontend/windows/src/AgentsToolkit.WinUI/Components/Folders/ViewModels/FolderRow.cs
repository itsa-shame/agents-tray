using System.Windows.Input;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     A row of a server's folders: the local folder (its copy there is the tooltip), the state in a few words, when its
///     files were last synchronized and from which side; a click selects it.
/// </summary>
public sealed record FolderRow(
    string LocalFolder,
    string ServerFolder,
    string State,
    StateLevel Level,
    string Synced,
    bool IsSelected,
    ICommand Select)
{
    public string RowId => "folder:" + LocalFolder;
}
