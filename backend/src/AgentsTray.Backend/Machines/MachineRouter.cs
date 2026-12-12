using AgentsTray.Domain.Config.Machines;
using AgentsTray.Protocol;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     Where a call naming a machine goes (protocol 4, docs/protocol/README.md, Machines): this computer's calls run here;
///     a stored server's go to that server's backend through its link, with a time limit, and come back with the server's
///     typed error (a lost link or no answer in time is <see cref="BackendErrorCode.MachineUnavailable" />); a server that
///     is not connected, and an id that names no machine, are refused with
///     <see cref="BackendErrorCode.MachineUnavailable" /> before anything runs. Nothing meant for a server is ever done here.
/// </summary>
/// <param name="links">The servers' links; null where there are none (a server's own backend, a screenshot run).</param>
public sealed class MachineRouter(Func<StoredMachines> machines, MachineLinks? links)
{
    /// <summary>How long a call to a server's backend may take (a version list's download included).</summary>
    public static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(60);

    public static bool IsLocal(string? machineId)
    {
        return MachineIds.IsLocal(machineId);
    }

    /// <summary>Why <paramref name="machineId" /> names no machine here; null for this computer and a stored server.</summary>
    public BackendException? Unknown(string? machineId)
    {
        return IsLocal(machineId) || machines().Find(machineId) is not null
            ? null
            : new BackendException(BackendErrorCode.MachineUnavailable, $"No machine \"{machineId}\" is set up.");
    }

    /// <summary>The server's link while it is connected.</summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.MachineUnavailable" />: not connected, or no such server.</exception>
    public ServerLink Connected(string machineId)
    {
        if (Unknown(machineId) is { } unknown) throw unknown;

        return links?.Find(machineId)?.Link
               ?? throw new BackendException(BackendErrorCode.MachineUnavailable,
                   $"The server \"{machines().Find(machineId)?.Name ?? machineId}\" is not connected.");
    }

    /// <summary>The call on this computer, or the same call on the server's backend.</summary>
    public Task<T> Route<T>(string? machineId, Func<Task<T>> local, Func<IBackend, CancellationToken, Task<T>> server,
        TimeSpan? timeout = null)
    {
        if (IsLocal(machineId)) return local();

        ServerLink link;
        try
        {
            link = Connected(machineId!);
        }
        catch (BackendException refused)
        {
            return Task.FromException<T>(refused);
        }

        return OnServerAsync(link, server, timeout ?? CallTimeout);
    }

    /// <inheritdoc cref="Route{T}" />
    public Task Route(string? machineId, Func<Task> local, Func<IBackend, CancellationToken, Task> server,
        TimeSpan? timeout = null)
    {
        return Route<bool>(machineId, async () =>
        {
            await local().ConfigureAwait(false);
            return true;
        }, async (backend, cancel) =>
        {
            await server(backend, cancel).ConfigureAwait(false);
            return true;
        }, timeout);
    }

    /// <summary>
    ///     A call on a server's backend: its own failures as they are; no answer in time, or a link lost meanwhile, as
    ///     <see cref="BackendErrorCode.MachineUnavailable" />.
    /// </summary>
    public static async Task<T> OnServerAsync<T>(ServerLink link, Func<IBackend, CancellationToken, Task<T>> call,
        TimeSpan timeout)
    {
        using var limit = new CancellationTokenSource(timeout);
        var name = link.Machine.Name;
        try
        {
            return await call(link.Backend, limit.Token).WaitAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested)
        {
            throw new BackendException(BackendErrorCode.MachineUnavailable,
                $"The server \"{name}\" did not answer within {timeout.TotalSeconds:0} s.");
        }
        catch (BackendException lost) when (lost.Code == BackendErrorCode.Unavailable)
        {
            throw new BackendException(BackendErrorCode.MachineUnavailable,
                $"The connection to the server \"{name}\" was lost.", lost);
        }
    }
}
