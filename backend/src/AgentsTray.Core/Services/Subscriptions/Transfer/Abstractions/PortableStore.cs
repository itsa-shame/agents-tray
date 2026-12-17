using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;

/// <summary>A store of one type of item: the casts of <see cref="IPortableStore" /> in one place.</summary>
public abstract class PortableStore<T>(TransferKind kind) : IPortableStore where T : PortableItem
{
    public TransferKind Kind => kind;

    public virtual string? NativeFormat => null;

    public abstract bool Has(string home, string name);

    public abstract void BackUp(string home, string name, string backupFolder);

    public abstract void Remove(string home, string name);

    IReadOnlyList<PortableItem> IPortableStore.Read(string home)
    {
        return ReadItems(home);
    }

    public IReadOnlyList<IReadOnlyList<TransferNote>> Notes(string home, IReadOnlyList<PortableItem> items)
    {
        return NotesFor(home, items.Cast<T>().ToList());
    }

    public bool Holds(string home, PortableItem item)
    {
        return HoldsItem(home, (T)item);
    }

    public void Write(string home, PortableItem item)
    {
        WriteItem(home, (T)item);
    }

    /// <inheritdoc cref="IPortableStore.Read" />
    public abstract IReadOnlyList<T> ReadItems(string home);

    /// <inheritdoc cref="IPortableStore.Holds" />
    public abstract bool HoldsItem(string home, T item);

    /// <inheritdoc cref="IPortableStore.Write" />
    public abstract void WriteItem(string home, T item);

    /// <summary>The notes of each item on its own; a store whose limit is on the whole (one file) overrides this.</summary>
    protected virtual IReadOnlyList<IReadOnlyList<TransferNote>> NotesFor(string home, IReadOnlyList<T> items)
    {
        return items.Select(NotesFor).ToList();
    }

    protected virtual IReadOnlyList<TransferNote> NotesFor(T item)
    {
        return [];
    }

    /// <summary>Copies a file into the backup folder under its path there, once: a later backup keeps the first copy.</summary>
    protected static void BackUpFile(string file, string backupFolder, string relativePath)
    {
        if (!File.Exists(file)) return;

        var copy = Path.Combine(backupFolder, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(copy)) return;

        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        File.Copy(file, copy);
    }
}
