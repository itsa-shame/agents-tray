using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Repositories;

/// <summary>A repository whose items keep an order: subscriptions, pins, history folders, launch configurations.</summary>
public interface IOrderedRepository<TItem, TKey> : IRepository<TItem, TKey>
    where TItem : class
{
    /// <summary>Puts the items in the order of <paramref name="keys" />; an item not listed keeps its place after them.</summary>
    void Reorder(IReadOnlyList<TKey> keys);
}
