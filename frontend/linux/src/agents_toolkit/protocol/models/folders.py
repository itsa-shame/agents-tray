"""The folder mappings: a local folder and its copy on a server, their state, the review of a new one and how a
conflict is resolved (docs/protocol/types.md; AgentsToolkit.Domain.Folders). The copies' own types, which only the local
backend asks of a server's (CopySetup, CopyRefs, RefMove, RefMovesOutcome), are left out."""

from __future__ import annotations

import enum
from dataclasses import dataclass
from datetime import datetime

from .._wire import BOOL, DATETIME, INT, STR, Codec, Field, enum_of, list_of, obj, opt, register, union_of


class FolderActivity(enum.StrEnum):
    """What a mapping's synchronization is doing; a client words a mapping by its problems first, then its conflicts,
    then this."""

    PREPARING = "preparing"
    FIRST_PASS = "firstPass"
    IN_STEP = "inStep"
    SYNCING = "syncing"
    PAUSED = "paused"
    STOPPED = "stopped"


class FolderSource(enum.StrEnum):
    """Which side of a folder mapping a synchronized change came from: this computer's folder, the copy on the
    server, or both in the same pass."""

    LOCAL = "local"
    SERVER = "server"
    BOTH = "both"


class FolderConflictKind(enum.StrEnum):
    BOTH_CHANGED = "bothChanged"
    BOTH_CREATED = "bothCreated"
    KINDS_DIFFER = "kindsDiffer"
    OTHER = "other"


class FolderEntryKind(enum.StrEnum):
    MISSING = "missing"
    FILE = "file"
    DIRECTORY = "directory"
    SYMLINK = "symlink"
    OTHER = "other"


class FolderKeep(enum.StrEnum):
    LOCAL = "local"
    SERVER = "server"


class FolderPreparation(enum.StrEnum):
    DOWNLOAD = "download"
    CONNECTING = "connecting"
    HISTORY = "history"


class FolderProblemKind(enum.StrEnum):
    DOWNLOAD = "download"
    UNSUPPORTED = "unsupported"
    DAEMON = "daemon"
    SESSION = "session"
    CONNECTION = "connection"
    SCAN = "scan"
    TRANSITION = "transition"
    HALTED = "halted"
    GIT_MISSING = "gitMissing"
    HISTORY = "history"
    DIVERGED = "diverged"
    HISTORY_WAITS = "historyWaits"


class FolderRefusal(enum.StrEnum):
    FOLDER_MISSING = "folderMissing"
    LINE_ENDINGS_NEEDED = "lineEndingsNeeded"
    UNCOMMITTED_CHANGES = "uncommittedChanges"
    INVALID_IGNORE = "invalidIgnore"
    GIT_FAILED = "gitFailed"


class LineEndingChoice(enum.StrEnum):
    """AgentsToolkit.Domain.Config.Machines.LineEndingChoice: what a mapping does about a working tree with CRLF endings,
    asked once."""

    NONE = "none"
    LF = "lf"
    CRLF = "crlf"


@dataclass(frozen=True, slots=True, kw_only=True)
class CrlfFacts:
    """A repository whose working tree has CRLF endings git stores as LF: how many files, and whether uncommitted
    changes keep `lf` from being chosen."""

    files: int
    uncommitted: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderAnswers:
    """The answers to a FolderReview (folders.map): the own patterns, and `lf` or `crlf` when the review had CRLF facts,
    else `none`."""

    ignores: tuple[str, ...]
    line_endings: LineEndingChoice


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderSide:
    """One side of a conflict: what its path is there now (`digest`: a file's content hash)."""

    kind: FolderEntryKind
    digest: str | None = None
    executable: bool = False


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderConflict:
    """A path the two sides changed in different ways (relative to the folder, `/` between its parts)."""

    path: str
    kind: FolderConflictKind
    local: FolderSide
    server: FolderSide


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderProblem:
    """A mapping's problem, typed; `detail` is the raw text behind it, never prose. `path`: a scan or transition
    problem's; `ref`, `local`, `server`: a diverged ref and its values on each side."""

    kind: FolderProblemKind
    detail: str
    path: str | None = None
    ref: str | None = None
    local: str | None = None
    server: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderProgress:
    """How far a download or a pass has come, and of how many when that is known."""

    files: int
    bytes: int
    total_files: int | None = None
    total_bytes: int | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderResolution:
    """How one conflict is resolved (folders.resolve): a file conflict by its `path`, or a diverged ref by its `ref`
    (exactly one of the two)."""

    keep: FolderKeep
    path: str | None = None
    ref: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderReview:
    """What a new mapping would do, for the user to confirm before the first pass (folders.map without answers, or a
    launch's folderNotMapped)."""

    machine_id: str
    local_folder: str
    repository: bool
    git_ignores: tuple[str, ...] = ()
    ignores: tuple[str, ...] = ()
    ignored_now: tuple[str, ...] = ()
    crlf: CrlfFacts | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderState:
    """A folder mapping as the clients see it (folders.list, folders.changed): the local folder, its copy on the server
    (a full POSIX path), what its synchronization does, its conflicts and problems, and what is not synchronized."""

    machine_id: str
    local_folder: str
    server_folder: str
    activity: FolderActivity
    preparing: FolderPreparation | None = None
    progress: FolderProgress | None = None
    conflicts: tuple[FolderConflict, ...] = ()
    problems: tuple[FolderProblem, ...] = ()
    git_ignores: tuple[str, ...] = ()
    ignores: tuple[str, ...] = ()
    line_endings: LineEndingChoice = LineEndingChoice.NONE
    repository: bool = False
    exchanged_at: datetime | None = None
    synced_at: datetime | None = None
    synced_from: FolderSource | None = None
    history_moved_at: datetime | None = None
    history_moved_from: FolderSource | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MutagenSessionInfo:
    """One of the daemon's sessions in Mutagen's own words (folders.mutagen), with the mapping it keeps in step;
    a session no mapping owns names none."""

    name: str
    identifier: str
    status: str
    machine_id: str | None = None
    local_folder: str | None = None
    paused: bool = False
    server_connected: bool = False
    successful_cycles: int = 0
    conflicts: int = 0
    local_files: int = 0
    local_bytes: int = 0
    server_files: int = 0
    server_bytes: int = 0
    last_error: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MutagenInfo:
    """Mutagen as this computer has it (folders.mutagen): its version, whether it is downloaded, its daemon and the
    daemon's sessions."""

    version: str
    installed: bool = False
    executable: str = ""
    data_folder: str = ""
    daemon_running: bool = False
    sessions: tuple[MutagenSessionInfo, ...] = ()
    error: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FoldersChange:
    """The mappings changed (folders.changed): every mapping as folders.list gives them now."""

    folders: tuple[FolderState, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderMapOutcomeReview:
    """Asked without answers: what the mapping would do; nothing was stored or run."""

    folder: FolderReview


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderMapOutcomeMapped:
    """The mapping is stored (or was already): its state now; its first pass goes on in the background."""

    folder: FolderState


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderMapOutcomeRefused:
    """No mapping was made and nothing was changed; `detail` is the raw text behind it (the pattern, git's message)."""

    reason: FolderRefusal
    detail: str


type FolderMapOutcome = FolderMapOutcomeReview | FolderMapOutcomeMapped | FolderMapOutcomeRefused


FOLDER_MAP_OUTCOME_CODEC: Codec[FolderMapOutcome] = union_of(
    {
        "review": FolderMapOutcomeReview,
        "mapped": FolderMapOutcomeMapped,
        "refused": FolderMapOutcomeRefused,
    }
)


register(
    CrlfFacts,
    (
        Field("files", "files", INT),
        Field("uncommitted", "uncommitted", BOOL),
    ),
)


register(
    FolderAnswers,
    (
        Field("ignores", "ignores", list_of(STR)),
        Field("line_endings", "lineEndings", enum_of(LineEndingChoice)),
    ),
)


register(
    FolderSide,
    (
        Field("kind", "kind", enum_of(FolderEntryKind)),
        Field("digest", "digest", opt(STR)),
        Field("executable", "executable", BOOL),
    ),
)


register(
    FolderConflict,
    (
        Field("path", "path", STR),
        Field("kind", "kind", enum_of(FolderConflictKind)),
        Field("local", "local", obj(FolderSide)),
        Field("server", "server", obj(FolderSide)),
    ),
)


register(
    FolderProblem,
    (
        Field("kind", "kind", enum_of(FolderProblemKind)),
        Field("detail", "detail", STR),
        Field("path", "path", opt(STR)),
        Field("ref", "ref", opt(STR)),
        Field("local", "local", opt(STR)),
        Field("server", "server", opt(STR)),
    ),
)


register(
    FolderProgress,
    (
        Field("files", "files", INT),
        Field("bytes", "bytes", INT),
        Field("total_files", "totalFiles", opt(INT)),
        Field("total_bytes", "totalBytes", opt(INT)),
    ),
)


register(
    FolderResolution,
    (
        Field("keep", "keep", enum_of(FolderKeep)),
        Field("path", "path", opt(STR)),
        Field("ref", "ref", opt(STR)),
    ),
)


register(
    FolderReview,
    (
        Field("machine_id", "machineId", STR),
        Field("local_folder", "localFolder", STR),
        Field("repository", "repository", BOOL),
        Field("git_ignores", "gitIgnores", list_of(STR)),
        Field("ignores", "ignores", list_of(STR)),
        Field("ignored_now", "ignoredNow", list_of(STR)),
        Field("crlf", "crlf", opt(obj(CrlfFacts))),
    ),
)


register(
    FolderState,
    (
        Field("machine_id", "machineId", STR),
        Field("local_folder", "localFolder", STR),
        Field("server_folder", "serverFolder", STR),
        Field("activity", "activity", enum_of(FolderActivity)),
        Field("preparing", "preparing", opt(enum_of(FolderPreparation))),
        Field("progress", "progress", opt(obj(FolderProgress))),
        Field("conflicts", "conflicts", list_of(obj(FolderConflict))),
        Field("problems", "problems", list_of(obj(FolderProblem))),
        Field("git_ignores", "gitIgnores", list_of(STR)),
        Field("ignores", "ignores", list_of(STR)),
        Field("line_endings", "lineEndings", enum_of(LineEndingChoice)),
        Field("repository", "repository", BOOL),
        Field("exchanged_at", "exchangedAt", opt(DATETIME)),
        Field("synced_at", "syncedAt", opt(DATETIME)),
        Field("synced_from", "syncedFrom", opt(enum_of(FolderSource))),
        Field("history_moved_at", "historyMovedAt", opt(DATETIME)),
        Field("history_moved_from", "historyMovedFrom", opt(enum_of(FolderSource))),
    ),
)


register(
    MutagenSessionInfo,
    (
        Field("name", "name", STR),
        Field("identifier", "identifier", STR),
        Field("status", "status", STR),
        Field("machine_id", "machineId", opt(STR)),
        Field("local_folder", "localFolder", opt(STR)),
        Field("paused", "paused", BOOL),
        Field("server_connected", "serverConnected", BOOL),
        Field("successful_cycles", "successfulCycles", INT),
        Field("conflicts", "conflicts", INT),
        Field("local_files", "localFiles", INT),
        Field("local_bytes", "localBytes", INT),
        Field("server_files", "serverFiles", INT),
        Field("server_bytes", "serverBytes", INT),
        Field("last_error", "lastError", opt(STR)),
    ),
)


register(
    MutagenInfo,
    (
        Field("version", "version", STR),
        Field("installed", "installed", BOOL),
        Field("executable", "executable", STR),
        Field("data_folder", "dataFolder", STR),
        Field("daemon_running", "daemonRunning", BOOL),
        Field("sessions", "sessions", list_of(obj(MutagenSessionInfo))),
        Field("error", "error", opt(STR)),
    ),
)


register(
    FoldersChange,
    (Field("folders", "folders", list_of(obj(FolderState))),),
)


register(
    FolderMapOutcomeReview,
    (Field("folder", "folder", obj(FolderReview)),),
)


register(
    FolderMapOutcomeMapped,
    (Field("folder", "folder", obj(FolderState)),),
)


register(
    FolderMapOutcomeRefused,
    (
        Field("reason", "reason", enum_of(FolderRefusal)),
        Field("detail", "detail", STR),
    ),
)
