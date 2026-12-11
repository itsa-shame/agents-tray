using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The subscriptions API over the subscriptions service. A change of this computer's is made on the caller's thread,
///     as the state's changes were before (the client's handlers of Changed see it there); copying folders runs off it. A
///     server's subscriptions live in its own database (docs/remote-agents/PLAN.md, decision 4): the call goes to its
///     backend (<see cref="MachineRouter" />) and its answer comes back stamped. The default subscription is the local
///     user's choice, saved here even when it is a server's.
/// </summary>
/// <param name="published">The subscriptions as published (this computer's and the connected servers').</param>
public sealed class SubscriptionsApi(ISubscriptionsService subscriptions, MachineRouter router,
    Func<AccountsState> published) : ISubscriptionsApi
{
    public Task<AccountsChange> RenameAsync(string? machineId, string id, string name)
    {
        return router.Route(machineId, () => BackendErrors.Now(() => subscriptions.Rename(id, name)),
            async (server, _) => Stamped(await server.Subscriptions.RenameAsync(null, id, name), machineId));
    }

    /// <summary>A server's subscription must be among its published ones.</summary>
    public Task<AccountsChange> SetDefaultAsync(string? machineId, string id)
    {
        if (MachineRouter.IsLocal(machineId)) return BackendErrors.Now(() => subscriptions.SetDefault(id));

        if (router.Unknown(machineId) is { } unknown) return Task.FromException<AccountsChange>(unknown);

        return published().Find(machineId, id) is { } account
            ? BackendErrors.Now(() => subscriptions.SetDefaultTo(account))
            : Task.FromResult(AccountsChange.Fail(AccountError.NotFound));
    }

    public Task<AccountsChange> RemoveAsync(string? machineId, string id)
    {
        return router.Route(machineId, () => BackendErrors.Now(() => subscriptions.Remove(id)),
            async (server, _) => Stamped(await server.Subscriptions.RemoveAsync(null, id), machineId));
    }

    public Task DeleteFolderAsync(string? machineId, AgentKind agent, string id)
    {
        return router.Route(machineId, () => BackendErrors.RunAsync(() => subscriptions.DeleteFolderAsync(agent, id)),
            (server, _) => server.Subscriptions.DeleteFolderAsync(null, agent, id));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent)
    {
        return router.Route(machineId, () => BackendErrors.OffThread(() => subscriptions.SeedChoices(agent)),
            (server, _) => server.Subscriptions.SeedChoicesAsync(null, agent));
    }

    public Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items)
    {
        return router.Route(machineId,
            () => BackendErrors.RunAsync(() => subscriptions.AddWithFolderAsync(agent, name, items)),
            async (server, _) => Stamped(await server.Subscriptions.AddWithFolderAsync(null, agent, name, items),
                machineId));
    }

    /// <summary>A server's token travels to its backend, which protects it with its own key.</summary>
    public Task<AccountsChange> AddWithTokenAsync(string? machineId, string name, string token)
    {
        return router.Route(machineId,
            () => BackendErrors.RunAsync(() => subscriptions.AddWithTokenAsync(name, token)),
            async (server, _) => Stamped(await server.Subscriptions.AddWithTokenAsync(null, name, token), machineId));
    }

    private static AccountsChange Stamped(AccountsChange change, string? machineId)
    {
        return ServerStamps.Stamp(change, machineId!);
    }
}
