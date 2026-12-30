using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>
///     A server's sessions for agents: the launch's tmux session made by the CLI's <c>attach --detached</c>, named by the
///     launch's ticket. No terminal shows it until one attaches: the backend that asked for it opens one, and a session an
///     agent there asked for waits on the card as detached.
/// </summary>
/// <param name="cli">The server's CLI.</param>
public sealed class TmuxSessions(IAgentsService agents, string cli, ICommandRunner commands, ILogger<TmuxSessions> logger)
{
    public Task<LaunchOutcome> OpenAsync(LaunchRequest request)
    {
        return Task.Run(() => Open(request));
    }

    private LaunchOutcome Open(LaunchRequest request)
    {
        if (!Directory.Exists(request.Folder)) return new LaunchOutcome.FolderMissing(request.Folder);
        if (agents.Find(request.Agent).FindExecutable() is null)
            return new LaunchOutcome.AgentNotFound(request.Agent, AgentKinds.Code(request.Agent));

        var run = new RunRequest(request.Agent, request.AccountId, request.ResumeSessionId, request.Folder, false,
            request.ConfigId);
        var made = commands.Run(AttachCommands.Detached(cli, request.Ticket!, run));
        if (made.Succeeded) return new LaunchOutcome.Started(request.Ticket);

        var problem = (made.Error.Length > 0 ? made.Error : made.Output).Trim();
        logger.LogError("open session: no tmux session {Launch} (exit {Code}): {Problem}", request.Ticket, made.ExitCode,
            problem);
        return new LaunchOutcome.Failed(problem.Length > 0 ? problem : $"tmux did not start (exit {made.ExitCode}).");
    }
}
