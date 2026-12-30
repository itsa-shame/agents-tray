"""The shared memory (docs/protocol/types.md: MemoryInfo, MachineMemory, the import's; AgentsToolkit.Domain.Memory): the
store on this computer, a server's part of it, and the agents' own notes imported into it."""

from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime

from .._wire import BOOL, DATETIME, INT, STR, Field, enum_of, list_of, obj, opt, register
from .enums import AgentKind, MemoryDiffLineKind, MemoryProblem, MemoryState, MemoryWriterKind

ALL_PROJECTS = "_global"
"""The store's own project for what holds in every project: notes that are about no project go there."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryInfo:
    """AgentsToolkit.Domain.Memory.MemoryInfo: the shared memory's store as this computer has it (memory.info,
    memory.setEnabled, memory.changed): one store for every connected subscription, downloaded when shared memory is
    first enabled and run by the backend in the tray's own data folder."""

    version: str
    enabled: bool = False
    """The setting: shared memory is wanted on this computer."""
    state: MemoryState = MemoryState.OFF
    installed: bool = False
    """Whether that version is downloaded and unpacked here."""
    executable: str = ""
    data_folder: str = ""
    url: str | None = None
    """The store's address on this computer while it runs (loopback only)."""
    downloaded_bytes: int | None = None
    download_bytes: int | None = None
    data_bytes: int | None = None
    """The data folder's size; only memory.info measures it."""
    problem: MemoryProblem | None = None
    error: str | None = None
    """The store's or the system's own words for the failure."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineMemory:
    """AgentsToolkit.Domain.Memory.MachineMemory: what a server has of the shared memory: the store's build its agents run
    as a client, whether it holds the link to this computer's store, and whether that store answers there now."""

    version: str | None = None
    connected: bool = False
    reachable: bool = False
    archive: str | None = None
    error: str | None = None
    """Why the last step for this machine failed (an upload, a key, the link)."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryImportGroup:
    """AgentsToolkit.Domain.Memory.MemoryImportGroup: notes of an agent's own memory that can be imported
    (memory.importPreview): the notes of one type that one agent keeps for one project, counted."""

    agent: AgentKind
    project: str
    """The store's project the notes would go to; ALL_PROJECTS for notes that are about no project."""
    type: str
    """The agent's type of the notes. Claude Code: user, feedback, project, reference; Codex: summary, handbook,
    session; Antigravity: knowledge; other for notes that name none."""
    notes: int = 0
    new: int = 0
    """How many of them were not imported yet, or changed since they were."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryImportChoice:
    """AgentsToolkit.Domain.Memory.MemoryImportChoice: a group chosen for memory.import."""

    agent: AgentKind
    project: str
    type: str


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryImportResult:
    """AgentsToolkit.Domain.Memory.MemoryImportResult: what memory.import did."""

    written: int = 0
    unchanged: int = 0
    failed: int = 0
    error: str | None = None
    """What the store said about the first note it did not take."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryWriter:
    """AgentsToolkit.Domain.Memory.MemoryWriter: who wrote a version of a page; what is not known is None."""

    kind: MemoryWriterKind = MemoryWriterKind.UNKNOWN
    agent: AgentKind | None = None
    """The agent that wrote it; of an import, the agent whose notes were imported."""
    account_id: str | None = None
    session_id: str | None = None
    machine_id: str | None = None
    """The server the agent ran on; None for this computer."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryPageInfo:
    """AgentsToolkit.Domain.Memory.MemoryPageInfo: a page in the browser's list (memory.pages)."""

    workspace: str
    project: str
    path: str
    title: str
    kind: str
    added: datetime
    added_by: MemoryWriter
    changed: datetime
    changed_by: MemoryWriter
    versions: int = 1
    snippet: str | None = None
    """The text around a search's first match."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryPageVersion:
    """AgentsToolkit.Domain.Memory.MemoryPageVersion."""

    id: str
    time: datetime
    writer: MemoryWriter
    characters: int = 0


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryPageText:
    """AgentsToolkit.Domain.Memory.MemoryPageText: a page opened (memory.page), its versions newest first."""

    body: str
    versions: tuple[MemoryPageVersion, ...] = ()
    version_id: str = ""
    """The version `body` is of: an edit names it."""
    can_edit: bool = False
    """False for the store's own reports, which it writes anew every day."""


@dataclass(frozen=True, slots=True, kw_only=True)
class MemoryDiffLine:
    """AgentsToolkit.Domain.Memory.MemoryDiffLine: a line of what a version changed (memory.pageDiff)."""

    kind: MemoryDiffLineKind
    text: str = ""


register(
    MemoryWriter,
    (
        Field("kind", "kind", enum_of(MemoryWriterKind)),
        Field("agent", "agent", opt(enum_of(AgentKind))),
        Field("account_id", "accountId", opt(STR)),
        Field("session_id", "sessionId", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    MemoryPageInfo,
    (
        Field("workspace", "workspace", STR),
        Field("project", "project", STR),
        Field("path", "path", STR),
        Field("title", "title", STR),
        Field("kind", "kind", STR),
        Field("added", "added", DATETIME),
        Field("added_by", "addedBy", obj(MemoryWriter)),
        Field("changed", "changed", DATETIME),
        Field("changed_by", "changedBy", obj(MemoryWriter)),
        Field("versions", "versions", INT),
        Field("snippet", "snippet", opt(STR)),
    ),
)


register(
    MemoryPageVersion,
    (
        Field("id", "id", STR),
        Field("time", "time", DATETIME),
        Field("writer", "writer", obj(MemoryWriter)),
        Field("characters", "characters", INT),
    ),
)


register(
    MemoryPageText,
    (
        Field("body", "body", STR),
        Field("versions", "versions", list_of(obj(MemoryPageVersion))),
        Field("version_id", "versionId", STR),
        Field("can_edit", "canEdit", BOOL),
    ),
)


register(
    MemoryDiffLine,
    (
        Field("kind", "kind", enum_of(MemoryDiffLineKind)),
        Field("text", "text", STR),
    ),
)


register(
    MemoryInfo,
    (
        Field("version", "version", STR),
        Field("enabled", "enabled", BOOL),
        Field("state", "state", enum_of(MemoryState)),
        Field("installed", "installed", BOOL),
        Field("executable", "executable", STR),
        Field("data_folder", "dataFolder", STR),
        Field("url", "url", opt(STR)),
        Field("downloaded_bytes", "downloadedBytes", opt(INT)),
        Field("download_bytes", "downloadBytes", opt(INT)),
        Field("data_bytes", "dataBytes", opt(INT)),
        Field("problem", "problem", opt(enum_of(MemoryProblem))),
        Field("error", "error", opt(STR)),
    ),
)


register(
    MachineMemory,
    (
        Field("version", "version", opt(STR)),
        Field("connected", "connected", BOOL),
        Field("reachable", "reachable", BOOL),
        Field("archive", "archive", opt(STR)),
        Field("error", "error", opt(STR)),
    ),
)


register(
    MemoryImportGroup,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("project", "project", STR),
        Field("type", "type", STR),
        Field("notes", "notes", INT),
        Field("new", "new", INT),
    ),
)


register(
    MemoryImportChoice,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("project", "project", STR),
        Field("type", "type", STR),
    ),
)


register(
    MemoryImportResult,
    (
        Field("written", "written", INT),
        Field("unchanged", "unchanged", INT),
        Field("failed", "failed", INT),
        Field("error", "error", opt(STR)),
    ),
)
