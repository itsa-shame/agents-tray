using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Core.Services.Toolkit.Planning;

namespace AgentsToolkit.Core.Services.Toolkit;

/// <summary>
///     Decides a pass of the shared toolkit (docs/shared-toolkit/PLAN.md, K3, K5): for every entry the set or a folder
///     has, what the folders did since their last pass against their ledger marks, the value the set takes or the
///     conflict it cannot settle alone, and what each folder must write, remove or only remember. Nothing is read or
///     written here: the folders' snapshots come in, the plan goes out. The first pass of a toolkit (an empty state)
///     is the merge: every folder's entries are its edits.
/// </summary>
public static class ToolkitPlanner
{
    /// <param name="choices">
    ///     The variant chosen for a conflict, by the conflict's id: the conflict is settled with it when it is still one
    ///     of the options, else stays open.
    /// </param>
    public static ToolkitPlan Plan(ToolkitState state, IReadOnlyList<FolderSnapshot> folders,
        IReadOnlyDictionary<string, string>? choices = null)
    {
        choices ??= new Dictionary<string, string>();
        var decisions = KeysOf(state, folders).Select(key => Decide(key, state, folders, choices)).ToList();
        var (guarded, conflicts) = MassRemovals.Guard(decisions, state, folders, choices);
        return PlanActions.Build(guarded, conflicts);
    }

    /// <summary>The value with the folders' texts of the formats it has none of yet, where they say the same.</summary>
    internal static ToolkitItem? Enriched(ToolkitItem? value, IReadOnlyList<FolderLook> looks)
    {
        if (value is null) return null;

        Dictionary<string, string>? natives = null;
        foreach (var look in looks)
            if (!look.Folder.ReceivesOnly && look.Entry is { } entry && entry.NeutralHash == value.NeutralHash && look.Format is { } format &&
                !value.Natives.ContainsKey(format) && entry.Item.NativeIn(format) is { } text)
            {
                natives ??= new Dictionary<string, string>(value.Natives, StringComparer.Ordinal);
                natives.TryAdd(format, text);
            }

        return natives is null ? value : value with { Natives = natives };
    }

    private static IEnumerable<ToolkitKey> KeysOf(ToolkitState state, IReadOnlyList<FolderSnapshot> folders)
    {
        var keys = new SortedSet<ToolkitKey>(state.Set.Keys);
        foreach (var folder in folders)
        {
            if (!folder.ReceivesOnly) keys.UnionWith(folder.Entries.Keys);
            if (state.Ledger.TryGetValue(folder.FolderId, out var marks)) keys.UnionWith(marks.Keys);
        }

        return keys.Where(key => ToolkitKey.Kinds.Contains(key.Kind));
    }

    private static KeyDecision Decide(ToolkitKey key, ToolkitState state, IReadOnlyList<FolderSnapshot> folders,
        IReadOnlyDictionary<string, string> choices)
    {
        var current = state.Set.GetValueOrDefault(key);
        var looks = folders.Where(folder => folder.Formats.ContainsKey(key.Kind))
            .Select(folder => FolderLook.Of(folder, key, state))
            .ToList();
        var options = KeyOptions.Of(looks, current);
        var chosen = options.Count switch
        {
            0 => null,
            1 => options[0],
            _ => choices.TryGetValue(key.ToString(), out var id) ? options.FirstOrDefault(option => option.Id == id) : null
        };

        if (options.Count > 1 && chosen is null) return new KeyDecision(key, looks, current, current, options);
        if (chosen is null) return new KeyDecision(key, looks, current, Enriched(current, looks), null);

        return chosen.Item is null
            ? new KeyDecision(key, looks, current, null, null) { RemovedBy = chosen.Folders }
            : new KeyDecision(key, looks, current, Enriched(Merged(chosen.Item, current), looks), null);
    }

    /// <summary>The chosen value with the set's texts of the formats it lacks, when the set already said the same.</summary>
    private static ToolkitItem Merged(ToolkitItem value, ToolkitItem? current)
    {
        if (current is null || current.NeutralHash != value.NeutralHash) return value;

        var natives = new Dictionary<string, string>(value.Natives, StringComparer.Ordinal);
        foreach (var (format, text) in current.Natives) natives.TryAdd(format, text);
        return value with { Natives = natives };
    }
}
