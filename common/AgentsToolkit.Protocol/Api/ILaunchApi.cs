using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Protocol.Api;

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

    /// <summary>
    ///     The prompt of a session an agent asked for did not get into its input: the client offers it to copy (raised off
    ///     the UI thread).
    /// </summary>
    event EventHandler<UntypedPrompt>? PromptNotTyped;

    Task<LaunchOutcome> LaunchAsync(LaunchRequest request);

    /// <summary>
    ///     A session an agent asked for: launched as any other, with the prompt pasted into the agent's input. Answers once
    ///     the prompt is there, or after 45 s that the tray goes on trying (docs/open-session/PLAN.md).
    /// </summary>
    /// <param name="token">The asking agent's token (docs/mcp-tokens/PLAN.md); refused without one that allows this.</param>
    /// <param name="send">Send the prompt once it stands in the input; otherwise the user does.</param>
    Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, string token, bool send);

    /// <summary>
    ///     An agent run without a terminal for another one: the prompt is sent at once. Answers with the run started; its
    ///     answer comes from <see cref="HeadlessRunAsync" />.
    /// </summary>
    /// <param name="token">The asking agent's token; refused without one that allows this.</param>
    /// <param name="caller">The process that asks, so a headless run cannot start others; 0 when it is not told.</param>
    Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, string token, int caller);

    /// <summary>A headless run now, or as it ended when that is within <paramref name="waitSeconds" /> (at most 60).</summary>
    Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds);

    /// <summary>Ends a headless run with everything it started; one that has ended stays as it is.</summary>
    Task<HeadlessRun> StopHeadlessAsync(string id);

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
}
