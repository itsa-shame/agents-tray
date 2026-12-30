using AgentsToolkit.Cli.Mcp;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Cli.Tests.Mcp;

/// <summary>What an agent may name while the tray is linked with servers.</summary>
public sealed class TargetsTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void A_name_means_this_computer_s_subscription_before_a_server_s()
    {
        var targets = Of(On("build", "main", "Main"));

        Assert.Null(targets.Subscription(AgentKind.Claude, "main").MachineId);
        Assert.Null(targets.Subscription(AgentKind.Claude, "MAIN").MachineId);
        Assert.Equal("build", targets.Subscription(AgentKind.Claude, "build/main").MachineId);
    }

    [Fact]
    public void A_server_s_subscription_goes_by_its_name_when_only_one_has_it()
    {
        Assert.Equal("build", Of(On("build", "work", "Work")).Subscription(AgentKind.Claude, "work").MachineId);

        var several = Of(On("build", "work", "Work"), On("lab", "work", "Work"));
        var error = Assert.Throws<McpToolException>(() => several.Subscription(AgentKind.Claude, "work"));

        Assert.Contains("build/work, lab/work", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_default_is_never_a_server_s()
    {
        var accounts = AccountsState.Initial(Now);
        var targets = new Targets(
            new AccountsState([.. accounts.Accounts, On("build", "main", "Main")], "build/main"), _ => LaunchConfigs.None,
            machine => machine);

        Assert.Null(targets.DefaultOf(AgentKind.Claude).MachineId);
    }

    private static Account On(string machine, string id, string name)
    {
        return new Account(id, name, false, Now) { MachineId = machine };
    }

    private static Targets Of(params Account[] servers)
    {
        return new Targets(new AccountsState([.. AccountsState.Initial(Now).Accounts, .. servers], AccountsState.MainId),
            _ => LaunchConfigs.None, machine => machine);
    }
}
