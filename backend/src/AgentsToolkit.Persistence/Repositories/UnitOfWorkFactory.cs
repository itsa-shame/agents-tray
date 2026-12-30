namespace AgentsToolkit.Persistence.Repositories;

/// <summary>Units of work over the app's SQLite database; migrate it (<see cref="AppDatabase.Migrate" />) first.</summary>
public sealed class UnitOfWorkFactory(AppDatabase database) : IUnitOfWorkFactory
{
    public IUnitOfWork Begin()
    {
        return new UnitOfWork(database.CreateContext());
    }
}
