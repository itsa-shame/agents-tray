namespace AgentsToolkit.Sandbox.Storage.Servers;

/// <summary>
///     Paths as the fake server names them. The tray takes a server's paths for POSIX paths (a copy's folder, an agent's
///     executable): on macOS and Linux the service user's home is the fake home itself, so a path means the same on both
///     sides; on Windows the server calls its home <see cref="WindowsHome" /> and its paths below it are the fake home's.
///     A relative path is relative to the home, where ssh starts a command.
/// </summary>
public static class ServerPaths
{
    /// <summary>The service user's home as a server on Windows names it.</summary>
    public const string WindowsHome = "/home/agents-toolkit";

    /// <summary>The home as the server names it.</summary>
    public static string Home(FakeServer server)
    {
        return OperatingSystem.IsWindows() ? WindowsHome : server.Home;
    }

    /// <summary>The file on this computer's disk that a server path names.</summary>
    public static string OnDisk(FakeServer server, string serverPath)
    {
        if (!OperatingSystem.IsWindows())
            return serverPath.StartsWith('/') ? serverPath : Path.Combine(server.Home, serverPath);

        if (serverPath == WindowsHome) return server.Home;
        if (serverPath.StartsWith(WindowsHome + "/", StringComparison.Ordinal))
            return Path.Combine(server.Home, serverPath[(WindowsHome.Length + 1)..].Replace('/', '\\'));

        return serverPath.StartsWith('/')
            ? Path.Combine(server.Root, "rootfs", serverPath.TrimStart('/').Replace('/', '\\'))
            : Path.Combine(server.Home, serverPath.Replace('/', '\\'));
    }

    /// <summary>The server's name of a file under the fake home (the inverse of <see cref="OnDisk" />).</summary>
    public static string ToServer(FakeServer server, string diskPath)
    {
        if (!OperatingSystem.IsWindows()) return diskPath;

        var relative = Path.GetRelativePath(server.Home, diskPath);
        if (relative == ".") return WindowsHome;
        return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)
            ? diskPath.Replace('\\', '/')
            : WindowsHome + "/" + relative.Replace('\\', '/');
    }
}
