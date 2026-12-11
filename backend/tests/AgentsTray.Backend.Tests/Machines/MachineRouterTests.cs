using AgentsTray.Backend.Api;
using AgentsTray.Backend.Machines;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Tests.Machines;

public class MachineRouterTests
{
    private static readonly Machine Build = Machine.Server("build-server", "Build server",
        new SshEndpoint("203.0.113.10", 22, "agents-tray", null));

    private static readonly StoredMachines Stored = StoredMachines.None.With(Build);

    [Theory]
    [InlineData(null)]
    [InlineData(MachineIds.Local)]
    public async Task This_computer_s_calls_run_here(string? machineId)
    {
        var router = new MachineRouter(() => Stored, null);
        var called = false;

        Assert.Null(router.Unknown(machineId));
        Assert.Equal(7, await router.Route(machineId, () =>
        {
            called = true;
            return Task.FromResult(7);
        }, (_, _) => Task.FromResult(0)));
        Assert.True(called);
    }

    [Fact]
    public async Task A_stored_server_without_a_link_is_refused_as_not_connected_and_nothing_is_called()
    {
        var router = new MachineRouter(() => Stored, null);
        var called = false;

        var refused = await Assert.ThrowsAsync<BackendException>(() => router.Route("build-server", () =>
        {
            called = true;
            return Task.CompletedTask;
        }, (_, _) =>
        {
            called = true;
            return Task.CompletedTask;
        }));

        Assert.False(called);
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
