namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     config's folder mappings: local folders and their copies on servers (folder_mappings), ordered by machine, then
///     local folder, so that equal sets compare equal whatever order they were read in. A mapping of this computer is
///     left out: it has no copy. Immutable, compared by value.
/// </summary>
public sealed class FolderMappings : IEquatable<FolderMappings>
{
    public IReadOnlyList<FolderMapping> Items { get; }

    public bool IsEmpty => Items.Count == 0;

    /// <summary>More mappings than this are dropped where they are read.</summary>
    public const int MaxMappings = 200;

    public static readonly FolderMappings None = new([]);

    /// <summary>The mappings, each key once (the first one kept), those of this computer left out.</summary>
    public FolderMappings(IEnumerable<FolderMapping> items)
    {
        Items = items.Where(mapping => !MachineIds.IsLocal(mapping.MachineId))
            .DistinctBy(mapping => mapping.Key)
            .Take(MaxMappings)
            .OrderBy(mapping => mapping.MachineId, StringComparer.Ordinal)
            .ThenBy(mapping => mapping.LocalFolder, StringComparer.Ordinal)
            .ToList();
    }

    public bool Equals(FolderMappings? other)
    {
        return other is not null && Items.SequenceEqual(other.Items);
    }

    public FolderMapping? Find(FolderMappingKey key)
    {
        return Items.FirstOrDefault(mapping => mapping.Key == key);
    }

    /// <summary>The mappings of one machine.</summary>
    public IReadOnlyList<FolderMapping> Of(string machineId)
    {
        return Items.Where(mapping => mapping.MachineId == machineId).ToList();
    }

    /// <summary>The mapping in place of the one with its key, else added.</summary>
    public FolderMappings With(FolderMapping mapping)
    {
        return new FolderMappings([mapping, .. Items.Where(item => item.Key != mapping.Key)]);
    }

    public FolderMappings Without(FolderMappingKey key)
    {
        return new FolderMappings(Items.Where(mapping => mapping.Key != key));
    }

    /// <summary>Without every mapping of the machine (the machine is removed).</summary>
    public FolderMappings WithoutMachine(string machineId)
    {
        return new FolderMappings(Items.Where(mapping => mapping.MachineId != machineId));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as FolderMappings);
    }

    public override int GetHashCode()
    {
        return Items.Aggregate(Items.Count, (hash, mapping) => HashCode.Combine(hash, mapping));
    }

    public static bool operator ==(FolderMappings? left, FolderMappings? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(FolderMappings? left, FolderMappings? right)
    {
        return !(left == right);
    }
}
