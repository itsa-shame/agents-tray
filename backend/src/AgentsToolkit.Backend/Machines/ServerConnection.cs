using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The local backend's link to one stored server (docs/remote-agents/PLAN.md, R4): connecting once started, made
///     again with growing pauses while the server cannot be reached (at once after a loss), slowly while its server part
///     is of another build (<c>machines.update</c> wakes it), closed when the server is forgotten or the backend exits.
///     It keeps what the server published and its last scans (<see cref="Data" />) so that an answer about this computer
///     never waits for a server: the server's part is taken as it stands, and a scan only starts the next read of it; an
///     answer that brings news (its first on a link, other agents there) raises <see cref="DataChanged" />, so clients
///     scan again rather than wait for their next scan. Its events are raised on whatever thread made the change (the
///     loop's, the link's reading thread, or a scan's).
/// </summary>
public sealed class ServerConnection : IAsyncDisposable
{
    public ServerMachine Server => _server;

    public MachineConnection State => _state;

    /// <summary>The connection while it is up; null otherwise.</summary>
    public ServerLink? Link => _link;

    public ServerData Data => _data;

    /// <summary>The state changed (<c>machines.changed</c>).</summary>
    public event Action<ServerConnection>? StateChanged;

    /// <summary>
    ///     What the server publishes changed (<c>state.changed</c>): it connected, its subscriptions or settings changed, it
    ///     went; or a scan of it brought news (<see cref="ServerData.IsNews" />: its first answer on a link, other agents
    ///     installed or signed in), which a client then reads with its next scan.
    /// </summary>
    public event Action<ServerConnection>? DataChanged;

    /// <summary>A prompt that did not get into its session's input there, stamped with the server.</summary>
    public event Action<UntypedPrompt>? PromptNotTyped;

    /// <summary>How long one scan of the server may take before its part is left as it was.</summary>
    public static readonly TimeSpan ScanTimeout = TimeSpan.FromSeconds(15);

    /// <summary>The history reads every finished session there: it may take longer.</summary>
    public static readonly TimeSpan HistoryTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The pauses between tries while the server cannot be reached; the last one repeats.</summary>
    private static readonly TimeSpan[] Pauses =
    [
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10),
        TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(60)
    ];

    /// <summary>A server part of another build changes only by an update, which wakes the link; until then, rarely.</summary>
    private static readonly TimeSpan NeedsUpdatePause = TimeSpan.FromMinutes(5);

    /// <summary>A link that lived shorter than this counts as a failed try (no quick loop against a server that drops it).</summary>
    private static readonly TimeSpan SteadyLink = TimeSpan.FromSeconds(10);

    private readonly IServerConnector _connector;
    private readonly Lock _gate = new();
    private readonly ILogger _logger;
    private readonly CancellationTokenSource _stop = new();
    private readonly TimeProvider _time;
    private ServerData _data;
    private Task<IReadOnlyList<RecentSession>?>? _history;
    private ServerLink? _link;
    private Task? _loop;
    private Task? _scan;
    private Task? _detailedScan;

    /// <summary>The link the last scan answer came on (a new link's first answer is news).</summary>
    private ServerLink? _scannedOn;

    private ServerMachine _server;
    private MachineConnection _state;
    private CancellationTokenSource _wake = new();

    public ServerConnection(ServerMachine server, IServerConnector connector, TimeProvider time, ILogger logger)
    {
        _server = server;
        _connector = connector;
        _time = time;
        _logger = logger;
        _data = ServerData.None(server.Id);
        _state = new MachineConnection(MachineConnectionState.Connecting, time.GetUtcNow());
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        if (_loop is { } loop) await loop.ConfigureAwait(false);

        _stop.Dispose();
    }

    /// <summary>Starts connecting (once).</summary>
    public void Start()
    {
        lock (_gate)
        {
            _loop ??= Task.Run(RunAsync);
        }
    }

    /// <summary>
    ///     The stored server changed: a new endpoint ends the current link (the next one uses it), a new build or name
    ///     wakes a waiting try.
    /// </summary>
    public void Update(ServerMachine server)
    {
        ServerLink? stale;
        lock (_gate)
        {
            var moved = server.Endpoint != _server.Endpoint;
            _server = server;
            stale = moved ? _link : null;
        }

        if (stale is not null) _ = stale.DisposeAsync().AsTask();
        Wake();
    }

    /// <summary>
    ///     Ends the link there is, so the next one is made with what changed meanwhile outside the stored server (the
    ///     port its relay forwards for the shared memory). Without a link it only wakes a waiting try.
    /// </summary>
    public void Reconnect()
    {
        ServerLink? current;
        lock (_gate)
        {
            current = _link;
        }

        if (current is not null) _ = current.DisposeAsync().AsTask();
        Wake();
    }

    /// <summary>Tries at once instead of after the pause (an update was made, a client asked).</summary>
    public void Wake()
    {
        CancellationTokenSource wake;
        lock (_gate)
        {
            wake = _wake;
            _wake = new CancellationTokenSource();
        }

        // Not disposed: a pause may still be linking to its token.
        wake.Cancel();
    }

    /// <summary>Starts the next read of the server's sessions, unless one of that kind is on its way; never throws.</summary>
    public Task RefreshScanAsync(SessionsQuery query)
    {
        lock (_gate)
        {
            if (_link is not { } link) return Task.CompletedTask;

            ref var running = ref query.Detailed ? ref _detailedScan : ref _scan;
            if (running is { IsCompleted: false }) return running;

            // Off the caller's thread: writing the request to a server that hangs must not hold this computer's scan.
            running = Task.Run(() => ScanAsync(link, query));
            return running;
        }
    }

    /// <summary>Starts a read of the server's history, unless one is on its way; its result, or null.</summary>
    public Task<IReadOnlyList<RecentSession>?> RefreshHistoryAsync(IReadOnlyCollection<string> excludeIds, int max)
    {
        lock (_gate)
        {
            if (_link is not { } link) return Task.FromResult<IReadOnlyList<RecentSession>?>(null);

            if (_history is { IsCompleted: false } running) return running;

            _history = Task.Run(() => HistoryAsync(link, excludeIds, max));
            return _history;
        }
    }

    private async Task RunAsync()
    {
        var failures = 0;
        while (!_stop.IsCancellationRequested)
        {
            SetState(new MachineConnection(MachineConnectionState.Connecting, _time.GetUtcNow()));
            ServerLink link;
            try
            {
                link = await _connector.ConnectAsync(_server, _stop.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error) when (error is BackendException or ArgumentException or IOException
                                              or InvalidOperationException)
            {
                await FailedAsync(error, failures++).ConfigureAwait(false);
                continue;
            }

            var since = _time.GetUtcNow();
            await AttachAsync(link).ConfigureAwait(false);
            failures = _time.GetUtcNow() - since >= SteadyLink ? 0 : failures + 1;
            if (failures > 0 && !_stop.IsCancellationRequested)
                await PauseAsync(Pauses[Math.Min(failures - 1, Pauses.Length - 1)]).ConfigureAwait(false);
        }
    }

    /// <summary>The server could not be reached, or needs an update: its state says why, then the pause.</summary>
    private async Task FailedAsync(Exception error, int failures)
    {
        var inside = ServerConnectException.Inside(error);
        var problem = inside?.Problem ?? ServerProblem.Failed;
        var update = problem is ServerProblem.OtherBuild or ServerProblem.OtherProtocol;
        var pause = update ? NeedsUpdatePause : Pauses[Math.Min(failures, Pauses.Length - 1)];
        var now = _time.GetUtcNow();
        _logger.LogWarning("server {Id}: {Problem}; next try in {Seconds:0} s", _server.Id, problem,
            pause.TotalSeconds);
        SetState(new MachineConnection(update ? MachineConnectionState.NeedsUpdate : MachineConnectionState.Unreachable,
            now)
        {
            Problem = problem, Detail = error.Message, Build = inside?.Build, RetryAt = now + pause
        });
        await PauseAsync(pause).ConfigureAwait(false);
    }

    /// <summary>The link in use until it ends (or the connection stops): its published state followed meanwhile.</summary>
    private async Task AttachAsync(ServerLink link)
    {
        void OnPublished(object? sender, EventArgs args) => Publish(link);
        void OnNotTyped(object? sender, UntypedPrompt untyped) =>
            PromptNotTyped?.Invoke(untyped with { MachineId = _server.Id });

        lock (_gate)
        {
            _link = link;
        }

        link.Host.State.Changed += OnPublished;
        link.Host.Launches.PromptNotTyped += OnNotTyped;
        Publish(link);
        SetState(new MachineConnection(MachineConnectionState.Connected, _time.GetUtcNow()));
        _logger.LogInformation("server {Id}: connected", _server.Id);
        try
        {
            await Task.WhenAny(link.Closed, Task.Delay(Timeout.Infinite, _stop.Token)).ConfigureAwait(false);
        }
        finally
        {
            link.Host.State.Changed -= OnPublished;
            link.Host.Launches.PromptNotTyped -= OnNotTyped;
            lock (_gate)
            {
                _link = null;
                _data = _data.Lost();
            }

            await link.DisposeAsync().ConfigureAwait(false);
        }

        if (_stop.IsCancellationRequested) return;

        _logger.LogWarning("server {Id}: the connection was lost", _server.Id);
        DataChanged?.Invoke(this);
    }

    private void Publish(ServerLink link)
    {
        var state = link.Host.State.Current;
        lock (_gate)
        {
            _data = _data.Published(state);
        }

        DataChanged?.Invoke(this);
    }

    private async Task ScanAsync(ServerLink link, SessionsQuery query)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        limit.CancelAfter(ScanTimeout);
        try
        {
            var snapshot = await link.Host.Scans.ScanAsync(query, limit.Token).ConfigureAwait(false);
            bool news;
            lock (_gate)
            {
                var before = ReferenceEquals(_scannedOn, link) ? _data.Scan : null;
                _scannedOn = link;
                _data = _data.Scanned(snapshot, _time.GetUtcNow());
                news = ServerData.IsNews(before, _data.Scan!);
            }

            if (news) DataChanged?.Invoke(this);
        }
        catch (OperationCanceledException) when (!_stop.IsCancellationRequested)
        {
            _logger.LogWarning("server {Id}: a scan did not answer within {Seconds:0} s", _server.Id,
                ScanTimeout.TotalSeconds);
        }
        catch (OperationCanceledException)
        {
            // The connection stops: its part is not wanted any more.
        }
        catch (BackendException error)
        {
            _logger.LogWarning("server {Id}: a scan failed ({Kind}): {Message}", _server.Id, error.Code,
                error.Message);
        }
    }

    private async Task<IReadOnlyList<RecentSession>?> HistoryAsync(ServerLink link,
        IReadOnlyCollection<string> excludeIds, int max)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        limit.CancelAfter(HistoryTimeout);
        try
        {
            var history = await link.Host.Scans.HistoryAsync(excludeIds, max, limit.Token).ConfigureAwait(false);
            lock (_gate)
            {
                _data = _data.WithHistory(history);
                return _data.History;
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("server {Id}: the history did not come", _server.Id);
            return null;
        }
        catch (BackendException error)
        {
            _logger.LogWarning("server {Id}: the history failed ({Kind}): {Message}", _server.Id, error.Code,
                error.Message);
            return null;
        }
    }

    /// <summary>Waits the pause, or until woken or stopped.</summary>
    private async Task PauseAsync(TimeSpan pause)
    {
        CancellationToken wake;
        lock (_gate)
        {
            wake = _wake.Token;
        }

        using var either = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, wake);
        try
        {
            await Task.Delay(pause, _time, either.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Woken, or stopping: the loop decides.
        }
    }

    private void SetState(MachineConnection state)
    {
        lock (_gate)
        {
            if (_state.State == state.State && _state.Problem == state.Problem && _state.Build == state.Build &&
                state.State is MachineConnectionState.Connecting or MachineConnectionState.Connected)
                return;

            _state = state;
        }

        StateChanged?.Invoke(this);
    }
}
