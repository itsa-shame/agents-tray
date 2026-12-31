using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.launches.prompt</c>: <see cref="IMachineLaunches" />'s PromptAsync.</summary>
internal sealed class MachineLaunchesPromptEndpoint(IMachineLaunches launches) : RpcEndpoint<PromptOutcome>
{
    public override string Method => MachineProtocol.LaunchesPrompt;

    protected override Task<PromptOutcome> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launches.PromptAsync(parameters.Get<string>("ticket"));
    }
}
