using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;

namespace AgentsTray.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     What the Add subscription window asks of the shell (AgentActions over the backend), each call on the machine
///     chosen (null: this computer). A call that fails is told by its result (an error text) or by the backend's
///     <c>BackendException</c> for the window to word.
/// </summary>
public interface IAddSubscriptionActions
{
    /// <summary>A Claude subscription from a setup token; the error text, or null when it was added.</summary>
    Task<string?> AddAccountAsync(string? machineId, string name, string token);

    /// <summary>A terminal running <c>claude setup-token</c> there (a server's through ssh).</summary>
    void OpenSetupToken(string? machineId);

    /// <summary>
    ///     The agent's main subscription there under another name in the tray (before its sign-in); the error text, or
    ///     null when it was renamed.
    /// </summary>
    Task<string?> RenameMainAsync(string? machineId, AgentKind agent, string name);

    /// <summary>The main Codex or Antigravity subscription's sign-in in a terminal there.</summary>
    void SignIn(string? machineId, AgentKind agent);

    /// <summary>What the agent's master there has to copy into a new subscription's folder.</summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent);

    /// <summary>The name of the agent's master there (what a new folder copies from); empty when there is none listed.</summary>
    string MasterName(string? machineId, AgentKind agent);

    /// <summary>A subscription with a folder of its own (any agent), then its sign-in; the error text, or null.</summary>
    Task<string?> AddFolderAccountAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items);

    Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent);

    Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method);

    /// <summary>A terminal installing the agent there with the method.</summary>
    void InstallAgent(string? machineId, AgentKind agent, InstallMethod method);
}
