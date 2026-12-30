"""A sheet over the settings window (docs/settings-sheets/PLAN.md, decision 1; the Windows client's
Common/Sheets/SheetFrame.xaml): an `Adw.Dialog` presented inside the settings window, which dims it. The card holds the
title, the path of steps (the current one strong, those behind ticked; a step that can be gone to is a button), the
step's page (sheet_bodies.py), the busy line, then Back on the left and Cancel / Close and the step's action on the
right. Esc closes it as Cancel does: the dialog asks the sheet, and the settings view takes the dialog away once the
sheet is gone. The grip in the card's corner makes it bigger, up to the window (a dialog has no edges to drag); the size
stays for that sheet until the app quits."""

from __future__ import annotations

from gi.repository import Adw, Graphene, Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.sheets.sheet_sizes import SheetSize, resized
from agents_toolkit.presentation.sheets.sheet_step import SheetStep
from agents_toolkit.presentation.sheets.sheet_view_model import FRAME, SheetViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, Glyph
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import caption, form_button
from agents_toolkit.ui.widgets import clear, hbox, label, margins, vbox

SHEET_WIDTH = 640
SHEET_HEIGHT = 488
_OPENING = SheetSize(SHEET_WIDTH, SHEET_HEIGHT)
_ROOM_MARGIN = 24
"""The space the window keeps around a dragged-out sheet."""
_GRIP_SIZE = 16
_GRIP_MARGIN = 3
_SIZES: dict[str, SheetSize] = {}
"""The size each sheet was dragged to, by its id, until the app quits."""
_PADDING = 20
_STEP_SPACING = 18
_STEP_PARTS_SPACING = 6
_BUTTON_SPACING = 8
_DONE_MARK = "✓"


class SheetFrame:
    def __init__(self, sheet: SheetViewModel, body: Gtk.Widget, binder: Binder) -> None:
        self._sheet = sheet
        self._title = label("", "at-body", "at-strong", wrap=True, name="sheet-title")
        self._steps = hbox(_STEP_SPACING)
        self._steps.set_name("sheet-steps")
        body.set_vexpand(True)
        self._spinner = Gtk.Spinner()
        self._busy_text = caption()
        self._busy = hbox(_BUTTON_SPACING, self._spinner, self._busy_text)
        self._busy.set_name("sheet-busy")
        self._back = form_button(ButtonKind.STANDARD, sheet.back, "sheet-back")
        self._close = form_button(ButtonKind.STANDARD, sheet.close, "sheet-close")
        self._primary = form_button(ButtonKind.ACCENT, sheet.primary, "sheet-next")
        gap = Gtk.Box()
        gap.set_hexpand(True)
        footer = hbox(_BUTTON_SPACING, self._back, gap, self._close, self._primary)
        card = vbox(_BUTTON_SPACING, self._title, self._steps, body, self._busy, footer)
        margins(card, _PADDING, _PADDING, _PADDING, _PADDING)
        card.set_name(sheet.card_id)
        self._grip = self._make_grip()
        self._drag_start = _OPENING
        self._drag_origin = Graphene.Point()
        content = Gtk.Overlay(child=card)
        content.add_overlay(self._grip)
        self._content = content
        size = _SIZES.get(sheet.id, _OPENING)
        self.dialog = Adw.Dialog()
        self.dialog.set_content_width(round(size.width))
        self.dialog.set_content_height(round(size.height))
        self.dialog.set_can_close(False)
        self.dialog.set_child(content)
        # Esc (and a click outside, where the dialog allows one): the sheet closes as Cancel would close it.
        self.dialog.connect("close-attempt", self._close_attempt)
        binder.watch(sheet, FRAME, self._show)

    @property
    def sheet(self) -> SheetViewModel:
        return self._sheet

    def _close_attempt(self, _dialog: Adw.Dialog) -> None:
        self._sheet.close()

    def present(self, parent: Gtk.Widget) -> None:
        self.dialog.present(parent)

    def dismiss(self) -> None:
        """The sheet is gone: the dialog goes without asking it again."""
        self.dialog.force_close()

    def _make_grip(self) -> Gtk.Widget:
        """The corner grip: the diagonal resize cursor over it; a drag sizes the dialog (_dragged)."""
        glyph = Glyph(icons.RESIZE_GRIP)
        glyph.add_css_class("at-tertiary")
        grip = Gtk.Box()
        grip.append(glyph)
        grip.set_size_request(_GRIP_SIZE, _GRIP_SIZE)
        grip.set_halign(Gtk.Align.END)
        grip.set_valign(Gtk.Align.END)
        margins(grip, 0, 0, _GRIP_MARGIN, _GRIP_MARGIN)
        grip.set_cursor_from_name("nwse-resize")
        grip.set_name("sheet-resize")
        drag = Gtk.GestureDrag()
        drag.connect("drag-begin", self._drag_began)
        drag.connect("drag-update", self._dragged)
        grip.add_controller(drag)
        return grip

    def _drag_began(self, _gesture: Gtk.GestureDrag, x: float, y: float) -> None:
        self._drag_start = SheetSize(self._content.get_width(), self._content.get_height())
        self._drag_origin = self._in_window(x, y)

    def _dragged(self, gesture: Gtk.GestureDrag, offset_x: float, offset_y: float) -> None:
        """The pointer is read in the window's coordinates: the grip itself moves as the dialog grows."""
        _, start_x, start_y = gesture.get_start_point()
        now = self._in_window(start_x + offset_x, start_y + offset_y)
        root = self._grip.get_root()
        if not isinstance(root, Gtk.Widget):
            return
        room = SheetSize(root.get_width() - 2 * _ROOM_MARGIN, root.get_height() - 2 * _ROOM_MARGIN)
        moved_x, moved_y = now.x - self._drag_origin.x, now.y - self._drag_origin.y
        size = resized(self._drag_start, moved_x, moved_y, _OPENING, room)
        _SIZES[self._sheet.id] = size
        self.dialog.set_content_width(round(size.width))
        self.dialog.set_content_height(round(size.height))

    def _in_window(self, x: float, y: float) -> Graphene.Point:
        """A point on the grip in the window's coordinates (as it is while the grip is in no window)."""
        point = Graphene.Point().init(x, y)
        root = self._grip.get_root()
        if not isinstance(root, Gtk.Widget):
            return point
        found, moved = self._grip.compute_point(root, point)
        return moved if found else point

    def _show(self) -> None:
        sheet = self._sheet
        self._title.set_label(sheet.title)
        self.dialog.set_title(sheet.title)
        self._show_steps(sheet.steps)
        self._back.set_visible(sheet.has_steps)
        self._back.set_text(sheet.t.back)
        self._back.set_sensitive(sheet.can_go_back)
        self._close.set_text(sheet.close_text)
        primary = sheet.primary_text
        self._primary.set_visible(primary is not None)
        self._primary.set_name(sheet.primary_id)
        self._primary.set_text(primary or "")
        self._primary.set_sensitive(sheet.can_primary)
        busy = sheet.busy_text
        self._busy.set_visible(busy is not None)
        self._spinner.set_spinning(busy is not None)
        self._busy_text.set_label(busy or "")

    def _show_steps(self, steps: tuple[SheetStep, ...]) -> None:
        clear(self._steps)
        self._steps.set_visible(len(steps) > 0)
        for step in steps:
            self._steps.append(self._step(step))

    def _step(self, step: SheetStep) -> Gtk.Widget:
        """The step's number (a tick once done) and name, the current one strong, those ahead dimmed."""
        number = label(_DONE_MARK if step.is_done else step.number, "at-caption", "at-tertiary")
        name = label(step.name, "at-body", *(("at-strong",) if step.is_current else ()))
        if step.is_ahead:
            name.add_css_class("at-secondary")
        parts = hbox(_STEP_PARTS_SPACING, number, name)
        if step.can_go:
            key = step.key

            def clicked(_button: Gtk.Button) -> None:
                self._sheet.go(key)

            button = Gtk.Button(child=parts)
            button.add_css_class("flat")
            button.connect("clicked", clicked)
            widget: Gtk.Widget = button
        else:
            widget = parts
        widget.set_name(step.id)
        return tag_model(widget, step)
