using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Cli.Runner;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Run;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Core.Services.Sessions.Helpers;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Subscriptions.Protection;
using AgentsTray.Domain;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;
using AgentsTray.Persistence.Mapping;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Runs inside the new terminal tab: starts the agent in the folder and waits for it. For Claude it
///     also puts the subscription's token into claude's environment (never on a command line) and
///     writes a launch marker; a Codex or Antigravity subscription besides the main one runs on its own
///     folder (CODEX_HOME; --gemini_dir with the login in a file there). While the agent runs it is the session's runner
///     (<see cref="RunnerSession" />): attached to the backend, which asks it to bring the tab forward or stop the session.
///     A stop the backend asked for ends the run as a success, so the terminal closes the tab.
/// </summary>
internal sealed class RunCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "run";

    public override string Usage =>
        """
        run [--cwd <folder>] [--agent claude|codex|antigravity] [--account <id>] [--resume <id>] [--sign-in [--device-auth]]
            [--config <id>] [--launch <id>]
            Starts the agent in the folder (default: the current one) and waits for it; --account picks the
            subscription (default: the main one), --sign-in runs codex login instead (Codex only; --device-auth: its
            remote flow, a code typed in a browser on another machine), --config adds the
            flags and variables of a launch configuration (the tray app's settings), --launch names the IDE launch
            request the run came from (the IDE helpers pass it); its one-time pass is used up, so a terminal the IDE
            restores and runs again starts nothing.
        """;

    public override CommandWindow Window => CommandWindow.AgentTab;

    protected override IReadOnlyCollection<string> Options =>
        ["--cwd", "--agent", "--account", "--resume", "--config", IdeRequest.LaunchOption];

    protected override IReadOnlyCollection<string> Flags => ["--sign-in", TerminalCommands.DeviceAuthOption];

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var request = ReadRequest(arguments);
        var launch = arguments.Optional(IdeRequest.LaunchOption, IdeRequest.IsId, "a launch request id");
        if (launch is not null && !new IdeLaunchPasses(paths).TakePass(launch, DateTimeOffset.UtcNow))
        {
            // An IDE restored a terminal of an earlier launch and ran its command again: that agent is not started twice.
            logger.LogInformation("This terminal was restored by the IDE from an earlier launch; nothing to start.");
            return ExitCodes.Ok;
        }

        var planner = new RunPlanner(agents, paths, TokenProtectors.ForCurrentHost,
            UserEnvironments.For(Host.Current, Host.HomeDirectory()), logger);
        ProcessStartSpec spec;
        try
        {
            spec = planner.Plan(request, await LaunchSettingsFor(request.Query, logger));
        }
        catch (RunRefusedException refused)
        {
            throw new CommandFailure(refused.Message, cause: refused.InnerException);
        }

        var markers = request.Agent == AgentKind.Claude ? new LaunchMarkerStore(paths.LaunchDir) : null;
        using var runnerLog = RunnerLog.Create(paths.LogDir);
        var runnerLogger = runnerLog.CreateLogger(RunnerLog.Category);
        using var platform = RunnerPlatforms.Prepare(Host.Current, runnerLogger);
        var process = Start(spec, logger);
        using (process)
        {
            if (markers is not null)
                TryWriteMarker(markers, new LaunchMarker(process.Id, request.AccountId, DateTimeOffset.UtcNow), logger);

            var attach = new RunnerAttach(RunnerProtocol.Version, Environment.ProcessId, process.Id, request.Agent,
                request.AccountId, request.Folder, platform.Can, DateTimeOffset.UtcNow, BackendBuild.Current,
                platform.Tty, launch);
            await using var runner = new RunnerSession(Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder),
                attach, platform, runnerLogger);
            runner.Start();
            try
            {
                await process.WaitForExitAsync();
                var exitCode = platform.Stopped ? ExitCodes.Ok : process.ExitCode;
                await runner.EndAsync(exitCode, platform.Stopped);
                if (platform.Stopped && platform.CloseWindowAsked) platform.CloseWindow();
                return exitCode;
            }
            finally
            {
                markers?.Delete(process.Id);
            }
        }
    }

    /// <summary>
    ///     What the launch takes from the tray app's settings (the agent's chosen install, the subscription, the
    ///     configuration asked for): from the running backend when it answers, so a launch from the tray does not open the
    ///     database on its way to the agent; else read from the database in one unit of work, closed before the agent
    ///     runs.
    /// </summary>
    private async Task<LaunchSettings> LaunchSettingsFor(LaunchQuery query, ILogger logger)
    {
        var backendDir = Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder);
        if (await BackendLaunchSettings.AskAsync(backendDir, query, logger) is { } answered) return answered;

        using var work = SettingsFor(paths, logger).Begin();
        return FromSettings(() => LaunchSettingsMapper.Read(work, query));
    }

    private static RunRequest ReadRequest(Arguments arguments)
    {
        return new RunRequest(
            arguments.Agent(AgentKind.Claude),
            arguments.Optional("--account", Ids.IsAccountId, "a subscription id") ?? AccountsState.MainId,
            arguments.Optional("--resume", Ids.IsSessionId, "a session id"),
            arguments.Optional("--cwd", value => Path.IsPathFullyQualified(value) && Directory.Exists(value),
                "the full path of an existing folder") ?? Environment.CurrentDirectory,
            arguments.Has("--sign-in"),
            arguments.Optional("--config", LaunchConfigs.IsId, "a launch configuration id"))
        {
            DeviceAuth = arguments.Has(TerminalCommands.DeviceAuthOption)
        };
    }

    /// <summary>The agent in this terminal, with the variables of its plan.</summary>
    private static Process Start(ProcessStartSpec spec, ILogger logger)
    {
        var info = StartInfoFor(spec);
        ProcessEnvironment.Apply(info, spec.Environment);
        try
        {
            return Process.Start(info)
                   ?? throw new CommandFailure($"Could not start {Path.GetFileName(spec.FileName)}.");
        }
        catch (Win32Exception error)
        {
            throw new CommandFailure($"Could not start {Path.GetFileName(spec.FileName)}: {error.Message}",
                cause: error);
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
}