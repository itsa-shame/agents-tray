namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>An entry of a conflict's change: Mutagen's kind word (<c>file</c>, <c>directory</c>, <c>symlink</c>…).</summary>
public sealed record MutagenEntry(string Kind)
{
    public string? Digest { get; init; }

    public bool Executable { get; init; }
}
