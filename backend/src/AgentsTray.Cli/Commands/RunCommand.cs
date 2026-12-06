using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Instance.Transports;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Run;
using AgentsTray.Core.Services.Sessions.Helpers;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Subscriptions.Protection;
using AgentsTray.Domain;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;
using AgentsTray.Persistence.Mapping;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Runs inside the new terminal tab: starts the agent in the folder and waits for it. For Claude it
///     also puts the subscription's token into claude's environment (never on a command line) and
///     writes a launch marker; a Codex or Antigravity subscription besides the main one runs on its own
///     folder (CODEX_HOME; --gemini_dir with the login in a file there).
/// </summary>
internal sealed class RunCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "run";

    public override string Usage =>
        """
        run [--cwd <folder>] [--agent claude|codex|antigravity] [--account <id>] [--resume <id>] [--sign-in] [--config <id>]
            Starts the agent in the folder (default: the current one) and waits for it; --account picks the
            subscription (default: the main one), --sign-in runs codex login instead (Codex only), --config adds the
            flags and variables of a launch configuration (the tray app's settings).
        """;

    public override CommandWindow Window => CommandWindow.AgentTab;

    protected override IReadOnlyCollection<string> Options => ["--cwd", "--agent", "--account", "--resume", "--config"];

    protected override IReadOnlyCollection<string> Flags => ["--sign-in"];

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var request = ReadRequest(arguments);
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
        return StartAndWait(spec, request.AccountId, markers, logger);
    }

    /// <summary>
    ///     What the launch takes from the tray app's settings (the agent's chosen install, the subscription, the
    ///     configuration asked for): from the running app when it answers, so a launch from the tray does not start the
    ///     database on its way to the agent; else read from the database in one unit of work, closed before the agent
    ///     runs.
    /// </summary>
    private async Task<LaunchSettings> LaunchSettingsFor(LaunchQuery query, ILogger logger)
    {
        var app = new InstanceClient(InstanceTransports.For(Host.Current, paths.InstanceDir));
        if (await app.AskAsync(query, logger) is { } answered) return answered;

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
            arguments.Optional("--config", LaunchConfigs.IsId, "a launch configuration id"));
    }

    /// <param name="markers">Where to note the claude process's subscription; null for other agents.</param>
    private static int StartAndWait(ProcessStartSpec spec, string accountId, LaunchMarkerStore? markers, ILogger logger)
    {
        var info = StartInfoFor(spec);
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
}