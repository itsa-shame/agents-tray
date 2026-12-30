namespace AgentsToolkit.Domain.Folders;

/// <summary>What <c>folders.map</c> came to (a closed hierarchy, with <c>kind</c> on the wire).</summary>
public abstract record FolderMapOutcome
{
    /// <summary>Asked without answers: what the mapping would do. Nothing was stored or run.</summary>
    public sealed record Review(FolderReview Folder) : FolderMapOutcome;

    /// <summary>The mapping is stored (or was already): its state now; the first pass goes on in the background.</summary>
    public sealed record Mapped(FolderState Folder) : FolderMapOutcome;

    /// <summary>No mapping was made, and nothing was changed.</summary>
    /// <param name="Detail">The raw text behind it (the pattern, git's message); never prose.</param>
    public sealed record Refused(FolderRefusal Reason, string Detail) : FolderMapOutcome;
}
