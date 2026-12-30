"""The memory browser's list (the Windows client's Components/Memory/Helpers/MemoryPageList.cs, Models/MemorySort.cs,
MemoryFilter.cs, ViewModels/MemoryPageRow.cs, MemoryVersionRow.cs): the pages narrowed by the filter and put in the
chosen order, and the rows the window draws."""

from __future__ import annotations

import enum
from collections.abc import Callable, Iterable
from dataclasses import dataclass, replace

from agents_toolkit.presentation.texts import Texts
from agents_toolkit.protocol.models import (
    MemoryDiffLine,
    MemoryDiffLineKind,
    MemoryPageInfo,
    MemoryWriter,
    MemoryWriterKind,
)

type WriterName = Callable[[MemoryWriter], str]


class MemorySort(enum.Enum):
    """What the list is ordered by."""

    CHANGED = "Changed"
    ADDED = "Added"
    TITLE = "Title"
    PROJECT = "Project"
    WRITER = "Writer"
    """Who changed the page last."""


@dataclass(frozen=True, slots=True)
class MemoryFilter:
    """What the list is narrowed to; an empty value takes every page."""

    project: str = ""
    kind: str = ""
    writer: str = ""
    """Who added or last changed the page, by the name shown."""
    upkeep: bool = False
    """The pages the store writes for itself (its reports) are listed too."""


def is_upkeep(page: MemoryPageInfo) -> bool:
    """A page the store writes for itself: its daily report on a project."""
    return page.changed_by.kind is MemoryWriterKind.STORE


def starts_descending(sort: MemorySort) -> bool:
    """Whether an order starts with the largest: the newest first for a time, A to Z for a name."""
    return sort in (MemorySort.CHANGED, MemorySort.ADDED)


def view(
    pages: Iterable[MemoryPageInfo],
    chosen: MemoryFilter,
    sort: MemorySort,
    descending: bool,
    writer_name: WriterName,
) -> tuple[MemoryPageInfo, ...]:
    kept = [
        page
        for page in pages
        if (chosen.upkeep or not is_upkeep(page))
        and chosen.project in ("", page.project)
        and chosen.kind in ("", page.kind)
        and chosen.writer in ("", writer_name(page.added_by), writer_name(page.changed_by))
    ]
    # Equal ones: the last changed first, then a fixed order, so the list never shuffles (sorted() is stable).
    kept.sort(key=lambda page: (page.project, page.path))
    kept.sort(key=lambda page: page.changed, reverse=True)
    if sort is MemorySort.CHANGED:
        kept.sort(key=lambda page: page.changed, reverse=descending)
    elif sort is MemorySort.ADDED:
        kept.sort(key=lambda page: page.added, reverse=descending)
    elif sort is MemorySort.TITLE:
        kept.sort(key=lambda page: page.title.casefold(), reverse=descending)
    elif sort is MemorySort.PROJECT:
        kept.sort(key=lambda page: page.project.casefold(), reverse=descending)
    else:
        kept.sort(key=lambda page: writer_name(page.changed_by).casefold(), reverse=descending)
    return tuple(kept)


@dataclass(frozen=True, slots=True)
class MemoryPageRow:
    """A page in the list: its title, project and kind, when and by whom it was last changed."""

    page: MemoryPageInfo
    place: str
    """ "acme-site · fact"."""
    written: str
    """ "changed 25.12.2026 20:53 · Claude · Work"; "added …" for a page never changed since."""
    is_selected: bool = False

    @property
    def title(self) -> str:
        return self.page.title

    @property
    def snippet(self) -> str:
        """The text around a search's match."""
        return self.page.snippet or ""

    @property
    def id(self) -> str:
        """`memory-page:<project>/<path>`."""
        return f"memory-page:{self.page.project}/{self.page.path}"

    def selected(self, on: bool) -> MemoryPageRow:
        return self if on == self.is_selected else replace(self, is_selected=on)


@dataclass(frozen=True, slots=True)
class MemoryVersionRow:
    """A row over the open page's text: the page as it is now, or a version and what it changed."""

    version_id: str | None
    """The version whose change the row shows; None for the page's present text."""
    text: str
    is_selected: bool = False

    @property
    def id(self) -> str:
        """`memory-version:<id>`; `memory-version:now` for the present text."""
        return f"memory-version:{self.version_id or 'now'}"


@dataclass(frozen=True, slots=True)
class MemoryDiffRow:
    """A line of what a version changed, with its sign, or "…" for what is left out."""

    text: str
    is_added: bool = False
    is_removed: bool = False


def page_row(t: Texts, page: MemoryPageInfo, writer_name: WriterName) -> MemoryPageRow:
    written = t.memory_when_and_who(page.changed, writer_name(page.changed_by))
    return MemoryPageRow(
        page,
        f"{t.memory_project(page.project)} · {t.memory_kind(page.kind)}",
        t.format_with(t.memory_row_changed if page.versions > 1 else t.memory_row_added, written),
    )


def diff_row(line: MemoryDiffLine) -> MemoryDiffRow:
    match line.kind:
        case MemoryDiffLineKind.ADDED:
            return MemoryDiffRow(f"+ {line.text}", is_added=True)
        case MemoryDiffLineKind.REMOVED:
            return MemoryDiffRow(f"− {line.text}", is_removed=True)
        case MemoryDiffLineKind.GAP:
            return MemoryDiffRow("…")
        case _:
            return MemoryDiffRow(f"  {line.text}")


def is_same_page(first: MemoryPageInfo, second: MemoryPageInfo) -> bool:
    """Whether both are readings of one page."""
    return (first.workspace, first.project, first.path) == (second.workspace, second.project, second.path)
