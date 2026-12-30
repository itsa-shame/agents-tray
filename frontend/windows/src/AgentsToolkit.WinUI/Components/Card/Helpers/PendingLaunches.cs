using System.Collections.Immutable;

namespace AgentsToolkit.WinUI.Components.Card.Helpers;

/// <summary>
///     The launches the card waits on until their agent opened (<c>launch.settled</c>): "New agent" looks busy while any is
///     pending. A settlement can come before the launch's own answer (the runner attached first): its id is kept, and that
///     launch is not waited on. Both go after <see cref="MaxAge" /> (a lost notification, a restarted backend).
/// </summary>
public sealed record PendingLaunches(
    ImmutableDictionary<string, DateTimeOffset> Pending,
    ImmutableDictionary<string, DateTimeOffset> SettledFirst)
{
    /// <summary>Longer than the backend's longest wait (an IDE's 3½ minutes).</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(4);

    public static PendingLaunches None { get; } = new(ImmutableDictionary<string, DateTimeOffset>.Empty,
        ImmutableDictionary<string, DateTimeOffset>.Empty);

    public bool IsBusy => !Pending.IsEmpty;

    /// <summary>A launch answered as started: waited on, unless it settled already.</summary>
    public PendingLaunches Started(string id, DateTimeOffset now)
    {
        var fresh = Fresh(now);
        return fresh.SettledFirst.ContainsKey(id)
            ? fresh with { SettledFirst = fresh.SettledFirst.Remove(id) }
            : fresh with { Pending = fresh.Pending.SetItem(id, now) };
    }

    /// <summary>A launch came out: no longer waited on; one not seen yet is remembered for its answer.</summary>
    public PendingLaunches Settled(string id, DateTimeOffset now)
    {
        var fresh = Fresh(now);
        return fresh.Pending.ContainsKey(id)
            ? fresh with { Pending = fresh.Pending.Remove(id) }
            : fresh with { SettledFirst = fresh.SettledFirst.SetItem(id, now) };
    }

    /// <summary>Without the launches older than <see cref="MaxAge" />.</summary>
    public PendingLaunches Fresh(DateTimeOffset now)
    {
        return new PendingLaunches(Young(Pending, now), Young(SettledFirst, now));
    }

    private static ImmutableDictionary<string, DateTimeOffset> Young(ImmutableDictionary<string, DateTimeOffset> since,
        DateTimeOffset now)
    {
        return since.RemoveRange(since.Where(entry => now - entry.Value >= MaxAge).Select(entry => entry.Key));
    }
}
