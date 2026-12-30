using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>What a folder did with one asked entry.</summary>
/// <param name="NativeHash">For <see cref="ApplyResult.Written" />: the entry's hash as the folder holds it now.</param>
public sealed record ApplyOutcome(ToolkitKey Key, ApplyResult Result, string? NativeHash = null)
{
    public NotHereReason? NotHere { get; init; }

    /// <summary>For <see cref="ApplyResult.Failed" />: what went wrong, for the log and the page.</summary>
    public string? Error { get; init; }
}
