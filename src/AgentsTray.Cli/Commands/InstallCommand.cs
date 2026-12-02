using System.ComponentModel;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Text;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Runs in the terminal the Installations page opens for an agent that is not installed: installs it with the method
///     picked
///     there by that method's own documented command (<see cref="InstallPlans" />; shown before it runs, its questions and
///     progress in sight), then scans for the agent and says what it found. The tools are looked up again here, in the
///     terminal's own environment. Waits for Enter at the end.
/// </summary>
internal static class InstallCommand
{
    public static int Run(string[] args, AppPaths paths, ILogger logger)
    {
        if (!TryParse(args, out var agent, out var method, out var error)) return Finish(error, 2, logger);

        using var http = new HttpText();
        var versions = new AgentVersions(paths,
            () => new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Accounts, http);
        var name = AgentKinds.DisplayName(agent);
        logger.LogInformation("Agents tray: installing {Agent} ({Method})", name,
            Texts.For(Language.En).MethodName(method));
        Console.CancelKeyPress += (_, e) => e.Cancel = true;

        var plan = InstallPlans.For(agent, method, versions.Os, tool => versions.FindTool(tool, null));
        if (plan is not SwitchPlan.Run run)
            // Nothing ran, so there is nothing new to look for.
            return Finish(null, plan is SwitchPlan.Unsupported unsupported ? Report(unsupported, logger) : 1, logger);

        int code;
        try
        {
            code = VisibleCommand.Run(run, logger);
        }
        catch (Exception failure) when (failure is Win32Exception or IOException or InvalidOperationException)
        {
            return Finish(failure.Message, 1, logger, failure);
        }

        var found = versions.Scanner.Scan(agent).Default;
        if (found is not null)
        {
            logger.LogInformation("Done: {Agent} {Version} at {Path}. The tray shows it within a minute.", name,
                found.Version ?? "?", found.Executable);
        }
        else
        {
            logger.LogWarning(
                "No install of {Agent} was found yet. If the installer asked to open a new terminal or to add a folder to PATH, do that; the tray looks again by itself.",
                name);
        }

        return Finish(null, code, logger);
    }

    private static int Report(SwitchPlan.Unsupported unsupported, ILogger logger)
    {
        if (unsupported.Reason == SwitchBlock.ToolMissing)
            logger.LogError("{Tool} was not found on PATH.", unsupported.Tool);
        else
            logger.LogError("This method is not offered for this agent on this system.");

        return 1;
    }

    private static bool TryParse(string[] args, out AgentKind agent, out InstallMethod method, out string error)
    {
        AgentKind? parsedAgent = null;
        InstallMethod? parsedMethod = null;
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
                case "--method" when InstallPlans.Parse(value) is { } parsed:
                    parsedMethod = parsed;
                    i++;
                    break;
                default:
                    error = $"Unexpected argument: {args[i]}";
                    agent = default;
                    method = default;
                    return false;
            }
        }

        agent = parsedAgent ?? default;
        method = parsedMethod ?? default;
        if (parsedAgent is null || parsedMethod is null)
        {
            error = "install needs --agent <claude|codex|antigravity> and --method <method>.";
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