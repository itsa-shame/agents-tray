using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Backend.Installations;
using AgentsToolkit.Backend.Launch;
using AgentsToolkit.Backend.Sessions;
using AgentsToolkit.Backend.Settings;
using AgentsToolkit.Backend.Subscriptions;
using AgentsToolkit.MachineHost;
using AgentsToolkit.Protocol;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     A stored server as a machine, on one link to it: each call goes to the server's part with a time limit and comes
///     back with the server's typed error; no answer in time, or a link lost meanwhile, is
///     <see cref="BackendErrorCode.MachineUnavailable" />. What belongs to the server comes back stamped with its machine,
///     and what a client sends about it goes there unstamped (<see cref="ServerStamps" />). Besides what the API asks
///     of any machine, a server is asked what its terminals would run (<see cref="Commands" />) and for the copies of
///     local folders (<see cref="Copies" />). Its published state and its scans do not come through here: its
///     <see cref="ServerConnection" /> keeps them.
/// </summary>
internal sealed class ServerMachineHost(ServerLink link)
{
    /// <summary>The server as it was stored when the link was made.</summary>
    public ServerMachine Machine => link.Machine;

    public string MachineId => link.Machine.Id;

    /// <summary>The link this host talks over; a new link is another object.</summary>
    public ServerLink Link => link;

    public IMachineSubscriptions Subscriptions => new ServerMachineSubscriptions(this);

    public IMachineInstallations Installations => new ServerMachineInstallations(this);

    public IMachineSettings Settings => new ServerMachineSettings(this);

    public IMachineSessions Sessions => new ServerMachineSessions(this);

    public IMachineLaunches Launches => new ServerMachineLaunches(this);

    public ServerMachineCommands Commands => new(this);

    public ServerMachineCopies Copies => new(this, CallTimeout);

    /// <summary>How long a call to a server may take (a version list's download included).</summary>
    public static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The copies' calls with another time limit (a history exchange moves many refs).</summary>
    public ServerMachineCopies CopiesWithin(TimeSpan limit)
    {
        return new ServerMachineCopies(this, limit);
    }

    /// <summary>
    ///     A call on the server's part: its own failures as they are; no answer within <paramref name="timeout" />, or a
    ///     link lost meanwhile, as <see cref="BackendErrorCode.MachineUnavailable" />.
    /// </summary>
    public async Task<T> AskAsync<T>(Func<IMachineHost, CancellationToken, Task<T>> call, TimeSpan? timeout = null)
    {
        var within = timeout ?? CallTimeout;
        using var limit = new CancellationTokenSource(within);
        var name = link.Machine.Name;
        try
        {
            return await call(link.Host, limit.Token).WaitAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested)
        {
            throw new BackendException(BackendErrorCode.MachineUnavailable,
                $"The server \"{name}\" did not answer within {within.TotalSeconds:0} s.");
        }
        catch (BackendException lost) when (lost.Code == BackendErrorCode.Unavailable)
        {
            throw new BackendException(BackendErrorCode.MachineUnavailable,
                $"The connection to the server \"{name}\" was lost.", lost);
        }
    }

    /// <inheritdoc cref="AskAsync{T}" />
    public Task AskAsync(Func<IMachineHost, CancellationToken, Task> call, TimeSpan? timeout = null)
    {
        return AskAsync(async (machine, cancel) =>
        {
            await call(machine, cancel).ConfigureAwait(false);
            return true;
        }, timeout);
    }
}
