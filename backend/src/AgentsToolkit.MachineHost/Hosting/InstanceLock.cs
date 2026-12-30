namespace AgentsToolkit.MachineHost.Hosting;

/// <summary>
///     One process per folder (a backend, or a server part): the lock file held open without sharing for the process's life (the system lets it go
///     when the process ends, however it ends).
/// </summary>
public sealed class InstanceLock : IDisposable
{
    public const string FileName = "backend.lock";

    private readonly FileStream _file;

    private InstanceLock(FileStream file)
    {
        _file = file;
    }

    public void Dispose()
    {
        _file.Dispose();
    }

    /// <summary>The lock, or null when another process holds it.</summary>
    public static InstanceLock? TryAcquire(string directory)
    {
        Directory.CreateDirectory(directory);
        try
        {
            return new InstanceLock(new FileStream(Path.Combine(directory, FileName), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None));
        }
        catch (IOException)
        {
            return null;
        }
    }
}
