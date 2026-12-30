using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Helpers;

/// <summary>
///     What a Mutagen session says, in the clients' words (docs/protocol/types.md, FolderState): its activity, its
///     progress while it receives, its conflicts with each side's facts, its problems. A session that has not finished a
///     cycle is in its first pass; one that lost its server is paused, whatever it was doing.
/// </summary>
public static class SessionStates
{
    private const string Watching = "watching";
    private const string HaltedPrefix = "halted-";
    private const string ConnectingPrefix = "connecting-";
    private const string Disconnected = "disconnected";

    public static SyncView Of(MutagenSession session)
    {
        var problems = Problems(session).ToList();
        var conflicts = session.Conflicts.Select(Conflict).ToList();
        if (session.Status.StartsWith(HaltedPrefix, StringComparison.Ordinal))
        {
            problems.Insert(0, new FolderProblem(FolderProblemKind.Halted, session.LastError ?? session.Status));
            return new SyncView(FolderActivity.Stopped, null, conflicts, problems);
        }

        if (session.Paused || session.Status.StartsWith(ConnectingPrefix, StringComparison.Ordinal) ||
            session.Status == Disconnected || !session.Beta.Connected)
        {
            if (session.LastError is { Length: > 0 } error)
                problems.Insert(0, new FolderProblem(FolderProblemKind.Connection, error));
            return new SyncView(FolderActivity.Paused, null, conflicts, problems);
        }

        if (session.SuccessfulCycles == 0)
            return new SyncView(FolderActivity.FirstPass, Progress(session), conflicts, problems);

        return session.Status == Watching
            ? new SyncView(FolderActivity.InStep, null, conflicts, problems)
            : new SyncView(FolderActivity.Syncing, Staging(session), conflicts, problems);
    }

    /// <summary>A conflict's shape and each side's facts at its root.</summary>
    public static FolderConflict Conflict(MutagenConflict conflict)
    {
        var alpha = conflict.AlphaChanges.FirstOrDefault(change => change.Path == conflict.Root) ?? conflict.AlphaChanges.FirstOrDefault();
        var beta = conflict.BetaChanges.FirstOrDefault(change => change.Path == conflict.Root) ?? conflict.BetaChanges.FirstOrDefault();
        var local = Side(alpha?.New);
        var server = Side(beta?.New);
        var kind = local.Kind != server.Kind && local.Kind != FolderEntryKind.Missing && server.Kind != FolderEntryKind.Missing
            ? FolderConflictKind.KindsDiffer
            : alpha?.Old is null && beta?.Old is null ? FolderConflictKind.BothCreated
            : local.Kind == FolderEntryKind.File && server.Kind == FolderEntryKind.File ? FolderConflictKind.BothChanged
            : FolderConflictKind.Other;
        return new FolderConflict(conflict.Root, kind, local, server);
    }

    private static FolderSide Side(MutagenEntry? entry)
    {
        if (entry is null) return new FolderSide(FolderEntryKind.Missing);

        var kind = entry.Kind switch
        {
            "file" => FolderEntryKind.File,
            "directory" => FolderEntryKind.Directory,
            "symlink" => FolderEntryKind.Symlink,
            _ => FolderEntryKind.Other
        };
        return new FolderSide(kind) { Digest = kind == FolderEntryKind.File ? entry.Digest : null, Executable = entry.Executable };
    }

    private static IEnumerable<FolderProblem> Problems(MutagenSession session)
    {
        foreach (var side in new[] { session.Alpha, session.Beta })
        {
            foreach (var problem in side.ScanProblems)
                yield return new FolderProblem(FolderProblemKind.Scan, problem.Error) { Path = problem.Path };
            foreach (var problem in side.TransitionProblems)
                yield return new FolderProblem(FolderProblemKind.Transition, problem.Error) { Path = problem.Path };
        }
    }

    /// <summary>The first pass: what the server received of what this computer has (its scan's totals).</summary>
    private static FolderProgress Progress(MutagenSession session)
    {
        var staging = session.Beta.Staging;
        return new FolderProgress(staging?.ReceivedFiles ?? session.Beta.Files, staging?.TotalReceivedSize ?? session.Beta.TotalFileSize)
        {
            TotalFiles = session.Alpha.Scanned ? Math.Max(session.Alpha.Files, staging?.ExpectedFiles ?? 0) : null,
            TotalBytes = session.Alpha.Scanned ? session.Alpha.TotalFileSize : null
        };
    }

    private static FolderProgress? Staging(MutagenSession session)
    {
        var staging = session.Beta.Staging ?? session.Alpha.Staging;
        return staging is null
            ? null
            : new FolderProgress(staging.ReceivedFiles, staging.TotalReceivedSize) { TotalFiles = staging.ExpectedFiles };
    }
}
