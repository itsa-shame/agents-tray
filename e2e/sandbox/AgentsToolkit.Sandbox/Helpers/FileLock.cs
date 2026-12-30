namespace AgentsToolkit.Sandbox.Helpers;

/// <summary>
///     An exclusive lock between the stand-ins' processes over one file's update (a fake server's state, its call log):
///     a lock file opened with no sharing, tried again while another process holds it. Several stand-ins of one test run
///     at once (a relay, an attach, Mutagen's daemon), each a process of its own.
/// </summary>
public sealed class FileLock : IDisposable
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(15);

    private readonly FileStream _stream;

    private FileLock(FileStream stream)
    {
        _stream = stream;
    }

    public void Dispose()
    {
        _stream.Dispose();
    }

    /// <summary>The lock of <paramref name="file" /> (<c>&lt;file&gt;.lock</c>), waited for.</summary>
    /// <exception cref="IOException">Another process held it for longer than the wait.</exception>
    public static FileLock For(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var deadline = DateTime.UtcNow + Wait;
        while (true)
        {
            try
            {
                return new FileLock(new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite,
                    FileShare.None));
            }
            catch (IOException) when (DateTime.UtcNow < deadline)
            {
                Thread.Sleep(Pause);
            }
            catch (UnauthorizedAccessException) when (DateTime.UtcNow < deadline)
            {
                // Windows reports a lock file another process is deleting this way: try again.
                Thread.Sleep(Pause);
            }
        }
    }
}
