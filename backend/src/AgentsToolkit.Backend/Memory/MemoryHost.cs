using System.Diagnostics;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Domain.Memory;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Memory;

/// <summary>
///     The local backend's shared memory (docs/shared-memory/PLAN.md, decisions 1, 2 and 4): the store runs while the
///     setting is on, from the backend's first client until the backend ends. Enabling downloads the store's build when
///     it is not here yet, prepares its data folder and starts it, off the caller's thread; each step is told to the
///     clients. A store that ends by itself is started again a few times, then left failed until it is enabled again.
/// </summary>
/// <param name="restartDelay">How long to wait before a store that ended is started again.</param>
/// <param name="connections">
///     The subscriptions' folders (decision 5): reconciled at the first client, once the build is in place, and from
///     then on whenever a switch changes; null: this backend connects none.
/// </param>
internal sealed class MemoryHost(
    IMemoryStore store,
    ISettingsService settings,
    TimeSpan restartDelay,
    ILogger<MemoryHost> logger,
    IMemoryConnections? connections = null) : IDisposable
{
    /// <summary>The store as it stands, without its data folder's size (<see cref="Measure" />).</summary>
    public MemoryInfo Info
    {
        get
        {
            lock (_gate)
            {
                return Snapshot();
            }
        }
    }

    /// <summary>Ends when no start, download or restart is going on.</summary>
    public Task Idle => IdleAsync();

    public event EventHandler<MemoryInfo>? Changed;

    /// <summary>How often in a row a store that ended by itself is started again.</summary>
    public const int MaxRestarts = 3;

    /// <summary>A download's progress is told this often at most.</summary>
    private static readonly TimeSpan ProgressPace = TimeSpan.FromMilliseconds(250);

    private readonly Lock _gate = new();
    private CancellationTokenSource _cancel = new();
    private (long Bytes, long Total)? _download;
    private string? _error;
    private MemoryProblem? _problem;
    private long _progressTold;
    private int _run;
    private bool _started;
    private MemoryState _state;
    private bool _subscribed;
    private Task _work = Task.CompletedTask;

    public void Dispose()
    {
        lock (_gate)
        {
            _run++;
            _cancel.Cancel();
        }

        store.Exited -= OnExited;
        store.Dispose();
        _cancel.Dispose();
    }

    /// <summary>
    ///     The backend has a client: an enabled store is made ready, unless that is going on or done, and the
    ///     subscriptions' folders follow the switches from now on (the first time they are brought to them, off this
    ///     thread: a build of another version, or a switch changed while no backend ran).
    /// </summary>
    public void Start()
    {
        bool first;
        lock (_gate)
        {
            first = !_started;
            _started = true;
        }

        if (first && connections is not null)
        {
            connections.Watch();
            _ = Task.Run(connections.Reconcile);
        }

        if (settings.Config.SharedMemory) Run(false);
    }

    /// <summary>The setting saved, then the store started (in the background) or stopped.</summary>
    /// <exception cref="IOException">The setting could not be saved; nothing changed.</exception>
    public MemoryInfo SetEnabled(bool enabled)
    {
        settings.SetSharedMemory(enabled);
        if (enabled)
        {
            Run(true);
            return Info;
        }

        int run;
        lock (_gate)
        {
            run = ++_run;
            _cancel.Cancel();
            _cancel.Dispose();
            _cancel = new CancellationTokenSource();
        }

        store.Stop();
        Set(run, MemoryState.Off);
        return Info;
    }

    /// <summary><see cref="Info" /> with the data folder's size: a walk of the folder, for a settings page.</summary>
    /// <summary>
    ///     Everything the store holds removed (<see cref="IMemoryStore.Clear" />): the store is stopped, emptied, and
    ///     started again when shared memory is enabled. <paramref name="cleared" /> runs between the two, for what the
    ///     tray itself keeps about the store's content.
    /// </summary>
    /// <exception cref="MemoryException">The store has no build here, or its data could not be removed.</exception>
    public async Task<MemoryInfo> ClearAsync(Action cleared)
    {
        int run;
        CancellationToken cancel;
        Task earlier;
        lock (_gate)
        {
            run = ++_run;
            _cancel.Cancel();
            _cancel.Dispose();
            _cancel = new CancellationTokenSource();
            cancel = _cancel.Token;
            earlier = _work;
            // Not Running: the store's end that follows is this method's, and no restart answers it.
            _state = MemoryState.Starting;
            _problem = null;
            _error = null;
        }

        Tell();
        await earlier.ConfigureAwait(false);
        try
        {
            await Task.Run(store.Clear, CancellationToken.None).ConfigureAwait(false);
            cleared();
        }
        catch (MemoryException error)
        {
            logger.LogWarning("memory: not cleaned ({Problem}): {Message}", error.Problem, error.Message);
            // The store is stopped and holds what it held: it is started again as it was.
            await AfterClearAsync(run, cancel).ConfigureAwait(false);
            throw;
        }

        await AfterClearAsync(run, cancel).ConfigureAwait(false);
        return Measure();
    }

    private async Task AfterClearAsync(int run, CancellationToken cancel)
    {
        if (!settings.Config.SharedMemory)
        {
            Set(run, MemoryState.Off);
            return;
        }

        Task work;
        lock (_gate)
        {
            if (!_subscribed)
            {
                store.Exited += OnExited;
                _subscribed = true;
            }

            work = _work = Task.Run(() => ReadyAsync(run, cancel), CancellationToken.None);
        }

        await work.ConfigureAwait(false);
    }

    public MemoryInfo Measure()
    {
        return Info with { DataBytes = store.DataBytes() };
    }

    /// <param name="again">A store that failed is tried again; one that runs or is being made ready stays.</param>
    private void Run(bool again)
    {
        lock (_gate)
        {
            if (!_work.IsCompleted) return;
            if (_state == MemoryState.Running && store.Running) return;
            if (_state == MemoryState.Failed && !again) return;

            if (!_subscribed)
            {
                store.Exited += OnExited;
                _subscribed = true;
            }

            var run = ++_run;
            var cancel = _cancel.Token;
            _work = Task.Run(() => ReadyAsync(run, cancel), CancellationToken.None);
        }
    }

    private async Task ReadyAsync(int run, CancellationToken cancel)
    {
        try
        {
            if (!store.Installed)
            {
                Set(run, MemoryState.Downloading);
                await store.InstallAsync((bytes, total) => Progress(run, bytes, total), cancel).ConfigureAwait(false);
            }

            // The build is in place: the connected subscriptions' folders can name it.
            connections?.Reconcile();
            Set(run, MemoryState.Starting);
            await store.StartAsync(cancel).ConfigureAwait(false);
            Set(run, MemoryState.Running);
        }
        catch (MemoryException error)
        {
            logger.LogWarning("memory: not ready ({Problem}): {Message}", error.Problem, error.Message);
            Set(run, MemoryState.Failed, error.Problem, error.Message);
        }
        catch (OperationCanceledException)
        {
            // Disabled, or the backend ends: whoever cancelled set the state.
        }
    }

    private void OnExited(object? sender, EventArgs e)
    {
        lock (_gate)
        {
            if (_state != MemoryState.Running || !settings.Config.SharedMemory) return;

            var run = ++_run;
            var cancel = _cancel.Token;
            var earlier = _work;
            _work = Task.Run(async () =>
            {
                await earlier.ConfigureAwait(false);
                await RestartAsync(run, cancel).ConfigureAwait(false);
            }, CancellationToken.None);
        }
    }

    private async Task RestartAsync(int run, CancellationToken cancel)
    {
        MemoryException last = new(MemoryProblem.Start, "The store stopped by itself.");
        Set(run, MemoryState.Failed, last.Problem, last.Message);
        try
        {
            for (var attempt = 1; attempt <= MaxRestarts; attempt++)
            {
                await Task.Delay(restartDelay, cancel).ConfigureAwait(false);
                try
                {
                    Set(run, MemoryState.Starting);
                    await store.StartAsync(cancel).ConfigureAwait(false);
                    Set(run, MemoryState.Running);
                    logger.LogInformation("memory: the store runs again (try {Attempt})", attempt);
                    return;
                }
                catch (MemoryException error)
                {
                    last = error;
                    logger.LogWarning("memory: start {Attempt} of {Max} failed: {Message}", attempt, MaxRestarts,
                        error.Message);
                }
            }

            Set(run, MemoryState.Failed, last.Problem, last.Message);
        }
        catch (OperationCanceledException)
        {
            // Disabled, or the backend ends.
        }
    }

    private void Progress(int run, long bytes, long total)
    {
        lock (_gate)
        {
            if (run != _run) return;

            _download = (bytes, total);
            var now = Stopwatch.GetTimestamp();
            if (_progressTold != 0 && bytes < total && Stopwatch.GetElapsedTime(_progressTold, now) < ProgressPace)
                return;

            _progressTold = now;
        }

        Tell();
    }

    /// <summary>The state of the run that is still the current one; a run that was replaced says nothing.</summary>
    private void Set(int run, MemoryState state, MemoryProblem? problem = null, string? error = null)
    {
        lock (_gate)
        {
            if (run != _run) return;

            _state = state;
            _problem = problem;
            _error = error;
            if (state != MemoryState.Downloading)
            {
                _download = null;
                _progressTold = 0;
            }
        }

        Tell();
    }

    private void Tell()
    {
        Changed?.Invoke(this, Info);
    }

    private MemoryInfo Snapshot()
    {
        return new MemoryInfo(store.Version)
        {
            Enabled = settings.Config.SharedMemory,
            State = _state,
            Installed = store.Installed,
            Executable = store.Executable,
            DataFolder = store.DataFolder,
            Url = _state == MemoryState.Running && store.Port is { } port ? MemoryHealth.Url(port) : null,
            DownloadedBytes = _download?.Bytes,
            DownloadBytes = _download?.Total,
            Problem = _problem,
            Error = _error
        };
    }

    private async Task IdleAsync()
    {
        while (true)
        {
            Task work;
            lock (_gate)
            {
                work = _work;
            }

            await work.ConfigureAwait(false);
            lock (_gate)
            {
                if (ReferenceEquals(work, _work)) return;
            }
        }
    }
}
