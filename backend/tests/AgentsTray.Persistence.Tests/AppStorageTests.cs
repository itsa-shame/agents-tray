using AgentsTray.Core.Paths;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Persistence.Tests;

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

        var store = AppStorage.Open(paths, Defaults(dir), Now, logger);

        Assert.Equal(AccountsState.Initial(Now).Accounts, AppStorage.ReadAccounts(store, Now).Accounts);
        Assert.Single(Directory.GetFiles(dir.Path, "accounts.json.corrupt-*"));
        Assert.False(File.Exists(paths.AccountsFile + ".imported"));
        Assert.DoesNotContain(logger.Lines, line => line.Level >= Microsoft.Extensions.Logging.LogLevel.Warning);
    }

    [Fact]
    public void A_damaged_database_is_moved_aside_and_the_settings_start_over()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        File.WriteAllText(paths.DatabaseFile, "this is not a database, only some text long enough for a header");

        var store = Open(paths);

        Assert.Equal(Defaults(dir), AppStorage.ReadConfig(store, Defaults(dir)));
        Assert.Single(Directory.GetFiles(dir.Path, "agents-tray.db.corrupt-*"));
    }

    private static AppConfig Defaults(TempDir dir)
    {
        return AppConfig.Defaults(dir.Path);
    }

    private static IUnitOfWorkFactory Open(AppPaths paths)
    {
        return AppStorage.Open(paths, AppConfig.Defaults(paths.DataDir), Now, NullLogger.Instance);
    }
}
