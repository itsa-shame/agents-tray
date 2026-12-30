using System.Globalization;
using System.Text;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Persistence.Mapping;
using AgentsToolkit.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Persistence.Tests;

/// <summary>A database an earlier build wrote, opened by this one: migrated, nothing lost.</summary>
public class SchemaUpgradeTests
{
    /// <summary>The last migration of schema 3 (0.10.0).</summary>
    private const string Schema3 = "20261209110817_AddStopAction";

    /// <summary>The last migration of schema 4 (remote agents R1–R3: machines, keyed by subscription id alone).</summary>
    private const string Schema4 = "20261210171554_AddMachines";

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    /// <summary>An encrypted setup token as the column protected_token kept it, until schema 8.</summary>
    private const string Cipher = "v1:cipher-of-a-setup-token";

    /// <summary>A pin's folder, a full path on any OS.</summary>
    private static readonly string Site = Path.Combine(Path.GetTempPath(), "site");

    [Fact]
    public void A_schema_3_database_gets_the_machine_tables_and_keeps_its_rows()
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema3(file);

        new AppDatabase(file).Migrate();

        Assert.Equal([AppDatabase.SchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)],
            SqliteProbe.Strings(file, "select cast(user_version as text) from pragma_user_version"));
        Assert.Equal(0, SqliteProbe.Count(file, "machines"));
        Assert.Equal(0, SqliteProbe.Count(file, "folder_mappings"));
        var store = new UnitOfWorkFactory(new AppDatabase(file));
        var config = AppStorage.ReadConfig(store, AppConfig.Defaults(dir.Path));
        Assert.Equal(Language.Ru, config.Language);
        Assert.Equal(TerminalTarget.NewTab, config.Terminal);
        Assert.Equal(AgentKind.Codex, config.DefaultAgent);
        Assert.Equal(StopAction.CloseWindow, config.StopAction);
        Assert.Equal("kitty", config.LaunchMethods.DefaultId);
        Assert.Equal("vscode", config.LaunchMethods.ForSubscription(AgentKind.Claude, "work"));
        Assert.True(config.Machines.IsEmpty);
        var accounts = AppStorage.ReadAccounts(store, Now);
        var work = accounts.Find("work");
        Assert.NotNull(work);
        // Schema 8: the setup token is gone; the subscription stays, a folder one now, with its launch method.
        Assert.Equal("Work", work.Name);
        Assert.True(work.HasFolder);
        Assert.DoesNotContain("protected_token",
            SqliteProbe.Strings(file, "select name from pragma_table_info('accounts')"));
    }

    [Fact]
    public void An_upgraded_database_stores_servers()
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema3(file);
        var database = new AppDatabase(file);
        database.Migrate();
        var store = new UnitOfWorkFactory(database);
        var defaults = AppConfig.Defaults(dir.Path);
        var server = Machine.Server("build-server", "Build server",
            new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null));

        var config = AppStorage.ReadConfig(store, defaults) with { Machines = StoredMachines.None.With(server) };
        using (var unit = store.Begin())
        {
            AppConfigMapper.Write(unit, config);
            unit.Commit();
        }

        var loaded = AppStorage.ReadConfig(store, defaults);
        Assert.Equal([server], loaded.Machines.Items);
        Assert.Equal(Language.Ru, loaded.Language);
    }

    [Fact]
    public void A_schema_4_database_keeps_its_rows_as_this_computer_s()
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema4(file);

        new AppDatabase(file).Migrate();

        Assert.Equal([AppDatabase.SchemaVersion.ToString(CultureInfo.InvariantCulture)],
            SqliteProbe.Strings(file, "select cast(user_version as text) from pragma_user_version"));
        Assert.Equal(["local"], SqliteProbe.Strings(file, "select distinct machine_id from tile_looks"));
        Assert.Equal(["local"], SqliteProbe.Strings(file, "select distinct machine_id from launch_methods"));
        Assert.Equal(["local"], SqliteProbe.Strings(file, "select distinct machine_id from pinned_sessions"));
        Assert.Equal(["local"], SqliteProbe.Strings(file, "select distinct machine_id from default_accounts"));
        var store = new UnitOfWorkFactory(new AppDatabase(file));
        var config = AppStorage.ReadConfig(store, AppConfig.Defaults(dir.Path));
        Assert.Equal(TileColor.Teal, config.Tiles.For("work").Color);
        Assert.Equal("vscode", config.LaunchMethods.ForSubscription(AgentKind.Claude, "work"));
        var pin = Assert.Single(config.PinnedSessions.Items);
        Assert.Null(pin.MachineId);
        Assert.Equal("11111111-2222-4333-8444-555555555555", pin.Id);
        // The setup-token subscription it had is a folder one since schema 8, still the default with its look.
        var accounts = AppStorage.ReadAccounts(store, Now);
        Assert.Equal("work", accounts.Default.Id);
        Assert.True(accounts.Find("work")!.HasFolder);
    }

    [Fact]
    public void An_upgraded_database_keeps_a_server_s_tile_look_launch_method_pin_and_default_by_machine()
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema4(file);
        var database = new AppDatabase(file);
        database.Migrate();
        var store = new UnitOfWorkFactory(database);
        var defaults = AppConfig.Defaults(dir.Path);
        var stored = AppStorage.ReadConfig(store, defaults);
        var pin = new PinnedSession("11111111-2222-4333-8444-555555555555", AgentKind.Codex, null, "Fix", Site, Now)
            { MachineId = "build-server" };
        var config = stored with
        {
            Tiles = stored.Tiles.With("build-server/work", new TileLook(true, TileColor.Pink)),
            LaunchMethods = stored.LaunchMethods.WithSubscription(AgentKind.Claude, "build-server/work", "kitty"),
            PinnedSessions = stored.PinnedSessions.Pin(pin)
        };
        var accounts = AppStorage.ReadAccounts(store, Now);
        var server = new Domain.Accounts.Account("work", "Work", false, Now) { MachineId = "build-server" };
        using (var unit = store.Begin())
        {
            AppConfigMapper.Write(unit, config);
            AccountsMapper.Write(unit, accounts.SetDefaultTo(server).Value!);
            unit.Commit();
        }

        var loaded = AppStorage.ReadConfig(store, defaults);
        Assert.Equal(TileColor.Teal, loaded.Tiles.For("work").Color);
        Assert.Equal(new TileLook(true, TileColor.Pink), loaded.Tiles.For("build-server/work"));
        Assert.Equal("vscode", loaded.LaunchMethods.ForSubscription(AgentKind.Claude, "work"));
        Assert.Equal("kitty", loaded.LaunchMethods.ForSubscription(AgentKind.Claude, "build-server/work"));
        Assert.Equal(2, loaded.PinnedSessions.Items.Count);
        Assert.True(loaded.PinnedSessions.Contains("build-server", pin.Id));
        Assert.True(loaded.PinnedSessions.Contains(pin.Id));
        Assert.Equal("build-server/work", AppStorage.ReadAccounts(store, Now).DefaultKeyOf(AgentKind.Claude));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void A_migration_is_logged_with_its_schemas_and_how_long_it_took(int schema)
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema(file, schema);
        var logger = new ListLogger<SchemaUpgradeTests>();

        new AppDatabase(file).Migrate(logger);

        var line = Assert.Single(logger.Lines);
        Assert.Equal(LogLevel.Information, line.Level);
        Assert.Matches($@"^settings database: migrated schema {schema} -> {AppDatabase.SchemaVersion} in \d+ ms$",
            line.Text);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void A_migrated_file_keeps_no_trace_of_the_setup_tokens(int schema)
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema(file, schema);
        Assert.True(Holds(file, Cipher));

        new AppDatabase(file).Migrate();

        // Neither in the pages the dropped column left nor in the WAL.
        Assert.False(Holds(file, Cipher));
        Assert.False(Holds(file + "-wal", Cipher));
    }

    [Fact]
    public void An_up_to_date_database_logs_no_migration()
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema4(file);
        var database = new AppDatabase(file);
        database.Migrate();
        var logger = new ListLogger<SchemaUpgradeTests>();

        database.Migrate(logger);

        Assert.Empty(logger.Lines);
    }

    private static bool Holds(string file, string text)
    {
        return File.Exists(file) && File.ReadAllBytes(file).AsSpan().IndexOf(Encoding.ASCII.GetBytes(text)) >= 0;
    }

    private static void WriteSchema(string file, int schema)
    {
        switch (schema)
        {
            case 3:
                WriteSchema3(file);
                break;
            case 4:
                WriteSchema4(file);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(schema), schema, "only schemas 3 and 4 have fixtures");
        }
    }

    /// <summary>Schema 4 (R1–R3) with this computer's tile look, launch method, pin and default subscription.</summary>
    private static void WriteSchema4(string file)
    {
        using (var context = new AppDbContext(AppDatabase.OptionsFor(file)))
        {
            context.GetService<IMigrator>().Migrate(Schema4);
        }

        SqliteProbe.Execute(file, "pragma user_version = 4");
        SqliteProbe.Execute(file,
            "insert into general_settings (id, language, terminal, default_agent, stop_action) " +
            "values (1, 'en', 'newWindow', 'claude', 'closeTab')");
        SqliteProbe.Execute(file,
            "insert into accounts (account_id, position, agent, name, is_main, protected_token, created_at) " +
            $"values ('work', 0, 'claude', 'Work', 0, '{Cipher}', '2026-11-17 12:03:20+00:00')");
        SqliteProbe.Execute(file, "insert into default_accounts (agent, account_id) values ('claude', 'work')");
        SqliteProbe.Execute(file, "insert into tile_looks (account_id, hidden, color) values ('work', 0, 'teal')");
        SqliteProbe.Execute(file, "insert into launch_methods (agent, account_id, app_id) values ('claude', 'work', 'vscode')");
        SqliteProbe.Execute(file,
            "insert into pinned_sessions (session_id, position, agent, title, folder, last_activity) values " +
            $"('11111111-2222-4333-8444-555555555555', 0, 'claude', 'Fix', '{Site}', '2026-11-17 12:03:20+00:00')");
    }

    /// <summary>The schema 0.10.0 left (its migrations, user_version 3) with a few rows of its tables.</summary>
    private static void WriteSchema3(string file)
    {
        using (var context = new AppDbContext(AppDatabase.OptionsFor(file)))
        {
            context.GetService<IMigrator>().Migrate(Schema3);
        }

        SqliteProbe.Execute(file, "pragma user_version = 3");
        SqliteProbe.Execute(file,
            "insert into general_settings (id, language, terminal, default_agent, stop_action, launch_app) " +
            "values (1, 'ru', 'newTab', 'codex', 'closeWindow', 'kitty')");
        SqliteProbe.Execute(file,
            "insert into accounts (account_id, position, agent, name, is_main, protected_token, created_at) " +
            $"values ('work', 0, 'claude', 'Work', 0, '{Cipher}', '2026-11-17 12:03:20+00:00')");
        SqliteProbe.Execute(file, "insert into launch_methods (agent, account_id, app_id) values ('claude', 'work', 'vscode')");
    }
}
