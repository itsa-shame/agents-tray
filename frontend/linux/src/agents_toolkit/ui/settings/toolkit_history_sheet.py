"""The toolkit's history in a sheet (ToolkitHistorySheet; the Windows client's
Components/Toolkit/ToolkitHistorySheet.xaml) and Clear history… (ToolkitClearSheet): the changes on the left, newest
first, with Older changes under them; on the right the chosen change's entries, Restore this version and Only this
entry, the chosen entry's diff, and what an undo puts back and leaves. The sheet's action is Undo this change."""

from __future__ import annotations

from collections.abc import Callable, Sequence
from dataclasses import replace

from gi.repository import Gtk

from agents_toolkit.presentation.text_toolkit_history import ToolkitDiffRow
from agents_toolkit.presentation.toolkit.clear_sheet import ToolkitClearSheet
from agents_toolkit.presentation.toolkit.history_rows import ToolkitEntryRow, ToolkitHistoryRow
from agents_toolkit.presentation.toolkit.history_sheet import ToolkitHistorySheet
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind
from agents_toolkit.ui.machines.form import mono
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.settings.controls import Binder
from agents_toolkit.ui.settings.layout import EDITOR_MARGIN, caption, form_button, spaced, toggle_class
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

_LIST_WIDTH = 210
_ROW_SPACING = 2
_ACTIONS_SPACING = 8
_PANES_SPACING = 8
_ENTRIES_MAX_HEIGHT = 132
"""A change of many entries (the history's start) scrolls past this; the diff keeps the rest of the height."""


def _restyle[R](
    box: Gtk.Box, shown: Sequence[R], rows: Sequence[R], unselected: Callable[[R], R], selected: Callable[[R], bool]
) -> bool:
    """Rows that differ from the shown ones only in which is chosen: the chosen look moves over the same buttons (a
    rebuilt list loses the pointer's hover, and the row under it flashes). False when the list is built again."""
    if [unselected(row) for row in rows] != [unselected(row) for row in shown]:
        return False
    child = box.get_first_child()
    for row in rows:
        if child is None:
            return False
        toggle_class(child, "at-selected", selected(row))
        tag_model(child, row)
        child = child.get_next_sibling()
    return True


def _record_unselected(row: ToolkitHistoryRow) -> ToolkitHistoryRow:
    return replace(row, is_selected=False)


def _record_selected(row: ToolkitHistoryRow) -> bool:
    return row.is_selected


def _entry_unselected(row: ToolkitEntryRow) -> ToolkitEntryRow:
    return replace(row, is_selected=False)


def _entry_selected(row: ToolkitEntryRow) -> bool:
    return row.is_selected


def history_row_button(row: ToolkitHistoryRow, choose: Callable[[], None]) -> Gtk.Widget:
    """A change in a list of the history: when, what made it, the entries; the chosen one filled."""
    texts = vbox(
        0,
        label(row.when, "at-caption", "at-tertiary"),
        label(row.title, "at-body", wrap=True),
        *([label(row.entries, "at-caption")] if row.entries else []),
    )
    button = Gtk.Button(child=texts, has_frame=False)
    button.add_css_class("at-row")
    toggle_class(button, "at-selected", row.is_selected)
    button.set_name(row.id)

    def clicked(_button: Gtk.Button) -> None:
        choose()

    button.connect("clicked", clicked)
    return tag_model(button, row)


class ToolkitHistorySheetView:
    def __init__(self, sheet: ToolkitHistorySheet, binder: Binder) -> None:
        self._sheet = sheet
        install_styles()
        t = sheet.t
        self._help = caption(EDITOR_MARGIN)
        self._help.set_label(t.toolkit_history_help)
        self._filter = label("", "at-body", "at-strong", name="toolkit-history-filter")
        self._widen = form_button(ButtonKind.STANDARD, lambda: sheet.narrow(None), "toolkit-history-widen")
        self._widen.set_text(t.toolkit_history_all_entries)
        self._filter_row = hbox(_ACTIONS_SPACING, self._filter, self._widen)
        self._none = caption(EDITOR_MARGIN, name="toolkit-history-none")
        self._none.set_label(t.toolkit_history_empty)
        self._records = vbox(_ROW_SPACING)
        self._records.set_name("toolkit-history-records")
        self._more = form_button(ButtonKind.STANDARD, sheet.more, "toolkit-history-more")
        self._more.set_text(t.toolkit_history_more)
        records = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True)
        records.set_child(vbox(0, self._records, spaced(self._more, EDITOR_MARGIN)))
        records.set_size_request(_LIST_WIDTH, -1)
        self._select = caption(EDITOR_MARGIN, name="toolkit-history-select")
        self._select.set_label(t.toolkit_history_select)
        self._entries = vbox(_ROW_SPACING)
        self._entries.set_name("toolkit-change-entries")
        entries = Gtk.ScrolledWindow(
            hscrollbar_policy=Gtk.PolicyType.NEVER,
            propagate_natural_height=True,
            max_content_height=_ENTRIES_MAX_HEIGHT,
        )
        entries.set_child(self._entries)
        self._shown_records: tuple[ToolkitHistoryRow, ...] = ()
        self._shown_entries: tuple[ToolkitEntryRow, ...] = ()
        self._shown_lines: tuple[ToolkitDiffRow, ...] = ()
        self._restore = form_button(ButtonKind.STANDARD, sheet.restore, "toolkit-restore")
        self._restore.set_text(t.toolkit_history_restore)
        self._narrow = form_button(ButtonKind.STANDARD, self._narrow_entry, "toolkit-history-narrow")
        self._narrow.set_text(t.toolkit_history_only_entry)
        self._actions = hbox(_ACTIONS_SPACING, self._restore, self._narrow)
        self._lines = vbox(0)
        self._lines.set_name("toolkit-diff")
        diff = Gtk.ScrolledWindow(vexpand=True, hexpand=True)
        diff.set_child(spaced(self._lines, EDITOR_MARGIN))
        self._diff = Gtk.Frame(child=diff)
        self._undo = caption(EDITOR_MARGIN, name="toolkit-undo-text")
        change = vbox(6, self._select, entries, self._actions, self._diff, self._undo)
        change.set_hexpand(True)
        panes = hbox(_PANES_SPACING, Gtk.Frame(child=records), change)
        panes.set_vexpand(True)
        self._note = caption(EDITOR_MARGIN, name="toolkit-history-note")
        self._error = caption(EDITOR_MARGIN, "at-caution", name="toolkit-history-error")
        self.widget = vbox(0, self._help, self._filter_row, self._none, panes, self._note, self._error)
        binder.watch(sheet, ("records", "has_more", "shows_empty", "shows_select_hint"), self._show_records)
        binder.watch(sheet, ("has_filter", "filter_text"), self._show_filter)
        binder.watch(sheet, ("entries", "has_change", "can_restore", "can_narrow"), self._show_entries)
        binder.watch(sheet, "lines", self._show_lines)
        binder.watch(sheet, ("undo_text", "note", "error"), self._show_notes)

    def _narrow_entry(self) -> None:
        chosen = next((entry for entry in self._sheet.entries if entry.is_selected), None)
        if chosen is not None:
            self._sheet.narrow(chosen.key)

    def _show_records(self) -> None:
        sheet = self._sheet
        rows = sheet.records
        if not _restyle(self._records, self._shown_records, rows, _record_unselected, _record_selected):
            fill(self._records, [history_row_button(row, lambda row=row: sheet.choose(row.record_id)) for row in rows])
        self._shown_records = rows
        self._more.set_visible(sheet.has_more)
        self._none.set_visible(sheet.shows_empty)
        self._select.set_visible(sheet.shows_select_hint)

    def _show_filter(self) -> None:
        self._filter.set_label(self._sheet.filter_text)
        self._filter_row.set_visible(self._sheet.has_filter)

    def _show_entries(self) -> None:
        sheet = self._sheet
        rows = sheet.entries
        if not _restyle(self._entries, self._shown_entries, rows, _entry_unselected, _entry_selected):
            fill(self._entries, [self._entry(entry) for entry in rows])
        self._shown_entries = rows
        self._actions.set_visible(sheet.has_change)
        self._diff.set_visible(sheet.has_change)
        self._restore.set_sensitive(sheet.can_restore)
        self._narrow.set_visible(sheet.can_narrow)

    def _entry(self, entry: ToolkitEntryRow) -> Gtk.Widget:
        button = Gtk.Button(child=label(entry.title, "at-body"), has_frame=False)
        button.add_css_class("at-row")
        toggle_class(button, "at-selected", entry.is_selected)
        button.set_name(entry.id)

        def clicked(_button: Gtk.Button) -> None:
            self._sheet.choose_entry(entry.key)

        button.connect("clicked", clicked)
        return tag_model(button, entry)

    def _show_lines(self) -> None:
        lines = self._sheet.lines
        if lines != self._shown_lines:
            fill(self._lines, [self._line(line) for line in lines])
            self._shown_lines = lines

    @staticmethod
    def _line(line: ToolkitDiffRow) -> Gtk.Widget:
        text = mono(line.id)
        text.set_label(line.text)
        if line.is_added:
            text.add_css_class("at-success")
        elif line.is_removed:
            text.add_css_class("at-critical")
        elif not line.is_header:
            text.add_css_class("at-secondary")
        if line.is_header:
            text.add_css_class("at-strong")
        return text

    def _show_notes(self) -> None:
        sheet = self._sheet
        self._undo.set_label(sheet.undo_text)
        self._undo.set_visible(bool(sheet.undo_text))
        self._note.set_label(sheet.note or "")
        self._note.set_visible(sheet.note is not None)
        self._error.set_label(sheet.error or "")
        self._error.set_visible(sheet.error is not None)


class ToolkitClearSheetView:
    def __init__(self, sheet: ToolkitClearSheet, binder: Binder) -> None:
        self._sheet = sheet
        help_text = caption(EDITOR_MARGIN, name="toolkit-clear-help")
        help_text.set_label(sheet.t.toolkit_clear_help)
        self._error = caption(EDITOR_MARGIN, "at-caution", name="toolkit-clear-error")
        self._error.set_visible(False)
        self.widget = vbox(0, help_text, self._error)
        binder.watch(sheet, "error", self._show_error)

    def _show_error(self) -> None:
        self._error.set_label(self._sheet.error or "")
        self._error.set_visible(self._sheet.error is not None)
