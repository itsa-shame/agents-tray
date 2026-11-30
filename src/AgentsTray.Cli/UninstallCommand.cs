using System.ComponentModel;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Text;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli;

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

        Console.WriteLine(
            $"Agents tray: uninstalling {name} {install.Version ?? "?"} ({Texts.For(Language.En).MethodName(install.Method)})");
        Console.WriteLine(install.Executable);
        Console.WriteLine();
        Console.CancelKeyPress += (_, e) => e.Cancel = true;

        var plan = UninstallPlans.For(install, versions.Environment,
            tool => versions.FindTool(tool, install.Executable));
        int code;
        try
        {
            code = plan switch
            {
                SwitchPlan.Run run => VisibleCommand.Run(run),
                SwitchPlan.RemoveFiles remove => Remove(remove, versions.Environment),
                SwitchPlan.Unsupported unsupported => Report(unsupported),
                _ => 1
            };
        }
        catch (Exception failure) when (failure is Win32Exception or IOException or UnauthorizedAccessException
                                            or InvalidOperationException)
        {
            logger.LogError(failure, "uninstall: {Agent} {Method} {Path}", AgentKinds.Code(agent), install.Method,
                path);
            return Finish(failure.Message, 1, logger);
        }

        if (plan is SwitchPlan.Unsupported) return Finish(null, code, logger);

        var still = versions.Scanner.Scan(agent).Find(path);
        Console.WriteLine();
        Console.WriteLine(still is null
            ? $"Done: {name} is no longer installed at {path}."
            : $"{name} is still installed at {path}.");
        logger.LogInformation("uninstall: {Agent} {Method} {Path}: exit {ExitCode}, {Result}", AgentKinds.Code(agent),
            install.Method, path, code, still is null ? "gone" : "still there");
        return Finish(null, still is null ? code : Math.Max(code, 1), logger);
    }

    /// <summary>Removes each path that is still there; a link goes, never what it points to. 1 when any could not go.</summary>
    private static int Remove(SwitchPlan.RemoveFiles remove, InstallEnvironment env)
    {
        var failed = 0;
        foreach (var path in remove.Paths)
        {
            if (!UninstallPlans.IsRemovable(path, env))
            {
                Console.WriteLine($"Left alone (outside your home folder): {path}");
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
                    Console.WriteLine($"Already gone: {path}");
                    continue;
                }

                Console.WriteLine($"Removed {path}");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"Could not remove {path}: {error.Message}");
                failed++;
            }
        }

        return failed == 0 ? 0 : 1;
    }

    private static int Report(SwitchPlan.Unsupported unsupported)
    {
        Console.WriteLine(unsupported.Reason switch
        {
            SwitchBlock.SystemPackage => "This install belongs to the system's package manager; remove it there.",
            SwitchBlock.ToolMissing => $"{unsupported.Tool} was not found on PATH.",
            _ => "The tray does not know how this install got here, so it cannot remove it."
        });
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

    private static int Finish(string? message, int code, ILogger logger)
    {
        if (message is not null)
        {
            logger.LogError("uninstall: {Problem}", message);
            Console.Error.WriteLine("agents-tray: " + message);
        }

        Console.WriteLine("Press Enter to close this window.");
        Console.ReadLine();
        return code;
    }
}