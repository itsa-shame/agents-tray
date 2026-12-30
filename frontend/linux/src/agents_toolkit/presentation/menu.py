"""A menu as data (UI/Common/Platform/MenuEntry.cs, MenuCommand.cs, SubMenu.cs, MenuSeparator.cs).

The tray icon's menu is rendered by the panel (DBusMenu); the card's menus ("+", the folder arrow, the view button, a
tile's, a history tab's) by the app itself (the menu layer).
"""

from __future__ import annotations

from collections.abc import Callable
from dataclasses import dataclass, field


@dataclass(frozen=True, slots=True)
class MenuCommand:
    """An entry that runs `run` when chosen.

    is_default: shown in bold where the platform can (the default action).
    is_enabled: False shows the entry greyed out; it cannot be chosen.
    id: what the entry stands for, never its translated text (`claude`, `tiles`): the app-drawn menu's row carries it as
        `menu-item:<id>` for the test engine (docs/testing/harness/ui-ids.md). None where no test needs the entry.
    """

    text: str
    run: Callable[[], None] = field(compare=False)
    is_default: bool = False
    is_checked: bool = False
    is_enabled: bool = True
    id: str | None = None


@dataclass(frozen=True, slots=True)
class SubMenu:
    text: str
    items: tuple[MenuEntry, ...]


@dataclass(frozen=True, slots=True)
class MenuSeparator:
    pass


type MenuEntry = MenuCommand | SubMenu | MenuSeparator
