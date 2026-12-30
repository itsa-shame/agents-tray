namespace AgentsToolkit.Cli.Tests;

/// <summary>A new empty folder under the temp folder, deleted with everything in it at the end of the test.</summary>
public sealed class TempDir : IDisposable
{
    public string Path { get; }

    public TempDir()
    {
        // /tmp on macOS and Linux: macOS's own temp folder is long, and the app's socket inside a home made here
        // (Library/Application Support/AgentsToolkit/instance/app.sock) must stay within 104 characters.
        var root = OperatingSystem.IsWindows() ? System.IO.Path.GetTempPath() : "/tmp";
        Path = System.IO.Path.Combine(root, "atc-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(Path);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, true);
        }
        catch (IOException)
        {
            // A file still open by a failed test; the OS temp cleanup will take it.
        }
    }

    public string Combine(params string[] parts)
    {
        return System.IO.Path.Combine([Path, .. parts]);
    }
}
