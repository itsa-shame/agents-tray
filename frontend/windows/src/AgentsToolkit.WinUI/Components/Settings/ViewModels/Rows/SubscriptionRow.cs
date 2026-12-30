using System.Windows.Input;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the agents table: a subscription or login of the selected agent type with its name and plan, the
///     radio for the default and the selection the toolbar acts on; a double click opens its sheet (name, browser
///     profile, shared memory). No live limits, so refreshes do not rebuild it.
/// </summary>
/// <param name="IsMaster">Its agent's master on the machine: marked after the name.</param>
/// <param name="Edit">Opens the subscription's sheet, by its key.</param>
public sealed record SubscriptionRow(
    string Id,
    string Name,
    string Plan,
    bool IsMaster,
    bool IsDefault,
    bool IsSelected,
    bool IsMatch,
    Texts T,
    ICommand Choose,
    ICommand Select,
    ICommand Edit)
{
    public string MasterText => T.MasterBadge;
}
