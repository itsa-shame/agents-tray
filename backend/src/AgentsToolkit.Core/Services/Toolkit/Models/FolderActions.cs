namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>What a pass asks of one folder: entries to hold as the set has them, entries to take out.</summary>
public sealed record FolderActions(IReadOnlyList<ToolkitItem> Writes, IReadOnlyList<ToolkitKey> Removes)
{
    /// <summary>
    ///     The entries the toolkit itself put there, for a folder that only receives: replaced or removed without a backup,
    ///     which would keep a key on the server after it was taken back.
    /// </summary>
    public IReadOnlyCollection<ToolkitKey> Own { get; init; } = [];

    public bool IsEmpty => Writes.Count == 0 && Removes.Count == 0;
}
