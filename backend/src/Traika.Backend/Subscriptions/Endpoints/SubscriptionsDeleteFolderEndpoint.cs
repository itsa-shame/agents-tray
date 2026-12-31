using Traika.Backend.Rpc;
using Traika.Domain.Agents;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.deleteFolder</c>: <see cref="ISubscriptionsApi" />'s DeleteFolderAsync.</summary>
internal sealed class SubscriptionsDeleteFolderEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint
{
    public override string Method => BackendProtocol.SubscriptionsDeleteFolder;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.DeleteFolderAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<string>("id"));
    }
}
