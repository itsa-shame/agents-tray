"""The item properties App.Linux.Tests/Tray/Menu/DBusMenuTests.cs checks."""

from __future__ import annotations

from agents_toolkit.presentation.menu import MenuCommand, MenuSeparator, SubMenu
from agents_toolkit.tray.menu_properties import MENU_PROPERTIES, ROOT_PROPERTIES, item_properties


def _noop() -> None:
    return None


def test_a_separator_is_only_its_type() -> None:
    assert item_properties(MenuSeparator()) == {"type": ("s", "separator")}


def test_a_submenu_has_a_label_and_shows_its_children() -> None:
    assert item_properties(SubMenu("Language", ())) == {
        "label": ("s", "Language"),
        "children-display": ("s", "submenu"),
    }


def test_a_checked_command_carries_a_check_mark() -> None:
    assert item_properties(MenuCommand("Русский", _noop, is_checked=True)) == {
        "label": ("s", "Русский"),
        "toggle-type": ("s", "checkmark"),
        "toggle-state": ("i", 1),
    }


def test_a_disabled_command_is_greyed_out_and_a_plain_one_is_only_its_label() -> None:
    assert item_properties(MenuCommand("site", _noop)) == {"label": ("s", "site")}
    assert item_properties(MenuCommand("No folders", _noop, is_enabled=False)) == {
        "label": ("s", "No folders"),
        "enabled": ("b", False),
    }


def test_labels_double_their_underscores() -> None:
    assert item_properties(MenuCommand("my_site", _noop))["label"] == ("s", "my__site")


def test_the_menu_is_dbusmenu_version_3_and_its_root_a_submenu() -> None:
    assert MENU_PROPERTIES["Version"] == ("u", 3)
    assert ROOT_PROPERTIES == {"children-display": ("s", "submenu")}
