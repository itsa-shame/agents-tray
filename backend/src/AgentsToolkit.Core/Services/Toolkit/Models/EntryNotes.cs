using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>What a folder would make of one entry of the set, for a preview.</summary>
/// <param name="NotHere">Why the folder would not hold it; null when it would.</param>
/// <param name="Notes">What its agent would not honour of it (settings only another agent reads, a scope it loses).</param>
public sealed record EntryNotes(ToolkitKey Key, NotHereReason? NotHere, IReadOnlyList<ToolkitNote> Notes);
