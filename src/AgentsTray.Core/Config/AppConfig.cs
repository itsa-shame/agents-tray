using System.Text.Json;
using AgentsTray.Core.Agents;
using AgentsTray.Core.IO;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Config;

public enum TerminalTarget
{
    NewWindow,
    NewTab,
}

/// <summary>The app's settings (config.json in the data folder).</summary>
/// <param name="Home">The user's home folder: where agents start until a folder is pinned or used. Not saved.</param>
/// <param name="Terminal">Windows Terminal: a new window or a tab of the last window.</param>
/// <param name="TerminalApp">Linux: the terminal emulator to start agents in; null picks one (see LinuxTerminals).</param>
/// <param name="DefaultAgent">The agent "New agent" starts; the card's agent switch changes it.</param>
/// <param name="PinnedFolder">config <c>defaultFolder</c>: where new agents always start; null = the last folder.</param>
/// <param name="LastFolder">config <c>lastFolder</c>: the folder a new agent was last started in from the app.</param>
public sealed record AppConfig(
    Language Language, string Home, TerminalTarget Terminal, string? TerminalApp = null, AgentKind DefaultAgent = AgentKind.Claude,
    string? PinnedFolder = null, string? LastFolder = null)
{
    /// <summary>English, the user's home folder, a new terminal window, Claude, no folder pinned; config.json overrides each.</summary>
    public static AppConfig Defaults(string userHome) => new(Language.En, userHome, TerminalTarget.NewWindow);

    /// <summary>Where "New agent" starts: the pinned folder, else the last one, else home.</summary>
    public string DefaultFolder => PinnedFolder ?? LastFolder ?? Home;

    /// <summary>config <c>hotkeys</c>: the global shortcuts (Windows).</summary>
    public Hotkeys Hotkeys { get; init; } = Hotkeys.None;

    /// <summary>
    /// config <c>subscriptionView</c>: <c>tiles</c>, <c>icons</c> or <c>list</c>, chosen with the button under "+" or switched
    /// to once when a limit is reached (<see cref="Presentation.TileLayout.AutoSwitch"/>); null = by the number of subscriptions.
    /// </summary>
    public Presentation.TileMode? SubscriptionView { get; init; }
}

public sealed class AppConfigStore(string path)
{
    private const int MaxTerminalAppLength = 260;

    /// <summary>
    /// Reads the settings; each missing or bad value falls back to its default on its own. A last folder
    /// that is gone is forgotten; a pinned one is kept (starting there tells the user it is gone).
    /// </summary>
    public AppConfig Load(AppConfig defaults)
    {
        string text;
        try
        {
            text = File.Exists(path) ? SharedFile.ReadAllText(path) : "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return defaults;
        }

        using var document = JsonRead.TryParse(text);
        if (document is null || !document.RootElement.IsObject())
        {
            return defaults;
        }

        var root = document.RootElement;
        var pinned = FullPath(root.Str("defaultFolder"));
        var last = FullPath(root.Str("lastFolder"));
        var terminalApp = root.Str("terminalApp")?.Trim();
        return new AppConfig(
            root.Str("language") is { } language ? LanguageCodes.Parse(language) : defaults.Language,
            defaults.Home,
            root.Str("terminal")?.ToLowerInvariant() switch
            {
                "newwindow" => TerminalTarget.NewWindow,
                "newtab" => TerminalTarget.NewTab,
                _ => defaults.Terminal,
            },
            terminalApp is { Length: > 0 and <= MaxTerminalAppLength } ? terminalApp : defaults.TerminalApp,
            AgentKinds.Parse(root.Str("defaultAgent")) ?? defaults.DefaultAgent,
            pinned ?? defaults.PinnedFolder,
            last is not null && Directory.Exists(last) ? last : defaults.LastFolder)
        {
            Hotkeys = root.Obj("hotkeys") is { } hotkeys && hotkeys.IsObject() ? ReadHotkeys(hotkeys) : defaults.Hotkeys,
            SubscriptionView = ParseView(root.Str("subscriptionView")) ?? (root.Bool("subscriptionList") == true ? Presentation.TileMode.List : defaults.SubscriptionView),
        };
    }

    /// <summary>Each action's shortcut; a bad one, or one an earlier action already has, is dropped.</summary>
    private static Hotkeys ReadHotkeys(JsonElement element)
    {
        var hotkeys = Hotkeys.None;
        foreach (var action in Hotkeys.Actions)
        {
            if (Hotkey.Parse(element.Str(Hotkeys.Code(action))) is { } hotkey && hotkeys.UsedBy(hotkey, action) is null)
            {
                hotkeys = hotkeys.With(action, hotkey);
            }
        }

        return hotkeys;
    }

    /// <summary>The pinned folder is saved only while one is pinned: no <c>defaultFolder</c> = start in the last folder.</summary>
    public void Save(AppConfig config)
    {
        var model = new Dictionary<string, object>
        {
            ["language"] = LanguageCodes.Code(config.Language),
            ["terminal"] = config.Terminal == TerminalTarget.NewTab ? "newTab" : "newWindow",
            ["defaultAgent"] = AgentKinds.Code(config.DefaultAgent),
        };
        if (config.PinnedFolder is not null)
        {
            model["defaultFolder"] = config.PinnedFolder;
        }

        if (config.LastFolder is not null)
        {
            model["lastFolder"] = config.LastFolder;
        }

        if (config.TerminalApp is not null)
        {
            model["terminalApp"] = config.TerminalApp;
        }

        if (config.Hotkeys.Assigned() is { Count: > 0 } hotkeys)
        {
            model["hotkeys"] = hotkeys.ToDictionary(h => Hotkeys.Code(h.Action), h => h.Hotkey.Text);
        }

        if (config.SubscriptionView is { } view)
        {
            model["subscriptionView"] = ViewCode(view);
        }

        SharedFile.WriteAllTextAtomic(path, JsonSerializer.Serialize(model, JsonOptions.Indented));
    }

    /// <summary>The <c>subscriptionView</c> codes; <c>subscriptionList: true</c>, which came before it, reads as the list.</summary>
    public static string ViewCode(Presentation.TileMode view) => view switch
    {
        Presentation.TileMode.TwoRows => "icons",
        Presentation.TileMode.List => "list",
        _ => "tiles",
    };

    private static Presentation.TileMode? ParseView(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        "tiles" => Presentation.TileMode.Row,
        "icons" => Presentation.TileMode.TwoRows,
        "list" => Presentation.TileMode.List,
        _ => null,
    };

    private static string? FullPath(string? folder) => folder is not null && Path.IsPathFullyQualified(folder) ? folder : null;
}
