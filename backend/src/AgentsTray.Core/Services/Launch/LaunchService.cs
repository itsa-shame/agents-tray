using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Helpers;
using AgentsTray.Core.Services.Installations.Plans;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Launch;

/// <summary>The terminals the app opens, with the settings in use (terminal, launch configurations, chosen installs).</summary>
public sealed class LaunchService(
    IAgentsService agents,
    ISettingsService settings,
    TrayCli cli,
    ProcessLauncher launcher,
    ILogger<LaunchService> logger) : ILaunchService
{
    public event Action<CommandResult>? ScriptFailed;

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

        var outcome = Start("launch", AgentKinds.Code(request.Agent),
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
        return LinuxTerminals.Resolve(configured, Environment.GetEnvironmentVariable("TERMINAL"),
            program => LinuxTerminals.IsOnPath(program, Environment.GetEnvironmentVariable("PATH")));
    }
}