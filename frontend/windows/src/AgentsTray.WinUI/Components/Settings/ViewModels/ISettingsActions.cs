using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.WinUI.Components.Card.Models;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     What the settings change; implemented by the shell's AgentActions over the backend. What returns a value is
///     asynchronous: the backend answers it.
/// </summary>
public interface ISettingsActions
{
    /// <summary>OK / Apply: saves the drafted changes (language, default subscription, folder, terminal, shortcuts) at once.</summary>
    void ApplySettings(SettingsDraft draft);

    /// <summary>Lets the user pick a folder; null when cancelled. Nothing is saved.</summary>
    Task<string?> PickFolderAsync();

    /// <summary>Renames a subscription; returns the error text, or null when it was renamed.</summary>
    Task<string?> RenameAccountAsync(string id, string name);

    /// <summary>Removes a subscription after asking (Codex, Antigravity: keep or delete its folder).</summary>
    Task RemoveAccountAsync(AccountRow row);

    /// <summary>Adds a Claude subscription; returns the error text, or null when it was added.</summary>
    Task<string?> AddAccountAsync(string name, string token);

    /// <summary>What the agent's main folder has to copy into a new subscription's folder (Codex, Antigravity).</summary>
    Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(AgentKind agent);

    /// <summary>
    ///     Adds a Codex or Antigravity subscription with the chosen items copied, then opens its sign-in; returns the
    ///     error text, or null when it was added.
    /// </summary>
    Task<string?> AddFolderAccountAsync(AgentKind agent, string name, IReadOnlyCollection<SeedItem> items);

    /// <summary>Opens a terminal running <c>claude setup-token</c>.</summary>
    void OpenSetupToken();

    /// <summary>Signs Codex or Antigravity in, in a terminal.</summary>
    void SignIn(AgentKind agent);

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
    Task<VersionsSnapshot> ScanVersionsAsync();

    /// <summary>
    ///     The versions an agent can be switched to: cached while fresh (unless <paramref name="refresh" />), else
    ///     fetched; throws when the feed fails.
    /// </summary>
    Task<AgentFeed> VersionFeedAsync(AgentKind agent, bool refresh);

    /// <summary>The cached version list, however old; null before the first fetch.</summary>
    Task<AgentFeed?> CachedVersionFeedAsync(AgentKind agent);

    /// <summary>How the install would move to the version (the page shows the command or why it cannot).</summary>
    Task<SwitchPlan> PlanSwitchAsync(AgentInstall install, string version);

    /// <summary>Opens a terminal moving the install to the version; a frozen agent's pinned version follows.</summary>
    void SwitchVersion(AgentInstall install, string version);

    /// <summary>"Keep": the version the agent's updates are frozen at becomes <paramref name="version" />.</summary>
    void PinVersion(AgentKind agent, string version);

    /// <summary>The methods an agent without installs can be installed with here, its own installer first.</summary>
    Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(AgentKind agent);

    /// <summary>The command the method installs the agent with (the page shows it, or why it cannot run).</summary>
    Task<SwitchPlan> PlanInstallAsync(AgentKind agent, InstallMethod method);

    /// <summary>Opens a terminal installing the agent with the method (<c>agents-tray-cli install</c>).</summary>
    void InstallAgent(AgentKind agent, InstallMethod method);

    /// <summary>What removing the install runs or removes (the page shows it, or why it cannot).</summary>
    Task<SwitchPlan> PlanUninstallAsync(AgentInstall install);

    /// <summary>Asks, then opens a terminal removing the install (<c>agents-tray-cli uninstall</c>).</summary>
    Task UninstallAsync(AgentInstall install);

    /// <summary>OK / Apply: writes the drafted freezes (off the UI thread) and keeps the versions they froze at.</summary>
    Task ApplyFreezesAsync(VersionChoices choices);
}