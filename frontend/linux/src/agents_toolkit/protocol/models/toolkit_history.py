"""The shared toolkit's history (docs/protocol/types.md: ToolkitHistoryPageInfo and the types after it;
docs/toolkit-history/PLAN.md; AgentsToolkit.Domain.Toolkit)."""

from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime

from .._wire import BOOL, DATETIME, INT, STR, Field, enum_of, list_of, obj, opt, register
from .enums import ToolkitDiffLineKind, ToolkitHistoryCause, ToolkitHistoryChange, ToolkitKind, ToolkitTextKind
from .toolkit import ToolkitInfo


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitDiffLine:
    """AgentsToolkit.Domain.Toolkit.ToolkitDiffLine: a line of a diff, without its line ending."""

    kind: ToolkitDiffLineKind
    text: str = ""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitDiffHunk:
    """AgentsToolkit.Domain.Toolkit.ToolkitDiffHunk: a run of changed lines with the unchanged lines around it."""

    old_start: int = 1
    """The first line's number before, from 1."""
    new_start: int = 1
    lines: tuple[ToolkitDiffLine, ...] = ()


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitTextDiff:
    """AgentsToolkit.Domain.Toolkit.ToolkitTextDiff: how one part of an entry changed: its lines, or a binary file's
    sizes."""

    kind: ToolkitTextKind
    name: str
    """A skill file's path, an agent's format, or the part's name (`body`, `instructions`, `settings`)."""
    change: ToolkitHistoryChange
    hunks: tuple[ToolkitDiffHunk, ...] = ()
    binary: bool = False
    old_size: int | None = None
    new_size: int | None = None
    only_line_endings: bool = False


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitHistoryFolder:
    """AgentsToolkit.Domain.Toolkit.ToolkitHistoryFolder: a folder a change came from, with its names then."""

    id: str
    subscription: str = ""
    machine: str | None = None
    """The server's name then; None for this computer."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitHistoryEntryInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitHistoryEntryInfo: an entry a recorded change touched."""

    kind: ToolkitKind
    name: str
    change: ToolkitHistoryChange
    origins: tuple[str, ...] = ()
    """The ids of the folders it came from; empty when the user made it."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitHistoryRecordInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitHistoryRecordInfo: a recorded change of the toolkit's set."""

    id: str
    """`yyyyMMdd-HHmmss-fff-nnn` in UTC; names the change in toolkit.change, toolkit.restore, toolkit.undo."""
    time: datetime
    cause: ToolkitHistoryCause
    entries: tuple[ToolkitHistoryEntryInfo, ...] = ()
    folders: tuple[ToolkitHistoryFolder, ...] = ()


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitHistoryPageInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitHistoryPageInfo: a page of the history, the newest change first."""

    records: tuple[ToolkitHistoryRecordInfo, ...] = ()
    next: str | None = None
    """The next page's `before`; None on the last page."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitEntryChangeInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitEntryChangeInfo: one entry of a recorded change, with what changed in it."""

    kind: ToolkitKind
    name: str
    change: ToolkitHistoryChange
    texts: tuple[ToolkitTextDiff, ...] = ()
    can_restore: bool = False
    in_undo: bool = False


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitChangeInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitChangeInfo: a recorded change with the diff of each of its entries."""

    record: ToolkitHistoryRecordInfo
    entries: tuple[ToolkitEntryChangeInfo, ...] = ()
    can_undo: bool = False


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitUndoResult:
    """AgentsToolkit.Domain.Toolkit.ToolkitUndoResult: the toolkit after an undo's pass, and the entries it left."""

    info: ToolkitInfo
    left: tuple[str, ...] = ()
    """The entries changed again after the change (`kind/name`)."""


register(ToolkitDiffLine, (Field("kind", "kind", enum_of(ToolkitDiffLineKind)), Field("text", "text", STR)))

register(
    ToolkitDiffHunk,
    (
        Field("old_start", "oldStart", INT),
        Field("new_start", "newStart", INT),
        Field("lines", "lines", list_of(obj(ToolkitDiffLine))),
    ),
)

register(
    ToolkitTextDiff,
    (
        Field("kind", "kind", enum_of(ToolkitTextKind)),
        Field("name", "name", STR),
        Field("change", "change", enum_of(ToolkitHistoryChange)),
        Field("hunks", "hunks", list_of(obj(ToolkitDiffHunk))),
        Field("binary", "binary", BOOL),
        Field("old_size", "oldSize", opt(INT)),
        Field("new_size", "newSize", opt(INT)),
        Field("only_line_endings", "onlyLineEndings", BOOL),
    ),
)

register(
    ToolkitHistoryFolder,
    (Field("id", "id", STR), Field("subscription", "subscription", STR), Field("machine", "machine", opt(STR))),
)

register(
    ToolkitHistoryEntryInfo,
    (
        Field("kind", "kind", enum_of(ToolkitKind)),
        Field("name", "name", STR),
        Field("change", "change", enum_of(ToolkitHistoryChange)),
        Field("origins", "origins", list_of(STR)),
    ),
)

register(
    ToolkitHistoryRecordInfo,
    (
        Field("id", "id", STR),
        Field("time", "time", DATETIME),
        Field("cause", "cause", enum_of(ToolkitHistoryCause)),
        Field("entries", "entries", list_of(obj(ToolkitHistoryEntryInfo))),
        Field("folders", "folders", list_of(obj(ToolkitHistoryFolder))),
    ),
)

register(
    ToolkitHistoryPageInfo,
    (Field("records", "records", list_of(obj(ToolkitHistoryRecordInfo))), Field("next", "next", opt(STR))),
)

register(
    ToolkitEntryChangeInfo,
    (
        Field("kind", "kind", enum_of(ToolkitKind)),
        Field("name", "name", STR),
        Field("change", "change", enum_of(ToolkitHistoryChange)),
        Field("texts", "texts", list_of(obj(ToolkitTextDiff))),
        Field("can_restore", "canRestore", BOOL),
        Field("in_undo", "inUndo", BOOL),
    ),
)

register(
    ToolkitChangeInfo,
    (
        Field("record", "record", obj(ToolkitHistoryRecordInfo)),
        Field("entries", "entries", list_of(obj(ToolkitEntryChangeInfo))),
        Field("can_undo", "canUndo", BOOL),
    ),
)

register(ToolkitUndoResult, (Field("info", "info", obj(ToolkitInfo)), Field("left", "left", list_of(STR))))
