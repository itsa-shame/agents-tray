using AgentsTray.Backend.Api;
using AgentsTray.Backend.Machines;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Tests.Machines;

public class MachineGuardTests
{
    private static readonly Machine Build = Machine.Server("build-server", "Build server",
        new SshEndpoint("203.0.113.10", 22, "agents-tray", null));

    private static readonly StoredMachines Stored = StoredMachines.None.With(Build);

    [Theory]
    [InlineData(null)]
    [InlineData(MachineIds.Local)]
    public async Task This_computer_s_calls_go_on(string? machineId)
    {
        var guard = new MachineGuard(() => Stored);
        var called = false;

        Assert.Null(guard.Refusal(machineId));
        Assert.Equal(7, await guard.OnLocal(machineId, () =>
        {
            called = true;
            return Task.FromResult(7);
        }));
        Assert.True(called);
    }

    [Fact]
    public async Task A_stored_server_is_refused_as_not_connected_and_the_call_is_not_made()
    {
        var guard = new MachineGuard(() => Stored);
        var called = false;

        var refused = await Assert.ThrowsAsync<BackendException>(() => guard.OnLocal("build-server", () =>
        {
            called = true;
            return Task.CompletedTask;
        }));

        Assert.False(called);
        Assert.Equal(BackendErrorCode.MachineUnavailable, refused.Code);
        Assert.Contains("Build server", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_unknown_machine_is_refused_by_its_id()
    {
        var refused = new MachineGuard(() => StoredMachines.None).Refusal("lab");

        Assert.NotNull(refused);
        Assert.Equal(BackendErrorCode.MachineUnavailable, refused.Code);
        Assert.Contains("\"lab\"", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_list_of_ids_is_refused_by_its_first_other_machine()
    {
        var guard = new MachineGuard(() => Stored);

        Assert.Null(guard.Refusal([null, MachineIds.Local]));
        Assert.Contains("\"lab\"", guard.Refusal([null, "lab", "build-server"])!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_machines_are_this_computer_first_then_the_stored_servers()
    {
        var machines = await new MachinesApi("workstation", () => Stored, null, null).ListAsync();

        Assert.Equal([Machine.Local("workstation"), Build], machines);
    }
}
