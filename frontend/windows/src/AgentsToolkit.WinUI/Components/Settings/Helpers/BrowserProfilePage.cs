using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

/// <summary>
///     The agents page's browser profile select (docs/chrome-profiles/PLAN.md), built from the browsers found and the
///     profile the page shows (drafted or saved). An option's value is <c>browser/folder</c>; none is the empty string.
/// </summary>
public static class BrowserProfilePage
{
    /// <summary>The select's value for no profile.</summary>
    public const string None = "";

    public static string KeyOf(BrowserProfile profile)
    {
        return BrowserKinds.Code(profile.Browser) + "/" + profile.Folder;
    }

    /// <summary>The profile an option stands for; null for none or a value that is not one.</summary>
    public static BrowserProfile? ProfileOf(string? key)
    {
        var slash = key?.IndexOf('/') ?? -1;
        return slash > 0 && BrowserKinds.Parse(key![..slash]) is { } browser && key[(slash + 1)..] is var folder &&
               BrowserProfile.IsFolder(folder)
            ? new BrowserProfile(browser, folder)
            : null;
    }

    /// <summary>
    ///     None, then each browser's profiles ("Google Chrome · Work (Profile 2)", " · Claude in Chrome" on a Claude
    ///     subscription's row where the extension is), then the chosen profile when the browser no longer lists it.
    /// </summary>
    public static IReadOnlyList<SelectOption> Options(BrowserInventory browsers, BrowserProfile? chosen,
        AgentKind? agent, Texts texts)
    {
        var options = new List<SelectOption> { new(None, texts.BrowserProfileNone) };
        foreach (var installed in browsers.Browsers)
            options.AddRange(installed.Profiles.Select(profile => new SelectOption(
                KeyOf(new BrowserProfile(installed.Browser, profile.Folder)), Text(installed.Browser, profile, agent))));
        if (chosen is not null && options.All(option => !Equals(option.Value, KeyOf(chosen))))
            options.Add(new SelectOption(KeyOf(chosen),
                $"{BrowserKinds.DisplayName(chosen.Browser)} · {chosen.Folder} ({texts.BrowserProfileMissing})"));
        return options;
    }

    /// <summary>What the profile does for the agent: Claude in Chrome for Claude, only opened for the others.</summary>
    public static string Help(AgentKind? agent, Texts texts)
    {
        return agent switch
        {
            AgentKind.Claude => texts.BrowserProfileHelpClaude,
            AgentKind.Codex => texts.BrowserProfileHelpCodex,
            AgentKind.Antigravity => texts.BrowserProfileHelpAntigravity,
            _ => ""
        };
    }

    private static string Text(BrowserKind browser, BrowserProfileInfo profile, AgentKind? agent)
    {
        var name = profile.Name == profile.Folder ? profile.Name : $"{profile.Name} ({profile.Folder})";
        var mark = agent == AgentKind.Claude && profile.HasClaudeExtension ? " · Claude in Chrome" : "";
        return $"{BrowserKinds.DisplayName(browser)} · {name}{mark}";
    }
}
