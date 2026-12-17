"""A sheet over the settings window (docs/settings-sheets/PLAN.md, decision 1; the Windows client's
Common/Sheets/SheetFrame.xaml): an `Adw.Dialog` presented inside the settings window, which dims it. The card holds the
title, the path of steps (the current one strong, those behind ticked; a step that can be gone to is a button), the
step's page (sheet_bodies.py), the busy line, then Back on the left and Cancel / Close and the step's action on the
right. Esc closes it as Cancel does: the dialog asks the sheet, and the settings view takes the dialog away once the
sheet is gone."""

from __future__ import annotations

from gi.repository import Adw, Gtk

from agents_tray.presentation.sheets.sheet_step import SheetStep
from agents_tray.presentation.sheets.sheet_view_model import FRAME, SheetViewModel
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind
from agents_tray.ui.settings.controls import Binder
from agents_tray.ui.settings.layout import caption, form_button
from agents_tray.ui.widgets import clear, hbox, label, margins, vbox

SHEET_WIDTH = 640
SHEET_HEIGHT = 488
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
        self.dialog = Adw.Dialog()
        self.dialog.set_content_width(SHEET_WIDTH)
        self.dialog.set_content_height(SHEET_HEIGHT)
        self.dialog.set_can_close(False)
        self.dialog.set_child(card)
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
