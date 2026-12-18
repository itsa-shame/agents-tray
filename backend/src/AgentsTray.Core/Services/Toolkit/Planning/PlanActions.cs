using AgentsTray.Core.Services.Toolkit.Models;

namespace AgentsTray.Core.Services.Toolkit.Planning;

/// <summary>
///     What each folder must do after the decisions: hold the set's value (written where it differs, else only its mark
///     brought up to date), take out a removed entry, or forget a mark. A conflict and a frozen entry give nothing.
/// </summary>
public static class PlanActions
{
    public static ToolkitPlan Build(IReadOnlyList<KeyDecision> decisions, IReadOnlyList<ToolkitConflict> massConflicts)
    {
        var builder = new Builder();
        var conflicts = new List<ToolkitConflict>();
        foreach (var decision in decisions)
        {
            if (decision.IsConflict)
            {
                conflicts.Add(new ToolkitConflict(decision.Key.ToString(), [decision.Key], decision.Variants!));
                continue;
            }

            if (decision.Frozen) continue;

            if (!SameValue(decision.Current, decision.Value))
            {
                builder.Set[decision.Key] = decision.Value;
                if (decision.Value is null && decision.RemovedBy.Count > 0) builder.RemovedBy[decision.Key] = decision.RemovedBy;
            }

            foreach (var look in decision.Looks) Act(builder, look, decision.Value);
        }

        conflicts.AddRange(massConflicts);
        return builder.Build(conflicts);
    }

    private static void Act(Builder builder, FolderLook look, ToolkitItem? value)
    {
        if (value is null)
        {
            if (look.Entry is not null) builder.Remove(look.FolderId, look.Key);
            else if (look.Mark is not null) builder.Mark(look.FolderId, look.Key, null);
            return;
        }

        if (NeedsWrite(look, value))
        {
            builder.Write(look.FolderId, value);
            return;
        }

        if (look.Entry is null) return;

        var mark = new LedgerMark(look.Entry.NativeHash, value.NeutralHash);
        if (look.Mark != mark) builder.Mark(look.FolderId, look.Key, mark);
    }

    /// <summary>
    ///     Whether the folder does not hold the value: no entry (unless the folder could not hold this very value), another
    ///     value, or another text in the folder's own format.
    /// </summary>
    private static bool NeedsWrite(FolderLook look, ToolkitItem value)
    {
        if (look.Entry is null) return !(look.Mark?.NotHere is not null && look.Mark.Base == value.NeutralHash);
        if (look.Entry.NeutralHash != value.NeutralHash) return true;

        return look.Format is { } format && value.Natives.TryGetValue(format, out var text) &&
               look.Entry.Item.NativeIn(format) != text;
    }

    private static bool SameValue(ToolkitItem? one, ToolkitItem? other)
    {
        return one is null ? other is null : other is not null && one.Same(other);
    }

    private sealed class Builder
    {
        public Dictionary<ToolkitKey, ToolkitItem?> Set { get; } = [];

        public Dictionary<ToolkitKey, IReadOnlyList<string>> RemovedBy { get; } = [];

        private readonly Dictionary<string, (List<ToolkitItem> Writes, List<ToolkitKey> Removes)> _actions =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, Dictionary<ToolkitKey, LedgerMark?>> _marks = new(StringComparer.Ordinal);

        public void Write(string folder, ToolkitItem value)
        {
            ActionsOf(folder).Writes.Add(value);
        }

        public void Remove(string folder, ToolkitKey key)
        {
            ActionsOf(folder).Removes.Add(key);
        }

        public void Mark(string folder, ToolkitKey key, LedgerMark? mark)
        {
            if (!_marks.TryGetValue(folder, out var marks)) _marks[folder] = marks = [];
            marks[key] = mark;
        }

        public ToolkitPlan Build(IReadOnlyList<ToolkitConflict> conflicts)
        {
            return new ToolkitPlan(Set,
                _actions.ToDictionary(pair => pair.Key, pair => new FolderActions(pair.Value.Writes, pair.Value.Removes),
                    StringComparer.Ordinal),
                _marks.ToDictionary(pair => pair.Key, pair => (IReadOnlyDictionary<ToolkitKey, LedgerMark?>)pair.Value,
                    StringComparer.Ordinal),
                conflicts) { RemovedBy = RemovedBy };
        }

        private (List<ToolkitItem> Writes, List<ToolkitKey> Removes) ActionsOf(string folder)
        {
            if (!_actions.TryGetValue(folder, out var actions)) _actions[folder] = actions = ([], []);
            return actions;
        }
    }
}
