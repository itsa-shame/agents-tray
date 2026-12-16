using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Folders.ViewModels;
using AgentsTray.WinUI.Components.Machines.ViewModels;
using AgentsTray.WinUI.Components.Memory.ViewModels;
using AgentsTray.WinUI.Components.Settings.Models;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     What the settings change; implemented by the shell's AgentActions over the backend. What returns a value is
///     asynchronous: the backend answers it. A subscription's or an install's call names its machine (null = this
///     computer); the Machines page's calls are the machines' and folders' own.
/// </summary>
public interface ISettingsActions : IMachinesActions, IFoldersActions, IMemoryActions
{
    /// <summary>OK / Apply: saves the drafted changes (language, default subscription, folder, terminal, shortcuts) at once.</summary>
    void ApplySettings(SettingsDraft draft);

    /// <summary>Lets the user pick a folder; null when cancelled. Nothing is saved.</summary>
    Task<string?> PickFolderAsync();

    /// <summary>Renames a subscription; returns the error text, or null when it was renamed.</summary>
    Task<string?> RenameAccountAsync(string? machineId, string id, string name);

    /// <summary>Removes a subscription after asking (one with a folder of its own: keep or delete the folder).</summary>
    Task RemoveAccountAsync(AccountRow row);

    /// <summary>What the agent's master has to copy into a new subscription's folder.</summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent);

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

    /// <summary>
    ///     Adds a subscription in a folder of its own with the chosen items of the master copied, then opens its sign-in;
    ///     returns the error text, or null when it was added.
    /// </summary>
    /// <param name="sources">Subscriptions of the machine whose skills, rules and MCP servers the folder takes too.</param>
    /// <param name="sharedMemory">Whether it is connected to the common memory.</param>
    Task<string?> AddFolderAccountAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, IReadOnlyList<string>? sources = null, bool sharedMemory = true);

    /// <summary>
    ///     What copying the kinds from the machine's subscriptions <paramref name="sources" /> would change in the
    ///     subscription (null: a new one of <paramref name="agent" />).
    /// </summary>
    Task<TransferAnswer> TransferPreviewAsync(string? machineId, string? id, AgentKind agent,
        IReadOnlyList<string> sources, IReadOnlyCollection<TransferKind> kinds);

    /// <summary>Copies the kinds from the machine's subscriptions <paramref name="sources" /> into the subscription.</summary>
    Task<TransferAnswer> TransferAsync(string? machineId, string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds);

    /// <summary>Signs Codex or Antigravity in on the machine, in a terminal.</summary>
    void SignIn(string? machineId, AgentKind agent);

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

    /// <summary>Opens a terminal installing the agent with the method (<c>agents-tray-cli install</c>).</summary>
    void InstallAgent(string? machineId, AgentKind agent, InstallMethod method);

    /// <summary>What removing the install runs or removes (the page shows it, or why it cannot).</summary>
    Task<SwitchPlan> PlanUninstallAsync(AgentInstall install);

    /// <summary>Asks, then opens a terminal removing the install (<c>agents-tray-cli uninstall</c>).</summary>
    Task UninstallAsync(AgentInstall install);

    /// <summary>OK / Apply: writes the drafted freezes (off the UI thread) and keeps the versions they froze at.</summary>
    Task ApplyFreezesAsync(VersionChoices choices);

    /// <summary>OK / Apply: a server's drafted installs and freezes written there (its own settings, decision 4).</summary>
    Task ApplyServerVersionsAsync(string machineId, VersionChoices choices);
}