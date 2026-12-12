using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;

namespace AgentsTray.Protocol.Api;

/// <summary>
///     The terminals the backend opens: an agent, a sign-in, an install, a switch, an uninstall, a folder. What runs an
///     agent's CLI names the machine it runs on (the request's or the install's machine, <c>machineId</c>; null = this
///     computer); a folder and the launch methods are this computer's.
/// </summary>
public interface ILaunchApi
{
    /// <summary>macOS: osascript failed after a launch had been reported as started (raised off the UI thread).</summary>
    event EventHandler<ScriptFailure>? ScriptFailed;

    /// <summary>An IDE launch no helper picked up in time: the folder opened, the agent did not start (raised off the UI thread).</summary>
    event EventHandler<HelperSilence>? HelperSilent;

    /// <summary>A launch answered as started came out: its agent opened, or not (raised off the UI thread).</summary>
    event EventHandler<LaunchSettled>? LaunchSettled;

    Task<LaunchOutcome> LaunchAsync(LaunchRequest request);

    /// <summary>A terminal running <c>claude setup-token</c>, for a new Claude subscription.</summary>
    Task<LaunchOutcome> SetupTokenAsync(string? machineId);

    Task<LaunchOutcome> InstallAsync(string? machineId, AgentKind agent, InstallMethod method);

    Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version);

    Task<LaunchOutcome> UninstallAsync(AgentInstall install);

    /// <summary>The folder in the system's file manager.</summary>
    Task<LaunchOutcome> OpenFolderAsync(string folder);

    /// <summary>The backend's data folder in the file manager (created when missing).</summary>
    Task<LaunchOutcome> OpenDataFolderAsync();

    /// <summary>The Linux terminal agents start in while none is set: what an empty terminal field picks.</summary>
    Task<string> AutomaticTerminalAsync();

    /// <summary>
    ///     The launch methods this machine has (terminals, IDEs with their helpers' state); <paramref name="fresh" /> scans
    ///     again whatever the last scan's age (a few seconds).
    /// </summary>
    Task<LaunchAppsSnapshot> AppsAsync(bool fresh);

    /// <summary>The tray's helper (VS Code extension, JetBrains plugin) installed into the IDE <paramref name="appId" />.</summary>
    Task<HelperInstallOutcome> InstallHelperAsync(string appId);

    /// <summary>
    ///     A launch given up: a call that still waits (by its request's <c>callId</c>; a server's launch, whose folder's
    ///     unfinished first copy ends with it) or a started launch whose agent has not opened (by its launch id: its pass is
    ///     taken back, so a terminal that starts late runs nothing, and it settles as dropped). False when neither is known.
    /// </summary>
    Task<bool> CancelAsync(string id);

    // What this backend's machine would run in a terminal, without opening one: a server's backend answers these, and the
    // local backend runs the command in a local terminal through ssh -t (docs/remote-agents/PLAN.md, Launching). Clients
    // call the methods above instead.

    /// <summary><c>claude setup-token</c>, by the machine's chosen claude.</summary>
    Task<LaunchCommand> SetupTokenCommandAsync();

    /// <summary>The CLI's <c>run --sign-in</c> of a Codex or Antigravity subscription.</summary>
    Task<LaunchCommand> SignInCommandAsync(AgentKind agent, string accountId);

    /// <summary>The CLI's <c>install</c> of an agent with one of its methods.</summary>
    Task<LaunchCommand> InstallCommandAsync(AgentKind agent, InstallMethod method);

    /// <summary>The CLI's <c>switch</c> of one install to another version.</summary>
    Task<LaunchCommand> SwitchCommandAsync(AgentInstall install, string version);

    /// <summary>The CLI's <c>uninstall</c> of one install.</summary>
    Task<LaunchCommand> UninstallCommandAsync(AgentInstall install);

    /// <summary>
    ///     A server's place for a local folder's copy (<c>~/projects/&lt;name&gt;</c>, <c>ServerFolders.NameFor</c>), made
    ///     when missing: its full path there. Only a server's backend answers; the local backend asks it before it starts an
    ///     agent there.
    /// </summary>
    Task<string> PrepareFolderAsync(string name);
}
