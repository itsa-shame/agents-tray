"""The keymap's folders and filter (UI.Tests/Components/Settings/ShortcutTreeTests.cs)."""

from __future__ import annotations

from agents_toolkit.domain import hotkeys
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.presentation.settings import shortcut_tree
from agents_toolkit.presentation.settings.models import ShortcutGroup
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import Hotkey, HotkeyAction, HotkeyModifiers, Language

KEYS = hotkeys.with_hotkey(
    hotkeys.with_hotkey(hotkeys.NONE, HotkeyAction.TOGGLE_CARD, hotkeys.parse("Win+Alt+A")),
    HotkeyAction.HISTORY,
    hotkeys.parse("Ctrl+Alt+A"),
)


def parsed(text: str) -> Hotkey:
    hotkey = hotkeys.parse(text)
    assert hotkey is not None
    return hotkey


def test_actions_sit_in_folders_like_an_ide_keymap() -> None:
    assert shortcut_tree.GROUPS == (ShortcutGroup.CARD, ShortcutGroup.AGENTS)
    assert shortcut_tree.actions_of(ShortcutGroup.CARD) == (HotkeyAction.TOGGLE_CARD, HotkeyAction.HISTORY)
    assert shortcut_tree.actions_of(ShortcutGroup.AGENTS) == (HotkeyAction.NEW_AGENT,)
    assert shortcut_tree.group_name(texts_for(Language.EN), ShortcutGroup.CARD) == "Card"
    assert shortcut_tree.group_name(texts_for(Language.RU), ShortcutGroup.AGENTS) == "Агенты"


def test_an_empty_filter_keeps_every_action() -> None:
    assert shortcut_tree.filter_actions(KEYS, "  ") == hotkeys.ACTIONS


def test_text_finds_an_action_by_its_name_in_any_language() -> None:
    assert shortcut_tree.filter_actions(KEYS, "HISTORY") == (HotkeyAction.HISTORY,)
    assert shortcut_tree.filter_actions(KEYS, "история") == (HotkeyAction.HISTORY,)
    assert shortcut_tree.name_matches(HotkeyAction.NEW_AGENT, "agent")
    assert not shortcut_tree.name_matches(HotkeyAction.NEW_AGENT, "alt")


def test_text_finds_actions_by_part_of_their_keys() -> None:
    assert shortcut_tree.filter_actions(KEYS, "alt+a") == (HotkeyAction.TOGGLE_CARD, HotkeyAction.HISTORY)
    assert shortcut_tree.filter_actions(KEYS, "xyzzy") == ()


def test_a_recorded_shortcut_finds_only_the_action_that_has_exactly_it() -> None:
    assert shortcut_tree.filter_by_shortcut(KEYS, parsed("Win+Alt+A")) == (HotkeyAction.TOGGLE_CARD,)
    assert shortcut_tree.filter_by_shortcut(KEYS, parsed("Alt+A")) == ()


def test_a_recorded_chord_becomes_a_shortcut_only_with_a_modifier_and_a_known_key() -> None:
    ctrl_alt = HotkeyModifiers.CTRL | HotkeyModifiers.ALT
    assert hotkeys.from_chord(KeyChord(modifiers=ctrl_alt, key="h")) == hotkeys.parse("Ctrl+Alt+H")
    assert hotkeys.from_chord(KeyChord(modifiers=HotkeyModifiers.SHIFT, key="H")) is None
    assert hotkeys.from_chord(KeyChord(modifiers=HotkeyModifiers.CTRL, key=None)) is None
