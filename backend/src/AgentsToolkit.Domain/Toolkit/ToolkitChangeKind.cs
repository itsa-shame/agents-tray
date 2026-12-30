namespace AgentsToolkit.Domain.Toolkit;

public enum ToolkitChangeKind
{
    /// <summary>The folder gets an entry it has not got.</summary>
    Added,

    /// <summary>The folder's entry of that name is replaced (a backup is kept).</summary>
    Replaced,

    /// <summary>The folder's entry is taken out (a backup is kept).</summary>
    Removed
}
