using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Installations.Feeds;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions.Protection;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.MachineHost.Local;
using AgentsTray.MachineHost.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AgentsTray.ServerHost;

/// <summary>
///     The server part's own work at its start, and its services (<see cref="Services" />): this machine's side of the
///     machine contract (<see cref="LocalMachineServices" />) wired for a server. A server has no desktop: its token key
///     is a file, its runners close no window, its terminals' commands carry its PATH; what needs OpenSSL refuses while
///     it is missing instead of aborting the process.
/// </summary>
internal sealed class ServerPart(
    IAgentsService agents,
    TrayCli cli,
    IInstallationService installations,
    ISessionSource sessions,
    ILogger<ServerPart> logger)
{
    /// <param name="cliPath">The CLI by the path that survives an update, which status lines and terminals name.</param>
    /// <param name="hasOpenSsl">Whether .NET's cryptography can work here (<see cref="OpenSsl" />).</param>
    public static ServiceProvider Services(HostOs os, string cliPath, bool hasOpenSsl, ILoggerFactory loggers)
    {
        var services = new ServiceCollection();
        services.AddSingleton(loggers);
        services.AddSingleton<Func<ITokenProtector>>(sp =>
        {
            var paths = sp.GetRequiredService<AppState>().Paths;
            return hasOpenSsl
                ? () => TokenProtectors.ForServer(paths)
                : () => new RefusingTokenProtector(OpenSsl.MissingMessage);
        });
        if (!hasOpenSsl) services.AddSingleton<IHttpText>(new RefusingHttpText(OpenSsl.MissingMessage));
        services.AddLocalMachine(new LocalMachineOptions(os, cliPath)
        {
            // What this server's terminals would run carries its PATH: the tray's ~/.local/bin first, as the host set it.
            TerminalEnvironment = new Dictionary<string, string?> { ["PATH"] = Environment.GetEnvironmentVariable("PATH") }
        });
        services.AddSingleton<ServerPart>();
        return services.BuildServiceProvider();
    }

    /// <summary>
    ///     Off the caller's thread: prunes old status records and launch markers, logs the installs it finds, sets the
    ///     agents' status lines up (no installer runs on a server).
    /// </summary>
    public void Start()
    {
        _ = Task.Run(Housekeeping);
        _ = Task.Run(LogInstalls);
        _ = Task.Run(StatusLines);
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
