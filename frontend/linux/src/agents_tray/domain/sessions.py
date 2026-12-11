"""The computed values of a scan's sessions and limits (Domain/Sessions/ActiveSession.cs, RecentSession.cs,
AccountUsage.cs, SessionStop.cs, SessionsQuery.cs, SessionsSnapshot.cs).

`folder_name_of` follows Path.GetFileName on Linux, where the client runs: the part after the last "/".
"""

from __future__ import annotations

from datetime import datetime

from agents_tray.domain import pinned
from agents_tray.domain.text import cut, trim
from agents_tray.protocol.models import (
    AccountUsage,
    ActiveSession,
    LimitWindow,
    PinnedSession,
    RecentSession,
    SessionsQuery,
    SessionsSnapshot,
    SessionStatus,
    SessionStop,
    UsageWindow,
    WindowState,
)

DEFAULT_RECENT_SESSIONS = 5
DEFAULT_RECENT_FOLDERS = 8

BRIEF_QUERY = SessionsQuery(
    detailed=False, recent_sessions=DEFAULT_RECENT_SESSIONS, recent_folders=DEFAULT_RECENT_FOLDERS
)
"""SessionsQuery.Brief: the running sessions and limits only."""


def sessions_query(
    detailed: bool, recent_sessions: int = DEFAULT_RECENT_SESSIONS, recent_folders: int = DEFAULT_RECENT_FOLDERS
) -> SessionsQuery:
    """A scan's query with C#'s defaults: up to 5 recent sessions and 8 recent folders when detailed."""
    return SessionsQuery(detailed=detailed, recent_sessions=recent_sessions, recent_folders=recent_folders)


# ActiveSession


def working(session: ActiveSession) -> bool:
    """ActiveSession.Working: the agent is busy."""
    return session.status == SessionStatus.BUSY


def folder_name(session: ActiveSession | RecentSession) -> str:
    """ActiveSession.FolderName / RecentSession.FolderName: the name of the session's folder."""
    return folder_name_of(session.cwd)


def folder_name_of(path: str) -> str:
    """The last part of a path without its trailing separators; the path itself when nothing is left."""
    trimmed = path.rstrip("\\/")
    name = trimmed[trimmed.rfind("/") + 1 :]
    return name if name else path


def session_stop_of(session: ActiveSession) -> SessionStop:
    """SessionStop.Of: the running session to stop, checked to be the same process the card showed."""
    return SessionStop(
        pid=session.pid,
        proc_start=session.proc_start,
        started_at=session.started_at,
        session_id=session.session_id,
        machine_id=session.machine_id,
    )


# RecentSession


def to_pinned_session(session: RecentSession) -> PinnedSession:
    """The session as a pin: what showing and resuming it needs once it is no longer among the newest."""
    return PinnedSession(
        id=session.session_id,
        agent=session.agent,
        account_id=session.account_id,
        title=cut(session.title, pinned.MAX_TITLE_LENGTH),
        cwd=session.cwd,
        last_activity=session.last_activity,
    )


def join_prompts(*prompts: str | None) -> str:
    """The distinct non-empty prompts, trimmed, one per line."""
    kept: list[str] = []
    for prompt in prompts:
        value = trim(prompt) if prompt is not None else ""
        if value and value not in kept:
            kept.append(value)
    return "\n".join(kept)


def recent_from(pin: PinnedSession) -> RecentSession:
    """RecentSession.From: a pinned session as the recent one it was."""
    return RecentSession(
        session_id=pin.id,
        title=pin.title,
        cwd=pin.cwd,
        last_activity=pin.last_activity,
        agent=pin.agent,
        account_id=pin.account_id,
        prompt_text="",
    )


# AccountUsage


def five_hour(usage: AccountUsage) -> WindowState | None:
    """AccountUsage.FiveHour: the 5-hour window outside any model pool."""
    return _find(usage, LimitWindow.FIVE_HOUR)


def seven_day(usage: AccountUsage) -> WindowState | None:
    """AccountUsage.SevenDay: the weekly window outside any model pool."""
    return _find(usage, LimitWindow.WEEKLY)


def usage_of(
    account_id: str, five_hour_state: WindowState | None, seven_day_state: WindowState | None, observed_at: datetime
) -> AccountUsage:
    """AccountUsage.Of: a subscription with one 5-hour and one weekly window (Claude's limits)."""
    return AccountUsage(
        account_id=account_id, windows=pair(None, five_hour_state, seven_day_state), observed_at=observed_at, plan=None
    )


def pair(group: str | None, five_hour_state: WindowState | None, weekly: WindowState | None) -> tuple[UsageWindow, ...]:
    """AccountUsage.Pair: the given 5-hour and weekly windows of a group (None: no model pool), in that order."""
    windows: list[UsageWindow] = []
    if five_hour_state is not None:
        windows.append(UsageWindow(window=LimitWindow.FIVE_HOUR, group=group, state=five_hour_state))
    if weekly is not None:
        windows.append(UsageWindow(window=LimitWindow.WEEKLY, group=group, state=weekly))
    return tuple(windows)


def _find(usage: AccountUsage, window: LimitWindow) -> WindowState | None:
    return next((item.state for item in usage.windows if item.window == window and item.group is None), None)


# SessionsSnapshot


def any_agent(snapshot: SessionsSnapshot) -> bool:
    """Whether any agent finds its executable: without one the card offers the Installations page."""
    return len(snapshot.installed) > 0
