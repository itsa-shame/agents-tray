from __future__ import annotations

from datetime import UTC, datetime

import pytest

from agents_toolkit.presentation.shell.finished_turns import FinishedTurns
from agents_toolkit.protocol.models import ActiveSession, AgentKind, SessionStatus

BUSY, IDLE = SessionStatus.BUSY, SessionStatus.IDLE


def _session(pid: int, status: SessionStatus, machine: str | None = None) -> ActiveSession:
    return ActiveSession(
        pid=pid,
        session_id=f"s-{pid}",
        title="Site",
        status=status,
        cwd="/p",
        account_id="main",
        context_percent=None,
        used_tokens=None,
        window_tokens=None,
        model=None,
        started_at=datetime(1970, 1, 1, tzinfo=UTC),
        proc_start=None,
        agent=AgentKind.CLAUDE,
        machine_id=machine,
    )


def test_a_turn_that_ended_counts_until_the_user_looks() -> None:
    turns = FinishedTurns().next([_session(1, BUSY), _session(2, IDLE)], seen=False)
    assert turns.count == 0

    turns = turns.next([_session(1, IDLE), _session(2, IDLE)], seen=False)
    assert turns.count == 1
    assert turns.next([_session(1, IDLE), _session(2, IDLE)], seen=False).count == 1

    turns = turns.next([_session(1, IDLE), _session(2, IDLE)], seen=True)
    assert turns.count == 0
    assert turns.next([_session(1, IDLE)], seen=False).count == 0


@pytest.mark.parametrize("status", [BUSY, SessionStatus.WAITING])
def test_the_next_turn_takes_the_mark_away(status: SessionStatus) -> None:
    turns = FinishedTurns().next([_session(1, BUSY)], seen=False).next([_session(1, IDLE)], seen=False)

    assert turns.next([_session(1, status)], seen=False).count == 0


def test_a_session_that_ended_leaves_no_mark() -> None:
    turns = FinishedTurns().next([_session(1, BUSY), _session(2, BUSY)], seen=False).next([_session(2, IDLE)], False)

    assert turns.count == 1
    assert turns.next([], seen=False).count == 0


def test_a_turn_that_ended_under_the_open_card_was_seen() -> None:
    turns = FinishedTurns().next([_session(1, BUSY)], seen=True).next([_session(1, IDLE)], seen=True)

    assert turns.count == 0
    assert turns.next([_session(1, IDLE)], seen=False).count == 0


def test_the_same_process_number_on_a_server_is_another_session() -> None:
    turns = FinishedTurns().next([_session(1, BUSY, "build")], seen=False)

    assert turns.next([_session(1, IDLE)], seen=False).count == 0
    assert turns.next([_session(1, IDLE, "build")], seen=False).count == 1
