namespace AgentsToolkit.Domain.Folders;

/// <summary>What became of a set of <see cref="RefMove" />s: the refs moved, and those whose old value had changed meanwhile.</summary>
public sealed record RefMovesOutcome(IReadOnlyList<string> Moved, IReadOnlyList<string> Refused)
{
    public bool Equals(RefMovesOutcome? other)
    {
        return other is not null && Moved.SequenceEqual(other.Moved) && Refused.SequenceEqual(other.Refused);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Moved.Count, Refused.Count);
    }
}
