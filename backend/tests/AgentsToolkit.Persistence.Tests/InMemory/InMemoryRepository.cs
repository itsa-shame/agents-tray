using System.Collections.Immutable;
using AgentsToolkit.Persistence.Mapping;
using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Tests.InMemory;

/// <summary>
///     Items in a list, in order: a new item goes last, an update keeps its place. Every repository here is ordered;
///     the interface a unit of work exposes decides whether the order is part of the contract.
/// </summary>
internal class InMemoryRepository<TItem, TKey>(Func<TItem, TKey> keyOf) : IOrderedRepository<TItem, TKey>
    where TItem : class
{
    private ImmutableList<TItem> _items = [];

    public IReadOnlyList<TItem> FindAll()
    {
        return _items;
    }

    public TItem? FindById(TKey id)
    {
        return _items.Find(item => Has(item, id));
    }

    public void Create(TItem item)
    {
        Write(item);
    }

    public void Update(TItem item)
    {
        Write(item);
    }

    public void Delete(TKey id)
    {
        _items = _items.RemoveAll(item => Has(item, id));
    }

    public void Reorder(IReadOnlyList<TKey> keys)
    {
        var listed = keys.Select(FindById).OfType<TItem>().ToList();
        _items = [.. listed, .. _items.Except(listed)];
    }

    /// <summary>Takes the items of <paramref name="source" />: a unit of work's copy, or its commit.</summary>
    public void CopyFrom(InMemoryRepository<TItem, TKey> source)
    {
        _items = source._items;
    }

    private void Write(TItem item)
    {
        var index = _items.FindIndex(existing => Has(existing, keyOf(item)));
        _items = index >= 0 ? _items.SetItem(index, item) : _items.Add(item);
    }

    private bool Has(TItem item, TKey id)
    {
        return EqualityComparer<TKey>.Default.Equals(keyOf(item), id);
    }
}
