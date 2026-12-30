using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>Prints what the versions page sees: every install of every agent, the one the tray runs, PATH's, and the freeze.</summary>
internal sealed class VersionsCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "versions";

    public override string Usage =>
        """
        versions
            Lists every install of every agent found on this machine, the one the tray runs, the one on PATH and
            whether updates are frozen.
        """;

    public override CommandWindow Window => CommandWindow.Lines;

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        using var http = new HttpText();
        var snapshot = InstallationFor(paths, agents, http, logger).Snapshot();
        var config = ConfigFrom(SettingsFor(paths, logger));
        foreach (var installs in snapshot.Installs)
        {
            var chosen = installs.Chosen(config);
            var freeze = snapshot.FreezeOf(installs.Agent);
            logger.LogInformation("{Agent}: updates {Updates} ({Places})", AgentKinds.DisplayName(installs.Agent),
                freeze.IsFrozen ? "frozen" : "on", string.Join(", ", freeze.Places));
            if (installs.DaemonVersion is { } daemon) logger.LogInformation("  app-server daemon {Version}", daemon);

            foreach (var install in installs.Installs)
            {
                var marks = string.Concat(
                    install == chosen ? " [tray]" : "",
                    installs.OnPath is { } onPath && AgentInstalls.SamePath(onPath, install.Executable)
                        ? " [PATH]"
                        : "");
                var kept = install.KeptVersions.Count > 0 ? $" kept: {string.Join(", ", install.KeptVersions)}" : "";
                logger.LogInformation("  {Method,-13} {Version,-10} {Path}{Marks}{Kept}", install.Method,
                    install.Version ?? "?", install.Executable, marks, kept);
            }

            if (installs.IsEmpty) logger.LogInformation("  not installed");
        }

        return Task.FromResult(ExitCodes.Ok);
    }
}