using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Launch.Endpoints;

/// <summary>The endpoint of <see cref="BackendProtocol.LaunchRunHeadless" />: <see cref="ILaunchApi" />'s RunHeadlessAsync.</summary>
internal sealed class LaunchRunHeadlessEndpoint(ILaunchApi launch) : RpcEndpoint<HeadlessRun>
{
    public override string Method => BackendProtocol.LaunchRunHeadless;

    protected override Task<HeadlessRun> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.RunHeadlessAsync(parameters.Get<LaunchRequest>("request"), parameters.Get<string>("prompt"),
            parameters.Optional<string>("token") ?? "", parameters.Optional<int>("caller"));
    }
}
