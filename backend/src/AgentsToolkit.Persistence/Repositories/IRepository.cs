using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Repositories;

/// <summary>
///     The stored items of one kind, by key. Writes are kept by the unit of work the repository belongs to until its
///     <see cref="IUnitOfWork.Commit" />. Create and Update both write the item under its key, whatever is there: a
///     row the read skipped as not valid is overwritten instead of failing the commit.
/// </summary>
public interface IRepository<TItem, in TKey>
    where TItem : class
{
    /// <summary>Every valid item; an ordered repository returns them in their order.</summary>
    IReadOnlyList<TItem> FindAll();

    /// <summary>The item under <paramref name="id" />, or null when there is none or it is not valid.</summary>
    TItem? FindById(TKey id);

    /// <summary>Adds the item; an ordered repository puts it last.</summary>
    void Create(TItem item);

    /// <summary>Replaces the item under its key; an ordered repository keeps its place.</summary>
    void Update(TItem item);

    /// <summary>Removes the item under <paramref name="id" />; nothing when there is none.</summary>
    void Delete(TKey id);
}
