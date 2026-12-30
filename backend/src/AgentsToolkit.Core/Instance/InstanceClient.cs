using AgentsToolkit.Core.Instance.Protocol;
using AgentsToolkit.Transport;

namespace AgentsToolkit.Core.Instance;

/// <summary>
///     The end of the instance channel that is not the app: a second start passing on --show or --exit (the test
///     engine's exit too).
/// </summary>
public sealed class InstanceClient(ILocalTransport transport)
{
    /// <summary>Tells the running app something; false when none listens.</summary>
    public bool Signal(InstanceMessage message)
    {
        using var connection = transport.Connect();
        if (connection is null) return false;

        try
        {
            // Written synchronously: a head's UI thread calls this before its UI runs.
            InstanceProtocol.WriteLine(connection, InstanceProtocol.Encode(message));
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
