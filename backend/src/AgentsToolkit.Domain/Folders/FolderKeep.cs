namespace AgentsToolkit.Domain.Folders;

/// <summary>Which side's version a resolution keeps.</summary>
public enum FolderKeep
{
    /// <summary>This computer's: the server's version is moved aside there (or the server's ref moved to this one's).</summary>
    Local,

    /// <summary>The server's: this computer's version is moved aside here (or this computer's ref moved to the server's).</summary>
    Server
}
