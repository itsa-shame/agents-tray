namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     config's machines: the servers added in the settings, in the order they were added (machines). This computer is
///     never among them: it always exists, so it is not stored. Immutable, compared by value.
/// </summary>
public sealed class StoredMachines : IEquatable<StoredMachines>
{
    public IReadOnlyList<Machine> Items { get; }

    public bool IsEmpty => Items.Count == 0;

    /// <summary>More servers than this are dropped where they are read.</summary>
    public const int MaxMachines = 32;

    public static readonly StoredMachines None = new([]);

    /// <summary>The servers, each id once (the first one kept), this computer left out.</summary>
    public StoredMachines(IEnumerable<Machine> items)
    {
        Items = items.Where(machine => !machine.IsLocal)
            .DistinctBy(machine => machine.Id, StringComparer.Ordinal)
            .Take(MaxMachines)
            .ToList();
    }

    public bool Equals(StoredMachines? other)
    {
        return other is not null && Items.SequenceEqual(other.Items);
    }

    public Machine? Find(string? id)
    {
        return id is null ? null : Items.FirstOrDefault(machine => machine.Id == id);
    }

    /// <summary>The machine in place of the one with its id, else added last.</summary>
    public StoredMachines With(Machine machine)
    {
        return Find(machine.Id) is null
            ? new StoredMachines([.. Items, machine])
            : new StoredMachines(Items.Select(item => item.Id == machine.Id ? machine : item));
    }

    public StoredMachines Without(string id)
    {
        return new StoredMachines(Items.Where(machine => machine.Id != id));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as StoredMachines);
    }

    public override int GetHashCode()
    {
        return Items.Aggregate(Items.Count, (hash, machine) => HashCode.Combine(hash, machine));
    }

    public static bool operator ==(StoredMachines? left, StoredMachines? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(StoredMachines? left, StoredMachines? right)
    {
        return !(left == right);
    }
}
