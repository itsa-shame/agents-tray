using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     A row of Mutagen's sessions: the folder it keeps in step (or that no folder of the tray has it), the server, its
///     status in Mutagen's own word with what holds it back, the cycles that ended well, and a line of details (its
///     name and id, what each side counted, the last error).
/// </summary>
public sealed record MutagenSessionRow(
    string Name,
    string Folder,
    string Server,
    string Status,
    StateLevel Level,
    string Cycles,
    string Detail)
{
    public string RowId => "mutagen-session:" + Name;
}
