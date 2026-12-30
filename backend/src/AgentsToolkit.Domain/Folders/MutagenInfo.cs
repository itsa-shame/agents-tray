namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     Mutagen as this computer has it (<c>folders.mutagen</c>): the tool the folder mappings' files are kept in step
///     with. The tray downloads its pinned version on first use and runs its daemon in its own data folder, apart from
///     any Mutagen of the user's.
/// </summary>
/// <param name="Version">The version the tray uses.</param>
public sealed record MutagenInfo(string Version)
{
    /// <summary>Whether that version is downloaded and unpacked here.</summary>
    public bool Installed { get; init; }

    /// <summary>Where its program is (or will be).</summary>
    public string Executable { get; init; } = "";

    /// <summary>Its data folder: the daemon's lock and channel, the sessions, what a side receives.</summary>
    public string DataFolder { get; init; } = "";

    /// <summary>Whether the tray's daemon runs now (it runs while a mapping exists).</summary>
    public bool DaemonRunning { get; init; }

    /// <summary>The daemon's sessions as Mutagen itself lists them; empty without a daemon.</summary>
    public IReadOnlyList<MutagenSessionInfo> Sessions { get; init; } = [];

    /// <summary>Why the sessions could not be read; null when they were, or no daemon runs.</summary>
    public string? Error { get; init; }

    public bool Equals(MutagenInfo? other)
    {
        return other is not null && Version == other.Version && Installed == other.Installed &&
               Executable == other.Executable && DataFolder == other.DataFolder &&
               DaemonRunning == other.DaemonRunning && Error == other.Error && Sessions.SequenceEqual(other.Sessions);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Version, Installed, DaemonRunning, Sessions.Count);
    }
}
