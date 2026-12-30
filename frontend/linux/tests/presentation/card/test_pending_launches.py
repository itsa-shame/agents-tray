"""The launches "New agent" waits on (PendingLaunches.cs)."""

from __future__ import annotations

from datetime import UTC, datetime, timedelta

from agents_toolkit.presentation.card import pending_launches
from agents_toolkit.presentation.card.pending_launches import MAX_AGE

START = datetime(2026, 12, 1, 12, 0, tzinfo=UTC)
FIRST = "0123456789abcdef0123456789abcdef"
SECOND = "fedcba9876543210fedcba9876543210"


def test_a_started_launch_is_waited_on_until_it_settles() -> None:
    launches = pending_launches.NONE.started(FIRST, START)

    assert launches.is_busy
    assert not launches.settled(FIRST, START + timedelta(seconds=20)).is_busy


def test_busy_lasts_while_any_launch_is_pending() -> None:
    launches = pending_launches.NONE.started(FIRST, START).started(SECOND, START + timedelta(seconds=1))

    one_left = launches.settled(FIRST, START + timedelta(seconds=5))

    assert one_left.is_busy
    assert not one_left.settled(SECOND, START + timedelta(seconds=6)).is_busy


def test_a_settlement_before_the_answer_leaves_that_launch_unwaited() -> None:
    settled_first = pending_launches.NONE.settled(FIRST, START)

    assert not settled_first.is_busy
    answered = settled_first.started(FIRST, START + timedelta(milliseconds=50))
    assert not answered.is_busy
    assert FIRST not in answered.settled_first  # remembered only until its answer came


def test_a_settlement_remembered_first_does_not_hide_another_launch() -> None:
    launches = pending_launches.NONE.settled(FIRST, START).started(SECOND, START + timedelta(seconds=1))

    assert launches.is_busy
    assert list(launches.pending) == [SECOND]


def test_launches_older_than_the_max_age_are_let_go() -> None:
    launches = pending_launches.NONE.started(FIRST, START)

    assert launches.fresh(START + MAX_AGE - timedelta(seconds=1)).is_busy
    assert not launches.fresh(START + MAX_AGE).is_busy


def test_a_settlement_remembered_first_is_forgotten_after_the_max_age() -> None:
    settled_first = pending_launches.NONE.settled(FIRST, START)

    late = settled_first.started(FIRST, START + MAX_AGE + timedelta(seconds=1))

    assert late.is_busy  # a very late answer: the remembered settlement had gone, so the launch is waited on again
    assert not late.fresh(START + MAX_AGE * 2 + timedelta(seconds=2)).is_busy


def test_an_old_launch_goes_when_another_changes_the_value() -> None:
    launches = pending_launches.NONE.started(FIRST, START)

    later = launches.started(SECOND, START + MAX_AGE + timedelta(seconds=1))

    assert list(later.pending) == [SECOND]


def test_changes_leave_the_value_they_start_from_as_it_was() -> None:
    launches = pending_launches.NONE.started(FIRST, START)

    launches.settled(FIRST, START)
    launches.started(SECOND, START)

    assert list(launches.pending) == [FIRST]
    assert pending_launches.NONE.pending == {}
    assert launches.settled(SECOND, START) == launches.settled(SECOND, START)
