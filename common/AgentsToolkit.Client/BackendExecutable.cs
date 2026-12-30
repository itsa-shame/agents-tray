namespace AgentsToolkit.Client;

/// <summary>The backend's executable: <c>agents-toolkit-backend</c> beside the CLI (and, where the app carries it, the app).</summary>
public static class BackendExecutable
{
    public const string Name = "agents-toolkit-backend";

    /// <summary>The backend in <paramref name="folder" />, with the OS's extension.</summary>
    public static string In(string folder)
    {
        return Path.Combine(folder, OperatingSystem.IsWindows() ? Name + ".exe" : Name);
    }

    /// <summary>The backend beside a file (the CLI the app runs agents through).</summary>
    public static string Beside(string file)
    {
        return In(Path.GetDirectoryName(Path.GetFullPath(file)) ?? ".");
    }
}
