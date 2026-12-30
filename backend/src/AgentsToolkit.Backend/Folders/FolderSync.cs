using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     The folder mappings of a desktop's backend (docs/remote-agents/PLAN.md, Folders): one worker per stored mapping,
///     made and ended as the settings change (a machine removed or cleaned takes its mappings, and so their sessions,
///     with it); a loop that reads the daemon's sessions every second or two, feeds the workers, ends sessions no mapping
///     has (one left by an earlier run), and publishes <see cref="Changed" /> when a state changed; Mutagen's daemon
///     stopped when no mapping is left. The launch on a server waits here for a folder's first pass.
/// </summary>
internal sealed partial class FolderSync : IFolderSync, IAsyncDisposable
{
    public event EventHandler<FoldersChange>? Changed;

    /// <summary>Every mapping's state now, by machine, then local folder.</summary>
    public IReadOnlyList<FolderState> States
    {
        get
        {
            List<FolderWorker> workers;
            lock (_gate)
            {
                workers = [.. _workers.Values];
            }

            return Ordered(workers);
        }
    }

    private static readonly TimeSpan BusyTick = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan IdleTick = TimeSpan.FromSeconds(2);

    private readonly FolderContext _context;
    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly TurnEnds _turns = new();
    private readonly SemaphoreSlim _wake = new(0);
    private readonly Dictionary<FolderMappingKey, FolderWorker> _workers = [];
    private Task _loop = Task.CompletedTask;
    private IReadOnlyList<FolderState> _published = [];
    private int _disposed;
    private int _ending;
    private int _started;

    public FolderSync(FolderContext context)
    {
        _context = context;
        context.State.Changed += (_, _) => Reconcile();
        context.Links.StateChanged += (_, _) => Wake();
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1) return;

        await _stopping.CancelAsync().ConfigureAwait(false);
        Wake();
        await _loop.ConfigureAwait(false);
        _context.Host.Dispose();
        _stopping.Dispose();
    }

    /// <summary>
    ///     The workers of the stored mappings, and the loop (a backend that has a mapping starts Mutagen then), once: from
    ///     the first client's hello, as the links.
    /// </summary>
    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1) return;

        Reconcile();
        _loop = Task.Run(LoopAsync);
    }

    /// <summary>An agent's turn ended on a server: the mapping of its folder flushes and exchanges at once.</summary>
    public void TurnEnded(string machineId, string serverFolder)
    {
        FolderWorker? worker;
        lock (_gate)
        {
            worker = _workers.Values.FirstOrDefault(found =>
                found.Key.MachineId == machineId && found.Mapping.ServerFolder == serverFolder);
        }

        if (worker is null) return;

        worker.Nudge();
        Wake();
    }

    /// <summary>Wakes the loop before its tick.</summary>
    public void Wake()
    {
        if (_wake.CurrentCount == 0) _wake.Release();
    }

    /// <summary>Workers made for new mappings, ended for those gone (their sessions ended).</summary>
    public void Reconcile()
    {
        var mappings = _context.State.Config.FolderMappings.Items;
        List<FolderWorker> ended;
        lock (_gate)
        {
            foreach (var mapping in mappings.Where(mapping => !_workers.ContainsKey(mapping.Key)))
                _workers[mapping.Key] = new FolderWorker(_context, mapping);
            var keys = mappings.Select(mapping => mapping.Key).ToHashSet();
            ended = _workers.Values.Where(worker => !keys.Contains(worker.Key)).ToList();
            foreach (var worker in ended) _workers.Remove(worker.Key);
        }

        foreach (var worker in ended)
        {
            _context.Marks.Forget(worker.Key);
            _ = EndQuietlyAsync(worker);
        }

        Wake();
    }

    private async Task LoopAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            var busy = Tick();
            try
            {
                await _wake.WaitAsync(busy ? BusyTick : IdleTick, _stopping.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _context.Host.StopDaemon();
    }

    /// <summary>One round: the sessions read, the workers fed and scheduled, strays ended, the states published.</summary>
    /// <returns>Whether a mapping is busy (the next round comes sooner).</returns>
    private bool Tick()
    {
        List<FolderWorker> workers;
        lock (_gate)
        {
            workers = [.. _workers.Values];
        }

        if (workers.Count == 0)
        {
            // The last mapping went: its session ended (and any other), then the daemon stops.
            if (_context.Host.Running && Volatile.Read(ref _ending) == 0)
            {
                EndStrays(ReadSessions() ?? [], []);
                _context.Host.StopDaemon();
            }

            Publish([]);
            return false;
        }

        var sessions = ReadSessions();
        var now = _context.Time.GetUtcNow();
        foreach (var worker in workers)
        {
            worker.Observe(sessions?.FirstOrDefault(worker.Owns), _context.Connected(worker.Key.MachineId));
            worker.Schedule(now);
        }

        if (sessions is not null) EndStrays(sessions, workers);
        var states = Ordered(workers);
        Publish(states);
        return states.Any(state => state.Activity is not (FolderActivity.InStep or FolderActivity.Paused or FolderActivity.Stopped));
    }

    /// <summary>The daemon's sessions; null when it is not running or does not answer (the workers start it).</summary>
    private IReadOnlyList<MutagenSession>? ReadSessions()
    {
        if (!_context.Host.Running) return null;

        try
        {
            return _context.Host.Sessions();
        }
        catch (MutagenException error)
        {
            _context.Logger.LogWarning("folders: the session list failed: {Message}", error.Message);
            return null;
        }
    }

    /// <summary>
    ///     Sessions of the tray's daemon that no mapping owns (an earlier run's, a mapping removed meanwhile, an earlier
    ///     mapping of a folder mapped again: the name alone does not tell, the copy does): ended by their ids.
    /// </summary>
    private void EndStrays(IReadOnlyList<MutagenSession> sessions, IReadOnlyList<FolderWorker> workers)
    {
        foreach (var stray in sessions.Where(session => !workers.Any(worker => worker.Owns(session))))
        {
            try
            {
                _context.Host.Cli?.Terminate(stray.Identifier.Length > 0 ? stray.Identifier : stray.Name);
                _context.Logger.LogInformation("folders: ended session {Session} ({Id}): no mapping has it", stray.Name,
                    stray.Identifier);
            }
            catch (MutagenException error)
            {
                _context.Logger.LogWarning("folders: session {Session} could not be ended: {Message}", stray.Name,
                    error.Message);
            }
        }
    }

    private static IReadOnlyList<FolderState> Ordered(IEnumerable<FolderWorker> workers)
    {
        return workers.Select(worker => worker.State())
            .OrderBy(state => state.MachineId, StringComparer.Ordinal)
            .ThenBy(state => state.LocalFolder, StringComparer.Ordinal).ToList();
    }

    private void Publish(IReadOnlyList<FolderState> states)
    {
        lock (_gate)
        {
            if (_published.SequenceEqual(states)) return;

            _published = states;
        }

        Changed?.Invoke(this, new FoldersChange(states));
    }

    private async Task EndQuietlyAsync(FolderWorker worker)
    {
        Interlocked.Increment(ref _ending);
        try
        {
            await worker.EndAsync(false).ConfigureAwait(false);
            if (_context.Git(false) is { } git)
                TryDropRefs(new Core.Services.FolderSync.Git.GitRepository(worker.Key.LocalFolder, git), worker.Key.MachineId);
            _context.Logger.LogInformation("folders: mapping of {Folder} to {Machine} ended", worker.Key.LocalFolder,
                worker.Key.MachineId);
        }
        catch (Exception error) when (error is MutagenException or IOException)
        {
            _context.Logger.LogWarning("folders: ending the mapping of {Folder}: {Message}", worker.Key.LocalFolder,
                error.Message);
        }
        finally
        {
            Interlocked.Decrement(ref _ending);
            Wake();
        }
    }

    /// <summary>A scan's sessions: a server's whose turn just ended (working, then not) nudge their folder's mapping.</summary>
    public void ObserveSessions(IReadOnlyList<ActiveSession> sessions)
    {
        foreach (var (machineId, folder) in _turns.Ended(sessions)) TurnEnded(machineId, folder);
    }
}
