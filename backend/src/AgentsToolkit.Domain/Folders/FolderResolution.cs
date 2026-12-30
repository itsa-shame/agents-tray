namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     How one conflict is resolved (<c>folders.resolve</c>): a file conflict by its <see cref="Path" />, or a diverged
///     ref by its <see cref="Ref" /> (exactly one of the two).
/// </summary>
public sealed record FolderResolution(FolderKeep Keep)
{
    /// <summary>A conflict's path (<see cref="FolderConflict.Path" />). The losing side's version is moved aside, never deleted.</summary>
    public string? Path { get; init; }

    /// <summary>
    ///     A diverged ref (<see cref="FolderProblem.Ref" />): the losing side's ref is moved to the winner's value; its own
    ///     value is kept under <c>refs/agents-tray/kept/</c> on that side.
    /// </summary>
    public string? Ref { get; init; }
}
