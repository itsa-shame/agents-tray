namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     A repository's refs as the exchange compares them: <c>HEAD</c>, <c>refs/heads/*</c>, <c>refs/tags/*</c> → an
///     object id, or for a <c>HEAD</c> on a branch <c>ref:&lt;branch&gt;</c>. A <c>HEAD</c> on a branch with no commit
///     yet is left out.
/// </summary>
public sealed record CopyRefs(IReadOnlyDictionary<string, string> Refs)
{
    /// <summary>What is open there (<c>rebase-merge</c>, <c>MERGE_HEAD</c>…): the exchange waits; null when nothing is.</summary>
    public string? Busy { get; init; }

    public const string Head = "HEAD";

    /// <summary>The prefix of a symbolic <c>HEAD</c>'s value.</summary>
    public const string SymbolicPrefix = "ref:";

    public bool Equals(CopyRefs? other)
    {
        return other is not null && Busy == other.Busy && Refs.Count == other.Refs.Count &&
               Refs.All(entry => other.Refs.TryGetValue(entry.Key, out var value) && value == entry.Value);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Busy, Refs.Count);
    }
}
