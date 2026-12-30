using AgentsToolkit.Core.Services.FolderSync.Helpers;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     One mapping's synchronization: what its session last said, what it is preparing, its history's state; one piece of
///     work at a time (<see cref="FolderWork" />: making the session, an exchange, a new session with other ignores). The
///     <see cref="FolderSync" /> loop feeds it the session list and asks it what to do next.
/// </summary>
internal sealed partial class FolderWorker(FolderContext context, FolderMapping mapping)
{
    public FolderMappingKey Key { get; } = mapping.Key;

    public string SessionName { get; } = SessionNames.For(mapping.MachineId, mapping.LocalFolder);

    /// <summary>The mapping as stored now (its first value when it is gone).</summary>
    public FolderMapping Mapping => context.Mapping(Key) ?? mapping;

    /// <summary>The copy's folder name on the server.</summary>
    public string CopyName => Path.GetFileName(Mapping.ServerFolder);

    /// <summary>
    ///     A session of the daemon is this mapping's: its name and its copy's label. A session of the same name with another
    ///     copy is an earlier mapping's of this folder (each mapping gets a copy of its own): left alone it would resume
    ///     against what it no longer knows, so it is ended.
    /// </summary>
    public bool Owns(MutagenSession session)
    {
        return session.Name == SessionName &&
               session.Labels.TryGetValue(SessionNames.CopyLabel, out var copy) && copy == CopyName;
    }

    /// <summary>The first pass and, for a repository, the first exchange are done: a launch may go on.</summary>
    public bool Ready
    {
        get
        {
            lock (_gate)
            {
                return _session is { SuccessfulCycles: > 0 } && (_repository == false || _historyReady);
            }
        }
    }

    /// <summary>What stops a launch from waiting longer: a problem it cannot outwait; null while it can.</summary>
    public FolderProblem? Blocking
    {
        get
        {
            lock (_gate)
            {
                return _setup is { Kind: FolderProblemKind.Unsupported or FolderProblemKind.Download or FolderProblemKind.Daemon or FolderProblemKind.Session } setup
                    ? setup
                    : _guard is not null
                        ? _guard
                        : _session is not null && SessionStates.Of(_session).Problems.FirstOrDefault(p => p.Kind == FolderProblemKind.Halted) is { } halted
                            ? halted
                            : null;
            }
        }
    }

    private static readonly TimeSpan ExchangeEvery = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(20);

    private readonly Lock _gate = new();
    private bool _connected = context.Connected(mapping.MachineId);
    private long? _firstScanFiles;
    private FolderProblem? _guard;
    private bool _guardPaused;
    private bool _ended;
    private DateTimeOffset? _exchangedAt;
    private IReadOnlyList<string> _gitRules = [];
    private bool _historyReady;
    private IReadOnlyList<FolderProblem> _history = [];
    private DateTimeOffset _nextExchange = DateTimeOffset.MinValue;
    private bool _nudged;
    private FolderPreparation _preparing = FolderPreparation.Connecting;
    private bool? _repository;
    private DateTimeOffset _retryAt = DateTimeOffset.MinValue;
    private bool _newSession;
    private SyncPasses _passes = new();
    private string _passesOf = "";
    private MutagenSession? _session;
    private FolderProblem? _setup;
    private Task _work = Task.CompletedTask;

    /// <summary>The session as the daemon's last list showed it (null: there is none), and whether the server is connected.</summary>
    public void Observe(MutagenSession? session, bool connected)
    {
        FolderSource? source = null;
        lock (_gate)
        {
            _session = session;
            _connected = connected;
            GuardFirstPass(session);
            if (session is not null)
            {
                // A session made again counts its cycles from none: its passes are followed from the start. A new
                // mapping's first pass counts even when it ended before this look.
                if (_passesOf != session.Identifier)
                {
                    _passes = new SyncPasses(_newSession);
                    _newSession = false;
                    _passesOf = session.Identifier;
                }

                source = _passes.Observe(session, context.Host.TakeReceived(session.Identifier));
            }
        }

        if (source is { } side)
            context.Marks.Set(Key, mark => mark with { SyncedAt = context.Time.GetUtcNow(), SyncedFrom = side });
    }

    /// <summary>
    ///     The last line of defence against losing the local folder: until the session's first cycle has ended, the local
    ///     side's files as its first scan counted them are the baseline; a drop to under half of them (5 files at least) or
    ///     to none pauses the session, and the mapping shows why and holds its launch back. A first pass only copies to a
    ///     new copy, so nothing should leave this side while it runs. Call under the gate.
    /// </summary>
    private void GuardFirstPass(MutagenSession? session)
    {
        if (session is null || _guard is not null) return;
        if (session.SuccessfulCycles > 0)
        {
            _firstScanFiles = null;
            return;
        }

        if (!session.Alpha.Scanned) return;

        var files = session.Alpha.Files;
        if (_firstScanFiles is not { } baseline)
        {
            _firstScanFiles = files;
            return;
        }

        var lost = baseline - files;
        if (!FirstPassGuard.Lost(baseline, files)) return;

        _guard = new FolderProblem(FolderProblemKind.Halted,
            $"The local folder lost {lost} of its {baseline} files while the first copy ran: synchronization is paused. " +
            "Check the folder, then unmap it and map it again.");
        context.Logger.LogWarning("folders: {Folder}: {Lost} of {Baseline} local files went during the first pass; session paused",
            Key.LocalFolder, lost, baseline);
    }

    /// <summary>The next piece of work started when one is due and none runs.</summary>
    public void Schedule(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (_ended || !_work.IsCompleted) return;

            if (_guard is not null)
            {
                if (!_guardPaused && _session is { } paused)
                {
                    _guardPaused = true;
                    var identifier = paused.Identifier;
                    _work = Task.Run(() =>
                    {
                        if (context.Host.Cli is { } cli) Try(() => cli.Pause(identifier));
                    });
                }

                return;
            }

            if (!_connected) return;

            if (_session is null)
            {
                if (now >= _retryAt) _work = Task.Run(PrepareAsync);
                return;
            }

            var settled = _session is { SuccessfulCycles: > 0, Status: "watching" };
            if (settled && _repository != false && (!_historyReady || _nudged || now >= _nextExchange))
                _work = Task.Run(ExchangeAsync);
        }
    }

    /// <summary>An agent's turn ended there, or the user asked: flush and exchange at the next tick.</summary>
    public void Nudge()
    {
        lock (_gate)
        {
            _nudged = true;
        }
    }

    /// <summary>The state the clients see.</summary>
    public FolderState State()
    {
        lock (_gate)
        {
            var current = Mapping;
            var mark = context.Marks.Of(Key);
            var problems = new List<FolderProblem>();
            if (_guard is not null) problems.Add(_guard);
            if (_setup is not null) problems.Add(_setup);
            var activity = FolderActivity.Preparing;
            FolderProgress? progress = null;
            IReadOnlyList<FolderConflict> conflicts = [];
            if (_ended) activity = FolderActivity.Stopped;
            else if (_session is null)
            {
                if (context.Host.Download is { } download && _preparing == FolderPreparation.Download)
                    progress = new FolderProgress(0, download.Bytes) { TotalBytes = download.Total };
                if (!_connected) activity = FolderActivity.Paused;
            }
            else
            {
                var view = SessionStates.Of(_session);
                activity = !_connected ? FolderActivity.Paused : view.Activity;
                if (activity is FolderActivity.InStep or FolderActivity.Syncing && _repository != false && !_historyReady)
                    activity = FolderActivity.FirstPass;
                progress = view.Progress;
                conflicts = view.Conflicts;
                problems.AddRange(view.Problems);
                problems.AddRange(_history);
            }

            return new FolderState(current.MachineId, current.LocalFolder, current.ServerFolder, activity)
            {
                Preparing = activity == FolderActivity.Preparing ? _preparing : null,
                Progress = progress,
                Conflicts = conflicts,
                Problems = problems,
                GitIgnores = _gitRules,
                Ignores = current.Ignores,
                LineEndings = current.LineEndings,
                Repository = _repository == true,
                ExchangedAt = _exchangedAt,
                SyncedAt = mark.SyncedAt,
                SyncedFrom = mark.SyncedFrom,
                HistoryMovedAt = mark.HistoryMovedAt,
                HistoryMovedFrom = mark.HistoryMovedFrom
            };
        }
    }

    /// <summary>No more work: the running one waited for, the session ended (after a last flush when asked).</summary>
    /// <returns>No session of this mapping is left; false: one may still be at work.</returns>
    public async Task<bool> EndAsync(bool flush)
    {
        Task running;
        lock (_gate)
        {
            _ended = true;
            running = _work;
        }

        await running.ConfigureAwait(false);
        var cli = context.Host.Cli;
        if (cli is null)
        {
            // The daemon has not run in this process, yet a session of this mapping may be stored in its data folder: it
            // would resume with the next daemon, against a copy it no longer knows. The daemon is started to end it.
            if (!context.Host.IsInstalled) return true;
            try
            {
                await context.Host.EnsureReadyAsync(() => { }, CancellationToken.None).ConfigureAwait(false);
            }
            catch (MutagenException error)
            {
                context.Logger.LogWarning("folders: {Folder}: its session could not be ended (Mutagen did not start): {Message}",
                    Key.LocalFolder, error.Message);
                return false;
            }

            cli = context.Host.Cli;
            if (cli is null) return false;
        }

        return await Task.Run(() =>
        {
            var named = Named(cli);
            if (flush)
                foreach (var own in named.Where(Owns)) Try(() => cli.Flush(own.Identifier));
            foreach (var session in named) Try(() => cli.Terminate(session.Identifier));
            if (named.Count == 0) Try(() => cli.Terminate(SessionName));
            return cli.HasNone(SessionName);
        }).ConfigureAwait(false);
    }

    /// <summary>The daemon's sessions of this mapping's name: its own, and earlier mappings' of this folder.</summary>
    private List<MutagenSession> Named(MutagenCli cli)
    {
        try
        {
            return cli.List().Where(session => session.Name == SessionName).ToList();
        }
        catch (MutagenException error)
        {
            context.Logger.LogWarning("folders: {Folder}: the session list failed: {Message}", Key.LocalFolder, error.Message);
            return [];
        }
    }

    /// <summary>Runs a piece of work after the running one, and waits for it.</summary>
    public Task RunAfterAsync(Func<Task> work)
    {
        lock (_gate)
        {
            var previous = _work;
            var next = previous.ContinueWith(_ => work(), TaskScheduler.Default).Unwrap();
            _work = next;
            return next;
        }
    }

    private void Try(Action action)
    {
        try
        {
            action();
        }
        catch (MutagenException error)
        {
            context.Logger.LogWarning("folders: {Session}: {Message}", SessionName, error.Message);
        }
    }
}
