using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;

namespace AgentsTray.Cli;

/// <summary>
///     Prints what the versions page sees: every install of every agent, the one the tray runs, PATH's, and the
///     freeze.
/// </summary>
internal static class VersionsCommand
{
    public static int Run(AppPaths paths)
    {
        using var http = new HttpText();
        var accounts = new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Accounts;
        var versions = new AgentVersions(paths, () => accounts, http);
        var config = new AppConfigStore(paths.ConfigFile).Load(AppConfig.Defaults(Host.HomeDirectory()));
        foreach (var installs in versions.Scanner.ScanAll())
        {
            var chosen = AgentVersions.Chosen(installs, config);
            var freeze = versions.Freeze.State(installs.Agent);
            Console.WriteLine(
                $"{AgentKinds.DisplayName(installs.Agent)}: updates {(freeze.IsFrozen ? "frozen" : "on")} ({string.Join(", ", freeze.Places)})");
            if (installs.DaemonVersion is { } daemon) Console.WriteLine($"  app-server daemon {daemon}");

            foreach (var install in installs.Installs)
            {
                var marks = string.Concat(
                    install == chosen ? " [tray]" : "",
                    installs.OnPath is { } onPath && AgentInstalls.SamePath(onPath, install.Executable)
                        ? " [PATH]"
                        : "");
                var kept = install.KeptVersions.Count > 0 ? $" kept: {string.Join(", ", install.KeptVersions)}" : "";
                Console.WriteLine(
                    $"  {install.Method,-13} {install.Version ?? "?",-10} {install.Executable}{marks}{kept}");
            }

            if (installs.IsEmpty) Console.WriteLine("  not installed");
        }

        return 0;
    }
}