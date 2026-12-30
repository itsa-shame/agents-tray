namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     What a new mapping would do, for the user to confirm before the first pass (<c>folders.map</c> without answers):
///     what stays on each side, and the line-ending question when there is one.
/// </summary>
public sealed record FolderReview(string MachineId, string LocalFolder, bool Repository)
{
    /// <summary>
    ///     Git's ignore rules as the synchronization's patterns, then exceptions for the files git tracks although a rule
    ///     matches them (not edited; empty for a folder without git).
    /// </summary>
    public IReadOnlyList<string> GitIgnores { get; init; } = [];

    /// <summary>The proposed own patterns: none for a repository, the default list for a folder without git.</summary>
    public IReadOnlyList<string> Ignores { get; init; } = [];

    /// <summary>The paths git ignores in the folder now (folders end with <c>/</c>), at most <see cref="MaxIgnoredNow" />.</summary>
    public IReadOnlyList<string> IgnoredNow { get; init; } = [];

    /// <summary>The working tree has CRLF endings git converts: the answer must say what to do (decision 19).</summary>
    public CrlfFacts? Crlf { get; init; }

    public const int MaxIgnoredNow = 200;

    public bool Equals(FolderReview? other)
    {
        return other is not null && MachineId == other.MachineId && LocalFolder == other.LocalFolder &&
               Repository == other.Repository && GitIgnores.SequenceEqual(other.GitIgnores) &&
               Ignores.SequenceEqual(other.Ignores) && IgnoredNow.SequenceEqual(other.IgnoredNow) && Crlf == other.Crlf;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(MachineId, LocalFolder, Repository, GitIgnores.Count, Ignores.Count, Crlf);
    }
}
