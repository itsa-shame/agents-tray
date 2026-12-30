"""The session history (UI/Components/History/SearchView.xaml(.cs), HistoryPage.xaml(.cs)).

SearchView: a query field, a tab per project folder ("All" first, then the pinned folders with a pin, then the others,
each with its number of matches; a right click opens a folder tab's menu) and the matching finished sessions (a click
on a row resumes it, a pin on hover), in pages: the range ("31–60 of 245") and, with more than one page, the arrows
around the page numbers under them. "Reading sessions…", an error or "No matches" stand in for the rows. It is bound to
a SessionSearchViewModel by the names the view model documents; a list that changes is built again (a BindableLayout's
items), and another page scrolls the results back to their top (as SearchView.OnPageChanged).

HistoryPage: the search view in a window of its own (the controller puts it in a PanelWindow of WINDOW_SIZE), without
the header row (the window's title bar names and closes it), with its own tip layer and, over everything, its own menu
layer (C#'s ITipHost and IMenuHost).
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.events import Unsubscribe
from agents_toolkit.presentation.history.view_model import SessionSearchViewModel
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton, Glyph
from agents_toolkit.ui.history_rows import install_styles, pager_item_view, recent_row_view, tab_view
from agents_toolkit.ui.menu_layer import MenuLayer
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.tip_layer import TipLayer
from agents_toolkit.ui.widgets import fill, hbox, label, margins, vbox

WINDOW_SIZE = (720, 600)
"""HistoryPage.WindowSize: room for the folder tabs and long titles."""
CARD_PADDING = (16, 16, 16, 20)
QUERY_TOP = 12
TABS_TOP = 8
TAB_SPACING = 2
DIVIDER_MARGIN = 4
NOTE_MARGIN = 8
PAGER_TOP = 6
RANGE_LEFT = 10
SECTION_ACTION_SPACING = 4
HEADER_GLYPH_GAP = 10
_CLEAR_ICON = "edit-clear-symbolic"


class SearchView(Gtk.Box):
    def __init__(self, theme: Theme, view_model: SessionSearchViewModel, tips: TipLayer | None = None) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        install_styles()
        self._theme = theme
        self._model = view_model
        self._tips = tips
        self._unsubscribes: list[Unsubscribe] = []
        # The search's controls show its view model (SearchView's BindingContext); the rows their own items.
        tag_model(self, view_model)

        self._header_title = label("", "at-body", "at-strong")
        self._header_title.set_hexpand(True)
        self._close = CardButton(ButtonKind.ICON, icon=icons.CLOSE, on_click=view_model.close)
        search_glyph = Glyph(icons.SEARCH)
        search_glyph.add_css_class("at-caption")
        search_glyph.set_margin_end(HEADER_GLYPH_GAP)
        self._header = hbox(0, search_glyph, self._header_title, self._close)

        self._query = Gtk.Entry()
        self._query.add_css_class("at-field")
        self._query.set_name("history-search")
        self._query.set_margin_top(QUERY_TOP)
        self._query.connect("changed", self._on_query_typed)
        self._query.connect("icon-press", self._on_clear_pressed)

        self._tabs = hbox(TAB_SPACING)
        tabs_scroll = Gtk.ScrolledWindow()
        tabs_scroll.set_policy(Gtk.PolicyType.AUTOMATIC, Gtk.PolicyType.NEVER)
        tabs_scroll.set_child(self._tabs)
        tabs_scroll.set_margin_top(TABS_TOP)

        self._results_scroll = Gtk.ScrolledWindow()
        self._results_scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        self._results_scroll.set_vexpand(True)
        self._results_scroll.set_child(self._results_content())

        for part in (self._header, self._query, tabs_scroll, self._results_scroll, self._pager()):
            self.append(part)
        self._bind()

    def set_show_header(self, show: bool) -> None:
        """The title row with its close button; a window has its own title bar instead."""
        self._header.set_visible(show)

    def focus_query(self) -> None:
        """Puts the caret in the query field, so typing starts the search right away."""
        self._query.grab_focus()

    def unbind(self) -> None:
        """Stops following the view model (the view is going away)."""
        for unsubscribe in self._unsubscribes:
            unsubscribe()
        self._unsubscribes = []

    def _results_content(self) -> Gtk.Widget:
        divider = Gtk.Box()
        divider.add_css_class("at-divider")
        margins(divider, 0, DIVIDER_MARGIN, 0, DIVIDER_MARGIN)
        self._loading = _note(label("", "at-caption", "at-tertiary", name="history-loading"))
        self._error = _note(label("", "at-caption", "at-critical"))
        self._no_matches = _note(label("", "at-caption", "at-tertiary"))
        self._results = vbox(0)
        self._results.set_name("history-results")
        return vbox(0, divider, self._loading, self._error, self._no_matches, self._results)

    def _pager(self) -> Gtk.Widget:
        """The page's range and, with more than one page, the arrows around the page numbers."""
        self._range = label("", "at-caption", "at-tertiary")
        self._range.set_hexpand(True)
        self._range.set_valign(Gtk.Align.CENTER)
        self._range.set_margin_start(RANGE_LEFT)
        self._previous = CardButton(ButtonKind.ICON, icon=icons.CHEVRON_LEFT, on_click=self._model.previous_page)
        self._pages = hbox(SECTION_ACTION_SPACING)
        self._next = CardButton(ButtonKind.ICON, icon=icons.CHEVRON_RIGHT, on_click=self._model.next_page)
        self._pager_buttons = hbox(SECTION_ACTION_SPACING, self._previous, self._pages, self._next)
        pager = hbox(0, self._range, self._pager_buttons)
        pager.set_margin_top(PAGER_TOP)
        return pager

    def _bind(self) -> None:
        bindings: tuple[tuple[str, Callable[[], None]], ...] = (
            ("t", self._on_texts),
            ("query", self._on_query),
            ("tabs", self._on_tabs),
            ("results", self._on_results),
            ("pages", self._on_pages),
            ("has_pages", self._on_has_pages),
            ("can_go_to_previous_page", self._on_can_go),
            ("can_go_to_next_page", self._on_can_go),
            ("range_text", self._on_range),
            ("is_loading", self._on_loading),
            ("has_no_results", self._on_no_results),
            ("error", self._on_error),
            ("has_error", self._on_error),
        )
        for name, handler in bindings:
            self._unsubscribes.append(self._model.watch(name, handler))
            handler()
        self._unsubscribes.append(self._model.page_changed.connect(self._scroll_to_top))

    def _on_texts(self) -> None:
        t = self._model.t
        self._header_title.set_label(t.search_sessions)
        self._close.set_tooltip_text(t.back)
        self._query.set_placeholder_text(t.search_placeholder)
        self._loading.set_label(t.search_loading)
        self._no_matches.set_label(t.search_no_matches)
        self._previous.set_tooltip_text(t.previous_page)
        self._next.set_tooltip_text(t.next_page)

    def _on_query(self) -> None:
        query = self._model.query
        if self._query.get_text() != query:
            self._query.set_text(query)

    def _on_query_typed(self, entry: Gtk.Entry) -> None:
        text = entry.get_text()
        # The clear button while there is something to clear (ClearButtonVisibility).
        entry.set_icon_from_icon_name(Gtk.EntryIconPosition.SECONDARY, _CLEAR_ICON if text else None)
        if self._model.query != text:
            self._model.query = text

    def _on_clear_pressed(self, entry: Gtk.Entry, _position: Gtk.EntryIconPosition) -> None:
        entry.set_text("")

    def _on_tabs(self) -> None:
        fill(self._tabs, [tab_view(tab) for tab in self._model.tabs])

    def _on_results(self) -> None:
        fill(self._results, [recent_row_view(self._theme, item, self._tips) for item in self._model.results])

    def _on_pages(self) -> None:
        fill(self._pages, [pager_item_view(item) for item in self._model.pages])

    def _on_has_pages(self) -> None:
        self._pager_buttons.set_visible(self._model.has_pages)

    def _on_can_go(self) -> None:
        self._previous.set_sensitive(self._model.can_go_to_previous_page)
        self._next.set_sensitive(self._model.can_go_to_next_page)

    def _on_range(self) -> None:
        self._range.set_label(self._model.range_text)

    def _on_loading(self) -> None:
        self._loading.set_visible(self._model.is_loading)

    def _on_no_results(self) -> None:
        self._no_matches.set_visible(self._model.has_no_results)

    def _on_error(self) -> None:
        error = self._model.error
        self._error.set_label(error if error is not None else "")
        self._error.set_visible(self._model.has_error)

    def _scroll_to_top(self) -> None:
        """Another page starts at its top, not where the last one was scrolled to."""
        self._results_scroll.get_vadjustment().set_value(0)


def _note(widget: Gtk.Label) -> Gtk.Label:
    """A line in place of the rows ("Reading sessions…", an error, "No matches")."""
    margins(widget, NOTE_MARGIN, NOTE_MARGIN, 0, 0)
    return widget


class HistoryPage(Gtk.Overlay):
    """The history window's page: the search view, its tip layer and, over everything, its menu layer."""

    def __init__(self, theme: Theme, view_model: SessionSearchViewModel) -> None:
        super().__init__()
        self._tips = TipLayer(theme)
        self._menus = MenuLayer(theme)
        self._search = SearchView(theme, view_model, self._tips)
        self._search.set_show_header(False)
        self.set_child(self._search)
        margins(self, *CARD_PADDING)
        # Over the history: a session's tip; over everything, a folder tab's menu.
        self._tips.attach(self)
        self._menus.attach(self)
        self.connect("unrealize", self._on_unrealize)

    @property
    def menus(self) -> MenuLayer:
        """The layer a folder tab's menu is drawn on."""
        return self._menus

    @property
    def tips(self) -> TipLayer:
        """The layer session tips are drawn on."""
        return self._tips

    @property
    def search(self) -> SearchView:
        return self._search

    def focus_query(self) -> None:
        self._search.focus_query()

    def unbind(self) -> None:
        """Closes an open menu and stops following the view model; runs by itself when the window goes away."""
        self._menus.dismiss()
        self._search.unbind()

    def _on_unrealize(self, _page: Gtk.Widget) -> None:
        self.unbind()
