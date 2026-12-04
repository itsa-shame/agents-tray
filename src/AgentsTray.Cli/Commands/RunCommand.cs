using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Instance;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Versions;
using AgentsTray.Domain;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence.Mapping;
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
            flags and variables of a launch configuration (the tray app's settings).
        """;

    public override CommandWindow Window => CommandWindow.AgentTab;

    protected override IReadOnlyCollection<string> Options => ["--cwd", "--agent", "--account", "--resume", "--config"];

    protected override IReadOnlyCollection<string> Flags => ["--sign-in"];

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var options = ReadOptions(arguments);
        var launch = Resolve(options, await LaunchSettingsFor(options, logger), logger);
        var spec = LaunchChoice.WithFreeze(
            AgentCommand.For(options.Agent, launch.Executable, options.Folder ?? Environment.CurrentDirectory,
                options.AccountId, launch.Token, options.ResumeId,
                options.SignIn, launch.AccountFolder, launch.Config),
            options.Agent, UserEnvironments.For(Host.Current, Host.HomeDirectory()));
        var markers = options.Agent == AgentKind.Claude ? new LaunchMarkerStore(paths.LaunchDir) : null;
        return StartAndWait(spec, options.AccountId, markers, logger);
    }

    /// <summary>
    ///     What the launch takes from the tray app's settings (the agent's chosen install, the subscription, the
    ///     configuration asked for): from the running app when it answers, so a launch from the tray does not start the
    ///     database on its way to the agent; else read from the database in one unit of work, closed before the agent
    ///     runs.
    /// </summary>
    private async Task<LaunchSettings> LaunchSettingsFor(RunOptions options, ILogger logger)
    {
        var query = new LaunchQuery(options.Agent, options.AccountId, options.ConfigId);
        var app = new InstanceClient(InstanceTransports.For(Host.Current, paths.InstanceDir));
        if (await app.AskAsync(query, logger) is { } answered) return answered;

        using var work = SettingsFor(paths, logger).Begin();
        return FromSettings(() => LaunchSettingsMapper.Read(work, query));
    }

    private ResolvedLaunch Resolve(RunOptions options, LaunchSettings settings, ILogger logger)
    {
        var executable = LaunchChoice.Executable(options.Agent, settings.Pref, AgentLocator.FindDefault)
                         ?? throw new CommandFailure(
                             $"{AgentKinds.DisplayName(options.Agent)} ({AgentLocator.CommandName(options.Agent)}) was not found in its install folder or on PATH.");

        string? token;
        string? accountFolder;
        try
        {
            token = options.Agent == AgentKind.Claude ? TokenFor(settings.Account, options.AccountId) : null;
            accountFolder = AgentKinds.HasFolders(options.Agent)
                ? FolderFor(settings.Account, options.Agent, options.AccountId)
                : null;
        }
        catch (Exception error) when (error is InvalidOperationException or TokenProtectionException or IOException
                                          or UnauthorizedAccessException)
        {
            throw new CommandFailure(error.Message, cause: error);
        }

        return new ResolvedLaunch(executable, token, accountFolder, LaunchConfigFor(options, settings.Configs, logger));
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
    /// <param name="configs">The agent's configurations (asked for along with the configuration).</param>
    private static LaunchConfig? LaunchConfigFor(RunOptions options, IReadOnlyList<LaunchConfig>? configs,
        ILogger logger)
    {
        if (options.ConfigId is not { } id) return null;

        var items = configs ?? [];
        if (items.FirstOrDefault(config => config.Id == id) is not { } launch)
        {
            logger.LogWarning("The configuration '{Id}' no longer exists; starting without it.", id);
            return null;
        }

        var problems = LaunchConfigRules.Check(options.Agent, launch, items);
        if (problems.Count > 0)
        {
            logger.LogWarning("The configuration '{Name}' has problems ({Problems}); starting without it.",
                launch.Name, string.Join(", ", problems.Select(p => $"{p.Kind} {p.Subject}")));
            return null;
        }

        return launch;
    }

    /// <param name="account">The subscription with <paramref name="accountId" />, if there is one.</param>
    private static string? TokenFor(Account? account, string accountId)
    {
        if (accountId == AccountsState.MainId) return null;

        if (account is not { Agent: AgentKind.Claude, ProtectedToken: { } protectedToken })
            throw new CommandFailure($"The Claude subscription '{accountId}' is not set up in the tray app.");

        return TokenProtectors.ForCurrentHost().Unprotect(protectedToken);
    }

    /// <summary>
    ///     The folder of a Codex or Antigravity subscription (created if missing); null for the main one, which is the
    ///     agent's own.
    /// </summary>
    /// <param name="account">The subscription with <paramref name="accountId" />, if there is one.</param>
    private string? FolderFor(Account? account, AgentKind agent, string accountId)
    {
        if (TerminalCommands.IsMainAccount(agent, accountId)) return null;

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

    private sealed record RunOptions(
        AgentKind Agent,
        string AccountId,
        string? ResumeId,
        string? Folder,
        bool SignIn,
        string? ConfigId);

    /// <param name="Token">A Claude subscription's token; null for the main one and other agents.</param>
    /// <param name="AccountFolder">A Codex or Antigravity subscription's folder; null for the main one.</param>
    private sealed record ResolvedLaunch(string Executable, string? Token, string? AccountFolder, LaunchConfig? Config);
}