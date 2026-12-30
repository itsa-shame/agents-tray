namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>
///     What a pass cannot decide alone (docs/shared-toolkit/PLAN.md, U2, U3, K5): an entry with different values, or a
///     value against a removal, until a variant is chosen; or a folder that lost many entries at once. Its entries are
///     not written anywhere meanwhile.
/// </summary>
/// <param name="Id">The entry's key (<c>kind/name</c>), or <c>removed:&lt;folder&gt;</c> for a mass removal.</param>
/// <param name="Keys">The entry, or the entries the folder lost.</param>
public sealed record ToolkitConflict(string Id, IReadOnlyList<ToolkitKey> Keys, IReadOnlyList<ConflictVariant> Variants)
{
    /// <summary>Names the set's own value among a variant's folders.</summary>
    public const string Toolkit = "toolkit";

    private const string RemovedPrefix = "removed:";

    /// <summary>The folder of a mass removal; null for an entry's conflict.</summary>
    public string? RemovedIn => Id.StartsWith(RemovedPrefix, StringComparison.Ordinal) ? Id[RemovedPrefix.Length..] : null;

    public static string MassRemovalId(string folderId)
    {
        return RemovedPrefix + folderId;
    }
}
