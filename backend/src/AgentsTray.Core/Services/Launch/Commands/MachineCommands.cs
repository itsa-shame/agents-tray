using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations.Freeze;
using AgentsTray.Core.Services.Installations.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Commands;

/// <summary>
///     What this machine's terminals run for a sign-in, <c>claude setup-token</c> and a CLI's install, switch or
///     uninstall, as a <see cref="LaunchCommand" /> instead of a terminal (docs/remote-agents/PLAN.md, Launching): a
///     server's backend answers the local one with it, and the local backend runs it in a local terminal through
///     <c>ssh -t</c>. Absolute paths only (the CLI, the agent's chosen install), never the login shell's PATH; the
///     variables the command needs (<paramref name="environment" />: a server's PATH with the tray's <c>~/.local/bin</c>
///     first; the Antigravity CLI's freeze, which an SSH login does not read from the user's environment file); the home
///     folder as its folder. Codex signs in through its remote flow (<c>--device-auth</c>).
/// </summary>
/// <param name="versions">The agents' chosen installs (the versions page).</param>
/// <param name="environment">Variables every command gets.</param>
public sealed class MachineCommands(
    IAgentsService agents,
    Func<AgentVersionPrefs> versions,
    TrayCli cli,
    string home,
    IUserEnvironment userEnvironment,
    IReadOnlyDictionary<string, string?> environment)
{
    public LaunchCommand SetupToken()
    {
        var claude = LaunchChoice.Executable(agents.Claude, versions().For(AgentKind.Claude));
        return claude is null
            ? LaunchCommand.Refused(new LaunchOutcome.ClaudeNotFound())
            : Command(AgentKind.Claude, () => [claude, "setup-token"]);
    }

    /// <summary><c>run --sign-in</c> of a Codex or Antigravity subscription; Codex's through its remote flow.</summary>
    public LaunchCommand SignIn(AgentKind agent, string accountId)
    {
        if (MissingCli() is { } missing) return missing;

        var found = agents.Find(agent);
        if (LaunchChoice.Executable(found, versions().For(agent)) is null)
            return LaunchCommand.Refused(new LaunchOutcome.AgentNotFound(agent, found.CommandName));

        return Command(agent, () =>
        {
            var run = TerminalCommands.RunArguments(cli.Os, new LaunchRequest(home, accountId, null, agent, true));
            if (agent == AgentKind.Codex) run.Add(TerminalCommands.DeviceAuthOption);
            return [cli.Path, .. run];
        });
    }

    public LaunchCommand Install(AgentKind agent, InstallMethod method)
    {
        return MissingCli() ?? Command(agent, () =>
            [cli.Path, .. TerminalCommands.InstallArguments(cli.Os, new InstallRequest(agent, method, home))]);
    }

    public LaunchCommand Switch(AgentInstall install, string version)
    {
        return MissingCli() ?? Command(install.Agent, () =>
        [
            cli.Path,
            .. TerminalCommands.SwitchArguments(cli.Os,
                new SwitchRequest(install.Agent, install.Executable, version, home))
        ]);
    }

    public LaunchCommand Uninstall(AgentInstall install)
    {
        return MissingCli() ?? Command(install.Agent, () =>
        [
            cli.Path,
            .. TerminalCommands.UninstallArguments(cli.Os, new UninstallRequest(install.Agent, install.Executable, home))
        ]);
    }

    /// <summary>The machine's user environment (the Antigravity CLI's freeze) for <paramref name="os" />.</summary>
    public static IUserEnvironment UserEnvironmentOf(HostOs os, string home)
    {
        return UserEnvironments.For(os, home);
    }

    private LaunchCommand? MissingCli()
    {
        return cli.Exists ? null : LaunchCommand.Refused(new LaunchOutcome.CliMissing(cli.Path));
    }

    /// <summary>The program and its arguments (checked as they are built), with the variables and the freeze.</summary>
    private LaunchCommand Command(AgentKind agent, Func<IReadOnlyList<string>> words)
    {
        IReadOnlyList<string> command;
        try
        {
            command = words();
        }
        catch (ArgumentException error)
        {
            return LaunchCommand.Refused(new LaunchOutcome.Failed(error.Message));
        }

        var spec = new ProcessStartSpec(command[0], command.Skip(1).ToList(), environment, home);
        return LaunchCommand.Of(LaunchChoice.WithFreeze(spec, agent, userEnvironment));
    }
}
