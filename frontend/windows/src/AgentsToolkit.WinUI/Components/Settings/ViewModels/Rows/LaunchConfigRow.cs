using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the configurations table: the "none" row or a configuration, with the default's radio, the
///     selection and, for a configuration, a double click that opens its sheet.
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
    public bool IsNone => Id is null;

    /// <summary>The row's domain key for the test engine (<c>config:&lt;key&gt;</c>): the configuration's id, <c>none</c> for "No configuration".</summary>
    public string Key => Id ?? "none";
}