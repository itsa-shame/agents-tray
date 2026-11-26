using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Text;
using AgentsTray.UI.Platform;

namespace AgentsTray.UI.Shell;

/// <summary>What the folder menu does: start an agent in a folder or in a chosen one; pin a folder (null = last used) or a chosen one.</summary>
public sealed record FolderMenuActions(Action<string> StartIn, Action Choose, Action<string?> Pin, Action ChoosePin);

/// <summary>
/// The tray icon's menu: new agent (one entry per installed agent when there are several), new
/// agent in a folder, add subscription, settings, language, data folder, exit. Also the card's "+" menu.
/// </summary>
public static class TrayMenus
{
    public static IReadOnlyList<MenuEntry> Build(AppState state, IReadOnlyList<string> recentFolders, IReadOnlyList<AgentKind> agents,
        AgentActions actions, Action showAddAccount, Action showSettings, Action exit)
    {
        var texts = state.Texts;
        var folders = Folders(state.Config, recentFolders, texts,
            new FolderMenuActions(folder => actions.NewAgent(folder), () => _ = actions.ChooseFolderAsync(), actions.PinFolder,
                () => _ = actions.ChoosePinnedFolderAsync()));

        return
        [
            NewAgent(state, agents, actions),
            new SubMenu(texts.NewAgentIn, folders),
            new MenuSeparator(),
            new MenuCommand(texts.AddSubscription + "…", showAddAccount),
            new MenuCommand(texts.SettingsMenu, showSettings),
            new SubMenu(texts.LanguageMenu,
            [
                new MenuCommand("English", () => actions.SetLanguage(Language.En), IsChecked: texts.Language == Language.En),
                new MenuCommand("Русский", () => actions.SetLanguage(Language.Ru), IsChecked: texts.Language == Language.Ru),
            ]),
            new MenuCommand(texts.OpenDataFolder, actions.OpenDataFolder),
            new MenuSeparator(),
            new MenuCommand(texts.Exit, exit),
        ];
    }

    /// <summary>
    /// "New agent in…": the default folder (in bold), the last and the other recent folders, "Choose
    /// folder…", and "Default folder" to pin one. The tray menu starts the default agent there, the
    /// card's arrow the selected tile's.
    /// </summary>
    public static IReadOnlyList<MenuEntry> Folders(AppConfig config, IReadOnlyList<string> recentFolders, Texts texts, FolderMenuActions actions)
    {
        return
        [
            .. FolderChoices.StartIn(config, recentFolders)
                .Select((folder, index) => new MenuCommand(folder, () => actions.StartIn(folder), IsDefault: index == 0)),
            new MenuSeparator(),
            new MenuCommand(texts.ChooseFolder, actions.Choose),
            new MenuSeparator(),
            new SubMenu(texts.DefaultFolderMenu, DefaultFolder(config, recentFolders, texts, actions)),
        ];
    }

    /// <summary>
    /// "Default folder": "Last used" (checked while nothing is pinned), the folders to pin (the pinned one
    /// checked), "Choose folder…" to pin another.
    /// </summary>
    private static IReadOnlyList<MenuEntry> DefaultFolder(AppConfig config, IReadOnlyList<string> recentFolders, Texts texts, FolderMenuActions actions)
    {
        var pinned = config.PinnedFolder;
        var folders = FolderChoices.ToPin(config, recentFolders);
        return
        [
            new MenuCommand(texts.LastUsedFolder, () => actions.Pin(null), IsChecked: pinned is null),
            new MenuSeparator(),
            .. folders.Select(folder => new MenuCommand(folder, () => actions.Pin(folder), IsChecked: FolderChoices.Same(folder, pinned))),
            .. (folders.Count > 0 ? [new MenuSeparator()] : Array.Empty<MenuEntry>()),
            new MenuCommand(texts.ChooseFolder, actions.ChoosePin),
        ];
    }

    /// <summary>
    /// Every command of a menu in one list, a submenu's prefixed with its title (and a check mark where
    /// set): where the card has no real menu, an action sheet shows them.
    /// </summary>
    public static IReadOnlyList<MenuCommand> Flatten(IReadOnlyList<MenuEntry> entries, string prefix = "") =>
        entries.SelectMany<MenuEntry, MenuCommand>(entry => entry switch
        {
            SubMenu sub => Flatten(sub.Items, $"{prefix}{sub.Text}: "),
            MenuCommand command => [command with { Text = prefix + (command.IsChecked ? "✓ " : "") + command.Text }],
            _ => [],
        }).ToList();

    /// <summary>
    /// The card's "+": which agent to add a subscription for. Claude adds a setup-token subscription;
    /// Codex and Antigravity sign their CLI in, and are greyed out once signed in (one login each).
    /// </summary>
    public static IReadOnlyList<MenuEntry> AddSubscription(IReadOnlyList<AgentKind> signedIn, Action addClaude, Action<AgentKind> signIn) =>
    [
        new MenuCommand(AgentKinds.DisplayName(AgentKind.Claude), addClaude),
        .. new[] { AgentKind.Codex, AgentKind.Antigravity }.Select(agent =>
            new MenuCommand(AgentKinds.DisplayName(agent), () => signIn(agent), IsEnabled: !signedIn.Contains(agent))),
    ];

    /// <summary>One agent: a plain command. Several: a submenu, the default agent in bold.</summary>
    private static MenuEntry NewAgent(AppState state, IReadOnlyList<AgentKind> agents, AgentActions actions)
    {
        if (agents.Count <= 1)
        {
            return new MenuCommand(state.Texts.NewAgent, () => actions.NewAgent(null), IsDefault: true);
        }

        return new SubMenu(state.Texts.NewAgent, agents
            .Select(agent => (MenuEntry)new MenuCommand(AgentKinds.DisplayName(agent), () => actions.NewAgent(null, agent),
                IsDefault: agent == state.Config.DefaultAgent))
            .ToList());
    }
}
