"""How Settings › Launch › Folders orders its table (UI/Components/Settings/Models/LaunchFolderSort.cs,
Helpers/LaunchFolderSorts.cs). Each order keeps the menu's order for ties (Python's sort is stable)."""

from __future__ import annotations

import enum
from collections.abc import Iterable
from datetime import datetime

from agents_toolkit.domain.text import fold
from agents_toolkit.presentation.settings.rows import LaunchFolderRow


class LaunchFolderSort(enum.Enum):
    RECENT = "recent"
    """As "New agent in" lists them: the default folder, the last, the recent ones, then the hidden ones."""
    FOLDER_ASCENDING = "folderAscending"
    FOLDER_DESCENDING = "folderDescending"
    USED_NEWEST = "usedNewest"
    """The latest use first; folders without a known use after them, in the menu's order."""
    USED_OLDEST = "usedOldest"
    """The earliest use first; folders without a known use after them, in the menu's order."""


def apply(rows: Iterable[LaunchFolderRow], sort: LaunchFolderSort) -> tuple[LaunchFolderRow, ...]:
    items = list(rows)
    match sort:
        case LaunchFolderSort.FOLDER_ASCENDING:
            return tuple(sorted(items, key=lambda row: fold(row.folder)))
        case LaunchFolderSort.FOLDER_DESCENDING:
            return tuple(sorted(items, key=lambda row: fold(row.folder), reverse=True))
        case LaunchFolderSort.USED_NEWEST:
            return _by_use(items, newest_first=True)
        case LaunchFolderSort.USED_OLDEST:
            return _by_use(items, newest_first=False)
        case _:
            return tuple(items)


def _by_use(items: list[LaunchFolderRow], newest_first: bool) -> tuple[LaunchFolderRow, ...]:
    used = [row for row in items if row.last_used is not None]
    unused = [row for row in items if row.last_used is None]
    ordered = sorted(used, key=lambda row: _at(row.last_used), reverse=newest_first)
    return (*ordered, *unused)


def _at(value: datetime | None) -> float:
    return value.timestamp() if value is not None else 0.0
