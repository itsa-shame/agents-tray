using AgentsTray.Core.Agents;
using AgentsTray.Core.Sessions;

namespace AgentsTray.Core.Config;

/// <summary>
///     A finished session pinned to the top of Recent, with what showing and resuming it needs when it is no longer among
///     the newest sessions: its agent, subscription (Codex, Antigravity), title, folder and last activity at pin time.
/// </summary>
public sealed record PinnedSession(
    string Id,
    AgentKind Agent,
    string? AccountId,
    string Title,
    string Cwd,
    DateTimeOffset LastActivity)
{
    public const int MaxTitleLength = 200;

    public static PinnedSession From(RecentSession session)
    {
        return new PinnedSession(
            session.SessionId, session.Agent, session.AccountId,
            session.Title.Length > MaxTitleLength ? session.Title[..MaxTitleLength] : session.Title, session.Cwd,
            session.LastActivity);
    }

    public RecentSession ToRecent()
    {
        return new RecentSession(Id, Title, Cwd, LastActivity) { Agent = Agent, AccountId = AccountId };
    }
}

/// <summary>
///     config <c>pinnedSessions</c>: the sessions pinned to the top of Recent, the latest pin first. Immutable, compared
///     by
///     value.
/// </summary>
public sealed class PinnedSessions : IEquatable<PinnedSessions>
{
    /// <summary>Pinning more drops the oldest pin.</summary>
    public const int MaxPins = 20;

    public static readonly PinnedSessions None = new([]);

    public PinnedSessions(IEnumerable<PinnedSession> items)
    {
        Items = items.DistinctBy(pin => pin.Id, StringComparer.Ordinal).Take(MaxPins).ToList();
    }

    public IReadOnlyList<PinnedSession> Items { get; }

    public bool IsEmpty => Items.Count == 0;

    public bool Equals(PinnedSessions? other)
    {
        return other is not null && Items.SequenceEqual(other.Items);
    }

    public bool Contains(string id)
    {
        return Items.Any(pin => pin.Id == id);
    }

    /// <summary>First (pinned again: moved up).</summary>
    public PinnedSessions Pin(PinnedSession pin)
    {
        return new PinnedSessions([pin, .. Items.Where(item => item.Id != pin.Id)]);
    }

    public PinnedSessions Unpin(string id)
    {
        return new PinnedSessions(Items.Where(item => item.Id != id));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as PinnedSessions);
    }

    public override int GetHashCode()
    {
        return Items.Aggregate(Items.Count, (hash, pin) => HashCode.Combine(hash, pin));
    }

    public static bool operator ==(PinnedSessions? left, PinnedSessions? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(PinnedSessions? left, PinnedSessions? right)
    {
        return !(left == right);
    }
}