namespace AgentsToolkit.Domain.Memory;

/// <summary>Who wrote a version of a page of the shared memory, as far as it is known.</summary>
public enum MemoryWriterKind
{
    /// <summary>
    ///     Nobody recorded it: the store keeps no author for what is written with its own token, and the write was made
    ///     before the tray kept its record of them, or past it (the store's own program).
    /// </summary>
    Unknown,

    /// <summary>An agent, by itself or asked in its session.</summary>
    Agent,

    /// <summary>The tray's import of the agents' own notes.</summary>
    Import,

    /// <summary>The user, in the tray's memory browser.</summary>
    User,

    /// <summary>The store itself: its upkeep (the lint report).</summary>
    Store
}
