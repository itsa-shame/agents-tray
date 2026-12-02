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

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Runs inside the new terminal tab: starts the agent in the folder and waits for it. For Claude it
///     also puts the subscription's token into claude's environment (never on a command line) and
///     writes a launch marker; a Codex or Antigravity subscription besides the main one runs on its own
///     folder (CODEX_HOME; --gemini_dir with the login in a file there).
/// </summary>
internal sealed class RunCommand(AppPaths paths) : Command
{
    public override string Name => "run";

    public override string Usage =>
        """
        run [--cwd <folder>] [--agent claude|codex|antigravity] [--account <id>] [--resume <id>] [--sign-in] [--config <id>]
            Starts the agent in the folder (default: the current one) and waits for it; --account picks the
            subscription (default: the main one), --sign-in runs codex login instead (Codex only), --config adds the
            flags and variables of a launch configuration (config.json).
        """;

    public override CommandWindow Window => CommandWindow.AgentTab;

    protected override IReadOnlyCollection<string> Options => ["--cwd", "--agent", "--account", "--resume", "--config"];

    protected override IReadOnlyCollection<string> Flags => ["--sign-in"];

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var options = ReadOptions(arguments);
        var config = new AppConfigStore(paths.ConfigFile).Load(AppConfig.Defaults(Host.HomeDirectory()));
        var executable = LaunchChoice.Executable(options.Agent, config, AgentLocator.FindDefault)
                         ?? throw new CommandFailure(
                             $"{AgentKinds.DisplayName(options.Agent)} ({AgentLocator.CommandName(options.Agent)}) was not found in its install folder or on PATH.");

        string? token;
        string? accountFolder;
        try
        {
            token = options.Agent == AgentKind.Claude ? TokenFor(options.AccountId) : null;
            accountFolder = AgentKinds.HasFolders(options.Agent) ? FolderFor(options.Agent, options.AccountId) : null;
        }
        catch (Exception error) when (error is InvalidOperationException or TokenProtectionException or IOException
                                          or UnauthorizedAccessException)
        {
            throw new CommandFailure(error.Message, cause: error);
        }

        var launch = LaunchConfigFor(options, config, logger);
        var spec = LaunchChoice.WithFreeze(
            AgentCommand.For(options.Agent, executable, options.Folder ?? Environment.CurrentDirectory,
                options.AccountId, token, options.ResumeId,
                options.SignIn, accountFolder, launch),
            options.Agent, UserEnvironments.For(Host.Current, Host.HomeDirectory()));
        var markers = options.Agent == AgentKind.Claude ? new LaunchMarkerStore(paths.LaunchDir) : null;
        return Task.FromResult(StartAndWait(spec, options.AccountId, markers, logger));
    }

    private static RunOptions ReadOptions(Arguments arguments)
    {
        return new RunOptions(
            arguments.Agent(AgentKind.Claude),
            arguments.Optional("--account", Ids.IsAccountId, "a subscription id") ?? AccountsState.MainId,
            arguments.Optional("--resume", Ids.IsSessionId, "a session id"),
            arguments.Optional("--cwd", value => Path.IsPathFullyQualified(value) && Directory.Exists(value),
                "the full path of an existing folder"),
            arguments.Has("--sign-in"),
            arguments.Optional("--config", LaunchConfigs.IsId, "a launch configuration id"));
    }

    /// <summary>The configuration asked for, checked again here; one that is gone or broken is reported and left out.</summary>
    private static LaunchConfig? LaunchConfigFor(RunOptions options, AppConfig config, ILogger logger)
    {
        if (options.ConfigId is not { } id) return null;

        var configs = config.LaunchConfigs.For(options.Agent);
        if (configs.Find(id) is not { } launch)
        {
            logger.LogWarning("The configuration '{Id}' no longer exists; starting without it.", id);
            return null;
        }

        var problems = LaunchConfigRules.Check(options.Agent, launch, configs.Items);
        if (problems.Count > 0)
        {
            logger.LogWarning("The configuration '{Name}' has problems ({Problems}); starting without it.",
                launch.Name, string.Join(", ", problems.Select(p => $"{p.Kind} {p.Subject}")));
            return null;
        }

        return launch;
    }

    private string? TokenFor(string accountId)
    {
        if (accountId == AccountsState.MainId) return null;

        var account = new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Find(accountId);
        if (account is not { Agent: AgentKind.Claude, ProtectedToken: { } protectedToken })
            throw new CommandFailure($"The Claude subscription '{accountId}' is not set up in the tray app.");

        return TokenProtectors.ForCurrentHost().Unprotect(protectedToken);
    }

    /// <summary>
    ///     The folder of a Codex or Antigravity subscription (created if missing); null for the main one, which is the
    ///     agent's own.
    /// </summary>
    private string? FolderFor(AgentKind agent, string accountId)
    {
        if (TerminalCommands.IsMainAccount(agent, accountId)) return null;

        var account = new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Find(accountId);
        if (account is null || account.Agent != agent)
        {
            throw new CommandFailure(
                $"The {AgentKinds.DisplayName(agent)} subscription '{accountId}' is not set up in the tray app.");
        }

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

        Process? process;
        try
        {
            process = Process.Start(info);
        }
        catch (Win32Exception error)
        {
            throw new CommandFailure($"Could not start {Path.GetFileName(spec.FileName)}: {error.Message}",
                cause: error);
        }

        if (process is null) throw new CommandFailure($"Could not start {Path.GetFileName(spec.FileName)}.");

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
            logger.LogError(error, "Could not write the launch marker for pid {Pid}", marker.Pid);
        }
    }

    private sealed record RunOptions(
        AgentKind Agent,
        string AccountId,
        string? ResumeId,
        string? Folder,
        bool SignIn,
        string? ConfigId);
}