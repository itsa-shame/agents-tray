"""Journals the windows and a person's input on the controls (Services/Recording/InputRecorder.cs).

Windows: opened the first time the app maps one, closed when it leaves the application (destroyed), whoever asked.
Input: a capture-phase legacy controller on each window sees every button release and key release before the
controls do, and takes nothing from them. A release becomes a click (or a toggle of a check button or switch) on the
nearest identified control under the pointer, journaled once the control has handled it; a key release in a text
field becomes a fill when its text changed. GTK has no event for a widget added to a window, so this is how input is
caught instead of hooking each control's own events. While the engine acts nothing is journaled here: the engine
writes the fuller entry itself (and its actions raise no input events anyway).
"""

from __future__ import annotations

import logging
import time
from collections.abc import Callable

from gi.repository import Gdk, GLib, Gtk

from agents_toolkit.testengine.element_props import element_props
from agents_toolkit.testengine.gtk.tree import TEXT_FIELDS, GtkTree, TextField, automation_id
from agents_toolkit.testengine.journal import HIDDEN_TEXT, ActionJournal, JournalEntry, JournalOrigin
from agents_toolkit.testengine.tree import path_of, window_name_of

_log = logging.getLogger(__name__)

_SECONDARY = 3
_DOUBLE_CLICK = 0.4
"""Seconds between two releases on one control that make a double click."""


class InputRecorder:
    def __init__(
        self, application: Gtk.Application, tree: GtkTree, journal: ActionJournal, acting: Callable[[], bool]
    ) -> None:
        self._application = application
        self._tree = tree
        self._journal = journal
        self._acting = acting
        self._watched: set[int] = set()
        self._opened: dict[int, str] = {}
        self._texts: dict[int, str] = {}
        self._last_click: tuple[int, float] | None = None

    def start(self) -> None:
        self._application.connect("window-added", self._on_window_added)
        self._application.connect("window-removed", self._on_window_removed)
        for window in self._application.get_windows():
            self._watch(window)

    def _on_window_added(self, _application: Gtk.Application, window: Gtk.Window) -> None:
        self._watch(window)

    def _on_window_removed(self, _application: Gtk.Application, window: Gtk.Window) -> None:
        key = id(window)
        self._watched.discard(key)
        name = self._opened.pop(key, None)
        if name is not None:
            self._journal.append(JournalEntry(origin=JournalOrigin.APP, kind="window", action="closed", window=name))

    def _watch(self, window: Gtk.Window) -> None:
        key = id(window)
        if key in self._watched:
            return
        self._watched.add(key)
        window.connect("map", self._on_mapped)
        if window.get_mapped():
            self._on_mapped(window)
        legacy = Gtk.EventControllerLegacy()
        legacy.set_propagation_phase(Gtk.PropagationPhase.CAPTURE)
        legacy.connect("event", self._on_event)
        window.add_controller(legacy)

    def _on_mapped(self, window: Gtk.Widget) -> None:
        key = id(window)
        if key in self._opened:
            return
        name = automation_id(window) or "window"
        self._opened[key] = name
        self._journal.append(JournalEntry(origin=JournalOrigin.APP, kind="window", action="opened", window=name))

    def _on_event(self, controller: Gtk.EventControllerLegacy, event: Gdk.Event | None) -> bool:
        try:
            window = controller.get_widget()
            # GTK hands the legacy controller no event for some synthetic input.
            if event is None:
                return Gdk.EVENT_PROPAGATE
            if isinstance(window, Gtk.Window) and not self._acting():
                if isinstance(event, Gdk.ButtonEvent) and event.get_event_type() == Gdk.EventType.BUTTON_RELEASE:
                    self._released(window, event)
                elif event.get_event_type() == Gdk.EventType.KEY_RELEASE:
                    self._typed(window)
        except Exception:
            _log.exception("test engine: could not journal a person's input")
        return Gdk.EVENT_PROPAGATE

    def _released(self, window: Gtk.Window, event: Gdk.ButtonEvent) -> None:
        found, x, y = event.get_position()
        if not found:
            return
        offset_x, offset_y = window.get_surface_transform()
        picked = window.pick(x - offset_x, y - offset_y, Gtk.PickFlags.DEFAULT)
        target = _identified(picked)
        if target is None:
            return
        now = time.monotonic()
        last = self._last_click
        taps = 2 if last is not None and last[0] == id(target) and now - last[1] <= _DOUBLE_CLICK else 1
        self._last_click = (id(target), now)
        button = "secondary" if event.get_button() == _SECONDARY else "primary"

        def journal() -> bool:
            if isinstance(target, Gtk.CheckButton | Gtk.Switch):
                self._write(target, "toggle", {"value": target.get_active()})
            else:
                self._write(target, "click", {"button": button, "taps": taps})
            return GLib.SOURCE_REMOVE

        # Once the control has handled the click, so `after` shows what it did.
        GLib.idle_add(journal)

    def _typed(self, window: Gtk.Window) -> None:
        field = _identified_field(window.get_focus())
        if field is None:
            return
        text = field.get_text()
        before = self._texts.get(id(field), "")
        if text == before:
            return
        self._texts[id(field)] = text
        if isinstance(field, Gtk.PasswordEntry):
            # Typed into a password box: journaled, its text never.
            self._write(field, "fill", {"text": HIDDEN_TEXT}, {"isEmpty": not before})
            return
        self._write(field, "fill", {"text": text}, {"text": before})

    def _write(
        self, widget: Gtk.Widget, action: str, args: dict[str, object], before: dict[str, object] | None = None
    ) -> None:
        self._journal.append(
            JournalEntry(
                origin=JournalOrigin.USER,
                kind="action",
                action=action,
                window=window_name_of(self._tree, widget),
                target=path_of(self._tree, widget),
                element_type=type(widget).__name__,
                args=args,
                before=before,
                after=element_props(self._tree, widget),
            )
        )


def _identified(widget: Gtk.Widget | None) -> Gtk.Widget | None:
    """A click on an unnamed part (a button's label) belongs to the nearest identified control above it."""
    current = widget
    while current is not None and not isinstance(current, Gtk.Window):
        if automation_id(current) is not None:
            return current
        current = current.get_parent()
    return None


def _identified_field(widget: Gtk.Widget | None) -> TextField | None:
    """The identified text field the focus is in (an entry's inner text widget belongs to the entry)."""
    current = widget
    while current is not None and not isinstance(current, Gtk.Window):
        if isinstance(current, TEXT_FIELDS) and automation_id(current) is not None:
            return current
        current = current.get_parent()
    return None
