using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Prints what the versions page sees: every install of every agent, the one the tray runs, PATH's, and the
///     freeze.
/// </summary>
internal sealed class VersionsCommand(AppPaths paths) : Command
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
        var accounts = new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Accounts;
        var versions = new AgentVersions(paths, () => accounts, http);
        var config = new AppConfigStore(paths.ConfigFile).Load(AppConfig.Defaults(Host.HomeDirectory()));
        foreach (var installs in versions.Scanner.ScanAll())
        {
            var chosen = AgentVersions.Chosen(installs, config);
            var freeze = versions.Freeze.State(installs.Agent);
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
                // The method as text: the file's {Message:lj} would quote an enum (JSON) where the terminal does not.
                logger.LogInformation("  {Method,-13} {Version,-10} {Path}{Marks}{Kept}", install.Method.ToString(),
                    install.Version ?? "?", install.Executable, marks, kept);
            }

            if (installs.IsEmpty) logger.LogInformation("  not installed");
        }

        return Task.FromResult(ExitCodes.Ok);
    }
}