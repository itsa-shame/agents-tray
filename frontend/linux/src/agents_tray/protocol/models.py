# The protocol's types (docs/protocol/types.md), kept in step with the C# Protocol and Domain types by hand.
from __future__ import annotations

import enum
from collections.abc import Mapping
from dataclasses import dataclass
from datetime import datetime
from typing import override

from ._wire import (
    BOOL,
    DATETIME,
    FLOAT,
    INT,
    STR,
    Codec,
    Field,
    dict_of,
    enum_of,
    list_of,
    obj,
    opt,
    register,
    register_flags,
    union_of,
)

LOCAL_MACHINE_ID = "local"
"""This computer's machine id (MachineIds.Local): what an absent machineId means."""


def is_local_machine(machine_id: str | None) -> bool:
    """MachineIds.IsLocal: no machine id, or this computer's."""
    return machine_id is None or machine_id == LOCAL_MACHINE_ID


class AccountError(enum.StrEnum):
    NAME_REQUIRED = "nameRequired"
    NAME_TOO_LONG = "nameTooLong"
    NAME_TAKEN = "nameTaken"
    TOKEN_INVALID = "tokenInvalid"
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


class ExistingInstallKind(enum.StrEnum):
    """AgentsTray.Domain.Machines.ExistingInstallKind: what a server part found on a server is to this tray."""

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


class LaunchSettlement(enum.StrEnum):
    OPENED = "opened"
    DROPPED = "dropped"
    TIMED_OUT = "timedOut"


class LimitWindow(enum.StrEnum):
    FIVE_HOUR = "fiveHour"
    WEEKLY = "weekly"
    MONTHLY = "monthly"


class RootAccess(enum.StrEnum):
    """AgentsTray.Domain.Machines.RootAccess: how the setup login reaches root on the server, as the probe found it."""

    ROOT = "root"
    SUDO_NO_PASSWORD = "sudoNoPassword"
    SUDO_PASSWORD = "sudoPassword"


class ServerArchitecture(enum.StrEnum):
    """AgentsTray.Domain.Machines.ServerArchitecture: the server architectures the server part is built for."""

    X64 = "x64"
    ARM64 = "arm64"


class SessionStatus(enum.StrEnum):
    UNKNOWN = "unknown"
    BUSY = "busy"
    IDLE = "idle"
    WAITING = "waiting"


class SetupAuth(enum.StrEnum):
    """AgentsTray.Domain.Machines.SetupAuth: how the setup login of the Add machine form proves itself."""

    PASSWORD = "password"
    KEY_FILE = "keyFile"
    SSH_CONFIG = "sshConfig"


class SetupFailureReason(enum.StrEnum):
    """AgentsTray.Domain.Machines.SetupFailureReason: why a host-key read, a probe or a run failed, for each client to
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
    """AgentsTray.Domain.Machines.SetupStep: the steps of a setup, an update and a clean, as machines.progress names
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
    """AgentsTray.Domain.Machines.StepState: where a step of a run is."""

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


@dataclass(frozen=True, slots=True, kw_only=True)
class Account:
    id: str
    name: str
    is_main: bool
    protected_token: str | None = None
    created_at: datetime
    agent: AgentKind
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountUsage:
    account_id: str
    windows: tuple[UsageWindow, ...]
    observed_at: datetime
    plan: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountsChange:
    value: AccountsState | None = None
    error: AccountError | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AccountsState:
    accounts: tuple[Account, ...]
    default_account_id: str
    default_codex_account_id: str
    default_antigravity_account_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class ActiveSession:
    pid: int
    session_id: str
    title: str
    status: SessionStatus
    cwd: str
    account_id: str
    context_percent: int | None = None
    used_tokens: int | None = None
    window_tokens: int | None = None
    model: str | None = None
    started_at: datetime
    proc_start: int | None = None
    agent: AgentKind
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentFeed:
    agent: AgentKind
    list: VersionList
    fetched_at: datetime


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentInstall:
    agent: AgentKind
    method: InstallMethod
    executable: str
    version: str | None = None
    kept_versions: tuple[str, ...]
    package_id: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentInstalls:
    agent: AgentKind
    installs: tuple[AgentInstall, ...]
    on_path: str | None = None
    daemon_version: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentLaunchConfigs:
    items: tuple[LaunchConfig, ...]
    default_id: str | None = None
    subscriptions: Mapping[str, str]
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentVersionPref:
    install: str | None = None
    pinned: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AppConfig:
    language: Language
    home: str
    terminal: TerminalTarget
    terminal_app: str | None = None
    default_agent: AgentKind
    pinned_folder: str | None = None
    last_folder: str | None = None
    hotkeys: Hotkeys
    subscription_view: TileMode | None = None
    tiles: Mapping[str, TileLook]
    history: HistoryFolders
    pinned_sessions: tuple[PinnedSession, ...]
    versions: Mapping[AgentKind, AgentVersionPref]
    launch_configs: Mapping[AgentKind, AgentLaunchConfigs]
    launch_methods: LaunchMethods
    stop_action: StopAction = StopAction.CLOSE_TAB


@dataclass(frozen=True, slots=True, kw_only=True)
class BackendHello:
    protocol: int
    client: str
    build: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class BackendInfo:
    data_dir: str
    saves_changes: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class BackendWelcome:
    protocol: int
    info: BackendInfo
    state: PublishedState
    build: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class CleanData:
    """AgentsTray.Domain.Machines.CleanData: the data a clean removes besides the server part (the clean dialog's
    checkboxes); with all three the service user and its home go too."""

    sign_ins: bool
    transcripts: bool
    projects: bool

    @property
    def is_everything(self) -> bool:
        """Not on the wire: all three, so the service user is removed too."""
        return self.sign_ins and self.transcripts and self.projects


CLEAN_EVERYTHING = CleanData(sign_ins=True, transcripts=True, projects=True)
"""CleanData.Everything: the service user is removed too."""


@dataclass(frozen=True, slots=True, kw_only=True)
class DefaultChoice:
    id: str
    agent: AgentKind


@dataclass(frozen=True, slots=True, kw_only=True)
class EnvVariable:
    name: str
    value: str


@dataclass(frozen=True, slots=True, kw_only=True)
class ExistingInstall:
    """AgentsTray.Domain.Machines.ExistingInstall: a server part the probe found on a server, by its install record."""

    kind: ExistingInstallKind
    build: str | None = None
    user_created: bool
    packages_added: tuple[str, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderPin:
    folder: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FreezeState:
    is_frozen: bool
    places: tuple[str, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class HelperInstallOutcome:
    state: LaunchHelperState
    restart_needed: bool
    error: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class HelperSilence:
    app_id: str
    folder: str
    launch: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class HistoryFolders:
    pinned: tuple[str, ...] | None = None
    hidden: tuple[str, ...] | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class HostKeyOffer:
    """AgentsTray.Domain.Machines.HostKeyOffer: a server's host key as it presents it now, for the user to confirm
    before the first login; no key type and fingerprint when no key came (the failure says why)."""

    address: str
    port: int
    trusted: bool
    key_type: str | None = None
    fingerprint: str | None = None
    failure: SetupFailure | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class Hotkey:
    modifiers: HotkeyModifiers
    key: str


@dataclass(frozen=True, slots=True, kw_only=True)
class Hotkeys:
    toggle_card: Hotkey | None = None
    new_agent: Hotkey | None = None
    history: Hotkey | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchApp:
    id: str
    kind: LaunchAppKind
    name: str
    path: str
    icon: str | None = None
    version: str | None = None
    helper: LaunchHelperState
    restart_pending: bool | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchAppsSnapshot:
    apps: tuple[LaunchApp, ...]
    system_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchArgument:
    flag: str
    value: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchConfig:
    id: str
    name: str
    arguments: tuple[LaunchArgument, ...]
    environment: tuple[EnvVariable, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchMethodChoice:
    agent: AgentKind
    account_id: str
    app_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchMethods:
    default_id: str | None = None
    subscriptions: tuple[LaunchMethodChoice, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeAgentNotFound:
    agent: AgentKind
    command: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeAppMissing:
    app_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeClaudeNotFound:
    pass


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeCliMissing:
    path: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeFailed:
    error: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeFolderMissing:
    folder: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeHelperMissing:
    app_id: str
    name: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeStarted:
    launch_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchSettled:
    launch: str
    settlement: LaunchSettlement


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchRequest:
    folder: str
    account_id: str
    resume_session_id: str | None = None
    agent: AgentKind
    sign_in: bool
    config_id: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class Machine:
    """AgentsTray.Domain.Config.Machines.Machine: this computer (id "local") or a server reached over SSH."""

    id: str
    name: str
    endpoint: SshEndpoint | None = None
    known_build: str | None = None

    @property
    def is_local(self) -> bool:
        """Not on the wire: this computer is the machine whose id is "local"."""
        return self.id == LOCAL_MACHINE_ID


@dataclass(frozen=True, slots=True, kw_only=True)
class SshEndpoint:
    """AgentsTray.Domain.Config.Machines.SshEndpoint: how the tray reaches a server; never a key or a password."""

    address: str
    port: int
    user: str
    identity_file: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineProbe:
    """AgentsTray.Domain.Machines.MachineProbe: what the setup login found on a server, and the setup session it opened
    (no session when the login or root access failed; a failure and a session when only a clean is possible)."""

    session: str | None = None
    failure: SetupFailure | None = None
    os_id: str | None = None
    os_version: str | None = None
    os_name: str | None = None
    cpu: str | None = None
    architecture: ServerArchitecture | None = None
    root_access: RootAccess | None = None
    free_megabytes: int
    glibc: str | None = None
    systemd: bool
    missing_packages: tuple[str, ...]
    existing: ExistingInstall | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineProgress:
    """AgentsTray.Domain.Machines.MachineProgress: a step of a run as it goes (machines.progress); `run` is the id the
    client chose."""

    run: str
    step: SetupStep
    state: StepState
    agent: AgentKind | None = None
    output: str | None = None
    failure: SetupFailure | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachineRunOutcome:
    """AgentsTray.Domain.Machines.MachineRunOutcome: how a setup, an update or a clean ended."""

    machine: Machine | None = None
    failure: SetupFailure | None = None
    kept_packages: tuple[str, ...]

    @property
    def succeeded(self) -> bool:
        """Not on the wire: the run ended well when it has no failure."""
        return self.failure is None


@dataclass(frozen=True, slots=True, kw_only=True)
class MachinesChange:
    """AgentsTray.Domain.Machines.MachinesChange: the stored servers changed (machines.changed); the machines as
    machines.list gives them now."""

    machines: tuple[Machine, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class PinnedSession:
    id: str
    agent: AgentKind
    account_id: str | None = None
    title: str
    cwd: str
    last_activity: datetime


@dataclass(frozen=True, slots=True, kw_only=True)
class ProcessStartSpec:
    file_name: str
    arguments: tuple[str, ...]
    environment: Mapping[str, str | None]
    working_directory: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class PublicKeyFile:
    """AgentsTray.Domain.Machines.PublicKeyFile: a public key of the user's (one of ~/.ssh/*.pub), which setup
    authorizes for the service user; `identity_file` is the private key beside it, None when the key is in an agent."""

    path: str
    type: str
    fingerprint: str
    comment: str | None = None
    identity_file: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class PublishedState:
    config: AppConfig
    accounts: AccountsState


@dataclass(frozen=True, slots=True, kw_only=True)
class RecentSession:
    session_id: str
    title: str
    cwd: str
    last_activity: datetime
    agent: AgentKind
    account_id: str | None = None
    prompt_text: str
    context_percent: int | None = None
    used_tokens: int | None = None
    window_tokens: int | None = None
    model: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class ScriptFailure:
    permission: AutomationPermission
    error: str


@dataclass(frozen=True, slots=True, kw_only=True)
class SeedItem:
    key: str
    relative_path: str
    is_folder: bool
    skip_child: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionFocusOutcome:
    handled: bool
    window: int | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionStop:
    pid: int
    proc_start: int | None = None
    started_at: datetime
    session_id: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionStopOutcomeFailed:
    error: str


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionStopOutcomeNotRunning:
    pass


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionStopOutcomeStopped:
    ended: int
    started: int


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionsQuery:
    detailed: bool
    recent_sessions: int
    recent_folders: int


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionsSnapshot:
    sessions: tuple[ActiveSession, ...]
    error: str | None = None
    usage: Mapping[str, AccountUsage]
    main_plan: str | None = None
    recent: tuple[RecentSession, ...]
    recent_folders: tuple[str, ...]
    detailed: bool
    now: datetime
    installed: tuple[AgentKind, ...]
    signed_in: tuple[AgentKind, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsDraft:
    language: Language | None = None
    default: DefaultChoice | None = None
    folder: FolderPin | None = None
    terminal: TerminalTarget | None = None
    hotkeys: Hotkeys | None = None
    view: ViewChoice | None = None
    tiles: Mapping[str, TileLook] | None = None
    history: HistoryFolders | None = None
    versions: VersionChoices | None = None
    launch: Mapping[AgentKind, AgentLaunchConfigs] | None = None
    terminal_app: TerminalAppChoice | None = None
    methods: LaunchMethods | None = None
    stop: StopAction | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class SetupFailure:
    """AgentsTray.Domain.Machines.SetupFailure: why a host-key read, a probe or a run failed; `detail` is the raw text
    behind it (ssh's or the server's last lines, scrubbed of the password), never prose."""

    reason: SetupFailureReason
    detail: str
    step: SetupStep | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class SetupLogin:
    """AgentsTray.Domain.Machines.SetupLogin: the setup login of the Add machine form, root or a sudo user; kept in
    memory for the setup session it opens, never stored. Its password is never printed (repr leaves it out)."""

    address: str
    port: int
    user: str
    auth: SetupAuth
    identity_file: str | None = None
    password: str | None = None

    @override
    def __repr__(self) -> str:
        """Everything but the password, for logs and test output."""
        password = "None" if self.password is None else "(hidden)"
        return (
            f"SetupLogin(address={self.address!r}, port={self.port!r}, user={self.user!r}, auth={self.auth!r}, "
            f"identity_file={self.identity_file!r}, password={password})"
        )


@dataclass(frozen=True, slots=True, kw_only=True)
class SetupRequest:
    """AgentsTray.Domain.Machines.SetupRequest: what the Add machine form asks of a setup, beyond the login its session
    holds; `public_key` is the .pub file to authorize for the service user."""

    name: str
    public_key: str
    agents: tuple[AgentKind, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanRemoveFiles:
    paths: tuple[str, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanReplaceAgy:
    executable: str


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanRun:
    spec: ProcessStartSpec


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanUnsupported:
    reason: SwitchBlock
    tool: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class TerminalAppChoice:
    app: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class TileLook:
    hidden: bool
    color: TileColor


@dataclass(frozen=True, slots=True, kw_only=True)
class UsageWindow:
    window: LimitWindow
    group: str | None = None
    state: WindowState


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionChoices:
    installs: Mapping[AgentKind, str] | None = None
    freezes: Mapping[AgentKind, bool] | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionList:
    versions: tuple[str, ...]
    latest: str | None = None
    stable: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionsSnapshot:
    installs: tuple[AgentInstalls, ...]
    freezes: Mapping[AgentKind, FreezeState]


@dataclass(frozen=True, slots=True, kw_only=True)
class ViewChoice:
    mode: TileMode | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class WindowState:
    percent: float
    resets_at: datetime | None = None
    is_reset: bool


type LaunchOutcome = (
    LaunchOutcomeStarted
    | LaunchOutcomeFolderMissing
    | LaunchOutcomeCliMissing
    | LaunchOutcomeAgentNotFound
    | LaunchOutcomeClaudeNotFound
    | LaunchOutcomeAppMissing
    | LaunchOutcomeHelperMissing
    | LaunchOutcomeFailed
)
type SessionStopOutcome = SessionStopOutcomeNotRunning | SessionStopOutcomeStopped | SessionStopOutcomeFailed
type SwitchPlan = SwitchPlanRun | SwitchPlanReplaceAgy | SwitchPlanRemoveFiles | SwitchPlanUnsupported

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
LAUNCH_OUTCOME_CODEC: Codec[LaunchOutcome] = union_of(
    {
        "started": LaunchOutcomeStarted,
        "folderMissing": LaunchOutcomeFolderMissing,
        "cliMissing": LaunchOutcomeCliMissing,
        "agentNotFound": LaunchOutcomeAgentNotFound,
        "claudeNotFound": LaunchOutcomeClaudeNotFound,
        "appMissing": LaunchOutcomeAppMissing,
        "helperMissing": LaunchOutcomeHelperMissing,
        "failed": LaunchOutcomeFailed,
    }
)
SESSION_STOP_OUTCOME_CODEC: Codec[SessionStopOutcome] = union_of(
    {
        "notRunning": SessionStopOutcomeNotRunning,
        "stopped": SessionStopOutcomeStopped,
        "failed": SessionStopOutcomeFailed,
    }
)
SWITCH_PLAN_CODEC: Codec[SwitchPlan] = union_of(
    {
        "run": SwitchPlanRun,
        "replaceAgy": SwitchPlanReplaceAgy,
        "removeFiles": SwitchPlanRemoveFiles,
        "unsupported": SwitchPlanUnsupported,
    }
)
register(
    Account,
    (
        Field("id", "id", STR),
        Field("name", "name", STR),
        Field("is_main", "isMain", BOOL),
        Field("protected_token", "protectedToken", opt(STR)),
        Field("created_at", "createdAt", DATETIME),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    AccountUsage,
    (
        Field("account_id", "accountId", STR),
        Field("windows", "windows", list_of(obj(UsageWindow))),
        Field("observed_at", "observedAt", DATETIME),
        Field("plan", "plan", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    AccountsChange,
    (
        Field("value", "value", opt(obj(AccountsState))),
        Field("error", "error", opt(enum_of(AccountError))),
    ),
)
register(
    AccountsState,
    (
        Field("accounts", "accounts", list_of(obj(Account))),
        Field("default_account_id", "defaultAccountId", STR),
        Field("default_codex_account_id", "defaultCodexAccountId", STR),
        Field("default_antigravity_account_id", "defaultAntigravityAccountId", STR),
    ),
)
register(
    ActiveSession,
    (
        Field("pid", "pid", INT),
        Field("session_id", "sessionId", STR),
        Field("title", "title", STR),
        Field("status", "status", enum_of(SessionStatus)),
        Field("cwd", "cwd", STR),
        Field("account_id", "accountId", STR),
        Field("context_percent", "contextPercent", opt(INT)),
        Field("used_tokens", "usedTokens", opt(INT)),
        Field("window_tokens", "windowTokens", opt(INT)),
        Field("model", "model", opt(STR)),
        Field("started_at", "startedAt", DATETIME),
        Field("proc_start", "procStart", opt(INT)),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    AgentFeed,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("list", "list", obj(VersionList)),
        Field("fetched_at", "fetchedAt", DATETIME),
    ),
)
register(
    AgentInstall,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("method", "method", enum_of(InstallMethod)),
        Field("executable", "executable", STR),
        Field("version", "version", opt(STR)),
        Field("kept_versions", "keptVersions", list_of(STR)),
        Field("package_id", "packageId", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    AgentInstalls,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("installs", "installs", list_of(obj(AgentInstall))),
        Field("on_path", "onPath", opt(STR)),
        Field("daemon_version", "daemonVersion", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    AgentLaunchConfigs,
    (
        Field("items", "items", list_of(obj(LaunchConfig))),
        Field("default_id", "defaultId", opt(STR)),
        Field("subscriptions", "subscriptions", dict_of(STR, STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    AgentVersionPref,
    (
        Field("install", "install", opt(STR)),
        Field("pinned", "pinned", opt(STR)),
    ),
)
register(
    AppConfig,
    (
        Field("language", "language", enum_of(Language)),
        Field("home", "home", STR),
        Field("terminal", "terminal", enum_of(TerminalTarget)),
        Field("terminal_app", "terminalApp", opt(STR)),
        Field("default_agent", "defaultAgent", enum_of(AgentKind)),
        Field("pinned_folder", "pinnedFolder", opt(STR)),
        Field("last_folder", "lastFolder", opt(STR)),
        Field("hotkeys", "hotkeys", obj(Hotkeys)),
        Field("subscription_view", "subscriptionView", opt(enum_of(TileMode))),
        Field("tiles", "tiles", dict_of(STR, obj(TileLook))),
        Field("history", "history", obj(HistoryFolders)),
        Field("pinned_sessions", "pinnedSessions", list_of(obj(PinnedSession))),
        Field("versions", "versions", dict_of(enum_of(AgentKind), obj(AgentVersionPref))),
        Field("launch_configs", "launchConfigs", dict_of(enum_of(AgentKind), obj(AgentLaunchConfigs))),
        Field("launch_methods", "launchMethods", obj(LaunchMethods)),
        Field("stop_action", "stopAction", enum_of(StopAction)),
    ),
)
register(
    BackendHello,
    (
        Field("protocol", "protocol", INT),
        Field("client", "client", STR),
        Field("build", "build", opt(STR)),
    ),
)
register(
    BackendInfo,
    (
        Field("data_dir", "dataDir", STR),
        Field("saves_changes", "savesChanges", BOOL),
    ),
)
register(
    BackendWelcome,
    (
        Field("protocol", "protocol", INT),
        Field("info", "info", obj(BackendInfo)),
        Field("state", "state", obj(PublishedState)),
        Field("build", "build", opt(STR)),
    ),
)
register(
    CleanData,
    (
        Field("sign_ins", "signIns", BOOL),
        Field("transcripts", "transcripts", BOOL),
        Field("projects", "projects", BOOL),
    ),
)
register(
    DefaultChoice,
    (
        Field("id", "id", STR),
        Field("agent", "agent", enum_of(AgentKind)),
    ),
)
register(
    EnvVariable,
    (
        Field("name", "name", STR),
        Field("value", "value", STR),
    ),
)
register(
    ExistingInstall,
    (
        Field("kind", "kind", enum_of(ExistingInstallKind)),
        Field("build", "build", opt(STR)),
        Field("user_created", "userCreated", BOOL),
        Field("packages_added", "packagesAdded", list_of(STR)),
    ),
)
register(
    FolderPin,
    (Field("folder", "folder", opt(STR)),),
)
register(
    FreezeState,
    (
        Field("is_frozen", "isFrozen", BOOL),
        Field("places", "places", list_of(STR)),
    ),
)
register(
    HelperInstallOutcome,
    (
        Field("state", "state", enum_of(LaunchHelperState)),
        Field("restart_needed", "restartNeeded", BOOL),
        Field("error", "error", opt(STR)),
    ),
)
register(
    HelperSilence,
    (
        Field("app_id", "appId", STR),
        Field("folder", "folder", STR),
        Field("launch", "launch", opt(STR)),
    ),
)
register(
    HistoryFolders,
    (
        Field("pinned", "pinned", opt(list_of(STR))),
        Field("hidden", "hidden", opt(list_of(STR))),
    ),
)
register(
    HostKeyOffer,
    (
        Field("address", "address", STR),
        Field("port", "port", INT),
        Field("trusted", "trusted", BOOL),
        Field("key_type", "keyType", opt(STR)),
        Field("fingerprint", "fingerprint", opt(STR)),
        Field("failure", "failure", opt(obj(SetupFailure))),
    ),
)
register(
    Hotkey,
    (
        Field("modifiers", "modifiers", enum_of(HotkeyModifiers)),
        Field("key", "key", STR),
    ),
)
register(
    Hotkeys,
    (
        Field("toggle_card", "toggleCard", opt(obj(Hotkey))),
        Field("new_agent", "newAgent", opt(obj(Hotkey))),
        Field("history", "history", opt(obj(Hotkey))),
    ),
)
register(
    LaunchApp,
    (
        Field("id", "id", STR),
        Field("kind", "kind", enum_of(LaunchAppKind)),
        Field("name", "name", STR),
        Field("path", "path", STR),
        Field("icon", "icon", opt(STR)),
        Field("version", "version", opt(STR)),
        Field("helper", "helper", enum_of(LaunchHelperState)),
        Field("restart_pending", "restartPending", opt(BOOL)),
    ),
)
register(
    LaunchAppsSnapshot,
    (
        Field("apps", "apps", list_of(obj(LaunchApp))),
        Field("system_id", "systemId", STR),
    ),
)
register(
    LaunchArgument,
    (
        Field("flag", "flag", STR),
        Field("value", "value", opt(STR)),
    ),
)
register(
    LaunchConfig,
    (
        Field("id", "id", STR),
        Field("name", "name", STR),
        Field("arguments", "arguments", list_of(obj(LaunchArgument))),
        Field("environment", "environment", list_of(obj(EnvVariable))),
    ),
)
register(
    LaunchMethodChoice,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("account_id", "accountId", STR),
        Field("app_id", "appId", STR),
    ),
)
register(
    LaunchMethods,
    (
        Field("default_id", "defaultId", opt(STR)),
        Field("subscriptions", "subscriptions", list_of(obj(LaunchMethodChoice))),
    ),
)
register(
    LaunchOutcomeAgentNotFound,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("command", "command", STR),
    ),
)
register(
    LaunchOutcomeAppMissing,
    (Field("app_id", "appId", STR),),
)
register(LaunchOutcomeClaudeNotFound, ())
register(
    LaunchOutcomeCliMissing,
    (Field("path", "path", STR),),
)
register(
    LaunchOutcomeFailed,
    (Field("error", "error", STR),),
)
register(
    LaunchOutcomeFolderMissing,
    (Field("folder", "folder", STR),),
)
register(
    LaunchOutcomeHelperMissing,
    (
        Field("app_id", "appId", STR),
        Field("name", "name", STR),
    ),
)
register(
    LaunchOutcomeStarted,
    (Field("launch_id", "launchId", opt(STR)),),
)
register(
    LaunchSettled,
    (
        Field("launch", "launch", STR),
        Field("settlement", "settlement", enum_of(LaunchSettlement)),
    ),
)
register(
    LaunchRequest,
    (
        Field("folder", "folder", STR),
        Field("account_id", "accountId", STR),
        Field("resume_session_id", "resumeSessionId", opt(STR)),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("sign_in", "signIn", BOOL),
        Field("config_id", "configId", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    Machine,
    (
        Field("id", "id", STR),
        Field("name", "name", STR),
        Field("endpoint", "endpoint", opt(obj(SshEndpoint))),
        Field("known_build", "knownBuild", opt(STR)),
    ),
)
register(
    MachineProbe,
    (
        Field("session", "session", opt(STR)),
        Field("failure", "failure", opt(obj(SetupFailure))),
        Field("os_id", "osId", opt(STR)),
        Field("os_version", "osVersion", opt(STR)),
        Field("os_name", "osName", opt(STR)),
        Field("cpu", "cpu", opt(STR)),
        Field("architecture", "architecture", opt(enum_of(ServerArchitecture))),
        Field("root_access", "rootAccess", opt(enum_of(RootAccess))),
        Field("free_megabytes", "freeMegabytes", INT),
        Field("glibc", "glibc", opt(STR)),
        Field("systemd", "systemd", BOOL),
        Field("missing_packages", "missingPackages", list_of(STR)),
        Field("existing", "existing", opt(obj(ExistingInstall))),
    ),
)
register(
    MachineProgress,
    (
        Field("run", "run", STR),
        Field("step", "step", enum_of(SetupStep)),
        Field("state", "state", enum_of(StepState)),
        Field("agent", "agent", opt(enum_of(AgentKind))),
        Field("output", "output", opt(STR)),
        Field("failure", "failure", opt(obj(SetupFailure))),
    ),
)
register(
    MachineRunOutcome,
    (
        Field("machine", "machine", opt(obj(Machine))),
        Field("failure", "failure", opt(obj(SetupFailure))),
        Field("kept_packages", "keptPackages", list_of(STR)),
    ),
)
register(
    MachinesChange,
    (Field("machines", "machines", list_of(obj(Machine))),),
)
register(
    PinnedSession,
    (
        Field("id", "id", STR),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("account_id", "accountId", opt(STR)),
        Field("title", "title", STR),
        Field("cwd", "cwd", STR),
        Field("last_activity", "lastActivity", DATETIME),
    ),
)
register(
    ProcessStartSpec,
    (
        Field("file_name", "fileName", STR),
        Field("arguments", "arguments", list_of(STR)),
        Field("environment", "environment", dict_of(STR, opt(STR))),
        Field("working_directory", "workingDirectory", opt(STR)),
    ),
)
register(
    PublicKeyFile,
    (
        Field("path", "path", STR),
        Field("type", "type", STR),
        Field("fingerprint", "fingerprint", STR),
        Field("comment", "comment", opt(STR)),
        Field("identity_file", "identityFile", opt(STR)),
    ),
)
register(
    PublishedState,
    (
        Field("config", "config", obj(AppConfig)),
        Field("accounts", "accounts", obj(AccountsState)),
    ),
)
register(
    RecentSession,
    (
        Field("session_id", "sessionId", STR),
        Field("title", "title", STR),
        Field("cwd", "cwd", STR),
        Field("last_activity", "lastActivity", DATETIME),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("account_id", "accountId", opt(STR)),
        Field("prompt_text", "promptText", STR),
        Field("context_percent", "contextPercent", opt(INT)),
        Field("used_tokens", "usedTokens", opt(INT)),
        Field("window_tokens", "windowTokens", opt(INT)),
        Field("model", "model", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    ScriptFailure,
    (
        Field("permission", "permission", enum_of(AutomationPermission)),
        Field("error", "error", STR),
    ),
)
register(
    SeedItem,
    (
        Field("key", "key", STR),
        Field("relative_path", "relativePath", STR),
        Field("is_folder", "isFolder", BOOL),
        Field("skip_child", "skipChild", opt(STR)),
    ),
)
register(
    SessionFocusOutcome,
    (
        Field("handled", "handled", BOOL),
        Field("window", "window", opt(INT)),
    ),
)
register(
    SessionStop,
    (
        Field("pid", "pid", INT),
        Field("proc_start", "procStart", opt(INT)),
        Field("started_at", "startedAt", DATETIME),
        Field("session_id", "sessionId", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)
register(
    SessionStopOutcomeFailed,
    (Field("error", "error", STR),),
)
register(SessionStopOutcomeNotRunning, ())
register(
    SessionStopOutcomeStopped,
    (
        Field("ended", "ended", INT),
        Field("started", "started", INT),
    ),
)
register(
    SessionsQuery,
    (
        Field("detailed", "detailed", BOOL),
        Field("recent_sessions", "recentSessions", INT),
        Field("recent_folders", "recentFolders", INT),
    ),
)
register(
    SessionsSnapshot,
    (
        Field("sessions", "sessions", list_of(obj(ActiveSession))),
        Field("error", "error", opt(STR)),
        Field("usage", "usage", dict_of(STR, obj(AccountUsage))),
        Field("main_plan", "mainPlan", opt(STR)),
        Field("recent", "recent", list_of(obj(RecentSession))),
        Field("recent_folders", "recentFolders", list_of(STR)),
        Field("detailed", "detailed", BOOL),
        Field("now", "now", DATETIME),
        Field("installed", "installed", list_of(enum_of(AgentKind))),
        Field("signed_in", "signedIn", list_of(enum_of(AgentKind))),
    ),
)
register(
    SettingsDraft,
    (
        Field("language", "language", opt(enum_of(Language))),
        Field("default", "default", opt(obj(DefaultChoice))),
        Field("folder", "folder", opt(obj(FolderPin))),
        Field("terminal", "terminal", opt(enum_of(TerminalTarget))),
        Field("hotkeys", "hotkeys", opt(obj(Hotkeys))),
        Field("view", "view", opt(obj(ViewChoice))),
        Field("tiles", "tiles", opt(dict_of(STR, obj(TileLook)))),
        Field("history", "history", opt(obj(HistoryFolders))),
        Field("versions", "versions", opt(obj(VersionChoices))),
        Field("launch", "launch", opt(dict_of(enum_of(AgentKind), obj(AgentLaunchConfigs)))),
        Field("terminal_app", "terminalApp", opt(obj(TerminalAppChoice))),
        Field("methods", "methods", opt(obj(LaunchMethods))),
        Field("stop", "stop", opt(enum_of(StopAction))),
    ),
)
register(
    SetupFailure,
    (
        Field("reason", "reason", enum_of(SetupFailureReason)),
        Field("detail", "detail", STR),
        Field("step", "step", opt(enum_of(SetupStep))),
    ),
)
register(
    SetupLogin,
    (
        Field("address", "address", STR),
        Field("port", "port", INT),
        Field("user", "user", STR),
        Field("auth", "auth", enum_of(SetupAuth)),
        Field("identity_file", "identityFile", opt(STR)),
        Field("password", "password", opt(STR)),
    ),
)
register(
    SetupRequest,
    (
        Field("name", "name", STR),
        Field("public_key", "publicKey", STR),
        Field("agents", "agents", list_of(enum_of(AgentKind))),
    ),
)
register(
    SshEndpoint,
    (
        Field("address", "address", STR),
        Field("port", "port", INT),
        Field("user", "user", STR),
        Field("identity_file", "identityFile", opt(STR)),
    ),
)
register(
    SwitchPlanRemoveFiles,
    (Field("paths", "paths", list_of(STR)),),
)
register(
    SwitchPlanReplaceAgy,
    (Field("executable", "executable", STR),),
)
register(
    SwitchPlanRun,
    (Field("spec", "spec", obj(ProcessStartSpec)),),
)
register(
    SwitchPlanUnsupported,
    (
        Field("reason", "reason", enum_of(SwitchBlock)),
        Field("tool", "tool", opt(STR)),
    ),
)
register(
    TerminalAppChoice,
    (Field("app", "app", opt(STR)),),
)
register(
    TileLook,
    (
        Field("hidden", "hidden", BOOL),
        Field("color", "color", enum_of(TileColor)),
    ),
)
register(
    UsageWindow,
    (
        Field("window", "window", enum_of(LimitWindow)),
        Field("group", "group", opt(STR)),
        Field("state", "state", obj(WindowState)),
    ),
)
register(
    VersionChoices,
    (
        Field("installs", "installs", opt(dict_of(enum_of(AgentKind), STR))),
        Field("freezes", "freezes", opt(dict_of(enum_of(AgentKind), BOOL))),
    ),
)
register(
    VersionList,
    (
        Field("versions", "versions", list_of(STR)),
        Field("latest", "latest", opt(STR)),
        Field("stable", "stable", opt(STR)),
    ),
)
register(
    VersionsSnapshot,
    (
        Field("installs", "installs", list_of(obj(AgentInstalls))),
        Field("freezes", "freezes", dict_of(enum_of(AgentKind), obj(FreezeState))),
    ),
)
register(
    ViewChoice,
    (Field("mode", "mode", opt(enum_of(TileMode))),),
)
register(
    WindowState,
    (
        Field("percent", "percent", FLOAT),
        Field("resets_at", "resetsAt", opt(DATETIME)),
        Field("is_reset", "isReset", BOOL),
    ),
)
