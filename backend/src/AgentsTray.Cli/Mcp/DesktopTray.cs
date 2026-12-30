using AgentsTray.Client;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Mcp;

/// <summary>
///     The running backend for one tool call. The server never starts a backend: without the tray nobody would see what an
///     agent opened, and the backend must be free to end between calls.
/// </summary>
internal sealed class DesktopTray(string backendDir, ILogger logger) : ITray
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);

    public async Task<ITrayLink> OpenAsync(CancellationToken cancel)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(ConnectTimeout);
        try
        {
            return new Link(await RemoteBackend.ConnectAsync(new BackendClientOptions(backendDir, "agents-tray-mcp"),
                logger, timeout.Token).ConfigureAwait(false));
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

    private sealed class Link(RemoteBackend backend) : ITrayLink
    {
        public Targets Targets => Targets.Of(backend.State);

        public ValueTask DisposeAsync()
        {
            return backend.DisposeAsync();
        }

        public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt)
        {
            return backend.Launch.OpenSessionAsync(request, prompt);
        }

        public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt)
        {
            return backend.Launch.RunHeadlessAsync(request, prompt, Environment.ProcessId);
        }

        public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
        {
            return backend.Launch.HeadlessRunAsync(id, waitSeconds);
        }

        public Task<HeadlessRun> StopHeadlessAsync(string id)
        {
            return backend.Launch.StopHeadlessAsync(id);
        }
    }
}
