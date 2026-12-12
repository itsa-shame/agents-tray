using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch;

/// <summary>
///     Opens terminals: an agent through the tray's CLI (<c>agents-tray-cli run</c>: new, resumed, signing in), Claude's
///     <c>setup-token</c>, and the CLI's tool windows (install, switch, uninstall). Nothing is waited for.
/// </summary>
public interface ILaunchService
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

    /// <summary><c>claude setup-token</c> in a terminal: the token a new Claude subscription is added with.</summary>
    /// <summary>
    ///     An agent on a server (docs/remote-agents/PLAN.md, Launching): the subscription's launch method here (its key's)
    ///     runs the local runner, which attaches to the launch's session there; started with the launch's id. The folder
    ///     is this computer's; the agent and its configuration are the server's business.
    /// </summary>
    LaunchOutcome LaunchOnServer(LaunchRequest request, ServerRun server);

    LaunchOutcome SetupToken();

    LaunchOutcome Install(AgentKind agent, InstallMethod method);

    LaunchOutcome Switch(AgentInstall install, string version);

    LaunchOutcome Uninstall(AgentInstall install);

    /// <summary>
    ///     The system's terminal (as setup-token and the installs use it) running <paramref name="command" /> in the home
    ///     folder: <c>ssh -t</c> to a server for a sign-in or a CLI's install there. <paramref name="keepWindow" />: the window
    ///     stays after it ended (setup-token's token is read from it).
    /// </summary>
    /// <param name="what">The log's prefix; <paramref name="agent" /> is the agent's code.</param>
    /// <param name="subscriptionKey">
    ///     The subscription whose launch method opens it (a sign-in); null = the default method. An IDE as the method
    ///     means the system's terminal, as for sign-ins here.
    /// </param>
    LaunchOutcome OpenCommand(string what, AgentKind agent, ProcessStartSpec command, bool keepWindow,
        string? subscriptionKey = null);

    /// <summary>The folder in the system's file manager.</summary>
    LaunchOutcome OpenFolder(string folder);

    /// <summary>
    ///     macOS: closes the Terminal window of the tab on <paramref name="tty" /> once nothing runs in it (an agent's run
    ///     ended with 0); Terminal's default profile would keep it. Elsewhere the terminal closes on its own: nothing.
    /// </summary>
    void CloseTerminalWhenDone(string tty);

    /// <summary>The Linux terminal agents start in while none is set: what an empty terminal field picks.</summary>
    string AutomaticTerminal();

    /// <summary>The launch methods this machine has; <paramref name="fresh" /> scans again whatever the last scan's age.</summary>
    LaunchAppsSnapshot Apps(bool fresh);

    /// <summary>
    ///     The terminal of an IDE launch shown by its helper, and the IDE's window of its folder brought forward by the
    ///     IDE's launcher (when this backend made the launch); false when no attached helper runs it.
    /// </summary>
    Task<bool> FocusInIdeAsync(string launchId);

    /// <summary>
    ///     The helper of an IDE launch asked to close its tab and the window that holds it (a Stop with "close the
    ///     window" chosen); false when no attached helper runs it.
    /// </summary>
    Task<bool> CloseInIdeAsync(string launchId);

    /// <summary>The tray's helper installed into the IDE <paramref name="appId" />.</summary>
    HelperInstallOutcome InstallHelper(string appId);
}