using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Tests;

/// <summary>A migrated database in a temp folder, with units of work over it.</summary>
internal sealed class TestDatabase : IDisposable
{
    public TempDir Dir { get; }

    public AppDatabase Database { get; }

    public IUnitOfWorkFactory Factory { get; }

    public string File => Database.FilePath;

    public TestDatabase()
    {
        Dir = new TempDir();
        Database = new AppDatabase(Dir.Combine("agents-tray.db"));
        Database.Migrate();
        Factory = new UnitOfWorkFactory(Database);
    }

    public void Dispose()
    {
        Dir.Dispose();
    }

    /// <summary>Runs <paramref name="write" /> in a unit of work and commits it.</summary>
    public void Commit(Action<IUnitOfWork> write)
    {
        using var work = Factory.Begin();
        write(work);
        work.Commit();
    }

    public T Read<T>(Func<IUnitOfWork, T> read)
    {
        using var work = Factory.Begin();
        return read(work);
    }
}
