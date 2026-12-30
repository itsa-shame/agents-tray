using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Client;

/// <summary>The first message on a connection: <see cref="BackendProtocol.Hello" />, answered with the backend's welcome.</summary>
public static class BackendHandshake
{
    /// <summary>The welcome; the connection is disposed when the hello fails.</summary>
    public static async Task<BackendWelcome> HelloAsync(RpcConnection connection, string clientName,
        CancellationToken cancel)
    {
        try
        {
            return await connection.CallAsync<BackendWelcome>(BackendProtocol.Hello,
                new BackendHello(BackendProtocol.Version, clientName, BackendBuild.Current), cancel).ConfigureAwait(false);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
