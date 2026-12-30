using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;
using AgentsToolkit.Cli.Runner;
using AgentsToolkit.Cli.Runner.Remote;
using AgentsToolkit.Cli.Runner.Unix.Pty;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Run;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Persistence.Mapping;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     Runs inside the new terminal tab: starts the agent in the folder and waits for it. For Claude it
///     also writes a launch marker; a subscription in a folder of its own runs there
///     (CLAUDE_CONFIG_DIR; CODEX_HOME; --gemini_dir with the login in a file there). While the agent runs it is the session's runner
///     (<see cref="RunnerSession" />): attached to the backend, which asks it to bring the tab forward or stop the session.
///     A stop the backend asked for ends the run as a success, so the terminal closes the tab. With --machine it is the
///     local runner of a server's session (<see cref="ServerSessionRun" />); with --server-launch it is the server's run
///     inside that session's tmux.
/// </summary>
internal sealed class RunCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "run";

    public override string Usage =>
        """
        run [--cwd <folder>] [--agent claude|codex|antigravity] [--account <id>] [--resume <id>] [--sign-in [--device-auth]]
            [--config <id>] [--launch <id>] [--machine <id> [--new --server-cwd <folder>]] [--server-launch <id>]
            [--ticket <id>]
            Starts the agent in the folder (default: the current one) and waits for it; --account picks the
            subscription (default: the main one), --sign-in runs its sign-in instead (claude auth login, codex login;
            Antigravity asks on its start; --device-auth: Codex's
            remote flow, a code typed in a browser on another machine), --config adds the
            flags and variables of a launch configuration (the tray app's settings), --launch names the IDE launch
            request the run came from (the IDE helpers pass it); its one-time pass is used up, so a terminal the IDE
            restores and runs again starts nothing. --machine runs the agent on that server instead (the tray passes it
            with the launch, whose pass it uses up too): ssh -t attaches this terminal to the launch's session there,
            --new creates it in the server's folder --server-cwd. --server-launch is the server's own run inside that
            session (started by attach). --ticket names the launch to the tray, which may type a prompt into this session.
        """;

    public override CommandWindow Window => CommandWindow.AgentTab;

    protected override IReadOnlyCollection<string> Options =>
    [
        "--cwd", "--agent", "--account", "--resume", "--config", IdeRequest.LaunchOption, AttachCommands.MachineOption,
        AttachCommands.ServerFolderOption, AttachCommands.ServerLaunchOption, TerminalCommands.TicketOption
    ];

    protected override IReadOnlyCollection<string> Flags =>
        ["--sign-in", TerminalCommands.DeviceAuthOption, AttachCommands.NewFlag];

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var request = ReadRequest(arguments);
        var launch = arguments.Optional(IdeRequest.LaunchOption, IdeRequest.IsId, "a launch request id");
        if (arguments.Optional(AttachCommands.MachineOption, MachineIds.IsServerId, "a server's id") is { } machine)
            return await OnServerAsync(arguments, request, machine, launch, logger);

        if (launch is not null && !new IdeLaunchPasses(paths).TakePass(launch, DateTimeOffset.UtcNow))
        {
            // An IDE restored a terminal of an earlier launch and ran its command again: that agent is not started twice.
            logger.LogInformation("This terminal was restored by the IDE from an earlier launch; nothing to start.");
            return ExitCodes.Ok;
        }

        var serverLaunch =
            arguments.Optional(AttachCommands.ServerLaunchOption, IdeRequest.IsId, "a server session's launch id");
        if (serverLaunch is not null) UseServerPath();
        var ticket = arguments.Optional(TerminalCommands.TicketOption, IdeRequest.IsId, "a launch's ticket");
        var planner = new RunPlanner(agents, paths, UserEnvironments.For(Host.Current, Host.HomeDirectory()), logger,
            serverLaunch is null ? null : new ServerAgentNotes(Host.HomeDirectory(), SudoTakesNoPassword(logger)));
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
        using var pty = PtyFor(ticket, logger);
        using var platform = RunnerPlatforms.Prepare(Host.Current, runnerLogger, pty);
        var process = pty is null || OperatingSystem.IsWindows() ? Start(spec, logger) : StartOn(pty, spec);
        using (process)
        {
            if (markers is not null)
                TryWriteMarker(markers, new LaunchMarker(process.Id, request.AccountId, DateTimeOffset.UtcNow), logger);

            var attach = new RunnerAttach(RunnerProtocol.Version, Environment.ProcessId, process.Id, request.Agent,
                request.AccountId, request.Folder, platform.Can, DateTimeOffset.UtcNow, BackendBuild.Current,
                platform.Tty, launch, ServerLaunch: serverLaunch, Ticket: ticket);
            await using var runner = new RunnerSession(Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder),
                attach, platform, runnerLogger);
            runner.Start();
            try
            {
                await process.WaitForExitAsync();
                if (pty is not null && !OperatingSystem.IsWindows()) await pty.DrainAsync();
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

    /// <summary>The local runner of a server's session: the launch's id and, for a new one, the server's folder.</summary>
    private async Task<int> OnServerAsync(Arguments arguments, RunRequest request, string machine, string? launch,
        ILogger logger)
    {
        if (launch is null) throw arguments.BadValue(IdeRequest.LaunchOption, "the launch id that --machine needs");
        if (request.SignIn) throw new CommandFailure("--sign-in does not go with --machine.", ExitCodes.Usage);

        var serverFolder = arguments.Has(AttachCommands.NewFlag)
            ? arguments.Optional(AttachCommands.ServerFolderOption, FolderMapping.IsServerFolder,
                  "the full path of the folder on the server")
              ?? throw arguments.BadValue(AttachCommands.ServerFolderOption, "the server's folder that --new needs")
            : null;
        return await new ServerSessionRun(paths, logger).RunAsync(request, machine, launch, serverFolder);
    }

    /// <summary>How long the check of the service user's sudo may take.</summary>
    private static readonly TimeSpan SudoCheckTime = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     Whether the service user may run anything as root without a password (Add machine's choice): <c>sudo -n true</c>
    ///     ends with 0. Its one rule otherwise names the helper only, and <c>-n</c> never asks.
    /// </summary>
    private static bool SudoTakesNoPassword(ILogger logger)
    {
        try
        {
            var info = new ProcessStartInfo("sudo")
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                RedirectStandardInput = true
            };
            info.ArgumentList.Add("-n");
            info.ArgumentList.Add("true");
            using var sudo = Process.Start(info);
            if (sudo is null) return false;

            sudo.StandardInput.Close();
            if (sudo.WaitForExit(SudoCheckTime)) return sudo.ExitCode == 0;

            sudo.Kill(true);
            return false;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException)
        {
            logger.LogDebug(error, "run: sudo could not be asked");
            return false;
        }
    }

    /// <summary>The agents the tray installed on a server come first on PATH, as for its backend.</summary>
    private static void UseServerPath()
    {
        Environment.SetEnvironmentVariable("PATH",
            ServerLayout.PathWithBin(Host.HomeDirectory(), Environment.GetEnvironmentVariable("PATH")));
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

    /// <summary>
    ///     A launch with a ticket may get a prompt typed: on macOS and Linux only a pseudo terminal of the runner's own lets
    ///     it type. Without one the agent starts all the same, and the prompt is not typed.
    /// </summary>
    private static PtySession? PtyFor(string? ticket, ILogger logger)
    {
        if (ticket is null || OperatingSystem.IsWindows()) return null;

        try
        {
            return PtySession.Open();
        }
        catch (Win32Exception error)
        {
            logger.LogWarning("run: no pseudo terminal ({Message}); the prompt will not be typed", error.Message);
            return null;
        }
    }

    /// <summary>The agent on the pseudo terminal; what it says before it has that terminal comes through a pipe.</summary>
    [UnsupportedOSPlatform("windows")]
    private static Process StartOn(PtySession pty, ProcessStartSpec spec)
    {
        var info = StartInfoFor(PtyChildCommand.Wrap(spec, pty.Terminal));
        ProcessEnvironment.Apply(info, spec.Environment);
        // Redirected, so .NET does not take the terminal around for the child's and change its settings.
        info.RedirectStandardInput = info.RedirectStandardOutput = info.RedirectStandardError = true;
        try
        {
            return Process.Start(info) ?? throw new CommandFailure($"Could not start {Path.GetFileName(spec.FileName)}.");
        }
        catch (Win32Exception error)
        {
            throw new CommandFailure($"Could not start {Path.GetFileName(spec.FileName)}: {error.Message}",
                cause: error);
        }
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