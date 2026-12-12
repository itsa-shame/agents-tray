using AgentsTray.Backend.Machines;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using Microsoft.Extensions.Logging.Abstractions;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Backend.Tests.Machines;

/// <summary>
///     Servers for the local backend's links without ssh: a made-up backend (the screenshots' data) stands for each
///     server's backend, reached at once, refused with a problem, or slow to scan; a link ends when the test says so.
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
    ///     A server that answers as a server's backend (<see cref="ServerLike" />): its Codex session runs in the tray's tmux
    ///     under this launch, and it prepares folders' copies.
    /// </summary>
    public Dictionary<string, string> SessionLaunches { get; } = new(StringComparer.Ordinal);

    private readonly List<string> _attempts = [];
    private readonly Dictionary<string, TaskCompletionSource> _open = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <summary>The made-up backend every server answers with.</summary>
    public static LocalBackend Demo() => BackendFactory.Open(new BackendOptions(Host.Current, "agents-tray-cli", true),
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
            IBackend backend = Hanging.Contains(server.Id) ? new HangingScans(Demo())
                : SessionLaunches.TryGetValue(server.Id, out var launch) ? new ServerLike(Demo(), launch)
                : Demo();
            return Task.FromResult(new ServerLink(server, backend, closed.Task, new Closer(closed)));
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

    /// <summary>A server whose scans and history never answer; everything else as the made-up backend's.</summary>
    private sealed class HangingScans(LocalBackend inner) : IBackend
    {
        public IBackendState State => inner.State;
        public IMachinesApi Machines => inner.Machines;
        public ISessionsApi Sessions { get; } = new Never(inner.Sessions);
        public ISubscriptionsApi Subscriptions => inner.Subscriptions;
        public ISettingsApi Settings => inner.Settings;
        public IInstallationsApi Installations => inner.Installations;
        public ILaunchApi Launch => inner.Launch;
        public IFoldersApi Folders => inner.Folders;

        private sealed class Never(ISessionsApi inner) : ISessionsApi
        {
            public async Task<Domain.Sessions.SessionsSnapshot> ScanAsync(Domain.Sessions.SessionsQuery query,
                CancellationToken cancel = default)
            {
                await Task.Delay(Timeout.Infinite, cancel);
                throw new InvalidOperationException("never");
            }

            public async Task<IReadOnlyList<Domain.Sessions.RecentSession>> HistoryAsync(
                IReadOnlyCollection<string> excludeIds, int max, CancellationToken cancel = default)
            {
                await Task.Delay(Timeout.Infinite, cancel);
                throw new InvalidOperationException("never");
            }

            public Task<IReadOnlyList<string>> RecentFoldersAsync(int max, CancellationToken cancel = default) =>
                inner.RecentFoldersAsync(max, cancel);

            public Task<Domain.Sessions.SessionFocusOutcome> FocusAsync(string? machineId, int pid,
                CancellationToken cancel = default) => inner.FocusAsync(machineId, pid, cancel);

            public Task<Domain.Sessions.SessionStopOutcome> StopAsync(Domain.Sessions.SessionStop stop) =>
                inner.StopAsync(stop);

            public Task<Domain.Launch.LaunchOutcome> AttachAsync(string? machineId, int pid) =>
                inner.AttachAsync(machineId, pid);
        }
    }
}
