namespace AgentsToolkit.Domain.Toolkit;

/// <summary>What choosing a variant does.</summary>
public enum ToolkitVariantKind
{
    /// <summary>The entry takes this value everywhere.</summary>
    Value,

    /// <summary>The entry is removed everywhere.</summary>
    Removed,

    /// <summary>After a mass removal: the entries are put back into the folder that lost them.</summary>
    Restore
}
