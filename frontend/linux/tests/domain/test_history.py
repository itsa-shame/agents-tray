"""History folders, pinned sessions and pins of recent sessions (Domain.Tests/Config/HistoryPinsTests.cs)."""

from __future__ import annotations

from datetime import UTC, datetime

from agents_toolkit.domain import history, pinned, sessions
from agents_toolkit.protocol.models import AgentKind, HistoryFolders, PinnedSession, RecentSession

SITE = "/home/user/projects/site"
API = "/home/user/projects/shop-api"
TMP = "/tmp/scratch"
NOW = datetime.fromtimestamp(1_794_917_000, tz=UTC)


def pin(session_id: str) -> PinnedSession:
    return PinnedSession(
        id=session_id, agent=AgentKind.CLAUDE, account_id=None, title="Title " + session_id, cwd=SITE, last_activity=NOW
    )


def test_pinned_folders_keep_their_order_once_each_whatever_the_case_or_trailing_separator() -> None:
    folders = history.pin(history.pin(history.pin(history.NONE, SITE), API), "/home/user/PROJECTS/SITE/")

    assert history.pinned_of(folders) == (SITE, API)
    assert history.is_pinned(folders, "/home/user/projects/shop-api/")
    assert not history.is_pinned(folders, TMP)
    assert history.pinned_of(history.unpin(folders, "/HOME/user/projects/site")) == (API,)


def test_hiding_a_folder_unpins_it_and_showing_it_again_brings_it_back() -> None:
    folders = history.hide(history.hide(history.pin(history.NONE, SITE), SITE + "/"), TMP)

    assert history.pinned_of(folders) == ()
    assert history.is_hidden(folders, SITE)
    assert history.is_hidden(folders, TMP)
    assert not history.is_hidden(history.show(folders, SITE), SITE)
    assert history.hidden_of(history.show(folders, SITE)) == (TMP,)


def test_pinning_a_hidden_folder_shows_it() -> None:
    folders = history.pin(history.hide(history.NONE, SITE), SITE)

    assert not history.is_hidden(folders, SITE)
    assert history.is_pinned(folders, SITE)


def test_folders_compare_by_value() -> None:
    assert history.equals(
        history.hide(history.pin(history.NONE, SITE), TMP), history.pin(history.hide(history.NONE, TMP), SITE)
    )
    assert not history.equals(
        history.pin(history.pin(history.NONE, SITE), API), history.pin(history.pin(history.NONE, API), SITE)
    )
    assert history.equals(history.NONE, history.create([], []))
    assert history.equals(history.NONE, HistoryFolders(pinned=None, hidden=None))
    assert history.equals(
        history.create([], [SITE, TMP]), history.create([], ["/TMP/scratch", "/home/user/projects/SITE"])
    )


def test_the_constructor_keys_folders_and_keeps_a_pinned_one_out_of_the_hidden_ones() -> None:
    folders = history.create([SITE + "/", "/home/user/projects/SITE"], [SITE, TMP, TMP + "/"])

    assert history.pinned_of(folders) == (SITE,)
    assert history.hidden_of(folders) == (TMP,)
    assert history.key("/") == "/"
    assert history.same("/home/user/Site//", "/home/user/site")
    assert history.is_empty(HistoryFolders(pinned=None, hidden=()))
    assert len(history.pinned_of(history.create([f"/p/{n}" for n in range(150)], []))) == history.MAX_FOLDERS


def test_a_pinned_session_goes_first_and_pinning_it_again_moves_it_up() -> None:
    pins = pinned.pin(pinned.pin(pinned.pin(pinned.NONE, pin("a")), pin("b")), pin("a"))

    assert [item.id for item in pins] == ["a", "b"]
    assert pinned.contains(pins, "b")
    assert [item.id for item in pinned.unpin(pins, "b")] == ["a"]


def test_pins_past_the_limit_drop_the_oldest() -> None:
    pins = pinned.NONE
    for index in range(pinned.MAX_PINS + 2):
        pins = pinned.pin(pins, pin(f"s{index}"))

    assert len(pins) == pinned.MAX_PINS
    assert pins[0].id == f"s{pinned.MAX_PINS + 1}"
    assert not pinned.contains(pins, "s0")


def test_a_pin_remembers_what_resuming_the_session_needs() -> None:
    session = RecentSession(
        session_id="abc",
        title="Release notes",
        cwd=SITE,
        last_activity=NOW,
        agent=AgentKind.CODEX,
        account_id="work",
        prompt_text="",
    )

    back = sessions.recent_from(sessions.to_pinned_session(session))

    assert back.session_id == session.session_id
    assert back.title == session.title
    assert back.cwd == session.cwd
    assert back.last_activity == session.last_activity
    assert back.agent == AgentKind.CODEX
    assert back.account_id == "work"


def test_a_long_title_is_cut_in_the_pin() -> None:
    session = RecentSession(
        session_id="abc", title="t" * 250, cwd=SITE, last_activity=NOW, agent=AgentKind.CLAUDE, prompt_text=""
    )

    assert len(sessions.to_pinned_session(session).title) == pinned.MAX_TITLE_LENGTH
    assert pinned.is_empty(pinned.NONE)
    assert pinned.create([pin("a"), pin("a")]) == (pin("a"),)
