using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>
///     The server's part for one tool call of an agent on that server (docs/open-session/PLAN.md, step 8). It reaches this
///     server only: nothing here leads to the user's computer. The part runs while a session of the tray's tmux does, so
///     it is there for every agent the tray started.
/// </summary>
internal sealed class ServerTray(string instanceDir, ILogger logger) : ITray
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);

    public async Task<ITrayLink> OpenAsync(CancellationToken cancel)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(ConnectTimeout);
        RpcConnection? connection = null;
        try
        {
            var stream = LocalTransports.For(instanceDir, BackendProtocol.SocketName).Connect() ??
                         throw new McpToolException(
                             "The tray's part does not run on this server. It runs with the sessions the user starts from the tray.");
            connection = new RpcConnection(stream);
            connection.Start();
            var welcome = await connection.CallAsync<MachineWelcome>(MachineProtocol.Hello,
                new MachineHello(MachineProtocol.Version, BackendBuild.Current), timeout.Token).ConfigureAwait(false);
            if (welcome.Protocol != MachineProtocol.Version)
                throw new McpToolException("The tray's part on this server is of another version. It is replaced once the sessions of the old one ended.");

            return new Link(connection, welcome.State);
        }
        catch (Exception error)
        {
            if (connection is not null) await connection.DisposeAsync().ConfigureAwait(false);
            logger.LogDebug(error, "mcp: no connection to the server's part");
            switch (error)
            {
                case BackendException or IOException or UnauthorizedAccessException:
                    throw new McpToolException($"The tray's part on this server cannot be used: {error.Message}");
                case OperationCanceledException when !cancel.IsCancellationRequested:
                    throw new McpToolException("The tray's part on this server does not answer.");
                default:
                    throw;
            }
        }
    }

    private sealed class Link(RpcConnection machine, MachineState state) : ITrayLink
    {
        public Targets Targets => Targets.Of(state);

        public ValueTask DisposeAsync()
        {
            return machine.DisposeAsync();
        }

        public async Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send)
        {
            var opened = await machine.CallAsync<OpenedSession>(MachineProtocol.LaunchesOpenSession,
                RpcArgs.Of("request", request, "prompt", prompt, "send", send)).ConfigureAwait(false);
            return opened.Ticket is { } ticket
                ? opened with
                {
                    Prompt = await machine.CallAsync<PromptOutcome>(MachineProtocol.LaunchesPrompt,
                        RpcArgs.Of("ticket", ticket)).ConfigureAwait(false)
                }
                : opened;
        }

        public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt)
        {
            return machine.CallAsync<HeadlessRun>(MachineProtocol.LaunchesRunHeadless,
                RpcArgs.Of("request", request, "prompt", prompt, "caller", Environment.ProcessId));
        }

        public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
        {
            return machine.CallAsync<HeadlessRun>(MachineProtocol.LaunchesHeadlessRun,
                RpcArgs.Of("id", id, "waitSeconds", waitSeconds));
        }

        public Task<HeadlessRun> StopHeadlessAsync(string id)
        {
            return machine.CallAsync<HeadlessRun>(MachineProtocol.LaunchesStopHeadless, RpcArgs.Of("id", id));
        }
    }
}
