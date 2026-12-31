using Traika.Backend.Rpc;
using Traika.Domain.Accounts;
using Traika.Domain.Agents;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.addWithFolder</c>: <see cref="ISubscriptionsApi" />'s AddWithFolderAsync.</summary>
internal sealed class SubscriptionsAddWithFolderEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsAddWithFolder;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.AddWithFolderAsync(MachineParameter.Of(parameters), parameters.Get<AgentKind>("agent"),
            parameters.Get<string>("name"), parameters.Get<List<SeedItem>>("items"),
            parameters.Optional<bool?>("sharedMemory") ?? true, parameters.Optional<bool?>("sharedToolkit") ?? true);
    }
}
