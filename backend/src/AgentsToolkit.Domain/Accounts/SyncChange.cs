namespace AgentsToolkit.Domain.Accounts;

/// <summary>One change a sync makes in the target folder.</summary>
/// <param name="ItemKey">The item it belongs to (<see cref="SeedItem.Key" />).</param>
/// <param name="Path">
///     Where, relative to the folder and with '/' between the parts ("skills/review/SKILL.md"); a value inside a file is
///     named after the file and the value (".claude.json › mcpServers").
/// </param>
public sealed record SyncChange(string ItemKey, string Path, SyncChangeKind Kind);
