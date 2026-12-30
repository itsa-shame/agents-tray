using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Tests.Mapping;

/// <summary>What each setting leaves in the database, and that clearing it leaves nothing behind.</summary>
public class StoredConfigTests
{
    [Fact]
    public void Plain_settings_read_back_as_saved()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var config = new AppConfig(Language.Ru, db.Dir.Path, TerminalTarget.NewTab, "foot", AgentKind.Antigravity,
            db.Dir.Path, Directory.CreateDirectory(db.Dir.Combine("site")).FullName);

        Assert.Equal(config, StoredSettings.RoundTrip(config, defaults));
    }

    [Fact]
    public void The_subscription_view_is_kept_only_while_chosen()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);

        Save(db, defaults with { SubscriptionView = TileMode.TwoRows });
        Assert.Equal(["icons"], SqliteProbe.Strings(db.File, "select subscription_view from general_settings"));
        Assert.Equal(TileMode.TwoRows, AppStorage.ReadConfig(db.Factory, defaults).SubscriptionView);

        Save(db, defaults);
        Assert.Null(AppStorage.ReadConfig(db.Factory, defaults).SubscriptionView);
    }

    [Fact]
    public void Tile_looks_are_stored_by_subscription_and_a_default_look_is_not()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var tiles = TileLooks.None
            .With("work-2", new TileLook(true))
            .With("main", new TileLook(Color: TileColor.Blue))
            .With("codex", TileLook.Default);

        Save(db, defaults with { Tiles = tiles });

        Assert.Equal(tiles.Normalized(), AppStorage.ReadConfig(db.Factory, defaults).Tiles);
        Assert.Equal(["main", "work-2"], SqliteProbe.Strings(db.File, "select account_id from tile_looks order by account_id"));
        Assert.Equal(["blue"], SqliteProbe.Strings(db.File, "select color from tile_looks where account_id = 'main'"));

        Save(db, defaults);
        Assert.Equal(0, SqliteProbe.Count(db.File, "tile_looks"));
    }

    [Fact]
    public void Browser_profiles_are_stored_by_subscription_and_removed_when_cleared()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var browsers = BrowserProfiles.None
            .With("work", new BrowserProfile(BrowserKind.Chrome, "Profile 2"))
            .With("build/main", new BrowserProfile(BrowserKind.Edge, "Default"));

        Save(db, defaults with { Browsers = browsers });

        Assert.Equal(browsers, AppStorage.ReadConfig(db.Factory, defaults).Browsers);
        Assert.Equal(["build|main|edge|Default", "local|work|chrome|Profile 2"],
            SqliteProbe.Strings(db.File,
                "select bp.machine_id || '|' || bp.account_id || '|' || bp.browser || '|' || bp.folder " +
                "from browser_profiles bp order by bp.machine_id"));

        Save(db, defaults);
        Assert.Equal(0, SqliteProbe.Count(db.File, "browser_profiles"));
    }

    [Fact]
    public void History_folders_and_pinned_sessions_are_stored_and_removed_when_cleared()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var folders = HistoryFolders.None.Pin(db.Dir.Combine("site")).Pin(db.Dir.Combine("api")).Hide(db.Dir.Combine("tmp"));
        var pins = PinnedSessions.None
            .Pin(new PinnedSession("11111111-2222-4333-8444-555555555555", AgentKind.Claude, null, "Release notes",
                db.Dir.Combine("site"), DateTimeOffset.FromUnixTimeSeconds(1_794_917_000)))
            .Pin(new PinnedSession("thread-1", AgentKind.Codex, "work", "Fix tests", db.Dir.Combine("api"),
                DateTimeOffset.FromUnixTimeSeconds(1_794_910_000)));

        Save(db, defaults with { History = folders, PinnedSessions = pins });

        var loaded = AppStorage.ReadConfig(db.Factory, defaults);
        Assert.Equal(folders, loaded.History);
        Assert.Equal(pins, loaded.PinnedSessions);

        Save(db, defaults);
        Assert.Equal(0, SqliteProbe.Count(db.File, "history_folders"));
        Assert.Equal(0, SqliteProbe.Count(db.File, "pinned_sessions"));
    }

    [Fact]
    public void Unpinning_the_folder_leaves_the_last_one()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);

        Save(db, defaults with { PinnedFolder = db.Dir.Path });
        Save(db, defaults with { LastFolder = db.Dir.Path });

        var loaded = AppStorage.ReadConfig(db.Factory, defaults);
        Assert.Null(loaded.PinnedFolder);
        Assert.Equal(db.Dir.Path, loaded.LastFolder);
    }

    [Fact]
    public void Hotkeys_are_stored_and_removed_when_none()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var hotkeys = Hotkeys.None
            .With(HotkeyAction.ToggleCard, Hotkey.Parse("Ctrl+Alt+A"))
            .With(HotkeyAction.History, Hotkey.Parse("Win+Shift+H"));

        Save(db, defaults with { Hotkeys = hotkeys });
        Assert.Equal(["Ctrl+Alt+A"], SqliteProbe.Strings(db.File, "select hotkey from hotkeys where action = 'toggleCard'"));
        Assert.Equal(hotkeys, AppStorage.ReadConfig(db.Factory, defaults).Hotkeys);

        Save(db, defaults);
        Assert.Equal(0, SqliteProbe.Count(db.File, "hotkeys"));
    }

    [Fact]
    public void The_default_agent_is_saved_and_a_bad_value_falls_back()
    {
        using var db = new TestDatabase();
        var defaults = AppConfig.Defaults(db.Dir.Path);

        var loaded = StoredSettings.RoundTrip(defaults with { DefaultAgent = AgentKind.Codex }, defaults);
        Save(db, defaults);
        SqliteProbe.Execute(db.File, "update general_settings set default_agent = 'gemini'");

        Assert.Equal(AgentKind.Codex, loaded.DefaultAgent);
        Assert.Equal(AgentKind.Claude, AppStorage.ReadConfig(db.Factory, defaults).DefaultAgent);
    }

    [Fact]
    public void The_chosen_install_and_the_pinned_version_are_saved_per_agent_and_removed_when_empty()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var versions = AgentVersionPrefs.None
            .With(AgentKind.Claude, new AgentVersionPref(db.Dir.Combine("claude.exe"), "2.1.330"))
            .With(AgentKind.Antigravity, new AgentVersionPref(null, "1.5.18"));

        Save(db, defaults with { Versions = versions });

        Assert.Equal(versions, AppStorage.ReadConfig(db.Factory, defaults).Versions);
        Assert.Equal(["2.1.330"], SqliteProbe.Strings(db.File, "select pinned from agent_versions where agent = 'claude'"));

        Save(db, defaults);
        Assert.Equal(0, SqliteProbe.Count(db.File, "agent_versions"));
        Assert.True(AppStorage.ReadConfig(db.Factory, defaults).Versions.IsEmpty);
    }

    private static AppConfig Defaults(TestDatabase db)
    {
        return new AppConfig(Language.En, db.Dir.Path, TerminalTarget.NewWindow);
    }

    private static void Save(TestDatabase db, AppConfig config)
    {
        db.Commit(work => AppConfigMapper.Write(work, config));
    }
}
