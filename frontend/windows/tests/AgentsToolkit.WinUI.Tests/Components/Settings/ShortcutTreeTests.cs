using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class ShortcutTreeTests
{
    private static readonly Hotkeys Keys = Hotkeys.None
        .With(HotkeyAction.ToggleCard, Hotkey.Parse("Win+Alt+A"))
        .With(HotkeyAction.History, Hotkey.Parse("Ctrl+Alt+A"));

    [Fact]
    public void Actions_sit_in_folders_like_an_ide_keymap()
    {
        Assert.Equal([ShortcutGroup.Card, ShortcutGroup.Agents], ShortcutTree.Groups);
        Assert.Equal([HotkeyAction.ToggleCard, HotkeyAction.History], ShortcutTree.ActionsOf(ShortcutGroup.Card));
        Assert.Equal([HotkeyAction.NewAgent], ShortcutTree.ActionsOf(ShortcutGroup.Agents));
        Assert.Equal("Card", ShortcutTree.GroupName(Texts.For(Language.En), ShortcutGroup.Card));
        Assert.Equal("Агенты", ShortcutTree.GroupName(Texts.For(Language.Ru), ShortcutGroup.Agents));
    }

    [Fact]
    public void An_empty_filter_keeps_every_action()
    {
        Assert.Equal(Hotkeys.Actions, ShortcutTree.Filter(Keys, "  "));
    }

    [Fact]
    public void Text_finds_an_action_by_its_name_in_any_language()
    {
        Assert.Equal([HotkeyAction.History], ShortcutTree.Filter(Keys, "HISTORY"));
        Assert.Equal([HotkeyAction.History], ShortcutTree.Filter(Keys, "история"));
        Assert.True(ShortcutTree.NameMatches(HotkeyAction.NewAgent, "agent"));
        Assert.False(ShortcutTree.NameMatches(HotkeyAction.NewAgent, "alt"));
    }

    [Fact]
    public void Text_finds_actions_by_part_of_their_keys()
    {
        Assert.Equal([HotkeyAction.ToggleCard, HotkeyAction.History], ShortcutTree.Filter(Keys, "alt+a"));
        Assert.Empty(ShortcutTree.Filter(Keys, "xyzzy"));
    }

    [Fact]
    public void A_recorded_shortcut_finds_only_the_action_that_has_exactly_it()
    {
        Assert.Equal([HotkeyAction.ToggleCard], ShortcutTree.FilterByShortcut(Keys, Hotkey.Parse("Win+Alt+A")!));
        Assert.Empty(ShortcutTree.FilterByShortcut(Keys, Hotkey.Parse("Alt+A")!));
    }

    [Fact]
    public void A_recorded_chord_becomes_a_shortcut_only_with_a_modifier_and_a_known_key()
    {
        Assert.Equal(Hotkey.Parse("Ctrl+Alt+H"),
            Hotkey.FromChord(new KeyChord(HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, "h")));
        Assert.Null(Hotkey.FromChord(new KeyChord(HotkeyModifiers.Shift, "H")));
        Assert.Null(Hotkey.FromChord(new KeyChord(HotkeyModifiers.Ctrl, null)));
    }
}