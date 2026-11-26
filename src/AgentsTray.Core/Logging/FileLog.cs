namespace AgentsTray.Core.Logging;

/// <summary>A small append-only log with one rotated backup. Never logs tokens.</summary>
public sealed class FileLog(string path, long maxBytes = 1_000_000)
{
    private readonly Lock _gate = new();

    public string Path { get; } = path;

    public void Info(string message) => Write("INFO", message, null);

    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} {level} {message}"
            + (exception is null ? "" : $" | {exception.GetType().Name}: {exception.Message}")
            + Environment.NewLine;
        try
        {
            lock (_gate)
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
                RotateIfLarge();
                File.AppendAllText(Path, line);
            }
        }
        catch (IOException)
        {
            // Logging must never break the caller; there is nowhere left to report this.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    private void RotateIfLarge()
    {
        var info = new FileInfo(Path);
        if (info.Exists && info.Length > maxBytes)
        {
            File.Move(Path, Path + ".1", overwrite: true);
        }
    }
}
