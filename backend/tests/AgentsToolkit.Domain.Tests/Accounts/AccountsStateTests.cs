using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Tests.Accounts;

public class AccountsStateTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Starts_with_the_main_account_as_default()
    {
        var state = AccountsState.Initial(Now);

        var main = Assert.Single(state.Of(AgentKind.Claude));
        Assert.True(main.IsMain);
        Assert.Equal(AccountsState.MainId, main.Id);
        Assert.Equal(main, state.Default);
    }

    [Fact]
    public void Adds_a_claude_subscription_with_a_folder_of_its_own_without_touching_the_old_state()
    {
        var initial = AccountsState.Initial(Now);

        var result = initial.AddWithFolder(AgentKind.Claude, "  Work  ", Now);

        Assert.True(result.IsOk);
        var added = result.Value!.Accounts[^1];
        Assert.Equal("work", added.Id);
        Assert.Equal("Work", added.Name);
        Assert.False(added.IsMain);
        Assert.True(added.HasFolder);
        Assert.False(added.IsMaster);
        Assert.Single(initial.Of(AgentKind.Claude));
    }

    [Fact]
    public void Ids_stay_unique_and_safe()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Work", Now).Value!;
        state = state.AddWithFolder(AgentKind.Claude, "work!", Now).Value!;
        state = state.AddWithFolder(AgentKind.Claude, "Личный", Now).Value!;

        Assert.Equal(["main", "work", "work-2", "account"], state.Of(AgentKind.Claude).Select(a => a.Id));
    }

    [Theory]
    [InlineData("", AccountError.NameRequired)]
    [InlineData("   ", AccountError.NameRequired)]
    [InlineData("Main", AccountError.NameTaken)]
    [InlineData("A name that is far too long for a row in the card", AccountError.NameTooLong)]
    public void Validates_names(string name, AccountError expected)
    {
        var result = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, name, Now);

        Assert.False(result.IsOk);
        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public void Sets_and_resets_the_default()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Work", Now).Value!;

        var withDefault = state.SetDefault("work").Value!;
        Assert.Equal("work", withDefault.Default.Id);

        var removed = withDefault.Remove("work").Value!;
        Assert.Equal(AccountsState.MainId, removed.Default.Id);
        Assert.Single(removed.Of(AgentKind.Claude));
    }

    [Fact]
    public void The_main_account_cannot_be_removed_and_unknown_ids_fail()
    {
        var state = AccountsState.Initial(Now);

        Assert.Equal(AccountError.MainImmutable, state.Remove("main").Error);
        Assert.Equal(AccountError.NotFound, state.Remove("nope").Error);
        Assert.Equal(AccountError.NotFound, state.SetDefault("nope").Error);
    }

    [Fact]
    public void Renames_keep_the_id()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Work", Now).Value!;

        var renamed = state.Rename("work", "Office").Value!;

        Assert.Equal("Office", renamed.Find("work")!.Name);
        Assert.Equal(AccountError.NameTaken, renamed.Rename("work", "main").Error);
    }

    [Fact]
    public void Every_subscription_but_the_main_one_has_a_folder_of_its_own()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        state = state.AddWithFolder(AgentKind.Codex, "Team", Now).Value!;

        Assert.True(state.Find("team")!.HasFolder);
        Assert.All(state.Accounts.Where(account => account.IsMain), account => Assert.False(account.HasFolder));
        Assert.Equal(AccountError.NameTaken, state.AddWithFolder(AgentKind.Claude, "team", Now).Error);
    }

    [Fact]
    public void Each_agent_starts_with_its_main_one_as_master()
    {
        var state = AccountsState.Initial(Now);

        Assert.All(AgentKinds.All, agent => Assert.True(state.MasterOf(agent).IsMain));
        Assert.Equal(3, state.Accounts.Count(account => account.IsMaster));
    }

    [Fact]
    public void A_master_is_one_per_agent()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        state = state.AddWithFolder(AgentKind.Claude, "Work", Now).Value!;
        state = state.AddWithFolder(AgentKind.Codex, "Office", Now).Value!;

        var claude = state.SetMaster("team").Value!;

        Assert.Equal("team", claude.MasterOf(AgentKind.Claude).Id);
        Assert.False(claude.Find("main")!.IsMaster);
        Assert.Equal("codex", claude.MasterOf(AgentKind.Codex).Id);
        var work = claude.SetMaster("work").Value!;
        Assert.Equal("work", work.MasterOf(AgentKind.Claude).Id);
        Assert.False(work.Find("team")!.IsMaster);
        Assert.Equal(AccountError.NotFound, claude.SetMaster("nobody").Error);
        Assert.True(state.Find("main")!.IsMaster);
    }

    [Fact]
    public void A_removed_master_gives_way_to_the_main_one_and_a_rename_keeps_it()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        state = state.SetMaster("team").Value!.Rename("team", "Office").Value!;

        Assert.Equal("team", state.MasterOf(AgentKind.Claude).Id);

        var removed = state.Remove("team").Value!;

        Assert.Equal("main", removed.MasterOf(AgentKind.Claude).Id);
        Assert.True(removed.Find("main")!.IsMaster);
    }

    [Fact]
    public void Every_subscription_is_connected_to_the_shared_memory_until_it_is_switched_off()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;

        Assert.All(state.Accounts, account => Assert.True(account.SharedMemory));

        var off = state.SetSharedMemory("work", false).Value!;

        Assert.False(off.Find("work")!.SharedMemory);
        Assert.True(off.Find("codex")!.SharedMemory);
        Assert.True(off.Rename("work", "Office").Value!.SetSharedMemory("work", true).Value!.Find("work")!.SharedMemory);
        Assert.True(off.Find("main")!.SharedMemory);
        Assert.Equal(AccountError.NotFound, state.SetSharedMemory("nobody", false).Error);
    }

    [Fact]
    public void A_server_s_subscription_is_not_switched_from_this_computers_state()
    {
        var server = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        var merged = AccountsState.Initial(Now).WithServer("box", server.Accounts);

        Assert.Equal(AccountError.NotFound, merged.SetSharedMemory("team", false).Error);
        Assert.True(merged.Find("box", "team")!.SharedMemory);
    }

    [Fact]
    public void A_server_s_masters_stay_its_own()
    {
        var server = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!
            .SetMaster("team").Value!;

        var merged = AccountsState.Initial(Now).WithServer("box", server.Accounts);

        Assert.Equal("main", merged.MasterOf(AgentKind.Claude).Id);
        Assert.True(merged.Find("box", "team")!.IsMaster);
    }
}