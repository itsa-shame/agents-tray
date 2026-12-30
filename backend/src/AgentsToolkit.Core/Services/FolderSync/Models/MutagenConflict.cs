namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>A conflict: its root path and each side's changes under it.</summary>
public sealed record MutagenConflict(string Root, IReadOnlyList<MutagenChange> AlphaChanges,
    IReadOnlyList<MutagenChange> BetaChanges);
