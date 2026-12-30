using System.Windows.Input;
using AgentsToolkit.WinUI.Components.Settings.Helpers;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the configurations table: a subscription's "Agent default (…)", the "none" row or a configuration, with
///     the radio of the scope's choice, the selection and, for a configuration, a double click that opens its sheet.
/// </summary>
public sealed record LaunchConfigRow(
    string? Id,
    string Name,
    string Arguments,
    bool IsDefault,
    bool IsSelected,
    ICommand Choose,
    ICommand Select,
    ICommand Edit)
{
    public bool IsNone => Id is null or ConfigurationsPage.InheritRowId;

    /// <summary>
    ///     The row's domain key for the test engine (<c>config:&lt;key&gt;</c>): the configuration's id, <c>none</c> for "No
    ///     configuration", <c>inherit</c> for "Agent default (…)".
    /// </summary>
    public string Key => Id switch { null => "none", ConfigurationsPage.InheritRowId => "inherit", _ => Id };
}