namespace AgentsToolkit.Core.Services.Toolkit.Models;

public enum ApplyResult
{
    /// <summary>The folder holds the entry as the set has it (written now, or already so).</summary>
    Written,

    /// <summary>The entry was taken out, or was not there.</summary>
    Removed,

    /// <summary>The folder cannot hold it (<see cref="ApplyOutcome.NotHere" />); nothing was written.</summary>
    NotHere,

    /// <summary>Reading or writing failed; the next pass tries again.</summary>
    Failed
}
