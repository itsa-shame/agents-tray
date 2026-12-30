using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.History;

/// <summary>
///     The three states of every ref (decision 17; S5): its value at the last exchange (the base), here, there. Changed on
///     one side: the other moves to it (guarded by the base, a rebase or an amend too); changed on both to the same
///     value: agreed; changed on both differently: diverged, never merged or forced. A ref gone from both sides leaves
///     the base.
/// </summary>
public static class RefExchange
{
    public static ExchangePlan Plan(IReadOnlyDictionary<string, string> exchanged, IReadOnlyDictionary<string, string> local,
        IReadOnlyDictionary<string, string> server)
    {
        var toServer = new List<RefMove>();
        var toLocal = new List<RefMove>();
        var diverged = new List<DivergedRef>();
        var agreed = new Dictionary<string, string>(StringComparer.Ordinal);
        var names = exchanged.Keys.Concat(local.Keys).Concat(server.Keys).Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        foreach (var name in names)
        {
            var before = exchanged.GetValueOrDefault(name);
            var here = local.GetValueOrDefault(name);
            var there = server.GetValueOrDefault(name);
            if (here == there)
            {
                if (here is not null) agreed[name] = here;
            }
            else if (here == before)
            {
                toLocal.Add(new RefMove(name) { From = here, To = there });
                if (there is not null) agreed[name] = there;
            }
            else if (there == before)
            {
                toServer.Add(new RefMove(name) { From = there, To = here });
                if (here is not null) agreed[name] = here;
            }
            else
            {
                diverged.Add(new DivergedRef(name, here, there));
                if (before is not null) agreed[name] = before;
            }
        }

        return new ExchangePlan(HeadLast(toServer), HeadLast(toLocal), diverged, agreed);
    }

    /// <summary>The base after the moves, without those that were refused (their old value had changed meanwhile).</summary>
    public static IReadOnlyDictionary<string, string> Settled(ExchangePlan plan,
        IReadOnlyDictionary<string, string> exchanged, IReadOnlyCollection<string> refused)
    {
        var settled = new Dictionary<string, string>(plan.Base, StringComparer.Ordinal);
        foreach (var name in refused)
        {
            if (exchanged.TryGetValue(name, out var before)) settled[name] = before;
            else settled.Remove(name);
        }

        return settled;
    }

    /// <summary>Branches before <c>HEAD</c>: a <c>HEAD</c> moved to a branch the move makes finds it there.</summary>
    private static IReadOnlyList<RefMove> HeadLast(List<RefMove> moves)
    {
        return moves.OrderBy(move => move.Ref == CopyRefs.Head).ToList();
    }
}
