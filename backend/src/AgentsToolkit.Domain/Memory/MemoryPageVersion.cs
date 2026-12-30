namespace AgentsToolkit.Domain.Memory;

/// <summary>One version of a page of the shared memory: when it was written, by whom, and how long its text is.</summary>
public sealed record MemoryPageVersion(string Id, DateTimeOffset Time, MemoryWriter Writer, int Characters);
