using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Persistence.Mapping;

namespace AgentsTray.Persistence.Tests.Mapping;

public class AccountsMapperTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Nothing_saved_reads_as_null()
    {
        using var db = new TestDatabase();

        Assert.Null(db.Read(work => AccountsMapper.Read(work, Now)));
    }

    [Fact]
    public void Subscriptions_and_defaults_read_back_as_saved()
    {
        using var db = new TestDatabase();
        var state = Sample();

        db.Commit(work => AccountsMapper.Write(work, state));
        var read = db.Read(work => AccountsMapper.Read(work, Now))!;

        Assert.Equal(state.Accounts, read.Accounts);
        Assert.Equal("work", read.DefaultAccountId);
        Assert.Equal("second", read.DefaultCodexAccountId);
        Assert.Equal(AccountsState.AntigravityMainId, read.DefaultAntigravityAccountId);
    }

    [Fact]
    public void Removing_the_default_subscription_makes_the_main_one_the_default()
    {
        using var db = new TestDatabase();
        var state = Sample();
        db.Commit(work => AccountsMapper.Write(work, state));

        db.Commit(work => AccountsMapper.Write(work, AccountOps.Remove(state, "work").Value!));
        var read = db.Read(work => AccountsMapper.Read(work, Now))!;

        Assert.Null(read.Find("work"));
        Assert.Equal(AccountsState.MainId, read.DefaultAccountId);
        Assert.Equal(["claude"], SqliteProbe.Strings(db.File,
            "select agent from default_accounts where account_id = 'main'"));
    }

    [Fact]
    public void Rows_that_break_the_rules_are_dropped_and_missing_main_ones_added()
    {
        using var db = new TestDatabase();
        SqliteProbe.Execute(db.File,
            "insert into accounts (account_id, position, agent, name, is_main, protected_token, created_at) values " +
            "('no-token', 0, 'claude', 'No token', 0, null, '2026-11-01 00:00:00+00:00'), " +
            "('main', 1, 'claude', 'Personal', 1, null, '2026-11-01 00:00:00+00:00'), " +
            "('codex', 2, 'claude', 'Reserved', 0, 'cipher', '2026-11-01 00:00:00+00:00'), " +
            "('ok', 3, 'claude', 'Ok', 0, 'cipher', '2026-11-01 00:00:00+00:00')");

        var read = db.Read(work => AccountsMapper.Read(work, Now))!;

        Assert.Equal(["main", "ok", "codex", "antigravity"], read.Accounts.Select(account => account.Id));
        Assert.Equal("Personal", read.Find("main")!.Name);
        Assert.Equal(AgentKind.Codex, read.Find("codex")!.Agent);
    }

    /// <summary>The main ones, a Claude token subscription (default) and a second Codex folder (default).</summary>
    [Fact]
    public void Codex_subscriptions_and_their_default_read_back_as_saved()
    {
        var state = AccountOps.AddCodex(AccountsState.Initial(Now), "Work", Now).Value!;
        state = AccountOps.SetDefault(state, "work").Value!;
        state = AccountOps.Rename(state, "codex", "Personal").Value!;

        var loaded = StoredSettings.RoundTrip(state, Now);

        Assert.Equal(["main", "codex", "antigravity", "work"], loaded.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Codex, loaded.Find("work")!.Agent);
        Assert.Equal("Personal", loaded.MainOf(AgentKind.Codex).Name);
        Assert.Equal("work", loaded.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal("main", loaded.Default.Id);
    }

    [Fact]
    public void Antigravity_subscriptions_and_their_default_read_back_as_saved()
    {
        var state = AccountOps.AddAntigravity(AccountsState.Initial(Now), "Second", Now).Value!;
        state = AccountOps.SetDefault(state, "second").Value!;

        var loaded = StoredSettings.RoundTrip(state, Now);

        Assert.Equal(["main", "codex", "antigravity", "second"], loaded.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Antigravity, loaded.Find("second")!.Agent);
        Assert.Equal("second", loaded.DefaultFor(AgentKind.Antigravity).Id);
    }

    private static AccountsState Sample()
    {
        var initial = AccountsState.Initial(Now);
        var state = AccountOps.AddWithFolder(initial, AgentKind.Codex, "Second", Now).Value!;
        state = state with
        {
            Accounts = [.. state.Accounts, new Account("work", "Work", false, "cipher", Now)]
        };
        return AccountOps.SetDefault(AccountOps.SetDefault(state, "work").Value!, "second").Value!;
    }
}
