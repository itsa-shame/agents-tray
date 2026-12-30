using System.Globalization;
using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Persistence.Legacy;

/// <summary>
///     config.json, the settings file of the versions before the database: read once by <see cref="JsonImport" />.
///     Each missing or bad value falls back to its default on its own. A last folder that is gone is forgotten; a pinned
///     one is kept (starting there tells the user it is gone).
/// </summary>
internal sealed class LegacyConfigFile(string path)
{
    private const int MaxTerminalAppLength = 260;
    private const int MaxFolderLength = 1024;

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
        if (document is null || !document.RootElement.IsObject()) return defaults;

        var root = document.RootElement;
        var pinned = FullPath(root.Str("defaultFolder"));
        var last = FullPath(root.Str("lastFolder"));
        var terminalApp = root.Str("terminalApp")?.Trim();
        return new AppConfig(
            root.Str("language") is { } language ? LanguageCodes.Parse(language) : defaults.Language,
            defaults.Home,
            TerminalTargets.Parse(root.Str("terminal")) ?? defaults.Terminal,
            terminalApp is { Length: > 0 and <= MaxTerminalAppLength } ? terminalApp : defaults.TerminalApp,
            AgentKinds.Parse(root.Str("defaultAgent")) ?? defaults.DefaultAgent,
            pinned ?? defaults.PinnedFolder,
            last is not null && Directory.Exists(last) ? last : defaults.LastFolder)
        {
            Hotkeys =
                root.Obj("hotkeys") is { } hotkeys && hotkeys.IsObject() ? ReadHotkeys(hotkeys) : defaults.Hotkeys,
            // subscriptionList: true came before subscriptionView and reads as the list.
            SubscriptionView = SubscriptionViews.Parse(root.Str("subscriptionView")) ??
                               (root.Bool("subscriptionList") == true
                                   ? TileMode.List
                                   : defaults.SubscriptionView),
            Tiles = root.Obj("tiles") is { } tiles ? ReadTiles(tiles) : defaults.Tiles,
            History = root.Obj("history") is { } history ? ReadHistory(history) : defaults.History,
            PinnedSessions = root.TryGetProperty("pinnedSessions", out var pins) &&
                             pins.ValueKind == JsonValueKind.Array
                ? ReadPins(pins)
                : defaults.PinnedSessions,
            Versions = root.Obj("versions") is { } versions && versions.IsObject()
                ? ReadVersions(versions)
                : defaults.Versions,
            // An agent the file does not list yet gets the defaults' configurations (the presets).
            LaunchConfigs = root.Obj("launchConfigs") is { } launch && launch.IsObject()
                ? LegacyLaunchConfigsJson.Read(launch).FillFrom(defaults.LaunchConfigs)
                : defaults.LaunchConfigs
        };
    }

    /// <summary>
    ///     Each agent's <c>{"install": full path, "pinned": version}</c>; an unknown agent or an entry that is not an object
    ///     is dropped, and so is an install that is not a full path or a pinned value that is not a version.
    /// </summary>
    private static AgentVersionPrefs ReadVersions(JsonElement element)
    {
        var prefs = AgentVersionPrefs.None;
        foreach (var entry in element.EnumerateObject())
        {
            if (AgentKinds.Parse(entry.Name) is not { } agent || !entry.Value.IsObject()) continue;

            var install = FullPath(entry.Value.Str("install"));
            var pinned = SemanticVersion.Parse(entry.Value.Str("pinned"))?.ToString();
            prefs = prefs.With(agent,
                new AgentVersionPref(install is { Length: <= MaxFolderLength } ? install : null, pinned));
        }

        return prefs;
    }

    /// <summary><c>{"pinned": [folders], "hidden": [folders]}</c>; a folder that is not a full path is dropped.</summary>
    private static HistoryFolders ReadHistory(JsonElement element)
    {
        IEnumerable<string> Folders(string name)
        {
            return element.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
                ? list.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => FullPath(item.GetString()))
                    .OfType<string>()
                    .Take(HistoryFolders.MaxFolders)
                : [];
        }

        return new HistoryFolders(Folders("pinned"), Folders("hidden"));
    }

    /// <summary>
    ///     Each pin: id, agent, account, title, folder, lastActivity. A pin with a bad id, agent, folder or time is dropped;
    ///     a bad account counts as none (the main subscription).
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
                || !DateTimeOffset.TryParse(item.Str("lastActivity"), CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var last))
                continue;

            var account = item.Str("account");
            pins.Add(new PinnedSession(id!, agent.Value, Ids.IsAccountId(account) ? account : null,
                title.Length > PinnedSession.MaxTitleLength ? title[..PinnedSession.MaxTitleLength] : title, folder,
                last));
        }

        return new PinnedSessions(pins);
    }

    /// <summary>
    ///     Each subscription's look: <c>{"&lt;id&gt;": {"hidden": true, "color": "blue"}}</c>. An entry with a bad id or that
    ///     is not an object is dropped, a bad colour counts as none, and an entry that looks as by default is left out.
    /// </summary>
    private static TileLooks ReadTiles(JsonElement element)
    {
        var looks = TileLooks.None;
        foreach (var entry in element.EnumerateObject().Take(TileLooks.MaxEntries))
        {
            if (!Ids.IsAccountId(entry.Name) || !entry.Value.IsObject()) continue;

            var look = new TileLook(entry.Value.Bool("hidden") == true,
                TileColors.Parse(entry.Value.Str("color")) ?? TileColor.None);
            looks = look.IsDefault ? looks : looks.With(entry.Name, look);
        }

        return looks;
    }

    /// <summary>Each action's shortcut; a bad one, or one an earlier action already has, is dropped.</summary>
    private static Hotkeys ReadHotkeys(JsonElement element)
    {
        var hotkeys = Hotkeys.None;
        foreach (var action in Hotkeys.Actions)
            if (Hotkey.Parse(element.Str(Hotkeys.Code(action))) is { } hotkey && hotkeys.UsedBy(hotkey, action) is null)
                hotkeys = hotkeys.With(action, hotkey);

        return hotkeys;
    }

    private static string? FullPath(string? folder)
    {
        return folder is not null && Path.IsPathFullyQualified(folder) ? folder : null;
    }
}
