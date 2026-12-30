using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the versions table, with its commands: the radio picks the tray's install, a tap selects it for a
///     switch.
/// </summary>
public sealed record InstallRow(
    string Executable,
    string Method,
    string Version,
    bool IsTray,
    bool IsOnPath,
    bool IsSelected,
    string OnPathText,
    ICommand Choose,
    ICommand Select);