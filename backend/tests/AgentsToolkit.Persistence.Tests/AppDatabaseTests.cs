using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Persistence.Tests;

public class AppDatabaseTests
{
    private static readonly string[] Tables =
    [
        "accounts", "agent_token_subscriptions", "agent_tokens", "agent_versions", "browser_profiles", "default_accounts", "folder_mappings", "general_settings", "hidden_folders",
        "history_folders", "hotkeys", "launch_agents", "launch_arguments", "launch_choices", "launch_configs", "launch_methods",
        "launch_variables", "machines", "pinned_sessions", "telemetry_allowed", "tile_looks"
    ];

    [Fact]
    public void Migrate_creates_the_folder_and_every_table()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("data", "agents-tray.db"));

        database.Migrate();

        Assert.Equal(Tables, SqliteProbe.Strings(database.FilePath,
            "select name from sqlite_master where type = 'table' and name not like 'sqlite_%' " +
            "and name not like '\\_\\_EF%' escape '\\' order by name"));
    }

    [Fact]
    public void A_new_file_logs_the_schema_it_was_created_with()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));
        var logger = new ListLogger<AppDatabaseTests>();

        database.Migrate(logger);

        var line = Assert.Single(logger.Lines);
        Assert.Equal(LogLevel.Information, line.Level);
        Assert.Matches($@"^settings database: created schema {AppDatabase.SchemaVersion} in \d+ ms$", line.Text);
    }

    [Fact]
    public void Migrate_again_applies_nothing_new()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));

        database.Migrate();
        database.Migrate();

        using var context = database.CreateContext();
        Assert.Equal(AppDatabase.SchemaVersion, context.Database.GetAppliedMigrations().Count());
        Assert.Empty(context.Database.GetPendingMigrations());
    }

    [Fact]
    public void Every_model_change_has_a_migration()
    {
        using var dir = new TempDir();
        using var context = new AppDatabase(dir.Combine("agents-tray.db")).CreateContext();

        Assert.False(context.Database.HasPendingModelChanges(),
            "The model differs from the last migration: dotnet ef migrations add <Name> --project backend/src/AgentsToolkit.Persistence " +
            "--startup-project backend/src/AgentsToolkit.Persistence --output-dir Migrations");
    }

    [Fact]
    public void The_schema_version_counts_the_migrations_and_is_kept_in_the_file()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));

        database.Migrate();

        using var context = database.CreateContext();
        var migrations = context.Database.GetMigrations().Count();
        Assert.Equal(AppDatabase.SchemaVersion, migrations);
        Assert.Equal([AppDatabase.SchemaVersion.ToString()], SqliteProbe.Strings(database.FilePath,
            "select cast(user_version as text) from pragma_user_version"));
    }

    [Fact]
    public void A_file_at_the_schema_version_is_not_migrated_again()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));
        database.Migrate();
        SqliteProbe.Execute(database.FilePath, "delete from __EFMigrationsHistory");

        database.Migrate();

        Assert.Equal(0, SqliteProbe.Count(database.FilePath, "__EFMigrationsHistory"));
    }

    [Fact]
    public void The_database_is_in_wal_mode()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));

        database.Migrate();

        Assert.Equal(["wal"], SqliteProbe.Strings(database.FilePath, "pragma journal_mode"));
    }

    [Fact]
    public void Columns_are_snake_case()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));

        database.Migrate();

        // Schema 8 dropped a column, which SQLite does by making the table again: its columns in name order; schema 11
        // added shared_memory after them, schema 12 shared_toolkit.
        Assert.Equal(
            ["account_id", "agent", "created_at", "is_main", "is_master", "name", "position", "shared_memory", "shared_toolkit"],
            SqliteProbe.Strings(database.FilePath, "select name from pragma_table_info('accounts') order by cid"));
        Assert.Equal(["id", "position", "flag", "value", "agent", "config_id"],
            SqliteProbe.Strings(database.FilePath,
                "select name from pragma_table_info('launch_arguments') order by cid"));
        Assert.Equal(["machine_id", "position", "name", "address", "port", "user", "identity_file", "known_build"],
            SqliteProbe.Strings(database.FilePath, "select name from pragma_table_info('machines') order by cid"));
        Assert.Equal(
            ["machine_id", "local_folder", "server_folder", "ignores", "line_endings", "exchanged_refs"],
            SqliteProbe.Strings(database.FilePath,
                "select name from pragma_table_info('folder_mappings') order by cid"));
    }
}
