using AgentsTray.Backend.Errors;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The settings API over the settings service: each change saved, then published, on the caller's thread (as the
///     state's changes were before); a failed save is a <see cref="AgentsTray.Protocol.BackendException" />.
/// </summary>
public sealed class SettingsApi(ISettingsService settings) : ISettingsApi
{
    public Task ApplyAsync(SettingsDraft draft)
    {
        return Change(() => settings.Apply(draft));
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

    public Task SetTileLookAsync(string id, TileLook look)
    {
        return Change(() => settings.SetTileLook(id, look));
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

    public Task TogglePinnedSessionAsync(RecentSession session)
    {
        return Change(() => settings.TogglePinnedSession(session));
    }

    public Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice)
    {
        return Change(() => settings.SetSubscriptionConfig(agent, accountId, choice));
    }

    public Task SetSubscriptionLaunchAsync(AgentKind agent, string accountId, string? appId)
    {
        return Change(() => settings.SetSubscriptionLaunch(agent, accountId, appId));
    }

    public Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref)
    {
        return Change(() => settings.SetVersionPref(agent, pref));
    }

    private static Task Change(Action change)
    {
        return BackendErrors.Now(change);
    }
}
