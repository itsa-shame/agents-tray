namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>A change one side made since the last pass: the entry before (null: none) and after (null: deleted).</summary>
public sealed record MutagenChange(string Path, MutagenEntry? Old, MutagenEntry? New);
