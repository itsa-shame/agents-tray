namespace AgentsToolkit.Domain.Memory;

/// <summary>A page of the shared memory opened (<c>memory.page</c>): its present text and its versions, newest first.</summary>
/// <param name="Body">The page's Markdown, without the store's frontmatter.</param>
public sealed record MemoryPageText(string Body, IReadOnlyList<MemoryPageVersion> Versions)
{
    /// <summary>The version <paramref name="Body" /> is of: an edit names it, so it never replaces another one.</summary>
    public string VersionId { get; init; } = "";

    /// <summary>Whether the text can be edited: not one of the store's own reports, which it writes anew every day.</summary>
    public bool CanEdit { get; init; }
}
