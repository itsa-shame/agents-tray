using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Persistence.Mapping;
using AgentsTray.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AgentsTray.Persistence.Tests;

/// <summary>A database an earlier build wrote, opened by this one: migrated, nothing lost.</summary>
public class SchemaUpgradeTests
{
    /// <summary>The last migration of schema 3 (0.10.0).</summary>
    private const string Schema3 = "20261209110817_AddStopAction";

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_schema_3_database_gets_the_machine_tables_and_keeps_its_rows()
    {
        using var dir = new TempDir();
        var file = dir.Combine("agents-tray.db");
        WriteSchema3(file);

        new AppDatabase(file).Migrate();

        Assert.Equal(["4"], SqliteProbe.Strings(file, "select cast(user_version as text) from pragma_user_version"));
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
        var work = AppStorage.ReadAccounts(store, Now).Find("work");
        Assert.NotNull(work);
        Assert.Equal("Work", work.Name);
        Assert.Equal("v1:cipher", work.ProtectedToken);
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
            new SshEndpoint("203.0.113.10", 22, "agents-tray", null));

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
            "values ('work', 0, 'claude', 'Work', 0, 'v1:cipher', '2026-11-17 12:03:20+00:00')");
        SqliteProbe.Execute(file, "insert into launch_methods (agent, account_id, app_id) values ('claude', 'work', 'vscode')");
    }
}
