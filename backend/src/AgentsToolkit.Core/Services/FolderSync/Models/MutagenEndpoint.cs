namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>One side of a session: connected, scanned, what it holds, what it could not read or write, what it receives.</summary>
public sealed record MutagenEndpoint(bool Connected, bool Scanned)
{
    public long Files { get; init; }

    public long TotalFileSize { get; init; }

    public IReadOnlyList<MutagenProblem> ScanProblems { get; init; } = [];

    public IReadOnlyList<MutagenProblem> TransitionProblems { get; init; } = [];

    /// <summary>What this side is receiving now; null when nothing.</summary>
    public MutagenStaging? Staging { get; init; }
}
