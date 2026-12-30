using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Local;

/// <summary>
///     A connected folder on the machine this code runs on, read and written through its agent's stores. An entry is
///     written only where the folder does not already hold it, after a backup of the one it replaces; an entry its agent
///     cannot have or its machine cannot run is not written and says why.
/// </summary>
/// <param name="stores">The agent's stores (<c>IAgent.Portable</c>); those of kinds the toolkit does not carry are left out.</param>
/// <param name="leftOut">The tray's own entries, never read nor written (the shared memory's MCP server).</param>
/// <param name="backupFolderOf">Where a pass's backup of this folder goes, by the pass's label.</param>
public sealed class LocalToolkitFolder(
    string id,
    string home,
    IReadOnlyList<IPortableStore> stores,
    HostOs os,
    Func<PortableItem, bool> leftOut,
    Func<string, string> backupFolderOf) : IToolkitFolder
{
    public string Id => id;

    public string Home => home;

    private readonly IReadOnlyList<IPortableStore> _stores = stores.Where(store => ToolkitKey.Kinds.Contains(store.Kind)).ToList();

    /// <summary>The folders and files whose changes may change the folder's entries, for a watch.</summary>
    public IReadOnlyList<string> Watched()
    {
        return _stores.SelectMany(store => store.Watched(home)).ToList();
    }

    public FolderSnapshot Read()
    {
        var entries = new Dictionary<ToolkitKey, FolderEntry>();
        var formats = new Dictionary<ToolkitKind, string?>();
        foreach (var store in _stores)
        {
            formats[store.Kind] = store.NativeFormat;
            foreach (var item in store.Read(home).Where(item => !leftOut(item)))
                entries.TryAdd(new ToolkitKey(store.Kind, item.Name), Entry(item));
        }

        return new FolderSnapshot(id, entries, formats);
    }

    public IReadOnlyList<ApplyOutcome> Apply(FolderActions actions, string backupLabel)
    {
        var backup = backupFolderOf(backupLabel);
        return actions.Writes.Select(value => Write(value, actions.Own.Contains(value.Key) ? null : backup))
            .Concat(actions.Removes.Select(key => Remove(key, actions.Own.Contains(key) ? null : backup)))
            .ToList();
    }

    public IReadOnlyList<EntryNotes> Check(IReadOnlyList<ToolkitItem> items)
    {
        return items.Select(value =>
            {
                if (StoreOf(value.Key.Kind) is not { } store)
                    return new EntryNotes(value.Key, NotHereReason.Unsupported, []);

                var item = value.For(store.NativeFormat);
                return new EntryNotes(value.Key, NotHere(store, item), store.Notes(home, [item])[0]);
            })
            .ToList();
    }

    private static FolderEntry Entry(PortableItem item)
    {
        return new FolderEntry(item, ToolkitHashes.Native(item), ToolkitHashes.Neutral(item));
    }

    /// <param name="backup">Where what is replaced goes first; null: nowhere.</param>
    private ApplyOutcome Write(ToolkitItem value, string? backup)
    {
        if (StoreOf(value.Key.Kind) is not { } store)
            return new ApplyOutcome(value.Key, ApplyResult.NotHere) { NotHere = NotHereReason.Unsupported };

        var item = value.For(store.NativeFormat);
        try
        {
            if (NotHere(store, item) is { } reason)
                return new ApplyOutcome(value.Key, ApplyResult.NotHere) { NotHere = reason };

            if (!store.Holds(home, item))
            {
                if (backup is not null && store.Has(home, item.Name)) store.BackUp(home, item.Name, backup);
                store.Write(home, item);
            }

            return store.Read(home).FirstOrDefault(written => written.Name == item.Name) is { } held
                ? new ApplyOutcome(value.Key, ApplyResult.Written, ToolkitHashes.Native(held))
                : Failed(value.Key, "The entry is not there after it was written.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Failed(value.Key, error.Message);
        }
    }

    private ApplyOutcome Remove(ToolkitKey key, string? backup)
    {
        if (StoreOf(key.Kind) is not { } store) return new ApplyOutcome(key, ApplyResult.Removed);

        try
        {
            if (store.Has(home, key.Name))
            {
                if (backup is not null) store.BackUp(home, key.Name, backup);
                store.Remove(home, key.Name);
            }

            return new ApplyOutcome(key, ApplyResult.Removed);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Failed(key, error.Message);
        }
    }

    private NotHereReason? NotHere(IPortableStore store, PortableItem item)
    {
        if (ToolkitPlacement.Check(item, os) is { } reason) return reason;

        var notes = store.Notes(home, [item])[0];
        if (notes.Any(note => note.Kind == ToolkitNoteKind.Protected)) return NotHereReason.Protected;
        return notes.Any(note => note.Kind == ToolkitNoteKind.Unsupported) ? NotHereReason.Unsupported : null;
    }

    private IPortableStore? StoreOf(ToolkitKind kind)
    {
        return _stores.FirstOrDefault(store => store.Kind == kind);
    }

    private static ApplyOutcome Failed(ToolkitKey key, string error)
    {
        return new ApplyOutcome(key, ApplyResult.Failed) { Error = error };
    }
}
