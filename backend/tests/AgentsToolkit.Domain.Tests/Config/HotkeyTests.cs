using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Domain.Tests.Config;

public class HotkeyTests
{
    private static readonly Hotkey CtrlAltA = new(HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, "A");

    [Theory]
    [InlineData("Ctrl+Alt+A", "Ctrl+Alt+A")]
    [InlineData("alt + ctrl + a", "Ctrl+Alt+A")]
    [InlineData("Shift+Win+F5", "Win+Shift+F5")]
    [InlineData("Shift+Alt+Ctrl+Win+F5", "Win+Ctrl+Alt+Shift+F5")]
    [InlineData("Control+Space", "Ctrl+Space")]
    [InlineData("Ctrl+Backquote", "Ctrl+Backquote")]
    [InlineData("Win+pageup", "Win+PageUp")]
    public void Parses_and_writes_in_one_order(string text, string expected)
    {
        Assert.Equal(expected, Hotkey.Parse(text)?.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("Shift+A")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+A+B")]
    [InlineData("Ctrl+Foo")]
    [InlineData("Ctrl++A")]
    public void Rejects_what_is_not_a_global_shortcut(string? text)
    {
        Assert.Null(Hotkey.Parse(text));
    }

    [Fact]
    public void A_shortcut_needs_ctrl_alt_or_win_and_a_known_key()
    {
        Assert.True(Hotkey.IsAllowed(HotkeyModifiers.Win, "F1"));
        Assert.True(Hotkey.IsAllowed(HotkeyModifiers.Alt | HotkeyModifiers.Shift, "0"));
        Assert.False(Hotkey.IsAllowed(HotkeyModifiers.Shift, "A"));
        Assert.False(Hotkey.IsAllowed(HotkeyModifiers.None, "F1"));
        Assert.False(Hotkey.IsAllowed(HotkeyModifiers.Ctrl, "Escape"));
    }

    [Theory]
    [InlineData("A", 0x41)]
    [InlineData("Z", 0x5A)]
    [InlineData("0", 0x30)]
    [InlineData("F1", 0x70)]
    [InlineData("F24", 0x87)]
    [InlineData("Space", 0x20)]
    [InlineData("Left", 0x25)]
    [InlineData("Delete", 0x2E)]
    [InlineData("Backquote", 0xC0)]
    public void Keys_map_to_windows_virtual_key_codes_and_back(string key, int code)
    {
        Assert.Equal(code, HotkeyKeys.WindowsCode(key));
        Assert.Equal(key, HotkeyKeys.FromWindowsCode(code));
    }

    [Fact]
    public void Unknown_keys_have_no_code()
    {
        Assert.Null(HotkeyKeys.WindowsCode("Escape"));
        Assert.Null(HotkeyKeys.FromWindowsCode(0x1B));
    }

    [Fact]
    public void A_recorded_chord_becomes_a_shortcut_unless_it_lacks_a_modifier_or_is_taken()
    {
        var hotkeys = Hotkeys.None.With(HotkeyAction.ToggleCard, CtrlAltA);

        Assert.Equal(new HotkeyCheck(new Hotkey(HotkeyModifiers.Win, "H"), HotkeyProblem.None),
            hotkeys.Check(HotkeyAction.History, new KeyChord(HotkeyModifiers.Win, "h")));
        Assert.Equal(HotkeyProblem.NeedsModifier,
            hotkeys.Check(HotkeyAction.History, new KeyChord(HotkeyModifiers.Shift, "H")).Problem);
        Assert.Equal(HotkeyProblem.NeedsModifier,
            hotkeys.Check(HotkeyAction.History, new KeyChord(HotkeyModifiers.Ctrl, null)).Problem);
        Assert.Equal(new HotkeyCheck(CtrlAltA, HotkeyProblem.UsedElsewhere, HotkeyAction.ToggleCard),
            hotkeys.Check(HotkeyAction.History, new KeyChord(CtrlAltA.Modifiers, "A")));
        Assert.Equal(HotkeyProblem.None,
            hotkeys.Check(HotkeyAction.ToggleCard, new KeyChord(CtrlAltA.Modifiers, "A")).Problem);
    }

    [Fact]
    public void Each_action_has_its_own_shortcut()
    {
        var hotkeys = Hotkeys.None.With(HotkeyAction.ToggleCard, CtrlAltA);

        Assert.Equal(CtrlAltA, hotkeys.For(HotkeyAction.ToggleCard));
        Assert.Null(hotkeys.For(HotkeyAction.History));
        Assert.Equal(HotkeyAction.ToggleCard, hotkeys.UsedBy(CtrlAltA, HotkeyAction.NewAgent));
        Assert.Null(hotkeys.UsedBy(CtrlAltA, HotkeyAction.ToggleCard));
        Assert.Equal([(HotkeyAction.ToggleCard, CtrlAltA)], hotkeys.Assigned());
        Assert.Empty(hotkeys.With(HotkeyAction.ToggleCard, null).Assigned());
    }
}