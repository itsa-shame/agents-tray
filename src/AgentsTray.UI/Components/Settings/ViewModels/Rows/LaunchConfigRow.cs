using System.Windows.Input;

namespace AgentsTray.UI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the configurations table: the "none" row or a configuration, with the default's radio and the
///     selection.
/// </summary>
public sealed record LaunchConfigRow(
    string? Id,
    string Name,
    string Arguments,
    bool IsDefault,
    bool IsSelected,
    ICommand Choose,
    ICommand Select)
{
    public bool IsNone => Id is null;
}