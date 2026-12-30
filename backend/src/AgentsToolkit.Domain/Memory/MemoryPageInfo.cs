namespace AgentsToolkit.Domain.Memory;

/// <summary>
///     A page of the shared memory in the browser's list (<c>memory.pages</c>; docs/memory-browser/PLAN.md): where it is,
///     what it is, and who added and last changed it, and when.
/// </summary>
/// <param name="Workspace">The store's workspace; with the project and the path it names the page.</param>
/// <param name="Project">The project; <see cref="MemoryImportGroup.AllProjects" /> for what holds in every project.</param>
/// <param name="Path">The page's path in its project: <c>facts/ports.md</c>.</param>
/// <param name="Kind">The store's kind of the page: <c>fact</c>, <c>rule</c>, <c>session</c>…; empty when it has none.</param>
/// <param name="Added">When its first version was written.</param>
/// <param name="Changed">When its present version was written; <paramref name="Added" /> for a page never changed.</param>
public sealed record MemoryPageInfo(
    string Workspace,
    string Project,
    string Path,
    string Title,
    string Kind,
    DateTimeOffset Added,
    MemoryWriter AddedBy,
    DateTimeOffset Changed,
    MemoryWriter ChangedBy)
{
    /// <summary>How many versions the store keeps of it.</summary>
    public int Versions { get; init; } = 1;

    /// <summary>The text around the first match of a search; null without a search, and for a match elsewhere.</summary>
    public string? Snippet { get; init; }

    /// <summary>Whether both are readings of one page.</summary>
    public bool IsSamePage(MemoryPageInfo other)
    {
        return Workspace == other.Workspace && Project == other.Project && Path == other.Path;
    }
}
