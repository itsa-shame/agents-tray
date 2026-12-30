using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     What the Add subscription window asks of the shell (AgentActions over the backend), each call on the machine
///     chosen (null: this computer). A call that fails is told by its result (an error text) or by the backend's
///     <c>BackendException</c> for the window to word.
/// </summary>
public interface IAddSubscriptionActions
{
    /// <summary>
    ///     The agent's main subscription there under another name in the tray (before its sign-in); the error text, or
    ///     null when it was renamed.
    /// </summary>
    Task<string?> RenameMainAsync(string? machineId, AgentKind agent, string name);

    /// <summary>The main Codex or Antigravity subscription's sign-in in a terminal there.</summary>
    void SignIn(string? machineId, AgentKind agent);

    /// <summary>
    ///     What the agent's master there has to copy into a new subscription's folder; without what the shared toolkit
    ///     brings when it is on and the subscription is to be connected (<paramref name="sharedToolkit" />).
    /// </summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent, bool sharedToolkit = true);

    /// <summary>The name of the agent's master there (what a new folder copies from); empty when there is none listed.</summary>
    string MasterName(string? machineId, AgentKind agent);

    /// <summary>A subscription with a folder of its own (any agent), then its sign-in; the error text, or null.</summary>
    /// <param name="sharedMemory">Whether it is connected to the common memory.</param>
    /// <param name="sharedToolkit">Whether it is connected to the shared toolkit.</param>
    Task<string?> AddFolderAccountAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true, bool sharedToolkit = true);

    /// <summary>The shared toolkit is on here: a new subscription is offered its switch.</summary>
    bool ToolkitEnabled { get; }

    Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent);

    Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method);

    /// <summary>A terminal installing the agent there with the method.</summary>
    void InstallAgent(string? machineId, AgentKind agent, InstallMethod method);

    /// <summary>Chrome and Edge on this computer with their profiles; none when the backend cannot tell.</summary>
    Task<BrowserInventory> ListBrowsersAsync();

    /// <summary>A new profile for the subscription, started in the browser; null when it could not start (told).</summary>
    Task<BrowserProfile?> CreateBrowserProfileAsync(BrowserKind browser, AgentKind agent, string accountId);

    /// <summary>The id of this computer's subscription <paramref name="name" /> of the agent; null while it is not listed.</summary>
    string? LocalAccountId(AgentKind agent, string name);

    /// <summary>The browser profile of this computer's subscription <paramref name="name" /> of the agent, saved.</summary>
    void SetBrowserProfile(AgentKind agent, string name, BrowserProfile profile);
}
