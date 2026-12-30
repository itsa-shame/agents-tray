"""The import of the agents' own notes in its sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Memory/MemoryImportSheet.xaml): Find shows what the import does, the reading and what it found nothing of;
Choose a filter and Select all over the check boxes (one per agent, project and type) in a list that fills the sheet,
with how many are ticked; Import the writing and what was written. The frame (sheet_frame.py) has the title, the path
and the buttons."""

from __future__ import annotations

from gi.repository import Gtk

from agents_toolkit.presentation.memory.import_sheet import ImportStep, MemoryImportSheet
from agents_toolkit.presentation.memory.import_view_model import MemoryImportRow
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind
from agents_toolkit.ui.settings.controls import Binder, Check, TextField, check_button, clearable, text_box
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, HELP_MARGIN, caption, form_button, spaced
from agents_toolkit.ui.widgets import fill, hbox, vbox

_TOOLS_SPACING = 8


class MemoryImportSheetView:
    def __init__(self, sheet: MemoryImportSheet, binder: Binder) -> None:
        self._sheet = sheet
        model = sheet.importer
        t = sheet.t
        self._row_binder = binder.child()
        self._help = caption(HELP_MARGIN, name="memory-import-help")
        self._help.set_label(t.memory_import_help)
        self._filter_box = clearable(text_box("memory-import-filter"))
        self._filter_box.set_placeholder_text(t.memory_import_filter)
        self._filter = TextField(self._filter_box, lambda: model.filter, model.set_filter)
        self._select_all = form_button(ButtonKind.STANDARD, model.select_all, "memory-import-select-all")
        self._filter_box.set_hexpand(True)
        self._tools = spaced(hbox(_TOOLS_SPACING, self._filter_box, self._select_all), EDITOR_MARGIN)
        self._rows = vbox(0)
        self._rows.set_name("memory-import-rows")
        self._no_match = caption(EDITOR_MARGIN, name="memory-import-no-match")
        self._no_match.set_label(t.memory_import_no_match)
        scroll = Gtk.ScrolledWindow(vexpand=True)
        scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        scroll.set_has_frame(True)
        scroll.set_child(vbox(0, self._rows, self._no_match))
        self._list = spaced(scroll, EDITOR_MARGIN)
        self._ticked = caption(EDITOR_MARGIN, name="memory-import-ticked")
        self._choose = vbox(0, self._tools, self._list, self._ticked)
        self._choose.set_vexpand(True)
        # At work: the folders are read in a moment, an import writes a note at a time and may take minutes.
        self._spinner = Gtk.Spinner()
        self._working_text = caption()
        self._working = spaced(hbox(_TOOLS_SPACING, self._spinner, self._working_text), EDITOR_MARGIN)
        self._working.set_name("memory-import-working")
        self._none = caption(EDITOR_MARGIN, name="memory-import-none")
        self._none.set_label(t.memory_import_none)
        self._error = caption(EDITOR_MARGIN, "at-caution", name="memory-import-error")
        self._done = caption(EDITOR_MARGIN, "at-accent-text", name="memory-import-done")
        self.widget = vbox(0, self._help, self._choose, self._working, self._none, self._error, self._done)
        self.widget.set_vexpand(True)
        self.widget.set_name("memory-import")
        binder.watch(model, "visible_rows", self._rebuild)
        binder.watch(model, "filter", self._filter.refresh)
        binder.watch(model, "working", self._show_working)
        binder.watch(
            model,
            ("has_rows", "show_none", "show_no_match", "can_select_all", "select_all_text", "ticked"),
            self._show_state,
        )
        binder.watch(model, ("error", "has_error", "done", "has_done"), self._show_lines)
        binder.watch(sheet, "step", self._show_step)

    def _show_step(self) -> None:
        step = self._sheet.step
        self._help.set_visible(step == ImportStep.FIND)
        self._choose.set_visible(step == ImportStep.CHOOSE)
        self._show_lines()

    def _show_state(self) -> None:
        model = self._sheet.importer
        self._none.set_visible(model.show_none)
        self._no_match.set_visible(model.show_no_match)
        self._select_all.set_sensitive(model.can_select_all)
        self._select_all.set_text(model.select_all_text)
        self._ticked.set_label(model.ticked)

    def _show_working(self) -> None:
        working = self._sheet.importer.working
        self._working_text.set_label(working or "")
        self._spinner.set_spinning(working is not None)
        self._working.set_visible(working is not None)

    def _show_lines(self) -> None:
        model = self._sheet.importer
        self._error.set_label(model.error or "")
        self._error.set_visible(model.has_error)
        self._done.set_label(model.done or "")
        self._done.set_visible(model.has_done and self._sheet.step == ImportStep.IMPORT)

    def _rebuild(self) -> None:
        self._row_binder.release()
        fill(self._rows, [self._row(row) for row in self._sheet.importer.visible_rows])

    def _row(self, row: MemoryImportRow) -> Gtk.Widget:
        button = check_button(row.id, row.text)
        check = Check(button, lambda: row.is_checked, row.toggle)
        self._row_binder.watch(row, "is_checked", check.refresh)
        return tag_model(button, row)
