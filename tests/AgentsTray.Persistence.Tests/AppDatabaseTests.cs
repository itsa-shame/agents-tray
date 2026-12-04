using AgentsTray.Persistence.CompiledModel;
using AgentsTray.Persistence.Mapping;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AgentsTray.Persistence.Tests;

public class AppDatabaseTests
{
    private static readonly string[] Tables =
    [
        "accounts", "agent_versions", "default_accounts", "general_settings", "history_folders", "hotkeys",
        "launch_agents", "launch_arguments", "launch_choices", "launch_configs", "launch_variables", "pinned_sessions",
        "tile_looks"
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
    public void Migrate_again_applies_nothing_new()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));

        database.Migrate();
        database.Migrate();

        using var context = database.CreateContext();
        Assert.Single(context.Database.GetAppliedMigrations());
        Assert.Empty(context.Database.GetPendingMigrations());
    }

    [Fact]
    public void Every_model_change_has_a_migration()
    {
        using var dir = new TempDir();
        using var context = new AppDatabase(dir.Combine("agents-tray.db")).CreateContext();

        Assert.False(context.Database.HasPendingModelChanges(),
            "The model differs from the last migration: dotnet ef migrations add <Name> --project src/AgentsTray.Core " +
            "--startup-project src/AgentsTray.Core --output-dir Storage/Migrations");
    }

    [Fact]
    public void The_compiled_model_matches_the_configurations()
    {
        using var dir = new TempDir();
        using var context = new AppDatabase(dir.Combine("agents-tray.db")).CreateContext();
        var configured = context.GetService<IDesignTimeModel>().Model;

        // Out of date: dotnet ef dbcontext optimize --project src/AgentsTray.Persistence --startup-project
        // src/AgentsTray.Persistence --output-dir CompiledModel --namespace AgentsTray.Persistence.CompiledModel
        Assert.IsType<AppDbContextModel>(context.Model);
        Assert.Equal(Shape(configured), Shape(context.Model));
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

    /// <summary>What a model maps, line by line: entity properties, tables, columns, keys and indexes.</summary>
    private static List<string> Shape(IModel model)
    {
        var properties = model.GetEntityTypes().SelectMany(entity => entity.GetProperties()
            .Select(property => $"{entity.Name}.{property.Name}: {property.ClrType.Name}"));
        var tables = model.GetRelationalModel().Tables.SelectMany(table => table.Columns
            .Select(column => $"{table.Name}.{column.Name} {column.StoreType} {(column.IsNullable ? "null" : "not null")}")
            .Append($"{table.Name} pk {Names(table.PrimaryKey!.Columns)}")
            .Concat(table.ForeignKeyConstraints.Select(key =>
                $"{table.Name} {key.Name} ({Names(key.Columns)}) -> {key.PrincipalTable.Name} {key.OnDeleteAction}"))
            .Concat(table.Indexes.Select(index => $"{table.Name} {index.Name} ({Names(index.Columns)})")));
        return properties.Concat(tables).Order(StringComparer.Ordinal).ToList();
    }

    private static string Names(IEnumerable<IColumn> columns)
    {
        return string.Join(",", columns.Select(column => column.Name));
    }

    [Fact]
    public void Columns_are_snake_case()
    {
        using var dir = new TempDir();
        var database = new AppDatabase(dir.Combine("agents-tray.db"));

        database.Migrate();

        Assert.Equal(["account_id", "position", "agent", "name", "is_main", "protected_token", "created_at"],
            SqliteProbe.Strings(database.FilePath, "select name from pragma_table_info('accounts') order by cid"));
        Assert.Equal(["id", "position", "flag", "value", "agent", "config_id"],
            SqliteProbe.Strings(database.FilePath,
                "select name from pragma_table_info('launch_arguments') order by cid"));
    }
}
