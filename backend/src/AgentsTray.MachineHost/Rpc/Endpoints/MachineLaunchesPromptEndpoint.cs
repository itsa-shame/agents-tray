using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.prompt</c>: <see cref="IMachineLaunches" />'s PromptAsync.</summary>
internal sealed class MachineLaunchesPromptEndpoint(IMachineLaunches launches) : RpcEndpoint<PromptOutcome>
{
    public override string Method => MachineProtocol.LaunchesPrompt;

    protected override Task<PromptOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.PromptAsync(parameters.Get<string>("ticket"));
    }
}
