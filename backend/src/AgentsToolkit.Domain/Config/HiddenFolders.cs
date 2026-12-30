namespace AgentsToolkit.Domain.Config;

/// <summary>
///     config <c>hiddenFolders</c>: folders left out of "New agent in" (the card's folder menu, the tray's submenu and the
///     default folder's choices) and shown unticked in Settings › Launch › Folders. The default folder itself is never
///     left out. Folders compare without a trailing separator and case aside (as <see cref="HistoryFolders" />);
///     immutable, compared by value, order aside.
/// </summary>
public sealed class HiddenFolders : IEquatable<HiddenFolders>
{
    /// <summary>More folders than this in the settings are ignored.</summary>
    public const int MaxFolders = 200;

    public static readonly HiddenFolders None = new([]);

    private static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    public HiddenFolders(IEnumerable<string> folders)
    {
        Folders = folders.Select(HistoryFolders.Key).Distinct(Comparer).Take(MaxFolders).ToList();
    }

    public IReadOnlyList<string> Folders { get; }

    public bool IsEmpty => Folders.Count == 0;

    public bool Equals(HiddenFolders? other)
    {
        return other is not null && Folders.Count == other.Folders.Count &&
               Folders.All(folder => other.Folders.Contains(folder, Comparer));
    }

    public bool Contains(string folder)
    {
        return Folders.Any(hidden => HistoryFolders.Same(hidden, folder));
    }

    public HiddenFolders Hide(string folder)
    {
        return Contains(folder) ? this : new HiddenFolders([.. Folders, folder]);
    }

    public HiddenFolders Show(string folder)
    {
        return Contains(folder) ? new HiddenFolders(Folders.Where(hidden => !HistoryFolders.Same(hidden, folder))) : this;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as HiddenFolders);
    }

    public override int GetHashCode()
    {
        return Folders.Aggregate(0, (hash, folder) => hash ^ Comparer.GetHashCode(folder));
    }

    public static bool operator ==(HiddenFolders? left, HiddenFolders? right)
    {
        return left?.Equals(right) ?? right is null;
    }

    public static bool operator !=(HiddenFolders? left, HiddenFolders? right)
    {
        return !(left == right);
    }
}

/// <summary>One of <see cref="HiddenFolders" />, as the settings store keeps it.</summary>
public sealed record HiddenFolder(string Folder);
