using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Persistence.Entities.History;

namespace AgentsToolkit.Persistence.Repositories.History;

/// <summary>pinned_sessions, by <see cref="PinnedSession.Key" /> (machine and session), the latest pin first.</summary>
internal sealed class PinnedSessionRepository(AppDbContext context)
    : OrderedEntityRepository<PinnedSession, string, PinnedSessionEntity>(context), IPinnedSessionRepository
{
    protected override object[] KeyValues(string key)
    {
        var separator = key.IndexOf('/');
        return separator < 0 ? [MachineIds.Local, key] : [key[..separator], key[(separator + 1)..]];
    }

    protected override string KeyOf(PinnedSession item)
    {
        return item.Key;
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
