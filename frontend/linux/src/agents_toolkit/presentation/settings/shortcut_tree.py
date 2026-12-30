"""The keyboard shortcuts page as an IDE's keymap: the actions in folders, and the filter above the tree
(UI/Components/Settings/Helpers/ShortcutTree.cs).

Typed text keeps the actions whose name (in every language the app speaks) or keys contain it, case and ё/е aside; a
recorded shortcut keeps the actions that have exactly it.
"""

from __future__ import annotations

from agents_toolkit.domain import hotkeys as hotkey_rules
from agents_toolkit.domain.config import ALL_LANGUAGES
from agents_toolkit.domain.text import trim
from agents_toolkit.presentation.settings.models import ShortcutGroup
from agents_toolkit.presentation.settings.settings_search import fold
from agents_toolkit.presentation.texts import Texts, texts_for
from agents_toolkit.protocol.models import Hotkey, HotkeyAction, Hotkeys

GROUPS: tuple[ShortcutGroup, ...] = (ShortcutGroup.CARD, ShortcutGroup.AGENTS)


def group_of(action: HotkeyAction) -> ShortcutGroup:
    return ShortcutGroup.AGENTS if action == HotkeyAction.NEW_AGENT else ShortcutGroup.CARD


def actions_of(group: ShortcutGroup) -> tuple[HotkeyAction, ...]:
    """The folder's actions in the order of hotkeys.ACTIONS."""
    return tuple(action for action in hotkey_rules.ACTIONS if group_of(action) == group)


def group_name(t: Texts, group: ShortcutGroup) -> str:
    return t.shortcut_group_agents if group == ShortcutGroup.AGENTS else t.shortcut_group_card


def filter_actions(hotkeys: Hotkeys, text: str) -> tuple[HotkeyAction, ...]:
    """ShortcutTree.Filter: the actions whose name or keys contain the text; all of them for an empty one."""
    folded = fold(trim(text))
    if not folded:
        return hotkey_rules.ACTIONS
    return tuple(
        action
        for action in hotkey_rules.ACTIONS
        if name_matches(action, folded) or _keys_contain(hotkey_rules.hotkey_for(hotkeys, action), folded)
    )


def filter_by_shortcut(hotkeys: Hotkeys, shortcut: Hotkey) -> tuple[HotkeyAction, ...]:
    return tuple(action for action in hotkey_rules.ACTIONS if hotkey_rules.hotkey_for(hotkeys, action) == shortcut)


def name_matches(action: HotkeyAction, text: str) -> bool:
    """The action's name contains the text in some language (a filter marks such names)."""
    folded = fold(trim(text))
    return bool(folded) and any(
        folded in fold(texts_for(language).hotkey_action_name(action)) for language in ALL_LANGUAGES
    )


def _keys_contain(hotkey: Hotkey | None, folded: str) -> bool:
    return hotkey is not None and folded in fold(hotkey_rules.text(hotkey))
