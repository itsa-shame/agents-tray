namespace AgentsToolkit.Domain.Toolkit;

/// <summary>What a machine's folder did with one asked entry.</summary>
public enum ToolkitApplyResult
{
    /// <summary>It holds the entry as the set has it.</summary>
    Written,

    /// <summary>The entry was taken out, or was not there.</summary>
    Removed,

    /// <summary>It cannot hold the entry (<see cref="ToolkitOutcomeData.NotHere" />).</summary>
    NotHere,

    /// <summary>Reading or writing failed; the next pass tries again.</summary>
    Failed
}
