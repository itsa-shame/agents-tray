using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Settings.State;

namespace AgentsToolkit.Backend.Memory;

/// <summary>
///     The port each server's relay forwards to this computer's shared memory store (docs/shared-memory/PLAN.md,
///     decision 7): asked when a link is made, while shared memory is enabled here and the store's own port is known
///     (its configuration names it from its first start on). What a server's last link got is remembered, so a link
///     made before the store was known, or with a port that changed since, can be told and made again.
/// </summary>
/// <param name="files">The store's files on this computer; null where it has no build.</param>
/// <param name="access">Whether the user has let a server have the memory; without that no port leads to the store.</param>
internal sealed class MemoryForwards(AppState state, MemoryFiles? files, MemoryServersFile servers, ServerAccess access)
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, RelayForward?> _given = new(StringComparer.Ordinal);

    /// <summary>The forward a new link of the server carries; null for none.</summary>
    public RelayForward? For(string serverId)
    {
        var forward = Wanted(serverId);
        lock (_gate)
        {
            _given[serverId] = forward;
        }

        return forward;
    }

    /// <summary>The forward the server's link should carry now.</summary>
    public RelayForward? Wanted(string serverId)
    {
        return state.Config.SharedMemory && access.Of(serverId).Memory && StorePort() is { } port
            ? new RelayForward(servers.PortOf(serverId), port)
            : null;
    }

    /// <summary>The forward the server's last link was made with.</summary>
    public RelayForward? Given(string serverId)
    {
        lock (_gate)
        {
            return _given.GetValueOrDefault(serverId);
        }
    }

    private int? StorePort()
    {
        try
        {
            return files is not null && File.Exists(files.ConfigFile)
                ? MemoryConfigFile.Port(File.ReadAllText(files.ConfigFile))
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
