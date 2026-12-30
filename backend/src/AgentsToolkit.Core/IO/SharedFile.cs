using System.Text;

namespace AgentsToolkit.Core.IO;

/// <summary>
///     Files shared between the tray app and the status-line helper: writers replace a file in one
///     step, readers open it so that a concurrent replace does not fail.
/// </summary>
public static class SharedFile
{
    private const int ReplaceAttempts = 4;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(25);

    public static string ReadAllText(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>Writes a temp file next to the target, then moves it over the target.</summary>
    public static void WriteAllTextAtomic(string path, string content)
    {
        WriteAllBytesAtomic(path, new UTF8Encoding(false).GetBytes(content));
    }

    /// <summary>Writes a temp file next to the target, then moves it over the target.</summary>
    public static void WriteAllBytesAtomic(string path, byte[] content)
    {
        var directory = Path.GetDirectoryName(path) ??
                        throw new ArgumentException("The path has no directory.", nameof(path));
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        File.WriteAllBytes(temp, content);
        try
        {
            ReplaceWithRetry(temp, path);
        }
        catch
        {
            TryDelete(temp);
            throw;
        }
    }

    public static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void ReplaceWithRetry(string source, string target)
    {
        for (var attempt = 1;; attempt++)
            try
            {
                File.Move(source, target, true);
                return;
            }
            catch (IOException) when (attempt < ReplaceAttempts)
            {
                // A reader that did not allow sharing has the target open for a moment.
                Thread.Sleep(RetryDelay);
            }
            catch (UnauthorizedAccessException) when (attempt < ReplaceAttempts)
            {
                Thread.Sleep(RetryDelay);
            }
    }
}