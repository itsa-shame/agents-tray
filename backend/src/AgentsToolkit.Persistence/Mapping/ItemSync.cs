using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Mapping;

/// <summary>
///     Brings a repository to the wanted items with the fewest writes: deletes what is no longer wanted, creates what is
///     new, updates what changed (compared by value), then reorders an ordered repository when its order would differ.
/// </summary>
internal static class ItemSync
{
    public static void Apply<TItem, TKey>(IRepository<TItem, TKey> repository, IEnumerable<TItem> wanted,
        Func<TItem, TKey> keyOf)
        where TItem : class
        where TKey : notnull
    {
        var target = wanted.DistinctBy(keyOf).ToList();
        var targetKeys = target.Select(keyOf).ToList();
        var wantedKeys = targetKeys.ToHashSet();
        var stored = repository.FindAll().DistinctBy(keyOf).ToList();
        var storedByKey = stored.ToDictionary(keyOf);

        foreach (var key in storedByKey.Keys.Where(key => !wantedKeys.Contains(key))) repository.Delete(key);

        foreach (var item in target)
            if (!storedByKey.TryGetValue(keyOf(item), out var previous)) repository.Create(item);
            else if (!Equals(previous, item)) repository.Update(item);

        if (repository is not IOrderedRepository<TItem, TKey> ordered) return;

        // Created items go last, kept ones keep their order: reorder only when that is not the wanted order.
        var resulting = stored.Select(keyOf).Where(wantedKeys.Contains)
            .Concat(targetKeys.Where(key => !storedByKey.ContainsKey(key)));
        if (!resulting.SequenceEqual(targetKeys)) ordered.Reorder(targetKeys);
    }
}
