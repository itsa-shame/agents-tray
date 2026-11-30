using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli;

/// <summary>
///     Runs inside the new terminal tab: starts the agent in the folder and waits for it. For Claude it
///     also puts the subscription's token into claude's environment (never on a command line) and
///     writes a launch marker; a Codex or Antigravity subscription besides the main one runs on its own
///     folder (CODEX_HOME; --gemini_dir with the login in a file there).
/// </summary>
internal static class RunCommand
{
    public static int Run(string[] args, AppPaths paths, ILogger logger)
    {
        if (!TryParse(args, out var options, out var parseError)) return Fail(parseError, logger);

        var config = new AppConfigStore(paths.ConfigFile).Load(AppConfig.Defaults(Host.HomeDirectory()));
        var executable = LaunchChoice.Executable(options.Agent, config, AgentLocator.FindDefault);
        if (executable is null)
            return Fail(
                $"{AgentKinds.DisplayName(options.Agent)} ({AgentLocator.CommandName(options.Agent)}) was not found in its install folder or on PATH.",
                logger);

        string? token;
        string? accountFolder;
        try
        {
            token = options.Agent == AgentKind.Claude ? TokenFor(options.AccountId, paths) : null;
            accountFolder = AgentKinds.HasFolders(options.Agent)
                ? FolderFor(options.Agent, options.AccountId, paths)
                : null;
        }
        catch (Exception error) when (error is InvalidOperationException or TokenProtectionException or IOException
                                          or UnauthorizedAccessException)
        {
            return Fail(error.Message, logger);
        }

        var launch = LaunchConfigFor(options, config, logger);
        var spec = LaunchChoice.WithFreeze(
            AgentCommand.For(options.Agent, executable, options.Folder ?? Environment.CurrentDirectory,
                options.AccountId, token, options.ResumeId,
                options.SignIn, accountFolder, launch),
            options.Agent, UserEnvironments.For(Host.Current, Host.HomeDirectory()));
        var markers = options.Agent == AgentKind.Claude ? new LaunchMarkerStore(paths.LaunchDir) : null;
        return StartAndWait(spec, options.AccountId, markers, logger);
    }

    /// <summary>The configuration asked for, checked again here; one that is gone or broken is reported and left out.</summary>
    private static LaunchConfig? LaunchConfigFor(RunOptions options, AppConfig config, ILogger logger)
    {
        if (options.ConfigId is not { } id) return null;

        var configs = config.LaunchConfigs.For(options.Agent);
        if (configs.Find(id) is not { } launch)
        {
            Console.Error.WriteLine($"agents-tray: the configuration '{id}' no longer exists; starting without it.");
            logger.LogError("run: configuration {Id} of {Agent} not found", id, AgentKinds.Code(options.Agent));
            return null;
        }

        var problems = LaunchConfigRules.Check(options.Agent, launch, configs.Items);
        if (problems.Count > 0)
        {
            Console.Error.WriteLine(
                $"agents-tray: the configuration '{launch.Name}' has problems ({string.Join(", ", problems.Select(p => $"{p.Kind} {p.Subject}"))}); starting without it.");
            logger.LogError("run: configuration {Id} of {Agent} has {ProblemCount} problems", id,
                AgentKinds.Code(options.Agent), problems.Count);
            return null;
        }

        return launch;
    }

    private static string? TokenFor(string accountId, AppPaths paths)
    {
        if (accountId == AccountsState.MainId) return null;

        var account = new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Find(accountId);
        if (account is not { Agent: AgentKind.Claude, ProtectedToken: { } protectedToken })
            throw new InvalidOperationException(
                $"The Claude subscription '{accountId}' is not set up in the tray app.");

        return TokenProtectors.ForCurrentHost().Unprotect(protectedToken);
    }

    /// <summary>
    ///     The folder of a Codex or Antigravity subscription (created if missing); null for the main one, which is the
    ///     agent's own.
    /// </summary>
    private static string? FolderFor(AgentKind agent, string accountId, AppPaths paths)
    {
        if (TerminalCommands.IsMainAccount(agent, accountId)) return null;

        var account = new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Find(accountId);
        if (account is null || account.Agent != agent)
            throw new InvalidOperationException(
                $"The {AgentKinds.DisplayName(agent)} subscription '{accountId}' is not set up in the tray app.");

        var folder = paths.FolderFor(agent, accountId);
        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <param name="markers">Where to note the claude process's subscription; null for other agents.</param>
    private static int StartAndWait(ProcessStartSpec spec, string accountId, LaunchMarkerStore? markers, ILogger logger)
    {
        var info = new ProcessStartInfo(spec.FileName)
            { UseShellExecute = false, WorkingDirectory = spec.WorkingDirectory };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);

        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(Host.Current, info.Environment.Keys.ToList()));
        ProcessEnvironment.Apply(info, spec.Environment);

        // Ctrl+C belongs to the agent; this launcher just waits.
        Console.CancelKeyPress += (_, e) => e.Cancel = true;
        Process? process;
        try
        {
            process = Process.Start(info);
        }
        catch (Win32Exception error)
        {
            return Fail($"Could not start {Path.GetFileName(spec.FileName)}: {error.Message}", logger);
        }

        if (process is null) return Fail($"Could not start {Path.GetFileName(spec.FileName)}.", logger);

        using (process)
        {
            if (markers is not null)
                TryWriteMarker(markers, new LaunchMarker(process.Id, accountId, DateTimeOffset.UtcNow), logger);

            try
            {
                process.WaitForExit();
                return process.ExitCode;
            }
            finally
            {
                markers?.Delete(process.Id);
            }
        }
    }

    private static void TryWriteMarker(LaunchMarkerStore markers, LaunchMarker marker, ILogger logger)
    {
        try
        {
            markers.Write(marker);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "run: could not write the launch marker for pid {Pid}", marker.Pid);
        }
    }

    private static bool TryParse(string[] args, out RunOptions options, out string error)
    {
        options = new RunOptions(AccountsState.MainId, null, null);
        error = "";
        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--account" when value is not null && Ids.IsAccountId(value):
                    options = options with { AccountId = value };
                    i++;
                    break;
                case "--resume" when value is not null && Ids.IsSessionId(value):
                    options = options with { ResumeId = value };
                    i++;
                    break;
                case "--agent" when AgentKinds.Parse(value) is { } agent:
                    options = options with { Agent = agent };
                    i++;
                    break;
                case "--sign-in":
                    options = options with { SignIn = true };
                    break;
                case "--config" when LaunchConfigs.IsId(value):
                    options = options with { ConfigId = value };
                    i++;
                    break;
                case "--cwd" when value is not null && Path.IsPathFullyQualified(value) && Directory.Exists(value):
                    options = options with { Folder = value };
                    i++;
                    break;
                default:
                    error = $"Unexpected argument: {args[i]}";
                    return false;
            }
        }

        return true;
    }

    private static int Fail(string message, ILogger logger)
    {
        logger.LogError("run: {Problem}", message);
        Console.Error.WriteLine("agents-tray: " + message);
        Console.Error.WriteLine("Press Enter to close this window.");
        Console.ReadLine();
        return 1;
    }

    private sealed record RunOptions(
        string AccountId,
        string? ResumeId,
        string? Folder,
        AgentKind Agent = AgentKind.Claude,
        bool SignIn = false,
        string? ConfigId = null);
}