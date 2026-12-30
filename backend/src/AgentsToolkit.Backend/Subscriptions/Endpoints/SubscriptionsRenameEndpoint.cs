using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Subscriptions.Endpoints;

/// <summary><c>subscriptions.rename</c>: <see cref="ISubscriptionsApi" />'s RenameAsync.</summary>
internal sealed class SubscriptionsRenameEndpoint(ISubscriptionsApi subscriptions) : RpcEndpoint<AccountsChange>
{
    public override string Method => BackendProtocol.SubscriptionsRename;

    protected override Task<AccountsChange> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return subscriptions.RenameAsync(MachineParameter.Of(parameters), parameters.Get<string>("id"),
            parameters.Get<string>("name"));
    }
}
