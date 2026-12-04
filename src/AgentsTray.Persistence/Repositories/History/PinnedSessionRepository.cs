using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Entities.History;

namespace AgentsTray.Persistence.Repositories.History;

/// <summary>pinned_sessions, by session id, the latest pin first.</summary>
internal sealed class PinnedSessionRepository(AppDbContext context)
    : OrderedEntityRepository<PinnedSession, string, PinnedSessionEntity>(context), IPinnedSessionRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(PinnedSession item)
    {
        return item.Id;
    }

    protected override PinnedSession? ToItem(PinnedSessionEntity entity)
    {
        return entity.ToPinnedSession();
    }

    protected override PinnedSessionEntity ToEntity(PinnedSession item)
    {
        return PinnedSessionEntity.From(item);
    }
}
