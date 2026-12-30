using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>What a pass did.</summary>
/// <param name="Done">False when nothing was written: a merge that still has conflicts.</param>
/// <param name="Conflicts">The conflicts open after the pass.</param>
/// <param name="Outcomes">By folder id, what each folder did with what it was asked.</param>
/// <param name="Unread">The folders left out, by id, with why: not read, or not reached for their writes.</param>
public sealed record ToolkitPassResult(
    bool Done,
    IReadOnlyList<ToolkitConflict> Conflicts,
    IReadOnlyDictionary<string, IReadOnlyList<ApplyOutcome>> Outcomes,
    IReadOnlyDictionary<string, string> Unread)
{
    /// <summary>The set's entries of each kind after the pass.</summary>
    public IReadOnlyDictionary<ToolkitKind, int> Counts { get; init; } = new Dictionary<ToolkitKind, int>();

    /// <summary>How many entries the folders wrote or removed.</summary>
    public int Changed => Outcomes.Values.Sum(outcomes => outcomes.Count(outcome =>
        outcome.Result is ApplyResult.Written or ApplyResult.Removed));
}
