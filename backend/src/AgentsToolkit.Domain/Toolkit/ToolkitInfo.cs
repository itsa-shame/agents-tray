namespace AgentsToolkit.Domain.Toolkit;

/// <summary>
///     The shared toolkit as this computer has it (<c>toolkit.info</c>, <c>toolkit.changed</c>;
///     docs/shared-toolkit/PLAN.md): one set of skills, rules, agents and MCP servers kept in step across the connected
///     subscriptions while it is enabled.
/// </summary>
public sealed record ToolkitInfo
{
    /// <summary>The setting: the toolkit is enabled on this computer.</summary>
    public bool Enabled { get; init; }

    /// <summary>A pass is going on.</summary>
    public bool Busy { get; init; }

    /// <summary>The set's entries of each kind, in the kinds' order.</summary>
    public IReadOnlyList<ToolkitCount> Counts { get; init; } = [];

    /// <summary>The connected subscriptions' folders, with what the last pass found of each.</summary>
    public IReadOnlyList<ToolkitFolderInfo> Folders { get; init; } = [];

    /// <summary>What the passes cannot decide alone, until a variant is chosen (<c>toolkit.resolve</c>).</summary>
    public IReadOnlyList<ToolkitConflictInfo> Conflicts { get; init; } = [];

    /// <summary>
    ///     The linked servers, by machine id, whose folders follow another computer's toolkit (K13): the passes here
    ///     leave them out.
    /// </summary>
    public IReadOnlyList<string> Foreign { get; init; } = [];

    /// <summary>When the last pass ended; null before the first.</summary>
    public DateTimeOffset? LastPass { get; init; }

    /// <summary>Why the last pass could not run at all (the toolkit's own files); null when it ran.</summary>
    public string? Error { get; init; }

    /// <summary>
    ///     The id of the newest change in the history (docs/toolkit-history/PLAN.md); null when it has none. A client
    ///     reloads what it shows of the history when this changes.
    /// </summary>
    public string? LastChange { get; init; }
}
