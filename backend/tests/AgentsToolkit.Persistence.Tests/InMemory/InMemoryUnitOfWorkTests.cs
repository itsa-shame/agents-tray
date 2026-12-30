using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Tests.InMemory;

public class InMemoryUnitOfWorkTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_commit_is_seen_by_the_next_unit_of_work()
    {
        var factory = new InMemoryUnitOfWorkFactory();
        var config = AppConfig.Defaults("/home/user") with { LastFolder = null, PinnedFolder = "/home/user/site" };

        using (var work = factory.Begin())
        {
            AppConfigMapper.Write(work, config);
            work.Commit();
        }

        using var next = factory.Begin();
        Assert.Equal(config, AppConfigMapper.Read(next, AppConfig.Defaults("/home/user")));
    }

    [Fact]
    public void Writes_without_a_commit_are_dropped()
    {
        var factory = new InMemoryUnitOfWorkFactory();

        using (var work = factory.Begin())
        {
            AccountsMapper.Write(work, AccountsState.Initial(Now));
        }

        using var next = factory.Begin();
        Assert.Null(AccountsMapper.Read(next, Now));
    }

    [Fact]
    public void An_update_keeps_the_place_and_reorder_moves()
    {
        var factory = new InMemoryUnitOfWorkFactory();
        using var work = factory.Begin();
        var initial = AccountsState.Initial(Now).Accounts;
        foreach (var account in initial) work.Accounts.Create(account);

        work.Accounts.Update(initial[1] with { Name = "Renamed" });
        Assert.Equal("Renamed", work.Accounts.FindAll()[1].Name);

        work.Accounts.Reorder([initial[2].Id]);
        Assert.Equal([initial[2].Id, initial[0].Id, initial[1].Id], work.Accounts.FindAll().Select(a => a.Id));
    }
}
