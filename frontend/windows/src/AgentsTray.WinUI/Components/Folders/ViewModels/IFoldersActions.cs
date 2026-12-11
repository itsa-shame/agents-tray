using AgentsTray.Domain.Folders;

namespace AgentsTray.WinUI.Components.Folders.ViewModels;

/// <summary>
///     What the folder screens ask of the shell (AgentActions over the backend's <c>folders.*</c>). A failure is told by
///     the shell in a dialog, except where a method returns the error text for the screen to show. UI thread.
/// </summary>
public interface IFoldersActions
{
    /// <summary>Picks a local folder, reviews it in the review window and maps it to the server.</summary>
    Task MapFolderAsync(string machineId);

    /// <summary>After a question (keep the copy or delete it), ends the mapping.</summary>
    Task UnmapAsync(FolderState folder);

    /// <summary>The mapping's own patterns replaced; the error text, or null when they were saved.</summary>
    Task<string?> SetIgnoresAsync(FolderState folder, IReadOnlyList<string> ignores);

    Task ResolveAsync(FolderState folder, FolderResolution resolution);

    /// <summary>The files flushed and the history exchanged now.</summary>
    Task ExchangeAsync(FolderState folder);

    /// <summary>A local folder in the file manager.</summary>
    void OpenFolder(string? folder);
}
