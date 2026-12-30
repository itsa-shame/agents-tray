"""Global shortcuts (Domain.Tests/Config/HotkeyTests.cs)."""

from __future__ import annotations

import pytest

from agents_toolkit.domain import hotkeys
from agents_toolkit.domain.hotkeys import HotkeyCheck, HotkeyProblem, KeyChord
from agents_toolkit.protocol.models import Hotkey, HotkeyAction, HotkeyModifiers

CTRL_ALT_A = Hotkey(modifiers=HotkeyModifiers.CTRL | HotkeyModifiers.ALT, key="A")


@pytest.mark.parametrize(
    ("text", "expected"),
    [
        ("Ctrl+Alt+A", "Ctrl+Alt+A"),
        ("alt + ctrl + a", "Ctrl+Alt+A"),
        ("Shift+Win+F5", "Win+Shift+F5"),
        ("Shift+Alt+Ctrl+Win+F5", "Win+Ctrl+Alt+Shift+F5"),
        ("Control+Space", "Ctrl+Space"),
        ("Ctrl+Backquote", "Ctrl+Backquote"),
        ("Win+pageup", "Win+PageUp"),
    ],
)
def test_parses_and_writes_in_one_order(text: str, expected: str) -> None:
    hotkey = hotkeys.parse(text)

    assert hotkey is not None
    assert hotkeys.text(hotkey) == expected


@pytest.mark.parametrize("text", [None, "", "A", "Shift+A", "Ctrl+Alt", "Ctrl+A+B", "Ctrl+Foo", "Ctrl++A"])
def test_rejects_what_is_not_a_global_shortcut(text: str | None) -> None:
    assert hotkeys.parse(text) is None


def test_a_shortcut_needs_ctrl_alt_or_win_and_a_known_key() -> None:
    assert hotkeys.is_allowed(HotkeyModifiers.WIN, "F1")
    assert hotkeys.is_allowed(HotkeyModifiers.ALT | HotkeyModifiers.SHIFT, "0")
    assert not hotkeys.is_allowed(HotkeyModifiers.SHIFT, "A")
    assert not hotkeys.is_allowed(HotkeyModifiers.NONE, "F1")
    assert not hotkeys.is_allowed(HotkeyModifiers.CTRL, "Escape")


@pytest.mark.parametrize(
    ("key", "code"),
    [
        ("A", 0x41),
        ("Z", 0x5A),
        ("0", 0x30),
        ("F1", 0x70),
        ("F24", 0x87),
        ("Space", 0x20),
        ("Left", 0x25),
        ("Delete", 0x2E),
        ("Backquote", 0xC0),
    ],
)
def test_keys_map_to_windows_virtual_key_codes_and_back(key: str, code: int) -> None:
    assert hotkeys.windows_code(key) == code
    assert hotkeys.from_windows_code(code) == key


def test_unknown_keys_have_no_code() -> None:
    assert hotkeys.windows_code("Escape") is None
    assert hotkeys.from_windows_code(0x1B) is None


def test_a_recorded_chord_becomes_a_shortcut_unless_it_lacks_a_modifier_or_is_taken() -> None:
    assigned = hotkeys.with_hotkey(hotkeys.NONE, HotkeyAction.TOGGLE_CARD, CTRL_ALT_A)

    assert hotkeys.check(
        assigned, HotkeyAction.HISTORY, KeyChord(modifiers=HotkeyModifiers.WIN, key="h")
    ) == HotkeyCheck(hotkey=Hotkey(modifiers=HotkeyModifiers.WIN, key="H"), problem=HotkeyProblem.NONE)
    shift_only = hotkeys.check(assigned, HotkeyAction.HISTORY, KeyChord(modifiers=HotkeyModifiers.SHIFT, key="H"))
    assert shift_only.problem == HotkeyProblem.NEEDS_MODIFIER
    no_key = hotkeys.check(assigned, HotkeyAction.HISTORY, KeyChord(modifiers=HotkeyModifiers.CTRL, key=None))
    assert no_key.problem == HotkeyProblem.NEEDS_MODIFIER
    assert hotkeys.check(
        assigned, HotkeyAction.HISTORY, KeyChord(modifiers=CTRL_ALT_A.modifiers, key="A")
    ) == HotkeyCheck(hotkey=CTRL_ALT_A, problem=HotkeyProblem.USED_ELSEWHERE, other=HotkeyAction.TOGGLE_CARD)
    own = hotkeys.check(assigned, HotkeyAction.TOGGLE_CARD, KeyChord(modifiers=CTRL_ALT_A.modifiers, key="A"))
    assert own.problem == HotkeyProblem.NONE


def test_each_action_has_its_own_shortcut() -> None:
    assigned = hotkeys.with_hotkey(hotkeys.NONE, HotkeyAction.TOGGLE_CARD, CTRL_ALT_A)

    assert hotkeys.hotkey_for(assigned, HotkeyAction.TOGGLE_CARD) == CTRL_ALT_A
    assert hotkeys.hotkey_for(assigned, HotkeyAction.HISTORY) is None
    assert hotkeys.used_by(assigned, CTRL_ALT_A, HotkeyAction.NEW_AGENT) == HotkeyAction.TOGGLE_CARD
    assert hotkeys.used_by(assigned, CTRL_ALT_A, HotkeyAction.TOGGLE_CARD) is None
    assert hotkeys.assigned(assigned) == ((HotkeyAction.TOGGLE_CARD, CTRL_ALT_A),)
    assert hotkeys.assigned(hotkeys.with_hotkey(assigned, HotkeyAction.TOGGLE_CARD, None)) == ()


def test_actions_have_stored_names() -> None:
    assert [hotkeys.action_code(action) for action in hotkeys.ACTIONS] == ["toggleCard", "newAgent", "history"]
    for action in hotkeys.ACTIONS:
        assert hotkeys.parse_action(hotkeys.action_code(action)) == action
    assert hotkeys.parse_action("History") is None
    assert hotkeys.parse_action(None) is None


def test_keys_normalize_case_aside() -> None:
    assert hotkeys.normalize_key("pagedown") == "PageDown"
    assert hotkeys.normalize_key("f12") == "F12"
    assert hotkeys.normalize_key("Esc") is None
    new_agent = hotkeys.with_hotkey(hotkeys.NONE, HotkeyAction.NEW_AGENT, CTRL_ALT_A)
    assert hotkeys.hotkey_for(new_agent, HotkeyAction.NEW_AGENT) == CTRL_ALT_A
