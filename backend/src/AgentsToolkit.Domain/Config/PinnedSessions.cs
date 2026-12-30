using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Config;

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

    /// <summary>The machine the session ran on (resuming runs there); null = this computer.</summary>
    public string? MachineId { get; init; }

    /// <summary>The pin's key in the store: the session id, after the machine's id and a slash for a server's.</summary>
    public string Key => MachineIds.IsLocal(MachineId) ? Id : MachineId + "/" + Id;

    /// <summary>Whether this pins the session <paramref name="id" /> of <paramref name="machineId" /> (null = this computer).</summary>
    public bool Is(string? machineId, string id)
    {
        return Id == id && (MachineIds.IsLocal(MachineId) ? MachineIds.IsLocal(machineId) : MachineId == machineId);
    }
}

/// <summary>
///     config <c>pinnedSessions</c>: the sessions pinned to the top of Recent, the latest pin first. Immutable, compared
///     by value.
/// </summary>
public sealed class PinnedSessions : IEquatable<PinnedSessions>
{
    /// <summary>Pinning more drops the oldest pin.</summary>
    public const int MaxPins = 20;

    public static readonly PinnedSessions None = new([]);

    public PinnedSessions(IEnumerable<PinnedSession> items)
    {
        Items = items.DistinctBy(pin => (MachineIds.IsLocal(pin.MachineId) ? null : pin.MachineId, pin.Id))
            .Take(MaxPins).ToList();
    }

    public IReadOnlyList<PinnedSession> Items { get; }

    public bool IsEmpty => Items.Count == 0;

    public bool Equals(PinnedSessions? other)
    {
        return other is not null && Items.SequenceEqual(other.Items);
    }

    /// <summary>Whether this computer's session <paramref name="id" /> is pinned.</summary>
    public bool Contains(string id)
    {
        return Contains(null, id);
    }

    /// <summary>Whether the session <paramref name="id" /> of <paramref name="machineId" /> (null = this computer) is pinned.</summary>
    public bool Contains(string? machineId, string id)
    {
        return Items.Any(pin => pin.Is(machineId, id));
    }

    /// <summary>First (pinned again: moved up).</summary>
    public PinnedSessions Pin(PinnedSession pin)
    {
        return new PinnedSessions([pin, .. Items.Where(item => !item.Is(pin.MachineId, pin.Id))]);
    }

    public PinnedSessions Unpin(string id)
    {
        return Unpin(null, id);
    }

    public PinnedSessions Unpin(string? machineId, string id)
    {
        return new PinnedSessions(Items.Where(item => !item.Is(machineId, id)));
    }

    /// <summary>Without the pins of <paramref name="machineId" /> (a server forgotten here).</summary>
    public PinnedSessions WithoutMachine(string machineId)
    {
        return new PinnedSessions(Items.Where(item => item.MachineId != machineId));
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