using System.Globalization;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>The texts of Settings › Launch › Method, the tiles' launch method and the launch methods' messages.</summary>
public sealed partial class Texts
{
    public string SettingsMethod => Get();
    public string MethodHelp => Get();
    public string MethodSystemTag => Get();
    public string MethodPluginMissing => Get();
    public string MethodPluginOutdated => Get();
    public string MethodPluginInstalled => Get();
    public string InstallPlugin => Get();
    public string UpdatePlugin => Get();
    public string InstallingPlugin => Get();
    public string PluginRestartNote => Get();
    public string PluginInstallFailed => Get();
    public string MethodSaveBlocked => Get();
    public string MethodSubscriptionsHelp => Get();
    public string MethodDefaultChoice => Get();
    public string MethodSearching => Get();
    public string MethodScopeField => Get();
    public string MethodScopeAll => Get();
    public string MethodsField => Get();
    public string MethodColumnChosen => Get();
    public string ColumnPlugin => Get();
    public string StopActionField => Get();
    public string StopCloseTab => Get();
    public string StopCloseWindow => Get();
    public string StopActionHelp => Get();
    public string SettingsMcp => Get();
    public string McpHelp => Get();
    public string SearchWordsMcp => Get();
    public string AgentSessionsField => Get();
    public string AgentsOpenSessions => Get();
    public string AgentsRunHeadless => Get();
    public string TokenSkill => Get();
    public string AgentSessionsHelp => Get();
    public string TokensField => Get();
    public string ColumnTokenRights => Get();
    public string ColumnTokenSubscriptions => Get();
    public string AddToken => Get();
    public string RemoveToken => Get();
    public string EditToken => Get();
    public string CopyToken => Get();
    public string CopyTokenEntry => Get();
    public string CopyTokenEntryHelp => Get();
    public string TokenCopied => Get();
    public string TokenNotCopied => Get();
    public string NoTokens => Get();
    public string TokensHelp => Get();
    public string TokenAllowsOpen => Get();
    public string TokenAllowsSend => Get();
    public string TokenAllowsHeadless => Get();
    public string TokenNoSubscriptions => Get();
    public string NewTokenTitle => Get();
    public string NewTokenName => Get();
    public string EditTokenTitle => Get();
    public string AgentsSendPrompts => Get();
    public string TokenSubscriptionsField => Get();
    public string TokenTakenFrom => Get();
    public string TokenNameTaken => Get();
    public string TokenNothingAllowed => Get();
    public string MethodPluginNeeded => Get();
    public string LaunchMethodMenu => Get();
    public string EditLaunchMethods => Get();
    public string LaunchMethodTip => Get();
    public string ConsoleAppName => Get();
    public string LinuxTerminalAppName => Get();
    public string AppMissingText => Get();
    public string HelperMissingText => Get();
    public string HelperSilentText => Get();
    public string PromptNotTypedTitle => Get();
    public string PromptNotTypedText => Get();
    public string PromptNotOpenedText => Get();
    public string CopyPrompt => Get();
    public string RestartNeeded => Get();
    public string OpenMethodSettings => Get();
    public string SearchWordsMethod => Get();

    /// <summary>An app's name as the settings and menus show it: the system's own, a few of ours worded here.</summary>
    public string AppName(LaunchApp app)
    {
        return app.Id switch
        {
            LaunchAppIds.Console => ConsoleAppName,
            LaunchAppIds.LinuxTerminal => Format(LinuxTerminalAppName, app.Name),
            _ => app.Name
        };
    }

    /// <summary>The name of the app with <paramref name="id" /> in <paramref name="apps" />, else the code itself.</summary>
    public string AppName(LaunchAppsSnapshot apps, string id)
    {
        return apps.Find(id) is { } app ? AppName(app) : id;
    }

    /// <summary>What the IDE's helper state says next to it on the Method page; "" for a terminal.</summary>
    public string HelperStateText(LaunchHelperState state)
    {
        return state switch
        {
            LaunchHelperState.Missing => MethodPluginMissing,
            LaunchHelperState.Outdated => MethodPluginOutdated,
            LaunchHelperState.Installed => MethodPluginInstalled,
            _ => ""
        };
    }

    /// <summary>"Default (Windows Terminal)": the subscriptions' choice that follows the default.</summary>
    public string MethodDefault(string appName)
    {
        return Format(MethodDefaultChoice, appName);
    }

    /// <summary>A text of this page with its values (<c>{0}</c>…) filled in.</summary>
    public static string Fill(string format, params object[] values)
    {
        return string.Format(CultureInfo.InvariantCulture, format, values);
    }
}
