namespace AgentsToolkit.Domain.Config;

/// <summary>
///     config <c>history</c>: project folders the session history treats apart. A pinned folder's tab comes right after
///     "All", in pin order, and stays without matches; a hidden folder leaves the history with its sessions. A folder is
///     pinned or hidden, never both. Folders compare without a trailing separator and case aside; immutable, compared by
///     value (pin order counts, hidden order does not).
/// </summary>
public sealed class HistoryFolders : IEquatable<HistoryFolders>
{
    /// <summary>More folders than this in the settings are ignored.</summary>
    public const int MaxFolders = 100;

    public static readonly HistoryFolders None = new([], []);

    private static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    public HistoryFolders(IEnumerable<string> pinned, IEnumerable<string> hidden)
    {
        Pinned = pinned.Select(Key).Distinct(Comparer).Take(MaxFolders).ToList();
        Hidden = hidden.Select(Key).Distinct(Comparer).Where(folder => !Pinned.Contains(folder, Comparer))
            .Take(MaxFolders).ToList();
    }

    public IReadOnlyList<string> Pinned { get; }

    public IReadOnlyList<string> Hidden { get; }

    public bool IsEmpty => Pinned.Count == 0 && Hidden.Count == 0;

    public bool Equals(HistoryFolders? other)
    {
        return other is not null
               && Pinned.SequenceEqual(other.Pinned, Comparer)
               && Hidden.Count == other.Hidden.Count && Hidden.All(folder => other.Hidden.Contains(folder, Comparer));
    }

    /// <summary>A folder without a trailing separator, so "D:\site\" and "D:\site" are one folder.</summary>
    public static string Key(string folder)
    {
        var trimmed = folder.TrimEnd('\\', '/');
        return trimmed.Length > 0 ? trimmed : folder;
    }

    public static bool Same(string first, string second)
    {
        return Comparer.Equals(Key(first), Key(second));
    }

    public bool IsPinned(string folder)
    {
        return Pinned.Any(pinned => Same(pinned, folder));
    }

    public bool IsHidden(string folder)
    {
        return Hidden.Any(hidden => Same(hidden, folder));
    }

    /// <summary>Pinned after the others (a hidden folder is shown again).</summary>
    public HistoryFolders Pin(string folder)
    {
        return new HistoryFolders([.. Pinned, folder], Without(Hidden, folder));
    }

    public HistoryFolders Unpin(string folder)
    {
        return new HistoryFolders(Without(Pinned, folder), Hidden);
    }

    /// <summary>Hidden (a pinned folder is unpinned).</summary>
    public HistoryFolders Hide(string folder)
    {
        return new HistoryFolders(Without(Pinned, folder), [.. Hidden, folder]);
    }

    public HistoryFolders Show(string folder)
    {
        return new HistoryFolders(Pinned, Without(Hidden, folder));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as HistoryFolders);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var folder in Pinned) hash.Add(folder, Comparer);

        hash.Add(Hidden.Count);
        return hash.ToHashCode();
    }

    public static bool operator ==(HistoryFolders? left, HistoryFolders? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(HistoryFolders? left, HistoryFolders? right)
    {
        return !(left == right);
    }

    private static IEnumerable<string> Without(IEnumerable<string> folders, string folder)
    {
        return folders.Where(item => !Same(item, folder));
    }
}