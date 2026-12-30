namespace AgentsToolkit.Domain.Memory;

public enum MemoryDiffLineKind
{
    /// <summary>The same in both versions, shown around a change.</summary>
    Context,

    Added,

    Removed,

    /// <summary>Unchanged lines left out between two changes; it has no text.</summary>
    Gap
}
