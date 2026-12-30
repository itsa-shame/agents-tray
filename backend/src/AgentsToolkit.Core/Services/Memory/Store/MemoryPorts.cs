using System.Net;
using System.Net.Sockets;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>Loopback ports for the store: whether one can be listened on now, and a free one.</summary>
public static class MemoryPorts
{
    public static bool IsFree(int port)
    {
        if (port is <= 0 or > IPEndPoint.MaxPort) return false;

        try
        {
            using var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /// <summary>A port the system hands out; another program may take it before the store does (the next start picks again).</summary>
    public static int Free()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
