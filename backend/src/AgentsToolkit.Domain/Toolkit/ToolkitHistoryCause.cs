namespace AgentsToolkit.Domain.Toolkit;

/// <summary>What made a change of the shared toolkit's set (docs/toolkit-history/PLAN.md, T2).</summary>
public enum ToolkitHistoryCause
{
    /// <summary>The history began: every entry the set held then.</summary>
    Started,

    /// <summary>An edit, addition or removal in a connected folder, carried to the others.</summary>
    Pass,

    /// <summary>The first merge when the toolkit was turned on.</summary>
    Merge,

    /// <summary>A subscription joined the toolkit that was already on.</summary>
    Join,

    /// <summary>A conflict was settled with the chosen variant.</summary>
    Resolve,

    /// <summary>An entry's older version was put back.</summary>
    Restore,

    /// <summary>A change was undone.</summary>
    Undo,

    /// <summary>The toolkit was turned off; the folders kept what they held.</summary>
    Off
}
