using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class SettingsSearchTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly IReadOnlyList<(string Id, string Name)> Agents =
        [("main", "Claude · Main"), ("codex", "Codex")];

    private static readonly Hotkeys Keys = Hotkeys.None.With(HotkeyAction.ToggleCard, Hotkey.Parse("Win+Alt+A"));
    private static readonly IReadOnlyList<SettingsNode> Tree = SettingsTree.For(TerminalSetting.WindowsTerminal, true);
    private static readonly IReadOnlyList<SettingsPageId> AllPages = Tree.Select(node => node.Page).ToList();

    private static SettingsMatch Find(string query)
    {
        return SettingsSearch.Match(Tree, SettingsSearch.Index(Tree, Agents, Keys), query);
    }

    [Fact]
    public void An_empty_query_shows_every_page_and_marks_nothing()
    {
        var match = Find("  ");

        Assert.Equal(AllPages, match.Pages);
        Assert.Equal(AllPages, match.Hits);
        Assert.Empty(match.Keys);
    }

    [Fact]
    public void A_hit_keeps_its_sections_above_it_in_the_tree()
    {
        var match = Find("english");

        Assert.Equal([SettingsPageId.Appearance, SettingsPageId.Language], match.Pages);
        Assert.Equal([SettingsPageId.Language], match.Hits);
        Assert.Contains(SettingsKeys.Language, match.Keys);
    }

    [Fact]
    public void Installing_an_agent_is_found_on_cli_control_in_either_language()
    {
        Assert.Contains(SettingsPageId.Versions, Find("install with").Hits);
        Assert.Contains(SettingsPageId.Versions, Find("установить через").Hits);
    }

    [Fact]
    public void Linux_finds_the_emulator_page_and_not_windows_terminal()
    {
        var linux = SettingsTree.For(TerminalSetting.Emulator, false);
        var index = SettingsSearch.Index(linux, Agents, Keys);

        var kitty = SettingsSearch.Match(linux, index, "kitty");
        Assert.Equal([SettingsPageId.Method, SettingsPageId.TerminalApp], kitty.Hits);
        Assert.Contains(SettingsKeys.TerminalApp, kitty.Keys);
        Assert.Contains(SettingsPageId.TerminalApp, SettingsSearch.Match(linux, index, "эмулятор").Hits);
        Assert.Empty(SettingsSearch.Match(linux, index, "windows terminal").Hits);
    }

    [Fact]
    public void A_section_title_finds_the_whole_section()
    {
        var match = Find("launch");

        Assert.Equal([SettingsPageId.Launch, SettingsPageId.Method, SettingsPageId.Folders, SettingsPageId.Terminal],
            match.Pages);
        Assert.Equal(match.Pages, match.Hits);
    }

    [Fact]
    public void A_setting_is_found_by_its_label_options_and_keywords()
    {
        Assert.Equal([SettingsPageId.Launch, SettingsPageId.Terminal], Find("new tab").Pages);
        Assert.Equal([SettingsPageId.Terminal], Find("new tab").Hits);
        Assert.Contains(SettingsKeys.Terminal, Find("new tab").Keys);
        Assert.Equal([SettingsPageId.System], Find("logs").Hits);
        Assert.Contains(SettingsKeys.DataFolder, Find("logs").Keys);
        Assert.Contains(SettingsKeys.DefaultFolder, Find("PIN").Keys);
    }

    [Fact]
    public void Tiles_are_found_by_hiding_colours_and_views_in_either_language()
    {
        foreach (var query in new[] { "hide", "background", "icons", "скрыть", "цвет" })
        {
            var match = Find(query);
            Assert.Contains(SettingsPageId.Tiles, match.Hits);
            Assert.True(match.Keys.Contains(SettingsKeys.Tiles) || match.Keys.Contains(SettingsKeys.TileView), query);
        }

        Assert.Contains(SettingsKeys.Tile("codex"), Find("codex").Keys);
        Assert.Equal([SettingsPageId.Appearance, SettingsPageId.Tiles], Find("by number").Pages);
    }

    [Fact]
    public void Project_folders_of_the_history_are_found_by_pinning_and_hiding_in_either_language()
    {
        foreach (var query in new[] { "project folders", "pinned tab", "папки проектов", "закрепить" })
        {
            var match = Find(query);
            Assert.Contains(SettingsPageId.History, match.Hits);
            Assert.Contains(SettingsKeys.HistoryFolders, match.Keys);
        }
    }

    [Fact]
    public void Agents_and_shortcuts_are_found_by_name_and_keys()
    {
        var codex = Find("codex");
        Assert.Contains(SettingsKeys.Agent("codex"), codex.Keys);
        Assert.DoesNotContain(SettingsKeys.Agent("main"), codex.Keys);

        var shortcut = Find("win+alt+a");
        Assert.Equal([SettingsPageId.Shortcuts], shortcut.Pages);
        Assert.Contains(SettingsKeys.Shortcut(HotkeyAction.ToggleCard), shortcut.Keys);
    }

    [Fact]
    public void Subscriptions_are_found_by_what_can_be_done_with_them()
    {
        Assert.Equal([SettingsPageId.Agents, SettingsPageId.Subscriptions], Find("rename").Pages);
        Assert.Contains(SettingsKeys.Subscriptions, Find("master").Keys);
        Assert.Contains(SettingsKeys.Subscriptions, Find("переименовать").Keys);
    }

    [Fact]
    public void Every_language_finds_a_setting_by_its_labels_and_words()
    {
        Assert.Contains(SettingsKeys.Shortcuts, Find("горячие").Keys);
        Assert.Contains(SettingsKeys.Shortcuts, Find("hotkeys").Keys);
        Assert.Contains(SettingsKeys.DataFolder, Find("папка данных").Keys);
        Assert.Contains(SettingsKeys.Shortcut(HotkeyAction.History), Find("история").Keys);
        Assert.Contains(SettingsKeys.Terminal, Find("вкладка").Keys);
        Assert.Contains(SettingsKeys.Language, Find("русский").Keys);
    }

    [Fact]
    public void Every_term_must_match_in_any_case()
    {
        Assert.Empty(Find("terminal logs").Pages);
        Assert.Contains(SettingsKeys.DefaultFolder, Find("ПОСЛЕДНЯЯ папка").Keys);
        Assert.Contains(SettingsKeys.Language, Find("язык").Keys);
        Assert.Contains(SettingsKeys.Shortcuts, Find("сочетания клавиш").Keys);
    }

    [Fact]
    public void Yo_and_ye_are_the_same_letter()
    {
        Assert.Equal("еще", SettingsSearch.Fold("ЕЩЁ"));
    }

    [Fact]
    public void A_page_title_finds_the_whole_page()
    {
        var match = Find("folders");

        // The history's project folders say "folders" too, and so do the pages about the servers' folders under
        // Machines (Machines itself is kept as the page above them, without being a hit).
        Assert.Equal(
        [
            SettingsPageId.Machines, SettingsPageId.FolderSync, SettingsPageId.Mutagen, SettingsPageId.Launch,
            SettingsPageId.Folders, SettingsPageId.History
        ], match.Pages);
        Assert.Equal(
            [SettingsPageId.FolderSync, SettingsPageId.Mutagen, SettingsPageId.Folders, SettingsPageId.History],
            match.Hits);
    }

    [Fact]
    public void Nothing_found_gives_no_pages()
    {
        var match = Find("xyzzy");

        Assert.Empty(match.Pages);
        Assert.Empty(match.Hits);
    }

    [Fact]
    public void Each_page_has_a_title()
    {
        Assert.Equal("Keyboard shortcuts", SettingsSearch.Title(En, SettingsPageId.Shortcuts));
        Assert.Equal("Appearance & Behavior", SettingsSearch.Title(En, SettingsPageId.Appearance));
        Assert.Equal("Внешний вид и поведение",
            SettingsSearch.Title(Texts.For(Language.Ru), SettingsPageId.Appearance));
        Assert.Equal("Язык", SettingsSearch.Title(Texts.For(Language.Ru), SettingsPageId.Language));
        Assert.All(AllPages, page => Assert.NotEmpty(SettingsSearch.Title(En, page)));
    }

    [Fact]
    public void Server_words_find_the_machines_page_in_either_language()
    {
        Assert.Equal([SettingsPageId.Machines], Find("ssh").Hits);
        Assert.Contains(SettingsPageId.Machines, Find("сервер").Hits);
        // A page that matched does not bring the pages under it, as a section does.
        Assert.Equal([SettingsPageId.Machines], Find("debian").Hits);
        Assert.Equal([SettingsPageId.Mutagen], Find("mutagen").Hits);
        // Folder sync and the shared toolkit both have conflicts of their own.
        Assert.Equal([SettingsPageId.Toolkit, SettingsPageId.FolderSync], Find("конфликты").Hits);
        Assert.Contains(SettingsPageId.Machines, Find("машины").Hits);
    }

    [Fact]
    public void Toolkit_words_find_the_shared_toolkit_page_in_either_language()
    {
        Assert.Contains(SettingsPageId.Toolkit, Find("skills").Hits);
        Assert.Contains(SettingsPageId.Toolkit, Find("mcp servers").Hits);
        Assert.Contains(SettingsPageId.Toolkit, Find("подключённые подписки").Hits);
    }

    [Fact]
    public void Mcp_finds_the_trays_own_server_and_not_the_launch_method()
    {
        Assert.Contains(SettingsPageId.Mcp, Find("mcp").Hits);
        Assert.Contains(SettingsPageId.Mcp, Find("MCP-сервер").Hits);
        Assert.Contains(SettingsPageId.Mcp, Find("без терминала").Hits);
        Assert.DoesNotContain(SettingsPageId.Method, Find("mcp").Hits);
    }
}
