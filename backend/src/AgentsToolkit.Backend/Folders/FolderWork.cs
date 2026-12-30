using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     The worker's pieces of work (docs/remote-agents/PLAN.md, Folders): Mutagen made ready and the session made (git set up
///     in the copy first, for a repository), a history exchange (after a flush; git's ignore rules read again, and the
///     session made again when they changed), a session made again with other ignores. Each failure becomes the mapping's
///     problem and is tried again; a server that is not connected is waited for.
/// </summary>
internal sealed partial class FolderWorker
{
    private async Task PrepareAsync()
    {
        try
        {
            SetPreparing(FolderPreparation.Download, null);
            await context.Host.EnsureReadyAsync(() => { }, CancellationToken.None).ConfigureAwait(false);
            // First of all: the daemon may just have resumed an earlier mapping's session of this folder.
            if (await EndLeftoversAsync().ConfigureAwait(false)) return;

            SetPreparing(FolderPreparation.Connecting, null);
            await PrepareCopyAsync().ConfigureAwait(false);
            await CreateSessionAsync(true).ConfigureAwait(false);
        }
        catch (MutagenException error)
        {
            Failed(ProblemOf(error), error);
        }
        catch (GitException error)
        {
            Failed(new FolderProblem(FolderProblemKind.History, error.Message), error);
        }
        catch (BackendException error)
        {
            // Not connected or no answer: the next tick, once the server is back.
            Failed(null, error);
        }
        catch (IOException error)
        {
            Failed(new FolderProblem(FolderProblemKind.Session, error.Message), error);
        }
    }

    /// <summary>
    ///     The copy made and, for a repository, git set up in it with this repository's identity and line endings; the rules
    ///     git ignores here read.
    /// </summary>
    private async Task PrepareCopyAsync()
    {
        var current = Mapping;
        var git = context.Git(false);
        var repository = git is not null && new GitRepository(current.LocalFolder, git).IsTopLevel();
        var (name, email) = repository ? new GitRepository(current.LocalFolder, git!).Identity() : (null, null);
        var rules = repository ? new GitIgnores(current.LocalFolder, git!).Rules() : [];
        var setup = new CopySetup(repository, current.LineEndings) { UserName = name, UserEmail = email };
        var folder = await context.Router.Server(current.MachineId).Copies.PrepareAsync(CopyName, setup)
            .ConfigureAwait(false);
        if (folder != current.ServerFolder) context.Save(Key, stored => stored with { ServerFolder = folder });

        lock (_gate)
        {
            _repository = repository;
            _gitRules = rules;
            if (git is null && Directory.Exists(Path.Combine(current.LocalFolder, ".git")))
                _history = [new FolderProblem(FolderProblemKind.GitMissing, "git was not found on this computer")];
        }
    }

    /// <summary>
    ///     Sessions of this mapping's name the mapping does not own (an earlier mapping's of this folder, which the daemon
    ///     resumed) ended by their ids; true when the mapping's own session is there after all (the next tick observes it).
    /// </summary>
    private async Task<bool> EndLeftoversAsync()
    {
        var cli = context.Host.Cli!;
        return await Task.Run(() =>
        {
            var named = Named(cli);
            foreach (var leftover in named.Where(session => !Owns(session)))
            {
                Try(() => cli.Terminate(leftover.Identifier));
                context.Logger.LogInformation("folders: {Folder}: ended session {Id} of an earlier mapping", Key.LocalFolder,
                    leftover.Identifier);
            }

            return named.Any(Owns);
        }).ConfigureAwait(false);
    }

    /// <param name="isNew">A new mapping's session (its first pass is told as a pass), not one made again.</param>
    private async Task CreateSessionAsync(bool isNew)
    {
        var current = Mapping;
        IReadOnlyList<string> rules;
        lock (_gate)
        {
            rules = _gitRules;
            // Before the session exists: a look at the daemon's list may show it before Create returns.
            _newSession = isNew;
        }

        // Mutagen gets the folder's real path: a root reached through a link is not one it watches as a folder.
        var spec = new MutagenSessionSpec(SessionName, SessionNames.Labels(current.MachineId, CopyName),
            RealPath.Of(current.LocalFolder), SshConfigText.HostOf(current.MachineId), current.ServerFolder,
            FolderIgnores.Effective(rules, current.Ignores));
        await Task.Run(() => context.Host.Cli!.Create(spec)).ConfigureAwait(false);
        lock (_gate)
        {
            _setup = null;
            _historyReady = false;
        }

        context.Logger.LogInformation("folders: {Folder} → {Machine}:{Copy} ({Session}, {Count} ignore patterns)",
            current.LocalFolder, current.MachineId, current.ServerFolder, SessionName, spec.Ignores.Count);
    }

    private async Task ExchangeAsync()
    {
        var first = false;
        try
        {
            lock (_gate)
            {
                _nudged = false;
                first = !_historyReady;
            }

            if (_repository is null) await PrepareCopyAsync().ConfigureAwait(false);
            if (_repository == false) return;

            var git = context.Git(true) ?? throw new GitException("git was not found on this computer");
            await Task.Run(() => context.Host.Cli!.Flush(OwnSession)).ConfigureAwait(false);
            await FollowRulesAsync(git).ConfigureAwait(false);
            var result = await new HistoryExchange(git, context.Router, context.Time)
                .RunAsync(Mapping, first, CancellationToken.None).ConfigureAwait(false);
            context.Save(Key, stored => stored with { ExchangedRefs = result.Exchanged });
            if (result.Source is { } side)
                context.Marks.Set(Key,
                    mark => mark with { HistoryMovedAt = context.Time.GetUtcNow(), HistoryMovedFrom = side });
            lock (_gate)
            {
                _history = result.Problems;
                _exchangedAt = context.Time.GetUtcNow();
                _historyReady = true;
            }
        }
        catch (Exception error) when (error is GitException or MutagenException or IOException)
        {
            lock (_gate)
            {
                _history = [new FolderProblem(FolderProblemKind.History, error.Message)];
                _historyReady = true;
            }

            context.Logger.LogWarning("folders: {Folder}: the history exchange failed: {Message}", Key.LocalFolder,
                error.Message);
        }
        catch (BackendException error)
        {
            context.Logger.LogInformation("folders: {Folder}: no exchange now: {Message}", Key.LocalFolder, error.Message);
        }
        finally
        {
            lock (_gate)
            {
                _nextExchange = context.Time.GetUtcNow() + ExchangeEvery;
            }
        }
    }

    /// <summary>Git's rules read again: changed (a <c>.gitignore</c> was edited on either side), the session is made again with them.</summary>
    private async Task FollowRulesAsync(GitRunner git)
    {
        var rules = new GitIgnores(Mapping.LocalFolder, git).Rules();
        bool changed;
        lock (_gate)
        {
            changed = !rules.SequenceEqual(_gitRules);
            _gitRules = rules;
        }

        if (!changed) return;

        context.Logger.LogInformation("folders: {Folder}: git's ignore rules changed; the session is made again", Key.LocalFolder);
        await RecreateSessionAsync().ConfigureAwait(false);
    }

    /// <summary>An exchange now (<c>folders.exchange</c>).</summary>
    public Task ExchangeNowAsync()
    {
        return ExchangeAsync();
    }

    /// <summary>A diverged ref resolved (<see cref="HistoryExchange.ResolveAsync" />); its problem goes.</summary>
    /// <exception cref="GitException">Git failed here.</exception>
    public async Task ResolveRefAsync(string name, FolderKeep keep)
    {
        var git = context.Git(true) ?? throw new GitException("git was not found on this computer");
        var exchanged = await new HistoryExchange(git, context.Router, context.Time)
            .ResolveAsync(Mapping, name, keep, CancellationToken.None).ConfigureAwait(false);
        context.Save(Key, stored => stored with { ExchangedRefs = exchanged });
        // The side kept is where the history now comes from: its ref went to the other side.
        var source = keep == FolderKeep.Local ? FolderSource.Local : FolderSource.Server;
        context.Marks.Set(Key,
            mark => mark with { HistoryMovedAt = context.Time.GetUtcNow(), HistoryMovedFrom = source });
        lock (_gate)
        {
            _history = _history.Where(problem => problem.Ref != name).ToList();
        }
    }

    /// <summary>A flush now (a conflict's resolution carried over); a failure is only logged.</summary>
    public void TryFlush()
    {
        if (context.Host.Cli is { } cli) Try(() => cli.Flush(OwnSession));
    }

    /// <summary>The session made again (new ignores): flushed, ended, made; both sides keep what they have.</summary>
    public async Task RecreateSessionAsync()
    {
        var cli = context.Host.Cli ?? throw new MutagenException(MutagenFailureKind.Daemon, "Mutagen is not running.");
        await Task.Run(() =>
        {
            Try(() => cli.Flush(OwnSession));
            foreach (var session in Named(cli)) cli.Terminate(session.Identifier);
        }).ConfigureAwait(false);
        lock (_gate)
        {
            _session = null;
        }

        await CreateSessionAsync(false).ConfigureAwait(false);
    }

    /// <summary>The own session by its id, as last observed; its name before one was.</summary>
    private string OwnSession
    {
        get
        {
            lock (_gate)
            {
                return _session is { Identifier.Length: > 0 } session ? session.Identifier : SessionName;
            }
        }
    }

    private void SetPreparing(FolderPreparation preparing, FolderProblem? problem)
    {
        lock (_gate)
        {
            _preparing = preparing;
            _setup = problem;
        }
    }

    /// <summary>Remembered as the mapping's problem (none: only waited for) and tried again later.</summary>
    private void Failed(FolderProblem? problem, Exception error)
    {
        lock (_gate)
        {
            _setup = problem;
            _retryAt = context.Time.GetUtcNow() + RetryAfter;
        }

        if (problem is not null)
            context.Logger.LogWarning("folders: {Folder}: {Kind}: {Message}", Key.LocalFolder, problem.Kind, error.Message);
        else
            context.Logger.LogInformation("folders: {Folder}: waiting: {Message}", Key.LocalFolder, error.Message);
    }

    private static FolderProblem ProblemOf(MutagenException error)
    {
        var kind = error.Kind switch
        {
            MutagenFailureKind.Unsupported => FolderProblemKind.Unsupported,
            MutagenFailureKind.Download or MutagenFailureKind.HashMismatch or MutagenFailureKind.Install =>
                FolderProblemKind.Download,
            MutagenFailureKind.Daemon or MutagenFailureKind.ShimMissing => FolderProblemKind.Daemon,
            _ => FolderProblemKind.Session
        };
        return new FolderProblem(kind, error.Message);
    }
}
