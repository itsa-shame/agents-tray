"""The properties com.canonical.dbusmenu items carry (App.Linux/Tray/Menu/DBusMenu.cs), as (signature, value) pairs.

Plain Python, so the rules are tested without a bus; dbus_menu.py turns them into GLib variants.
"""

from __future__ import annotations

from collections.abc import Mapping

from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, MenuSeparator, SubMenu
from agents_toolkit.tray.layout import escape_label

type Property = tuple[str, object]
"""A D-Bus type signature and a value of it."""

ROOT_ID = 0

MENU_PROPERTIES: Mapping[str, Property] = {
    "Version": ("u", 3),
    "TextDirection": ("s", "ltr"),
    "Status": ("s", "normal"),
    "IconThemePath": ("as", []),
}

ROOT_PROPERTIES: Mapping[str, Property] = {"children-display": ("s", "submenu")}


def item_properties(entry: MenuEntry) -> dict[str, Property]:
    """An item's properties: its label (underscores doubled), separator, submenu, check mark, greyed out."""
    properties: dict[str, Property]
    match entry:
        case MenuSeparator():
            properties = {"type": ("s", "separator")}
        case SubMenu():
            properties = {"label": ("s", escape_label(entry.text)), "children-display": ("s", "submenu")}
        case MenuCommand() if entry.is_checked:
            properties = {
                "label": ("s", escape_label(entry.text)),
                "toggle-type": ("s", "checkmark"),
                "toggle-state": ("i", 1),
            }
        case MenuCommand():
            properties = {"label": ("s", escape_label(entry.text))}
    if isinstance(entry, MenuCommand) and not entry.is_enabled:
        properties["enabled"] = ("b", False)
    return properties
