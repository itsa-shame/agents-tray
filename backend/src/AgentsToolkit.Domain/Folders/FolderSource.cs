namespace AgentsToolkit.Domain.Folders;

/// <summary>Which side of a folder mapping a synchronized change came from.</summary>
public enum FolderSource
{
    /// <summary>This computer's folder.</summary>
    Local,

    /// <summary>The copy on the server.</summary>
    Server,

    /// <summary>Both sides changed in the same pass.</summary>
    Both
}
