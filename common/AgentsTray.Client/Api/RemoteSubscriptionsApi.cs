using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Client.Api;

internal sealed class RemoteSubscriptionsApi(RemoteBackend backend) : ISubscriptionsApi
{
    public Task<AccountsChange> RenameAsync(string id, string name)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsRename, new { id, name });
    }

    public Task<AccountsChange> SetDefaultAsync(string id)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsSetDefault, new { id });
    }

    public Task<AccountsChange> RemoveAsync(string id)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsRemove, new { id });
    }

    public Task DeleteFolderAsync(AgentKind agent, string id)
    {
        return backend.CallAsync(BackendProtocol.SubscriptionsDeleteFolder, new { agent, id });
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent)
    {
        return backend.CallAsync<IReadOnlyList<SeedItem>>(BackendProtocol.SubscriptionsSeedChoices, new { agent });
    }

    public Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsAddWithFolder, new { agent, name, items });
    }

    public Task<AccountsChange> AddWithTokenAsync(string name, string token)
    {
        return backend.CallAsync<AccountsChange>(BackendProtocol.SubscriptionsAddWithToken, new { name, token });
    }
}
