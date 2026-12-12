using AgentsTray.Domain.Config.Machines;

namespace AgentsTray.Domain.Folders;

/// <summary>
///     A folder mapping as the clients see it (<c>folders.list</c>, <c>folders.changed</c>): where it is, what its
///     synchronization does, its conflicts and problems, and what is not synchronized.
/// </summary>
/// <param name="LocalFolder">The folder on this computer, as the mapping keys it.</param>
/// <param name="ServerFolder">The copy on the server (a full POSIX path).</param>
public sealed record FolderState(string MachineId, string LocalFolder, string ServerFolder, FolderActivity Activity)
{
    /// <summary>What a <see cref="FolderActivity.Preparing" /> mapping waits for.</summary>
    public FolderPreparation? Preparing { get; init; }

    /// <summary>The download's or the pass's progress, while one goes on.</summary>
    public FolderProgress? Progress { get; init; }

    public IReadOnlyList<FolderConflict> Conflicts { get; init; } = [];

    public IReadOnlyList<FolderProblem> Problems { get; init; } = [];

    /// <summary>
    ///     What git ignores in the folder, as the synchronization's patterns (decision 18: git's rules, read again when
    ///     they change, then exceptions for the files git tracks although a rule matches them); empty for a folder
    ///     without git. Not edited: a client shows them.
    /// </summary>
    public IReadOnlyList<string> GitIgnores { get; init; } = [];

    /// <summary>The mapping's own patterns, after git's (additions, and exceptions starting with <c>!</c>).</summary>
    public IReadOnlyList<string> Ignores { get; init; } = [];

    public LineEndingChoice LineEndings { get; init; }

    /// <summary>The folder is a git repository: its history is exchanged with the copy's.</summary>
    public bool Repository { get; init; }

    /// <summary>When the history was last exchanged.</summary>
    public DateTimeOffset? ExchangedAt { get; init; }

    /// <summary>The same mapping (machine and local folder).</summary>
    public bool IsOf(string machineId, string localFolder)
    {
        return MachineId == machineId && LocalFolder == localFolder;
    }

    public bool Equals(FolderState? other)
    {
        return other is not null && MachineId == other.MachineId && LocalFolder == other.LocalFolder &&
               ServerFolder == other.ServerFolder && Activity == other.Activity && Preparing == other.Preparing &&
               Progress == other.Progress && Conflicts.SequenceEqual(other.Conflicts) &&
               Problems.SequenceEqual(other.Problems) && GitIgnores.SequenceEqual(other.GitIgnores) &&
               Ignores.SequenceEqual(other.Ignores) && LineEndings == other.LineEndings &&
               Repository == other.Repository && ExchangedAt == other.ExchangedAt;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(MachineId, LocalFolder, Activity, Conflicts.Count, Problems.Count);
    }
}
