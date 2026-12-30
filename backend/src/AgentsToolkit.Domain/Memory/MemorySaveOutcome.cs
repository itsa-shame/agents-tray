namespace AgentsToolkit.Domain.Memory;

/// <summary>What became of a page's edited text (<c>memory.savePage</c>).</summary>
public enum MemorySaveOutcome
{
    /// <summary>The page has the text now, as a new version.</summary>
    Saved,

    /// <summary>The page was changed or removed since it was read: nothing was written.</summary>
    Conflict
}
