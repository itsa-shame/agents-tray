"""Skills, rules, MCP servers and instructions copied between subscriptions of different agents
(docs/protocol/types.md: TransferReport; AgentsTray.Domain.Transfer)."""

from __future__ import annotations

from dataclasses import dataclass

from .._wire import BOOL, STR, Field, enum_of, list_of, obj, opt, register
from .enums import SyncChangeKind, TransferKind, TransferNoteKind


@dataclass(frozen=True, slots=True, kw_only=True)
class TransferNote:
    """AgentsTray.Domain.Transfer.TransferNote: one thing a preview tells about an entry, with its own detail."""

    kind: TransferNoteKind
    detail: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class TransferChange:
    """AgentsTray.Domain.Transfer.TransferChange: one entry a transfer writes into the target folder (a skill, a rule,
    an MCP server or the instructions), by its name there, from one of the sources."""

    kind: TransferKind
    name: str
    """The skill's or rule's name, the server's name; empty for the instructions."""
    change: SyncChangeKind
    source_id: str
    skipped: bool = False
    """Not written: the notes say why."""
    notes: tuple[TransferNote, ...] = ()


@dataclass(frozen=True, slots=True, kw_only=True)
class TransferReport:
    """AgentsTray.Domain.Transfer.TransferReport: what a transfer between subscriptions would write (a preview) or
    wrote, and where what it replaced was copied first."""

    changes: tuple[TransferChange, ...] = ()
    backup_folder: str | None = None


register(
    TransferNote,
    (
        Field("kind", "kind", enum_of(TransferNoteKind)),
        Field("detail", "detail", opt(STR)),
    ),
)


register(
    TransferChange,
    (
        Field("kind", "kind", enum_of(TransferKind)),
        Field("name", "name", STR),
        Field("change", "change", enum_of(SyncChangeKind)),
        Field("source_id", "sourceId", STR),
        Field("skipped", "skipped", BOOL),
        Field("notes", "notes", list_of(obj(TransferNote))),
    ),
)


register(
    TransferReport,
    (
        Field("changes", "changes", list_of(obj(TransferChange))),
        Field("backup_folder", "backupFolder", opt(STR)),
    ),
)
