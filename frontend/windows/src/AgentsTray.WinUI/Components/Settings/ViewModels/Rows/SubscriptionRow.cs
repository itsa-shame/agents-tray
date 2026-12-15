using System.Windows.Input;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the agents table: a subscription or login of the selected agent type with its name and plan, the
///     radio for the default, the selection the toolbar acts on, or the inline editor while it is renamed.
///     No live limits, so refreshes do not rebuild it. Only the row being renamed holds the editor: every row has the
///     (hidden)
///     text box, and on GTK the boxes of all rows bound to one name traded its text without end (the settings hung at
///     100 % CPU while a name was typed).
/// </summary>
/// <param name="IsMaster">Its agent's master on the machine: marked after the name.</param>
public sealed record SubscriptionRow(
    string Id,
    string Name,
    string Plan,
    bool IsMaster,
    bool IsDefault,
    bool IsSelected,
    bool IsMatch,
    bool IsEditing,
    RenameEditor? Editor,
    Texts T,
    ICommand Choose,
    ICommand Select,
    ICommand Rename)
{
    public bool IsShown => !IsEditing;

    public string MasterText => T.MasterBadge;
}