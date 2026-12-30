using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Planning;

/// <summary>
///     The guard against a folder that lost many entries at once (docs/shared-toolkit/PLAN.md, K5): more than
///     <see cref="Limit" /> removals taken from one folder in a pass, or every entry of a kind it held (two or more), are
///     not carried to the other folders. They become one conflict, "removed in that folder": remove them everywhere,
///     or put them back there. Until it is settled those entries stay as they are everywhere.
/// </summary>
public static class MassRemovals
{
    public const int Limit = 5;

    public static (IReadOnlyList<KeyDecision> Decisions, IReadOnlyList<ToolkitConflict> Conflicts) Guard(
        IReadOnlyList<KeyDecision> decisions, ToolkitState state, IReadOnlyList<FolderSnapshot> folders,
        IReadOnlyDictionary<string, string> choices)
    {
        var result = decisions.ToList();
        var conflicts = new List<ToolkitConflict>();
        foreach (var folder in folders)
        {
            var removed = result.Where(decision => !decision.IsConflict && decision.Value is null &&
                                                   decision.RemovedBy.Contains(folder.FolderId))
                .Select(decision => decision.Key)
                .ToHashSet();
            if (!IsMass(removed, folder.FolderId, state)) continue;

            var id = ToolkitConflict.MassRemovalId(folder.FolderId);
            var choice = choices.GetValueOrDefault(id);
            if (choice == ConflictVariant.RemovedId) continue;

            for (var index = 0; index < result.Count; index++)
                if (removed.Contains(result[index].Key))
                    result[index] = choice == ConflictVariant.RestoreId
                        ? result[index] with { Value = ToolkitPlanner.Enriched(result[index].Current, result[index].Looks), RemovedBy = [] }
                        : result[index] with { Frozen = true };

            if (choice != ConflictVariant.RestoreId)
                conflicts.Add(new ToolkitConflict(id, removed.Order().ToList(),
                [
                    new ConflictVariant(ConflictVariant.RemovedId, [folder.FolderId]),
                    new ConflictVariant(ConflictVariant.RestoreId, [folder.FolderId])
                ]));
        }

        return (result, conflicts);
    }

    private static bool IsMass(IReadOnlySet<ToolkitKey> removed, string folderId, ToolkitState state)
    {
        if (removed.Count > Limit) return true;
        if (removed.Count < 2 || !state.Ledger.TryGetValue(folderId, out var marks)) return false;

        return marks.Where(mark => mark.Value.Hash is not null)
            .GroupBy(mark => mark.Key.Kind)
            .Any(kind => kind.Count() >= 2 && kind.All(mark => removed.Contains(mark.Key)));
    }
}
