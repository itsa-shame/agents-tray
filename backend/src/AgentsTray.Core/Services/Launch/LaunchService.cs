using System.Collections.Concurrent;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Helpers;
using AgentsTray.Core.Services.Installations.Plans;
using AgentsTray.Core.Services.Launch.Apps;
using AgentsTray.Core.Services.Launch.Apps.Models;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Launch;

/// <summary>
///     The terminals the app opens, with the settings in use (terminal, launch configurations and methods, chosen
///     installs).
/// </summary>
/// <param name="apps">The launch methods besides the system's terminal; null = the system's terminal only.</param>
/// <param name="ide">The IDE helpers attached to the backend; null = no launches in IDEs.</param>
public sealed class LaunchService(
    IAgentsService agents,
    ISettingsService settings,
    TrayCli cli,
    ProcessLauncher launcher,
    ILogger<LaunchService> logger,
    LaunchApps? apps = null,
    IIdeHelpers? ide = null) : ILaunchService
{
    public event Action<CommandResult>? ScriptFailed;

    public event Action<HelperSilence>? HelperSilent;

    /// <summary>The IDE launches this backend made: their app and folder, for <see cref="FocusInIdeAsync" />.</summary>
    private readonly ConcurrentDictionary<string, (FoundApp App, string Folder)> _ideLaunches = new();

    /// <summary>1 once <see cref="IIdeHelpers.Dropped" /> is watched (at the first launch in an IDE).</summary>
    private int _watchingIde;

    public LaunchOutcome Launch(LaunchRequest request)
    {
        // New agents and resumes run with the agent's active launch configuration; sign-ins never do.
        request = request with
        {
            ConfigId = request.SignIn
                ? null
                : request.ConfigId ?? settings.Config.LaunchConfigs.For(request.Agent)
                    .ForSubscription(request.AccountId)?.Id
        };
        if (!Directory.Exists(request.Folder)) return new LaunchOutcome.FolderMissing(request.Folder);

        if (MissingCli("launch") is { } missing) return missing;

        // The CLI looks for the agent again inside the terminal (a macOS app gets a minimal PATH, so a miss here is only
        // final on Windows and Linux).
        var agent = agents.Find(request.Agent);
        if (request.Agent != AgentKind.Claude && cli.Os != HostOs.MacOS
                                              && LaunchChoice.Executable(agent,
                                                  settings.Config.Versions.For(request.Agent)) is null)
            return new LaunchOutcome.AgentNotFound(request.Agent, agent.CommandName);

        var outcome = StartWithMethod(request)
                      ?? Start("launch", AgentKinds.Code(request.Agent),
                          () => Terminals().ForAgent(request, cli.Path, settings.Config.Terminal));
        if (outcome is LaunchOutcome.Started && request.ResumeSessionId is null && !request.SignIn)
            RememberFolder(request.Folder);

        return outcome;
    }

    public LaunchOutcome SetupToken()
    {
        var claude = LaunchChoice.Executable(agents.Claude, settings.Config.Versions.For(AgentKind.Claude))
                     ?? (cli.Os == HostOs.MacOS ? MacTerminalCommands.BareClaude : null);
        return claude is null
            ? new LaunchOutcome.ClaudeNotFound()
            : Start("setup-token", "claude", () => Terminals().ForSetupToken(claude, Host.HomeDirectory()));
    }

    public LaunchOutcome Install(AgentKind agent, InstallMethod method)
    {
        if (MissingCli("install") is { } missing) return missing;

        var outcome = Start("install", AgentKinds.Code(agent),
            () => Terminals().ForInstall(new InstallRequest(agent, method, Host.HomeDirectory()), cli.Path));
        if (outcome is LaunchOutcome.Started)
            logger.LogInformation("install: {Agent} with {Method}", AgentKinds.Code(agent), InstallPlans.Code(method));

        return outcome;
    }

    public LaunchOutcome Switch(AgentInstall install, string version)
    {
        if (MissingCli("switch") is { } missing) return missing;

        var outcome = Start("switch", AgentKinds.Code(install.Agent), () => Terminals().ForSwitch(
            new SwitchRequest(install.Agent, install.Executable, version, Host.HomeDirectory()), cli.Path));
        if (outcome is LaunchOutcome.Started)
            logger.LogInformation("switch: {Agent} {Method} {From} -> {To}", AgentKinds.Code(install.Agent),
                install.Method, install.Version ?? "?", version);

        return outcome;
    }

    public LaunchOutcome Uninstall(AgentInstall install)
    {
        if (MissingCli("uninstall") is { } missing) return missing;

        var outcome = Start("uninstall", AgentKinds.Code(install.Agent), () => Terminals().ForUninstall(
            new UninstallRequest(install.Agent, install.Executable, Host.HomeDirectory()), cli.Path));
        if (outcome is LaunchOutcome.Started)
            logger.LogInformation("uninstall: {Agent} {Method} {Executable}", AgentKinds.Code(install.Agent),
                install.Method, install.Executable);

        return outcome;
    }

    public LaunchOutcome OpenCommand(string what, string agent, ProcessStartSpec command, bool keepWindow)
    {
        var outcome = Start(what, agent,
            () => Terminals().ForCommand(command.FileName, command.Arguments, Host.HomeDirectory(), keepWindow));
        if (outcome is LaunchOutcome.Started) logger.LogInformation("{What}: {Agent} in a terminal", what, agent);

        return outcome;
    }

    public LaunchOutcome OpenFolder(string folder)
    {
        return Directory.Exists(folder)
            ? Start("open folder", "-", () => FolderCommand.For(cli.Os, folder))
            : new LaunchOutcome.FolderMissing(folder);
    }

    public void CloseTerminalWhenDone(string tty)
    {
        if (cli.Os == HostOs.MacOS) Start("close terminal", "-", () => MacTerminalCommands.CloseWhenDone(tty));
    }

    public string AutomaticTerminal()
    {
        return LinuxTerminal(null);
    }

    /// <summary>The apps, an IDE that has not loaded its just installed helper marked (it waits for its restart).</summary>
    public LaunchAppsSnapshot Apps(bool fresh)
    {
        var snapshot = apps?.Snapshot(fresh) ?? new LaunchAppsSnapshot([], TerminalApps.SystemId(cli.Os));
        return ide is null
            ? snapshot
            : snapshot with
            {
                Apps = snapshot.Apps.Select(app => ide.AwaitsRestart(app.Id) ? app with { RestartPending = true } : app)
                    .ToList()
            };
    }

    public async Task<bool> FocusInIdeAsync(string launchId)
    {
        if (ide is null || !IdeRequest.IsId(launchId)) return false;

        var shown = await ide.FocusAsync(launchId).ConfigureAwait(false);
        // The IDE's launcher brings the folder's window forward; Neovim's would start another one.
        if (_ideLaunches.TryGetValue(launchId, out var launch) && launch.App.App.Kind != LaunchAppKind.Neovim)
            Start("focus", launch.App.App.Id, () => IdeCommands.OpenFolder(cli.Os, launch.App, launch.Folder));

        return shown;
    }

    public async Task<bool> CloseInIdeAsync(string launchId)
    {
        if (ide is null || !IdeRequest.IsId(launchId)) return false;

        var closing = await ide.CloseAsync(launchId).ConfigureAwait(false);
        if (closing)
            logger.LogInformation("stop: the helper of launch {Id} closes its window", launchId);
        else
            logger.LogWarning("stop: no attached helper closes the window of launch {Id}", launchId);
        return closing;
    }

    public HelperInstallOutcome InstallHelper(string appId)
    {
        if (apps?.Find(appId, true) is not { App.IsIde: true } found)
            return new HelperInstallOutcome(LaunchHelperState.NotNeeded, false, $"No IDE {appId} on this machine.");

        var outcome = apps.Installer.Install(found);
        apps.Scan(true);
        // A JetBrains IDE that runs loads the plugin only when it starts again; Neovim's plugin goes to a new Neovim.
        if (outcome is { RestartNeeded: true, Error: null } && found.App.Kind == LaunchAppKind.JetBrains)
            ide?.AwaitRestart(found.App.Id);
        return outcome;
    }

    private LaunchOutcome? MissingCli(string what)
    {
        if (cli.Exists) return null;

        logger.LogError("{What}: missing {CliPath}", what, cli.Path);
        return new LaunchOutcome.CliMissing(cli.Path);
    }

    /// <summary>
    ///     Starts the terminal command; macOS's osascript is followed to its end, and when it could not open Terminal,
    ///     <see cref="ScriptFailed" /> tells.
    /// </summary>
    /// <param name="what">The log's prefix (launch, install…); <paramref name="agent" /> is the agent's code.</param>
    private LaunchOutcome Start(string what, string agent, Func<ProcessStartSpec> command)
    {
        ProcessStartSpec spec;
        try
        {
            spec = command();
        }
        catch (ArgumentException error)
        {
            logger.LogError(error, "{What}: bad request for {Agent}", what, agent);
            return new LaunchOutcome.Failed(error.Message);
        }

        var failure = spec.FileName == MacTerminalCommands.OsaScript
            ? launcher.StartWatched(spec, result => ScriptFailed?.Invoke(result))
            : launcher.Start(spec);
        return failure is null ? new LaunchOutcome.Started() : new LaunchOutcome.Failed(failure);
    }

    /// <summary>
    ///     The launch in the subscription's method (its own, else the default) when that is not the system's terminal; null
    ///     = the system's terminal takes it (no method chosen, or a sign-in, which never opens an IDE).
    /// </summary>
    private LaunchOutcome? StartWithMethod(LaunchRequest request)
    {
        var appId = settings.Config.LaunchMethods.ForSubscription(request.Agent, request.AccountId);
        if (apps is null || appId is null || appId == TerminalApps.SystemId(cli.Os)) return null;

        if (apps.Find(appId) is not { } found)
        {
            logger.LogError("launch: {App} is not on this machine", appId);
            return new LaunchOutcome.AppMissing(appId);
        }

        if (found.App.IsIde) return request.SignIn ? null : StartInIde(found, request);

        return Start("launch", AgentKinds.Code(request.Agent), () => cli.Os == HostOs.Linux
            ? new LinuxTerminalCommands(found.App.Path).ForAgent(request, cli.Path, settings.Config.Terminal)
            : AppTerminals.ForAgent(cli.Os, found.App, request, cli.Path, LoginShell()));
    }

    /// <summary>
    ///     A launch for the IDE's helpers (it waits until one of that IDE with the folder open opens it), its pass, then the
    ///     folder opened in the IDE; a launch no helper opened within <see cref="IdeLaunchPasses.PickUpTime" /> is dropped and
    ///     <see cref="HelperSilent" /> tells.
    /// </summary>
    private LaunchOutcome StartInIde(FoundApp found, LaunchRequest request)
    {
        if (found.App.Helper == LaunchHelperState.Missing)
            return new LaunchOutcome.HelperMissing(found.App.Id, found.App.Name);
        if (ide is null) return new LaunchOutcome.Failed("This backend serves no IDE helpers.");

        WatchIde();
        var passes = apps!.Passes;
        var id = IdeLaunchPasses.NewId();
        IdeRequest launch;
        try
        {
            var run = TerminalCommands.RunArguments(cli.Os, request);
            run.InsertRange(1, ["--cwd", request.Folder, IdeRequest.LaunchOption, id]);
            var now = DateTimeOffset.UtcNow;
            passes.WritePass(id, now);
            launch = new IdeRequest(id, found.App.Id, request.Folder, AgentKinds.DisplayName(request.Agent),
                [cli.Path, .. run], now);
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "launch: no launch for {App}", found.App.Id);
            passes.DropPass(id);
            return new LaunchOutcome.Failed(error.Message);
        }

        _ideLaunches[id] = (found, request.Folder);
        ide.Launch(launch);
        // Neovim runs in a terminal: one that has the folder open takes the launch as it is; else a new terminal starts it.
        var alreadyOpen = found.App.Kind == LaunchAppKind.Neovim && ide.HasFolder(found.App.Id, request.Folder);
        var outcome = alreadyOpen
            ? new LaunchOutcome.Started()
            : Start("launch", AgentKinds.Code(request.Agent), () => OpenInIde(found, request.Folder));
        if (outcome is not LaunchOutcome.Started)
        {
            ide.Cancel(id);
            passes.DropPass(id);
            _ideLaunches.TryRemove(id, out _);
            return outcome;
        }

        logger.LogInformation("launch: {Agent} in {App}, launch {Id}", AgentKinds.Code(request.Agent), found.App.Id, id);
        return new LaunchOutcome.Started(id);
    }

    /// <summary>The IDE's launcher on the folder; for Neovim a new terminal window running it in the folder.</summary>
    private ProcessStartSpec OpenInIde(FoundApp found, string folder)
    {
        return found.App.Kind == LaunchAppKind.Neovim
            ? Terminals().ForProgram(found.App.Path, folder)
            : IdeCommands.OpenFolder(cli.Os, found, folder);
    }

    private void WatchIde()
    {
        if (Interlocked.Exchange(ref _watchingIde, 1) == 0) ide!.Dropped += IdeLaunchDropped;
    }

    /// <summary>No helper opened the launch (or it refused or failed): its pass goes, the clients are told.</summary>
    private void IdeLaunchDropped(IdeRequest launch)
    {
        apps?.Passes.DropPass(launch.Id);
        _ideLaunches.TryRemove(launch.Id, out _);
        HelperSilent?.Invoke(new HelperSilence(launch.App, launch.Folder, launch.Id));
    }

    /// <summary>macOS: the user's shell, which the terminals besides Terminal start the CLI through.</summary>
    private static string LoginShell()
    {
        return Environment.GetEnvironmentVariable("SHELL") is { Length: > 1 } shell && shell.StartsWith('/')
            ? shell
            : "/bin/zsh";
    }

    /// <summary>A new agent's folder becomes the last folder: the default while none is pinned.</summary>
    private void RememberFolder(string folder)
    {
        try
        {
            settings.RememberFolder(folder);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The agent runs; only the default for the next one stays as it was (the settings logged why).
        }
    }

    private ITerminalCommands Terminals()
    {
        return TerminalCommands.For(cli.Os, cli.Os == HostOs.Linux ? LinuxTerminal(settings.Config.TerminalApp) : null);
    }

    private static string LinuxTerminal(string? configured)
    {
        return LinuxTerminals.Current(configured);
    }
}