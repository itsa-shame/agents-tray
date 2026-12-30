namespace AgentsToolkit.Domain.Toolkit;

/// <summary>An entry a pass asks a machine's folder to hold, as the toolkit's set has it.</summary>
/// <param name="Key">The entry's <c>kind/name</c>.</param>
/// <param name="Item">Its form, as the toolkit's JSON of an entry, without a text of its own.</param>
/// <param name="Natives">Its own texts by format: a folder of such a format gets that text.</param>
public sealed record ToolkitWriteData(string Key, string Item, IReadOnlyDictionary<string, string> Natives, string NeutralHash);
