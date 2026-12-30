using AgentsToolkit.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentsToolkit.Persistence.Repositories;

/// <summary>
///     A repository over an ordered table: entities read by <see cref="IPositionedEntity.Position" />, a new one goes
///     after the last one, an update keeps the entity's place, and <see cref="Reorder" /> renumbers from 0.
/// </summary>
internal abstract class OrderedEntityRepository<TItem, TKey, TEntity>(AppDbContext context)
    : EntityRepository<TItem, TKey, TEntity>(context), IOrderedRepository<TItem, TKey>
    where TItem : class
    where TEntity : class, IPositionedEntity
{
    /// <summary>The place of the next new entity: after the last one stored or added in this unit of work.</summary>
    private int? _nextPosition;

    public void Reorder(IReadOnlyList<TKey> keys)
    {
        StorageGuard.Run(() =>
        {
            for (var position = 0; position < keys.Count; position++)
                if (FindEntity(keys[position]) is { } entity && entity.Position != position)
                    entity.Position = position;
        });
    }

    protected override IQueryable<TEntity> Ordered(IQueryable<TEntity> entities)
    {
        return entities.OrderBy(entity => EF.Property<int>(entity, nameof(IPositionedEntity.Position)));
    }

    protected override void Overwrite(TEntity entity, TEntity written)
    {
        written.Position = entity.Position;
        base.Overwrite(entity, written);
    }

    protected override void Add(TEntity written)
    {
        _nextPosition ??=
            (Entities.Max(entity => (int?)EF.Property<int>(entity, nameof(IPositionedEntity.Position))) ?? -1) + 1;
        written.Position = _nextPosition.Value;
        _nextPosition++;
        base.Add(written);
    }
}
