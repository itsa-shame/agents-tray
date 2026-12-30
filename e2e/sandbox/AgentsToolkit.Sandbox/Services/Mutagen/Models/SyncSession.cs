namespace AgentsToolkit.Sandbox.Services.Mutagen.Models;

/// <summary>
///     A synchronization session of the Mutagen stand-in (<c>&lt;MUTAGEN_DATA_DIRECTORY&gt;/sandbox/&lt;name&gt;.json</c>):
///     what <c>sync create</c> was given (name, labels, the two ends: this computer's folder, the server's host and path,
///     the ignore patterns) and what the daemon's cycles found (status, connection, cycles, the sides' counts, conflicts,
///     the last error), the ancestor of each path kept apart (<c>.ancestor.json</c>).
/// </summary>
public sealed record SyncSession(string Name, string Identifier, string Alpha, string BetaHost, string BetaPath)
{
    public IReadOnlyDictionary<string, string> Labels { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<string> Ignores { get; init; } = [];

    public bool Paused { get; init; }

    public string Status { get; init; } = "connecting-beta";

    public bool BetaConnected { get; init; }

    public long SuccessfulCycles { get; init; }

    public string? LastError { get; init; }

    public long AlphaFiles { get; init; }

    public long AlphaSize { get; init; }

    public long BetaFiles { get; init; }

    public long BetaSize { get; init; }

    public IReadOnlyList<SyncConflict> Conflicts { get; init; } = [];

    /// <summary>The flushes asked for so far; the daemon's cycle after the last one answers them.</summary>
    public long FlushesAsked { get; init; }

    public long FlushesDone { get; init; }
}
