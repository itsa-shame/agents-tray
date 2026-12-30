using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Settings;

/// <summary>The settings over the app's state; each change saved on the calling thread, which the app's UI listens on.</summary>
public sealed class SettingsService(AppState state, ILogger<SettingsService> logger) : ISettingsService
{
    public AppConfig Config => state.Config;

    public AppPaths Paths => state.Paths;

    public void Apply(SettingsDraft draft)
    {
        Update(config => WithTokens(draft.ApplyTo(config)), "settings applied");
    }

    public void SetLanguage(Language language)
    {
        Update(config => config with { Language = language }, "language changed");
    }

    public void SetTerminal(TerminalTarget terminal)
    {
        Update(config => config with { Terminal = terminal }, "terminal changed");
    }

    public void SetHotkey(HotkeyAction action, Hotkey? hotkey)
    {
        if (state.Config.Hotkeys.For(action) == hotkey) return;

        Update(config => config with { Hotkeys = config.Hotkeys.With(action, hotkey) },
            $"shortcut for {Hotkeys.Code(action)} {(hotkey is null ? "cleared" : "set")}");
    }

    public void SetTileLook(string key, TileLook look)
    {
        if (state.Config.Tiles.For(key) == look) return;

        Update(config => config with { Tiles = config.Tiles.With(key, look).Normalized() },
            look.Hidden ? "tile hidden" : "tile look changed");
    }

    public void ShowAllTiles()
    {
        Update(config => config with { Tiles = config.Tiles.ShowingAll() }, "hidden tiles shown");
    }

    public void SetSubscriptionView(TileMode view)
    {
        Update(config => config with { SubscriptionView = view }, $"subscription view = {SubscriptionViews.Code(view)}");
    }

    public void PinFolder(string? folder)
    {
        Update(config => config with { PinnedFolder = folder },
            $"default folder = {(folder is null ? "last used" : "pinned")}");
    }

    public void RememberFolder(string folder)
    {
        Update(config => config with { LastFolder = folder }, "last folder changed");
    }

    public void SetDefaultAgent(AgentKind agent)
    {
        Update(config => config with { DefaultAgent = agent }, $"default agent = {AgentKinds.Code(agent)}");
    }

    public void SetSharedMemory(bool enabled)
    {
        Update(config => config with { SharedMemory = enabled }, $"shared memory = {(enabled ? "on" : "off")}");
    }

    public void SetSharedToolkit(bool enabled)
    {
        Update(config => config with { SharedToolkit = enabled }, $"shared toolkit = {(enabled ? "on" : "off")}");
    }

    public void SetHistoryFolders(HistoryFolders folders)
    {
        Update(config => config with { History = folders }, "history folders changed");
    }

    public void SetHiddenFolders(HiddenFolders folders)
    {
        Update(config => config with { HiddenFolders = folders }, "hidden folders changed");
    }

    public void TogglePinnedSession(RecentSession session)
    {
        var pins = state.Config.PinnedSessions;
        var pinned = pins.Contains(session.MachineId, session.SessionId);
        var updated = pinned ? pins.Unpin(session.MachineId, session.SessionId) : pins.Pin(session.ToPinnedSession());
        Update(config => config with { PinnedSessions = updated }, pinned ? "session unpinned" : "session pinned");
    }

    public void SetSubscriptionConfig(AgentKind agent, string accountId, string? choice)
    {
        Update(config => config with
        {
            LaunchConfigs = config.LaunchConfigs.With(agent,
                config.LaunchConfigs.For(agent).WithSubscription(accountId, choice))
        }, "subscription's launch configuration changed");
    }

    public void SetSubscriptionLaunch(AgentKind agent, string key, string? appId)
    {
        Update(config => config with
        {
            LaunchMethods = config.LaunchMethods.WithSubscription(agent, key, appId)
        }, "subscription's launch method changed");
    }

    public void SetVersionPref(AgentKind agent, AgentVersionPref pref)
    {
        if (state.Config.Versions.For(agent) == pref) return;

        Update(config => config with { Versions = config.Versions.With(agent, pref) },
            $"{AgentKinds.Code(agent)} version choices changed");
    }

    public void SetAgentSessions(AgentSessions allowed)
    {
        if (state.Config.AgentSessions == allowed) return;

        Update(config => config with { AgentSessions = allowed },
            $"agents may open sessions: {allowed.Open}, send their prompts: {allowed.Send}, run headless: {allowed.Headless}");
    }

    /// <summary>The tokens for the subscriptions there are, each with its text: a new one gets it here.</summary>
    private AppConfig WithTokens(AppConfig config)
    {
        var tokens = config.AgentTokens.KeepingTo(state.Accounts.LocalIds);
        return config with { AgentTokens = tokens, AgentTokenSecrets = config.AgentTokenSecrets.For(tokens) };
    }

    /// <summary>Saves the changed settings, then publishes them; logs either way.</summary>
    private void Update(Func<AppConfig, AppConfig> change, string done)
    {
        var current = state.Config;
        var updated = change(current);
        if (updated == current) return;

        try
        {
            state.UpdateConfig(updated);
            logger.LogInformation("config: {Done}", done);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "config: could not save ({Change})", done);
            throw;
        }
    }
}