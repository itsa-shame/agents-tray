using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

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
            SettingsPageId.Telemetry => t.SettingsTelemetry,
            SettingsPageId.Memory => t.SettingsMemory,
            SettingsPageId.Toolkit => t.SettingsToolkit,
            SettingsPageId.Mcp => t.SettingsMcp,
            SettingsPageId.Machines => t.SettingsMachines,
            SettingsPageId.FolderSync => t.SettingsFolderSync,
            SettingsPageId.Mutagen => t.SettingsMutagen,
            SettingsPageId.Launch => t.SettingsLaunch,
            SettingsPageId.Method => t.SettingsMethod,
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
        // A section that matched brings its pages (a page with pages under it, like Machines, does not: each of them
        // has settings of its own to match by); every hit brings the sections above it.
        var sections = nodes.Where(node => node.IsGroup && hitPages.Contains(node.Page)).Select(node => node.Page)
            .ToHashSet();
        var found = all
            .Where(page => hitPages.Contains(page) || SettingsTree.Ancestors(nodes, page).Any(sections.Contains))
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
            case SettingsPageId.Telemetry:
                yield return new SettingsEntry(page, SettingsKeys.Telemetry,
                    InEveryLanguage(t => $"{t.TelemetryField} {t.SearchWordsTelemetry}"));
                break;
            case SettingsPageId.Memory:
                yield return new SettingsEntry(page, SettingsKeys.Memory, InEveryLanguage(t =>
                    $"{t.MemoryHelp} {t.MemoryEnable} {t.MemoryStateField} {t.MemoryDataField} {t.MemoryImportTitle} " +
                    $"{t.MemoryImportFind} {t.MemoryImportRun} {t.SearchWordsMemory}"));
                break;
            case SettingsPageId.Toolkit:
                yield return new SettingsEntry(page, SettingsKeys.Toolkit, InEveryLanguage(t =>
                    $"{t.ToolkitHelp} {t.ToolkitEnable} {t.ToolkitSubscriptionsField} {t.ToolkitConflictsTitle}"));
                break;
            case SettingsPageId.Mcp:
                yield return new SettingsEntry(page, SettingsKeys.Mcp, InEveryLanguage(t =>
                    $"{t.TokensField} {t.AgentsOpenSessions} {t.AgentsSendPrompts} {t.AgentsRunHeadless} {t.SearchWordsMcp}"));
                break;
            case SettingsPageId.Machines:
                yield return new SettingsEntry(page, SettingsKeys.Machines, InEveryLanguage(t =>
                    $"{t.MachinesField} {t.MachinesHelp} {t.AddMachine} {t.CleanMachine} {t.UpdateMachine} {t.SearchWordsMachines}"));
                break;
            case SettingsPageId.FolderSync:
                yield return new SettingsEntry(page, SettingsKeys.FolderSync, InEveryLanguage(t =>
                    $"{t.MachineFoldersField} {t.MachineFoldersHelp} {t.AddFolderMapping} {t.UnmapFolder} {t.ExchangeNow} {t.ConflictsField} {t.IgnoresField} {t.SearchWordsFolderSync}"));
                break;
            case SettingsPageId.Mutagen:
                yield return new SettingsEntry(page, SettingsKeys.Mutagen, InEveryLanguage(t =>
                    $"{t.MutagenHelp} {t.MutagenSessionsField} {t.MutagenDaemonField} {t.SearchWordsMutagen}"));
                break;
            case SettingsPageId.Method:
                yield return new SettingsEntry(page, SettingsKeys.Methods, InEveryLanguage(t =>
                    $"{t.MethodScopeField} {t.MethodScopeAll} {t.MethodsField} {t.MethodHelp} {t.InstallPlugin} {t.MethodSubscriptionsHelp} {t.StopActionField} {t.SearchWordsMethod}"));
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