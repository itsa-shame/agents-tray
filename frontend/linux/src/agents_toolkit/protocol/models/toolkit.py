"""The shared toolkit (docs/protocol/types.md: ToolkitInfo and the types after it; AgentsToolkit.Domain.Toolkit): one set
of skills, rules, subagents and MCP servers kept in step across the connected subscriptions."""

from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime

from .._wire import BOOL, DATETIME, INT, STR, Field, enum_of, list_of, obj, opt, register
from .enums import NotHereReason, ToolkitChangeKind, ToolkitKind, ToolkitNoteKind, ToolkitVariantKind


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitCount:
    """AgentsToolkit.Domain.Toolkit.ToolkitCount: how many entries of a kind the toolkit's set holds."""

    kind: ToolkitKind
    count: int = 0


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitFolderInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitFolderInfo: a connected subscription's folder in the toolkit."""

    folder: str
    """Its id in the toolkit: the machine (`local` for this computer) and the subscription, as `local/work`."""
    machine_id: str | None = None
    account_id: str
    unread: str | None = None
    """Why the last pass left it out; None when it took part."""
    failed: int = 0
    """How many entries it could not write at the last pass."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitVariantInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitVariantInfo: one answer to a conflict."""

    id: str
    folders: tuple[str, ...] = ()
    """The folders that hold or made it, as `local/work`; `toolkit` for the set's own value."""
    kind: ToolkitVariantKind = ToolkitVariantKind.VALUE
    text: str | None = None
    """The value to read; None for a removal or a restore."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitConflictInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitConflictInfo: what a pass cannot decide alone, until a variant is chosen."""

    id: str
    """Names it in a choice: the entry's `kind/name`, or `removed:<folder>`."""
    variants: tuple[ToolkitVariantInfo, ...] = ()
    kind: ToolkitKind | None = None
    name: str | None = None
    removed_in: str | None = None
    """The folder that lost many entries at once; None for an entry's conflict."""
    keys: tuple[str, ...] = ()
    """A mass removal's entries, as `kind/name`."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitInfo: the shared toolkit as this computer has it (toolkit.info,
    toolkit.changed)."""

    enabled: bool = False
    busy: bool = False
    """A pass is going on."""
    counts: tuple[ToolkitCount, ...] = ()
    folders: tuple[ToolkitFolderInfo, ...] = ()
    conflicts: tuple[ToolkitConflictInfo, ...] = ()
    foreign: tuple[str, ...] = ()
    """The linked servers, by machine id, whose folders follow another computer's toolkit."""
    last_pass: datetime | None = None
    error: str | None = None
    """Why the last pass could not run at all."""
    last_change: str | None = None
    """The id of the newest change in the history; a client reloads the history it shows when this changes."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitNote:
    """AgentsToolkit.Domain.Toolkit.ToolkitNote: one thing a preview tells about an entry, with its own detail."""

    kind: ToolkitNoteKind
    detail: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitChange:
    """AgentsToolkit.Domain.Toolkit.ToolkitChange: one entry a merge would change in a folder."""

    kind: ToolkitKind
    name: str
    change: ToolkitChangeKind
    not_here: NotHereReason | None = None
    """Why it would not be written there after all; None when it would."""
    notes: tuple[ToolkitNote, ...] = ()


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitFolderChanges:
    """AgentsToolkit.Domain.Toolkit.ToolkitFolderChanges: what a merge would change in one folder."""

    folder: str
    changes: tuple[ToolkitChange, ...] = ()


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitPreviewInfo:
    """AgentsToolkit.Domain.Toolkit.ToolkitPreviewInfo: what a merge would do, nothing written (toolkit.mergePreview)."""

    conflicts: tuple[ToolkitConflictInfo, ...] = ()
    changes: tuple[ToolkitFolderChanges, ...] = ()
    unread: tuple[ToolkitFolderInfo, ...] = ()
    """The folders left out, each with why."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ToolkitMergeResult:
    """AgentsToolkit.Domain.Toolkit.ToolkitMergeResult: what the first merge did (toolkit.enable)."""

    done: bool
    """False when a conflict was left without a choice: nothing was written."""
    conflicts: tuple[ToolkitConflictInfo, ...] = ()
    info: ToolkitInfo | None = None


register(ToolkitCount, (Field("kind", "kind", enum_of(ToolkitKind)), Field("count", "count", INT)))

register(
    ToolkitFolderInfo,
    (
        Field("folder", "folder", STR),
        Field("machine_id", "machineId", opt(STR)),
        Field("account_id", "accountId", STR),
        Field("unread", "unread", opt(STR)),
        Field("failed", "failed", INT),
    ),
)

register(
    ToolkitVariantInfo,
    (
        Field("id", "id", STR),
        Field("folders", "folders", list_of(STR)),
        Field("kind", "kind", enum_of(ToolkitVariantKind)),
        Field("text", "text", opt(STR)),
    ),
)

register(
    ToolkitConflictInfo,
    (
        Field("id", "id", STR),
        Field("variants", "variants", list_of(obj(ToolkitVariantInfo))),
        Field("kind", "kind", opt(enum_of(ToolkitKind))),
        Field("name", "name", opt(STR)),
        Field("removed_in", "removedIn", opt(STR)),
        Field("keys", "keys", list_of(STR)),
    ),
)

register(
    ToolkitInfo,
    (
        Field("enabled", "enabled", BOOL),
        Field("busy", "busy", BOOL),
        Field("counts", "counts", list_of(obj(ToolkitCount))),
        Field("folders", "folders", list_of(obj(ToolkitFolderInfo))),
        Field("conflicts", "conflicts", list_of(obj(ToolkitConflictInfo))),
        Field("foreign", "foreign", list_of(STR)),
        Field("last_pass", "lastPass", opt(DATETIME)),
        Field("error", "error", opt(STR)),
        Field("last_change", "lastChange", opt(STR)),
    ),
)

register(ToolkitNote, (Field("kind", "kind", enum_of(ToolkitNoteKind)), Field("detail", "detail", opt(STR))))

register(
    ToolkitChange,
    (
        Field("kind", "kind", enum_of(ToolkitKind)),
        Field("name", "name", STR),
        Field("change", "change", enum_of(ToolkitChangeKind)),
        Field("not_here", "notHere", opt(enum_of(NotHereReason))),
        Field("notes", "notes", list_of(obj(ToolkitNote))),
    ),
)

register(
    ToolkitFolderChanges,
    (Field("folder", "folder", STR), Field("changes", "changes", list_of(obj(ToolkitChange)))),
)

register(
    ToolkitPreviewInfo,
    (
        Field("conflicts", "conflicts", list_of(obj(ToolkitConflictInfo))),
        Field("changes", "changes", list_of(obj(ToolkitFolderChanges))),
        Field("unread", "unread", list_of(obj(ToolkitFolderInfo))),
    ),
)

register(
    ToolkitMergeResult,
    (
        Field("done", "done", BOOL),
        Field("conflicts", "conflicts", list_of(obj(ToolkitConflictInfo))),
        Field("info", "info", opt(obj(ToolkitInfo))),
    ),
)
