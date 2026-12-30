using System.Windows.Input;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the Method page's table: a launch method of the subscription picked above (or the default one of all of
///     them), its radio, icon, name, version and plugin; for a subscription also "Default (…)" first, which follows the
///     default, and a chosen app this computer lacks, under its code.
/// </summary>
/// <param name="Id">The app's code, or <see cref="Helpers.MethodsPage.InheritRowId" /> for "Default (…)".</param>
/// <param name="App">The app; null for "Default (…)" and for a chosen app this computer lacks.</param>
/// <param name="Tag">"system" next to the system's terminal; "" otherwise.</param>
/// <param name="Version">The app's version; "" when it is not known.</param>
/// <param name="Detail">Its tag, version and path, joined: the row's tooltip.</param>
/// <param name="IsDefault">Checked: the method the picked subscription (or all of them) starts in.</param>
/// <param name="IsNone">"Default (…)" or an app that is gone: the name in the secondary colour.</param>
/// <param name="HelperText">The plugin's state, shown while it needs no button ("" for a terminal).</param>
/// <param name="Note">What the last install said: "restart Rider", or why it failed; "" otherwise.</param>
/// <param name="RestartTip">"Restart Rider to load the plugin." while the IDE has not loaded it; "" otherwise.</param>
public sealed record LaunchMethodRow(
    string Id,
    LaunchApp? App,
    string Name,
    string Tag,
    string Version,
    string Detail,
    bool IsDefault,
    bool IsNone,
    string HelperText,
    bool ShowInstall,
    string InstallText,
    bool IsInstalling,
    string Note,
    string RestartText,
    string RestartTip,
    ICommand Choose,
    ICommand Install)
{
    public bool HasTag => Tag.Length > 0;

    /// <summary>The IDE has not loaded the plugin just installed: a yellow sign and "Restart needed" in its plugin cell.</summary>
    public bool ShowRestart => RestartTip.Length > 0 && !ShowInstall;

    /// <summary>The plugin's state stands where "Install Plugin" would: an IDE that has the current plugin.</summary>
    public bool HasHelperText => HelperText.Length > 0 && !ShowInstall && !ShowRestart;

    /// <summary>A terminal (or "Default (…)") needs no plugin: its plugin cell shows a dash.</summary>
    public bool NeedsNoPlugin => HelperText.Length == 0 && !ShowInstall;

    public bool HasNote => Note.Length > 0;

    public bool CanInstall => ShowInstall && !IsInstalling;
}
