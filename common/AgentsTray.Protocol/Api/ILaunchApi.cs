using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Protocol.Api;

/// <summary>The terminals the backend opens: an agent, a sign-in, an install, a switch, an uninstall, a folder.</summary>
public interface ILaunchApi
{
    /// <summary>macOS: osascript failed after a launch had been reported as started (raised off the UI thread).</summary>
    event EventHandler<ScriptFailure>? ScriptFailed;

    Task<LaunchOutcome> LaunchAsync(LaunchRequest request);

    /// <summary>A terminal running <c>claude setup-token</c>, for a new Claude subscription.</summary>
    Task<LaunchOutcome> SetupTokenAsync();

    Task<LaunchOutcome> InstallAsync(AgentKind agent, InstallMethod method);

    Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version);

    Task<LaunchOutcome> UninstallAsync(AgentInstall install);

    /// <summary>The folder in the system's file manager.</summary>
    Task<LaunchOutcome> OpenFolderAsync(string folder);

    /// <summary>The backend's data folder in the file manager (created when missing).</summary>
    Task<LaunchOutcome> OpenDataFolderAsync();

    /// <summary>The Linux terminal agents start in while none is set: what an empty terminal field picks.</summary>
    Task<string> AutomaticTerminalAsync();
}
