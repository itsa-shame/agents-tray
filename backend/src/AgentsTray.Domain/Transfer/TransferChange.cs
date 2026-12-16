using AgentsTray.Domain.Accounts;

namespace AgentsTray.Domain.Transfer;

/// <summary>
///     One entry a transfer writes into the target folder: a skill, a rule, an MCP server or the instructions, by its
///     name there, from one of the sources.
/// </summary>
/// <param name="Name">The skill's or rule's name, the server's name; empty for the instructions.</param>
/// <param name="Change">Added, or replacing the target's entry of that name; skipped entries are <see cref="Skipped" />.</param>
/// <param name="SourceId">The subscription it comes from.</param>
public sealed record TransferChange(TransferKind Kind, string Name, SyncChangeKind Change, string SourceId)
{
    /// <summary>Not written: the notes say why (shadowed by an earlier source, not supported by the target).</summary>
    public bool Skipped { get; init; }

    public IReadOnlyList<TransferNote> Notes { get; init; } = [];

    public bool Equals(TransferChange? other)
    {
        return other is not null && Kind == other.Kind && Name == other.Name && Change == other.Change &&
               SourceId == other.SourceId && Skipped == other.Skipped && Notes.SequenceEqual(other.Notes);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, Name, Change, SourceId, Skipped, Notes.Count);
    }
}
