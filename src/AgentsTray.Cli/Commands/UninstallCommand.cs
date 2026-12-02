using System.ComponentModel;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Text;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Runs in the terminal the Installations page opens for "Uninstall…": removes one install of an agent, looked up
///     again
///     by a fresh scan (only a real install of the agent can be the target), with its method's command (shown before it
///     runs) or, for an agent's own installer, by removing exactly its files (<see cref="UninstallPlans" />; each path
///     checked
///     again and printed). Settings, sign-ins and sessions stay. Scans again and says whether the install is gone. Waits
///     for
///     Enter at the end.
/// </summary>
internal static class UninstallCommand
{
    public static int Run(string[] args, AppPaths paths, ILogger logger)
    {
        if (!TryParse(args, out var agent, out var path, out var error)) return Finish(error, 2, logger);

        using var http = new HttpText();
        var versions = new AgentVersions(paths,
            () => new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Accounts, http);
        var name = AgentKinds.DisplayName(agent);
        var install = versions.Scanner.Scan(agent).Find(path);
        if (install is null) return Finish($"{name} is not installed at {path}.", 1, logger);

        logger.LogInformation("Agents tray: uninstalling {Agent} {Version} ({Method})", name, install.Version ?? "?",
            Texts.For(Language.En).MethodName(install.Method));
        logger.LogInformation("{Path}", install.Executable);
        Console.CancelKeyPress += (_, e) => e.Cancel = true;

        var plan = UninstallPlans.For(install, versions.Environment,
            tool => versions.FindTool(tool, install.Executable));
        int code;
        try
        {
            code = plan switch
            {
                SwitchPlan.Run run => VisibleCommand.Run(run, logger),
                SwitchPlan.RemoveFiles remove => Remove(remove, versions.Environment, logger),
                SwitchPlan.Unsupported unsupported => Report(unsupported, logger),
                _ => 1
            };
        }
        catch (Exception failure) when (failure is Win32Exception or IOException or UnauthorizedAccessException
                                            or InvalidOperationException)
        {
            return Finish(failure.Message, 1, logger, failure);
        }

        if (plan is SwitchPlan.Unsupported) return Finish(null, code, logger);

        var still = versions.Scanner.Scan(agent).Find(path);
        if (still is null)
            logger.LogInformation("Done: {Agent} is no longer installed at {Path}.", name, path);
        else
            logger.LogError("{Agent} is still installed at {Path}.", name, path);

        return Finish(null, still is null ? code : Math.Max(code, 1), logger);
    }

    /// <summary>Removes each path that is still there; a link goes, never what it points to. 1 when any could not go.</summary>
    private static int Remove(SwitchPlan.RemoveFiles remove, InstallEnvironment env, ILogger logger)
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

        return failed == 0 ? 0 : 1;
    }

    private static int Report(SwitchPlan.Unsupported unsupported, ILogger logger)
    {
        switch (unsupported.Reason)
        {
            case SwitchBlock.SystemPackage:
                logger.LogError("This install belongs to the system's package manager; remove it there.");
                break;
            case SwitchBlock.ToolMissing:
                logger.LogError("{Tool} was not found on PATH.", unsupported.Tool);
                break;
            default:
                logger.LogError("The tray does not know how this install got here, so it cannot remove it.");
                break;
        }

        return 1;
    }

    private static bool TryParse(string[] args, out AgentKind agent, out string path, out string error)
    {
        AgentKind? parsedAgent = null;
        path = "";
        error = "";
        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--agent" when AgentKinds.Parse(value) is { } parsed:
                    parsedAgent = parsed;
                    i++;
                    break;
                case "--install" when value is not null && Path.IsPathFullyQualified(value):
                    path = value;
                    i++;
                    break;
                default:
                    error = $"Unexpected argument: {args[i]}";
                    agent = default;
                    return false;
            }
        }

        agent = parsedAgent ?? default;
        if (parsedAgent is null || path.Length == 0)
        {
            error = "uninstall needs --agent <claude|codex|antigravity> and --install <path>.";
            return false;
        }

        return true;
    }

    private static int Finish(string? problem, int code, ILogger logger, Exception? error = null)
    {
        if (problem is not null) logger.LogError(error, "{Problem}", problem);

        logger.LogInformation("Press Enter to close this window.");
        Console.ReadLine();
        return code;
    }
}