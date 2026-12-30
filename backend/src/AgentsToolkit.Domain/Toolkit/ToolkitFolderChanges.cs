namespace AgentsToolkit.Domain.Toolkit;

/// <summary>What a merge would change in one folder, by kind, then by name.</summary>
public sealed record ToolkitFolderChanges(string Folder, IReadOnlyList<ToolkitChange> Changes);
