using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     The local side of a sign-in, <c>claude setup-token</c> or a CLI's install, switch or uninstall on a server
///     (docs/remote-agents/PLAN.md, Launching): the server's backend says what it would run (absolute paths, its
///     variables), and a terminal here runs that through <c>ssh -t</c> with the tray's SSH configuration. When the
///     terminal's command is done the server's next scan shows what changed.
/// </summary>
public sealed class ServerTerminals(MachineRouter router, IRemoteService remote, ILaunchService launches,
    ILogger<ServerTerminals> logger)
{
    /// <param name="what">The log's prefix (sign-in, install…).</param>
    /// <param name="ask">The server's command, asked of its launch API.</param>
    /// <param name="keepWindow">The window stays after the command ended (setup-token's token is read from it).</param>
    /// <param name="subscriptionKey">The subscription whose launch method opens it (a sign-in); null = the default method.</param>
    /// <exception cref="BackendException">
    ///     <see cref="BackendErrorCode.MachineUnavailable" />: the server is not connected (or does not answer), or the
    ///     server's own refusal.
    /// </exception>
    public async Task<LaunchOutcome> OpenAsync(string machineId, string what, AgentKind agent,
        Func<ILaunchApi, Task<LaunchCommand>> ask, bool keepWindow, string? subscriptionKey)
    {
        var link = router.Connected(machineId);
        var command = await MachineRouter.OnServerAsync(link, (backend, _) => ask(backend.Launch),
            MachineRouter.CallTimeout).ConfigureAwait(false);
        if (command.Refusal is { } refusal and not LaunchOutcome.Started)
        {
            logger.LogWarning("{What}: server {Id} refused: {Refusal}", what, machineId, refusal);
            return refusal;
        }

        if (command.Spec is not { } spec) return new LaunchOutcome.Failed("The server named no command.");

        ProcessStartSpec ssh;
        try
        {
            ssh = remote.TerminalCommand(link.Machine, RemoteCommand.Of(spec));
        }
        catch (Exception error) when (error is SshException or ArgumentException or IOException
                                          or UnauthorizedAccessException)
        {
            logger.LogError(error, "{What}: no ssh command for server {Id}", what, machineId);
            return new LaunchOutcome.Failed(error.Message);
        }

        logger.LogInformation("{What}: {Agent} on server {Id} through ssh -t", what, AgentKinds.Code(agent), machineId);
        return launches.OpenCommand(what, agent, ssh, keepWindow, subscriptionKey);
    }
}
