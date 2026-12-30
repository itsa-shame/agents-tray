namespace AgentsToolkit.Core.Services.Memory.Models;

/// <summary>What bringing a folder to connected or not did.</summary>
public enum MemoryConnectionOutcome
{
    /// <summary>The folder was as asked already.</summary>
    Unchanged,

    /// <summary>The store's entries were written (new, or in place of an earlier version's).</summary>
    Connected,

    /// <summary>The store's entries were removed.</summary>
    Disconnected,

    /// <summary>
    ///     The folder has an MCP server of the store's name that is not the tray's (a user's own ai-memory): nothing was
    ///     changed, and the folder stays as the user set it.
    /// </summary>
    Foreign
}
