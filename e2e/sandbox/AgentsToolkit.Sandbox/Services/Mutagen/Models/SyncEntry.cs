namespace AgentsToolkit.Sandbox.Services.Mutagen.Models;

/// <summary>One path of a synchronized tree as Mutagen describes it: its kind, a file's content digest, its executable bit.</summary>
public sealed record SyncEntry(string Kind, string? Digest, bool Executable)
{
    public const string File = "file";
    public const string Directory = "directory";
}
