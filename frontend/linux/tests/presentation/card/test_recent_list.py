"""Recent with pinned sessions (UI.Tests/Components/Card/RecentListTests.cs; its pager cases are in
tests/presentation/history/test_pager.py)."""

from __future__ import annotations

import dataclasses
from functools import reduce

from agents_toolkit.domain import pinned, sessions
from agents_toolkit.presentation.card import recent_list
from agents_toolkit.protocol.models import PinnedSession, RecentSession
from presentation.card.fakes import recent_session


def pins(*recent: RecentSession) -> tuple[PinnedSession, ...]:
    """The sessions pinned in this order: the first is the latest pin."""
    return reduce(
        lambda kept, session: pinned.pin(kept, sessions.to_pinned_session(session)), reversed(recent), pinned.NONE
    )


def test_pinned_sessions_come_first_in_pin_order_and_take_the_places_of_the_others() -> None:
    recent = [recent_session(name, hours) for name, hours in (("a", 1), ("b", 2), ("c", 3), ("d", 4), ("e", 5))]

    entries = recent_list.compose(recent, pins(recent_session("old", 300), recent_session("c", 3)), set(), 5)

    assert [entry.session.session_id for entry in entries] == ["old", "c", "a", "b", "d"]
    assert [entry.is_pinned for entry in entries] == [True, True, False, False, False]


def test_a_pinned_session_shows_its_fresh_title_when_it_is_among_the_recent_ones() -> None:
    entries = recent_list.compose(
        [recent_session("a", 1, "New title")], pins(recent_session("a", 9, "Old title")), set(), 5
    )

    assert [entry.session.title for entry in entries] == ["New title"]


def test_a_running_pinned_session_is_left_out_while_it_runs() -> None:
    entries = recent_list.compose(
        [recent_session("y", 3)], pins(recent_session("live", 1), recent_session("x", 2)), {"live"}, 5
    )

    assert [entry.session.session_id for entry in entries] == ["x", "y"]


def test_more_pins_than_places_are_all_shown() -> None:
    entries = recent_list.compose(
        [recent_session("a", 1)],
        pins(recent_session("p1", 10), recent_session("p2", 11), recent_session("p3", 12)),
        set(),
        2,
    )

    assert [entry.session.session_id for entry in entries] == ["p1", "p2", "p3"]


def test_without_pins_the_newest_sessions_are_kept_in_order() -> None:
    entries = recent_list.compose(
        [recent_session("a", 1), recent_session("b", 2), recent_session("c", 3)], pinned.NONE, set(), 2
    )

    assert [entry.session.session_id for entry in entries] == ["a", "b"]
    assert not any(entry.is_pinned for entry in entries)


def test_a_server_s_pin_matches_the_server_s_session_only() -> None:
    local = recent_session("a", 1, "Here")
    remote = dataclasses.replace(recent_session("a", 2, "There"), machine_id="build-server")

    entries = recent_list.compose([local, remote], pins(remote), set(), 5)

    assert [(entry.session.title, entry.is_pinned) for entry in entries] == [("There", True), ("Here", False)]
