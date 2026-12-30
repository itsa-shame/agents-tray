using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     What one history exchange left: the base to store, its problems (diverged refs, an open operation), and which
///     side's history it brought to the other (null: no ref moved).
/// </summary>
internal sealed record ExchangeResult(IReadOnlyDictionary<string, string> Exchanged, IReadOnlyList<FolderProblem> Problems,
    FolderSource? Source)
{
    /// <summary>Whether a ref moved on either side.</summary>
    public bool Moved => Source is not null;

    public static ExchangeResult Waiting(IReadOnlyDictionary<string, string> exchanged, string detail)
    {
        return new ExchangeResult(exchanged, [new FolderProblem(FolderProblemKind.HistoryWaits, detail)], null);
    }
}
