using AgentsToolkit.Backend.Machines;
using AgentsToolkit.MachineHost.Local;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Tests.Machines;

public class MachineRouterTests
{
    private static readonly Machine Build = Machine.Server("build-server", "Build server",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null));

    private static readonly StoredMachines Stored = StoredMachines.None.With(Build);

    /// <summary>This computer: its subscriptions part is handed out, never asked.</summary>
    private static readonly LocalMachineHost Local =
        TestMachines.Local(subscriptions: new LocalMachineSubscriptions(null!));

    [Theory]
    [InlineData(null)]
    [InlineData(MachineIds.Local)]
    public void This_computer_s_calls_go_to_its_own_parts(string? machineId)
    {
        var router = new MachineRouter(() => Stored, null);

        Assert.Null(router.Unknown(machineId));
        Assert.Same(Local.Subscriptions, new MachineHosts(Local, router).Subscriptions(machineId));
    }

    [Fact]
    public void A_stored_server_without_a_link_is_refused_as_not_connected_before_anything_is_asked()
    {
        var router = new MachineRouter(() => Stored, null);

        var refused = Assert.Throws<BackendException>(() => new MachineHosts(Local, router).Subscriptions("build-server"));

        Assert.Equal(BackendErrorCode.MachineUnavailable, refused.Code);
        Assert.Contains("Build server", refused.Message, StringComparison.Ordinal);
        Assert.Null(router.Unknown("build-server"));
    }

    [Fact]
    public void An_unknown_machine_is_refused_by_its_id()
    {
        var refused = new MachineRouter(() => StoredMachines.None, null).Unknown("lab");

        Assert.NotNull(refused);
        Assert.Equal(BackendErrorCode.MachineUnavailable, refused.Code);
        Assert.Contains("\"lab\"", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_machines_are_this_computer_first_then_the_stored_servers()
    {
        var machines = await new MachinesApi("workstation", () => Stored, null, null).ListAsync();

        Assert.Equal([Machine.Local("workstation"), Build], machines);
    }
}
