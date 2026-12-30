using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Tests;

/// <summary>The app's state saved through the database: saved before it is published, kept when the save fails.</summary>
public class DatabaseSettingsStoreTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_change_is_in_the_database_once_the_state_publishes_it()
    {
        using var db = new TestDatabase();
        var defaults = AppConfig.Defaults(db.Dir.Path);
        var state = new AppState(new AppPaths(db.Dir.Path), defaults, AccountsState.Initial(Now),
            new DatabaseSettingsStore(db.Factory));
        var changes = 0;
        state.Changed += (_, _) =>
        {
            changes++;
            Assert.Equal(state.Config.Language, AppStorage.ReadConfig(db.Factory, defaults).Language);
        };

        state.UpdateConfig(state.Config with { Language = Language.Ru });
        state.UpdateAccounts(AccountsState.Initial(Now) with { DefaultAccountId = "main" });

        Assert.Equal(2, changes);
        Assert.Equal(Language.Ru, AppStorage.ReadConfig(db.Factory, defaults).Language);
        Assert.Equal(AccountsState.Initial(Now).Accounts, AppStorage.ReadAccounts(db.Factory, Now).Accounts);
    }

    [Fact]
    public void A_change_the_database_refuses_leaves_the_state_as_it_was()
    {
        using var db = new TestDatabase();
        var defaults = AppConfig.Defaults(db.Dir.Path);
        var state = new AppState(new AppPaths(db.Dir.Path), defaults, AccountsState.Initial(Now),
            new DatabaseSettingsStore(db.Factory));
        var changes = 0;
        state.Changed += (_, _) => changes++;
        SqliteProbe.Execute(db.File, "drop table general_settings");

        Assert.Throws<StorageException>(() => state.UpdateConfig(state.Config with { Language = Language.Ru }));

        Assert.Equal(Language.En, state.Config.Language);
        Assert.Equal(0, changes);
    }
}
