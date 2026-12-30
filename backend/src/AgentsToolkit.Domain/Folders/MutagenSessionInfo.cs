namespace AgentsToolkit.Domain.Folders;

/// <summary>One of the daemon's sessions in Mutagen's own words, with the mapping it keeps in step.</summary>
/// <param name="Name">The session's name.</param>
/// <param name="Identifier">Mutagen's id of it (<c>sync_…</c>).</param>
/// <param name="Status">Its status as Mutagen names it (<c>watching</c>, <c>scanning</c>, <c>staging-beta</c>…).</param>
public sealed record MutagenSessionInfo(string Name, string Identifier, string Status)
{
    /// <summary>The mapping's machine; null for a session no mapping owns (it is ended at the next round).</summary>
    public string? MachineId { get; init; }

    /// <summary>The mapping's folder on this computer; null for a session no mapping owns.</summary>
    public string? LocalFolder { get; init; }

    public bool Paused { get; init; }

    /// <summary>Whether Mutagen's side on the server is connected.</summary>
    public bool ServerConnected { get; init; }

    /// <summary>The synchronization cycles that ended well since the session was made.</summary>
    public long SuccessfulCycles { get; init; }

    public int Conflicts { get; init; }

    /// <summary>The files this computer's side counted at its last scan, and their bytes.</summary>
    public long LocalFiles { get; init; }

    public long LocalBytes { get; init; }

    /// <summary>The files the server's side counted at its last scan, and their bytes.</summary>
    public long ServerFiles { get; init; }

    public long ServerBytes { get; init; }

    /// <summary>The last error Mutagen reports for the session; null when none.</summary>
    public string? LastError { get; init; }
}
