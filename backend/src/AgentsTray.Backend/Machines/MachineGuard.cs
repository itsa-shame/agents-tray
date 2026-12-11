using AgentsTray.Domain.Config.Machines;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     The machine a call names (protocol 3, docs/remote-agents/PLAN.md): a call about this computer goes on; any other
///     machine is refused with <see cref="BackendErrorCode.MachineUnavailable" />, a stored server too while the backend
///     has no connection to servers, so nothing meant for another machine is ever done here.
/// </summary>
public sealed class MachineGuard(Func<StoredMachines> machines)
{
    /// <summary>Why a call naming <paramref name="machineId" /> is refused; null for this computer.</summary>
    public BackendException? Refusal(string? machineId)
    {
        if (MachineIds.IsLocal(machineId)) return null;

        return new BackendException(BackendErrorCode.MachineUnavailable, machines().Find(machineId) is { } server
            ? $"The server \"{server.Name}\" is not connected."
            : $"No machine \"{machineId}\" is set up.");
    }

    /// <summary>The refusal of the first id that is not this computer's; null when every one is.</summary>
    public BackendException? Refusal(IEnumerable<string?> machineIds)
    {
        return machineIds.Select(Refusal).FirstOrDefault(refusal => refusal is not null);
    }

    /// <summary>The call, when the id is this computer's; else its refusal as a failed task, the call not made.</summary>
    public Task<T> OnLocal<T>(string? machineId, Func<Task<T>> call)
    {
        return Refusal(machineId) is { } refused ? Task.FromException<T>(refused) : call();
    }

    /// <inheritdoc cref="OnLocal{T}(string?, Func{Task{T}})" />
    public Task OnLocal(string? machineId, Func<Task> call)
    {
        return Refusal(machineId) is { } refused ? Task.FromException(refused) : call();
    }

    /// <summary>The call, when every id is this computer's; else the first refusal as a failed task.</summary>
    public Task OnLocal(IEnumerable<string?> machineIds, Func<Task> call)
    {
        return Refusal(machineIds) is { } refused ? Task.FromException(refused) : call();
    }
}
