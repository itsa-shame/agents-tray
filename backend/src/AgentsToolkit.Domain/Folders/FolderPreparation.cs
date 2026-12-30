namespace AgentsToolkit.Domain.Folders;

/// <summary>What a mapping that is <see cref="FolderActivity.Preparing" /> waits for.</summary>
public enum FolderPreparation
{
    /// <summary>Mutagen is being downloaded (once per tray install; <see cref="FolderState.Progress" /> has the bytes).</summary>
    Download,

    /// <summary>The synchronization session is being made (the first time on a server, Mutagen installs its agent there).</summary>
    Connecting,

    /// <summary>Git is being set up in the copy and the history sent there.</summary>
    History
}
