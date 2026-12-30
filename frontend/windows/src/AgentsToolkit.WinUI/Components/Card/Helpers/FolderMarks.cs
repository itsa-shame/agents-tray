using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Card.Helpers;

/// <summary>
///     A server's session row says when its folder's synchronization is not in step (docs/protocol/types.md, FolderState):
///     the mapping whose copy is the session's folder; paused first, then a problem, conflicts, then what it is doing.
///     A branch that moved on both sides counts with the conflicts (it is resolved the same way, R7). In step or syncing
///     says nothing. The same rules in the three clients.
/// </summary>
public static class FolderMarks
{
    /// <summary>The mapping of the session's folder (a server's session only); null when there is none.</summary>
    public static FolderState? MappingOf(IReadOnlyList<FolderState> folders, ActiveSession session)
    {
        return session.MachineId is null
            ? null
            : folders.FirstOrDefault(folder => folder.MachineId == session.MachineId && folder.ServerFolder == session.Cwd);
    }

    /// <summary>The mark's text; null for none.</summary>
    public static string? Text(FolderState? folder, Texts texts)
    {
        if (folder is null) return null;
        if (folder.Activity == FolderActivity.Paused) return texts.FilesPaused;
        if (folder.Problems.Any(problem => !IsDiverged(problem))) return texts.FilesProblem;
        if (NeedsResolving(folder)) return texts.FilesConflicts;

        return folder.Activity switch
        {
            FolderActivity.Preparing => texts.FilesPreparing,
            FolderActivity.FirstPass => texts.FilesFirstPass,
            FolderActivity.Stopped => texts.FilesStopped,
            _ => null
        };
    }

    /// <summary>The folder has conflicts or a branch that moved on both sides: something for the user to resolve.</summary>
    public static bool NeedsResolving(FolderState? folder)
    {
        return folder is not null && (folder.Conflicts.Count > 0 || folder.Problems.Any(IsDiverged));
    }

    /// <summary>How many things to resolve: the conflicts and the branches that moved on both sides.</summary>
    public static int ToResolve(FolderState folder)
    {
        return folder.Conflicts.Count + folder.Problems.Count(IsDiverged);
    }

    /// <summary>A branch or tag that moved on both sides: resolved like a conflict, not a problem of the synchronization.</summary>
    public static bool IsDiverged(FolderProblem problem)
    {
        return problem.Kind == FolderProblemKind.Diverged;
    }
}
