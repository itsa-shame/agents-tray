using System.ComponentModel;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     Runs in the terminal the Installations page opens for "Uninstall…": removes one install of an agent, looked up
///     again by a fresh scan (only a real install of the agent can be the target), with its method's command (shown
///     before it runs) or, for an agent's own installer, by removing exactly its files (<see cref="UninstallPlans" />;
///     each path checked again and printed). Settings, sign-ins and sessions stay. Scans again and says whether the
///     install is gone. Waits for Enter at the end.
/// </summary>
internal sealed class UninstallCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "uninstall";

    public override string Usage =>
        """
        uninstall --agent claude|codex|antigravity --install <path>
            Removes that install: its package manager's command, or the files of the agent's own installer (settings
            and sign-ins stay); waits for Enter at the end.
        """;

    public override CommandWindow Window => CommandWindow.ToolWindow;

    protected override IReadOnlyCollection<string> Options => ["--agent", "--install"];

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var agent = arguments.Agent();
        var path = arguments.Required("--install", Path.IsPathFullyQualified, "a full path");

        using var http = new HttpText();
        var installations = InstallationFor(paths, agents, http, logger);
        var name = AgentKinds.DisplayName(agent);
        var install = installations.Scan(agent).Find(path)
                      ?? throw new CommandFailure($"{name} is not installed at {path}.");

        logger.LogInformation("Agents Toolkit: uninstalling {Agent} {Version} ({Method})", name, install.Version ?? "?",
            InstallMethodNames.Of(install.Method));
        logger.LogInformation("{Path}", install.Executable);

        var plan = installations.PlanUninstall(install);
        int code;
        try
        {
            code = plan switch
            {
                SwitchPlan.Run run => RunVisibly(run, logger),
                SwitchPlan.RemoveFiles remove => Remove(remove, installations.Environment, logger),
                _ => throw new CommandFailure(WhyNot(plan))
            };
        }
        catch (Exception failure) when (failure is Win32Exception or IOException or UnauthorizedAccessException
                                            or InvalidOperationException)
        {
            throw new CommandFailure(failure.Message, cause: failure);
        }

        if (installations.Scan(agent).Find(path) is not null)
            throw new CommandFailure($"{name} is still installed at {path}.", Math.Max(code, ExitCodes.Failed));

        logger.LogInformation("Done: {Agent} is no longer installed at {Path}.", name, path);
        return Task.FromResult(code);
    }

    /// <summary>Removes each path that is still there; a link goes, never what it points to. Failed when any could not go.</summary>
    internal static int Remove(SwitchPlan.RemoveFiles remove, InstallEnvironment env, ILogger logger)
    {
        var failed = 0;
        foreach (var path in remove.Paths)
        {
            if (!UninstallPlans.IsRemovable(path, env))
            {
                logger.LogWarning("Left alone (outside your home folder): {Path}", path);
                failed++;
                continue;
            }

            try
            {
                if (new FileInfo(path).LinkTarget is not null)
                {
                    // A link (also a dangling one): the link goes, never what it points to.
                    if (OperatingSystem.IsWindows() && Directory.Exists(path))
                        Directory.Delete(path);
                    else
                        File.Delete(path);
                }
                else if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }
                else
                {
                    logger.LogInformation("Already gone: {Path}", path);
                    continue;
                }

                logger.LogInformation("Removed {Path}", path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                logger.LogError(error, "Could not remove {Path}: {Problem}", path, error.Message);
                failed++;
            }
        }

        return failed == 0 ? ExitCodes.Ok : ExitCodes.Failed;
    }

    private static string WhyNot(SwitchPlan plan)
    {
        return plan switch
        {
            SwitchPlan.Unsupported { Reason: SwitchBlock.SystemPackage } =>
                "This install belongs to the system's package manager; remove it there.",
            SwitchPlan.Unsupported { Reason: SwitchBlock.ToolMissing } missing =>
                $"{missing.Tool} was not found on PATH.",
            _ => "The tray does not know how this install got here, so it cannot remove it."
        };
    }
}
