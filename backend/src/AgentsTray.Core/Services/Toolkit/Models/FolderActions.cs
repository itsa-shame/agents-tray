namespace AgentsTray.Core.Services.Toolkit.Models;

/// <summary>What a pass asks of one folder: entries to hold as the set has them, entries to take out.</summary>
public sealed record FolderActions(IReadOnlyList<ToolkitItem> Writes, IReadOnlyList<ToolkitKey> Removes)
{
    public bool IsEmpty => Writes.Count == 0 && Removes.Count == 0;
}
