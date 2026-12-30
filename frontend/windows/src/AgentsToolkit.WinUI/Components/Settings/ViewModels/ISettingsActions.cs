using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.Models;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     What the settings change; implemented by the shell's AgentActions over the backend. What returns a value is
///     asynchronous: the backend answers it. A subscription's or an install's call names its machine (null = this
///     computer); the Machines page's calls are the machines' and folders' own.
/// </summary>
public interface ISettingsActions : IMachinesActions, IFoldersActions, IMemoryActions, IToolkitActions
{
    /// <summary>
    ///     OK / Apply: saves the drafted changes (language, default subscription, folder, terminal, shortcuts) at once.
    ///     False when the backend refused them (the refusal was told).
    /// </summary>
    Task<bool> ApplySettingsAsync(SettingsDraft draft);

    /// <summary>
    ///     Copies a saved token for the tray's MCP server, or (<paramref name="entry" />) the server with it as JSON; false
    ///     when it did not get onto the clipboard.
    /// </summary>
    Task<bool> CopyTokenAsync(string id, bool entry);

    /// <summary>Lets the user pick a folder; null when cancelled. Nothing is saved.</summary>
    Task<string?> PickFolderAsync();

    /// <summary>Renames a subscription; returns the error text, or null when it was renamed.</summary>
    Task<string?> RenameAccountAsync(string? machineId, string id, string name);

    /// <summary>Removes a subscription after asking (one with a folder of its own: keep or delete the folder).</summary>
    Task RemoveAccountAsync(AccountRow row);

    /// <summary>The name of the agent's master on the machine; empty when the machine lists none.</summary>
    string MasterName(string? machineId, AgentKind agent);

    /// <summary>Makes the subscription its agent's master; returns the error text, or null when it is.</summary>
    Task<string?> SetMasterAsync(string? machineId, string id);

    /// <summary>
    ///     Connects the subscription to the shared memory or takes it off; returns the error text, or null when its
    ///     switch is as asked.
    /// </summary>
    Task<string?> SetSharedMemoryAsync(string? machineId, string id, bool connected);

    /// <summary>Chrome and Edge on this computer with their profiles; none when the backend cannot tell.</summary>
    Task<BrowserInventory> ListBrowsersAsync();

    /// <summary>Opens the profile in its browser; a failure is told.</summary>
    void OpenBrowser(BrowserProfile profile);

    /// <summary>A new profile for the subscription, started in the browser; null when it could not start (told).</summary>
    Task<BrowserProfile?> CreateBrowserProfileAsync(BrowserKind browser, AgentKind agent, string accountId);

    /// <summary>What a sync with the master would change (<paramref name="items" /> null: every item of the agent).</summary>
    Task<SyncAnswer> SyncPreviewAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem>? items);

    /// <summary>Mirrors the chosen items between the subscription and the master.</summary>
    Task<SyncAnswer> SyncAsync(string? machineId, string id, SyncDirection direction,
        IReadOnlyCollection<SeedItem> items);

    /// <summary>"+": the Add subscription window for the agent, the machine offered first (null: this computer).</summary>
    void OpenAddSubscription(string? machineId, AgentKind agent);

    void OpenDataFolder();

    /// <summary>The launch methods this machine has (<paramref name="fresh" />: a new scan).</summary>
    Task<LaunchAppsSnapshot> LaunchAppsAsync(bool fresh);

    /// <summary>Installs the tray's plugin into the IDE <paramref name="appId" />.</summary>
    Task<HelperInstallOutcome> InstallHelperAsync(string appId);

    /// <summary>Linux: the terminal agents start in while none is set (the empty terminal field's hint).</summary>
    Task<string> AutomaticTerminalAsync();

    /// <summary>The next key combination, or null when cancelled.</summary>
    Task<KeyChord?> RecordHotkeyAsync();

    void CancelHotkeyRecording();

    /// <summary>Every install of every agent and the freeze states, scanned on a background thread.</summary>
    Task<VersionsSnapshot> ScanVersionsAsync(string? machineId);

    /// <summary>
    ///     The versions an agent can be switched to: cached while fresh (unless <paramref name="refresh" />), else
    ///     fetched; throws when the feed fails.
    /// </summary>
    Task<AgentFeed> VersionFeedAsync(string? machineId, AgentKind agent, bool refresh);

    /// <summary>The cached version list, however old; null before the first fetch.</summary>
    Task<AgentFeed?> CachedVersionFeedAsync(string? machineId, AgentKind agent);

    /// <summary>How the install would move to the version (the page shows the command or why it cannot).</summary>
    Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version);

    /// <summary>Opens a terminal moving the install to the version; a frozen agent's pinned version follows.</summary>
    void SwitchVersion(AgentInstall install, string version);

    /// <summary>"Keep": the version the agent's updates are frozen at becomes <paramref name="version" />.</summary>
    void PinVersion(string? machineId, AgentKind agent, string version);

    /// <summary>The methods an agent without installs can be installed with here, its own installer first.</summary>
    Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent);

    /// <summary>The command the method installs the agent with (the page shows it, or why it cannot run).</summary>
    Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method);

    /// <summary>Opens a terminal installing the agent with the method (<c>agents-toolkit-cli install</c>).</summary>
    void InstallAgent(string? machineId, AgentKind agent, InstallMethod method);

    /// <summary>What removing the install runs or removes (the page shows it, or why it cannot).</summary>
    Task<SwitchPlan> PlanUninstallAsync(AgentInstall install);

    /// <summary>Opens a terminal removing the install (<c>agents-toolkit-cli uninstall</c>); its sheet asked already.</summary>
    Task UninstallAsync(AgentInstall install);

    /// <summary>OK / Apply: writes the drafted freezes (off the UI thread) and keeps the versions they froze at.</summary>
    Task ApplyFreezesAsync(VersionChoices choices);

    /// <summary>OK / Apply: a server's drafted installs and freezes written there (its own settings, decision 4).</summary>
    Task ApplyServerVersionsAsync(string machineId, VersionChoices choices);
}