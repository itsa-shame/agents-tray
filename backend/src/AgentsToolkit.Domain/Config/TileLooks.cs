using System.Collections.Immutable;

namespace AgentsToolkit.Domain.Config;

/// <summary>How one subscription's tile looks: hidden from the card or shown, and its background.</summary>
public sealed record TileLook(bool Hidden = false, TileColor Color = TileColor.None)
{
    public static readonly TileLook Default = new();

    public bool IsDefault => this == Default;
}

/// <summary>
///     config <c>tiles</c>: the look of each subscription's tile by its key (<see cref="Accounts.SubscriptionKeys" />: the
///     id of this computer's, <c>&lt;machineId&gt;/&lt;id&gt;</c> of a server's, whose look is the local user's choice too); a
///     subscription without an entry looks as by default (shown, no background). Hiding only takes the tile out of the card: the subscription, its sessions and
///     the settings keep it. Immutable, compared by value (a config or a draft holding the same looks is equal).
/// </summary>
public sealed class TileLooks : IEquatable<TileLooks>
{
    /// <summary>More entries than this in the settings are ignored (stored rows cannot make the card slow).</summary>
    public const int MaxEntries = 256;

    public static readonly TileLooks None =
        new(ImmutableSortedDictionary.Create<string, TileLook>(StringComparer.Ordinal));

    private readonly ImmutableSortedDictionary<string, TileLook> _byId;

    private TileLooks(ImmutableSortedDictionary<string, TileLook> byId)
    {
        _byId = byId;
    }

    public bool IsEmpty => _byId.Count == 0;

    /// <summary>The entries, ordered by id.</summary>
    public IEnumerable<KeyValuePair<string, TileLook>> Entries => _byId;

    public bool Equals(TileLooks? other)
    {
        return other is not null && _byId.Count == other._byId.Count
                                 && _byId.All(entry =>
                                     other._byId.TryGetValue(entry.Key, out var look) && look == entry.Value);
    }

    public TileLook For(string id)
    {
        return _byId.GetValueOrDefault(id, TileLook.Default);
    }

    /// <summary>The entry itself; null when the subscription has none.</summary>
    public TileLook? Find(string id)
    {
        return _byId.TryGetValue(id, out var look) ? look : null;
    }

    public bool IsHidden(string id)
    {
        return For(id).Hidden;
    }

    /// <summary>How many of <paramref name="ids" /> are hidden (entries of removed subscriptions do not count).</summary>
    public int HiddenCount(IEnumerable<string> ids)
    {
        return ids.Count(IsHidden);
    }

    /// <summary>
    ///     With <paramref name="id" /> looking like <paramref name="look" />. A default look stays as an entry: in a
    ///     draft it undoes a saved one.
    /// </summary>
    public TileLooks With(string id, TileLook look)
    {
        return new TileLooks(_byId.SetItem(id, look));
    }

    /// <summary>These looks with <paramref name="overrides" /> over them, without default entries: what a draft saves.</summary>
    public TileLooks Merge(TileLooks overrides)
    {
        return new TileLooks(_byId.SetItems(overrides._byId)).Normalized();
    }

    /// <summary>Without default entries: how the looks are kept in the config.</summary>
    public TileLooks Normalized()
    {
        return Where((_, look) => !look.IsDefault);
    }

    /// <summary>The entries <paramref name="keep" /> is true for.</summary>
    public TileLooks Where(Func<string, TileLook, bool> keep)
    {
        return new TileLooks(_byId.RemoveRange(_byId.Where(entry => !keep(entry.Key, entry.Value))
            .Select(entry => entry.Key)
            .ToList()));
    }

    /// <summary>Every hidden tile shown again, the colours kept.</summary>
    public TileLooks ShowingAll()
    {
        return new TileLooks(_byId.SetItems(_byId.Where(entry => entry.Value.Hidden)
            .Select(entry => KeyValuePair.Create(entry.Key, entry.Value with { Hidden = false }))
            .ToList())).Normalized();
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as TileLooks);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var (id, look) in _byId)
        {
            hash.Add(id, StringComparer.Ordinal);
            hash.Add(look);
        }

        return hash.ToHashCode();
    }

    public static bool operator ==(TileLooks? left, TileLooks? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(TileLooks? left, TileLooks? right)
    {
        return !(left == right);
    }
}