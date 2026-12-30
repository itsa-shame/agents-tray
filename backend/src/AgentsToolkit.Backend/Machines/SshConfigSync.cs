using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Config.Machines;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     Keeps the tray's SSH configuration in step with the stored servers (docs/remote-agents/PLAN.md, decision 8):
///     written once at the start and again whenever a saved change alters the servers; a tray that has no servers and
///     no file yet gets none. A failed write is logged; the next relay writes it again before it starts.
/// </summary>
public sealed class SshConfigSync
{
    private readonly Lock _gate = new();
    private readonly ILogger<SshConfigSync> _logger;
    private readonly IRemoteService _remote;
    private readonly AppState _state;
    private StoredMachines? _last;

    public SshConfigSync(AppState state, IRemoteService remote, ILogger<SshConfigSync> logger)
    {
        _state = state;
        _remote = remote;
        _logger = logger;
        state.Changed += (_, _) => Write();
    }

    /// <summary>The first write, off the caller's thread.</summary>
    public void Start()
    {
        _ = Task.Run(Write);
    }

    private void Write()
    {
        lock (_gate)
        {
            var servers = _state.Config.Machines;
            if (servers == _last) return;

            try
            {
                // Without servers, a tray that never had any keeps no SSH files.
                if (servers.IsEmpty && !File.Exists(_remote.ConfigFile))
                {
                    _last = servers;
                    return;
                }

                _remote.WriteConfig(servers);
                _last = servers;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _logger.LogError(error, "ssh: could not write {File}", _remote.ConfigFile);
            }
        }
    }
}
