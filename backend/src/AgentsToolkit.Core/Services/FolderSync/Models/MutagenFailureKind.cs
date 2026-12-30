namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>Why Mutagen could not be made ready or did not do what it was asked.</summary>
public enum MutagenFailureKind
{
    /// <summary>No build for this system (see <see cref="Mutagen.MutagenRelease" />).</summary>
    Unsupported,

    /// <summary>The download failed or was cut short (the part kept goes on next time).</summary>
    Download,

    /// <summary>What came is not the pinned archive (its hash differs): it was thrown away.</summary>
    HashMismatch,

    /// <summary>The archive could not be unpacked into the install folder.</summary>
    Install,

    /// <summary>The ssh shim is not where it should be (the install lacks the CLI's <c>mutagen-ssh</c> folder on Windows).</summary>
    ShimMissing,

    /// <summary>The daemon did not start, or does not answer.</summary>
    Daemon,

    /// <summary>A command was refused or failed (Mutagen's error in the message).</summary>
    Command
}
