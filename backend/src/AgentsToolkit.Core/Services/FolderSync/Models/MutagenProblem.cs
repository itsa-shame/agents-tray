namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>A path a side could not read (scan) or write (transition), with Mutagen's error.</summary>
public sealed record MutagenProblem(string Path, string Error);
