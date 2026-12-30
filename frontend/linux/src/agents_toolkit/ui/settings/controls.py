"""The settings' controls bound to the view model (UI/Common/Controls/SelectBox.cs, RadioRow.cs, CheckMark.cs,
RadioMark.cs; the pages' Entry bindings and double taps).

A select is a Gtk.DropDown over its options' texts (the MAUI client draws its own list, SelectPopupLayer); check boxes
and radios are Gtk.CheckButtons; text fields Gtk.Entries. Each shows what the view model holds (`refresh()`, which a
page calls from the watchers of the properties shown) and runs the view model's method on a choice, guarded against
the echo of its own update. `Binder` keeps those watchers, so a rebuilt row or a released view lets go of the view
model and its editors.
"""

from __future__ import annotations

import enum
from collections.abc import Callable, Sequence

from gi.repository import GLib, GObject, Gtk, Pango

from agents_toolkit.events import Signal, Unsubscribe
from agents_toolkit.presentation.observable import Observable
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.ui.automation import tag_state
from agents_toolkit.ui.widgets import label, vbox

_NONE = Gtk.INVALID_LIST_POSITION
_PLACEHOLDER_INSET = 11
"""SelectBox's BoxPadding.Left: where the placeholder's text starts."""
_DEFAULT_DOUBLE_CLICK_MS = 400


def enum_id(value: enum.Enum) -> str:
    """An enum value as C# names it, the test ids' keys: `terminalApp` → `TerminalApp`, `twoRows` → `TwoRows`."""
    text = str(value.value)
    return text[:1].upper() + text[1:]


def option_key(value: object) -> str:
    """An option's value as the test ids spell it (`select-option:<key>`): C#'s ToString."""
    return enum_id(value) if isinstance(value, enum.Enum) else str(value)


class Binder:
    """The watchers of a view, a page or a list's rows: `release` drops them all."""

    def __init__(self) -> None:
        self._drops: list[Unsubscribe] = []

    def watch(self, model: Observable, names: str | Sequence[str], handler: Callable[[], None]) -> None:
        """Calls `handler` now and after each change of the properties `names`."""
        for name in (names,) if isinstance(names, str) else names:
            self._drops.append(model.watch(name, handler))
        handler()

    def connect(self, signal: Signal, handler: Callable[[], None]) -> None:
        self._drops.append(signal.connect(handler))

    def child(self) -> Binder:
        """A binder of its own (a list's rows): released with this one, or alone before the rows are rebuilt."""
        child = Binder()
        self._drops.append(child.release)
        return child

    def release(self) -> None:
        drops, self._drops = self._drops, []
        for drop in drops:
            drop()


class SelectDropDown(Gtk.DropDown):
    """A select's box. For the test engine: `option_keys` are the options' values as C# spells them, in the list's
    order; `choose_key(key)` picks one as a click on it would."""

    def __init__(self) -> None:
        super().__init__()
        self.option_keys: tuple[str, ...] = ()
        _blank_empty_value(self)

    def choose_key(self, key: str) -> bool:
        if key not in self.option_keys:
            return False
        self.set_selected(self.option_keys.index(key))
        return True


def _blank_empty_value(widget: Gtk.Widget) -> None:
    """GTK's box shows "(None)" (in the system's language) while nothing is chosen; the WinUI box shows nothing (a
    server not connected yet has no agents to offer)."""
    child = widget.get_first_child()
    while child is not None:
        if isinstance(child, Gtk.Stack):
            empty = child.get_child_by_name("empty")
            if isinstance(empty, Gtk.Label):
                empty.set_label("")
        _blank_empty_value(child)
        child = child.get_next_sibling()


class Select[T]:
    """SelectBox: the chosen option's text in a box `width` wide (None: as wide as its cell), the options in its list.
    Picking one runs `choose` with its value; the box shows `selected()` one way (a picker with a placeholder selects
    nothing: "Add flag…" in the secondary colour)."""

    def __init__(
        self,
        options: Callable[[], Sequence[SelectOption[T]]],
        selected: Callable[[], T | None],
        choose: Callable[[T], None],
        *,
        name: str | None = None,
        width: int | None = None,
        list_chars: int = -1,
    ) -> None:
        self._options = options
        self._selected = selected
        self._choose = choose
        self._shown: tuple[SelectOption[T], ...] = ()
        self._updating = False
        self._strings = Gtk.StringList()
        self.drop_down = SelectDropDown()
        self.drop_down.add_css_class("at-body")
        self.drop_down.set_model(self._strings)
        self.drop_down.set_factory(_text_factory(1))
        self.drop_down.set_list_factory(_text_factory(list_chars))
        if name:
            self.drop_down.set_name(name)
        self._placeholder = label("", "at-body", "at-secondary")
        self._placeholder.set_can_target(False)
        self._placeholder.set_halign(Gtk.Align.START)
        self._placeholder.set_valign(Gtk.Align.CENTER)
        self._placeholder.set_margin_start(_PLACEHOLDER_INSET)
        self.widget = Gtk.Overlay()
        self.widget.set_child(self.drop_down)
        self.widget.add_overlay(self._placeholder)
        if width is None:
            self.widget.set_hexpand(True)
        else:
            self.widget.set_size_request(width, -1)
            self.widget.set_halign(Gtk.Align.START)
        self.drop_down.connect("notify::selected", self._on_selected)
        self.refresh()

    def set_placeholder(self, text: str) -> None:
        self._placeholder.set_label(text)
        self._show_placeholder()

    def set_match(self, on: bool) -> None:
        """IsMatch: the accent ring of a search hit (the test engine reads it as `isMatch`)."""
        if on:
            self.drop_down.add_css_class("at-match-ring")
        else:
            self.drop_down.remove_css_class("at-match-ring")
        tag_state(self.drop_down, lambda: {"isMatch": on})

    def set_tooltip(self, text: str) -> None:
        self.drop_down.set_tooltip_text(text)

    def refresh(self) -> None:
        """Shows the view model's options and choice."""
        options = tuple(self._options())
        selected = self._selected()
        index = next((at for at, option in enumerate(options) if option.value == selected), _NONE)
        if selected is None:
            index = _NONE
        self._updating = True
        try:
            if options != self._shown:
                self._strings.splice(0, self._strings.get_n_items(), [option.text for option in options])
                self._shown = options
                self.drop_down.option_keys = tuple(option_key(option.value) for option in options)
            if self.drop_down.get_selected() != index:
                self.drop_down.set_selected(index)
        finally:
            self._updating = False
        self._show_placeholder()

    def _show_placeholder(self) -> None:
        self._placeholder.set_visible(self.drop_down.get_selected() == _NONE and self._placeholder.get_label() != "")

    def _on_selected(self, drop_down: Gtk.DropDown, _spec: GObject.ParamSpec) -> None:
        if self._updating:
            return
        index = drop_down.get_selected()
        if 0 <= index < len(self._shown):
            self._choose(self._shown[index].value)
        self.refresh()


def _text_factory(max_chars: int) -> Gtk.SignalListItemFactory:
    """An option's text, one line ending in "…"; `max_chars` 1 for the box (the box's width holds), -1 in the list."""
    factory = Gtk.SignalListItemFactory()

    def setup(_factory: Gtk.SignalListItemFactory, item: GObject.Object) -> None:
        if isinstance(item, Gtk.ListItem):
            text = Gtk.Label(xalign=0.0)
            text.set_ellipsize(Pango.EllipsizeMode.END)
            text.set_max_width_chars(max_chars)
            item.set_child(text)

    def bind(_factory: Gtk.SignalListItemFactory, item: GObject.Object) -> None:
        if isinstance(item, Gtk.ListItem):
            text = item.get_child()
            option = item.get_item()
            if isinstance(text, Gtk.Label) and isinstance(option, Gtk.StringObject):
                text.set_label(option.get_string())

    factory.connect("setup", setup)
    factory.connect("bind", bind)
    return factory


class RadioGroup:
    """Radios that exclude each other; after a choice every one shows the view model again. Each joins a hidden
    anchor rather than the first radio: GTK draws a check button as a radio only while it has a group, so a table of
    one row (one subscription, one install) still shows a radio, not a check box."""

    def __init__(self) -> None:
        self._anchor = Gtk.CheckButton()
        self._members: list[Check] = []

    def join(self, check: Check) -> None:
        check.button.set_group(self._anchor)
        self._members.append(check)

    def refresh(self) -> None:
        for member in self._members:
            member.refresh()


class Check:
    """A check box (CheckMark) or, in a group, a radio (RadioMark) showing `is_checked()`; a tap runs `act` (a toggle,
    or the radio's choice)."""

    def __init__(
        self,
        button: Gtk.CheckButton,
        is_checked: Callable[[], bool],
        act: Callable[[], None],
        group: RadioGroup | None = None,
    ) -> None:
        self.button = button
        self._is_checked = is_checked
        self._act = act
        self._group = group
        self._updating = False
        if group is not None:
            group.join(self)
        button.connect("toggled", self._on_toggled)
        self.refresh()

    def refresh(self) -> None:
        checked = self._is_checked()
        if self.button.get_active() != checked:
            self._updating = True
            try:
                self.button.set_active(checked)
            finally:
                self._updating = False

    def _on_toggled(self, button: Gtk.CheckButton) -> None:
        if self._updating:
            return
        active = button.get_active()
        if self._group is not None and not active:
            return  # a radio left for another one: that one runs the choice
        if active != self._is_checked():
            self._act()
        if self._group is not None:
            self._group.refresh()
        else:
            self.refresh()


def check_button(name: str | None = None, text: str = "") -> Gtk.CheckButton:
    button = Gtk.CheckButton(label=text) if text else Gtk.CheckButton()
    button.add_css_class("at-body")
    button.set_halign(Gtk.Align.START)
    if name:
        button.set_name(name)
    return button


class OptionRow:
    """RadioRow: a radio (or a check box) with its text and an optional detail line under it, middle-truncated. The
    test engine reads the detail as `detail` (RadioRow.Detail: the folder "Always this folder" pins); `isChecked` is
    the check button's own."""

    def __init__(self, name: str | None = None) -> None:
        self._text = label("", "at-body")
        self._detail = label("", "at-caption", ellipsize=Pango.EllipsizeMode.MIDDLE)
        self.button = check_button(name)
        self.button.set_child(vbox(0, self._text, self._detail))
        self.show("")

    def show(self, text: str, detail: str = "") -> None:
        self._text.set_label(text)
        self._detail.set_label(detail)
        self._detail.set_visible(bool(detail))
        tag_state(self.button, lambda: {"detail": detail})


type TextBox = Gtk.Entry | Gtk.PasswordEntry


def _as_is(text: str) -> str:
    return text


class TextField:
    """A text box bound two ways (C#: Entry Text="{Binding …}"): typing calls `put`; a change from the view model
    rewrites the box only when it shows something else (`normalize`d alike), so the caret stays while typing."""

    def __init__(
        self,
        entry: TextBox,
        get: Callable[[], str],
        put: Callable[[str], None],
        normalize: Callable[[str], str] = _as_is,
    ) -> None:
        self.entry = entry
        self._get = get
        self._put = put
        self._normalize = normalize
        self._updating = False
        entry.connect("changed", self._on_changed)
        self.refresh()

    def refresh(self) -> None:
        value = self._get()
        if self._normalize(self.entry.get_text()) != self._normalize(value):
            self._updating = True
            try:
                self.entry.set_text(value)
            finally:
                self._updating = False

    def _on_changed(self, entry: TextBox) -> None:
        if not self._updating:
            self._put(entry.get_text())


def text_box(name: str | None = None, max_length: int = 0) -> Gtk.Entry:
    """Field: a one-line text box in the control fill (`max_length` 0: no limit)."""
    entry = Gtk.Entry(max_length=max_length)
    entry.add_css_class("at-field")
    entry.set_hexpand(True)
    if name:
        entry.set_name(name)
    return entry


def on_activate(entry: TextBox, action: Callable[[], None]) -> None:
    """ReturnCommand: Enter in the box runs `action`."""

    def activated(_entry: TextBox) -> None:
        action()

    entry.connect("activate", activated)


def clearable(entry: Gtk.Entry) -> Gtk.Entry:
    """ClearButtonVisibility=WhileEditing: a clear icon at the end while the box holds text."""

    def show_icon(box: Gtk.Entry) -> None:
        box.set_icon_from_icon_name(Gtk.EntryIconPosition.SECONDARY, "edit-clear-symbolic" if box.get_text() else None)

    def clear(box: Gtk.Entry, _position: Gtk.EntryIconPosition) -> None:
        box.set_text("")

    entry.connect("changed", show_icon)
    entry.connect("icon-release", clear)
    return entry


def focus_soon(entry: TextBox, select_all: bool = True) -> None:
    """FocusOnShowBehavior: the caret goes in once the box is in its window (a box not yet shown takes no focus)."""

    def focus() -> bool:
        if not select_all and isinstance(entry, Gtk.Entry):
            entry.grab_focus_without_selecting()
        else:
            entry.grab_focus()
        return False

    GLib.idle_add(focus)


def on_every_tap(widget: Gtk.Widget, handler: Callable[[], None]) -> None:
    """A tap gesture that reports every release, the second of a double click too (DoubleTap tells them apart)."""
    gesture = Gtk.GestureClick()
    gesture.set_button(1)

    def released(_gesture: Gtk.GestureClick, _presses: int, _x: float, _y: float) -> None:
        handler()

    gesture.connect("released", released)
    widget.add_controller(gesture)


class DoubleTap:
    """A second tap (NumberOfTapsRequired="2") on the same row within the double-click time, also across a rebuild of
    the rows (the first tap selects the row, which rebuilds them); the taps come from `on_every_tap`."""

    def __init__(self) -> None:
        self._key: object = None
        self._at = 0
        self._double_at = 0

    def is_double(self, key: object) -> bool:
        now = GLib.get_monotonic_time()
        window = _double_click_ms() * 1000
        if key == self._key and now - self._at <= window:
            self._key, self._at, self._double_at = None, 0, now
            return True
        # A tap right after a double click is that click's own last press (or a triple click's), not a new first tap.
        if now - self._double_at > window:
            self._key, self._at = key, now
        return False


def _double_click_ms() -> int:
    settings = Gtk.Settings.get_default()
    return settings.props.gtk_double_click_time if settings is not None else _DEFAULT_DOUBLE_CLICK_MS
