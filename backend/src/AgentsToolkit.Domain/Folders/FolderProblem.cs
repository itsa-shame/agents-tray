namespace AgentsToolkit.Domain.Folders;

/// <summary>A mapping's problem, typed; the detail is the raw text behind it (Mutagen's or git's), never prose.</summary>
public sealed record FolderProblem(FolderProblemKind Kind, string Detail)
{
    /// <summary>The path a scan or transition problem is about, relative to the folder.</summary>
    public string? Path { get; init; }

    /// <summary>The ref a diverged problem is about (<c>HEAD</c>, <c>refs/heads/main</c>…).</summary>
    public string? Ref { get; init; }

    /// <summary>A diverged ref's value here (an object id, or <c>ref:&lt;name&gt;</c> for a HEAD on a branch); null when it is not there.</summary>
    public string? Local { get; init; }

    /// <summary>A diverged ref's value on the server, as <see cref="Local" />.</summary>
    public string? Server { get; init; }
}
