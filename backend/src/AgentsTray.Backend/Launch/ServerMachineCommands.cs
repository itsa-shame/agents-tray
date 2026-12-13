using AgentsTray.Backend.Machines;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Backend.Launch;

/// <summary>
///     What a server's terminals would run, without opening one (docs/remote-agents/PLAN.md, Launching): absolute paths
///     and its variables, or why not. The local backend runs the answer in a terminal here through <c>ssh -t</c>
///     (<see cref="ServerTerminals" />).
/// </summary>
internal sealed class ServerMachineCommands(ServerMachineHost server)
{
    /// <summary><c>claude setup-token</c>, by the server's chosen claude.</summary>
    public Task<LaunchCommand> SetupTokenAsync()
    {
        return server.AskAsync((machine, _) => machine.Commands.SetupTokenAsync());
    }

    /// <summary>The CLI's <c>run --sign-in</c> of a Codex or Antigravity subscription.</summary>
    public Task<LaunchCommand> SignInAsync(AgentKind agent, string accountId)
    {
        return server.AskAsync((machine, _) => machine.Commands.SignInAsync(agent, accountId));
    }

    public Task<LaunchCommand> InstallAsync(AgentKind agent, InstallMethod method)
    {
        return server.AskAsync((machine, _) => machine.Commands.InstallAsync(agent, method));
    }

    public Task<LaunchCommand> SwitchAsync(AgentInstall install, string version)
    {
        return server.AskAsync((machine, _) => machine.Commands.SwitchAsync(ServerStamps.Unstamp(install), version));
    }

    public Task<LaunchCommand> UninstallAsync(AgentInstall install)
    {
        return server.AskAsync((machine, _) => machine.Commands.UninstallAsync(ServerStamps.Unstamp(install)));
    }
}
