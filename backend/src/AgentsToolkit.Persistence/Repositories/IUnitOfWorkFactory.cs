namespace AgentsToolkit.Persistence.Repositories;

/// <summary>Where units of work come from: the SQLite database, or memory (a demo state, tests).</summary>
public interface IUnitOfWorkFactory
{
    IUnitOfWork Begin();
}
