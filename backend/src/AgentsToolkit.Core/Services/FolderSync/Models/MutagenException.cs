namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>Mutagen could not be made ready, or a command of it failed; the message is Mutagen's or the system's text.</summary>
public sealed class MutagenException(MutagenFailureKind kind, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public MutagenFailureKind Kind { get; } = kind;
}
