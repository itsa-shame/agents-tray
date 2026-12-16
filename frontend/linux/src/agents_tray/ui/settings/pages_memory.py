"""Settings › Agents › Memory (docs/shared-memory/PLAN.md; the Windows client's Components/Memory/MemoryPage.xaml): the
help, the switch of the shared memory, what keeps its store from running (with Try again), the store's facts (its state
with the download's bar, its version, program, data folder with its size, its address while it runs) and, while it
runs, the import of the agents' own notes: Scan for built-in memories, a filter and Select all over a box of check
boxes (one per agent, project and type) that scrolls on its own, Import and what it did.
"""

from __future__ import annotations

from gi.repository import Gtk, Pango

from agents_tray.presentation.memory.import_view_model import MemoryImportRow, MemoryImportViewModel
from agents_tray.presentation.memory.memory_view_model import MemoryViewModel
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton
from agents_tray.ui.machines.form import unselect_on_blur
from agents_tray.ui.machines.style import install_styles, show_level
from agents_tray.ui.settings.controls import Binder, Check, TextField, check_button, clearable, text_box
from agents_tray.ui.settings.layout import (
    EDITOR_MARGIN,
    FORM_LABEL_SPACING,
    HELP_MARGIN,
    SECTION_MARGIN,
    caption,
    form_button,
    section_title,
    spaced,
)
from agents_tray.ui.widgets import fill, hbox, label, vbox

_FACT_ROW_SPACING = 4
_PROGRESS_WIDTH = 320


def _value(name: str) -> Gtk.Label:
    """A fact's value: selectable, a path cut in the middle."""
    widget = Gtk.Label(xalign=0.0, selectable=True)
    widget.add_css_class("at-body")
    widget.set_name(name)
    widget.set_ellipsize(Pango.EllipsizeMode.MIDDLE)
    widget.set_hexpand(True)
    unselect_on_blur(widget)
    return widget


class MemoryPage(Gtk.Box):
    def __init__(self, model: MemoryViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._model = model
        install_styles()
        self._title = section_title()
        self._help = caption(HELP_MARGIN)
        self._enable = check_button("memory-enable")
        self._enable_check = Check(self._enable, lambda: model.is_enabled, model.toggle)
        self._error = caption(EDITOR_MARGIN, "at-caution", name="memory-error")
        self._retry = spaced(CardButton(ButtonKind.TEXT, on_click=model.retry, name="memory-retry"), EDITOR_MARGIN)
        self._retry.set_halign(Gtk.Align.START)
        self._state = label("", "at-body", name="memory-state")
        self._progress = Gtk.ProgressBar()
        self._progress.set_name("memory-progress")
        self._progress.set_size_request(_PROGRESS_WIDTH, -1)
        self._progress.set_halign(Gtk.Align.START)
        self._version = label("", "at-body", name="memory-version")
        self._program = _value("memory-program")
        self._data = _value("memory-data")
        self._size = label("", "at-body", name="memory-size")
        self._address = _value("memory-address")
        self._labels = tuple(label("", "at-caption") for _ in range(6))
        self._facts = Gtk.Grid(column_spacing=FORM_LABEL_SPACING, row_spacing=_FACT_ROW_SPACING)
        self._facts.set_name("memory-facts")
        spaced(self._facts, SECTION_MARGIN)
        values = (self._state, self._progress, self._version, self._program, self._data, self._size, self._address)
        for index, value in enumerate(values):
            self._facts.attach(value, 1, index, 1, 1)
        # The bar sits under the state and has no label of its own.
        for index, caption_label in zip((0, 2, 3, 4, 5, 6), self._labels, strict=True):
            self._facts.attach(caption_label, 0, index, 1, 1)
        # Everything the store holds removed, after a question: it cannot be undone.
        self._clean = spaced(form_button(ButtonKind.STANDARD, model.clean, "memory-clean"), EDITOR_MARGIN)
        self._clean.set_halign(Gtk.Align.START)
        self._cleaned = caption(EDITOR_MARGIN, "at-accent-text", name="memory-cleaned")
        self._import = _ImportSection(model.importer, binder)
        for child in (
            self._title,
            self._help,
            self._enable,
            self._error,
            self._retry,
            self._facts,
            self._clean,
            self._cleaned,
            self._import.widget,
        ):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, ("is_enabled", "can_toggle"), self._show_switch)
        binder.watch(model, ("error", "has_error", "can_retry"), self._show_error)
        binder.watch(
            model,
            (
                "has_info",
                "state_text",
                "state_level",
                "is_downloading",
                "progress",
                "version_text",
                "program_text",
                "data_folder_text",
                "size_text",
                "address_text",
                "has_address",
                "show_import",
                "show_clean",
                "can_clean",
                "cleaned",
            ),
            self._show_facts,
        )

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.settings_memory)
        self._help.set_label(t.memory_help)
        self._enable.set_label(t.memory_enable)
        self._retry.set_text(t.memory_retry)
        self._clean.set_text(t.memory_clean)
        fields = (
            t.memory_state_field,
            t.memory_version_field,
            t.memory_program_field,
            t.memory_data_field,
            t.memory_size_field,
            t.memory_address_field,
        )
        for caption_label, text in zip(self._labels, fields, strict=True):
            caption_label.set_label(text)
        self._import.set_texts()

    def _show_switch(self) -> None:
        self._enable_check.refresh()
        self._enable.set_sensitive(self._model.can_toggle)

    def _show_error(self) -> None:
        model = self._model
        self._error.set_label(model.error or "")
        self._error.set_visible(model.has_error)
        self._retry.set_visible(model.can_retry)

    def _show_facts(self) -> None:
        model = self._model
        self._facts.set_visible(model.has_info)
        self._state.set_label(model.state_text)
        show_level(self._state, model.state_level)
        self._progress.set_visible(model.is_downloading)
        self._progress.set_fraction(model.progress)
        self._version.set_label(model.version_text)
        self._program.set_label(model.program_text)
        self._data.set_label(model.data_folder_text)
        self._size.set_label(model.size_text)
        self._address.set_label(model.address_text)
        self._address.set_visible(model.has_address)
        self._labels[5].set_visible(model.has_address)
        self._clean.set_visible(model.show_clean)
        self._clean.set_sensitive(model.can_clean)
        self._cleaned.set_label(model.cleaned or "")
        self._cleaned.set_visible(model.cleaned is not None)
        self._import.widget.set_visible(model.show_import)


_TOOLS_SPACING = 8
"""Between the filter and Select all."""

_LIST_HEIGHT = 200
"""The rows' box: about seven rows high."""


class _ImportSection:
    """The import of the agents' own notes: Scan for built-in memories, a check box per agent, project and type (none
    ticked) in a box that scrolls on its own, a filter and Select all above it, the lines that say nothing was found,
    what failed and what was written, and Import."""

    def __init__(self, model: MemoryImportViewModel, binder: Binder) -> None:
        self._model = model
        self._row_binder = binder.child()
        self._title = spaced(label("", "at-body", "at-strong"), SECTION_MARGIN)
        self._help = caption(HELP_MARGIN, name="memory-import-help")
        self._find = spaced(form_button(ButtonKind.STANDARD, model.find, "memory-import-find"), EDITOR_MARGIN)
        self._find.set_halign(Gtk.Align.START)
        # The rows: a filter and Select all above a box that scrolls on its own, so the page keeps its length.
        self._filter_box = clearable(text_box("memory-import-filter"))
        self._filter = TextField(self._filter_box, lambda: model.filter, model.set_filter)
        self._select_all = form_button(ButtonKind.STANDARD, model.select_all, "memory-import-select-all")
        self._tools = spaced(hbox(_TOOLS_SPACING, self._filter_box, self._select_all), EDITOR_MARGIN)
        self._rows = vbox(0)
        self._rows.set_name("memory-import-rows")
        self._no_match = caption(EDITOR_MARGIN, name="memory-import-no-match")
        scroll = Gtk.ScrolledWindow()
        scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        scroll.set_has_frame(True)
        scroll.set_min_content_height(_LIST_HEIGHT)
        scroll.set_max_content_height(_LIST_HEIGHT)
        scroll.set_child(vbox(0, self._rows, self._no_match))
        self._list = spaced(scroll, EDITOR_MARGIN)
        self._ticked = caption(EDITOR_MARGIN, name="memory-import-ticked")
        # At work: the folders are read in a moment, an import writes a note at a time and may take minutes.
        self._spinner = Gtk.Spinner()
        self._working_text = caption()
        self._working = spaced(hbox(_TOOLS_SPACING, self._spinner, self._working_text), EDITOR_MARGIN)
        self._working.set_name("memory-import-working")
        self._none = caption(EDITOR_MARGIN, name="memory-import-none")
        self._error = caption(EDITOR_MARGIN, "at-caution", name="memory-import-error")
        self._done = caption(EDITOR_MARGIN, "at-accent-text", name="memory-import-done")
        self._run = spaced(form_button(ButtonKind.ACCENT, model.run, "memory-import-run"), EDITOR_MARGIN)
        self._run.set_halign(Gtk.Align.START)
        self.widget = vbox(
            0,
            self._title,
            self._help,
            self._find,
            self._tools,
            self._list,
            self._ticked,
            self._working,
            self._none,
            self._error,
            self._done,
            self._run,
        )
        self.widget.set_name("memory-import")
        binder.watch(model, "visible_rows", self._rebuild)
        binder.watch(model, "filter", self._filter.refresh)
        binder.watch(model, "working", self._show_working)
        binder.watch(
            model,
            (
                "has_rows",
                "show_none",
                "show_no_match",
                "can_find",
                "can_import",
                "can_select_all",
                "select_all_text",
                "ticked",
            ),
            self._show_state,
        )
        binder.watch(model, ("error", "has_error", "done", "has_done"), self._show_lines)

    def set_texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.memory_import_title)
        self._help.set_label(t.memory_import_help)
        self._find.set_text(t.memory_import_find)
        self._none.set_label(t.memory_import_none)
        self._run.set_text(t.memory_import_run)
        self._filter_box.set_placeholder_text(t.memory_import_filter)
        self._no_match.set_label(t.memory_import_no_match)
        self._select_all.set_text(self._model.select_all_text)
        self._ticked.set_label(self._model.ticked)

    def _show_state(self) -> None:
        model = self._model
        self._none.set_visible(model.show_none)
        self._find.set_sensitive(model.can_find)
        self._run.set_visible(model.has_rows)
        self._run.set_sensitive(model.can_import)
        self._tools.set_visible(model.has_rows)
        self._list.set_visible(model.has_rows)
        self._no_match.set_visible(model.show_no_match)
        self._select_all.set_sensitive(model.can_select_all)
        self._select_all.set_text(model.select_all_text)
        self._ticked.set_visible(model.has_rows)
        self._ticked.set_label(model.ticked)

    def _show_working(self) -> None:
        working = self._model.working
        self._working_text.set_label(working or "")
        self._spinner.set_spinning(working is not None)
        self._working.set_visible(working is not None)

    def _show_lines(self) -> None:
        model = self._model
        self._error.set_label(model.error or "")
        self._error.set_visible(model.has_error)
        self._done.set_label(model.done or "")
        self._done.set_visible(model.has_done)

    def _rebuild(self) -> None:
        self._row_binder.release()
        fill(self._rows, [self._row(row) for row in self._model.visible_rows])

    def _row(self, row: MemoryImportRow) -> Gtk.Widget:
        button = check_button(row.id, row.text)
        check = Check(button, lambda: row.is_checked, row.toggle)
        self._row_binder.watch(row, "is_checked", check.refresh)
        return tag_model(button, row)
