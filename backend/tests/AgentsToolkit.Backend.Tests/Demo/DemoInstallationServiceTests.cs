using AgentsToolkit.Backend.Demo;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Backend.Tests.Demo;

public class DemoInstallationServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Theory]
    [InlineData(HostOs.Windows, @"C:\Users\user")]
    [InlineData(HostOs.MacOS, "/Users/user")]
    [InlineData(HostOs.Linux, "/home/user")]
    public void Every_plan_names_the_made_up_user_s_folders_only(HostOs os, string home)
    {
        var demo = new DemoInstallationService(AgentsService.Default(), os, DemoVersions.Snapshot(os, home),
            agent => DemoVersions.Feed(agent, Now), DemoVersions.Environment(os, home));

        foreach (var install in demo.Snapshot().Installs.SelectMany(installs => installs.Installs))
        {
            var removes = demo.PlanUninstall(install) is SwitchPlan.RemoveFiles files ? files.Paths : [];
            Assert.All(removes, path => Assert.StartsWith(home, path, StringComparison.Ordinal));
        }

        Assert.Equal(home, DemoVersions.Environment(os, home).Home);
        Assert.Empty(DemoVersions.Environment(os, home).PathEntries);
    }

    [Fact]
    public void The_demo_plans_a_switch_without_looking_for_tools()
    {
        var demo = new DemoInstallationService(AgentsService.Default(), HostOs.Windows,
            DemoVersions.Snapshot(HostOs.Windows, @"C:\Users\user"), agent => DemoVersions.Feed(agent, Now),
            DemoVersions.Environment(HostOs.Windows, @"C:\Users\user"));
        var native = demo.Scan(AgentKind.Claude).Default!;

        var plan = Assert.IsType<SwitchPlan.Run>(demo.PlanSwitch(native, "2.1.330"));

        Assert.Equal(native.Executable, plan.Spec.FileName);
    }
}
