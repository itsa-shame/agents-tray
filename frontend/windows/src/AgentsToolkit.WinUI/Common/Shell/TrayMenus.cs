using AgentsToolkit.Protocol;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Components.Menus.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The tray icon's menu: new agent (one entry per installed agent when there are several), new
///     agent in a folder, add subscription (an agent each), settings, language, data folder, exit. Also the card's "+" menu.
/// </summary>
public static class TrayMenus
{
    /// <summary>The id of "Choose folder…" in a folders menu (docs/testing/harness/ui-ids.md: <c>menu-item:choose-folder</c>).</summary>
    public const string ChooseFolderId = "choose-folder";

    /// <param name="addSubscription">"Add subscription" › an agent: the Add subscription window for it.</param>
    /// <param name="openCard">The "Open card" entry at the top, for a tray whose click opens this menu (GNOME); null = none.</param>
    public static IReadOnlyList<MenuEntry> Build(IBackendState state, IReadOnlyList<string> recentFolders,
        IReadOnlyList<AgentKind> agents,
        AgentActions actions, Action<AgentKind> addSubscription, Action showSettings, Action exit,
        Action? openCard = null)
    {
        var texts = state.Texts;
        var folders = Folders(state.Config, recentFolders, texts,
            new FolderMenuActions(folder => actions.NewAgent(folder), () => _ = actions.ChooseFolderAsync(),
                actions.PinFolder,
                () => _ = actions.ChoosePinnedFolderAsync()));

        IReadOnlyList<MenuEntry> top =
            openCard is null ? [] : [new MenuCommand(texts.OpenCard, openCard, true), new MenuSeparator()];
        return
        [
            .. top,
            NewAgent(state, agents, actions),
            new SubMenu(texts.NewAgentIn, folders),
            new MenuSeparator(),
            new SubMenu(texts.AddSubscription, AddSubscription(addSubscription)),
            new MenuCommand(texts.SettingsMenu, showSettings),
            new SubMenu(texts.LanguageMenu,
            [
                .. LanguageCodes.All.Select(language => new MenuCommand(
                    Texts.For(language).LanguageName, () => actions.SetLanguage(language),
                    IsChecked: texts.Language == language))
            ]),
            new MenuCommand(texts.OpenDataFolder, actions.OpenDataFolder),
            new MenuSeparator(),
            new MenuCommand(texts.Exit, exit)
        ];
    }

    /// <summary>
    ///     "New agent in…": the default folder (in bold), the last and the other recent folders, "Choose
    ///     folder…", and "Default folder" to pin one. The tray menu starts the default agent there, the
    ///     card's arrow the selected tile's.
    /// </summary>
    public static IReadOnlyList<MenuEntry> Folders(AppConfig config, IReadOnlyList<string> recentFolders, Texts texts,
        FolderMenuActions actions)
    {
        return
        [
            .. FolderChoices.StartIn(config, recentFolders)
                .Select((folder, index) => new MenuCommand(folder, () => actions.StartIn(folder), index == 0)),
            new MenuSeparator(),
            .. FoldersRest(config, recentFolders, texts, actions)
        ];
    }

    /// <summary>
    ///     The card's "New agent in" (FolderMenu): the folders as <see cref="Folders" /> lists them, each but the default one
    ///     with <paramref name="hide" />, and the rest of that menu.
    /// </summary>
    public static FolderMenuModel FolderMenu(AppConfig config, IReadOnlyList<string> recentFolders, Texts texts,
        FolderMenuActions actions, Action<string> hide)
    {
        var rows = FolderChoices.StartIn(config, recentFolders)
            .Select((folder, index) => new FolderMenuRow(folder, index == 0, () => actions.StartIn(folder),
                index == 0 ? null : () => hide(folder)))
            .ToList();
        return new FolderMenuModel(rows, [new MenuSeparator(), .. FoldersRest(config, recentFolders, texts, actions)],
            texts.SearchFolders, texts.HideFolder, texts.NoFolderMatches);
    }

    /// <summary>"New agent in" after its folders: Choose folder…, the default folder, a tile's configuration and method.</summary>
    private static IReadOnlyList<MenuEntry> FoldersRest(AppConfig config, IReadOnlyList<string> recentFolders,
        Texts texts, FolderMenuActions actions)
    {
        return
        [
            new MenuCommand(texts.ChooseFolder, actions.Choose) { Id = ChooseFolderId },
            new MenuSeparator(),
            new SubMenu(texts.DefaultFolderMenu, DefaultFolder(config, recentFolders, texts, actions)),
            .. actions.Configurations is { } configurations
                ? [new MenuSeparator(), new SubMenu(texts.ConfigurationMenu, configurations)]
                : Array.Empty<MenuEntry>(),
            .. actions.LaunchMethods is { } methods
                ? [new SubMenu(texts.LaunchMethodMenu, methods)]
                : Array.Empty<MenuEntry>()
        ];
    }

    /// <summary>
    ///     A tile's "Configuration": the agent's default (named), none, or one of the agent's configurations, the tile's own
    ///     choice checked; then "Edit configurations…". <paramref name="choose" /> gets null (follow the default),
    ///     <see cref="Domain.Launch.AgentLaunchConfigs.NoneChoice" /> or a configuration's id.
    /// </summary>
    public static IReadOnlyList<MenuEntry> TileConfig(Texts texts, AgentLaunchConfigs configs, string accountId,
        Action<string?> choose,
        Action edit)
    {
        var choice = configs.ChoiceOf(accountId);
        return
        [
            new MenuCommand(texts.AgentDefault(configs.Default?.Name), () => choose(null), IsChecked: choice is null),
            new MenuCommand(texts.NoConfiguration, () => choose(AgentLaunchConfigs.NoneChoice),
                IsChecked: choice == AgentLaunchConfigs.NoneChoice),
            .. configs.Items.Count > 0 ? [new MenuSeparator()] : Array.Empty<MenuEntry>(),
            .. configs.Items.Select(item =>
                new MenuCommand(item.Name, () => choose(item.Id), IsChecked: choice == item.Id)),
            new MenuSeparator(),
            new MenuCommand(texts.EditConfigurations, edit)
        ];
    }

    /// <summary>
    ///     A tile's "Launch in": the default method (named), then every app found, the tile's own choice checked; then
    ///     "Edit launch methods…". <paramref name="choose" /> gets null (follow the default) or an app's code; an IDE that lacks
    ///     the plugin says so and opens the Method page instead (<paramref name="edit" />), where the plugin is installed.
    /// </summary>
    public static IReadOnlyList<MenuEntry> TileLaunch(Texts texts, LaunchAppsSnapshot apps, LaunchMethods methods,
        AgentKind agent, string accountId, Action<string?> choose, Action edit)
    {
        var choice = methods.ChoiceOf(agent, accountId);
        return
        [
            new MenuCommand(texts.MethodDefault(texts.AppName(apps, apps.Resolve(methods.DefaultId))), () => choose(null),
                IsChecked: choice is null),
            new MenuSeparator(),
            .. apps.Apps.Select(app => new MenuCommand(MethodsPage.OptionText(app, texts),
                app is { IsIde: true, Helper: LaunchHelperState.Missing } ? edit : () => choose(app.Id),
                IsChecked: choice == app.Id)),
            new MenuSeparator(),
            new MenuCommand(texts.EditLaunchMethods, edit)
        ];
    }

    /// <summary>
    ///     "Default folder": "Last used" (checked while nothing is pinned), the folders to pin (the pinned one
    ///     checked), "Choose folder…" to pin another.
    /// </summary>
    private static IReadOnlyList<MenuEntry> DefaultFolder(AppConfig config, IReadOnlyList<string> recentFolders,
        Texts texts, FolderMenuActions actions)
    {
        var pinned = config.PinnedFolder;
        var folders = FolderChoices.ToPin(config, recentFolders);
        return
        [
            new MenuCommand(texts.LastUsedFolder, () => actions.Pin(null), IsChecked: pinned is null),
            new MenuSeparator(),
            .. folders.Select(folder =>
                new MenuCommand(folder, () => actions.Pin(folder), IsChecked: FolderChoices.Same(folder, pinned))),
            .. folders.Count > 0 ? [new MenuSeparator()] : Array.Empty<MenuEntry>(),
            new MenuCommand(texts.ChooseFolder, actions.ChoosePin)
        ];
    }

    /// <summary>
    ///     The card's "+" and the tray menu's "Add subscription": which agent the subscription is for, every agent whether
    ///     installed or not. Each opens the Add subscription window for it, which asks for the machine and installs the
    ///     agent where it is missing.
    /// </summary>
    public static IReadOnlyList<MenuEntry> AddSubscription(Action<AgentKind> add)
    {
        return AgentKinds.All
            .Select(agent => (MenuEntry)new MenuCommand(AgentKinds.DisplayName(agent) + "…", () => add(agent))
                { Id = AgentKinds.Code(agent) })
            .ToList();
    }

    /// <summary>
    ///     The view button under "+": tiles, icons or a list (the current one checked), then "Show hidden tiles (n)" while
    ///     some are hidden, and the tiles page of the settings.
    /// </summary>
    public static IReadOnlyList<MenuEntry> SubscriptionViews(Texts texts, TileMode current, Action<TileMode> choose,
        int hidden, Action showAll,
        Action tileSettings)
    {
        return
        [
            .. new[] { TileMode.Row, TileMode.TwoRows, TileMode.List }
                .Select(view =>
                    (MenuEntry)new MenuCommand(texts.ViewName(view), () => choose(view), IsChecked: view == current)),
            new MenuSeparator(),
            .. hidden > 0 ? [new MenuCommand(texts.ShowHiddenTilesCount(hidden), showAll)] : Array.Empty<MenuEntry>(),
            new MenuCommand(texts.TileSettingsMenu, tileSettings)
        ];
    }

    /// <summary>
    ///     A right click on a folder's tab in the history: pin or unpin it, hide the folder, the history page of the
    ///     settings.
    /// </summary>
    public static IReadOnlyList<MenuEntry> HistoryTab(Texts texts, bool pinned, Action togglePin, Action hide,
        Action historySettings)
    {
        return
        [
            new MenuCommand(pinned ? texts.UnpinTab : texts.PinTab, togglePin),
            new MenuCommand(texts.HideFolder, hide),
            new MenuSeparator(),
            new MenuCommand(texts.HistorySettingsMenu, historySettings)
        ];
    }

    /// <summary>A right click on a tile: hide it, its background (the current one checked), the tiles page of the settings.</summary>
    /// <param name="configurations">The tile's "Configuration" entries (<see cref="TileConfig" />).</param>
    /// <param name="launchMethods">The tile's "Launch in" entries (<see cref="TileLaunch" />); null while the apps are not known.</param>
    /// <param name="openBrowser">Opens the subscription's browser profile; null when it has none.</param>
    public static IReadOnlyList<MenuEntry> Tile(Texts texts, TileLook look, Action hide, Action<TileColor> background,
        Action tileSettings,
        IReadOnlyList<MenuEntry> configurations, IReadOnlyList<MenuEntry>? launchMethods, Action? openBrowser = null)
    {
        return
        [
            new SubMenu(texts.ConfigurationMenu, configurations),
            .. launchMethods is null ? Array.Empty<MenuEntry>() : [new SubMenu(texts.LaunchMethodMenu, launchMethods)],
            .. openBrowser is null ? Array.Empty<MenuEntry>() : [new MenuCommand(texts.OpenBrowser, openBrowser)],
            new MenuSeparator(),
            new MenuCommand(texts.HideTile, hide),
            new SubMenu(texts.TileBackgroundMenu, TileColors.All
                .Select(color => (MenuEntry)new MenuCommand(texts.TileColorName(color), () => background(color),
                    IsChecked: look.Color == color))
                .ToList()),
            new MenuSeparator(),
            new MenuCommand(texts.TileSettingsMenu, tileSettings)
        ];
    }

    /// <summary>
    ///     The installed agents: one is a plain command that starts it, several a submenu with the default one in bold; none,
    ///     a
    ///     disabled command (the card shows the way to Installations).
    /// </summary>
    private static MenuEntry NewAgent(IBackendState state, IReadOnlyList<AgentKind> agents, AgentActions actions)
    {
        if (agents.Count <= 1)
            return agents.Count == 0
                ? new MenuCommand(state.Texts.NewAgent, () => { }, IsEnabled: false)
                : new MenuCommand(state.Texts.NewAgent, () => actions.NewAgent(null, agents[0]), true);

        var defaultAgent = AgentKinds.LaunchDefault(state.Config.DefaultAgent, agents);
        return new SubMenu(state.Texts.NewAgent, agents
            .Select(agent => (MenuEntry)new MenuCommand(AgentKinds.DisplayName(agent),
                () => actions.NewAgent(null, agent),
                agent == defaultAgent))
            .ToList());
    }
}