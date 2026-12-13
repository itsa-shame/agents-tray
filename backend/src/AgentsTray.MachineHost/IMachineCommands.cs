using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;

namespace AgentsTray.MachineHost;

/// <summary>
///     What a machine's terminals would run, without opening one (docs/remote-agents/PLAN.md, Launching): absolute paths
///     and the machine's variables, or why not. A server answers these, and the backend that reaches it runs the answer
///     in a terminal of its own through <c>ssh -t</c>.
/// </summary>
public interface IMachineCommands
{
    /// <summary><c>claude setup-token</c>, by the machine's chosen claude.</summary>
    Task<LaunchCommand> SetupTokenAsync();

    /// <summary>The CLI's <c>run --sign-in</c> of a Codex or Antigravity subscription.</summary>
    Task<LaunchCommand> SignInAsync(AgentKind agent, string accountId);

    /// <summary>The CLI's <c>install</c> of an agent with one of its methods.</summary>
    Task<LaunchCommand> InstallAsync(AgentKind agent, InstallMethod method);

    /// <summary>The CLI's <c>switch</c> of one install to another version.</summary>
    Task<LaunchCommand> SwitchAsync(AgentInstall install, string version);

    /// <summary>The CLI's <c>uninstall</c> of one install.</summary>
    Task<LaunchCommand> UninstallAsync(AgentInstall install);
}
