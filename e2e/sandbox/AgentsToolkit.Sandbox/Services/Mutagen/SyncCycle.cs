using AgentsToolkit.Sandbox.Services.Mutagen.Models;

namespace AgentsToolkit.Sandbox.Services.Mutagen;

/// <summary>
///     One cycle of a two-way-safe session, against each path's ancestor (its entry after the last cycle that agreed on
///     it): a path one side changed is carried to the other; changed on both, the same way, it is agreed; changed on both
///     differently, it is a conflict and both sides keep theirs — except an edit against a deletion, where the edit wins
///     (two-way-safe deletes nothing the other side changed). Folders are made before what they hold and removed after.
/// </summary>
public static class SyncCycle
{
    /// <summary>The new ancestors and the conflicts; both trees changed.</summary>
    public static (Dictionary<string, SyncEntry> Ancestors, List<SyncConflict> Conflicts) Run(SyncTree alpha, SyncTree beta,
        IReadOnlyDictionary<string, SyncEntry> ancestors)
    {
        var a = alpha.Scan();
        var b = beta.Scan();
        var next = new Dictionary<string, SyncEntry>(StringComparer.Ordinal);
        var conflicts = new List<SyncConflict>();
        var takes = new List<(SyncTree To, SyncTree From, string Path, SyncEntry Entry)>();
        var removes = new List<(SyncTree From, string Path)>();
        var paths = a.Keys.Union(b.Keys).Union(ancestors.Keys).Order(StringComparer.Ordinal).ToList();
        foreach (var path in paths)
        {
            if (conflicts.Any(conflict => path.StartsWith(conflict.Root + "/", StringComparison.Ordinal))) continue;

            var left = a.GetValueOrDefault(path);
            var right = b.GetValueOrDefault(path);
            var old = ancestors.GetValueOrDefault(path);
            if (left == right)
            {
                if (left is not null) next[path] = left;
            }
            else if (left == old || (left is null && right != old))
            {
                // Only the server's side changed, or this side deleted what the server's side edited: the edit wins.
                Carry(beta, alpha, path, right, takes, removes);
                if (right is not null) next[path] = right;
            }
            else if (right == old || right is null)
            {
                Carry(alpha, beta, path, left, takes, removes);
                next[path] = left!;
            }
            else
            {
                conflicts.Add(new SyncConflict(path, old, left, right));
                if (old is not null) next[path] = old;
            }
        }

        foreach (var (to, from, path, entry) in takes) to.Take(from, path, entry);
        foreach (var (from, path) in removes.OrderByDescending(remove => remove.Path.Length)) from.Remove(path);
        return (next, conflicts);
    }

    private static void Carry(SyncTree from, SyncTree to, string path, SyncEntry? entry,
        List<(SyncTree, SyncTree, string, SyncEntry)> takes, List<(SyncTree, string)> removes)
    {
        if (entry is null) removes.Add((to, path));
        else takes.Add((to, from, path, entry));
    }
}
