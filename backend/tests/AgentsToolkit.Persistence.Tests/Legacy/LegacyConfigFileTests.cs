using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Legacy;

namespace AgentsToolkit.Persistence.Tests.Legacy;

/// <summary>Reading config.json of an earlier version, as the import does: each bad value falls back on its own.</summary>
public class LegacyConfigFileTests
{
    private static readonly AppConfig Defaults = new(Language.En, @"D:\Projects", TerminalTarget.NewWindow);

    [Fact]
    public void A_missing_file_gives_the_defaults()
    {
        using var dir = new TempDir();
        Assert.Equal(Defaults, new LegacyConfigFile(dir.Combine("config.json")).Load(Defaults));
    }

    [Fact]
    public void The_old_list_flag_reads_as_the_list_unless_a_view_is_chosen()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", """{"subscriptionList": true}""");
        Assert.Equal(TileMode.List, new LegacyConfigFile(path).Load(Defaults).SubscriptionView);

        File.WriteAllText(path, """{"subscriptionView": "tiles", "subscriptionList": true}""");
        Assert.Equal(TileMode.Row, new LegacyConfigFile(path).Load(Defaults).SubscriptionView);
    }

    [Fact]
    public void Bad_tile_entries_are_dropped_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", """
                                            {"tiles": {
                                              "work": {"hidden": true, "color": "magenta"},
                                              "../evil": {"hidden": true},
                                              "main": {"color": "teal"},
                                              "codex": "blue",
                                              "antigravity": {"hidden": false, "color": "none"}
                                            }}
                                            """);

        var tiles = new LegacyConfigFile(path).Load(Defaults).Tiles;

        Assert.Equal(TileLooks.None.With("work", new TileLook(true)).With("main", new TileLook(Color: TileColor.Teal)),
            tiles);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Bad_history_folders_and_pins_are_dropped_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", """
                                            {
                                              "history": {"pinned": ["D:\\Projects\\site", "relative\\path", 5], "hidden": ["D:\\Temp"]},
                                              "pinnedSessions": [
                                                {"id": "good-1", "agent": "codex", "account": "work", "title": "Fix", "folder": "D:\\Projects\\api", "lastActivity": "2026-11-20T10:00:00Z"},
                                                {"id": "../evil", "agent": "claude", "title": "x", "folder": "D:\\x", "lastActivity": "2026-11-20T10:00:00Z"},
                                                {"id": "no-folder", "agent": "claude", "title": "x", "folder": "rel", "lastActivity": "2026-11-20T10:00:00Z"},
                                                {"id": "bad-account", "agent": "claude", "account": "Not An Id", "title": "y", "folder": "D:\\y", "lastActivity": "2026-11-20T10:00:00Z"}
                                              ]
                                            }
                                            """);

        var config = new LegacyConfigFile(path).Load(Defaults);

        Assert.Equal([@"D:\Projects\site"], config.History.Pinned);
        Assert.Equal([@"D:\Temp"], config.History.Hidden);
        Assert.Equal(["good-1", "bad-account"], config.PinnedSessions.Items.Select(pin => pin.Id));
        Assert.Null(config.PinnedSessions.Items[1].AccountId);
        Assert.Equal("work", config.PinnedSessions.Items[0].AccountId);
    }

    [Fact]
    public void A_default_folder_set_by_hand_counts_as_pinned()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", $$"""{"defaultFolder":"{{Json(dir.Path)}}"}""");

        var config = new LegacyConfigFile(path).Load(Defaults);

        Assert.Equal(dir.Path, config.PinnedFolder);
        Assert.Equal(dir.Path, config.DefaultFolder);
    }

    [Fact]
    public void A_last_folder_that_is_gone_is_forgotten()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", $$"""{"lastFolder":"{{Json(dir.Combine("deleted"))}}"}""");

        var config = new LegacyConfigFile(path).Load(Defaults);

        Assert.Null(config.LastFolder);
        Assert.Equal(Defaults.Home, config.DefaultFolder);
    }

    [Fact]
    public void Bad_values_fall_back_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json",
            """{"language":"ru","defaultFolder":"relative","lastFolder":"also/relative","terminal":"teletype","terminalApp":"  "}""");

        var config = new LegacyConfigFile(path).Load(Defaults);

        Assert.Equal(Language.Ru, config.Language);
        Assert.Null(config.PinnedFolder);
        Assert.Null(config.LastFolder);
        Assert.Equal(Defaults.Home, config.DefaultFolder);
        Assert.Equal(TerminalTarget.NewWindow, config.Terminal);
        Assert.Null(config.TerminalApp);
    }

    [Fact]
    public void Bad_and_repeated_hotkeys_are_dropped()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json",
            """{"hotkeys":{"toggleCard":"Ctrl+Alt+A","newAgent":"Shift+N","history":"ctrl+alt+a"}}""");

        var hotkeys = new LegacyConfigFile(path).Load(Defaults).Hotkeys;

        Assert.Equal("Ctrl+Alt+A", hotkeys.ToggleCard?.Text);
        Assert.Null(hotkeys.NewAgent);
        Assert.Null(hotkeys.History);
    }

    [Fact]
    public void A_broken_file_gives_the_defaults()
    {
        using var dir = new TempDir();
        var path = dir.Write("config.json", "][");
        Assert.Equal(Defaults, new LegacyConfigFile(path).Load(Defaults));
    }

    [Fact]
    [Trait("Paths", "Windows")]
    public void Bad_version_entries_are_dropped_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        File.WriteAllText(path, """
                                {"versions": {
                                  "claude": {"install": "relative\\claude.exe", "pinned": "2.1.330"},
                                  "codex": {"install": "C:\\tools\\codex.exe", "pinned": "latest"},
                                  "gemini": {"pinned": "1.0.0"},
                                  "antigravity": "not an object"
                                }}
                                """);

        var versions = new LegacyConfigFile(path).Load(Defaults).Versions;

        Assert.Equal(new AgentVersionPref(null, "2.1.330"), versions.For(AgentKind.Claude));
        Assert.Equal(new AgentVersionPref(@"C:\tools\codex.exe", null), versions.For(AgentKind.Codex));
        Assert.Equal(AgentVersionPref.None, versions.For(AgentKind.Antigravity));
    }

    [Fact]
    public void Bad_launch_configurations_are_dropped_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        File.WriteAllText(path, """
                                {"launchConfigs": {
                                  "claude": {"default": "gone", "items": [{"id": "Bad Id", "name": "x"}, {"id": "a", "name": "A", "args": [{"flag": "--verbose"}, {"value": "x"}, 3]},
                                                                         {"id": "a", "name": "Again"}]},
                                  "gemini": {"items": [{"id": "g", "name": "G"}]}
                                }}
                                """);

        var loaded = new LegacyConfigFile(path).Load(Defaults).LaunchConfigs.For(AgentKind.Claude);

        Assert.Equal([new LaunchConfig("a", "A", [new LaunchArgument("--verbose", null)], [])], loaded.Items);
        Assert.Null(loaded.DefaultId);
    }

    [Fact]
    public void Bad_subscription_choices_are_dropped_one_by_one()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        File.WriteAllText(path, """
                                {"launchConfigs": {"claude": {"items": [{"id": "plan", "name": "Plan"}], "subscriptions": {"work": "gone", "bad id": "plan", "x": 1, "main": "plan"}}}}
                                """);

        var choices = new LegacyConfigFile(path).Load(Defaults).LaunchConfigs.For(AgentKind.Claude).Subscriptions;

        Assert.Equal(new Dictionary<string, string> { ["main"] = "plan" }, choices);
    }

    private static string Json(string path)
    {
        return path.Replace("\\", "\\\\", StringComparison.Ordinal);
    }
}
