using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch;

/// <summary>
///     Opens terminals: an agent through the tray's CLI (<c>agents-toolkit-cli run</c>: new, resumed, signing in) and the
///     CLI's tool windows (install, switch, uninstall). Nothing is waited for.
/// </summary>
public interface ILaunchService : IRunnerDesktop
{
    /// <summary>
    ///     macOS: osascript, which asks Terminal to run the command, ended with an error (the Automation permission
    ///     refused or unanswered, …). Raised off the calling thread.
    /// </summary>
    event Action<CommandResult>? ScriptFailed;

    /// <summary>An IDE launch no helper picked up in time (the request was withdrawn). Raised off the calling thread.</summary>
    event Action<HelperSilence>? HelperSilent;

    /// <summary>
    ///     The agent in a terminal, with the agent's launch configuration for the subscription (none when signing in);
    ///     a new agent's folder becomes the last folder.
    /// </summary>
    LaunchOutcome Launch(LaunchRequest request);

    /// <summary>
    ///     An agent on a server (docs/remote-agents/PLAN.md, Launching): the subscription's launch method here (its key's)
    ///     runs the local runner, which attaches to the launch's session there; started with the launch's id. The folder
    ///     is this computer's; the agent and its configuration are the server's business.
    /// </summary>
    LaunchOutcome LaunchOnServer(LaunchRequest request, ServerRun server);

    LaunchOutcome Install(AgentKind agent, InstallMethod method);

    LaunchOutcome Switch(AgentInstall install, string version);

    LaunchOutcome Uninstall(AgentInstall install);

    /// <summary>
    ///     The system's terminal (as the installs use it) running <paramref name="command" /> in the home folder:
    ///     <c>ssh -t</c> to a server for a sign-in or a CLI's install there.
    /// </summary>
    /// <param name="what">The log's prefix; <paramref name="agent" /> is the agent's code.</param>
    /// <param name="subscriptionKey">
    ///     The subscription whose launch method opens it (a sign-in); null = the default method. An IDE as the method
    ///     means the system's terminal, as for sign-ins here.
    /// </param>
    LaunchOutcome OpenCommand(string what, AgentKind agent, ProcessStartSpec command, string? subscriptionKey = null);

    /// <summary>The folder in the system's file manager.</summary>
    LaunchOutcome OpenFolder(string folder);

    /// <summary>The Linux terminal agents start in while none is set: what an empty terminal field picks.</summary>
    string AutomaticTerminal();

    /// <summary>The launch methods this machine has; <paramref name="fresh" /> scans again whatever the last scan's age.</summary>
    LaunchAppsSnapshot Apps(bool fresh);

    /// <summary>The tray's helper installed into the IDE <paramref name="appId" />.</summary>
    HelperInstallOutcome InstallHelper(string appId);
}