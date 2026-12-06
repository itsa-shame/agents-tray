namespace AgentsTray.BackendHost;

/// <summary>
///     One backend per folder: the lock file held open without sharing for the process's life (the system lets it go
///     when the process ends, however it ends).
/// </summary>
public sealed class BackendLock : IDisposable
{
    public const string FileName = "backend.lock";

    private readonly FileStream _file;

    private BackendLock(FileStream file)
    {
        _file = file;
    }

    public void Dispose()
    {
        _file.Dispose();
    }

    /// <summary>The lock, or null when another backend holds it.</summary>
    public static BackendLock? TryAcquire(string directory)
    {
        Directory.CreateDirectory(directory);
        try
        {
            return new BackendLock(new FileStream(Path.Combine(directory, FileName), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None));
        }
        catch (IOException)
        {
            return null;
        }
    }
}
