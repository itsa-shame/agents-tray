namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     A path the two sides changed in different ways: both are kept as they are until it is resolved
///     (<c>folders.resolve</c>: one side's version kept, the other's moved aside).
/// </summary>
/// <param name="Path">Relative to the folder, with <c>/</c> between its parts.</param>
public sealed record FolderConflict(string Path, FolderConflictKind Kind, FolderSide Local, FolderSide Server);
