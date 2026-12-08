using System.Windows.Input;
using AgentsTray.Domain.Launch.Methods;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     An app on the Method page: a radio row (the default method), its icon, name and where it is; an IDE also with its
///     plugin's state, "Install Plugin" while it lacks it (or has an older one), and what the last install said.
/// </summary>
/// <param name="Detail">The app's path, its version and "system" for the system's terminal.</param>
/// <param name="HelperText">The plugin's state ("" for a terminal).</param>
/// <param name="Note">What the last install said: "restart Rider", or why it failed; "" otherwise.</param>
public sealed record LaunchMethodRow(
    LaunchApp App,
    string Name,
    string Detail,
    bool IsDefault,
    string HelperText,
    bool ShowInstall,
    string InstallText,
    bool IsInstalling,
    string Note,
    ICommand Choose,
    ICommand Install)
{
    public string Id => App.Id;

    public bool HasHelperText => HelperText.Length > 0;

    public bool HasNote => Note.Length > 0;

    public bool CanInstall => ShowInstall && !IsInstalling;
}
