using System.Windows.Input;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     A row of the machines table: this computer first, then each server with its address and how its link stands;
///     a click selects it, a double click on a server's name renames it in place (only the renamed row holds the editor,
///     as the subscriptions table does).
/// </summary>
public sealed record MachineRow(
    string Id,
    string Name,
    string Address,
    string State,
    StateLevel Level,
    bool IsSelected,
    bool IsEditing,
    RenameEditor? Editor,
    Texts T,
    ICommand Select,
    ICommand Rename)
{
    public bool IsShown => !IsEditing;

    public string RowId => "machine:" + Id;
}
