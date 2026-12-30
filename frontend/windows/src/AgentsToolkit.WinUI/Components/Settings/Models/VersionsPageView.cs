namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>Everything the page shows besides its lists (a value, so an unchanged page raises nothing).</summary>
/// <param name="CanInstall">The agent has no install and the picked method's tool is there: "Install…" can start.</param>
/// <param name="InstallHelp">The line under the install select: the command the method runs, or why it cannot.</param>
/// <param name="CanUninstall">The selected install can be removed from here: "Uninstall…" can start.</param>
/// <param name="UninstallHelp">
///     What "Uninstall…" does with the selected install: the command, the files it removes, or why
///     it cannot.
/// </param>
public sealed record VersionsPageView(
    bool HasInstalls,
    string FeedStatus,
    bool IsFeedError,
    bool CanSwitch,
    string SwitchHelp,
    bool ShowStillUpdating,
    bool FreezeChecked,
    bool CanFreeze,
    string FreezeHelp,
    string FreezePlaces,
    string UpdatesNote,
    string DriftText,
    string SwitchBackText,
    string KeepText,
    bool CanSwitchBack,
    bool CanInstall = false,
    string InstallHelp = "",
    bool CanUninstall = false,
    string UninstallHelp = "")
{
    public static readonly VersionsPageView Empty = new(false, "", false, false, "", false, false, false, "", "", "",
        "", "", "", false);

    public bool HasSwitchHelp => SwitchHelp.Length > 0;

    public bool HasInstallHelp => InstallHelp.Length > 0;

    public bool HasUninstallHelp => UninstallHelp.Length > 0;

    public bool HasFeedStatus => FeedStatus.Length > 0;

    public bool HasUpdatesNote => UpdatesNote.Length > 0;

    public bool HasDrift => DriftText.Length > 0;
}