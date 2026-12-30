"""The Memory page's import of the agents' own notes (docs/shared-memory/PLAN.md, decision 11; the Windows client's
Components/Memory/ViewModels/MemoryImportViewModel.cs, MemoryImportRow.cs).

Scan for built-in memories reads what the agents' folders of this computer hold, by agent, project and type with how
many are new, into a list with a filter and Select all; the ticked groups are imported, and the line under them says
what was written. Shown while the store runs.
"""

from __future__ import annotations

import logging
from collections.abc import Callable

from agents_toolkit.domain import agents
from agents_toolkit.presentation.memory.actions import MemoryActions
from agents_toolkit.presentation.settings.vm_support import NotifyingModel, start
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import MemoryImportChoice, MemoryImportGroup, MemoryImportResult
from agents_toolkit.protocol.models.memory import ALL_PROJECTS
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class MemoryImportRow(NotifyingModel):
    """One check box of the import: the notes of one type in one project. None is ticked at first: old notes are a
    point in time, and what goes into every agent's memory is chosen."""

    def __init__(self, group: MemoryImportGroup, text: str, toggled: Callable[[], None]) -> None:
        super().__init__()
        self._group = group
        self._text = text
        self._is_checked = False
        self._toggled = toggled

    @property
    def group(self) -> MemoryImportGroup:
        return self._group

    @property
    def text(self) -> str:
        """ "acme-site · feedback · notes: 3, new: 2"."""
        return self._text

    @property
    def id(self) -> str:
        """The row's control name: `memory-import:<agent>:<project>:<type>`."""
        return f"memory-import:{self._group.agent.value}:{self._group.project}:{self._group.type}"

    @property
    def is_checked(self) -> bool:
        return self._is_checked

    def toggle(self) -> None:
        self._set("is_checked", not self._is_checked)
        self._toggled()

    def tick(self, ticked: bool) -> None:
        """The row ticked or not, without its own click (Select all)."""
        self._set("is_checked", ticked)


class MemoryImportViewModel(NotifyingModel):
    def __init__(self, actions: MemoryActions, texts: Texts) -> None:
        super().__init__()
        self._actions = actions
        self._t = texts
        self._busy = False
        self._importing = False
        self._found = False
        self._groups: tuple[MemoryImportGroup, ...] = ()
        self._result: MemoryImportResult | None = None
        self._rows: tuple[MemoryImportRow, ...] = ()
        self._filter = ""
        self._done: str | None = None
        self._error: str | None = None

    @property
    def t(self) -> Texts:
        return self._t

    @property
    def rows(self) -> tuple[MemoryImportRow, ...]:
        return self._rows

    @property
    def filter(self) -> str:
        """Words a row must hold to be shown, in any order and letter case (an agent, a project, a type); empty
        shows every row. A ticked row the filter hides stays ticked."""
        return self._filter

    def set_filter(self, text: str) -> None:
        if self._set("filter", text):
            self.changed("visible_rows", "show_no_match")
            self._raise_buttons()

    @property
    def visible_rows(self) -> tuple[MemoryImportRow, ...]:
        """The rows the filter leaves, in their order: what the list shows."""
        words = self._filter.lower().split()
        if not words:
            return self._rows
        return tuple(row for row in self._rows if all(word in row.text.lower() for word in words))

    @property
    def has_rows(self) -> bool:
        return len(self._rows) > 0

    @property
    def show_no_match(self) -> bool:
        """There are rows, and the filter leaves none."""
        return self.has_rows and not self.visible_rows

    @property
    def can_select_all(self) -> bool:
        return not self._busy and len(self.visible_rows) > 0

    @property
    def select_all_text(self) -> str:
        """Select all, or Clear selection once every shown row is ticked."""
        return self._t.memory_import_clear if self._all_shown_ticked() else self._t.memory_import_select_all

    @property
    def ticked(self) -> str:
        """ "Ticked: 2 of 9": the filter may hide ticked rows, and Import takes them all."""
        count = sum(1 for row in self._rows if row.is_checked)
        return self._t.format_with(self._t.memory_import_ticked, count, len(self._rows))

    @property
    def show_none(self) -> bool:
        """The folders were read and hold no note."""
        return self._found and not self.has_rows

    @property
    def can_find(self) -> bool:
        return not self._busy

    @property
    def working(self) -> str | None:
        """What is on its way, in words (the folders being read, the notes being written); None at rest."""
        if not self._busy:
            return None
        return self._t.memory_import_working if self._importing else self._t.memory_import_scanning

    @property
    def can_import(self) -> bool:
        """Something is ticked and nothing is on its way."""
        return not self._busy and any(row.is_checked for row in self._rows)

    @property
    def done(self) -> str | None:
        """What the last import did; None before one."""
        return self._done

    @property
    def has_done(self) -> bool:
        return self._done is not None

    @property
    def error(self) -> str | None:
        """Why the notes could not be read or written; None otherwise."""
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    def find(self) -> None:
        start(self.find_async(), _log, "memory: looking for the agents' notes")

    def select_all(self) -> None:
        """Ticks every shown row; with all of them ticked already, unticks them."""
        if not self.can_select_all:
            return
        tick = not self._all_shown_ticked()
        for row in self.visible_rows:
            row.tick(tick)
        self._raise_buttons()

    def run(self) -> None:
        start(self.import_async(), _log, "memory: importing the agents' notes")

    def show_texts(self, texts: Texts) -> None:
        """The language changed: the rows and the last import's line in it, the ticks kept."""
        self._set("t", texts)
        ticked = {row.id for row in self._rows if row.is_checked}
        self._set_rows(tuple(self._row(group) for group in self._groups))
        for row in self._rows:
            if row.id in ticked:
                row.toggle()
        if self.has_done:
            self._show_result()

    def reset(self) -> None:
        """The store stopped: what was found is forgotten."""
        self._found = False
        self._groups = ()
        self._result = None
        self.set_filter("")
        self._set_rows(())
        self._set_done(None)
        self._set_error(None)

    async def find_async(self) -> None:
        """Reads what the agents' folders hold."""
        if self._busy:
            return
        self._set_busy(True)
        self._set_error(None)
        self._set_done(None)
        self._result = None
        try:
            self._groups = await self._actions.memory_import_preview()
            self._found = True
            self._set_rows(tuple(self._row(group) for group in self._groups))
        except BackendError as error:
            self._set_error(f"{self._t.action_error}: {error.message}")
        finally:
            self._set_busy(False)

    async def import_async(self) -> None:
        """Imports the ticked groups, then reads the folders again: what was new is not any more."""
        if not self.can_import:
            return
        chosen = tuple(
            MemoryImportChoice(agent=row.group.agent, project=row.group.project, type=row.group.type)
            for row in self._rows
            if row.is_checked
        )
        self._set_busy(True, True)
        self._set_error(None)
        self._set_done(None)
        self._result = None
        try:
            self._result = await self._actions.import_memory(chosen)
            self._groups = await self._actions.memory_import_preview()
            self._set_rows(tuple(self._row(group) for group in self._groups))
        except BackendError as error:
            self._set_error(f"{self._t.action_error}: {error.message}")
        finally:
            # After the rows: the line shows beside the counts it changed. An import whose second read failed is
            # still told.
            self._show_result()
            self._set_busy(False)

    def _show_result(self) -> None:
        """The last import in words: what was written, and what the store did not take."""
        result = self._result
        if result is None:
            return
        t = self._t
        self._set_done(t.format_with(t.memory_import_done, result.written, result.unchanged))
        if result.failed > 0:
            self._set_error(t.format_with(t.memory_import_failed, result.failed, result.error or ""))

    def _row(self, group: MemoryImportGroup) -> MemoryImportRow:
        t = self._t
        # Notes that are about no project are worded, not shown by the store's name for them.
        project = t.memory_import_all_projects if group.project == ALL_PROJECTS else group.project
        text = t.format_with(
            t.memory_import_group, agents.display_name(group.agent), project, group.type, group.notes, group.new
        )
        return MemoryImportRow(group, text, self._raise_buttons)

    def _set_rows(self, rows: tuple[MemoryImportRow, ...]) -> None:
        self._rows = rows
        self.changed("rows", "visible_rows", "has_rows", "show_none", "show_no_match")
        self._raise_buttons()

    def _set_busy(self, busy: bool, importing: bool = False) -> None:
        self._busy = busy
        self._importing = busy and importing
        self.changed("working")
        self._raise_buttons()

    def _set_done(self, done: str | None) -> None:
        if self._set("done", done):
            self.changed("has_done")

    def _set_error(self, error: str | None) -> None:
        if self._set("error", error):
            self.changed("has_error")

    def _all_shown_ticked(self) -> bool:
        shown = self.visible_rows
        return len(shown) > 0 and all(row.is_checked for row in shown)

    def _raise_buttons(self) -> None:
        self.changed("can_find", "can_import", "can_select_all", "select_all_text", "ticked")
