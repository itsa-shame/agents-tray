using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Subscriptions.Sync;

/// <summary>
///     One item a subscription's folder can take from another's (<see cref="SeedItem" />) as the entries a sync compares:
///     each a file, or a value inside a file, named by its path under the item ('/' between the parts; "" for the item
///     itself). A link is never an entry: nothing outside a folder is read or written through it.
/// </summary>
public abstract class SyncItem(SeedItem seed)
{
    public SeedItem Seed { get; } = seed;

    /// <summary>The item's entries in the folder <paramref name="home" />; none when it has not got the item.</summary>
    /// <exception cref="IOException">The item is there but cannot be read (a settings file that is not JSON).</exception>
    public abstract IReadOnlyList<string> Entries(string home);

    /// <summary>An entry's contents, as compared and copied.</summary>
    /// <exception cref="IOException">It cannot be read.</exception>
    public abstract byte[] Read(string home, string entry);

    /// <summary>Whether two folders' contents of an entry are the same.</summary>
    public virtual bool IsSame(byte[] contents, byte[] other)
    {
        return contents.AsSpan().SequenceEqual(other);
    }

    /// <summary>Puts the contents in, in one step (a file is replaced, never half written).</summary>
    public abstract void Write(string home, string entry, byte[] contents);

    public abstract void Delete(string home, string entry);

    /// <summary>How a change names the entry: relative to the folder, '/' between the parts.</summary>
    public virtual string DisplayPath(string entry)
    {
        var item = Seed.RelativePath.Replace('\\', '/');
        return entry.Length == 0 ? item : $"{item}/{entry}";
    }

    /// <summary>Where a sync's backup keeps the entry, relative to the backup folder.</summary>
    public virtual string BackupPath(string entry)
    {
        return DisplayPath(entry).Replace('/', Path.DirectorySeparatorChar);
    }
}
