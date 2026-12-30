using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Helpers;

/// <summary>
///     How an entry changed between two of its values (docs/toolkit-history/PLAN.md, T7): its parts
///     (<see cref="EntryTexts" />) that differ, each as line hunks, or as sizes when it is no text. A value that is
///     null was not in the set.
/// </summary>
public static class EntryDiff
{
    public static IReadOnlyList<ToolkitTextDiff> Of(ToolkitItem? before, ToolkitItem? after)
    {
        var old = EntryTexts.Of(before).ToDictionary(text => (text.Kind, text.Name));
        var now = EntryTexts.Of(after).ToDictionary(text => (text.Kind, text.Name));
        return old.Keys.Union(now.Keys)
            .OrderBy(part => part.Kind).ThenBy(part => part.Name, StringComparer.Ordinal)
            .Select(part => Diff(old.GetValueOrDefault(part), now.GetValueOrDefault(part)))
            .OfType<ToolkitTextDiff>()
            .ToList();
    }

    private static ToolkitTextDiff? Diff(EntryText? before, EntryText? after)
    {
        if (before is not null && after is not null && before.Digest == after.Digest) return null;

        var part = (after ?? before)!;
        var change = before is null ? ToolkitHistoryChange.Added
            : after is null ? ToolkitHistoryChange.Removed
            : ToolkitHistoryChange.Changed;
        if (before is { Text: null } || after is { Text: null })
            return new ToolkitTextDiff(part.Kind, part.Name, change)
            {
                Binary = true, OldSize = before?.Size, NewSize = after?.Size
            };

        var hunks = LineDiff.Of(before?.Text ?? "", after?.Text ?? "");
        return new ToolkitTextDiff(part.Kind, part.Name, change)
        {
            Hunks = hunks, OnlyLineEndings = hunks.Count == 0 && change == ToolkitHistoryChange.Changed
        };
    }
}
