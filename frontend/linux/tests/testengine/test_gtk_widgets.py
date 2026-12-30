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

from agents_toolkit.testengine.driver import SelectOutcome  # noqa: E402
from agents_toolkit.testengine.gtk.driver import GtkDriver  # noqa: E402
from agents_toolkit.testengine.gtk.tree import GtkTree, automation_id  # noqa: E402
from agents_toolkit.ui.automation import state_of, tag_model  # noqa: E402
from agents_toolkit.ui.controls import ButtonKind, CardButton  # noqa: E402
from agents_toolkit.ui.settings.controls import DoubleTap  # noqa: E402
from agents_toolkit.ui.widgets import on_click  # noqa: E402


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


def test_a_radio_row_reads_as_its_first_text_as_a_winui_radio_reads_its_content() -> None:
    tree = make_tree()
    row = Gtk.CheckButton()
    texts = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
    texts.append(Gtk.Label(label="standalone installer (recommended)"))
    texts.append(Gtk.Label(label="admin@203.0.113.10"))
    row.set_child(texts)

    assert tree.facts(row).text == "standalone installer (recommended)"
    assert tree.facts(Gtk.CheckButton(label="Codex")).text == "Codex"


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


def test_a_password_box_reads_as_winuis_password_box_empty_or_not_never_its_text() -> None:
    tree = make_tree()
    driver = GtkDriver(tree)
    box = Gtk.PasswordEntry()

    assert tree.facts(box).type_name == "PasswordBox"
    assert tree.facts(box).state["isEmpty"] is True
    driver.fill(box, "made-up secret", False)
    facts = tree.facts(box)
    assert facts.state["isEmpty"] is False
    assert facts.text is None


def test_enter_after_a_fill_runs_the_boxs_activate_handler() -> None:
    driver = GtkDriver(make_tree())
    entry = Gtk.Entry()
    submitted: list[str] = []

    def on_activate(box: Gtk.Entry) -> None:
        submitted.append(box.get_text())

    entry.connect("activate", on_activate)

    driver.fill(entry, "builder", True)

    assert submitted == ["builder"]


def test_a_multi_line_box_is_filled_and_read_through_its_buffer() -> None:
    tree = make_tree()
    driver = GtkDriver(tree)
    patterns = Gtk.TextView()

    driver.fill(patterns, "*.log\n!keep.log", True)

    buffer = patterns.get_buffer()
    assert buffer.get_text(buffer.get_start_iter(), buffer.get_end_iter(), False) == "*.log\n!keep.log"
    assert tree.facts(patterns).text == "*.log\n!keep.log"


def test_a_card_button_reports_its_kind_and_takes_another() -> None:
    button = CardButton(ButtonKind.STANDARD, text="Update")
    assert state_of(button)["kind"] == "Standard"

    button.set_kind(ButtonKind.ACCENT)

    assert state_of(button)["kind"] == "Accent"
    assert button.has_css_class(ButtonKind.ACCENT.value)
    assert not button.has_css_class(ButtonKind.STANDARD.value)
    assert state_of(CardButton(ButtonKind.ICON_ACCENT))["kind"] == "IconAccent"


def test_a_tap_right_after_a_double_click_starts_no_new_one() -> None:
    taps = DoubleTap()

    assert not taps.is_double("build-box")
    assert taps.is_double("build-box")
    # The double click's own last press, then the next single tap a moment later: neither renames again.
    assert not taps.is_double("build-box")
    assert not taps.is_double("build-box")
