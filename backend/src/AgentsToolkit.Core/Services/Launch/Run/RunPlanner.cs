using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Core.Services.Installations.Helpers;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Launch.Run;

/// <summary>
///     From a run request and what the tray app's settings say about it to the agent's process: the chosen install (else
///     the agent's own search), a subscription's own folder (Claude's CLAUDE_CONFIG_DIR, Codex's CODEX_HOME, Antigravity's
///     --gemini_dir), the launch
///     configuration checked again, the agent's telemetry off as the settings say (<see cref="TelemetryOptOut" />), Claude
///     in Chrome on for a Claude subscription with a browser profile, and
///     the Antigravity CLI's updater off while its updates are frozen. On a server the agent's notes are written first and
///     Codex without a configuration gets its sandbox with requests (<see cref="ServerAgentNotes" />).
/// </summary>
/// <param name="logger">The run's own lines: a configuration left out is reported there.</param>
/// <param name="server">The server's account the agent runs as; null on this computer.</param>
public sealed class RunPlanner(
    IAgentsService agents,
    AppPaths paths,
    IUserEnvironment userEnvironment,
    ILogger logger,
    ServerAgentNotes? server = null)
{
    /// <summary>The agent's process; throws <see cref="RunRefusedException" /> when it cannot start.</summary>
    public ProcessStartSpec Plan(RunRequest request, LaunchSettings settings)
    {
        var agent = agents.Find(request.Agent);
        var executable = LaunchChoice.Executable(agent, settings.Pref)
                         ?? throw new RunRefusedException(
                             $"{AgentKinds.DisplayName(request.Agent)} ({agent.CommandName}) was not found in its install folder or on PATH.");

        string? accountFolder;
        try
        {
            accountFolder = FolderFor(settings.Account, request.Agent, request.AccountId);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new RunRefusedException(error.Message, error);
        }

        var config = LaunchConfigFor(request, settings.Configs);
        if (server is not null && !request.SignIn)
        {
            server.Write(request.Agent, accountFolder, logger);
            config ??= ServerAgentNotes.DefaultConfig(request.Agent);
        }

        var spec = AgentCommand.For(request.Agent, executable, request.Folder, request.AccountId,
            request.ResumeId, request.SignIn, accountFolder, config, request.DeviceAuth);
        spec = TelemetryOptOut.Apply(spec, request.Agent, settings.Telemetry);
        if (request.Agent == AgentKind.Claude && !request.SignIn && settings.Browser is not null)
            spec = ClaudeCommand.WithBrowser(spec);

        return LaunchChoice.WithFreeze(spec, request.Agent, userEnvironment);
    }

    /// <summary>
    ///     The folder of a subscription besides the main one (created if missing); null for the main one, which is the
    ///     agent's own.
    /// </summary>
    /// <param name="account">The subscription with <paramref name="accountId" />, if there is one.</param>
    private string? FolderFor(Account? account, AgentKind agent, string accountId)
    {
        if (TerminalCommands.IsMainAccount(agent, accountId)) return null;

        if (account is null || account.Agent != agent)
            throw new RunRefusedException(
                $"The {AgentKinds.DisplayName(agent)} subscription '{accountId}' is not set up in the tray app.");

        var folder = paths.FolderFor(agent, accountId);
        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>The configuration asked for, checked again here; one that is gone or broken is reported and left out.</summary>
    /// <param name="configs">The agent's configurations (asked for along with the configuration).</param>
    private LaunchConfig? LaunchConfigFor(RunRequest request, IReadOnlyList<LaunchConfig>? configs)
    {
        if (request.ConfigId is not { } id) return null;

        var items = configs ?? [];
        if (items.FirstOrDefault(config => config.Id == id) is not { } launch)
        {
            logger.LogWarning("The configuration '{Id}' no longer exists; starting without it.", id);
            return null;
        }

        var problems = LaunchConfigRules.Check(request.Agent, launch, items);
        if (problems.Count > 0)
        {
            logger.LogWarning("The configuration '{Name}' has problems ({Problems}); starting without it.",
                launch.Name, string.Join(", ", problems.Select(p => $"{p.Kind} {p.Subject}")));
            return null;
        }

        return launch;
    }
}