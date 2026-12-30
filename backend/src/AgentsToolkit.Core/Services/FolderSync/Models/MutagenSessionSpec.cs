namespace AgentsToolkit.Core.Services.FolderSync.Models;

/// <summary>What a new session is made with.</summary>
/// <param name="Name">The session's name (<see cref="Mutagen.SessionNames" />).</param>
/// <param name="Local">This computer's folder (alpha).</param>
/// <param name="Host">The server's Host name in the tray's SSH configuration.</param>
/// <param name="Remote">The copy's full path on the server (beta).</param>
/// <param name="Ignores">Every pattern, in order (<see cref="Domain.Folders.FolderIgnores.Effective" />).</param>
public sealed record MutagenSessionSpec(
    string Name,
    IReadOnlyDictionary<string, string> Labels,
    string Local,
    string Host,
    string Remote,
    IReadOnlyList<string> Ignores);
