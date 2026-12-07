using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

using AgentsTray.Protocol.Rpc;
namespace AgentsTray.Client.Api;

internal sealed class RemoteSubscriptionsApi(RemoteBackend backend) : ISubscriptionsApi
{
    public Task<AccountsChange> RenameAsync(string id, string name)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsRename, RpcArgs.Of("id", id, "name", name));
    }

    public Task<AccountsChange> SetDefaultAsync(string id)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsSetDefault, RpcArgs.Of("id", id));
    }

    public Task<AccountsChange> RemoveAsync(string id)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsRemove, RpcArgs.Of("id", id));
    }

    public Task DeleteFolderAsync(AgentKind agent, string id)
    {
        return backend.CallAsync(BackendProtocol.SubscriptionsDeleteFolder, RpcArgs.Of("agent", agent, "id", id));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent)
    {
        return backend.CallAsync<IReadOnlyList<SeedItem>>(BackendProtocol.SubscriptionsSeedChoices, RpcArgs.Of("agent", agent));
    }

    public Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsAddWithFolder, RpcArgs.Of("agent", agent, "name", name, "items", items));
    }

    public Task<AccountsChange> AddWithTokenAsync(string name, string token)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsAddWithToken, RpcArgs.Of("name", name, "token", token));
    }
}
