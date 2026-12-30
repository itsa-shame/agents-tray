using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Helpers;

/// <summary>A session's part of a <see cref="FolderState" />.</summary>
public sealed record SyncView(
    FolderActivity Activity,
    FolderProgress? Progress,
    IReadOnlyList<FolderConflict> Conflicts,
    IReadOnlyList<FolderProblem> Problems);
