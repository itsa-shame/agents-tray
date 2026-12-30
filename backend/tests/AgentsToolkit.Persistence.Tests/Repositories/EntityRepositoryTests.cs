using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Tests.Repositories;

public class EntityRepositoryTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void New_rows_go_last_and_an_update_keeps_the_place()
    {
        using var db = new TestDatabase();
        db.Commit(work =>
        {
            work.Accounts.Create(Claude("a"));
            work.Accounts.Create(Claude("b"));
        });

        db.Commit(work =>
        {
            work.Accounts.Update(Claude("a") with { Name = "Renamed" });
            work.Accounts.Create(Claude("c"));
        });

        Assert.Equal(["a", "b", "c"], db.Read(work => work.Accounts.FindAll().Select(account => account.Id).ToList()));
        Assert.Equal("Renamed", db.Read(work => work.Accounts.FindById("a"))!.Name);
    }

    [Fact]
    public void Create_over_a_stored_key_overwrites_and_update_of_a_missing_one_adds()
    {
        using var db = new TestDatabase();
        db.Commit(work => work.Accounts.Create(Claude("a")));

        db.Commit(work =>
        {
            work.Accounts.Create(Claude("a") with { Name = "Again" });
            work.Accounts.Update(Claude("b"));
        });

        Assert.Equal(["Again", "B"], db.Read(work => work.Accounts.FindAll().Select(account => account.Name).ToList()));
    }

    [Fact]
    public void Deleting_a_missing_item_does_nothing()
    {
        using var db = new TestDatabase();

        db.Commit(work => work.Accounts.Delete("nobody"));

        Assert.Empty(db.Read(work => work.Accounts.FindAll()));
    }

    [Fact]
    public void Reorder_renumbers_the_rows()
    {
        using var db = new TestDatabase();
        db.Commit(work =>
        {
            foreach (var id in new[] { "a", "b", "c" }) work.Accounts.Create(Claude(id));
        });

        db.Commit(work => work.Accounts.Reorder(["c", "a", "b"]));

        Assert.Equal(["c", "a", "b"], SqliteProbe.Strings(db.File, "select account_id from accounts order by position"));
        Assert.Equal(["0", "1", "2"],
            SqliteProbe.Strings(db.File, "select cast(position as text) from accounts order by position"));
    }

    [Fact]
    public void Updating_a_configuration_replaces_its_flags_and_variables()
    {
        using var db = new TestDatabase();
        var config = new LaunchConfig("plan", "Plan", [new LaunchArgument("--a", null), new LaunchArgument("--b", "1")],
            [new EnvVariable("X", "1")]);
        db.Commit(work =>
        {
            work.LaunchAgents.Create(new AgentLaunchDefault(AgentKind.Claude, null));
            work.LaunchConfigs.Create(new AgentLaunchConfig(AgentKind.Claude, config));
        });

        var changed = config with { Arguments = [new LaunchArgument("--c", "2")], Environment = [] };
        db.Commit(work => work.LaunchConfigs.Update(new AgentLaunchConfig(AgentKind.Claude, changed)));

        Assert.Equal(changed,
            db.Read(work => work.LaunchConfigs.FindById(new LaunchConfigKey(AgentKind.Claude, "plan")))!.Config);
        Assert.Equal(1, SqliteProbe.Count(db.File, "launch_arguments"));
        Assert.Equal(0, SqliteProbe.Count(db.File, "launch_variables"));
    }

    [Fact]
    public void A_file_that_is_not_a_database_fails_as_a_storage_error()
    {
        using var dir = new TempDir();
        var file = dir.Write("agents-tray.db", "not a database, just text that is long enough to be a header");
        using var work = new UnitOfWorkFactory(new AppDatabase(file)).Begin();

        var error = Assert.Throws<StorageException>(() => work.Accounts.FindAll());

        Assert.IsAssignableFrom<IOException>(error);
    }

    private static Account Claude(string id)
    {
        return new Account(id, id.ToUpperInvariant(), false, Now);
    }
}
