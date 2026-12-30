using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Planning;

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
            // Whatever else is open: what a folder may not have goes.
            foreach (var look in decision.Looks.Where(IsWithheld)) TakeBack(builder, look);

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

            foreach (var look in decision.Looks.Where(look => !IsWithheld(look))) Act(builder, look, decision.Value);
        }

        conflicts.AddRange(massConflicts);
        return builder.Build(conflicts);
    }

    private static bool IsWithheld(FolderLook look)
    {
        return look.Folder.ReceivesOnly && !look.Folder.MayHave(look.Key);
    }

    /// <summary>A text someone changed on the server after it came there: it is backed up there, since it is nowhere else.</summary>
    private static bool IsEditedGuide(FolderLook look)
    {
        return look.Key.Kind != ToolkitKind.Servers && look.Entry!.NativeHash != look.Mark!.Hash;
    }

    /// <summary>What the toolkit put there goes; an entry of the folder's own stays.</summary>
    private static void TakeBack(Builder builder, FolderLook look)
    {
        if (look.IsOwn) builder.Remove(look);
        else if (look.Mark is not null) builder.Mark(look.FolderId, look.Key, null);
    }

    private static void Act(Builder builder, FolderLook look, ToolkitItem? value)
    {
        // An entry of the server's own under that name stays, and is not marked even where it says the same: it would be
        // removed as the toolkit's later.
        if (look.Folder.ReceivesOnly && !look.IsOwn && look.Entry is not null) return;

        if (look.Folder.ReceivesOnly && value is null)
        {
            TakeBack(builder, look);
            return;
        }

        if (value is null)
        {
            if (look.Entry is not null) builder.Remove(look);
            else if (look.Mark is not null) builder.Mark(look.FolderId, look.Key, null);
            return;
        }

        if (NeedsWrite(look, value))
        {
            builder.Write(look, value);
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

        private readonly Dictionary<string, (List<ToolkitItem> Writes, List<ToolkitKey> Removes, List<ToolkitKey> Own)> _actions =
            new(StringComparer.Ordinal);

        private readonly Dictionary<string, Dictionary<ToolkitKey, LedgerMark?>> _marks = new(StringComparer.Ordinal);

        public void Write(FolderLook look, ToolkitItem value)
        {
            ActionsOf(look).Writes.Add(value);
        }

        public void Remove(FolderLook look)
        {
            ActionsOf(look).Removes.Add(look.Key);
        }

        public void Mark(string folder, ToolkitKey key, LedgerMark? mark)
        {
            if (!_marks.TryGetValue(folder, out var marks)) _marks[folder] = marks = [];
            marks[key] = mark;
        }

        public ToolkitPlan Build(IReadOnlyList<ToolkitConflict> conflicts)
        {
            return new ToolkitPlan(Set,
                _actions.ToDictionary(pair => pair.Key, pair => new FolderActions(pair.Value.Writes, pair.Value.Removes)
                        { Own = pair.Value.Own },
                    StringComparer.Ordinal),
                _marks.ToDictionary(pair => pair.Key, pair => (IReadOnlyDictionary<ToolkitKey, LedgerMark?>)pair.Value,
                    StringComparer.Ordinal),
                conflicts) { RemovedBy = RemovedBy };
        }

        private (List<ToolkitItem> Writes, List<ToolkitKey> Removes, List<ToolkitKey> Own) ActionsOf(FolderLook look)
        {
            if (!_actions.TryGetValue(look.FolderId, out var actions)) _actions[look.FolderId] = actions = ([], [], []);
            if (look.Folder.ReceivesOnly && look.IsOwn && !IsEditedGuide(look)) actions.Own.Add(look.Key);
            return actions;
        }
    }
}
