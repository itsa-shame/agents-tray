using AgentsTray.Backend.Errors;
using AgentsTray.Backend.Machines;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The settings API over the settings service: each change saved, then published, on the caller's thread (as the
///     state's changes were before); a failed save is a <see cref="AgentsTray.Protocol.BackendException" />. A setting of
///     another machine's subscription, install or launch configurations is refused (<see cref="MachineGuard" />).
/// </summary>
public sealed class SettingsApi(ISettingsService settings, MachineGuard machines) : ISettingsApi
{
    /// <summary>The draft's launch configurations are this computer's, or nothing of it is saved.</summary>
    public Task ApplyAsync(SettingsDraft draft)
    {
        var configs = draft.Launch?.Agents.Values ?? [];
        return machines.OnLocal(configs.Select(agent => agent.MachineId), () => Change(() => settings.Apply(draft)));
    }

    public Task SetLanguageAsync(Language language)
    {
        return Change(() => settings.SetLanguage(language));
    }

    public Task SetTerminalAsync(TerminalTarget terminal)
    {
        return Change(() => settings.SetTerminal(terminal));
    }

    public Task SetHotkeyAsync(HotkeyAction action, Hotkey? hotkey)
    {
        return Change(() => settings.SetHotkey(action, hotkey));
    }

    public Task SetTileLookAsync(string? machineId, string id, TileLook look)
    {
        return machines.OnLocal(machineId, () => Change(() => settings.SetTileLook(id, look)));
    }

    public Task ShowAllTilesAsync()
    {
        return Change(settings.ShowAllTiles);
    }

    public Task SetSubscriptionViewAsync(TileMode view)
    {
        return Change(() => settings.SetSubscriptionView(view));
    }

    public Task PinFolderAsync(string? folder)
    {
        return Change(() => settings.PinFolder(folder));
    }

    public Task SetDefaultAgentAsync(AgentKind agent)
    {
        return Change(() => settings.SetDefaultAgent(agent));
    }

    public Task SetHistoryFoldersAsync(HistoryFolders folders)
    {
        return Change(() => settings.SetHistoryFolders(folders));
    }

    /// <summary>A pin keeps no machine yet: a session of another machine is refused.</summary>
    public Task TogglePinnedSessionAsync(RecentSession session)
    {
        return machines.OnLocal(session.MachineId, () => Change(() => settings.TogglePinnedSession(session)));
    }

    public Task SetSubscriptionConfigAsync(string? machineId, AgentKind agent, string accountId, string? choice)
    {
        return machines.OnLocal(machineId, () => Change(() => settings.SetSubscriptionConfig(agent, accountId, choice)));
    }

    public Task SetSubscriptionLaunchAsync(string? machineId, AgentKind agent, string accountId, string? appId)
    {
        return machines.OnLocal(machineId, () => Change(() => settings.SetSubscriptionLaunch(agent, accountId, appId)));
    }

    public Task SetVersionPrefAsync(string? machineId, AgentKind agent, AgentVersionPref pref)
    {
        return machines.OnLocal(machineId, () => Change(() => settings.SetVersionPref(agent, pref)));
    }

    private static Task Change(Action change)
    {
        return BackendErrors.Now(change);
    }
}
