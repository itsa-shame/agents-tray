using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Tests.Mapping;

public class AppConfigMapperTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Nothing_saved_reads_as_null()
    {
        using var db = new TestDatabase();

        Assert.Null(db.Read(work => AppConfigMapper.Read(work, Defaults(db))));
    }

    [Fact]
    public void Every_setting_reads_back_as_saved()
    {
        using var db = new TestDatabase();
        var config = FullConfig(db);

        db.Commit(work => AppConfigMapper.Write(work, config));

        Assert.Equal(config, db.Read(work => AppConfigMapper.Read(work, Defaults(db))));
    }

    [Fact]
    public void Saving_the_same_settings_again_keeps_them()
    {
        using var db = new TestDatabase();
        var config = FullConfig(db);
        db.Commit(work => AppConfigMapper.Write(work, config));
        var flags = SqliteProbe.Strings(db.File, "select cast(id as text) from launch_arguments order by id");

        db.Commit(work => AppConfigMapper.Write(work, config));

        Assert.Equal(config, db.Read(work => AppConfigMapper.Read(work, Defaults(db))));
        Assert.Equal(flags, SqliteProbe.Strings(db.File, "select cast(id as text) from launch_arguments order by id"));
    }

    [Fact]
    public void A_last_folder_that_is_gone_is_forgotten_and_a_pinned_one_kept()
    {
        using var db = new TestDatabase();
        var gone = db.Dir.Combine("gone");
        db.Commit(work => AppConfigMapper.Write(work, Defaults(db) with { PinnedFolder = gone, LastFolder = gone }));

        var read = db.Read(work => AppConfigMapper.Read(work, Defaults(db)))!;

        Assert.Equal(gone, read.PinnedFolder);
        Assert.Null(read.LastFolder);
    }

    [Fact]
    public void Values_that_are_not_valid_fall_back_one_by_one()
    {
        using var db = new TestDatabase();
        SqliteProbe.Execute(db.File,
            "insert into general_settings (id, language, terminal, terminal_app, default_agent, pinned_folder, " +
            "subscription_view) values (1, 'ru', 'sideways', '   ', 'gemini', 'relative/folder', 'icons')");
        SqliteProbe.Execute(db.File,
            "insert into hotkeys (action, hotkey) values ('toggleCard', 'Ctrl+Alt+K'), ('history', 'nonsense'), " +
            "('unknown', 'Ctrl+Alt+H')");
        SqliteProbe.Execute(db.File,
            "insert into tile_looks (account_id, hidden, color) values ('work', 1, 'violet'), ('Bad Id', 1, null)");

        var read = db.Read(work => AppConfigMapper.Read(work, Defaults(db)))!;

        Assert.Equal(Language.Ru, read.Language);
        Assert.Equal(TerminalTarget.NewWindow, read.Terminal);
        Assert.Null(read.TerminalApp);
        Assert.Equal(AgentKind.Claude, read.DefaultAgent);
        Assert.Null(read.PinnedFolder);
        Assert.Equal(TileMode.TwoRows, read.SubscriptionView);
        Assert.Equal(Hotkeys.None with { ToggleCard = Hotkey.Parse("Ctrl+Alt+K") }, read.Hotkeys);
        Assert.Equal(new TileLook(true), read.Tiles.Find("work"));
        Assert.Single(read.Tiles.Entries);
    }

    [Fact]
    public void A_shortcut_an_earlier_action_has_is_dropped()
    {
        using var db = new TestDatabase();
        db.Commit(work => AppConfigMapper.Write(work, Defaults(db)));
        SqliteProbe.Execute(db.File,
            "insert into hotkeys (action, hotkey) values ('toggleCard', 'Ctrl+Alt+K'), ('newAgent', 'Ctrl+Alt+K')");

        var read = db.Read(work => AppConfigMapper.Read(work, Defaults(db)))!;

        Assert.Equal(Hotkey.Parse("Ctrl+Alt+K"), read.Hotkeys.ToggleCard);
        Assert.Null(read.Hotkeys.NewAgent);
    }

    [Fact]
    public void A_pin_goes_first_and_an_unpin_removes_its_row()
    {
        using var db = new TestDatabase();
        var first = Pin(db, "first");
        var second = Pin(db, "second");
        var config = Defaults(db) with { PinnedSessions = PinnedSessions.None.Pin(first) };
        db.Commit(work => AppConfigMapper.Write(work, config));

        db.Commit(work => AppConfigMapper.Write(work, config with { PinnedSessions = config.PinnedSessions.Pin(second) }));

        Assert.Equal(["second", "first"],
            SqliteProbe.Strings(db.File, "select session_id from pinned_sessions order by position"));
        db.Commit(work => AppConfigMapper.Write(work,
            config with { PinnedSessions = config.PinnedSessions.Pin(second).Unpin("first") }));
        Assert.Equal(["second"], SqliteProbe.Strings(db.File, "select session_id from pinned_sessions"));
    }

    [Fact]
    public void An_agent_without_configurations_stays_empty_and_an_unlisted_one_gets_the_presets()
    {
        using var db = new TestDatabase();
        var config = Defaults(db) with
        {
            LaunchConfigs = LaunchConfigs.None.With(AgentKind.Claude, AgentLaunchConfigs.None)
        };
        db.Commit(work => AppConfigMapper.Write(work, config));

        var read = db.Read(work => AppConfigMapper.Read(work, Defaults(db)))!;

        Assert.True(read.LaunchConfigs.For(AgentKind.Claude).IsEmpty);
        Assert.Equal(LaunchPresets.All.For(AgentKind.Codex), read.LaunchConfigs.For(AgentKind.Codex));
    }

    [Fact]
    public void Removing_a_configuration_removes_its_flags_and_the_default_and_choices_on_it()
    {
        using var db = new TestDatabase();
        var config = FullConfig(db);
        db.Commit(work => AppConfigMapper.Write(work, config));
        var claude = config.LaunchConfigs.For(AgentKind.Claude).Remove("plan");

        db.Commit(work => AppConfigMapper.Write(work,
            config with { LaunchConfigs = config.LaunchConfigs.With(AgentKind.Claude, claude) }));

        var read = db.Read(work => AppConfigMapper.Read(work, Defaults(db)))!;
        Assert.Equal(claude, read.LaunchConfigs.For(AgentKind.Claude));
        Assert.Null(read.LaunchConfigs.For(AgentKind.Claude).DefaultId);
        Assert.Equal(0, SqliteProbe.Count(db.File, "launch_arguments", "agent = 'claude'"));
        Assert.Equal(["side"], SqliteProbe.Strings(db.File, "select account_id from launch_choices where agent = 'claude'"));
    }

    [Fact]
    public void A_deleted_token_leaves_no_row_and_a_changed_one_keeps_its_text()
    {
        using var db = new TestDatabase();
        var config = FullConfig(db);
        db.Commit(work => AppConfigMapper.Write(work, config));

        var tokens = config.AgentTokens.Without("t1");
        tokens = tokens.With(tokens.Items[0] with { Subscriptions = ["main"] });
        db.Commit(work => AppConfigMapper.Write(work,
            config with { AgentTokens = tokens, AgentTokenSecrets = config.AgentTokenSecrets.For(tokens) }));

        var read = db.Read(work => AppConfigMapper.Read(work, Defaults(db)))!;
        Assert.Equal(tokens, read.AgentTokens);
        Assert.Equal(config.AgentTokenSecrets.Of("t2"), read.AgentTokenSecrets.Of("t2"));
        Assert.Equal(["t2"], SqliteProbe.Strings(db.File, "select token_id from agent_tokens"));
        Assert.Equal(["main"], SqliteProbe.Strings(db.File, "select account_id from agent_token_subscriptions"));
    }

    private static AppConfig Defaults(TestDatabase db)
    {
        return AppConfig.Defaults(db.Dir.Path);
    }

    private static PinnedSession Pin(TestDatabase db, string id)
    {
        return new PinnedSession(id, AgentKind.Codex, "work", $"Session {id}", db.Dir.Path, Now);
    }

    /// <summary>A value in every setting, every agent listed in the launch configurations.</summary>
    private static AppConfig FullConfig(TestDatabase db)
    {
        var last = Directory.CreateDirectory(db.Dir.Combine("last")).FullName;
        var plan = new LaunchConfig("plan", "Plan",
            [new LaunchArgument("--permission-mode", "plan"), new LaunchArgument("--verbose", null)],
            [new EnvVariable("MAX_THINKING_TOKENS", "1000")]);
        var claude = new AgentLaunchConfigs([plan], "plan")
        {
            Subscriptions = new Dictionary<string, string> { ["work"] = "plan", ["side"] = AgentLaunchConfigs.NoneChoice }
        };
        var tokens = new AgentTokens([
            new AgentToken("t2", "Everything", new AgentSessions(true, true, true), ["codex", "work"], true),
            new AgentToken("t1", "Review", new AgentSessions(false, true), [])
        ]);
        return new AppConfig(Language.Ru, db.Dir.Path, TerminalTarget.NewTab, "kitty", AgentKind.Codex,
            db.Dir.Combine("pinned"), last)
        {
            Hotkeys = Hotkeys.None with { ToggleCard = Hotkey.Parse("Ctrl+Alt+K"), History = Hotkey.Parse("Ctrl+Alt+H") },
            SubscriptionView = TileMode.List,
            Tiles = TileLooks.None.With("work", new TileLook(true, TileColor.Teal)).With("codex", new TileLook(Color: TileColor.Pink)),
            History = new HistoryFolders([db.Dir.Combine("b"), db.Dir.Combine("a")], [db.Dir.Combine("hidden")]),
            HiddenFolders = new HiddenFolders([db.Dir.Combine("old"), db.Dir.Combine("downloads")]),
            Telemetry = new TelemetryChoices(["codex-analytics", "claude-error-reports"]),
            PinnedSessions = new PinnedSessions([Pin(db, "second"), Pin(db, "first")]),
            Versions = AgentVersionPrefs.None.With(AgentKind.Codex, new AgentVersionPref(db.Dir.Combine("codex"), "1.2.3")),
            LaunchConfigs = LaunchConfigs.None.With(AgentKind.Claude, claude).FillFrom(LaunchPresets.All),
            LaunchMethods = LaunchMethods.None.WithDefault("wezterm")
                .WithSubscription(AgentKind.Claude, "work", "vscode")
                .WithSubscription(AgentKind.Codex, "codex", "rider"),
            StopAction = StopAction.CloseWindow,
            SharedMemory = true,
            SharedToolkit = true,
            AgentSessions = new AgentSessions(true, true, true),
            AgentTokens = tokens,
            AgentTokenSecrets = AgentTokenSecrets.None.For(tokens)
        };
    }
}
