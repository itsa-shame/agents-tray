using AgentsTray.Core.Paths;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Installations.Helpers;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Configurations;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Launch.Run;

/// <summary>
///     From a run request and what the tray app's settings say about it to the agent's process: the chosen install (else
///     the agent's own search), a Claude token subscription's token in claude's environment (never on a command line), a
///     subscription's own folder (Claude's CLAUDE_CONFIG_DIR, Codex's CODEX_HOME, Antigravity's --gemini_dir), the launch
///     configuration checked again, the agent's telemetry off as the settings say (<see cref="TelemetryOptOut" />), and
///     the Antigravity CLI's updater off while its updates are frozen. On a server the agent's notes are written first and
///     Codex without a configuration gets its sandbox with requests (<see cref="ServerAgentNotes" />).
/// </summary>
/// <param name="protector">Made when a token is read: on macOS and Linux it opens the key store.</param>
/// <param name="logger">The run's own lines: a configuration left out is reported there.</param>
/// <param name="server">The server's account the agent runs as; null on this computer.</param>
public sealed class RunPlanner(
    IAgentsService agents,
    AppPaths paths,
    Func<ITokenProtector> protector,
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

        string? token;
        string? accountFolder;
        try
        {
            token = request.Agent == AgentKind.Claude ? TokenFor(settings.Account, request.AccountId) : null;
            accountFolder = FolderFor(settings.Account, request.Agent, request.AccountId);
            if (request.SignIn && token is not null)
                throw new RunRefusedException(
                    $"The Claude subscription '{request.AccountId}' is a token: it has nothing to sign in to.");
        }
        catch (Exception error) when (error is InvalidOperationException or TokenProtectionException or IOException
                                          or UnauthorizedAccessException)
        {
            throw new RunRefusedException(error.Message, error);
        }

        var config = LaunchConfigFor(request, settings.Configs);
        if (server is not null && !request.SignIn)
        {
            server.Write(request.Agent, accountFolder, logger);
            config ??= ServerAgentNotes.DefaultConfig(request.Agent);
        }

        var spec = AgentCommand.For(request.Agent, executable, request.Folder, request.AccountId, token,
            request.ResumeId, request.SignIn, accountFolder, config, request.DeviceAuth);
        spec = TelemetryOptOut.Apply(spec, request.Agent, settings.Telemetry);
        return LaunchChoice.WithFreeze(spec, request.Agent, userEnvironment);
    }

    /// <summary>A Claude token subscription's token; null for the main one and for one in a folder of its own.</summary>
    private string? TokenFor(Account? account, string accountId)
    {
        if (accountId == AccountsState.MainId) return null;

        if (account is not { Agent: AgentKind.Claude })
            throw new RunRefusedException($"The Claude subscription '{accountId}' is not set up in the tray app.");

        return account.ProtectedToken is { } protectedToken ? protector().Unprotect(protectedToken) : null;
    }

    /// <summary>
    ///     The folder of a subscription in a folder of its own (created if missing); null for the main one, which is the
    ///     agent's own, and for a Claude token.
    /// </summary>
    /// <param name="account">The subscription with <paramref name="accountId" />, if there is one.</param>
    private string? FolderFor(Account? account, AgentKind agent, string accountId)
    {
        if (TerminalCommands.IsMainAccount(agent, accountId)) return null;

        if (account is null || account.Agent != agent)
            throw new RunRefusedException(
                $"The {AgentKinds.DisplayName(agent)} subscription '{accountId}' is not set up in the tray app.");

        if (!account.HasFolder) return null;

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