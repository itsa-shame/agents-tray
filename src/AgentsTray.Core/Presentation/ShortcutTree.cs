using AgentsTray.Core.Text;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Presentation;

/// <summary>A folder of the keymap tree.</summary>
public enum ShortcutGroup
{
    Card,
    Agents
}

/// <summary>
///     The keyboard shortcuts page as an IDE's keymap: the actions in folders, and the filter above the tree.
///     Typed text keeps the actions whose name (in every language the app speaks) or keys contain it, case
///     and ё/е aside; a recorded shortcut keeps the actions that have exactly it.
/// </summary>
public static class ShortcutTree
{
    public static IReadOnlyList<ShortcutGroup> Groups { get; } = [ShortcutGroup.Card, ShortcutGroup.Agents];

    public static ShortcutGroup GroupOf(HotkeyAction action)
    {
        return action == HotkeyAction.NewAgent ? ShortcutGroup.Agents : ShortcutGroup.Card;
    }

    /// <summary>The folder's actions in the order of <see cref="Hotkeys.Actions" />.</summary>
    public static IReadOnlyList<HotkeyAction> ActionsOf(ShortcutGroup group)
    {
        return Hotkeys.Actions.Where(action => GroupOf(action) == group).ToList();
    }

    public static string GroupName(Texts t, ShortcutGroup group)
    {
        return group == ShortcutGroup.Agents ? t.ShortcutGroupAgents : t.ShortcutGroupCard;
    }

    public static IReadOnlyList<HotkeyAction> Filter(Hotkeys hotkeys, string text)
    {
        var folded = SettingsSearch.Fold(text.Trim());
        return folded.Length == 0
            ? Hotkeys.Actions
            : Hotkeys.Actions
                .Where(action => NameMatches(action, folded) || (hotkeys.For(action) is { } hotkey &&
                                                                 SettingsSearch.Fold(hotkey.Text).Contains(folded)))
                .ToList();
    }

    public static IReadOnlyList<HotkeyAction> FilterByShortcut(Hotkeys hotkeys, Hotkey shortcut)
    {
        return Hotkeys.Actions.Where(action => hotkeys.For(action) == shortcut).ToList();
    }

    /// <summary>The action's name contains the text in some language (a filter marks such names).</summary>
    public static bool NameMatches(HotkeyAction action, string text)
    {
        var folded = SettingsSearch.Fold(text.Trim());
        return folded.Length > 0 && LanguageCodes.All.Any(language =>
            SettingsSearch.Fold(Texts.For(language).HotkeyActionName(action)).Contains(folded));
    }
}