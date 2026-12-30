using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.MachineHost;

namespace AgentsToolkit.Backend.Subscriptions;

/// <summary>
///     A server's subscriptions (docs/remote-agents/PLAN.md, decision 4): they live in its own database, so each call
///     goes to its part and the subscriptions come back stamped. A token travels there and is protected with the
///     server's own key.
/// </summary>
internal sealed class ServerMachineSubscriptions(ServerMachineHost server) : IMachineSubscriptions
{
    public async Task<AccountsChange> RenameAsync(string id, string name)
    {
        return Stamped(await server.AskAsync((machine, _) => machine.Subscriptions.RenameAsync(id, name))
            .ConfigureAwait(false));
    }

    public async Task<AccountsChange> RemoveAsync(string id)
    {
        return Stamped(await server.AskAsync((machine, _) => machine.Subscriptions.RemoveAsync(id))
            .ConfigureAwait(false));
    }

    public Task DeleteFolderAsync(AgentKind agent, string id)
    {
        return server.AskAsync((machine, _) => machine.Subscriptions.DeleteFolderAsync(agent, id));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent, bool sharedToolkit = true)
    {
        return server.AskAsync((machine, _) => machine.Subscriptions.SeedChoicesAsync(agent, sharedToolkit));
    }

    public async Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true, bool sharedToolkit = true)
    {
        return Stamped(await server
            .AskAsync((machine, _) =>
                machine.Subscriptions.AddWithFolderAsync(agent, name, items, sharedMemory, sharedToolkit))
            .ConfigureAwait(false));
    }

    public async Task<AccountsChange> SetMasterAsync(string id)
    {
        return Stamped(await server.AskAsync((machine, _) => machine.Subscriptions.SetMasterAsync(id))
            .ConfigureAwait(false));
    }

    public async Task<AccountsChange> SetSharedMemoryAsync(string id, bool connected)
    {
        return Stamped(await server.AskAsync((machine, _) => machine.Subscriptions.SetSharedMemoryAsync(id, connected))
            .ConfigureAwait(false));
    }

    public async Task<AccountsChange> SetSharedToolkitAsync(string id, bool connected)
    {
        return Stamped(await server.AskAsync((machine, _) => machine.Subscriptions.SetSharedToolkitAsync(id, connected))
            .ConfigureAwait(false));
    }

    public Task<SyncReport> SyncPreviewAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        return server.AskAsync((machine, _) => machine.Subscriptions.SyncPreviewAsync(id, direction, items));
    }

    public Task<SyncReport> SyncAsync(string id, SyncDirection direction, IReadOnlyCollection<SeedItem>? items)
    {
        return server.AskAsync((machine, _) => machine.Subscriptions.SyncAsync(id, direction, items));
    }

    private AccountsChange Stamped(AccountsChange change)
    {
        return ServerStamps.Stamp(change, server.MachineId);
    }
}
