using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Core.Services.ServerSessions.Tmux;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     Run on a server through <c>ssh -t</c> by the local runner (docs/remote-agents/PLAN.md, Launching): this terminal
///     joins the tmux session of a launch in the tray's own tmux, or, for a new launch, creates it running the server's
///     <c>run</c> in the folder's copy. The tmux server is started in a scope of the user's systemd manager where there is
///     one, so it outlives the last logout. Only errors reach the terminal (stderr); a launch whose session ended is told
///     by <see cref="ExitCodes.SessionGone" />, which the local runner shows.
/// </summary>
internal sealed class AttachCommand(AppPaths paths) : Command
{
    public override string Name => AttachCommands.Attach;

    public override string Usage =>
        """
        attach <launch id> [--styled-underlines] [--new [--detached] --cwd <folder>] [--agent claude|codex|antigravity]
            [--account <id>] [--config <id>] [--resume <id>]
            On a server, run through ssh -t by the tray: attaches this terminal to the tmux session of the launch; with
            --new, creates it first when it does not run, its agent started by run in the folder. Exits 4 when the
            session does not run and --new was not given. --styled-underlines: the terminal draws curly and coloured
            underlines (tmux's client gets -T usstyle). --detached: only makes the session, with no terminal; a prompt
            may then be typed into it.
        """;

    public override CommandWindow Window => CommandWindow.None;

    public override bool PrivateDataFolder => true;

    protected override IReadOnlyCollection<string> Options => ["--cwd", "--agent", "--account", "--config", "--resume"];

    protected override IReadOnlyCollection<string> Flags =>
        [AttachCommands.NewFlag, AttachCommands.StyledUnderlinesFlag, AttachCommands.DetachedFlag];

    protected override int MaxPositionals => 1;

    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(10);

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var launch = arguments.Positionals is [var given] && IdeRequest.IsId(given)
            ? given
            : throw Told(new CommandFailure("attach needs a launch id.", ExitCodes.Usage));
        var create = arguments.Has(AttachCommands.NewFlag) ? ReadRequest(arguments) : null;
        var styled = arguments.Has(AttachCommands.StyledUnderlinesFlag);
        var detached = create is not null && arguments.Has(AttachCommands.DetachedFlag);
        if (!detached) RequireTerminal();

        var tmux = TrayTmux.For(paths);
        var commands = new ProcessCommandRunner(ProbeTimeout);
        PrepareConfiguration(tmux, commands, logger);
        if (detached) return Task.FromResult(MakeDetached(tmux, commands, launch, create!, logger));

        var running = commands.Run(tmux.HasSession(launch));
        if (running.ExitCode is not (0 or 1)) throw Told(new CommandFailure(TmuxProblem(running)));

        ProcessStartSpec spec;
        if (running.Succeeded)
        {
            spec = tmux.Attach(launch, styled);
        }
        else if (create is not null)
        {
            spec = NewSession(tmux, commands, launch, create, styled, logger);
        }
        else
        {
            logger.LogInformation("attach: the session {Launch} does not run", launch);
            Tell($"The session {launch} is not running on this server any more.");
            return Task.FromResult(ExitCodes.SessionGone);
        }

        return Task.FromResult(RunInTerminal(spec, launch, logger));
    }

    /// <summary>The new session's run: its folder (made by the tray), agent, subscription, configuration, resume.</summary>
    private static RunRequest ReadRequest(Arguments arguments)
    {
        var folder = arguments.Optional("--cwd", value => value.StartsWith('/') && Directory.Exists(value),
            "the full path of an existing folder") ?? throw Told(arguments.BadValue("--cwd", "a folder for --new"));
        return new RunRequest(
            arguments.Agent(AgentKind.Claude),
            arguments.Optional("--account", Ids.IsAccountId, "a subscription id") ?? AccountsState.MainId,
            arguments.Optional("--resume", Ids.IsSessionId, "a session id"),
            folder,
            false,
            arguments.Optional("--config", LaunchConfigs.IsId, "a launch configuration id"));
    }

    /// <summary>An <c>ssh -T</c> session (no terminal, <c>TERM=dumb</c>) attaches nothing (S6): refused at once.</summary>
    private static void RequireTerminal()
    {
        var term = Environment.GetEnvironmentVariable("TERM");
        if (Console.IsInputRedirected || Console.IsOutputRedirected || string.IsNullOrEmpty(term) || term == "dumb")
            throw Told(new CommandFailure("attach needs a terminal: run it through ssh -t."));
    }

    /// <summary>The configuration written when the tray's text changed; a running server reads it again.</summary>
    private static void PrepareConfiguration(TrayTmux tmux, ICommandRunner commands, ILogger logger)
    {
        bool written;
        try
        {
            written = TmuxConfiguration.Ensure(tmux);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw Told(new CommandFailure($"The tmux folder {tmux.Folder}: {error.Message}", cause: error));
        }

        if (!written) return;

        var reload = commands.Run(tmux.Reload());
        logger.LogInformation("attach: wrote tmux configuration version {Version}{Reloaded}", TmuxConfiguration.Version,
            reload.Succeeded ? ", the running server read it" : "");
    }

    /// <summary>
    ///     The new session with no terminal (an agent asked for it): the launch is its run's ticket, so the server's part
    ///     can type the prompt.
    /// </summary>
    private static int MakeDetached(TrayTmux tmux, ICommandRunner commands, string launch, RunRequest request,
        ILogger logger)
    {
        var program = AttachCommands.ServerRun(ServerCli(), launch, request.Folder, request, true);
        var spec = InScope(tmux.NewDetachedSession(launch, request.Folder, program), tmux, commands, request, logger);
        var made = commands.Run(spec with
        {
            Environment = AttachEnvironment.Changes(Environment.GetEnvironmentVariable, File.Exists)
        });
        if (!made.Succeeded) throw Told(new CommandFailure(TmuxProblem(made)));

        logger.LogInformation("attach: made session {Launch}, detached", launch);
        return ExitCodes.Ok;
    }

    /// <summary>
    ///     The new session, attached to this terminal; the first one starts the tmux server, in a scope of the user's
    ///     manager where that can be made.
    /// </summary>
    private static ProcessStartSpec NewSession(TrayTmux tmux, ICommandRunner commands, string launch, RunRequest request,
        bool styledUnderlines, ILogger logger)
    {
        var program = AttachCommands.ServerRun(ServerCli(), launch, request.Folder, request);
        return InScope(tmux.NewSession(launch, request.Folder, program, styledUnderlines), tmux, commands, request, logger);
    }

    /// <summary>A new session's command, in a scope of the user's manager when it starts the tmux server.</summary>
    private static ProcessStartSpec InScope(ProcessStartSpec spec, TrayTmux tmux, ICommandRunner commands,
        RunRequest request, ILogger logger)
    {
        if (commands.Run(tmux.ListSessions()).Succeeded) return spec;

        var scoped = UserScope.IsAvailable(commands, Environment.GetEnvironmentVariable(UserScope.RuntimeDirVariable));
        logger.LogInformation("attach: starting the tray's tmux server{How} for {Agent} in {Folder}",
            scoped ? " in a scope of the user's manager" : "", AgentKinds.Code(request.Agent), request.Folder);
        return scoped ? UserScope.Wrap(spec) : spec;
    }

    /// <summary>tmux in this terminal until it detaches or its session ends: 0 either way, else tmux's own failure.</summary>
    private static int RunInTerminal(ProcessStartSpec spec, string launch, ILogger logger)
    {
        var info = new ProcessStartInfo(spec.FileName) { UseShellExecute = false };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);
        ProcessEnvironment.Apply(info, AttachEnvironment.Changes(Environment.GetEnvironmentVariable, File.Exists));
        Process process;
        try
        {
            process = Process.Start(info) ?? throw new Win32Exception($"{spec.FileName} did not start.");
        }
        catch (Win32Exception error)
        {
            throw Told(new CommandFailure($"tmux could not be started ({error.Message}): is it installed?", cause: error));
        }

        using (process)
        {
            process.WaitForExit();
            logger.LogInformation("attach: tmux left session {Launch} with {Code}", launch, process.ExitCode);
            return process.ExitCode == 0 ? ExitCodes.Ok : ExitCodes.Failed;
        }
    }

    /// <summary>The server's CLI by the path that outlives an update (<c>current</c>), else this one.</summary>
    private static string ServerCli()
    {
        return ServerNames.CliIn(Host.HomeDirectory()) ?? Environment.ProcessPath ??
               Path.Combine(Host.HomeDirectory(), ServerNames.Current.Cli);
    }

    private static string TmuxProblem(CommandResult result)
    {
        var detail = (result.Error.Length > 0 ? result.Error : result.Output).Trim();
        return $"tmux did not answer (exit {result.ExitCode}): {(detail.Length > 0 ? detail : "is it installed?")}";
    }

    /// <summary>The failure on stderr too: this command logs to its file only, and ssh shows stderr in the terminal.</summary>
    private static CommandFailure Told(CommandFailure failure)
    {
        Tell(failure.Message);
        return failure;
    }

    private static void Tell(string message)
    {
        using var error = Console.OpenStandardError();
        error.Write(Encoding.UTF8.GetBytes($"agents-toolkit: {message}\r\n"));
    }
}
