using System.Globalization;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>The texts of the settings' agent versions page.</summary>
public sealed partial class Texts
{
    public string SettingsVersions => Get();
    public string InstallsField => Get();
    public string InstallsFieldOn => Get();
    public string ColumnTray => Get();
    public string ColumnMethod => Get();
    public string ColumnVersion => Get();
    public string ColumnPath => Get();
    public string OnPathMark => Get();
    public string InstallsHelp => Get();
    public string RescanTip => Get();
    public string AgentNotInstalled => Get();
    public string VersionTitle => Get();
    public string SwitchField => Get();
    public string SwitchButton => Get();
    public string SwitchCommandHelp => Get();

    // An agent without installs: its install section (method, button, the command it runs); the agent select's mark.
    public string InstallTitle => Get();
    public string InstallField => Get();
    public string InstallButton => Get();
    public string InstallRecommended => Get();
    public string InstallCommandHelp => Get();
    public string NotInstalledMark => Get();

    // Uninstalling the selected install: what it runs or removes, why it cannot, and the question before it.
    public string UninstallButton => Get();
    public string UninstallCommandHelp => Get();
    public string UninstallRemovesHelp => Get();
    public string UninstallSystemPackage => Get();
    public string UninstallUnknown => Get();
    public string UninstallTitle => Get();
    public string UninstallText => Get();
    public string UninstallConfirm => Get();
    public string SwitchVersionButton => Get();
    public string InstallSheetTitle => Get();
    public string SwitchSheetTitle => Get();
    public string VersionsStepMethod => Get();
    public string VersionsStepInstall => Get();
    public string VersionsStepVersion => Get();
    public string VersionsStepSwitch => Get();
    public string VersionsStepCheck => Get();
    public string VersionsStepUninstall => Get();
    public string VersionsInstallRun => Get();
    public string VersionsSwitchRun => Get();
    public string VersionsWaitInstall => Get();
    public string VersionsWaitSwitch => Get();
    public string VersionsWaitUninstall => Get();
    public string VersionsInstalled => Get();
    public string VersionsSwitched => Get();
    public string VersionsUninstalled => Get();

    // The card without any agent installed: no tiles and no launch line, the way to Installations instead.
    public string NoAgentsTitle => Get();
    public string NoAgentsText => Get();
    public string OpenInstallations => Get();
    public string SwitchAgyHelp => Get();
    public string SwitchSameVersion => Get();
    public string FeedLatest => Get();
    public string FeedStable => Get();
    public string FeedChecked => Get();
    public string FeedLoading => Get();
    public string FeedError => Get();
    public string VersionOnDisk => Get();
    public string VersionInstalled => Get();
    public string SwitchHomebrew => Get();
    public string SwitchSystemPackage => Get();
    public string SwitchUnknown => Get();
    public string SwitchToolMissing => Get();
    public string SwitchStillUpdating => Get();
    public string UpdatesTitle => Get();
    public string FreezeUpdates => Get();
    public string FreezeClaudeHelp => Get();
    public string FreezeCodexHelp => Get();
    public string FreezeAgyHelp => Get();
    public string FreezeNothing => Get();
    public string UpdatedByPackageManager => Get();
    public string UpdatedByUser => Get();
    public string FrozenDrift => Get();
    public string SwitchBack => Get();
    public string KeepVersion => Get();
    public string CodexDaemon => Get();
    public string MethodNative => Get();
    public string MethodNpm => Get();
    public string MethodBun => Get();
    public string MethodLegacyLocal => Get();
    public string MethodHomebrew => Get();
    public string MethodWinGet => Get();
    public string MethodSystemPackage => Get();
    public string MethodStandalone => Get();
    public string MethodScript => Get();
    public string MethodOther => Get();
    public string SearchWordsVersions => Get();

    /// <summary>Why the selected install cannot be removed from the app.</summary>
    public string UninstallBlockText(SwitchBlock block, string? tool)
    {
        return block switch
        {
            SwitchBlock.SystemPackage => UninstallSystemPackage,
            SwitchBlock.ToolMissing => Format(SwitchToolMissing, tool ?? ""),
            _ => UninstallUnknown
        };
    }

    /// <summary>How an install got onto the machine, as the table names it.</summary>
    public string MethodName(InstallMethod method)
    {
        return method switch
        {
            InstallMethod.Native => MethodNative,
            InstallMethod.Npm => MethodNpm,
            InstallMethod.Bun => MethodBun,
            InstallMethod.LegacyLocal => MethodLegacyLocal,
            InstallMethod.Homebrew => MethodHomebrew,
            InstallMethod.WinGet => MethodWinGet,
            InstallMethod.SystemPackage => MethodSystemPackage,
            InstallMethod.Standalone => MethodStandalone,
            InstallMethod.Script => MethodScript,
            _ => MethodOther
        };
    }

    /// <summary>Why an install cannot be switched from the app.</summary>
    public string SwitchBlockText(SwitchBlock block, string? tool)
    {
        return block switch
        {
            SwitchBlock.HomebrewKeepsNewest => SwitchHomebrew,
            SwitchBlock.SystemPackage => SwitchSystemPackage,
            SwitchBlock.ToolMissing => Format(SwitchToolMissing, tool ?? ""),
            _ => SwitchUnknown
        };
    }

    /// <summary>What freezing writes for the agent, and where.</summary>
    public string FreezeHelp(AgentKind agent, IReadOnlyList<string> places)
    {
        if (places.Count == 0) return FreezeNothing;

        return agent switch
        {
            AgentKind.Claude => Format(FreezeClaudeHelp, string.Join(", ", places)),
            // Every Codex folder has its own files: the count here, the list in the line's tip.
            AgentKind.Codex => Format(FreezeCodexHelp, places.Count(place => Path.GetFileName(place) == "config.toml")),
            _ => Format(FreezeAgyHelp, string.Join(", ", places))
        };
    }

    private static string Format(string format, params object[] values)
    {
        return string.Format(CultureInfo.InvariantCulture, format, values);
    }

    public string FormatWith(string format, params object[] values)
    {
        return Format(format, values);
    }
}