using AgentsTray.Core.Text;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Presentation;

/// <summary>The keys of what a search can mark: a section, or one agent or shortcut row.</summary>
public static class SettingsKeys
{
    public const string Language = "language";
    public const string DataFolder = "dataFolder";
    public const string Subscriptions = "subscriptions";
    public const string DefaultFolder = "defaultFolder";
    public const string Terminal = "terminal";
    public const string TerminalApp = "terminalApp";
    public const string Shortcuts = "shortcuts";
    public const string TileView = "tileView";
    public const string Tiles = "tiles";
    public const string HistoryFolders = "historyFolders";
    public const string Installs = "installs";
    public const string Freeze = "freeze";
    public const string Configurations = "configurations";

    public static string Agent(string id)
    {
        return "agent:" + id;
    }

    /// <summary>A subscription's row on the tiles page.</summary>
    public static string Tile(string id)
    {
        return "tile:" + id;
    }

    public static string Shortcut(HotkeyAction action)
    {
        return "shortcut:" + Hotkeys.Code(action);
    }
}

/// <summary>Something a search finds: a page's title (<see cref="Key" /> null) or a marked section or row.</summary>
public sealed record SettingsEntry(SettingsPageId Page, string? Key, string Text);

/// <summary>
///     What a search leaves, in navigation order: <see cref="Pages" /> stay in the tree (the hits and the sections
///     above them), <see cref="Hits" /> found something themselves (a section whose title matched brings all its
///     pages), <see cref="Keys" /> are marked. An empty query keeps every page and marks nothing.
/// </summary>
public sealed record SettingsMatch(
    IReadOnlyList<SettingsPageId> Pages,
    IReadOnlyList<SettingsPageId> Hits,
    IReadOnlySet<string> Keys)
{
    public static readonly SettingsMatch None = new([], [], new HashSet<string>());
}

/// <summary>
///     The settings search, like an IDE's: every term of the query must appear in one entry's text (its
///     label, help, options and search words, in every language the app speaks, so either language finds it
///     whatever the interface shows), case and ё/е aside. A page with a hit stays in the tree with its sections;
///     its hits are marked.
/// </summary>
public static class SettingsSearch
{
    public static string Title(Texts t, SettingsPageId page)
    {
        return page switch
        {
            SettingsPageId.Appearance => t.SettingsAppearance,
            SettingsPageId.Language => t.LanguageMenu,
            SettingsPageId.Tiles => t.SettingsTiles,
            SettingsPageId.System => t.SettingsSystem,
            SettingsPageId.Agents => t.SettingsAgents,
            SettingsPageId.Subscriptions => t.Subscriptions,
            SettingsPageId.Versions => t.SettingsVersions,
            SettingsPageId.Configurations => t.SettingsConfigurations,
            SettingsPageId.Launch => t.SettingsLaunch,
            SettingsPageId.Folders => t.SettingsFolders,
            SettingsPageId.Terminal or SettingsPageId.TerminalApp => t.SettingsTerminal,
            SettingsPageId.History => t.SettingsHistory,
            _ => t.HotkeysTitle
        };
    }

    /// <summary>Everything the tree shows, with the agents (id, name) and shortcuts of the moment.</summary>
    public static IReadOnlyList<SettingsEntry> Index(IReadOnlyList<SettingsNode> nodes,
        IReadOnlyList<(string Id, string Name)> agents, Hotkeys hotkeys)
    {
        return nodes.SelectMany(node => Entries(node.Page, agents, hotkeys)).ToList();
    }

    public static SettingsMatch Match(IReadOnlyList<SettingsNode> nodes, IReadOnlyList<SettingsEntry> index,
        string query)
    {
        var all = nodes.Select(node => node.Page).ToList();
        var terms = Fold(query).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0) return new SettingsMatch(all, all, new HashSet<string>());

        var hits = index.Where(entry => terms.All(Fold(entry.Text).Contains)).ToList();
        var hitPages = hits.Select(entry => entry.Page).ToHashSet();
        // A section that matched brings its pages; every hit brings the sections above it.
        var found = all
            .Where(page => hitPages.Contains(page) || SettingsTree.Ancestors(nodes, page).Any(hitPages.Contains))
            .ToHashSet();
        var kept = found.Concat(found.SelectMany(page => SettingsTree.Ancestors(nodes, page))).ToHashSet();
        return new SettingsMatch(
            all.Where(kept.Contains).ToList(),
            all.Where(found.Contains).ToList(),
            hits.Select(entry => entry.Key).OfType<string>().ToHashSet());
    }

    /// <summary>Lower case, ё as е: how both sides of a search compare.</summary>
    public static string Fold(string text)
    {
        return text.ToLowerInvariant().Replace('ё', 'е');
    }

    private static IEnumerable<SettingsEntry> Entries(SettingsPageId page,
        IReadOnlyList<(string Id, string Name)> agents, Hotkeys hotkeys)
    {
        yield return new SettingsEntry(page, null, InEveryLanguage(t => $"{Title(t, page)} {TitleWords(t, page)}"));
        switch (page)
        {
            case SettingsPageId.Language:
                yield return new SettingsEntry(page, SettingsKeys.Language,
                    InEveryLanguage(t => $"{t.LanguageMenu} {t.LanguageName} {t.SearchWordsLanguage}"));
                break;
            case SettingsPageId.Tiles:
                yield return new SettingsEntry(page, SettingsKeys.TileView, InEveryLanguage(t =>
                    $"{t.TileViewTitle} {t.ViewAuto} {t.ViewAutoDetail} {t.ViewTiles} {t.ViewIcons} {t.ViewList} {t.SearchWordsTileView}"));
                yield return new SettingsEntry(page, SettingsKeys.Tiles, InEveryLanguage(t =>
                    $"{t.TilesTitle} {t.TilesHelp} {t.ColumnShown} {t.ColumnBackground} {t.ShowAllTiles} {t.SearchWordsTiles}"));
                foreach (var (id, name) in agents) yield return new SettingsEntry(page, SettingsKeys.Tile(id), name);

                break;
            case SettingsPageId.System:
                yield return new SettingsEntry(page, SettingsKeys.DataFolder,
                    InEveryLanguage(t =>
                        $"{t.DataFolder} {t.DataFolderHelp} {t.OpenButton} {t.SearchWordsDataFolder}"));
                break;
            case SettingsPageId.Subscriptions:
                yield return new SettingsEntry(page, SettingsKeys.Subscriptions, InEveryLanguage(t =>
                    $"{t.Subscriptions} {t.SubscriptionsHelp} {t.AddClaudeSubscription} {t.RenameAccount} {t.RemoveAccount} {t.SearchWordsAgents}"));
                foreach (var (id, name) in agents) yield return new SettingsEntry(page, SettingsKeys.Agent(id), name);

                break;
            case SettingsPageId.Versions:
                yield return new SettingsEntry(page, SettingsKeys.Installs, InEveryLanguage(t =>
                    $"{t.InstallsField} {t.InstallsHelp} {t.VersionTitle} {t.SwitchField} {t.ColumnMethod} {t.InstallTitle} {t.InstallField} {t.UninstallButton} "
                    + $"{t.SearchWordsVersions}"));
                yield return new SettingsEntry(page, SettingsKeys.Freeze,
                    InEveryLanguage(t => $"{t.UpdatesTitle} {t.FreezeUpdates}"));
                break;
            case SettingsPageId.Configurations:
                yield return new SettingsEntry(page, SettingsKeys.Configurations, InEveryLanguage(t =>
                    $"{t.ConfigurationsField} {t.ConfigurationsHelp} {t.ArgumentsField} {t.EnvironmentField} {t.AddFlag} {t.SearchWordsConfigurations}"));
                break;
            case SettingsPageId.Folders:
                yield return new SettingsEntry(page, SettingsKeys.DefaultFolder, InEveryLanguage(t =>
                    $"{t.DefaultFolderMenu} {t.LastUsedFolder} {t.AlwaysFolder} {t.ChooseFolder} {t.SearchWordsFolders}"));
                break;
            case SettingsPageId.Terminal:
                yield return new SettingsEntry(page, SettingsKeys.Terminal, InEveryLanguage(t =>
                    $"{t.WindowsTerminal} {t.TerminalHelp} {t.TerminalNewWindow} {t.TerminalNewTab} {t.SearchWordsTerminal}"));
                break;
            case SettingsPageId.TerminalApp:
                yield return new SettingsEntry(page, SettingsKeys.TerminalApp, InEveryLanguage(t =>
                    $"{t.TerminalAppField} {t.TerminalAppHelp} {t.SearchWordsTerminalApp}"));
                break;
            case SettingsPageId.History:
                yield return new SettingsEntry(page, SettingsKeys.HistoryFolders, InEveryLanguage(t =>
                    $"{t.HistoryFoldersTitle} {t.HistoryFoldersHelp} {t.ColumnPinned} {t.ColumnShown} {t.AddHistoryFolder} {t.SearchWordsHistory}"));
                break;
            case SettingsPageId.Shortcuts:
                yield return new SettingsEntry(page, SettingsKeys.Shortcuts,
                    InEveryLanguage(t => $"{t.HotkeysTitle} {t.HotkeysHelp} {t.SearchWordsShortcuts}"));
                foreach (var action in Hotkeys.Actions)
                    yield return new SettingsEntry(page, SettingsKeys.Shortcut(action),
                        $"{InEveryLanguage(t => t.HotkeyActionName(action))} {hotkeys.For(action)?.Text}");

                break;
        }
    }

    /// <summary>Words that find a whole section or page by its title.</summary>
    private static string TitleWords(Texts t, SettingsPageId page)
    {
        return page switch
        {
            SettingsPageId.Appearance => t.SearchWordsAppearance,
            SettingsPageId.System => t.SearchWordsSystem,
            SettingsPageId.Launch => t.SearchWordsLaunch,
            _ => ""
        };
    }

    private static string InEveryLanguage(Func<Texts, string> text)
    {
        return string.Join(' ', LanguageCodes.All.Select(language => text(Texts.For(language))));
    }
}