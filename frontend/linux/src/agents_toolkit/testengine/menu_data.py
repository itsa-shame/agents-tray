"""A menu (presentation.menu) as JSON data, and choosing an entry by its texts (Services/Shell/MenuData.cs)."""

from __future__ import annotations

from collections.abc import Sequence

from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, SubMenu
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode, bad_params


def of(menu: Sequence[MenuEntry]) -> list[dict[str, object]]:
    return [_entry(entry) for entry in menu]


def find(menu: Sequence[MenuEntry], path: Sequence[str]) -> MenuCommand:
    """The command at `path`: the texts of the submenus down to it and its own text (`["Language", "Русский"]`)."""
    level: Sequence[MenuEntry] = menu
    for index, text in enumerate(path):
        entry = next((item for item in level if _text_of(item) == text), None)
        if entry is None:
            there = ", ".join(item for item in (_text_of(other) for other in level) if item is not None)
            raise EngineError(RpcErrorCode.NOT_FOUND, f"No menu entry '{text}'; there are: {there}.")
        last = index == len(path) - 1
        if isinstance(entry, SubMenu) and not last:
            level = entry.items
        elif isinstance(entry, MenuCommand) and last:
            if not entry.is_enabled:
                raise EngineError(RpcErrorCode.NOT_ACTIONABLE, f"'{text}' is greyed out.")
            return entry
        else:
            kind = "a submenu" if isinstance(entry, SubMenu) else "a command"
            raise EngineError(RpcErrorCode.NOT_ACTIONABLE, f"'{text}' is {kind}, not what the path expects.")
    raise bad_params("The menu path is empty.")


def _entry(entry: MenuEntry) -> dict[str, object]:
    if isinstance(entry, MenuCommand):
        return {
            "type": "command",
            "text": entry.text,
            "checked": entry.is_checked,
            "enabled": entry.is_enabled,
            "default": entry.is_default,
        }
    if isinstance(entry, SubMenu):
        return {"type": "submenu", "text": entry.text, "items": of(entry.items)}
    return {"type": "separator"}


def _text_of(entry: MenuEntry) -> str | None:
    if isinstance(entry, MenuCommand | SubMenu):
        return entry.text
    return None
