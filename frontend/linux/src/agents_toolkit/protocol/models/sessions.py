"""The sessions: a scan, the finished ones, focus and stop (docs/protocol/types.md)."""

from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass, field
from datetime import datetime

from .._wire import BOOL, DATETIME, INT, STR, Codec, Field, dict_of, enum_of, list_of, obj, opt, register, union_of
from .accounts import AccountUsage
from .enums import AgentKind, SessionStatus


@dataclass(frozen=True, slots=True, kw_only=True)
class ActiveSession:
    """A running session. launch: a server's session in the tray's tmux: the launch that started it (None for every
    other session). detached: True for such a session that no terminal here shows now (closed, the connection lost,
    this computer restarted): sessions.attach opens one again; None otherwise, never False. headless: True for an agent
    another one runs without a terminal; None otherwise."""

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
    launch: str | None = None
    detached: bool | None = None
    headless: bool | None = None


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
class SessionFocusOutcome:
    """handled: the runner selected its terminal (window: the window it named, Windows). local_pid: a server's session
    shown by a terminal here that the backend did not select itself (macOS, Linux): the local runner's process, whose
    terminal the client brings forward as it does for a session of this computer."""

    handled: bool
    window: int | None = None
    local_pid: int | None = None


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
class ServerScan:
    """AgentsToolkit.Domain.Sessions.ServerScan: a server's part of a scan: what it has installed and signed in, its Claude
    plan, its error, when it was read (this computer's clock); stale when it is an earlier read."""

    machine_id: str
    read_at: datetime
    installed: tuple[AgentKind, ...] = ()
    signed_in: tuple[AgentKind, ...] = ()
    main_plan: str | None = None
    plans: Mapping[str, str] = field(default_factory=dict[str, str])
    """The server's signed-in Claude subscriptions in folders of their own (as SessionsSnapshot.plans)."""
    error: str | None = None
    stale: bool = False


@dataclass(frozen=True, slots=True, kw_only=True)
class SessionsSnapshot:
    """One scan: this computer's sessions, then every server's (stamped with the machine); usage by subscription key;
    installed, signed_in, main_plan, error and recent_folders are this computer's, `servers` the servers' parts."""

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
    plans: Mapping[str, str] = field(default_factory=dict[str, str])
    """This computer's signed-in Claude subscriptions in folders of their own, by id, with their plan ("" unknown)."""
    servers: tuple[ServerScan, ...] = ()


type SessionStopOutcome = SessionStopOutcomeNotRunning | SessionStopOutcomeStopped | SessionStopOutcomeFailed


SESSION_STOP_OUTCOME_CODEC: Codec[SessionStopOutcome] = union_of(
    {
        "notRunning": SessionStopOutcomeNotRunning,
        "stopped": SessionStopOutcomeStopped,
        "failed": SessionStopOutcomeFailed,
    }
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
        Field("launch", "launch", opt(STR)),
        Field("detached", "detached", opt(BOOL)),
        Field("headless", "headless", opt(BOOL)),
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
    SessionFocusOutcome,
    (
        Field("handled", "handled", BOOL),
        Field("window", "window", opt(INT)),
        Field("local_pid", "localPid", opt(INT)),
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
        Field("plans", "plans", dict_of(STR, STR)),
        Field("servers", "servers", list_of(obj(ServerScan))),
    ),
)


register(
    ServerScan,
    (
        Field("machine_id", "machineId", STR),
        Field("read_at", "readAt", DATETIME),
        Field("installed", "installed", list_of(enum_of(AgentKind))),
        Field("signed_in", "signedIn", list_of(enum_of(AgentKind))),
        Field("main_plan", "mainPlan", opt(STR)),
        Field("plans", "plans", dict_of(STR, STR)),
        Field("error", "error", opt(STR)),
        Field("stale", "stale", BOOL),
    ),
)
