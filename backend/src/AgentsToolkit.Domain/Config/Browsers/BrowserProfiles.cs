using System.Collections.Immutable;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Domain.Config.Browsers;

/// <summary>
///     The browser profile chosen for each subscription, by its key (<see cref="SubscriptionKeys" />; table
///     browser_profiles): the tray opens it, and a Claude subscription with one starts with Claude in Chrome on (the
///     extension pairs with the session of the account it is signed in to). A subscription without an entry has none.
///     Immutable, compared by value.
/// </summary>
public sealed class BrowserProfiles : IEquatable<BrowserProfiles>
{
    /// <summary>More entries than this in the settings are ignored.</summary>
    public const int MaxEntries = 256;

    public static readonly BrowserProfiles None =
        new(ImmutableSortedDictionary.Create<string, BrowserProfile>(StringComparer.Ordinal));

    private readonly ImmutableSortedDictionary<string, BrowserProfile> _byKey;

    private BrowserProfiles(ImmutableSortedDictionary<string, BrowserProfile> byKey)
    {
        _byKey = byKey;
    }

    public bool IsEmpty => _byKey.Count == 0;

    /// <summary>The entries, ordered by key: what the store keeps.</summary>
    public IEnumerable<SubscriptionBrowser> Entries =>
        _byKey.Select(entry => SubscriptionBrowser.Of(entry.Key, entry.Value)).OfType<SubscriptionBrowser>();

    public bool Equals(BrowserProfiles? other)
    {
        return other is not null && _byKey.Count == other._byKey.Count &&
               _byKey.All(entry => other._byKey.TryGetValue(entry.Key, out var profile) && profile == entry.Value);
    }

    /// <summary>The subscription's profile; null when it has none.</summary>
    public BrowserProfile? For(string key)
    {
        return _byKey.GetValueOrDefault(key);
    }

    /// <summary>
    ///     The subscription's profile set, or cleared with null; a key that is not a subscription's or a folder that is not
    ///     a profile's leaves the profiles as they are.
    /// </summary>
    public BrowserProfiles With(string key, BrowserProfile? profile)
    {
        if (profile is null) return new BrowserProfiles(_byKey.Remove(key));

        return SubscriptionKeys.IsKey(key) && BrowserProfile.IsFolder(profile.Folder)
            ? new BrowserProfiles(_byKey.SetItem(key, profile))
            : this;
    }

    /// <summary>Without the profiles of <paramref name="machineId" />'s subscriptions (a server forgotten here).</summary>
    public BrowserProfiles WithoutMachine(string machineId)
    {
        return new BrowserProfiles(_byKey.RemoveRange(_byKey.Keys.Where(key => SubscriptionKeys.IsOn(key, machineId))
            .ToList()));
    }

    /// <summary>The entries read back from the store: a bad one is dropped, past <see cref="MaxEntries" /> ignored.</summary>
    public static BrowserProfiles Of(IEnumerable<SubscriptionBrowser> entries)
    {
        return entries.Take(MaxEntries).Aggregate(None, (profiles, entry) => profiles.With(entry.Key, entry.Profile));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as BrowserProfiles);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var (key, profile) in _byKey)
        {
            hash.Add(key, StringComparer.Ordinal);
            hash.Add(profile);
        }

        return hash.ToHashCode();
    }

    public static bool operator ==(BrowserProfiles? left, BrowserProfiles? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(BrowserProfiles? left, BrowserProfiles? right)
    {
        return !(left == right);
    }
}
