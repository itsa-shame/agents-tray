using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Tests.Mapping;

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

        db.Commit(work => AccountsMapper.Write(work, state.Remove("work").Value!));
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
            "insert into accounts (account_id, position, agent, name, is_main, created_at, is_master) values " +
            "('bad id', 0, 'claude', 'Bad id', 0, '2026-11-01 00:00:00+00:00', 0), " +
            "('main', 1, 'claude', 'Personal', 1, '2026-11-01 00:00:00+00:00', 0), " +
            "('codex', 2, 'claude', 'Reserved', 0, '2026-11-01 00:00:00+00:00', 0), " +
            "('ok', 3, 'claude', 'Ok', 0, '2026-11-01 00:00:00+00:00', 0)");

        var read = db.Read(work => AccountsMapper.Read(work, Now))!;

        Assert.Equal(["main", "ok", "codex", "antigravity"], read.Accounts.Select(account => account.Id));
        Assert.Equal("Personal", read.Find("main")!.Name);
        Assert.Equal(AgentKind.Codex, read.Find("codex")!.Agent);
    }

    /// <summary>Schema 8: every Claude subscription besides the main one is a folder of its own.</summary>
    [Fact]
    public void A_claude_subscription_reads_back_as_a_folder()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Work", Now).Value!;

        var loaded = StoredSettings.RoundTrip(state, Now);

        Assert.True(loaded.Find("work")!.HasFolder);
        Assert.Equal(AgentKind.Claude, loaded.Find("work")!.Agent);
    }

    /// <summary>A store before schema 8 marks no master: each agent's main one is.</summary>
    [Fact]
    public void Each_agent_has_one_master_its_main_one_unless_another_is_marked()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        state = state.AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        state = state.SetMaster("work").Value!;

        var loaded = StoredSettings.RoundTrip(state, Now);

        Assert.Equal("work", loaded.MasterOf(AgentKind.Codex).Id);
        Assert.Equal("main", loaded.MasterOf(AgentKind.Claude).Id);
        Assert.Equal("antigravity", loaded.MasterOf(AgentKind.Antigravity).Id);
        Assert.Single(loaded.Accounts, account => account is { IsMaster: true, Agent: AgentKind.Codex });

        using var db = new TestDatabase();
        db.Commit(work => AccountsMapper.Write(work, state));
        SqliteProbe.Execute(db.File, "update accounts set is_master = 0");
        var unmarked = db.Read(work => AccountsMapper.Read(work, Now))!;
        Assert.Equal(["main", "codex", "antigravity"],
            unmarked.Accounts.Where(account => account.IsMaster).Select(account => account.Id));
    }

    [Fact]
    public void The_shared_memory_switch_reads_back_as_saved_for_main_and_folder_subscriptions()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        state = state.SetSharedMemory("work", false).Value!.SetSharedMemory("main", false).Value!;
        using var db = new TestDatabase();

        db.Commit(work => AccountsMapper.Write(work, state));
        var loaded = db.Read(work => AccountsMapper.Read(work, Now))!;

        Assert.False(loaded.Find("work")!.SharedMemory);
        Assert.False(loaded.Find("main")!.SharedMemory);
        Assert.True(loaded.Find("codex")!.SharedMemory);
        Assert.True(loaded.Find("antigravity")!.SharedMemory);
    }

    [Fact]
    public void The_shared_toolkit_switch_reads_back_as_saved_for_main_and_folder_subscriptions()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        state = state.SetSharedToolkit("work", false).Value!.SetSharedToolkit("main", false).Value!;
        using var db = new TestDatabase();

        db.Commit(work => AccountsMapper.Write(work, state));
        var loaded = db.Read(work => AccountsMapper.Read(work, Now))!;

        Assert.False(loaded.Find("work")!.SharedToolkit);
        Assert.False(loaded.Find("main")!.SharedToolkit);
        Assert.True(loaded.Find("codex")!.SharedToolkit);
        Assert.True(loaded.Find("work")!.SharedMemory);
    }

    /// <summary>The main ones and a second Codex folder (default).</summary>
    [Fact]
    public void Codex_subscriptions_and_their_default_read_back_as_saved()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        state = state.SetDefault("work").Value!;
        state = state.Rename("codex", "Personal").Value!;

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
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Antigravity, "Second", Now).Value!;
        state = state.SetDefault("second").Value!;

        var loaded = StoredSettings.RoundTrip(state, Now);

        Assert.Equal(["main", "codex", "antigravity", "second"], loaded.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Antigravity, loaded.Find("second")!.Agent);
        Assert.Equal("second", loaded.DefaultFor(AgentKind.Antigravity).Id);
    }

    private static AccountsState Sample()
    {
        var initial = AccountsState.Initial(Now);
        var state = initial.AddWithFolder(AgentKind.Codex, "Second", Now).Value!;
        state = state with
        {
            Accounts = [.. state.Accounts, new Account("work", "Work", false, Now)]
        };
        return state.SetDefault("work").Value!.SetDefault("second").Value!;
    }
}
