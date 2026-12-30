namespace AgentsToolkit.Domain.Config;

/// <summary>A project folder of <see cref="HistoryFolders" />, pinned or hidden; the folder is its key.</summary>
public sealed record HistoryFolder(string Folder, HistoryFolderKind Kind);
