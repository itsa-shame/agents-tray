using AgentsTray.Core.Accounts;

namespace AgentsTray.Core.Tests.Accounts;

public class AccountStoreTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_missing_file_gives_the_initial_state()
    {
        using var dir = new TempDir();
        var store = new AccountStore(dir.Combine("accounts.json"));

        var state = store.Load(Now);

        Assert.Equal(AccountsState.Initial(Now).Accounts.Select(a => a.Id), state.Accounts.Select(a => a.Id));
    }

    [Fact]
    public void Saves_and_loads_accounts()
    {
        using var dir = new TempDir();
        var store = new AccountStore(dir.Combine("accounts.json"));
        var state = AccountsState.Initial(Now) with
        {
            Accounts = [Account.Main(Now), new Account("work", "Work", false, "cipher", Now)],
            DefaultAccountId = "work"
        };

        store.Save(state);
        var loaded = store.Load(Now);

        Assert.Equal(["main", "work", "codex", "antigravity"], loaded.Accounts.Select(a => a.Id));
        Assert.Equal("cipher", loaded.Find("work")!.ProtectedToken);
        Assert.Equal("work", loaded.Default.Id);
    }

    [Fact]
    public void A_corrupt_file_is_kept_aside_and_the_initial_state_is_used()
    {
        using var dir = new TempDir();
        var path = dir.Write("accounts.json", "{ broken");
        var store = new AccountStore(path);

        var state = store.Load(Now);

        Assert.Equal(AccountsState.Initial(Now).Accounts.Select(a => a.Id), state.Accounts.Select(a => a.Id));
        Assert.Single(Directory.GetFiles(dir.Path, "accounts.json.corrupt-*"));
    }

    [Fact]
    public void The_main_account_is_restored_and_bad_entries_are_dropped()
    {
        using var dir = new TempDir();
        var path = dir.Write("accounts.json", """
                                              {"defaultAccountId":"ghost","accounts":[
                                                {"id":"work","name":"Work","isMain":false,"protectedToken":"c","createdAt":"2026-11-17T10:00:00+00:00"},
                                                {"id":"BAD ID","name":"x","isMain":false,"protectedToken":"c"},
                                                {"id":"notoken","name":"No token","isMain":false}
                                              ]}
                                              """);

        var state = new AccountStore(path).Load(Now);

        Assert.Equal(["main", "work", "codex", "antigravity"], state.Accounts.Select(a => a.Id));
        Assert.Equal("main", state.Default.Id);
    }
}