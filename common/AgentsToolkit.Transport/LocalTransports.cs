namespace AgentsToolkit.Transport;

public static class LocalTransports
{
    /// <summary>The OS's channel for a folder: the pipe named after it, or the socket file in it.</summary>
    public static ILocalTransport For(string directory, string socketName = UnixSocketTransport.DefaultSocketName)
    {
        return For(OperatingSystem.IsWindows(), directory, socketName);
    }

    /// <summary>A named pipe when <paramref name="windows" />, else a Unix domain socket.</summary>
    public static ILocalTransport For(bool windows, string directory,
        string socketName = UnixSocketTransport.DefaultSocketName)
    {
        return windows ? new NamedPipeTransport(directory) : new UnixSocketTransport(directory, socketName);
    }
}
