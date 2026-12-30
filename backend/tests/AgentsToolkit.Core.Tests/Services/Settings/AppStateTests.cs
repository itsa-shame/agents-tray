using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Core.Tests.Services.Settings;

/// <summary>The state in use: saved first, published after; a change the store refuses changes nothing.</summary>
public class AppStateTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_change_is_saved_before_it_is_published()
    {
        var store = new RecordingStore();
        var state = NewState(store);
        var seen = new List<string>();
        state.Changed += (_, _) => seen.Add($"published after {store.Saved.Count} saves");

        state.UpdateConfig(state.Config with { Language = Language.Ru });
        state.UpdateAccounts(AccountsState.Initial(Now) with { DefaultAccountId = "main" });

        Assert.Equal(["published after 1 saves", "published after 2 saves"], seen);
        Assert.Equal(Language.Ru, Assert.IsType<AppConfig>(store.Saved[0]).Language);
        Assert.IsType<AccountsState>(store.Saved[1]);
        Assert.Equal(Language.Ru, state.Config.Language);
    }

    [Fact]
    public void A_change_the_store_refuses_changes_nothing()
    {
        var state = NewState(new RefusingStore());
        var accounts = state.Accounts;
        var changes = 0;
        state.Changed += (_, _) => changes++;

        Assert.Throws<IOException>(() => state.UpdateConfig(state.Config with { Language = Language.Ru }));
        Assert.Throws<IOException>(() => state.UpdateAccounts(AccountsState.Initial(Now) with { Accounts = [] }));

        Assert.Equal(Language.En, state.Config.Language);
        Assert.Same(accounts, state.Accounts);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void A_state_that_is_never_saved_still_changes()
    {
        var state = NewState(new UnsavedSettingsStore());

        state.UpdateConfig(state.Config with { Language = Language.Ru });

        Assert.Equal(Language.Ru, state.Config.Language);
    }

    private static AppState NewState(ISettingsStore store)
    {
        var home = Path.GetTempPath();
        return new AppState(new AppPaths(home), AppConfig.Defaults(home), AccountsState.Initial(Now), store);
    }

    private sealed class RecordingStore : ISettingsStore
    {
        public List<object> Saved { get; } = [];

        public void Save(AppConfig config)
        {
            Saved.Add(config);
        }

        public void Save(AccountsState accounts)
        {
            Saved.Add(accounts);
        }
    }

    private sealed class RefusingStore : ISettingsStore
    {
        public void Save(AppConfig config)
        {
            throw new IOException("refused");
        }

        public void Save(AccountsState accounts)
        {
            throw new IOException("refused");
        }
    }
}
