using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.Keys;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Persistence.Tests;

public class AppStorageTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private const string AccountsJson = """
                                        {"defaultAccountId":"work","accounts":[
                                          {"id":"main","name":"Main","isMain":true,"createdAt":"2026-11-17T10:00:00+00:00"},
                                          {"id":"work","name":"Work","isMain":false,"protectedToken":"cipher","createdAt":"2026-11-17T10:00:00+00:00"}
                                        ]}
                                        """;

    [Fact]
    public void Nothing_to_import_reads_the_defaults_and_the_initial_subscriptions()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);

        var store = Open(paths);

        Assert.Equal(Defaults(dir), AppStorage.ReadConfig(store, Defaults(dir)));
        Assert.Equal(AccountsState.Initial(Now).Accounts, AppStorage.ReadAccounts(store, Now).Accounts);
        Assert.True(File.Exists(paths.DatabaseFile));
    }

    [Fact]
    public void Both_files_are_imported_once_and_renamed()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        File.WriteAllText(paths.ConfigFile, """{"language":"ru","terminal":"newTab"}""");
        File.WriteAllText(paths.AccountsFile, AccountsJson);

        var store = Open(paths);

        var config = AppStorage.ReadConfig(store, Defaults(dir));
        var accounts = AppStorage.ReadAccounts(store, Now);
        Assert.Equal(Language.Ru, config.Language);
        Assert.Equal(TerminalTarget.NewTab, config.Terminal);
        Assert.Equal(["main", "work", "codex", "antigravity"], accounts.Accounts.Select(account => account.Id));
        Assert.Equal("work", accounts.Default.Id);
        Assert.False(File.Exists(paths.ConfigFile));
        Assert.False(File.Exists(paths.AccountsFile));
        Assert.True(File.Exists(paths.ConfigFile + ".imported"));
        Assert.True(File.Exists(paths.AccountsFile + ".imported"));
    }

    [Fact]
    public void A_config_file_that_comes_back_is_not_imported_over_the_database()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        File.WriteAllText(paths.ConfigFile, """{"language":"ru"}""");
        Open(paths);
        File.WriteAllText(paths.ConfigFile, """{"language":"en"}""");

        var store = Open(paths);

        Assert.Equal(Language.Ru, AppStorage.ReadConfig(store, Defaults(dir)).Language);
        Assert.True(File.Exists(paths.ConfigFile));
    }

    [Fact]
    public void Each_file_is_imported_on_its_own()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        File.WriteAllText(paths.AccountsFile, AccountsJson);

        var store = Open(paths);

        Assert.Equal(Defaults(dir), AppStorage.ReadConfig(store, Defaults(dir)));
        Assert.Equal("work", AppStorage.ReadAccounts(store, Now).Default.Id);
        Assert.False(File.Exists(paths.ConfigFile + ".imported"));
    }

    [Fact]
    public void A_broken_accounts_file_is_kept_aside_and_the_initial_subscriptions_are_stored()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        File.WriteAllText(paths.AccountsFile, "[[[");
        var logger = new ListLogger<AppStorageTests>();

        var store = AppStorage.Open(paths, Defaults(dir), Now, logger, Key(paths));

        Assert.Equal(AccountsState.Initial(Now).Accounts, AppStorage.ReadAccounts(store, Now).Accounts);
        Assert.Single(Directory.GetFiles(dir.Path, "accounts.json.corrupt-*"));
        Assert.False(File.Exists(paths.AccountsFile + ".imported"));
        Assert.DoesNotContain(logger.Lines, line => line.Level >= LogLevel.Warning);
    }

    [Fact]
    public void A_damaged_database_is_moved_aside_and_the_settings_start_over()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        File.WriteAllText(paths.PlainDatabaseFile, "this is not a database, only some text long enough for a header");

        var store = Open(paths);

        Assert.Equal(Defaults(dir), AppStorage.ReadConfig(store, Defaults(dir)));
        Assert.Single(Directory.GetFiles(dir.Path, "agents-tray.db.corrupt-*"));
    }

    [Fact]
    public void Nothing_in_the_files_can_be_read_without_the_key()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        Save(Open(paths), "FINDME-secret");

        foreach (var file in Directory.GetFiles(dir.Path, "settings.db*"))
        {
            var text = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(file));
            Assert.DoesNotContain("FINDME", text, StringComparison.Ordinal);
            Assert.DoesNotContain("SQLite format", text, StringComparison.Ordinal);
        }

        Assert.Equal("FINDME-secret", AppStorage.ReadConfig(Open(paths), Defaults(dir)).TerminalApp);
    }

    [Fact]
    public void The_plain_database_of_an_older_version_becomes_the_encrypted_one_and_goes()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var plain = new AppDatabase(paths.PlainDatabaseFile);
        plain.Migrate();
        // What only the WAL holds comes along: this connection keeps it from being written back.
        using (AppDatabase.Connect(paths.PlainDatabaseFile, null))
        {
            Save(new UnitOfWorkFactory(plain), "kitty");
            File.Copy(paths.PlainDatabaseFile, dir.Combine("copy"));
        }

        var store = Open(paths);

        Assert.Equal("kitty", AppStorage.ReadConfig(store, Defaults(dir)).TerminalApp);
        Assert.Empty(Directory.GetFiles(dir.Path, "agents-tray.db*"));
        Assert.Equal(["copy", "settings.db", "settings.db-shm", "settings.db-wal", "settings.key", "settings.lock"],
            Directory.GetFiles(dir.Path).Select(Path.GetFileName).Append("settings.db-shm").Append("settings.db-wal")
                .Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Without_its_key_the_database_is_refused_and_stays()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        Save(Open(paths), "kitty");
        var key = File.ReadAllText(paths.DatabaseKeyFile);

        File.Delete(paths.DatabaseKeyFile);
        Assert.Throws<StorageException>(() => Open(paths));
        Assert.False(File.Exists(paths.DatabaseKeyFile));
        new FileDatabaseKey(paths.DatabaseKeyFile).GetOrCreate();
        Assert.Contains("does not open with its key", Assert.Throws<StorageException>(() => Open(paths)).Message,
            StringComparison.Ordinal);

        File.WriteAllText(paths.DatabaseKeyFile, key);
        Assert.Equal("kitty", AppStorage.ReadConfig(Open(paths), Defaults(dir)).TerminalApp);
        Assert.Empty(Directory.GetFiles(dir.Path, "*.corrupt-*"));
    }

    [Fact]
    public void A_database_an_older_version_makes_later_is_not_touched()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        Save(Open(paths), "kitty");
        new AppDatabase(paths.PlainDatabaseFile).Migrate();
        File.SetLastWriteTimeUtc(paths.PlainDatabaseFile, DateTime.UtcNow.AddMinutes(1));

        Assert.Equal("kitty", AppStorage.ReadConfig(Open(paths), Defaults(dir)).TerminalApp);
        Assert.True(File.Exists(paths.PlainDatabaseFile));
    }

    [Fact]
    public void Several_first_starts_at_once_make_one_database()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var plain = new AppDatabase(paths.PlainDatabaseFile);
        plain.Migrate();
        Save(new UnitOfWorkFactory(plain), "kitty");

        var read = new string?[6];
        Parallel.For(0, read.Length, i => read[i] = AppStorage.ReadConfig(Open(paths), Defaults(dir)).TerminalApp);

        Assert.All(read, app => Assert.Equal("kitty", app));
    }

    [Fact]
    public void An_export_is_a_plain_copy()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        Save(Open(paths), "kitty");

        AppStorage.Export(paths, Key(paths), dir.Combine("copy.db"));

        using var copy = AppDatabase.Connect(dir.Combine("copy.db"), null);
        using var command = copy.CreateCommand();
        command.CommandText = "select terminal_app from general_settings";
        Assert.Equal("kitty", command.ExecuteScalar());
    }

    private static void Save(IUnitOfWorkFactory store, string terminal)
    {
        new DatabaseSettingsStore(store).Save(AppConfig.Defaults("/home/user") with { TerminalApp = terminal });
    }

    private static FileDatabaseKey Key(AppPaths paths)
    {
        return new FileDatabaseKey(paths.DatabaseKeyFile);
    }

    private static AppConfig Defaults(TempDir dir)
    {
        return AppConfig.Defaults(dir.Path);
    }

    private static IUnitOfWorkFactory Open(AppPaths paths)
    {
        return AppStorage.Open(paths, AppConfig.Defaults(paths.DataDir), Now, NullLogger.Instance, Key(paths));
    }
}
