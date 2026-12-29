using AgentsTray.Client;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Mcp;

/// <summary>
///     The running backend for one tool call. The server never starts a backend: without the tray nobody would see what an
///     agent opened, and the backend must be free to end between calls.
/// </summary>
internal sealed class TrayConnection(string backendDir, ILogger logger)
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);

    /// <exception cref="McpToolException">The tray does not run, or is of another version.</exception>
    public async Task<RemoteBackend> OpenAsync(CancellationToken cancel)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(ConnectTimeout);
        try
        {
            return await RemoteBackend.ConnectAsync(new BackendClientOptions(backendDir, "agents-tray-mcp"), logger,
                timeout.Token).ConfigureAwait(false);
        }
        catch (BackendException error) when (error.Code == BackendErrorCode.Unavailable)
        {
            throw new McpToolException("The Agents tray app is not running. Ask the user to start it.");
        }
        catch (BackendException error)
        {
            throw new McpToolException($"The Agents tray app cannot be used: {error.Message}");
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new McpToolException("The Agents tray app does not answer.");
        }
    }
}
