using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Folders;
using AgentsTray.Domain.Sessions;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Card.Helpers;

/// <summary>
///     A server's session row says when its folder's synchronization is not in step (docs/protocol/types.md, FolderState):
///     the mapping whose copy is the session's folder; paused first, then a problem, conflicts, then what it is doing.
///     In step or syncing says nothing. The same rules in the three clients.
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
        if (folder.Problems.Count > 0) return texts.FilesProblem;
        if (folder.Conflicts.Count > 0) return texts.FilesConflicts;

        return folder.Activity switch
        {
            FolderActivity.Preparing => texts.FilesPreparing,
            FolderActivity.FirstPass => texts.FilesFirstPass,
            FolderActivity.Stopped => texts.FilesStopped,
            _ => null
        };
    }

    /// <summary>
    ///     The answers a client without the review's screen gives (R7 – R9 bring it): the proposed own patterns, and for a
    ///     CRLF tree "keep CRLF" (the server's git converts), which changes nothing in the local repository.
    /// </summary>
    public static FolderAnswers DefaultAnswers(FolderReview review)
    {
        return new FolderAnswers(review.Ignores, review.Crlf is null ? LineEndingChoice.None : LineEndingChoice.Crlf);
    }
}
