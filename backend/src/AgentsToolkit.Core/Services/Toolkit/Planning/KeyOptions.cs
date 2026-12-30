using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Planning;

/// <summary>
///     The values an entry could take in a pass (docs/shared-toolkit/PLAN.md, K3): each different edit of the folders,
///     the set's own value when an edit or a removal was made against an older one, and the removal. One option is
///     taken; several are a conflict. Edits that say the same are one option and bring their texts together, unless
///     two of them hold different texts in one format: an edit of an agent's own settings is a value of its own.
/// </summary>
public static class KeyOptions
{
    public static IReadOnlyList<ConflictVariant> Of(IReadOnlyList<FolderLook> looks, ToolkitItem? current)
    {
        var set = current?.NeutralHash;
        var edits = looks.Where(look => look.Status == LookStatus.Edit).ToList();
        var removals = looks.Where(look => look.Status == LookStatus.Removed).ToList();
        var stale = edits.Any(look => look.Base != set && look.Entry!.NeutralHash != set) ||
                    removals.Any(look => look.Base != set);

        var candidates = edits.Select(Candidate.Of).ToList();
        if (stale && current is not null) candidates.Add(new Candidate([ToolkitConflict.Toolkit], current));

        var options = Group(candidates).ToList();
        if (removals.Count > 0)
            options.Add(new ConflictVariant(ConflictVariant.RemovedId, removals.Select(look => look.FolderId).ToList()));
        return options;
    }

    private static IEnumerable<ConflictVariant> Group(IReadOnlyList<Candidate> candidates)
    {
        foreach (var group in candidates.GroupBy(candidate => candidate.Item.NeutralHash))
        {
            var partitions = new List<Candidate>();
            foreach (var candidate in group)
            {
                var index = partitions.FindIndex(partition => !Clashes(partition.Item.Natives, candidate.Item.Natives));
                if (index < 0) partitions.Add(candidate);
                else partitions[index] = partitions[index].With(candidate);
            }

            foreach (var partition in partitions)
                yield return new ConflictVariant(IdOf(partition.Item), partition.Folders) { Item = partition.Item };
        }
    }

    private static bool Clashes(IReadOnlyDictionary<string, string> one, IReadOnlyDictionary<string, string> other)
    {
        return one.Any(pair => other.TryGetValue(pair.Key, out var text) && text != pair.Value);
    }

    /// <summary>The same for the same value and texts, so a choice made on a page still names it in the next pass.</summary>
    private static string IdOf(ToolkitItem item)
    {
        var natives = string.Join('\n', item.Natives.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => $"{pair.Key}={pair.Value}"));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{item.NeutralHash}\n{natives}"));
        return Convert.ToHexStringLower(hash)[..16];
    }

    /// <summary>A value with the folders it comes from.</summary>
    private sealed record Candidate(IReadOnlyList<string> Folders, ToolkitItem Item)
    {
        public static Candidate Of(FolderLook look)
        {
            var entry = look.Entry!;
            var natives = new Dictionary<string, string>(StringComparer.Ordinal);
            if (look.Format is { } format && entry.Item.NativeIn(format) is { } text) natives[format] = text;

            var item = new ToolkitItem(look.Key, entry.Item with { Native = null }, entry.NeutralHash)
            {
                Natives = natives, Origin = look.FolderId
            };
            return new Candidate([look.FolderId], item);
        }

        /// <summary>This value with the other's folders and texts added.</summary>
        public Candidate With(Candidate other)
        {
            var natives = new Dictionary<string, string>(Item.Natives, StringComparer.Ordinal);
            foreach (var (format, text) in other.Item.Natives) natives.TryAdd(format, text);

            return new Candidate(Folders.Concat(other.Folders).Distinct(StringComparer.Ordinal).ToList(),
                Item with { Natives = natives });
        }
    }
}
