using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Tests.InMemory;

/// <summary>
///     A store that lives as long as the process: the demo state (screenshots) and tests. Each unit of work works on a
///     copy of the committed items, so an uncommitted one changes nothing.
/// </summary>
public sealed class InMemoryUnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly Lock _gate = new();
    private readonly InMemoryUnitOfWork _committed;

    public InMemoryUnitOfWorkFactory()
    {
        _committed = new InMemoryUnitOfWork(this);
    }

    public IUnitOfWork Begin()
    {
        var work = new InMemoryUnitOfWork(this);
        lock (_gate)
        {
            work.CopyFrom(_committed);
        }

        return work;
    }

    internal void Publish(InMemoryUnitOfWork work)
    {
        lock (_gate)
        {
            _committed.CopyFrom(work);
        }
    }
}
