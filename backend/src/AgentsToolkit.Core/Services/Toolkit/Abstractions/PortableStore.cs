using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Abstractions;

/// <summary>A store of one type of item: the casts of <see cref="IPortableStore" /> in one place.</summary>
public abstract class PortableStore<T>(ToolkitKind kind) : IPortableStore where T : PortableItem
{
    public ToolkitKind Kind => kind;

    public virtual string? NativeFormat => null;

    public abstract bool Has(string home, string name);

    public abstract void BackUp(string home, string name, string backupFolder);

    public abstract void Remove(string home, string name);

    public abstract IReadOnlyList<string> Watched(string home);

    IReadOnlyList<PortableItem> IPortableStore.Read(string home)
    {
        return ReadItems(home);
    }

    public IReadOnlyList<IReadOnlyList<ToolkitNote>> Notes(string home, IReadOnlyList<PortableItem> items)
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
    protected virtual IReadOnlyList<IReadOnlyList<ToolkitNote>> NotesFor(string home, IReadOnlyList<T> items)
    {
        return items.Select(NotesFor).ToList();
    }

    protected virtual IReadOnlyList<ToolkitNote> NotesFor(T item)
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
