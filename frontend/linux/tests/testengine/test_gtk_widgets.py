"""The engine's GTK side on real widgets: skipped without PyGObject, GTK 4 or a display."""

from __future__ import annotations

import pytest

gi = pytest.importorskip("gi")
try:
    gi.require_version("Gtk", "4.0")
except ValueError:
    pytest.skip("GTK 4 is not installed", allow_module_level=True)

from gi.repository import Gtk  # noqa: E402

if not Gtk.init_check():
    pytest.skip("no display for GTK", allow_module_level=True)

from agents_tray.testengine.driver import SelectOutcome  # noqa: E402
from agents_tray.testengine.gtk.driver import GtkDriver  # noqa: E402
from agents_tray.testengine.gtk.tree import GtkTree, automation_id  # noqa: E402
from agents_tray.ui.automation import tag_model  # noqa: E402
from agents_tray.ui.widgets import on_click  # noqa: E402


def make_tree() -> GtkTree:
    return GtkTree(Gtk.Application())


def test_a_widget_without_a_name_has_no_id() -> None:
    named = Gtk.Box()
    named.set_name("tile:main")

    assert automation_id(named) == "tile:main"
    assert automation_id(Gtk.Box()) is None


def test_a_stack_page_not_shown_is_not_visible() -> None:
    tree = make_tree()
    stack = Gtk.Stack()
    gauge, actions = Gtk.Box(), Gtk.Box()
    stack.add_named(gauge, "gauge")
    stack.add_named(actions, "actions")
    stack.set_visible_child_name("gauge")

    assert tree.visible_self(gauge)
    assert not tree.visible_self(actions)
    assert not tree.visible_self(Gtk.Box())


def test_a_tagged_row_and_its_labels_are_read() -> None:
    tree = make_tree()
    row = Gtk.Box()
    row.set_name("session:abc")
    row.append(Gtk.Label(label="Explaining the build"))
    tag_model(row, "item")

    assert tree.own_model(row) == "item"
    assert [tree.label_text(child) for child in tree.children(row)] == ["Explaining the build"]


def test_a_click_goes_through_the_buttons_signal_or_the_views_gesture() -> None:
    driver = GtkDriver(make_tree())
    clicked: list[str] = []
    button = Gtk.Button(label="OK")

    def on_button(_button: Gtk.Button) -> None:
        clicked.append("button")

    button.connect("clicked", on_button)
    row = Gtk.Box()
    on_click(row, lambda: clicked.append("row"))
    on_click(row, lambda: clicked.append("menu"), button=3)

    driver.tap(button, "primary", 1)
    driver.tap(row, "primary", 1)
    driver.tap(row, "secondary", 1)

    assert clicked == ["button", "row", "menu"]


def test_a_drop_down_takes_an_option_by_its_value() -> None:
    driver = GtkDriver(make_tree())
    drop_down = Gtk.DropDown.new_from_strings(["English", "Русский"])

    assert driver.select(drop_down, "Русский") is SelectOutcome.LISTED
    assert drop_down.get_selected() == 1
