using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Toolkit;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.MachineHost;
using AgentsTray.MachineHost.Errors;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Subscriptions;

/// <summary>
///     The subscriptions API: a machine's subscriptions are that machine's (<see cref="IMachineSubscriptions" />): this
///     computer's over the subscriptions service, a server's in its own database (docs/remote-agents/PLAN.md, decision 4).
///     The default subscription is the local user's choice, saved here even when it is a server's.
/// </summary>
/// <param name="subscriptions">This computer's subscriptions service, which keeps the default.</param>
/// <param name="published">The subscriptions as published (this computer's and the connected servers').</param>
/// <param name="toolkit">The shared toolkit, which a connected subscription of this computer joins; null where there is none.</param>
internal sealed class SubscriptionsApi(MachineHosts hosts, ISubscriptionsService subscriptions, MachineRouter router,
    Func<AccountsState> published, ToolkitHost? toolkit = null) : ISubscriptionsApi
{
    public Task<AccountsChange> RenameAsync(string? machineId, string id, string name)
    {
        return hosts.Subscriptions(machineId).RenameAsync(id, name);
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
        return hosts.Subscriptions(machineId).RemoveAsync(id);
    }

    public Task DeleteFolderAsync(string? machineId, AgentKind agent, string id)
    {
        return hosts.Subscriptions(machineId).DeleteFolderAsync(agent, id);
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent)
    {
        return hosts.Subscriptions(machineId).SeedChoicesAsync(agent);
    }

    public Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true)
    {
        return hosts.Subscriptions(machineId).AddWithFolderAsync(agent, name, items, sharedMemory);
    }

    public Task<AccountsChange> SetMasterAsync(string? machineId, string id)
    {
        return hosts.Subscriptions(machineId).SetMasterAsync(id);
    }

    public Task<AccountsChange> SetSharedMemoryAsync(string? machineId, string id, bool connected)
    {
        return hosts.Subscriptions(machineId).SetSharedMemoryAsync(id, connected);
    }

    /// <summary>A server's subscriptions join the toolkit with stage K5 (docs/shared-toolkit/PLAN.md).</summary>
    public Task<AccountsChange> SetSharedToolkitAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices = null)
    {
        if (!MachineRouter.IsLocal(machineId)) return Task.FromException<AccountsChange>(ToolkitApi.ServersLater());

        return toolkit is null
            ? BackendErrors.Now(() => subscriptions.SetSharedToolkit(id, connected))
            : BackendErrors.RunAsync(() => Task.Run(() => toolkit.SetConnectedAsync(id, connected, choices)));
    }

    public Task<SyncReport> SyncPreviewAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items)
    {
        return hosts.Subscriptions(machineId).SyncPreviewAsync(id, direction, items);
    }

    public Task<SyncReport> SyncAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items)
    {
        return hosts.Subscriptions(machineId).SyncAsync(id, direction, items);
    }
}
