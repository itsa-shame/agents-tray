using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions.Transfer;

/// <summary>
///     Copies skills, rules, MCP servers and the instructions from subscriptions' folders into another's, whatever the
///     agents (docs/shared-memory/PLAN.md, T2 and T7): what the target lacks is added, what has the same name is
///     replaced after a copy into the backup folder, and nothing of the target's own is removed. Several sources are
///     taken in their order: where two carry an entry of one name, the first one's is taken and the report says so.
///     Each side's agent reads and writes through its stores, so nothing here knows an agent.
/// </summary>
public static class SubscriptionTransfer
{
    /// <summary>What a transfer would change in the target, by kind, then by source, then by name; nothing is written.</summary>
    /// <param name="leftOut">Entries never copied (the tray's own).</param>
    /// <param name="replaces">False for a new folder: an entry it has (from its master) stays and is not reported.</param>
    /// <exception cref="IOException">A source or the target cannot be read, or there is too much.</exception>
    public static TransferReport Preview(IReadOnlyList<TransferFolder> sources, TransferFolder target,
        IReadOnlyCollection<TransferKind> kinds, Func<PortableItem, bool>? leftOut = null, bool replaces = true)
    {
        return new TransferReport(Plan(sources, target, kinds, leftOut, replaces).Select(step => step.Change).ToList(),
            null);
    }

    /// <summary>
    ///     Writes what <see cref="Preview" /> lists: every entry about to be replaced is copied into
    ///     <paramref name="backupFolder" /> first, and a backup that fails changes nothing.
    /// </summary>
    /// <exception cref="IOException">A folder cannot be read or written, or there is too much.</exception>
    public static TransferReport Apply(IReadOnlyList<TransferFolder> sources, TransferFolder target,
        IReadOnlyCollection<TransferKind> kinds, string backupFolder, Func<PortableItem, bool>? leftOut = null,
        bool replaces = true)
    {
        var steps = Plan(sources, target, kinds, leftOut, replaces);
        var written = steps.Where(step => !step.Change.Skipped).ToList();
        var replaced = written.Where(step => step.Change.Change == SyncChangeKind.Replaced).ToList();
        foreach (var step in replaced) step.Store.BackUp(target.Home, step.Item.Name, backupFolder);
        foreach (var step in written) step.Store.Write(target.Home, step.Item);

        return new TransferReport(steps.Select(step => step.Change).ToList(), replaced.Count > 0 ? backupFolder : null);
    }

    private static List<Step> Plan(IReadOnlyList<TransferFolder> sources, TransferFolder target,
        IReadOnlyCollection<TransferKind> kinds, Func<PortableItem, bool>? leftOut, bool replaces)
    {
        var steps = new List<Step>();
        foreach (var kind in Enum.GetValues<TransferKind>().Where(kinds.Contains))
        {
            if (target.Stores.FirstOrDefault(store => store.Kind == kind) is not { } store) continue;

            var (taken, shadowed) = Taken(sources, kind, leftOut);
            var notes = store.Notes(target.Home, taken.Select(entry => entry.Item).ToList());
            var planned = taken.Select((entry, index) => StepFor(store, target.Home, kind, entry, notes[index], replaces))
                .OfType<Step>()
                // A shadowed entry is only told: its step is never written, so it carries no item of its own.
                .Concat(shadowed.Select(change => new Step(store, new PortableText(""), change)));
            steps.AddRange(planned.OrderBy(step => SourceIndex(sources, step.Change.SourceId))
                .ThenBy(step => step.Change.Name, StringComparer.Ordinal));
        }

        return steps;
    }

    /// <summary>
    ///     The entries of the kind the sources have, the first source's where a name repeats; and a skipped change for
    ///     each later one.
    /// </summary>
    private static (List<Entry> Taken, List<TransferChange> Shadowed) Taken(IReadOnlyList<TransferFolder> sources,
        TransferKind kind, Func<PortableItem, bool>? leftOut)
    {
        var taken = new List<Entry>();
        var shadowed = new List<TransferChange>();
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            if (source.Stores.FirstOrDefault(store => store.Kind == kind) is not { } store) continue;

            foreach (var item in store.Read(source.Home).Where(item => !(leftOut?.Invoke(item) ?? false)))
                if (owners.TryAdd(item.Name, source.Id))
                    taken.Add(new Entry(source.Id, item));
                else
                    shadowed.Add(new TransferChange(kind, item.Name, SyncChangeKind.Added, source.Id)
                    {
                        Skipped = true,
                        Notes = [new TransferNote(TransferNoteKind.Shadowed, owners[item.Name])]
                    });
        }

        return (taken, shadowed);
    }

    /// <summary>What happens to one entry; null when the target has it as it would be written (or keeps its own).</summary>
    private static Step? StepFor(IPortableStore store, string home, TransferKind kind, Entry entry,
        IReadOnlyList<TransferNote> notes, bool replaces)
    {
        var item = entry.Item;
        if (notes.Any(note => note.Kind is TransferNoteKind.Unsupported or TransferNoteKind.Protected))
            return new Step(store, item,
                new TransferChange(kind, item.Name, SyncChangeKind.Added, entry.SourceId) { Skipped = true, Notes = notes });

        if (!store.Has(home, item.Name))
            return new Step(store, item,
                new TransferChange(kind, item.Name, SyncChangeKind.Added, entry.SourceId) { Notes = notes });

        return replaces && !store.Holds(home, item)
            ? new Step(store, item,
                new TransferChange(kind, item.Name, SyncChangeKind.Replaced, entry.SourceId) { Notes = notes })
            : null;
    }

    private static int SourceIndex(IReadOnlyList<TransferFolder> sources, string id)
    {
        for (var index = 0; index < sources.Count; index++)
            if (sources[index].Id == id)
                return index;

        return sources.Count;
    }

    private sealed record Entry(string SourceId, PortableItem Item);

    private sealed record Step(IPortableStore Store, PortableItem Item, TransferChange Change);
}
