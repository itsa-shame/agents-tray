using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Domain.Tests.Launch;

public class AgentLaunchConfigsTests
{
    private static readonly LaunchConfig Plan =
        new("plan", "Plan", [new LaunchArgument("--permission-mode", "plan")], []);

    [Fact]
    public void Configurations_keep_their_machine_through_every_change()
    {
        var configs = AgentLaunchConfigs.None.Add(Plan) with { MachineId = "build-server" };

        Assert.Equal("build-server", configs.Remove("plan").MachineId);
        Assert.Equal("build-server", configs.WithSubscription("work", "plan").WithDefault("plan").MachineId);
        Assert.Equal("build-server", configs.Replace(Plan with { Name = "Planning" }).MachineId);
    }

    [Fact]
    public void Configurations_compare_by_their_machine_too()
    {
        var configs = AgentLaunchConfigs.None.Add(Plan) with { MachineId = "build-server" };

        Assert.Equal(configs, AgentLaunchConfigs.None.Add(Plan) with { MachineId = "build-server" });
        Assert.NotEqual(configs, configs with { MachineId = null });
    }
}
