"""The rows of the toolkit's history (docs/toolkit-history/PLAN.md; the Windows client's ToolkitHistoryRow and
ToolkitEntryRow): a recorded change in a list, and an entry of the change open in the sheet."""

from __future__ import annotations

from collections.abc import Callable
from dataclasses import dataclass

from agents_toolkit.presentation.text_toolkit_history import ToolkitDiffRow
from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import ToolkitEntryChangeInfo, ToolkitHistoryRecordInfo

SHEET_PREFIX = "toolkit-change:"
"""The prefix of a row's id in the history's sheet."""

PAGE_PREFIX = "toolkit-history-row:"
"""The prefix of a row's id on the Toolkit page, which stays under the sheet."""


@dataclass(frozen=True, slots=True)
class ToolkitHistoryRow:
    """A recorded change in a list of the history: when, what made it, the entries it touched."""

    record_id: str
    when: str
    """ "18.12 10:15"."""
    title: str
    """ "Changed in a subscription · from Main (Claude)"."""
    entries: str
    """ "skill review — changed"; empty for the toolkit turned off."""
    prefix: str = SHEET_PREFIX
    is_selected: bool = False

    @property
    def id(self) -> str:
        """`toolkit-change:<id>` in the sheet, `toolkit-history-row:<id>` on the page."""
        return self.prefix + self.record_id


@dataclass(frozen=True, slots=True)
class ToolkitEntryRow:
    """An entry of the change open in the history's sheet: what happened to it and its diff."""

    key: str
    """`kind/name`, as the backend names it."""
    title: str
    """ "skill review — changed"."""
    can_restore: bool
    in_undo: bool
    """An undo of the change puts this entry back."""
    lines: tuple[ToolkitDiffRow, ...]
    is_selected: bool = False

    @property
    def id(self) -> str:
        """`toolkit-change-entry:<kind>/<name>`."""
        return f"toolkit-change-entry:{self.key}"


def history_row(
    t: Texts, record: ToolkitHistoryRecordInfo, folder_name: Callable[[str], str], prefix: str = SHEET_PREFIX
) -> ToolkitHistoryRow:
    return ToolkitHistoryRow(
        record.id,
        t.toolkit_history_when(record.time),
        t.toolkit_record_title(record, folder_name),
        t.toolkit_record_entries(record.entries),
        prefix,
    )


def entry_row(t: Texts, entry: ToolkitEntryChangeInfo) -> ToolkitEntryRow:
    return ToolkitEntryRow(
        f"{entry.kind.value}/{entry.name}",
        t.toolkit_history_entry(entry.kind, entry.name, entry.change),
        entry.can_restore,
        entry.in_undo,
        t.toolkit_diff_rows(entry.texts),
    )
