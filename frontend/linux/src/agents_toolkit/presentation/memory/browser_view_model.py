"""The memory browser's window (docs/memory-browser/PLAN.md; the Windows client's
Components/Memory/ViewModels/MemoryBrowserViewModel.cs): every page of the shared memory with who added and last changed
it and when; a search in the pages' titles and texts, filters by project, kind and writer, an order; the chosen page
(`open`). The list is read when the window opens or gets the focus and on Refresh; the search is the backend's, the
filters and the order work on what was read."""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Awaitable, Callable, Iterable
from dataclasses import replace

from agents_toolkit.presentation.memory.browser_actions import MemoryBrowserActions
from agents_toolkit.presentation.memory.browser_list import (
    MemoryFilter,
    MemoryPageRow,
    MemorySort,
    is_same_page,
    is_upkeep,
    page_row,
    starts_descending,
    view,
)
from agents_toolkit.presentation.memory.page_view_model import MemoryPageViewModel
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import MemoryPageInfo, MemoryWriter
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

TYPING_PAUSE = 0.25
"""How long after the last key the search starts, in seconds."""

_CHOICES = ("projects", "kinds", "writers", "sorts", "filter", "sort", "is_descending", "direction_tip")
_COUNTS = ("count_text", "empty_text", "error")


async def _typing_pause() -> None:
    await asyncio.sleep(TYPING_PAUSE)


class MemoryBrowserViewModel(NotifyingModel):
    def __init__(
        self, actions: MemoryBrowserActions, texts: Texts, pause: Callable[[], Awaitable[None]] = _typing_pause
    ) -> None:
        super().__init__()
        self._actions = actions
        self._t = texts
        self._pause = pause
        self._pages: tuple[MemoryPageInfo, ...] = ()
        self._rows: tuple[MemoryPageRow, ...] = ()
        self._query = ""
        self._filter = MemoryFilter()
        self._sort = MemorySort.CHANGED
        self._descending = starts_descending(MemorySort.CHANGED)
        self._read = False
        self._total = 0
        self._upkeep = 0
        self._error: str | None = None
        self._ticket = 0
        self.open = MemoryPageViewModel(actions, texts)
        self.open.saved.connect(self._on_saved)

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def query(self) -> str:
        """The search's words; the list follows a moment after the last key."""
        return self._query

    @query.setter
    def query(self, value: str) -> None:
        if value != self._query:
            self._query = value
            self.changed("query")
            start(self._search_async(value), _log, "memory: searching")

    @property
    def rows(self) -> tuple[MemoryPageRow, ...]:
        return self._rows

    @property
    def _listed(self) -> tuple[MemoryPageInfo, ...]:
        """What the boxes' options come from: the store's own reports only while they are shown."""
        return self._pages if self._filter.upkeep else tuple(page for page in self._pages if not is_upkeep(page))

    @property
    def projects(self) -> tuple[SelectOption[str], ...]:
        names = (page.project for page in self._listed)
        return _options(self._t.memory_browser_all_projects, names, self._filter.project, self._t.memory_project)

    @property
    def kinds(self) -> tuple[SelectOption[str], ...]:
        kinds = (page.kind for page in self._listed)
        return _options(self._t.memory_browser_all_kinds, kinds, self._filter.kind, self._t.memory_kind)

    @property
    def writers(self) -> tuple[SelectOption[str], ...]:
        writers = {writer for page in self._listed for writer in (page.added_by, page.changed_by)}
        names = (self._actions.memory_writer_name(writer) for writer in writers)
        return _options(self._t.memory_browser_all_writers, names, self._filter.writer, str)

    @property
    def sorts(self) -> tuple[SelectOption[MemorySort], ...]:
        t = self._t
        return (
            SelectOption(MemorySort.CHANGED, t.memory_sort_changed),
            SelectOption(MemorySort.ADDED, t.memory_sort_added),
            SelectOption(MemorySort.TITLE, t.memory_sort_title),
            SelectOption(MemorySort.PROJECT, t.memory_sort_project),
            SelectOption(MemorySort.WRITER, t.memory_sort_writer),
        )

    @property
    def filter(self) -> MemoryFilter:
        return self._filter

    @property
    def sort(self) -> MemorySort:
        return self._sort

    @property
    def is_descending(self) -> bool:
        """The largest first: the newest, or Z to A."""
        return self._descending

    @property
    def direction_tip(self) -> str:
        """What a click on the direction's button would do."""
        return self._t.memory_browser_ascending if self._descending else self._t.memory_browser_descending

    @property
    def count_text(self) -> str:
        """ "12 of 412 pages"; the store's own reports count only while they are shown."""
        total = self._total if self._filter.upkeep else self._total - self._upkeep
        return self._t.format_with(self._t.memory_browser_count, len(self._rows), total) if self._read else ""

    @property
    def empty_text(self) -> str:
        """Read, and nothing to list: the memory is empty, or nothing matches; empty otherwise."""
        if not self._read or self._rows or self._error is not None:
            return ""
        if self._total == 0 and not self._query:
            return self._t.memory_browser_empty
        return self._t.memory_browser_no_match

    @property
    def error(self) -> str | None:
        return self._error

    def refresh(self) -> None:
        start(self.read_async(), _log, "memory: reading the pages")

    async def read_async(self) -> None:
        """The pages for the present query read again; of several readings under way the last one's answer shows."""
        self._ticket += 1
        ticket = self._ticket
        query = self._query.strip()
        try:
            pages = await self._actions.memory_pages(query)
        except BackendError as error:
            if ticket == self._ticket:
                self._error = f"{self._t.action_error}: {error.message}"
                self.changed(*_COUNTS)
            return
        if ticket == self._ticket:
            self._show(pages, len(query) > 0)

    def show_texts(self, texts: Texts) -> None:
        """The language, a subscription's or a server's name changed."""
        self._set("t", texts)
        self.open.show_texts(texts)
        self.changed(*_CHOICES)
        self._show_rows()

    def choose_project(self, project: str) -> None:
        self._narrow(replace(self._filter, project=project))

    def choose_kind(self, kind: str) -> None:
        self._narrow(replace(self._filter, kind=kind))

    def choose_writer(self, writer: str) -> None:
        self._narrow(replace(self._filter, writer=writer))

    def toggle_upkeep(self) -> None:
        """Lists the store's own reports, or leaves them out again."""
        self._narrow(replace(self._filter, upkeep=not self._filter.upkeep))

    def choose_sort(self, sort: MemorySort) -> None:
        self._order(sort, starts_descending(sort))

    def turn(self) -> None:
        """The other direction."""
        self._order(self._sort, not self._descending)

    def choose(self, page: MemoryPageInfo) -> None:
        start(self.choose_async(page), _log, "memory: opening a page")

    async def choose_async(self, page: MemoryPageInfo) -> None:
        if not await self.may_leave():
            return
        self._mark(page)
        await self.open.show_async(page)

    async def may_leave(self) -> bool:
        """Whether the open page may be left: nothing is being edited, or the user lets the edit go."""
        return not self.open.has_changes or await self._actions.drop_memory_edit()

    async def show_saved_async(self) -> None:
        """After a save: the list again, and the page with its new version, also when the search leaves it out now."""
        await self.read_async()
        saved = self.open.page
        if saved is None or any(is_same_page(row.page, saved) for row in self._rows):
            return
        try:
            pages = await self._actions.memory_pages("")
        except BackendError as error:
            self._error = f"{self._t.action_error}: {error.message}"
            self.changed(*_COUNTS)
            return
        now = next((page for page in pages if is_same_page(page, saved)), None)
        if now is not None and self.open.page == saved:
            await self.open.show_async(now)

    def _on_saved(self) -> None:
        start(self.show_saved_async(), _log, "memory: reading a saved page")

    async def _search_async(self, typed: str) -> None:
        await self._pause()
        if typed == self._query:
            await self.read_async()

    def _show(self, pages: tuple[MemoryPageInfo, ...], searched: bool) -> None:
        self._error = None
        # A search's: how many there are in all stays as it was.
        if not searched:
            self._total = len(pages)
            self._upkeep = sum(1 for page in pages if is_upkeep(page))
        # The same again (the window got the focus back): the rows stay, with the place the list is scrolled to.
        if self._read and pages == self._pages:
            self.changed(*_COUNTS)
            return
        self._read = True
        self._pages = pages
        self.changed(*_CHOICES)
        self._show_rows()
        # The open page was changed meanwhile: its new text and version are read, unless it is being edited.
        opened = self.open.page
        if opened is None or self.open.is_editing:
            return
        now = next((row.page for row in self._rows if is_same_page(row.page, opened)), None)
        if now is not None and now.changed != opened.changed:
            self.open.show(now)

    def _narrow(self, chosen: MemoryFilter) -> None:
        self._filter = chosen
        self.changed(*_CHOICES)
        self._show_rows()

    def _order(self, sort: MemorySort, descending: bool) -> None:
        self._sort = sort
        self._descending = descending
        self.changed(*_CHOICES)
        self._show_rows()

    def _show_rows(self) -> None:
        names: dict[MemoryWriter, str] = {}

        def name(writer: MemoryWriter) -> str:
            if writer not in names:
                names[writer] = self._actions.memory_writer_name(writer)
            return names[writer]

        opened = self.open.page
        self._rows = tuple(
            page_row(self._t, page, name).selected(opened is not None and is_same_page(page, opened))
            for page in view(self._pages, self._filter, self._sort, self._descending, name)
        )
        self.changed("rows", *_COUNTS)

    def _mark(self, page: MemoryPageInfo) -> None:
        self._rows = tuple(row.selected(is_same_page(row.page, page)) for row in self._rows)
        self.changed("rows")


def _options(
    all_text: str, values: Iterable[str], chosen: str, text: Callable[[str], str]
) -> tuple[SelectOption[str], ...]:
    """The box's options from the pages read; a chosen value nothing has now stays listed, so it can be seen."""
    known = {value for value in (*values, chosen) if value}
    options = sorted((SelectOption(value, text(value)) for value in known), key=lambda option: option.text.casefold())
    return (SelectOption("", all_text), *options)
