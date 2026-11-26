using System.Text;

namespace AgentsTray.Core.IO;

/// <summary>
/// Files shared between the tray app and the status-line helper: writers replace a file in one
/// step, readers open it so that a concurrent replace does not fail.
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
        var directory = Path.GetDirectoryName(path) ?? throw new ArgumentException("The path has no directory.", nameof(path));
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        File.WriteAllText(temp, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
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
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(source, target, overwrite: true);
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
}

/// <summary>Reads the last part of a text file that other programs keep appending to.</summary>
internal static class TailReader
{
    public static (IReadOnlyList<string> Lines, long Size) Read(string path, int maxBytes)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var size = stream.Length;
        var start = Math.Max(0, size - maxBytes);
        stream.Seek(start, SeekOrigin.Begin);
        var buffer = new byte[size - start];
        stream.ReadExactly(buffer);
        var lines = Encoding.UTF8.GetString(buffer)
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .ToList();
        // A slice that starts mid-file starts mid-line.
        return (start > 0 && lines.Count > 0 ? lines[1..] : lines, size);
    }
}
