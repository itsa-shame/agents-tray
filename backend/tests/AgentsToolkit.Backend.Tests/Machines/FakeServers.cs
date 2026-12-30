using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.MachineHost;
using AgentsToolkit.MachineHost.Local;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Tests.Machines;

/// <summary>
///     Servers for the local backend's links without ssh: a made-up backend's own machine (the screenshots' data) stands
///     for each server, reached at once, refused with a problem, or slow to scan; a link ends when the test says so.
/// </summary>
internal sealed class FakeServers : IServerConnector
{
    /// <summary>Every connection attempt, by server id.</summary>
    public IReadOnlyList<string> Attempts => [.. _attempts];

    /// <summary>A server's connection fails with this problem while set.</summary>
    public Dictionary<string, ServerProblem> Refusing { get; } = new(StringComparer.Ordinal);

    /// <summary>A server's scans never answer while set.</summary>
    public HashSet<string> Hanging { get; } = new(StringComparer.Ordinal);

    /// <summary>
    ///     A server whose Codex session runs in the tray's tmux under this launch (<see cref="ServerLike" />).
    /// </summary>
    public Dictionary<string, string> SessionLaunches { get; } = new(StringComparer.Ordinal);

    /// <summary>What agents may do on a server, played; a server without one is the made-up machine's own.</summary>
    public Dictionary<string, PlayedLaunches> Launches { get; } = new(StringComparer.Ordinal);

    /// <summary>A server's settings, recorded; a server without them is the made-up machine's own.</summary>
    public Dictionary<string, RecordingSettings> Settings { get; } = new(StringComparer.Ordinal);

    private readonly List<string> _attempts = [];
    private readonly Dictionary<string, TaskCompletionSource> _open = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <summary>The made-up backend whose own machine every server answers with.</summary>
    public static LocalBackend Demo() => BackendFactory.Open(new BackendOptions(Host.Current, "agents-toolkit-cli", true),
        NullLoggerFactory.Instance);

    public Task<ServerLink> ConnectAsync(ServerMachine server, CancellationToken cancel = default)
    {
        lock (_gate)
        {
            _attempts.Add(server.Id);
            if (Refusing.TryGetValue(server.Id, out var problem))
                return Task.FromException<ServerLink>(new ServerConnectException(problem, $"refused: {problem}",
                    problem == ServerProblem.OtherBuild ? "0.0.1+old" : null).AsBackendException());

            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _open[server.Id] = closed;
            var machine = (LocalMachineHost)Demo().LocalMachine;
            if (Launches.TryGetValue(server.Id, out var played)) machine = machine with { Launches = played };
            if (Settings.TryGetValue(server.Id, out var settings)) machine = machine with { Settings = settings };
            IMachineHost host = Hanging.Contains(server.Id) ? machine with { Scans = new NeverScans() }
                : SessionLaunches.TryGetValue(server.Id, out var launch) ? ServerLike.Of(machine, launch)
                : machine;
            return Task.FromResult(new ServerLink(server, host, closed.Task, new Closer(closed)));
        }
    }

    /// <summary>The server's current link ends, as when ssh exits.</summary>
    public void Drop(string id)
    {
        lock (_gate)
        {
            if (_open.Remove(id, out var closed)) closed.TrySetResult();
        }
    }

    private sealed class Closer(TaskCompletionSource closed) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            closed.TrySetResult();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Scans and a history that never answer.</summary>
    private sealed class NeverScans : IMachineScans
    {
        public async Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel)
        {
            await Task.Delay(Timeout.Infinite, cancel);
            throw new InvalidOperationException("never");
        }

        public async Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
            CancellationToken cancel)
        {
            await Task.Delay(Timeout.Infinite, cancel);
            throw new InvalidOperationException("never");
        }
    }
}
