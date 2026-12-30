"""The memory browser's window content (docs/memory-browser/PLAN.md; the Windows client's
Components/Memory/MemoryBrowserView.xaml): on top the search with Refresh and the filters with the order; below on the
left the pages, each with when and by whom it was last written; on the right the chosen page (MemoryPageView)."""

from __future__ import annotations

from functools import cache

from gi.repository import Gdk, Gtk, Pango

from agents_toolkit.design import icons
from agents_toolkit.presentation.memory.browser_list import MemoryPageRow, MemorySort
from agents_toolkit.presentation.memory.browser_view_model import MemoryBrowserViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.machines.style import install_styles
from agents_toolkit.ui.memory_page_view import MemoryPageView
from agents_toolkit.ui.row_list import RowList
from agents_toolkit.ui.settings.controls import Binder, Check, Select, check_button, clearable
from agents_toolkit.ui.settings.layout import toggle_class
from agents_toolkit.ui.widgets import hbox, label, margins, vbox

WINDOW_SIZE = (1040, 700)
"""The list beside a page's text at a readable width."""

_PADDING = (16, 12, 16, 12)
_SPACING = 8
_PANES_SPACING = 12
_LIST_WIDTH = 360

_CSS = """
.at-row-list { background: none; }
.at-row-list > row { padding: 0; background: none; }
.at-row-list button.at-row, .at-memory-versions button.at-row { font-weight: normal; }
textview.at-markdown, textview.at-markdown > text { background: none; color: @at_text_primary; }
textview.at-editor, textview.at-editor > text { background: none; color: @at_text_primary; }
"""


@cache
def _styles(display: Gdk.Display) -> Gtk.CssProvider:
    provider = Gtk.CssProvider()
    provider.load_from_string(_CSS)
    Gtk.StyleContext.add_provider_for_display(display, provider, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION + 3)
    return provider


def framed(content: Gtk.Widget) -> Gtk.Widget:
    """The bordered box of a list or a text that scrolls inside it."""
    frame = vbox(0, content)
    frame.add_css_class("at-output")
    frame.set_overflow(Gtk.Overflow.HIDDEN)
    return frame


class MemoryBrowserView(Gtk.Box):
    def __init__(self, model: MemoryBrowserViewModel) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=_SPACING)
        install_styles()
        display = Gdk.Display.get_default()
        if display is not None:
            _styles(display)
        self._model = model
        self._binder = Binder()
        margins(self, *_PADDING)

        self._query = clearable(Gtk.Entry(hexpand=True))
        self._query.add_css_class("at-field")
        self._query.set_name("memory-browser-search")
        self._query.connect("changed", self._on_typed)
        self._refresh = CardButton(ButtonKind.STANDARD, on_click=model.refresh, name="memory-browser-refresh")
        self.append(hbox(_SPACING, self._query, self._refresh))

        self._project = Select(
            lambda: model.projects, lambda: model.filter.project, model.choose_project, name="memory-browser-project"
        )
        self._kind = Select(
            lambda: model.kinds, lambda: model.filter.kind, model.choose_kind, name="memory-browser-kind"
        )
        self._writer = Select(
            lambda: model.writers, lambda: model.filter.writer, model.choose_writer, name="memory-browser-writer"
        )
        self._sort = Select(lambda: model.sorts, lambda: model.sort, model.choose_sort, name="memory-browser-sort")
        self._direction = CardButton(
            ButtonKind.ICON, icon=icons.ARROW_DOWN, on_click=model.turn, name="memory-browser-direction"
        )
        choices = hbox(_SPACING, *(select.widget for select in self._selects()))
        choices.set_homogeneous(True)
        choices.set_hexpand(True)
        self.append(hbox(_SPACING, choices, self._direction))

        self._rows = RowList(self._row, "memory-browser-pages")
        scroll = Gtk.ScrolledWindow(hscrollbar_policy=Gtk.PolicyType.NEVER, vexpand=True, child=self._rows.widget)
        self._empty = label("", "at-caption", wrap=True, name="memory-browser-empty")
        margins(self._empty, 10, 8, 10, 8)
        self._empty.set_valign(Gtk.Align.START)
        listed = Gtk.Overlay(child=scroll)
        listed.add_overlay(self._empty)
        self._count = label("", "at-caption", "at-tertiary", name="memory-browser-count")
        self._error = label("", "at-caption", "at-caution", wrap=True, name="memory-browser-error")
        self._upkeep = Check(
            check_button("memory-browser-upkeep", model.t.memory_browser_upkeep),
            lambda: model.filter.upkeep,
            model.toggle_upkeep,
        )
        pages = vbox(4, framed(listed), self._upkeep.button, self._count, self._error)
        pages.set_size_request(_LIST_WIDTH, -1)
        self.page = MemoryPageView(model.open, self._binder)
        self.page.set_hexpand(True)
        panes = hbox(_PANES_SPACING, pages, self.page)
        panes.set_vexpand(True)
        self.append(panes)

        self._binder.watch(model, "t", self._show_texts)
        self._binder.watch(
            model, ("projects", "kinds", "writers", "sorts", "filter", "sort", "is_descending"), self._show_choices
        )
        self._binder.watch(model, "rows", self._show_rows)
        self._binder.watch(model, ("count_text", "empty_text", "error"), self._show_counts)

    def focus_query(self) -> None:
        """Puts the caret in the search field, so typing starts the search right away."""
        self._query.grab_focus()

    def release(self) -> None:
        """The window goes: the view model is followed no more."""
        self._binder.release()

    def _selects(self) -> tuple[Select[str] | Select[MemorySort], ...]:
        return (self._project, self._kind, self._writer, self._sort)

    def _on_typed(self, entry: Gtk.Entry) -> None:
        self._model.query = entry.get_text()

    def _show_texts(self) -> None:
        t = self._model.t
        self._query.set_placeholder_text(t.memory_browser_search)
        self._refresh.set_text(t.memory_browser_refresh)
        self._upkeep.button.set_label(t.memory_browser_upkeep)

    def _show_choices(self) -> None:
        for select in self._selects():
            select.refresh()
        self._upkeep.refresh()
        self._direction.set_icon(icons.ARROW_DOWN if self._model.is_descending else icons.ARROW_UP)
        self._direction.set_tooltip_text(self._model.direction_tip)

    def _show_rows(self) -> None:
        rows = self._model.rows
        if [row.selected(False) for row in rows] == [row.selected(False) for row in self._rows.rows]:
            self._rows.restyle(rows, _show_selection)
        else:
            self._rows.show(rows)

    def _show_counts(self) -> None:
        model = self._model
        self._count.set_label(model.count_text)
        self._empty.set_label(model.empty_text)
        self._empty.set_visible(bool(model.empty_text))
        self._error.set_label(model.error or "")
        self._error.set_visible(model.error is not None)

    def _row(self, row: MemoryPageRow) -> Gtk.Widget:
        lines = [label(row.title, "at-body"), label(row.place, "at-caption")]
        if row.snippet:
            snippet = label(row.snippet, "at-caption", wrap=True)
            snippet.set_lines(2)
            snippet.set_ellipsize(Pango.EllipsizeMode.END)
            lines.append(snippet)
        lines.append(label(row.written, "at-caption", "at-tertiary"))
        button = Gtk.Button(child=vbox(0, *lines), has_frame=False)
        button.add_css_class("at-row")
        button.set_name(row.id)
        _show_selection(button, row)

        def clicked(_button: Gtk.Button) -> None:
            self._model.choose(row.page)

        button.connect("clicked", clicked)
        return button


def _show_selection(button: Gtk.Widget, row: MemoryPageRow) -> None:
    toggle_class(button, "at-selected", row.is_selected)
    tag_model(button, row)
