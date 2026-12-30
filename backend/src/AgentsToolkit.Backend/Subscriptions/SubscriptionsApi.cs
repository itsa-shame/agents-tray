using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Backend.Toolkit;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.MachineHost;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Backend.Subscriptions;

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

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent, bool sharedToolkit = true)
    {
        return hosts.Subscriptions(machineId).SeedChoicesAsync(agent, sharedToolkit);
    }

    /// <summary>A connected one is filled by the toolkit's next pass, asked for here.</summary>
    public async Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true, bool sharedToolkit = true)
    {
        var change = await hosts.Subscriptions(machineId).AddWithFolderAsync(agent, name, items, sharedMemory,
            sharedToolkit).ConfigureAwait(false);
        if (change.IsOk && sharedToolkit) toolkit?.RequestPass();
        return change;
    }

    public Task<AccountsChange> SetMasterAsync(string? machineId, string id)
    {
        return hosts.Subscriptions(machineId).SetMasterAsync(id);
    }

    public Task<AccountsChange> SetSharedMemoryAsync(string? machineId, string id, bool connected)
    {
        return hosts.Subscriptions(machineId).SetSharedMemoryAsync(id, connected);
    }

    /// <summary>The switch is the subscription's own, on its machine; the toolkit merges a joining folder first.</summary>
    public Task<AccountsChange> SetSharedToolkitAsync(string? machineId, string id, bool connected,
        IReadOnlyDictionary<string, string>? choices = null)
    {
        return toolkit is null
            ? hosts.Subscriptions(machineId).SetSharedToolkitAsync(id, connected)
            : BackendErrors.RunAsync(() => Task.Run(() => toolkit.SetConnectedAsync(machineId, id, connected, choices,
                flag => hosts.Subscriptions(machineId).SetSharedToolkitAsync(id, flag))));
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
