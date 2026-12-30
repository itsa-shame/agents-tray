using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Launch;

/// <summary>
///     The local side of a sign-in or a CLI's install, switch or uninstall on a server
///     (docs/remote-agents/PLAN.md, Launching): the server says what it would run (absolute paths, its variables:
///     <see cref="ServerMachineCommands" />), and a terminal here runs that through <c>ssh -t</c> with the tray's SSH configuration. When the
///     terminal's command is done the server's next scan shows what changed. On Windows the CLI's <c>ssh</c> runs it,
///     which ends with the server's code (Windows' ssh crashes as it exits): the tab closes after a sign-in that worked.
/// </summary>
internal sealed class ServerTerminals(MachineRouter router, IRemoteService remote, ILaunchService launches,
    TrayCli cli, ILogger<ServerTerminals> logger)
{
    private const string CliSsh = "ssh";

    /// <param name="what">The log's prefix (sign-in, install…).</param>
    /// <param name="ask">The server's command, asked of the server.</param>
    /// <param name="subscriptionKey">The subscription whose launch method opens it (a sign-in); null = the default method.</param>
    /// <exception cref="BackendException">
    ///     <see cref="BackendErrorCode.MachineUnavailable" />: the server is not connected (or does not answer), or the
    ///     server's own refusal.
    /// </exception>
    public async Task<LaunchOutcome> OpenAsync(string machineId, string what, AgentKind agent,
        Func<ServerMachineCommands, Task<LaunchCommand>> ask, string? subscriptionKey)
    {
        var server = router.Server(machineId);
        var command = await ask(server.Commands).ConfigureAwait(false);
        if (command.Refusal is { } refusal and not LaunchOutcome.Started)
        {
            logger.LogWarning("{What}: server {Id} refused: {Refusal}", what, machineId, refusal);
            return refusal;
        }

        if (command.Spec is not { } spec) return new LaunchOutcome.Failed("The server named no command.");

        ProcessStartSpec ssh;
        try
        {
            ssh = remote.TerminalCommand(server.Machine, RemoteCommand.Of(spec));
        }
        catch (Exception error) when (error is SshException or ArgumentException or IOException
                                          or UnauthorizedAccessException)
        {
            logger.LogError(error, "{What}: no ssh command for server {Id}", what, machineId);
            return new LaunchOutcome.Failed(error.Message);
        }

        logger.LogInformation("{What}: {Agent} on server {Id} through ssh -t", what, AgentKinds.Code(agent), machineId);
        return launches.OpenCommand(what, agent, Through(cli, ssh), subscriptionKey);
    }

    /// <summary>On Windows the CLI's <c>ssh</c> around ssh's arguments; elsewhere ssh itself.</summary>
    public static ProcessStartSpec Through(TrayCli cli, ProcessStartSpec ssh)
    {
        if (cli.Os != HostOs.Windows) return ssh;

        return new ProcessStartSpec(cli.Path, [CliSsh, "--", .. ssh.Arguments], ssh.Environment,
            ssh.WorkingDirectory);
    }
}
