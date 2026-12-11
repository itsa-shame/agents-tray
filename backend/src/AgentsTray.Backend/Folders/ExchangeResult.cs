using AgentsTray.Domain.Folders;

namespace AgentsTray.Backend.Folders;

/// <summary>What one history exchange left: the base to store, its problems (diverged refs, an open operation), whether a ref moved.</summary>
internal sealed record ExchangeResult(IReadOnlyDictionary<string, string> Exchanged, IReadOnlyList<FolderProblem> Problems,
    bool Moved)
{
    public static ExchangeResult Waiting(IReadOnlyDictionary<string, string> exchanged, string detail)
    {
        return new ExchangeResult(exchanged, [new FolderProblem(FolderProblemKind.HistoryWaits, detail)], false);
    }
}
