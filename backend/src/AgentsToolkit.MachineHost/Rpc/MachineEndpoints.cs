using AgentsToolkit.MachineHost.Hosting;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.DependencyInjection;

namespace AgentsToolkit.MachineHost.Rpc;

/// <summary>
///     The machine protocol's methods over one machine (<see cref="MachineProtocol" />;
///     <see cref="Remote.RemoteMachineHost" /> is the other end): the endpoint classes of <c>Rpc/Endpoints</c>, one a
///     method, each made with the part of the machine it calls.
/// </summary>
public static class MachineEndpoints
{
    /// <summary>The table of every machine method, answering from <paramref name="machine" />.</summary>
    public static RpcEndpoints Of(IMachineHost machine)
    {
        var services = new ServiceCollection()
            .AddSingleton(machine.Scans)
            .AddSingleton(machine.Sessions)
            .AddSingleton(machine.Subscriptions)
            .AddSingleton(machine.Installations)
            .AddSingleton(machine.Settings)
            .AddSingleton(machine.Commands)
            .AddSingleton(machine.Copies)
            .AddSingleton(machine.Memory)
            .AddSingleton(machine.Toolkit)
            .AddSingleton(machine.Launches)
            .AddRpcEndpoints(typeof(MachineEndpoints).Assembly);
        // The parts are the caller's own objects: the provider that made the endpoints owns nothing to keep.
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<RpcEndpoints>();
    }
}
