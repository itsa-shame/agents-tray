using System.Windows.Input;
using AgentsTray.WinUI.Common;

namespace AgentsTray.WinUI.Components.Machines.ViewModels;

/// <summary>A row of a server's folders: the local folder, its copy there, the state in a few words; a click selects it.</summary>
public sealed record FolderRow(
    string LocalFolder,
    string ServerFolder,
    string State,
    StateLevel Level,
    bool IsSelected,
    ICommand Select)
{
    public string RowId => "folder:" + LocalFolder;
}
