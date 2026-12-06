using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Instance.Transports;

public static class InstanceTransports
{
    /// <summary>The instance channel of the OS for an instance folder (<see cref="Paths.AppPaths.InstanceDir" />).</summary>
    public static IInstanceTransport For(HostOs os, string directory)
    {
        return os == HostOs.Windows ? new NamedPipeTransport(directory) : new UnixSocketTransport(directory);
    }
}
