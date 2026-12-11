using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The subscriptions API over the subscriptions service. A change is made on the caller's thread, as the state's
///     changes were before (the client's handlers of Changed see it there); copying folders runs off it. This computer's
///     subscriptions only: another machine's are refused (<see cref="MachineGuard" />).
/// </summary>
public sealed class SubscriptionsApi(ISubscriptionsService subscriptions, MachineGuard machines) : ISubscriptionsApi
{
    public Task<AccountsChange> RenameAsync(string? machineId, string id, string name)
    {
        return machines.OnLocal(machineId, () => BackendErrors.Now(() => subscriptions.Rename(id, name)));
    }

    public Task<AccountsChange> SetDefaultAsync(string? machineId, string id)
    {
        return machines.OnLocal(machineId, () => BackendErrors.Now(() => subscriptions.SetDefault(id)));
    }

    public Task<AccountsChange> RemoveAsync(string? machineId, string id)
    {
        return machines.OnLocal(machineId, () => BackendErrors.Now(() => subscriptions.Remove(id)));
    }

    public Task DeleteFolderAsync(string? machineId, AgentKind agent, string id)
    {
        return machines.OnLocal(machineId, () => BackendErrors.RunAsync(() => subscriptions.DeleteFolderAsync(agent, id)));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent)
    {
        return machines.OnLocal(machineId, () => BackendErrors.OffThread(() => subscriptions.SeedChoices(agent)));
    }

    public Task<AccountsChange> AddWithFolderAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items)
    {
        return machines.OnLocal(machineId,
            () => BackendErrors.RunAsync(() => subscriptions.AddWithFolderAsync(agent, name, items)));
    }

    public Task<AccountsChange> AddWithTokenAsync(string? machineId, string name, string token)
    {
        return machines.OnLocal(machineId,
            () => BackendErrors.RunAsync(() => subscriptions.AddWithTokenAsync(name, token)));
    }
}
