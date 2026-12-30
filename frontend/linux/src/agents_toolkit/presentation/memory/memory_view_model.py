"""Settings › Agents › Memory (docs/shared-memory/PLAN.md; the Windows client's
Components/Memory/ViewModels/MemoryViewModel.cs): the switch of the shared memory on this computer and the store's
facts.

The switch saves at once (memory.setEnabled): it is no part of the settings' draft, since enabling downloads and starts
a program. The state follows memory.changed (a download's progress, a start, a failure); the data folder's size is read
when the page shows.
"""

from __future__ import annotations

import logging
from collections.abc import Callable

from agents_toolkit.presentation import formatting
from agents_toolkit.presentation.memory.actions import MemoryActions
from agents_toolkit.presentation.memory.import_sheet import MemoryImportSheet
from agents_toolkit.presentation.memory.import_view_model import MemoryImportViewModel
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.state_level import StateLevel
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import MemoryInfo, MemoryState
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_FACTS = (
    "has_info",
    "is_enabled",
    "can_toggle",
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
    "can_retry",
    "show_browse",
    "show_import",
    "show_clean",
    "can_clean",
    "cleaned",
)


class MemoryViewModel(NotifyingModel):
    def __init__(self, actions: MemoryActions, texts: Texts) -> None:
        super().__init__()
        self._actions = actions
        self._t = texts
        self._info: MemoryInfo | None = None
        self._error: str | None = None
        self._busy = False
        self._is_cleaned = False
        self._data_bytes: int | None = None
        """The data folder's size as memory.info last measured it (a change tells none)."""
        self._reads = 0
        self._importer = MemoryImportViewModel(actions, texts)
        self._import_sheet: MemoryImportSheet | None = None
        self.open_sheet: Callable[[SheetViewModel], None] | None = None
        """Shows a sheet over the settings window (set by the settings)."""

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def importer(self) -> MemoryImportViewModel:
        """The import of Claude Code's own notes, under the facts."""
        return self._importer

    @property
    def has_info(self) -> bool:
        """The facts were read at least once: the page shows them (before that, the help and the switch alone)."""
        return self._info is not None

    @property
    def is_enabled(self) -> bool:
        return self._info is not None and self._info.enabled

    @property
    def can_toggle(self) -> bool:
        """The switch answers: the facts are known and no change is on its way."""
        return self.has_info and not self._busy

    @property
    def state_text(self) -> str:
        info = self._info
        if info is None:
            return ""
        t = self._t
        match info.state:
            case MemoryState.DOWNLOADING:
                done, total = info.downloaded_bytes, info.download_bytes
                if done is not None and total is not None and total > 0:
                    return t.format_with(
                        t.memory_state_downloading_of,
                        formatting.size(done, t.language),
                        formatting.size(total, t.language),
                    )
                return t.memory_state_downloading
            case MemoryState.STARTING:
                return t.memory_state_starting
            case MemoryState.RUNNING:
                return t.memory_state_running
            case MemoryState.FAILED:
                return t.memory_state_failed
            case _:
                return t.memory_state_off

    @property
    def state_level(self) -> StateLevel:
        state = self._info.state if self._info is not None else None
        if state in (MemoryState.DOWNLOADING, MemoryState.STARTING):
            return StateLevel.BUSY
        return StateLevel.CRITICAL if state == MemoryState.FAILED else StateLevel.NORMAL

    @property
    def is_downloading(self) -> bool:
        return self._info is not None and self._info.state == MemoryState.DOWNLOADING

    @property
    def progress(self) -> float:
        """The download's share, 0 to 1; 0 while its size is not known."""
        info = self._info
        if info is None or info.downloaded_bytes is None or not info.download_bytes:
            return 0.0
        return min(1.0, max(0.0, info.downloaded_bytes / info.download_bytes))

    @property
    def version_text(self) -> str:
        info = self._info
        if info is None:
            return ""
        return info.version if info.installed else self._t.format_with(self._t.memory_not_downloaded, info.version)

    @property
    def program_text(self) -> str:
        return self._info.executable if self._info is not None else ""

    @property
    def data_folder_text(self) -> str:
        return self._info.data_folder if self._info is not None else ""

    @property
    def size_text(self) -> str:
        return formatting.size(self._data_bytes, self._t.language) if self._data_bytes is not None else ""

    @property
    def address_text(self) -> str:
        return (self._info.url or "") if self._info is not None else ""

    @property
    def has_address(self) -> bool:
        return len(self.address_text) > 0

    @property
    def error(self) -> str | None:
        """What keeps the store from running, or why the backend refused; None otherwise."""
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def can_retry(self) -> bool:
        """A store that failed is tried again by enabling it once more."""
        return self._info is not None and self._info.state == MemoryState.FAILED and not self._busy

    @property
    def show_browse(self) -> bool:
        """The store runs: its pages can be browsed."""
        return self._info is not None and self._info.state == MemoryState.RUNNING

    def browse(self) -> None:
        """ "Browse the memory…": the browser in a window of its own."""
        self._actions.open_memory_browser()

    @property
    def show_import(self) -> bool:
        """The store runs: Claude Code's own notes can be looked for and imported."""
        return self._info is not None and self._info.state == MemoryState.RUNNING

    @property
    def show_clean(self) -> bool:
        """Clean all is offered where the store is installed: there is something to empty."""
        return self._info is not None and self._info.installed

    @property
    def can_clean(self) -> bool:
        return self.show_clean and not self._busy

    @property
    def cleaned(self) -> str | None:
        """The line after a clean; None before one and once the store is switched."""
        return self._t.memory_cleaned if self._is_cleaned else None

    def clean(self) -> None:
        start(self.clean_async(), _log, "memory: cleaning the shared memory")

    def toggle(self) -> None:
        start(self.set_enabled_async(not self.is_enabled), _log, "memory: switching the shared memory")

    def retry(self) -> None:
        start(self.set_enabled_async(True), _log, "memory: trying the store again")

    def open_import(self) -> None:
        """ "Scan for built-in memories…": the import's sheet, which reads the folders at once; only while the store
        runs."""
        if not self.show_import or self.open_sheet is None:
            return
        sheet = MemoryImportSheet(self._importer, self._t)
        self._import_sheet = sheet
        self.open_sheet(sheet)
        start(sheet.start_async(), _log, "memory: looking for the agents' notes")

    def refresh(self) -> None:
        """The page shows: the facts are read again, with the data folder's size."""
        start(self.read_async(), _log, "memory: reading the store's facts")

    def show_texts(self, texts: Texts) -> None:
        self._set("t", texts)
        self._importer.show_texts(texts)
        if self._info is not None:
            self.show(self._info)

    def show(self, info: MemoryInfo) -> None:
        """The facts as memory.info, memory.setEnabled or memory.changed gave them."""
        # What was found in Claude Code's folders belongs to a running store.
        was_running = self._info is not None and self._info.state == MemoryState.RUNNING
        if was_running and info.state != MemoryState.RUNNING:
            if self._import_sheet is not None:
                self._import_sheet.close()
                self._import_sheet = None
            self._importer.reset()
        self._info = info
        if info.data_bytes is not None:
            self._data_bytes = info.data_bytes
        self._set_error(self._failure(info) if info.state == MemoryState.FAILED else None)
        self.changed(*_FACTS)

    async def read_async(self) -> None:
        """Of two reads under way the later one's answer shows."""
        self._reads += 1
        read = self._reads
        try:
            info = await self._actions.memory_info()
        except BackendError as error:
            if read == self._reads:
                self._set_error(f"{self._t.action_error}: {error.message}")
            return
        if read == self._reads:
            self.show(info)

    async def set_enabled_async(self, enabled: bool) -> None:
        """The switch, or Try again: saved and started (or stopped) at once."""
        if self._busy:
            return
        self._busy = True
        self._is_cleaned = False
        self._set_error(None)
        self.changed(*_FACTS)
        try:
            # A read under way would show the state of before the change.
            self._reads += 1
            info = await self._actions.set_memory_enabled(enabled)
        except BackendError as error:
            self._busy = False
            self._set_error(f"{self._t.action_error}: {error.message}")
            self.changed(*_FACTS)
            return
        self._busy = False
        self.show(info)

    async def clean_async(self) -> None:
        """Clean all: after a yes to the question, everything the store holds is removed; what was found for an
        import is forgotten with it."""
        if not self.can_clean:
            return
        self._busy = True
        self._is_cleaned = False
        self._set_error(None)
        self.changed(*_FACTS)
        try:
            self._reads += 1
            info = await self._actions.clean_memory()
        except BackendError as error:
            self._busy = False
            self._set_error(f"{self._t.action_error}: {error.message}")
            self.changed(*_FACTS)
            return
        self._busy = False
        if info is None:
            self.changed(*_FACTS)
            return
        self._importer.reset()
        self._is_cleaned = True
        self.show(info)

    def _failure(self, info: MemoryInfo) -> str:
        """ "The download failed; … <the system's own words>"."""
        detail = (info.error or "").strip()
        return " ".join(part for part in (self._t.memory_problem_text(info.problem), detail) if part)

    def _set_error(self, error: str | None) -> None:
        if self._set("error", error):
            self.changed("has_error")
