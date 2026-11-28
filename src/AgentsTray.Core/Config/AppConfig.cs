using System.Globalization;
using System.Text.Json;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Design;
using AgentsTray.Core.IO;
using AgentsTray.Core.Text;
using AgentsTray.Core.Versions;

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
    public static AppConfig Defaults(string userHome) =>
        new(Language.En, userHome, TerminalTarget.NewWindow) { LaunchConfigs = Launch.LaunchPresets.All };

    /// <summary>Where "New agent" starts: the pinned folder, else the last one, else home.</summary>
    public string DefaultFolder => PinnedFolder ?? LastFolder ?? Home;

    /// <summary>config <c>hotkeys</c>: the global shortcuts (Windows).</summary>
    public Hotkeys Hotkeys { get; init; } = Hotkeys.None;

    /// <summary>
    /// config <c>subscriptionView</c>: <c>tiles</c>, <c>icons</c> or <c>list</c>, chosen with the button under "+" or switched
    /// to once when a limit is reached (<see cref="Presentation.TileLayout.AutoSwitch"/>); null = by the number of subscriptions.
    /// </summary>
    public Presentation.TileMode? SubscriptionView { get; init; }

    /// <summary>config <c>tiles</c>: each subscription tile's look (hidden, background), set in the settings or the tile's menu.</summary>
    public TileLooks Tiles { get; init; } = TileLooks.None;

    /// <summary>config <c>history</c>: the session history's pinned and hidden project folders.</summary>
    public HistoryFolders History { get; init; } = HistoryFolders.None;

    /// <summary>config <c>pinnedSessions</c>: the sessions pinned to the top of Recent, the latest pin first.</summary>
    public PinnedSessions PinnedSessions { get; init; } = PinnedSessions.None;

    /// <summary>config <c>versions</c>: per agent, the install the tray runs and the version its updates were frozen at.</summary>
    public AgentVersionPrefs Versions { get; init; } = AgentVersionPrefs.None;

    /// <summary>config <c>launchConfigs</c>: per agent, named launch configurations (flags, variables) and the one "New agent" uses.</summary>
    public Launch.LaunchConfigs LaunchConfigs { get; init; } = Launch.LaunchConfigs.None;
}

public sealed class AppConfigStore(string path)
{
    private const int MaxTerminalAppLength = 260;
    private const int MaxFolderLength = 1024;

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
            Tiles = root.Obj("tiles") is { } tiles ? ReadTiles(tiles) : defaults.Tiles,
            History = root.Obj("history") is { } history ? ReadHistory(history) : defaults.History,
            PinnedSessions = root.TryGetProperty("pinnedSessions", out var pins) && pins.ValueKind == JsonValueKind.Array
                ? ReadPins(pins)
                : defaults.PinnedSessions,
            Versions = root.Obj("versions") is { } versions && versions.IsObject() ? ReadVersions(versions) : defaults.Versions,
            // An agent the file does not list yet gets the defaults' configurations (the presets).
            LaunchConfigs = root.Obj("launchConfigs") is { } launch && launch.IsObject()
                ? LaunchConfigsJson.Read(launch).FillFrom(defaults.LaunchConfigs)
                : defaults.LaunchConfigs,
        };
    }

    /// <summary>
    /// Each agent's <c>{"install": full path, "pinned": version}</c>; an unknown agent or an entry that is not an object is
    /// dropped, and so is an install that is not a full path or a pinned value that is not a version.
    /// </summary>
    private static AgentVersionPrefs ReadVersions(JsonElement element)
    {
        var prefs = AgentVersionPrefs.None;
        foreach (var entry in element.EnumerateObject())
        {
            if (AgentKinds.Parse(entry.Name) is not { } agent || !entry.Value.IsObject())
            {
                continue;
            }

            var install = FullPath(entry.Value.Str("install"));
            var pinned = SemanticVersion.Parse(entry.Value.Str("pinned"))?.ToString();
            prefs = prefs.With(agent, new AgentVersionPref(install is { Length: <= MaxFolderLength } ? install : null, pinned));
        }

        return prefs;
    }

    /// <summary><c>{"pinned": [folders], "hidden": [folders]}</c>; a folder that is not a full path is dropped.</summary>
    private static HistoryFolders ReadHistory(JsonElement element)
    {
        IEnumerable<string> Folders(string name) =>
            element.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
                ? list.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => FullPath(item.GetString()))
                    .OfType<string>()
                    .Take(HistoryFolders.MaxFolders)
                : [];

        return new HistoryFolders(Folders("pinned"), Folders("hidden"));
    }

    /// <summary>
    /// Each pin: id, agent, account, title, folder, lastActivity. A pin with a bad id, agent, folder or time is dropped;
    /// a bad account counts as none (the main subscription).
    /// </summary>
    private static PinnedSessions ReadPins(JsonElement list)
    {
        var pins = new List<PinnedSession>();
        foreach (var item in list.EnumerateArray().Take(PinnedSessions.MaxPins))
        {
            var id = item.Str("id");
            var agent = AgentKinds.Parse(item.Str("agent"));
            var folder = FullPath(item.Str("folder"));
            var title = item.Str("title") ?? "";
            if (!Ids.IsSessionId(id) || agent is null || folder is null || folder.Length > MaxFolderLength
                || !DateTimeOffset.TryParse(item.Str("lastActivity"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var last))
            {
                continue;
            }

            var account = item.Str("account");
            pins.Add(new PinnedSession(id!, agent.Value, Ids.IsAccountId(account) ? account : null,
                title.Length > PinnedSession.MaxTitleLength ? title[..PinnedSession.MaxTitleLength] : title, folder, last));
        }

        return new PinnedSessions(pins);
    }

    /// <summary>
    /// Each subscription's look: <c>{"&lt;id&gt;": {"hidden": true, "color": "blue"}}</c>. An entry with a bad id or that
    /// is not an object is dropped, a bad colour counts as none, and an entry that looks as by default is left out.
    /// </summary>
    private static TileLooks ReadTiles(JsonElement element)
    {
        var looks = TileLooks.None;
        foreach (var entry in element.EnumerateObject().Take(TileLooks.MaxEntries))
        {
            if (!Ids.IsAccountId(entry.Name) || !entry.Value.IsObject())
            {
                continue;
            }

            var look = new TileLook(entry.Value.Bool("hidden") == true, TileColors.Parse(entry.Value.Str("color")) ?? TileColor.None);
            looks = look.IsDefault ? looks : looks.With(entry.Name, look);
        }

        return looks;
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

        if (config.Tiles.Normalized() is { IsEmpty: false } tiles)
        {
            model["tiles"] = tiles.Entries.ToDictionary(entry => entry.Key, entry => TileEntry(entry.Value));
        }

        if (!config.History.IsEmpty)
        {
            model["history"] = new Dictionary<string, object> { ["pinned"] = config.History.Pinned, ["hidden"] = config.History.Hidden };
        }

        if (!config.PinnedSessions.IsEmpty)
        {
            model["pinnedSessions"] = config.PinnedSessions.Items.Select(PinEntry).ToList();
        }

        if (!config.LaunchConfigs.IsEmpty)
        {
            model["launchConfigs"] = LaunchConfigsJson.Model(config.LaunchConfigs);
        }

        if (!config.Versions.IsEmpty)
        {
            model["versions"] = config.Versions.Entries
                .OrderBy(entry => entry.Key)
                .ToDictionary(entry => AgentKinds.Code(entry.Key), entry => VersionEntry(entry.Value));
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

    private static Dictionary<string, object> PinEntry(PinnedSession pin)
    {
        var entry = new Dictionary<string, object>
        {
            ["id"] = pin.Id,
            ["agent"] = AgentKinds.Code(pin.Agent),
            ["title"] = pin.Title,
            ["folder"] = pin.Cwd,
            ["lastActivity"] = pin.LastActivity.ToString("O", CultureInfo.InvariantCulture),
        };
        if (pin.AccountId is not null)
        {
            entry["account"] = pin.AccountId;
        }

        return entry;
    }

    private static Dictionary<string, object> VersionEntry(AgentVersionPref pref)
    {
        var entry = new Dictionary<string, object>();
        if (pref.Install is not null)
        {
            entry["install"] = pref.Install;
        }

        if (pref.Pinned is not null)
        {
            entry["pinned"] = pref.Pinned;
        }

        return entry;
    }

    /// <summary>A tile's entry holds only what differs from the default look.</summary>
    private static Dictionary<string, object> TileEntry(TileLook look)
    {
        var entry = new Dictionary<string, object>();
        if (look.Hidden)
        {
            entry["hidden"] = true;
        }

        if (look.Color != TileColor.None)
        {
            entry["color"] = TileColors.Code(look.Color);
        }

        return entry;
    }

    private static string? FullPath(string? folder) => folder is not null && Path.IsPathFullyQualified(folder) ? folder : null;
}
