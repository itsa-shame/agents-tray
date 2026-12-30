namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>
///     A synchronization session as <c>mutagen sync list --template '{{ json . }}'</c> describes it (the parts the tray
///     reads; docs/remote-agents/measurements/s4-s5-folders.md).
/// </summary>
/// <param name="Status">Mutagen's status word (<c>watching</c>, <c>staging-beta</c>, <c>connecting-beta</c>…).</param>
/// <param name="Alpha">This computer's side.</param>
/// <param name="Beta">The server's side.</param>
public sealed record MutagenSession(string Name, string Status, MutagenEndpoint Alpha, MutagenEndpoint Beta)
{
    public string Identifier { get; init; } = "";

    public bool Paused { get; init; }

    public string? LastError { get; init; }

    public long SuccessfulCycles { get; init; }

    public IReadOnlyDictionary<string, string> Labels { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<MutagenConflict> Conflicts { get; init; } = [];

    /// <summary>The ignore patterns it was made with.</summary>
    public IReadOnlyList<string> Ignores { get; init; } = [];
}
