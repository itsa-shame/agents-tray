using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.FolderSync.Helpers;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Folders;

/// <summary>What <c>folders.*</c> and a launch on a server ask of the mappings (docs/protocol/methods.md, Folders).</summary>
internal sealed partial class FolderSync
{
    /// <summary>The longest a launch waits for a first pass (a large folder's; the clients show its progress meanwhile).</summary>
    private static readonly TimeSpan FirstPassLimit = TimeSpan.FromMinutes(30);

    public async Task<FolderMapping?> ReadyAsync(string machineId, string localFolder, CancellationToken cancel)
    {
        var key = new FolderMappingKey(machineId, localFolder);
        var deadline = _context.Time.GetUtcNow() + FirstPassLimit;
        while (true)
        {
            var worker = Worker(key);
            if (worker is null) return null;

            if (worker.Ready) return worker.Mapping;
            if (worker.Blocking is { } problem)
                throw new BackendException(BackendErrorCode.Failed, $"The folder cannot be synchronized: {problem.Detail}");
            if (!_context.Connected(machineId)) _context.Router.Connected(machineId);
            if (_context.Time.GetUtcNow() > deadline)
                throw new BackendException(BackendErrorCode.Failed, "The folder's first pass did not end in time.");

            await Task.Delay(TimeSpan.FromMilliseconds(250), cancel).ConfigureAwait(false);
        }
    }

    public async Task<bool> DropUnfinishedAsync(string machineId, string localFolder)
    {
        var worker = Worker(new FolderMappingKey(machineId, LocalFolder(localFolder)));
        if (worker is null || worker.Ready) return false;

        await UnmapAsync(machineId, localFolder, false, CancellationToken.None).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    ///     Mutagen as this computer has it now: nothing is started for the answer, so before a first mapping it is
    ///     neither installed nor running.
    /// </summary>
    public MutagenInfo Mutagen()
    {
        List<FolderWorker> workers;
        lock (_gate)
        {
            workers = [.. _workers.Values];
        }

        return _context.Host.Info(session => workers.FirstOrDefault(worker => worker.Owns(session))?.Key);
    }

    public Task<FolderReview> ReviewAsync(string machineId, string localFolder, CancellationToken cancel)
    {
        return Task.Run(() => FolderReviews.Of(machineId, localFolder, _context.Git(false)), cancel);
    }

    public async Task<FolderMapOutcome> MapAsync(string machineId, string folder, FolderAnswers? answers,
        CancellationToken cancel)
    {
        var local = LocalFolder(folder);
        if (!Directory.Exists(local)) return new FolderMapOutcome.Refused(FolderRefusal.FolderMissing, local);
        if (Worker(new FolderMappingKey(machineId, local)) is { } existing)
            return new FolderMapOutcome.Mapped(existing.State());

        var server = _context.Router.Server(machineId);
        var review = await ReviewAsync(machineId, local, cancel).ConfigureAwait(false);
        if (answers is null) return new FolderMapOutcome.Review(review);
        if (answers.Ignores.FirstOrDefault(pattern => !FolderIgnores.IsValid(pattern)) is { } invalid)
            return new FolderMapOutcome.Refused(FolderRefusal.InvalidIgnore, invalid);
        if (await LineEndingsAsync(review, answers, local, cancel).ConfigureAwait(false) is { } refused) return refused;

        // A copy of its own: an earlier mapping's session of this folder can never meet this one's copy.
        var name = ServerFolders.NewName(local);
        var setup = new CopySetup(false, answers.LineEndings);
        var serverFolder = await server.Copies.PrepareAsync(name, setup).ConfigureAwait(false);
        var mapping = new FolderMapping(machineId, local, serverFolder)
        {
            Ignores = answers.Ignores,
            LineEndings = review.Crlf is null ? LineEndingChoice.None : answers.LineEndings
        };
        _context.State.ChangeConfig(config => config with { FolderMappings = config.FolderMappings.With(mapping) }, false);
        _context.Logger.LogInformation("folders: {Folder} mapped to {Machine}:{Copy}", local, machineId, serverFolder);
        Reconcile();
        return new FolderMapOutcome.Mapped(Worker(mapping.Key)?.State() ?? new FolderState(machineId, local, serverFolder,
            FolderActivity.Preparing));
    }

    public async Task UnmapAsync(string machineId, string folder, bool deleteCopy, CancellationToken cancel)
    {
        var key = new FolderMappingKey(machineId, LocalFolder(folder));
        var worker = Worker(key) ?? throw NoMapping(key);
        var server = deleteCopy ? _context.Router.Server(machineId) : null;
        _context.State.ChangeConfig(config => config with { FolderMappings = config.FolderMappings.Without(key) }, false);
        _context.Marks.Forget(key);
        lock (_gate)
        {
            _workers.Remove(key);
        }

        var ended = await worker.EndAsync(_context.Connected(machineId)).ConfigureAwait(false);
        if (_context.Git(false) is { } git)
            await Task.Run(() => TryDropRefs(new GitRepository(key.LocalFolder, git), machineId), cancel).ConfigureAwait(false);
        if (server is not null && !ended)
        {
            // A session still at work would carry the copy's deletion here.
            _context.Logger.LogWarning("folders: {Folder} unmapped from {Machine}; the copy was kept: its session did not end",
                key.LocalFolder, machineId);
            Wake();
            throw new BackendException(BackendErrorCode.Failed,
                $"The copy {worker.Mapping.ServerFolder} was kept: its synchronization did not end, and deleting the copy could have deleted the files here.");
        }

        if (server is not null) await server.Copies.RemoveAsync(worker.CopyName).ConfigureAwait(false);
        _context.Logger.LogInformation("folders: {Folder} unmapped from {Machine} (copy {Fate})", key.LocalFolder, machineId,
            deleteCopy ? "deleted" : "kept");
        Wake();
    }

    public async Task<FolderState> SetIgnoresAsync(string machineId, string folder, IReadOnlyList<string> ignores,
        CancellationToken cancel)
    {
        var key = new FolderMappingKey(machineId, LocalFolder(folder));
        var worker = Worker(key) ?? throw NoMapping(key);
        if (ignores.FirstOrDefault(pattern => !FolderIgnores.IsValid(pattern)) is { } invalid)
            throw new BackendException(BackendErrorCode.InvalidArgument, $"Not a pattern the synchronization reads: {invalid}");

        _context.Save(key, stored => stored with { Ignores = ignores });
        await worker.RunAfterAsync(worker.RecreateSessionAsync).WaitAsync(cancel).ConfigureAwait(false);
        Wake();
        return worker.State();
    }

    public async Task<FolderState> ResolveAsync(string machineId, string folder, FolderResolution resolution,
        CancellationToken cancel)
    {
        var key = new FolderMappingKey(machineId, LocalFolder(folder));
        var worker = Worker(key) ?? throw NoMapping(key);
        var state = worker.State();
        if (resolution.Path is { } path)
            await ResolvePathAsync(worker, state, path, resolution.Keep, cancel).ConfigureAwait(false);
        else if (resolution.Ref is { } name && state.Problems.Any(p => p.Kind == FolderProblemKind.Diverged && p.Ref == name))
            await worker.RunAfterAsync(() => worker.ResolveRefAsync(name, resolution.Keep)).WaitAsync(cancel).ConfigureAwait(false);
        else
            throw new BackendException(BackendErrorCode.InvalidArgument, "The mapping reports no such conflict.");

        worker.Nudge();
        Wake();
        return worker.State();
    }

    public async Task<FolderState> ExchangeAsync(string machineId, string folder, CancellationToken cancel)
    {
        var worker = Worker(new FolderMappingKey(machineId, LocalFolder(folder))) ?? throw NoMapping(new FolderMappingKey(machineId, folder));
        _context.Router.Connected(machineId);
        await worker.RunAfterAsync(worker.ExchangeNowAsync).WaitAsync(cancel).ConfigureAwait(false);
        Wake();
        return worker.State();
    }

    /// <summary>A file conflict: the losing side's path moved aside on its own machine, then a flush carries the kept one over.</summary>
    private async Task ResolvePathAsync(FolderWorker worker, FolderState state, string path, FolderKeep keep,
        CancellationToken cancel)
    {
        if (!SetAside.IsInside(path) || state.Conflicts.All(conflict => conflict.Path != path))
            throw new BackendException(BackendErrorCode.InvalidArgument, $"The mapping reports no conflict at {path}.");

        var mapping = worker.Mapping;
        string moved;
        if (keep == FolderKeep.Local)
        {
            var server = _context.Router.Server(mapping.MachineId);
            moved = await server.Copies.SetAsideAsync(worker.CopyName, path).ConfigureAwait(false);
        }
        else
        {
            moved = await Task.Run(() => SetAside.Move(mapping.LocalFolder, path, _context.AsideOf(mapping),
                _context.Time.GetUtcNow()), cancel).ConfigureAwait(false);
        }

        _context.Logger.LogInformation("folders: conflict at {Path} kept {Keep}; the other side's went to {Moved}", path,
            keep, moved);
        await Task.Run(() => worker.TryFlush(), cancel).ConfigureAwait(false);
    }

    /// <summary>Decision 19's answer: the switch to LF made here (refused with uncommitted changes), or the answer checked.</summary>
    private async Task<FolderMapOutcome.Refused?> LineEndingsAsync(FolderReview review, FolderAnswers answers, string local,
        CancellationToken cancel)
    {
        if (review.Crlf is null) return null;
        if (answers.LineEndings == LineEndingChoice.None)
            return new FolderMapOutcome.Refused(FolderRefusal.LineEndingsNeeded, $"{review.Crlf.Files} files have CRLF endings");
        if (answers.LineEndings != LineEndingChoice.Lf || _context.Git(false) is not { } git) return null;

        try
        {
            var refused = await Task.Run(() => new GitLineEndings(new GitRepository(local, git), git).SwitchToLf(), cancel)
                .ConfigureAwait(false);
            return refused is null ? null : new FolderMapOutcome.Refused(FolderRefusal.UncommittedChanges, refused);
        }
        catch (GitException error)
        {
            return new FolderMapOutcome.Refused(FolderRefusal.GitFailed, error.Message);
        }
    }

    private void TryDropRefs(GitRepository repository, string machineId)
    {
        try
        {
            repository.DeleteRefs($"refs/agents-tray/{machineId}/");
        }
        catch (GitException error)
        {
            _context.Logger.LogWarning("folders: the tray's refs in {Folder} stay: {Message}", repository.Folder, error.Message);
        }
    }

    /// <summary>
    ///     The mapping of the folder: by the path as stored, else by its real path, so another spelling of the same folder
    ///     (through a link, another case where the file system ignores it) finds it rather than making a second mapping
    ///     and a second copy of it.
    /// </summary>
    private FolderWorker? Worker(FolderMappingKey key)
    {
        List<FolderWorker> mine;
        lock (_gate)
        {
            if (_workers.GetValueOrDefault(key) is { } exact) return exact;

            mine = _workers.Values.Where(worker => worker.Key.MachineId == key.MachineId).ToList();
        }

        return mine.FirstOrDefault(worker => RealPath.Same(worker.Key.LocalFolder, key.LocalFolder, _context.Os));
    }

    private static BackendException NoMapping(FolderMappingKey key)
    {
        return new BackendException(BackendErrorCode.InvalidArgument,
            $"{key.LocalFolder} has no copy on the server \"{key.MachineId}\".");
    }

    /// <summary>A folder as mappings key it: a full path without a separator at its end.</summary>
    private static string LocalFolder(string folder)
    {
        var trimmed = Path.TrimEndingDirectorySeparator(folder);
        return trimmed.Length == 0 ? folder : trimmed;
    }
}
