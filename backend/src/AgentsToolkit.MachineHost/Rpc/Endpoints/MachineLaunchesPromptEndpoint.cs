using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.prompt</c>: <see cref="IMachineLaunches" />'s PromptAsync.</summary>
internal sealed class MachineLaunchesPromptEndpoint(IMachineLaunches launches) : RpcEndpoint<PromptOutcome>
{
    public override string Method => MachineProtocol.LaunchesPrompt;

    protected override Task<PromptOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.PromptAsync(parameters.Get<string>("ticket"));
    }
}
