using AgentsToolkit.Sandbox.Services.ServerSide;

namespace AgentsToolkit.Sandbox.Services.ServerBackend;

/// <summary>
///     What answers a fake server's <c>agents-toolkit-cli relay</c> (docs/protocol/relay.md): the one seam between the real
///     server-mode backend of this build (<see cref="RealServerBackend" />) and answers played from the scenario
///     (<see cref="PlayedServerBackend" />). <see cref="ServerBackends.For" /> picks one per server and OS.
/// </summary>
public interface IServerBackend
{
    /// <summary>The backend's protocol over the session's stdin and stdout until either side ends; the relay's exit code.</summary>
    Task<int> RelayAsync(ServerSession session);
}
