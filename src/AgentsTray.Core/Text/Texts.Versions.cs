using System.Globalization;
using AgentsTray.Core.Versions;

namespace AgentsTray.Core.Text;

/// <summary>The texts of the settings' agent versions page.</summary>
public sealed partial class Texts
{
    public string SettingsVersions => Get();
    public string InstallsField => Get();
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

    /// <summary>How an install got onto the machine, as the table names it.</summary>
    public string MethodName(InstallMethod method) => method switch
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
        _ => MethodOther,
    };

    /// <summary>Why an install cannot be switched from the app.</summary>
    public string SwitchBlockText(SwitchBlock block, string? tool) => block switch
    {
        SwitchBlock.HomebrewKeepsNewest => SwitchHomebrew,
        SwitchBlock.SystemPackage => SwitchSystemPackage,
        SwitchBlock.ToolMissing => Format(SwitchToolMissing, tool ?? ""),
        _ => SwitchUnknown,
    };

    /// <summary>What freezing writes for the agent, and where.</summary>
    public string FreezeHelp(Agents.AgentKind agent, IReadOnlyList<string> places)
    {
        if (places.Count == 0)
        {
            return FreezeNothing;
        }

        return agent switch
        {
            Agents.AgentKind.Claude => Format(FreezeClaudeHelp, string.Join(", ", places)),
            // Every Codex folder has its own files: the count here, the list in the line's tip.
            Agents.AgentKind.Codex => Format(FreezeCodexHelp, places.Count(place => Path.GetFileName(place) == "config.toml")),
            _ => Format(FreezeAgyHelp, string.Join(", ", places)),
        };
    }

    private static string Format(string format, params object[] values) => string.Format(CultureInfo.InvariantCulture, format, values);

    public string FormatWith(string format, params object[] values) => Format(format, values);
}
