using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>One entry of a recorded change of the set (docs/toolkit-history/PLAN.md, T2).</summary>
/// <param name="Before">The hash of the entry's value before the change; null when it was not in the set.</param>
/// <param name="After">The hash of its value after the change; null when it left the set.</param>
public sealed record HistoryEntry(ToolkitKey Key, ToolkitHistoryChange Change, string? Before, string? After)
{
    /// <summary>The folders the change came from, by id; empty when it came from the user or is not known.</summary>
    public IReadOnlyList<string> Origins { get; init; } = [];
}
