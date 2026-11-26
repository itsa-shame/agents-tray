using AgentsTray.Core.Config;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Tests.Presentation;

public class SettingsSearchTests
{
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly IReadOnlyList<(string Id, string Name)> Agents = [("main", "Claude · Main"), ("codex", "Codex")];
    private static readonly Hotkeys Keys = Hotkeys.None.With(HotkeyAction.ToggleCard, Hotkey.Parse("Win+Alt+A"));
    private static readonly IReadOnlyList<SettingsPageId> AllPages = SettingsSearch.PagesFor(windowsTerminal: true, shortcuts: true);

    private static SettingsMatch Find(string query, Texts? texts = null) =>
        SettingsSearch.Match(AllPages, SettingsSearch.Index(texts ?? En, AllPages, Agents, Keys), query);

    [Fact]
    public void Pages_follow_what_the_platform_has()
    {
        Assert.Equal([SettingsPageId.General, SettingsPageId.Agents, SettingsPageId.Folders, SettingsPageId.Terminal, SettingsPageId.Shortcuts], AllPages);
        Assert.Equal([SettingsPageId.General, SettingsPageId.Agents, SettingsPageId.Folders], SettingsSearch.PagesFor(false, false));
    }

    [Fact]
    public void An_empty_query_shows_every_page_and_marks_nothing()
    {
        var match = Find("  ");

        Assert.Equal(AllPages, match.Pages);
        Assert.Empty(match.Keys);
    }

    [Fact]
    public void A_setting_is_found_by_its_label_options_and_keywords()
    {
        Assert.Equal([SettingsPageId.Terminal], Find("new tab").Pages);
        Assert.Contains(SettingsKeys.Terminal, Find("new tab").Keys);
        Assert.Equal([SettingsPageId.General], Find("logs").Pages);
        Assert.Contains(SettingsKeys.DataFolder, Find("logs").Keys);
        Assert.Contains(SettingsKeys.DefaultFolder, Find("PIN").Keys);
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
        Assert.Equal([SettingsPageId.Agents], Find("rename").Pages);
        Assert.Contains(SettingsKeys.Subscriptions, Find("token").Keys);
        Assert.Contains(SettingsKeys.Subscriptions, Find("переименовать").Keys);
    }

    [Fact]
    public void Both_languages_find_a_setting_whatever_the_interface_language()
    {
        Assert.Contains(SettingsKeys.Shortcuts, Find("горячие").Keys);
        Assert.Contains(SettingsKeys.Shortcuts, Find("hotkeys", Texts.For(Language.Ru)).Keys);
        Assert.Contains(SettingsKeys.Terminal, Find("вкладка").Keys);
    }

    [Fact]
    public void Every_term_must_match_in_any_case()
    {
        Assert.Empty(Find("terminal logs").Pages);
        Assert.Contains(SettingsKeys.DefaultFolder, Find("ПОСЛЕДНЯЯ папка").Keys);
        Assert.Contains(SettingsKeys.Language, Find("язык", Texts.For(Language.Ru)).Keys);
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

        Assert.Equal([SettingsPageId.Folders], match.Pages);
    }

    [Fact]
    public void Nothing_found_gives_no_pages()
    {
        Assert.Empty(Find("xyzzy").Pages);
    }

    [Fact]
    public void Each_page_has_a_title()
    {
        Assert.Equal("Keyboard shortcuts", SettingsSearch.Title(En, SettingsPageId.Shortcuts));
        Assert.Equal("Общие", SettingsSearch.Title(Texts.For(Language.Ru), SettingsPageId.General));
    }
}
