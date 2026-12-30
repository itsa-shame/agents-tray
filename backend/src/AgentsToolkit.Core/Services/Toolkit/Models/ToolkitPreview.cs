namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>What a pass would do, nothing written: the first merge's sheet, a subscription joining, a conflict.</summary>
/// <param name="Notes">By folder id: what each folder would make of the entries the plan writes there.</param>
/// <param name="Unread">The folders that could not be read, by id, with why: the plan leaves them out.</param>
/// <param name="Held">By folder id, the entries each folder that was read holds: an entry written there is added or replaced.</param>
public sealed record ToolkitPreview(
    ToolkitPlan Plan,
    IReadOnlyDictionary<string, IReadOnlyList<EntryNotes>> Notes,
    IReadOnlyDictionary<string, string> Unread,
    IReadOnlyDictionary<string, IReadOnlySet<ToolkitKey>> Held);
