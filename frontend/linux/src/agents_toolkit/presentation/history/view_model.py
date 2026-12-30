"""The session search panel (UI/Components/History/ViewModels/SessionSearchViewModel.cs).

A query, a tab per project folder (pinned ones first, hidden ones left out) and the matching finished sessions in pages
(history.session_search). The sessions are read once when the panel opens; typing, switching tabs and turning pages
only filter them.

A view reads (and watches by these names): `t`, `query` (two-way), `tabs`, `results`, `pages`, `has_pages`,
`can_go_to_previous_page`, `can_go_to_next_page`, `range_text`, `is_loading`, `has_no_results`, `error`, `has_error`.
Its controls call `previous_page()`, `next_page()`, `close()` (the back button), a tab's `select(folder)` /
`menu(folder)` and a page number's `go(page)`. Events: `tab_menu_requested` (a folder), `page_changed` (scroll the
results back to the top), `folders_read`.
"""

from __future__ import annotations

from collections.abc import Callable, Sequence
from datetime import UTC, datetime

from agents_toolkit.domain import history, pinned
from agents_toolkit.domain.text import distinct_ignore_case
from agents_toolkit.events import Event, Signal
from agents_toolkit.presentation.card import card_rows, recent_places
from agents_toolkit.presentation.card.bindable import Bindable
from agents_toolkit.presentation.card.items import RowCommands
from agents_toolkit.presentation.card.recent_places import RecentPlaces
from agents_toolkit.presentation.history import pager, session_search
from agents_toolkit.presentation.history.items import PagerItem, RecentItem, SearchTabItem
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import AccountsState, HistoryFolders, PinnedSession, RecentSession

PAGE_SIZE = 30
"""Rows a page lists."""

_GAP = "…"


class SessionSearchViewModel(Bindable):
    def __init__(self, rows: RowCommands, texts: Texts, close: Callable[[], None]) -> None:
        super().__init__()
        self._rows = rows
        self._close = close
        self._t = texts
        self._accounts: AccountsState | None = None
        self._error: str | None = None
        self._folder: str | None = None
        self._folders: tuple[str, ...] = ()
        self._history: HistoryFolders = history.NONE
        self._is_loading = False
        self._now = datetime.min.replace(tzinfo=UTC)
        self._page = 0
        self._page_count = 1
        self._pages: tuple[PagerItem, ...] = ()
        self._pins: tuple[PinnedSession, ...] = pinned.NONE
        self._places: RecentPlaces = recent_places.NONE
        self._query = ""
        self._range_text = ""
        self._results: tuple[RecentItem, ...] = ()
        self._sessions: tuple[RecentSession, ...] = ()
        self._show_agent = False
        self._tabs: tuple[SearchTabItem, ...] = ()
        self.tab_menu_requested = Event[str]()
        """A right click on a folder's tab: its menu (pin or unpin, hide, the history settings)."""
        self.page_changed = Signal()
        """Another page is shown: the view scrolls the results back to the top."""
        self.folders_read = Signal()
        """Folders read for the first time (the settings' history page lists them)."""

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def query(self) -> str:
        """Filters on every change, from the first page; the terms are matched as the user types."""
        return self._query

    @query.setter
    def query(self, value: str) -> None:
        if self._set("query", value):
            self._page = 0
            self._update()

    @property
    def tabs(self) -> tuple[SearchTabItem, ...]:
        return self._tabs

    @property
    def results(self) -> tuple[RecentItem, ...]:
        return self._results

    @property
    def pages(self) -> tuple[PagerItem, ...]:
        """The page numbers under the results (gaps as "…"); empty with one page."""
        return self._pages

    @property
    def has_pages(self) -> bool:
        return len(self._pages) > 1

    @property
    def can_go_to_previous_page(self) -> bool:
        return self._page > 0

    @property
    def can_go_to_next_page(self) -> bool:
        return self._page < self._page_count - 1

    @property
    def range_text(self) -> str:
        """ "31–60 of 245" under the results; empty without results."""
        return self._range_text

    @property
    def is_loading(self) -> bool:
        return self._is_loading

    @property
    def has_no_results(self) -> bool:
        return not self._is_loading and self._error is None and not self._results

    @property
    def error(self) -> str | None:
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def folders(self) -> tuple[str, ...]:
        """Every project folder of the sessions read, newest first (the settings list them to pin or hide)."""
        return self._folders

    def select_tab(self, folder: str | None) -> None:
        """A tab: its folder's sessions (None: every folder), from the first page."""
        self._folder = folder
        self._page = 0
        self._update()

    def previous_page(self) -> None:
        self.go_to_page(self._page - 1)

    def next_page(self) -> None:
        self.go_to_page(self._page + 1)

    def go_to_page(self, page: int) -> None:
        """A page number under the results (a pager item's `go`)."""
        if page < 0 or page >= self._page_count or page == self._page:
            return
        self._page = page
        self._update()
        self.page_changed.emit()

    def close(self) -> None:
        """The back button."""
        self._close()

    def is_pinned(self, folder: str) -> bool:
        """Whether a folder is pinned now (the tab menu offers pin or unpin)."""
        return history.is_pinned(self._history, folder)

    def begin(self, texts: Texts) -> None:
        """Starts over: an empty query on every folder, the first page, while the sessions are read."""
        self._set("t", texts)
        self._sessions = ()
        self._folder = None
        self._page = 0
        self._query = ""
        self.changed("query")
        self._set_error(None)
        self._set_loading(True)
        self._update()

    def load(self, sessions: Sequence[RecentSession], texts: Texts, now: datetime, show_agent: bool) -> None:
        self._set("t", texts)
        self._sessions = tuple(sessions)
        self._now = now
        self._show_agent = show_agent
        self._set_loading(False)
        self._folders = tuple(distinct_ignore_case([history.key(session.cwd) for session in sessions]))
        self.folders_read.emit()
        self._update()

    def fail(self, error: str) -> None:
        self._set_loading(False)
        self._set_error(error)

    def apply_config(self, folders: HistoryFolders, pins: tuple[PinnedSession, ...], accounts: AccountsState) -> None:
        """The pinned and hidden folders, the pinned sessions and the subscriptions (tips name them) changed: the tabs
        and rows follow."""
        if history.equals(folders, self._history) and pins == self._pins and accounts is self._accounts:
            return
        self._history = folders
        self._pins = pins
        self._accounts = accounts
        self._update()

    def apply_places(self, places: RecentPlaces) -> None:
        """The servers and folder mappings changed: a server's rows name it and resume in the local folder."""
        if places == self._places:
            return
        self._places = places
        self._update()

    def _open_tab_menu(self, folder: str | None) -> None:
        if folder is not None:
            self.tab_menu_requested.emit(folder)

    def _set_loading(self, value: bool) -> None:
        if self._set("is_loading", value):
            self.changed("has_no_results")

    def _set_error(self, value: str | None) -> None:
        if self._set("error", value):
            self.changed("has_error", "has_no_results")

    def _update(self) -> None:
        view = session_search.view(
            self._sessions, self._query, self._folder, PAGE_SIZE, self._t.search_all, self._page, self._history
        )
        self._page = view.page
        self._page_count = view.page_count
        tabs = (
            ()
            if self._is_loading
            else tuple(
                SearchTabItem(
                    tab.folder,
                    tab.label,
                    str(tab.count),
                    tab.is_selected,
                    tab.is_pinned,
                    self.select_tab,
                    self._open_tab_menu,
                )
                for tab in view.tabs
            )
        )
        self._set("tabs", tabs)
        results = tuple(
            RecentItem(
                card_rows.recent(
                    session,
                    self._t,
                    self._now,
                    self._show_agent,
                    pinned.contains(self._pins, session.session_id, session.machine_id),
                    self._accounts,
                    self._places,
                ),
                self._rows,
                self._t,
                in_history=True,
            )
            for session in view.results
        )
        if self._set("results", results):
            self.changed("has_no_results")
        if self._set("pages", self._pager(view.page, view.page_count)):
            self.changed("has_pages")
        first = view.page * PAGE_SIZE
        range_text = (
            ""
            if view.total == 0 or self._is_loading
            else self._t.search_range_text(first + 1, first + len(view.results), view.total)
        )
        self._set("range_text", range_text)
        self.changed("can_go_to_previous_page", "can_go_to_next_page")

    def _pager(self, page: int, page_count: int) -> tuple[PagerItem, ...]:
        if page_count <= 1:
            return ()
        return tuple(
            PagerItem(number, str(number + 1), number == page, False, self.go_to_page)
            if number is not None
            else PagerItem(-1, _GAP, False, True, self.go_to_page)
            for number in pager.pages(page, page_count)
        )
