"""The toolkit's history in a sheet (docs/toolkit-history/PLAN.md; the Windows client's
Components/Toolkit/ViewModels/ToolkitHistorySheetViewModel.cs).

The changes, newest first, a page at a time; the chosen change's entries and the chosen entry's diff. Restore this
version puts the entry's value after the change back; the sheet's action undoes the whole change (what it leaves is
said first). Only this entry narrows the list to the chosen entry's changes. An answer for a change that comes after
another change was asked for is dropped.
"""

from __future__ import annotations

import logging
from collections.abc import Awaitable, Callable
from dataclasses import replace

from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.text_toolkit_history import ToolkitDiffRow
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.presentation.toolkit.actions import ToolkitActions
from agents_toolkit.presentation.toolkit.history_rows import ToolkitEntryRow, ToolkitHistoryRow, entry_row, history_row
from agents_toolkit.protocol.models import ToolkitChangeInfo, ToolkitHistoryPageInfo
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

PAGE_SIZE = 50
"""The changes a page asks for."""

_SHOWN = (
    "records",
    "has_more",
    "has_filter",
    "filter_text",
    "entries",
    "lines",
    "has_change",
    "shows_select_hint",
    "shows_empty",
    "undo_text",
    "can_restore",
    "can_narrow",
    "note",
    "error",
)


class ToolkitHistorySheet(SheetViewModel):
    def __init__(
        self,
        actions: ToolkitActions,
        texts: Texts,
        folder_name: Callable[[str], str],
        initial: str | None = None,
    ) -> None:
        super().__init__(texts)
        self._actions = actions
        self._folder_name = folder_name
        self._initial = initial
        self._records: tuple[ToolkitHistoryRow, ...] = ()
        self._entries: tuple[ToolkitEntryRow, ...] = ()
        self._change: ToolkitChangeInfo | None = None
        self._key: str | None = None
        self._next: str | None = None
        self._loaded = False
        self._working: str | None = None
        self._opens = 0
        self._undo_text = ""
        self._note: str | None = None
        self._error: str | None = None

    @property
    def id(self) -> str:
        return "toolkit-history"

    @property
    def title(self) -> str:
        return self.t.toolkit_history_title

    @property
    def primary_text(self) -> str | None:
        return None if self._change is None else self.t.toolkit_history_undo

    @property
    def primary_id(self) -> str:
        return "toolkit-undo"

    @property
    def can_primary(self) -> bool:
        return self._working is None and self._change is not None and self._change.can_undo

    @property
    def close_text(self) -> str:
        return self.t.close

    @property
    def busy_text(self) -> str | None:
        return self._working

    @property
    def records(self) -> tuple[ToolkitHistoryRow, ...]:
        return self._records

    @property
    def has_more(self) -> bool:
        return self._next is not None

    @property
    def has_filter(self) -> bool:
        return self._key is not None

    @property
    def filter_text(self) -> str:
        """ "Changes of skill review" while the list is narrowed to one entry."""
        if self._key is None:
            return ""
        return self.t.format_with(self.t.toolkit_history_filter, self.t.toolkit_key_text(self._key))

    @property
    def entries(self) -> tuple[ToolkitEntryRow, ...]:
        return self._entries

    @property
    def lines(self) -> tuple[ToolkitDiffRow, ...]:
        chosen = self._chosen_entry()
        return chosen.lines if chosen is not None else ()

    @property
    def has_change(self) -> bool:
        return self._change is not None

    @property
    def shows_select_hint(self) -> bool:
        return self._change is None and len(self._records) > 0

    @property
    def shows_empty(self) -> bool:
        return self._loaded and len(self._records) == 0

    @property
    def undo_text(self) -> str:
        """What an undo puts back and what it leaves, before it runs."""
        return self._undo_text

    @property
    def can_restore(self) -> bool:
        chosen = self._chosen_entry()
        return self._working is None and chosen is not None and chosen.can_restore

    @property
    def can_narrow(self) -> bool:
        return self._key is None and self._chosen_entry() is not None

    @property
    def note(self) -> str | None:
        """What the last restore or undo did."""
        return self._note

    @property
    def error(self) -> str | None:
        return self._error

    def start(self) -> None:
        """The sheet is shown: the first page, then the change to open."""
        start(self._start(), _log, "toolkit: reading its history")

    def show_page(self, page: ToolkitHistoryPageInfo, keep: bool = False) -> None:
        """A page as the backend answered it (the screenshots' made-up history)."""
        opened = self._change.record.id if self._change is not None else None
        rows = tuple(
            replace(row, is_selected=row.record_id == opened)
            for row in (history_row(self.t, record, self._folder_name) for record in page.records)
        )
        self._records = self._records + rows if keep else rows
        self._next = page.next
        self._loaded = True
        self._changed_all()

    def show_change(self, change: ToolkitChangeInfo) -> None:
        """A change as the backend answered it: its entries, and the diff of the entry chosen before, else the first."""
        chosen = self._chosen_entry()
        self._change = change
        self._records = tuple(replace(row, is_selected=row.record_id == change.record.id) for row in self._records)
        rows = [entry_row(self.t, entry) for entry in change.entries]
        selected = next((index for index, row in enumerate(rows) if chosen is not None and row.key == chosen.key), 0)
        self._entries = tuple(replace(row, is_selected=index == selected) for index, row in enumerate(rows))
        self._undo_text = self._undo(change)
        self._changed_all()

    def choose(self, record_id: str) -> None:
        """A change in the list chosen."""
        start(self._open(record_id), _log, "toolkit: opening a change")

    def choose_entry(self, key: str) -> None:
        """An entry of the open change chosen: its diff shows."""
        self._entries = tuple(replace(row, is_selected=row.key == key) for row in self._entries)
        self._changed_all()

    def more(self) -> None:
        if self._next is not None:
            start(self._load(self._next, keep=True), _log, "toolkit: older changes")

    def narrow(self, key: str | None) -> None:
        """Only this entry, or (None) All entries: the list again, the same change open when it is still in it."""
        opened = self._change.record.id if self._change is not None else None
        self._key = key
        start(self._narrowed(opened), _log, "toolkit: the history of one entry")

    def restore(self) -> None:
        change, chosen = self._change, self._chosen_entry()
        if change is None or chosen is None or not chosen.can_restore:
            return
        self._note = None
        start(self._restore(change.record.id, chosen.key), _log, "toolkit: restoring a version")

    def _primary(self) -> None:
        if self._change is not None:
            self._note = None
            start(self._undo_change(self._change.record.id), _log, "toolkit: undoing a change")

    def _on_texts(self) -> None:
        self._changed_all()

    async def _start(self) -> None:
        if not await self._load(None, keep=False):
            return
        ids = [row.record_id for row in self._records]
        first = self._initial if self._initial in ids else (ids[0] if ids else None)
        if first is not None:
            await self._open(first)

    async def _load(self, before: str | None, keep: bool) -> bool:
        async def load() -> None:
            self.show_page(await self._actions.toolkit_history(before, PAGE_SIZE, self._key), keep)

        return await self._run(self.t.toolkit_history_reading, load)

    async def _open(self, record_id: str) -> bool:
        self._opens += 1
        ticket = self._opens

        async def open_change() -> None:
            change = await self._actions.toolkit_change(record_id)
            if ticket == self._opens:
                self.show_change(change)

        return await self._run(self.t.toolkit_history_reading, open_change)

    async def _narrowed(self, opened: str | None) -> None:
        if await self._load(None, keep=False) and opened is not None and opened in (r.record_id for r in self._records):
            await self._open(opened)

    async def _restore(self, record_id: str, key: str) -> None:
        async def restore() -> None:
            await self._actions.restore_toolkit(record_id, key)
            self._note = self.t.toolkit_history_restored

        if await self._run(self.t.toolkit_history_writing, restore):
            await self._reload(record_id)

    async def _undo_change(self, record_id: str) -> None:
        async def undo() -> None:
            result = await self._actions.undo_toolkit(record_id)
            left = ", ".join(self.t.toolkit_key_text(key) for key in result.left)
            self._note = (
                self.t.toolkit_history_undone
                if not result.left
                else self.t.format_with(self.t.toolkit_history_undone_left, left)
            )

        if await self._run(self.t.toolkit_history_writing, undo):
            await self._reload(record_id)

    async def _reload(self, record_id: str) -> None:
        """After a restore or an undo: the first page again (with the new change), the same change open."""
        if await self._load(None, keep=False):
            await self._open(record_id)

    async def _run(self, busy: str, call: Callable[[], Awaitable[None]]) -> bool:
        """A call with its busy words; a refusal shows under the sheet. Whether the call went through."""
        self._working = busy
        self._error = None
        self._changed_all()
        try:
            await call()
            return True
        except BackendError as error:
            self._error = f"{self.t.action_error}: {error.message}"
            return False
        finally:
            self._working = None
            self._changed_all()

    def _undo(self, change: ToolkitChangeInfo) -> str:
        if not change.can_undo:
            return ""
        t = self.t

        def names(in_undo: bool) -> str:
            return ", ".join(
                t.toolkit_entry(entry.kind, entry.name) for entry in change.entries if entry.in_undo == in_undo
            )

        takes = t.format_with(t.toolkit_history_undo_takes, names(True))
        leaves = names(False)
        return takes if not leaves else f"{takes}\n{t.format_with(t.toolkit_history_undo_leaves, leaves)}"

    def _chosen_entry(self) -> ToolkitEntryRow | None:
        return next((row for row in self._entries if row.is_selected), None)

    def _changed_all(self) -> None:
        self.changed(*_SHOWN)
        self.raise_frame()
