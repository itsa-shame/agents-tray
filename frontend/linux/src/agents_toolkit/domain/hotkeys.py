"""Global shortcuts: one per action, no two sharing one (Domain/Config/Hotkey.cs: Hotkey, HotkeyKeys, KeyChord,
HotkeyProblem, HotkeyCheck, Hotkeys).

A shortcut is modifiers and one key, written as Windows writes them ("Win+Ctrl+Alt+Shift+A"). It needs Ctrl, Alt or
Win: Shift alone would only change what a key types.
"""

from __future__ import annotations

import dataclasses
import enum
import string
from dataclasses import dataclass

from agents_toolkit.domain.text import fold, is_null_or_white_space, lower_invariant, trim
from agents_toolkit.protocol.models import Hotkey, HotkeyAction, HotkeyModifiers, Hotkeys

_ORDER: tuple[tuple[HotkeyModifiers, str], ...] = (
    (HotkeyModifiers.WIN, "Win"),
    (HotkeyModifiers.CTRL, "Ctrl"),
    (HotkeyModifiers.ALT, "Alt"),
    (HotkeyModifiers.SHIFT, "Shift"),
)
_NEEDED = HotkeyModifiers.CTRL | HotkeyModifiers.ALT | HotkeyModifiers.WIN

NONE = Hotkeys(toggle_card=None, new_agent=None, history=None)
ACTIONS: tuple[HotkeyAction, ...] = (HotkeyAction.TOGGLE_CARD, HotkeyAction.NEW_AGENT, HotkeyAction.HISTORY)


@dataclass(frozen=True, slots=True, kw_only=True)
class KeyChord:
    """The keys pressed while a shortcut is recorded; `key` is None for a key a shortcut cannot use."""

    modifiers: HotkeyModifiers
    key: str | None


class HotkeyProblem(enum.StrEnum):
    NONE = "none"
    NEEDS_MODIFIER = "needsModifier"
    """No Ctrl, Alt or Win, or a key a shortcut cannot use."""
    USED_ELSEWHERE = "usedElsewhere"
    """Another action has this shortcut (HotkeyCheck.other)."""


@dataclass(frozen=True, slots=True, kw_only=True)
class HotkeyCheck:
    """What a recorded chord would become for an action."""

    hotkey: Hotkey | None
    problem: HotkeyProblem
    other: HotkeyAction | None = None


# HotkeyKeys: the keys a shortcut can use, by name, with their Windows virtual-key codes.


def _build_keys() -> tuple[tuple[str, int], ...]:
    letters = [(char, ord(char)) for char in string.ascii_uppercase]
    digits = [(char, ord(char)) for char in string.digits]
    functions = [(f"F{n}", 0x6F + n) for n in range(1, 25)]
    named = [
        ("Space", 0x20),
        ("PageUp", 0x21),
        ("PageDown", 0x22),
        ("End", 0x23),
        ("Home", 0x24),
        ("Left", 0x25),
        ("Up", 0x26),
        ("Right", 0x27),
        ("Down", 0x28),
        ("Insert", 0x2D),
        ("Delete", 0x2E),
        ("Backquote", 0xC0),
    ]
    return (*letters, *digits, *functions, *named)


_KEYS = _build_keys()
_BY_NAME: dict[str, tuple[str, int]] = {fold(name): (name, code) for name, code in _KEYS}
_BY_CODE: dict[int, str] = {code: name for name, code in _KEYS}


def normalize_key(name: str) -> str | None:
    """HotkeyKeys.Normalize: the key's name as shortcuts write it ("pageup" -> "PageUp"); None for keys a shortcut
    cannot use."""
    key = _BY_NAME.get(fold(name))
    return key[0] if key is not None else None


def windows_code(name: str) -> int | None:
    key = _BY_NAME.get(fold(name))
    return key[1] if key is not None else None


def from_windows_code(code: int) -> str | None:
    return _BY_CODE.get(code)


# Hotkey


def text(hotkey: Hotkey) -> str:
    """Hotkey.Text: "Win+Ctrl+Alt+Shift+A", the modifiers always in this order."""
    names = [name for modifier, name in _ORDER if modifier in hotkey.modifiers]
    return "+".join([*names, hotkey.key])


def is_allowed(modifiers: HotkeyModifiers, key: str) -> bool:
    return (modifiers & _NEEDED) != 0 and normalize_key(key) is not None


def from_chord(chord: KeyChord) -> Hotkey | None:
    """A recorded key combination as a shortcut; None without Ctrl, Alt or Win, or without a known key."""
    if chord.key is None or not is_allowed(chord.modifiers, chord.key):
        return None
    key = normalize_key(chord.key)
    return Hotkey(modifiers=chord.modifiers, key=key) if key is not None else None


def parse(value: str | None) -> Hotkey | None:
    """A shortcut written as "Ctrl+Alt+A", in any order and case; None when it is not an allowed one."""
    if value is None or is_null_or_white_space(value):
        return None
    parts = [trim(part) for part in value.split("+")]
    if any(part == "" for part in parts):
        return None
    modifiers = HotkeyModifiers.NONE
    for part in parts[:-1]:
        modifier = _modifier_of(part)
        if modifier is None:
            return None
        modifiers |= modifier
    key = normalize_key(parts[-1])
    return Hotkey(modifiers=modifiers, key=key) if key is not None and is_allowed(modifiers, key) else None


def _modifier_of(name: str) -> HotkeyModifiers | None:
    match lower_invariant(name):
        case "win" | "windows":
            return HotkeyModifiers.WIN
        case "ctrl" | "control":
            return HotkeyModifiers.CTRL
        case "alt":
            return HotkeyModifiers.ALT
        case "shift":
            return HotkeyModifiers.SHIFT
        case _:
            return None


# Hotkeys


def action_code(action: HotkeyAction) -> str:
    """Hotkeys.Code: the action's stored name."""
    match action:
        case HotkeyAction.TOGGLE_CARD:
            return "toggleCard"
        case HotkeyAction.NEW_AGENT:
            return "newAgent"
        case _:
            return "history"


def parse_action(code: str | None) -> HotkeyAction | None:
    """The action with this stored name (exact case); None for a name it does not know."""
    return next((action for action in ACTIONS if action_code(action) == code), None)


def hotkey_for(hotkeys: Hotkeys, action: HotkeyAction) -> Hotkey | None:
    """Hotkeys.For."""
    match action:
        case HotkeyAction.TOGGLE_CARD:
            return hotkeys.toggle_card
        case HotkeyAction.NEW_AGENT:
            return hotkeys.new_agent
        case _:
            return hotkeys.history


def with_hotkey(hotkeys: Hotkeys, action: HotkeyAction, hotkey: Hotkey | None) -> Hotkeys:
    """Hotkeys.With: the action's shortcut set, or cleared with None."""
    match action:
        case HotkeyAction.TOGGLE_CARD:
            return dataclasses.replace(hotkeys, toggle_card=hotkey)
        case HotkeyAction.NEW_AGENT:
            return dataclasses.replace(hotkeys, new_agent=hotkey)
        case _:
            return dataclasses.replace(hotkeys, history=hotkey)


def used_by(hotkeys: Hotkeys, hotkey: Hotkey, except_action: HotkeyAction) -> HotkeyAction | None:
    """The other action that has `hotkey`, if any."""
    return next(
        (action for action in ACTIONS if action != except_action and hotkey_for(hotkeys, action) == hotkey), None
    )


def check(hotkeys: Hotkeys, action: HotkeyAction, chord: KeyChord) -> HotkeyCheck:
    """The shortcut a recorded chord gives `action`, or why it cannot have it."""
    hotkey = from_chord(chord)
    if hotkey is None:
        return HotkeyCheck(hotkey=None, problem=HotkeyProblem.NEEDS_MODIFIER)
    other = used_by(hotkeys, hotkey, action)
    if other is not None:
        return HotkeyCheck(hotkey=hotkey, problem=HotkeyProblem.USED_ELSEWHERE, other=other)
    return HotkeyCheck(hotkey=hotkey, problem=HotkeyProblem.NONE)


def assigned(hotkeys: Hotkeys) -> tuple[tuple[HotkeyAction, Hotkey], ...]:
    """The actions that have a shortcut, in ACTIONS order, with it."""
    pairs: list[tuple[HotkeyAction, Hotkey]] = []
    for action in ACTIONS:
        hotkey = hotkey_for(hotkeys, action)
        if hotkey is not None:
            pairs.append((action, hotkey))
    return tuple(pairs)
