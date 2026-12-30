"""The protocol's enums (docs/protocol/types.md, Enums), kept in step with the C# Domain's by hand."""

from __future__ import annotations

import enum

from .._wire import register_flags


class AccountError(enum.StrEnum):
    NAME_REQUIRED = "nameRequired"
    NAME_TOO_LONG = "nameTooLong"
    NAME_TAKEN = "nameTaken"
    NOT_FOUND = "notFound"
    MAIN_IMMUTABLE = "mainImmutable"


class AgentKind(enum.StrEnum):
    CLAUDE = "claude"
    CODEX = "codex"
    ANTIGRAVITY = "antigravity"


class AutomationPermission(enum.StrEnum):
    GRANTED = "granted"
    DENIED = "denied"
    NOT_DETERMINED = "notDetermined"
    NOT_RUNNING = "notRunning"
    NO_ANSWER = "noAnswer"
    FAILED = "failed"


class BrowserKind(enum.StrEnum):
    """A browser the tray opens a subscription's profile in: the two Claude in Chrome supports."""

    CHROME = "chrome"
    EDGE = "edge"


class ExistingInstallKind(enum.StrEnum):
    """AgentsToolkit.Domain.Machines.ExistingInstallKind: what a server part found on a server is to this tray."""

    CURRENT = "current"
    OLDER = "older"
    NEWER = "newer"
    INCOMPLETE = "incomplete"
    FOREIGN = "foreign"
    BROKEN = "broken"


class HotkeyAction(enum.StrEnum):
    TOGGLE_CARD = "toggleCard"
    NEW_AGENT = "newAgent"
    HISTORY = "history"


class HotkeyModifiers(enum.IntFlag):
    NONE = 0
    WIN = 1
    CTRL = 2
    ALT = 4
    SHIFT = 8


class InstallMethod(enum.StrEnum):
    NATIVE = "native"
    NPM = "npm"
    BUN = "bun"
    LEGACY_LOCAL = "legacyLocal"
    HOMEBREW = "homebrew"
    WIN_GET = "winGet"
    SYSTEM_PACKAGE = "systemPackage"
    STANDALONE = "standalone"
    SCRIPT = "script"
    OTHER = "other"


class Language(enum.StrEnum):
    EN = "en"
    RU = "ru"


class LaunchAppKind(enum.StrEnum):
    TERMINAL = "terminal"
    VS_CODE = "vsCode"
    JET_BRAINS = "jetBrains"
    NEOVIM = "neovim"


class LaunchHelperState(enum.StrEnum):
    NOT_NEEDED = "notNeeded"
    MISSING = "missing"
    OUTDATED = "outdated"
    INSTALLED = "installed"


class PromptOutcome(enum.StrEnum):
    TYPED = "typed"
    FOLDED = "folded"
    WAITING = "waiting"
    NOT_TYPED = "notTyped"
    NOT_OPENED = "notOpened"
    UNSUPPORTED = "unsupported"
    SENT = "sent"


class LaunchSettlement(enum.StrEnum):
    OPENED = "opened"
    DROPPED = "dropped"
    TIMED_OUT = "timedOut"


class LimitWindow(enum.StrEnum):
    FIVE_HOUR = "fiveHour"
    WEEKLY = "weekly"
    MONTHLY = "monthly"


class MachineConnectionState(enum.StrEnum):
    """How the local backend's link to a server stands (MachineConnection)."""

    CONNECTING = "connecting"
    CONNECTED = "connected"
    UNREACHABLE = "unreachable"
    NEEDS_UPDATE = "needsUpdate"


class RootAccess(enum.StrEnum):
    """AgentsToolkit.Domain.Machines.RootAccess: how the setup login reaches root on the server, as the probe found it."""

    ROOT = "root"
    SUDO_NO_PASSWORD = "sudoNoPassword"
    SUDO_PASSWORD = "sudoPassword"


class ServerArchitecture(enum.StrEnum):
    """AgentsToolkit.Domain.Machines.ServerArchitecture: the server architectures the server part is built for."""

    X64 = "x64"
    ARM64 = "arm64"


class ServerProblem(enum.StrEnum):
    """Why a server's backend could not be reached through `ssh ... relay` (a machine's connection state)."""

    SSH_MISSING = "sshMissing"
    HOST_KEY_UNKNOWN = "hostKeyUnknown"
    HOST_KEY_CHANGED = "hostKeyChanged"
    AUTHENTICATION_FAILED = "authenticationFailed"
    UNREACHABLE = "unreachable"
    NOT_INSTALLED = "notInstalled"
    OTHER_PROTOCOL = "otherProtocol"
    OTHER_BUILD = "otherBuild"
    FAILED = "failed"


class SessionStatus(enum.StrEnum):
    UNKNOWN = "unknown"
    BUSY = "busy"
    IDLE = "idle"
    WAITING = "waiting"


class SetupAuth(enum.StrEnum):
    """AgentsToolkit.Domain.Machines.SetupAuth: how the setup login of the Add machine form proves itself."""

    PASSWORD = "password"
    KEY_FILE = "keyFile"
    SSH_CONFIG = "sshConfig"


class SetupFailureReason(enum.StrEnum):
    """AgentsToolkit.Domain.Machines.SetupFailureReason: why a host-key read, a probe or a run failed, for each client to
    word in its own texts."""

    SSH_MISSING = "sshMissing"
    HOST_KEY_UNKNOWN = "hostKeyUnknown"
    HOST_KEY_CHANGED = "hostKeyChanged"
    AUTHENTICATION_FAILED = "authenticationFailed"
    PASSWORD_EXPIRED = "passwordExpired"
    UNREACHABLE = "unreachable"
    SUDO_MISSING = "sudoMissing"
    SUDO_PASSWORD_NEEDED = "sudoPasswordNeeded"
    WRONG_PASSWORD = "wrongPassword"
    NOT_ALLOWED = "notAllowed"
    REQUIRE_TTY = "requireTty"
    UNSUPPORTED_OS = "unsupportedOs"
    UNSUPPORTED_ARCHITECTURE = "unsupportedArchitecture"
    OLD_GLIBC = "oldGlibc"
    LOW_SPACE = "lowSpace"
    SERVICE_USER_TAKEN = "serviceUserTaken"
    FOREIGN_INSTALL = "foreignInstall"
    NEWER_INSTALL = "newerInstall"
    BROKEN_INSTALL = "brokenInstall"
    NOT_INSTALLED = "notInstalled"
    ARCHIVE_MISSING = "archiveMissing"
    ARCHIVE_DAMAGED = "archiveDamaged"
    STEP_FAILED = "stepFailed"
    BUILD_MISMATCH = "buildMismatch"
    VERIFY_FAILED = "verifyFailed"
    HELPER_REFUSED = "helperRefused"
    SESSION_EXPIRED = "sessionExpired"
    BUSY = "busy"
    CANCELLED = "cancelled"
    FAILED = "failed"


class SetupStep(enum.StrEnum):
    """AgentsToolkit.Domain.Machines.SetupStep: the steps of a setup, an update and a clean, as machines.progress names
    them."""

    PROBE = "probe"
    PREPARE = "prepare"
    PACKAGES = "packages"
    SERVICE_USER = "serviceUser"
    LINGER = "linger"
    HELPER = "helper"
    UPLOAD = "upload"
    AGENT = "agent"
    RECORD = "record"
    VERIFY = "verify"
    CLEAN = "clean"
    CONFIRM = "confirm"


class StepState(enum.StrEnum):
    """AgentsToolkit.Domain.Machines.StepState: where a step of a run is."""

    RUNNING = "running"
    DONE = "done"
    SKIPPED = "skipped"
    UNAVAILABLE = "unavailable"
    FAILED = "failed"


class SwitchBlock(enum.StrEnum):
    HOMEBREW_KEEPS_NEWEST = "homebrewKeepsNewest"
    SYSTEM_PACKAGE = "systemPackage"
    UNKNOWN_INSTALL = "unknownInstall"
    TOOL_MISSING = "toolMissing"


class StopAction(enum.StrEnum):
    CLOSE_TAB = "closeTab"
    CLOSE_WINDOW = "closeWindow"


class TerminalTarget(enum.StrEnum):
    NEW_WINDOW = "newWindow"
    NEW_TAB = "newTab"


class TileColor(enum.StrEnum):
    NONE = "none"
    RED = "red"
    ORANGE = "orange"
    YELLOW = "yellow"
    GREEN = "green"
    TEAL = "teal"
    BLUE = "blue"
    PURPLE = "purple"
    PINK = "pink"
    GRAY = "gray"


class TileMode(enum.StrEnum):
    ROW = "row"
    TWO_ROWS = "twoRows"
    LIST = "list"


register_flags(
    HotkeyModifiers,
    (
        ("none", HotkeyModifiers.NONE),
        ("win", HotkeyModifiers.WIN),
        ("ctrl", HotkeyModifiers.CTRL),
        ("alt", HotkeyModifiers.ALT),
        ("shift", HotkeyModifiers.SHIFT),
    ),
)


class SyncDirection(enum.StrEnum):
    """Which way a sync with the agent's master copies."""

    FROM_MASTER = "fromMaster"
    TO_MASTER = "toMaster"


class SyncChangeKind(enum.StrEnum):
    """What a sync does to one file (or value) of the target."""

    ADDED = "added"
    REPLACED = "replaced"
    REMOVED = "removed"


class MemoryState(enum.StrEnum):
    """AgentsToolkit.Domain.Memory.MemoryState: where the shared memory's store stands on this computer."""

    OFF = "off"
    DOWNLOADING = "downloading"
    STARTING = "starting"
    RUNNING = "running"
    FAILED = "failed"


class MemoryWriterKind(enum.StrEnum):
    """AgentsToolkit.Domain.Memory.MemoryWriterKind: who wrote a version of a page, as far as it is known."""

    UNKNOWN = "unknown"
    AGENT = "agent"
    IMPORT = "import"
    USER = "user"
    STORE = "store"


class MemoryDiffLineKind(enum.StrEnum):
    """AgentsToolkit.Domain.Memory.MemoryDiffLineKind; GAP: unchanged lines left out between two changes."""

    CONTEXT = "context"
    ADDED = "added"
    REMOVED = "removed"
    GAP = "gap"


class MemorySaveOutcome(enum.StrEnum):
    """AgentsToolkit.Domain.Memory.MemorySaveOutcome; CONFLICT: the page was changed or removed since it was read, and
    nothing was written."""

    SAVED = "saved"
    CONFLICT = "conflict"


class MemoryProblem(enum.StrEnum):
    """AgentsToolkit.Domain.Memory.MemoryProblem: why the shared memory's store is not running; the client words each."""

    UNSUPPORTED = "unsupported"
    DOWNLOAD = "download"
    HASH_MISMATCH = "hashMismatch"
    INSTALL = "install"
    SETUP = "setup"
    START = "start"


class ToolkitKind(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitKind: what the shared toolkit keeps in step, in this order."""

    SKILLS = "skills"
    RULES = "rules"
    AGENTS = "agents"
    SERVERS = "servers"


class ToolkitVariantKind(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitVariantKind: what choosing a conflict's variant does."""

    VALUE = "value"
    REMOVED = "removed"
    RESTORE = "restore"


class ToolkitChangeKind(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitChangeKind: what a merge would do to an entry in a folder."""

    ADDED = "added"
    REPLACED = "replaced"
    REMOVED = "removed"


class NotHereReason(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.NotHereReason: why an entry is not written into a folder after all."""

    UNSUPPORTED = "unsupported"
    PROTECTED = "protected"
    OTHER_OS = "otherOs"


class ToolkitHistoryCause(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitHistoryCause: what made a recorded change of the toolkit's set."""

    STARTED = "started"
    PASS = "pass"
    MERGE = "merge"
    JOIN = "join"
    RESOLVE = "resolve"
    RESTORE = "restore"
    UNDO = "undo"
    OFF = "off"


class ToolkitHistoryChange(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitHistoryChange: what a change did to one entry, or to one part of it."""

    ADDED = "added"
    CHANGED = "changed"
    REMOVED = "removed"


class ToolkitTextKind(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitTextKind: which part of an entry a text of its diff is."""

    FILE = "file"
    BODY = "body"
    INSTRUCTIONS = "instructions"
    SETTINGS = "settings"
    NATIVE = "native"
    HIDDEN_NATIVE = "hiddenNative"


class ToolkitDiffLineKind(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitDiffLineKind."""

    CONTEXT = "context"
    ADDED = "added"
    REMOVED = "removed"


class ToolkitNoteKind(enum.StrEnum):
    """AgentsToolkit.Domain.Toolkit.ToolkitNoteKind: what a preview tells about an entry its agent will not take as it
    is; the client words each."""

    AGENT_ONLY_FIELDS = "agentOnlyFields"
    SHELL_INJECTION = "shellInjection"
    AGENT_VARIABLES = "agentVariables"
    CODEX_METADATA = "codexMetadata"
    SCOPE_LOST = "scopeLost"
    TOO_LARGE = "tooLarge"
    UNSUPPORTED = "unsupported"
    PROTECTED = "protected"
