using Microsoft.EntityFrameworkCore;

namespace AgentsToolkit.Persistence.Repositories;

/// <summary>
///     A repository over one table of <see cref="AppDbContext" />. Reads go to the database untracked; writes are
///     tracked by the context and saved by <see cref="UnitOfWork.Commit" />. The entity converts itself (its
///     <c>To{Model}</c> and <c>From</c>); one whose values are not valid reads as no item.
/// </summary>
internal abstract class EntityRepository<TItem, TKey, TEntity>(AppDbContext context) : IRepository<TItem, TKey>
    where TItem : class
    where TEntity : class
{
    protected AppDbContext Context { get; } = context;

    protected DbSet<TEntity> Entities => Context.Set<TEntity>();

    public IReadOnlyList<TItem> FindAll()
    {
        return StorageGuard.Run(() =>
            Ordered(Entities.AsNoTracking()).AsEnumerable().Select(ToItem).OfType<TItem>().ToList());
    }

    public TItem? FindById(TKey id)
    {
        return StorageGuard.Run(() => FindEntity(id) is { } entity ? ToItem(entity) : null);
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
        StorageGuard.Run(() =>
        {
            if (FindEntity(id) is { } entity) Entities.Remove(entity);
        });
    }

    /// <summary>The order <see cref="FindAll" /> returns entities in; none by default.</summary>
    protected virtual IQueryable<TEntity> Ordered(IQueryable<TEntity> entities)
    {
        return entities;
    }

    /// <summary>A key as the entity's key values, in the order of the table's primary key.</summary>
    protected abstract object[] KeyValues(TKey key);

    protected abstract TKey KeyOf(TItem item);

    /// <summary>The item the entity holds (its <c>To{Model}</c>); null when one of its values is not valid.</summary>
    protected abstract TItem? ToItem(TEntity entity);

    /// <summary>The entity of an item (its <c>From</c>).</summary>
    protected abstract TEntity ToEntity(TItem item);

    /// <summary>Writes <paramref name="written" /> over the entity tracked under the same key.</summary>
    protected virtual void Overwrite(TEntity entity, TEntity written)
    {
        Context.Entry(entity).CurrentValues.SetValues(written);
    }

    protected virtual void Add(TEntity written)
    {
        Entities.Add(written);
    }

    /// <summary>The entity under the key: tracked by this unit of work already, else read from the database.</summary>
    protected TEntity? FindEntity(TKey id)
    {
        return Entities.Find(KeyValues(id));
    }

    private void Write(TItem item)
    {
        StorageGuard.Run(() =>
        {
            var written = ToEntity(item);
            if (FindEntity(KeyOf(item)) is { } entity)
                Overwrite(entity, written);
            else
                Add(written);
        });
    }
}
