"""Sessions' computed values (Domain.Tests/Sessions/RecentSessionTests.cs, with Linux paths)."""

from __future__ import annotations

from datetime import UTC, datetime

from agents_toolkit.domain import sessions
from agents_toolkit.protocol.models import (
    Account,
    AccountUsage,
    ActiveSession,
    AgentKind,
    LimitWindow,
    RecentSession,
    ServerScan,
    SessionsSnapshot,
    SessionStatus,
    UsageWindow,
    WindowState,
)

EPOCH = datetime.fromtimestamp(0, tz=UTC)
FULL = WindowState(percent=100.0, resets_at=None, is_reset=False)
HALF = WindowState(percent=50.0, resets_at=None, is_reset=False)


def active(status: SessionStatus, cwd: str = "/home/user/projects/site") -> ActiveSession:
    return ActiveSession(
        pid=42,
        session_id="abc",
        title="Title",
        status=status,
        cwd=cwd,
        account_id="main",
        started_at=EPOCH,
        proc_start=7,
        agent=AgentKind.CLAUDE,
    )


def test_recent_sessions_name_their_folder() -> None:
    recent = RecentSession(
        session_id="abc",
        title="Title",
        cwd="/home/user/projects/site/",
        last_activity=EPOCH,
        agent=AgentKind.CLAUDE,
        prompt_text="",
    )

    assert sessions.folder_name(recent) == "site"
    assert sessions.folder_name_of("/") == "/"
    assert sessions.folder_name_of("site") == "site"


def test_a_busy_session_is_working() -> None:
    assert sessions.working(active(SessionStatus.BUSY))
    assert not sessions.working(active(SessionStatus.WAITING))
    assert sessions.folder_name(active(SessionStatus.IDLE, "/srv/app//")) == "app"


def test_a_stop_names_the_session_s_process() -> None:
    stop = sessions.session_stop_of(active(SessionStatus.BUSY))

    assert (stop.pid, stop.proc_start, stop.started_at, stop.session_id) == (42, 7, EPOCH, "abc")


def test_usage_pairs_the_five_hour_and_weekly_windows() -> None:
    usage = sessions.usage_of("main", FULL, HALF, EPOCH)

    assert sessions.five_hour(usage) == FULL
    assert sessions.seven_day(usage) == HALF
    assert sessions.pair("pro", None, HALF) == (UsageWindow(window=LimitWindow.WEEKLY, group="pro", state=HALF),)


def test_a_pooled_window_is_not_the_subscription_s_own() -> None:
    usage = AccountUsage(
        account_id="antigravity",
        windows=(UsageWindow(window=LimitWindow.FIVE_HOUR, group="gemini", state=FULL),),
        observed_at=EPOCH,
    )

    assert sessions.five_hour(usage) is None
    assert sessions.seven_day(usage) is None


def test_prompts_join_once_each_trimmed() -> None:
    assert sessions.join_prompts(" first ", None, "", "first", "last") == "first\nlast"
    assert sessions.join_prompts() == ""


def test_a_snapshot_without_installed_agents_has_no_agent() -> None:
    snapshot = SessionsSnapshot(
        sessions=(),
        usage={},
        recent=(),
        recent_folders=(),
        detailed=False,
        now=EPOCH,
        installed=(),
        signed_in=(),
    )

    assert not sessions.any_agent(snapshot)
    assert sessions.sessions_query(False) == sessions.BRIEF_QUERY
    assert sessions.sessions_query(True).recent_folders == sessions.DEFAULT_RECENT_FOLDERS


def _claude_folder(account_id: str, machine_id: str | None = None) -> Account:
    return Account(
        id=account_id, name=account_id, is_main=False, created_at=EPOCH, agent=AgentKind.CLAUDE, machine_id=machine_id
    )


def test_a_claude_folder_has_its_plan_when_signed_in_and_none_before() -> None:
    folder = _claude_folder

    snapshot = SessionsSnapshot(
        sessions=(),
        usage={},
        recent=(),
        recent_folders=(),
        detailed=False,
        now=EPOCH,
        installed=(AgentKind.CLAUDE,),
        signed_in=(AgentKind.CLAUDE,),
        plans={"team": "Max", "office": ""},
        servers=(ServerScan(machine_id="build-box", read_at=EPOCH, plans={"team": "Pro"}),),
    )

    assert sessions.folder_plan_of(snapshot, folder("team")) == "Max"
    assert sessions.folder_plan_of(snapshot, folder("office")) == ""
    assert sessions.folder_plan_of(snapshot, folder("new")) is None
    assert sessions.folder_plan_of(snapshot, folder("team", "build-box")) == "Pro"
    assert sessions.folder_plan_of(snapshot, folder("team", "gone")) is None
