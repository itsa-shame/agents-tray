using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.MachineHost.Local;
using AgentsToolkit.MachineHost.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.ServerHost;

/// <summary>
///     The server part's own work at its start, and its services (<see cref="Services" />): this machine's side of the
///     machine contract (<see cref="LocalMachineServices" />) wired for a server. A server has no desktop: its runners
///     close no window, its terminals' commands carry its PATH; what needs OpenSSL refuses while it is missing instead of
///     aborting the process.
/// </summary>
internal sealed class ServerPart(
    IAgentsService agents,
    TrayCli cli,
    IInstallationService installations,
    ISessionSource sessions,
    ISubscriptionsService subscriptions,
    ToolsConnections tools,
    ILogger<ServerPart> logger)
{
    /// <summary>How long the CLI may take to make a tmux session (its own checks take up to 10 s each).</summary>
    private static readonly TimeSpan TmuxTime = TimeSpan.FromSeconds(40);

    /// <param name="cliPath">The CLI by the path that survives an update, which status lines and terminals name.</param>
    /// <param name="hasOpenSsl">Whether .NET's cryptography can work here (<see cref="OpenSsl" />).</param>
    public static ServiceProvider Services(HostOs os, string cliPath, bool hasOpenSsl, ILoggerFactory loggers)
    {
        var services = new ServiceCollection();
        services.AddSingleton(loggers);
        if (!hasOpenSsl) services.AddSingleton<IHttpText>(new RefusingHttpText(OpenSsl.MissingMessage));
        services.AddLocalMachine(new LocalMachineOptions(os, cliPath)
        {
            // What this server's terminals would run carries its PATH: the tray's ~/.local/bin first, as the host set it.
            TerminalEnvironment = new Dictionary<string, string?> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") },
            // The shared memory's store runs on the computer that reaches this server: here it is a client's link.
            MemoryClient = true,
            AgentsMay = static config => config.AgentSessions
        });
        services.AddSingleton<SessionOpener>(sp => new TmuxSessions(sp.GetRequiredService<IAgentsService>(), cliPath,
            new ProcessCommandRunner(TmuxTime), sp.GetRequiredService<ILogger<TmuxSessions>>()).OpenAsync);
        services.AddSingleton(sp => new ToolsConnections(sp.GetRequiredService<AppState>(),
            sp.GetRequiredService<IAgentsService>(), cliPath, sp.GetRequiredService<ILogger<ToolsConnections>>(), true));
        services.AddSingleton<ServerPart>();
        return services.BuildServiceProvider();
    }

    /// <summary>
    ///     Off the caller's thread: prunes old status records and launch markers, logs the installs it finds, sets the
    ///     agents' status lines up (no installer runs on a server), makes the subscription folders that are missing, keeps
    ///     the tray's MCP server in the agents' settings as the setting says.
    /// </summary>
    public void Start()
    {
        _ = Task.Run(Housekeeping);
        _ = Task.Run(LogInstalls);
        _ = Task.Run(StatusLines);
        _ = Task.Run(subscriptions.PrepareMissingFolders);
        tools.Start();
    }

    private void Housekeeping()
    {
        try
        {
            sessions.Housekeeping();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "housekeeping failed");
        }
    }

    private void LogInstalls()
    {
        try
        {
            foreach (var line in installations.Snapshot().LogLines()) logger.LogInformation("versions: {Line}", line);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "versions: the startup scan failed");
        }
    }

    /// <summary>
    ///     Claude Code and Antigravity CLI report their limits through the status line, as on a desktop: it names this
    ///     server's CLI (by its path through <c>current</c>), set where the block is free or the tray's already.
    /// </summary>
    private void StatusLines()
    {
        foreach (var agent in agents.All.Where(agent => agent.StatusLine is not null))
        {
            var file = agent.StatusLine!.FileFor(cli);
            if (agent.Kind != AgentKind.Claude && agent.FindExecutable() is null &&
                !Directory.Exists(Path.GetDirectoryName(file.SettingsPath)))
                continue;

            try
            {
                logger.LogInformation("status line of {Agent}: {Outcome}", agent.StatusLine.Name, file.Install());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
            {
                logger.LogError(error, "status line of {Agent}: {File} could not be set", agent.StatusLine.Name,
                    file.SettingsPath);
            }
        }
    }
}
