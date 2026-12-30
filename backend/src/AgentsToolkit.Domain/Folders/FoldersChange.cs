namespace AgentsToolkit.Domain.Folders;

/// <summary>The mappings changed (<c>folders.changed</c>): every mapping as <c>folders.list</c> gives it now.</summary>
public sealed record FoldersChange(IReadOnlyList<FolderState> Folders);
