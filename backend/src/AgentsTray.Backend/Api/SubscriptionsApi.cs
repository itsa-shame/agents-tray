using AgentsTray.Backend.Errors;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The subscriptions API over the subscriptions service. A change is made on the caller's thread, as the state's
///     changes were before (the client's handlers of Changed see it there); copying folders runs off it.
/// </summary>
public sealed class SubscriptionsApi(ISubscriptionsService subscriptions) : ISubscriptionsApi
{
    public Task<AccountsChange> RenameAsync(string id, string name)
    {
        return BackendErrors.Now(() => subscriptions.Rename(id, name));
    }

    public Task<AccountsChange> SetDefaultAsync(string id)
    {
        return BackendErrors.Now(() => subscriptions.SetDefault(id));
    }

    public Task<AccountsChange> RemoveAsync(string id)
    {
        return BackendErrors.Now(() => subscriptions.Remove(id));
    }

    public Task DeleteFolderAsync(AgentKind agent, string id)
    {
        return BackendErrors.RunAsync(() => subscriptions.DeleteFolderAsync(agent, id));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent)
    {
        return BackendErrors.OffThread(() => subscriptions.SeedChoices(agent));
    }

    public Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items)
    {
        return BackendErrors.RunAsync(() => subscriptions.AddWithFolderAsync(agent, name, items));
    }

    public Task<AccountsChange> AddWithTokenAsync(string name, string token)
    {
        return BackendErrors.RunAsync(() => subscriptions.AddWithTokenAsync(name, token));
    }
}
