namespace AgentsToolkit.Domain.Toolkit;

/// <summary>One entry of a machine's folder as it travels to the toolkit's pass (docs/protocol/relay.md, Toolkit).</summary>
/// <param name="Key">The entry's <c>kind/name</c>.</param>
/// <param name="Item">Its form and its own text, as the toolkit's JSON of an entry.</param>
public sealed record ToolkitEntryData(string Key, string Item, string NativeHash, string NeutralHash);
