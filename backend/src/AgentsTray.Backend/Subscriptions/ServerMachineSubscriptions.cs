using AgentsTray.Backend.Machines;
using AgentsTray.MachineHost;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Backend.Subscriptions;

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

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent)
    {
        return server.AskAsync((machine, _) => machine.Subscriptions.SeedChoicesAsync(agent));
    }

    public async Task<AccountsChange> AddWithFolderAsync(AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, IReadOnlyList<string>? sources = null, bool sharedMemory = true)
    {
        return Stamped(await server
            .AskAsync((machine, _) =>
                machine.Subscriptions.AddWithFolderAsync(agent, name, items, sources, sharedMemory))
            .ConfigureAwait(false));
    }

    /// <summary>A server's subscriptions are copied on the server, among its own.</summary>
    public Task<TransferReport> TransferPreviewAsync(string? id, AgentKind agent, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        return server.AskAsync((machine, _) => machine.Subscriptions.TransferPreviewAsync(id, agent, sources, kinds));
    }

    public Task<TransferReport> TransferAsync(string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        return server.AskAsync((machine, _) => machine.Subscriptions.TransferAsync(id, sources, kinds));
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
