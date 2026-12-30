"""The session search (UI.Tests/Components/History/SessionSearchTests.cs, with Linux paths)."""

from __future__ import annotations

import pytest

from agents_toolkit.domain import history
from agents_toolkit.presentation.history import session_search
from agents_toolkit.presentation.history.models import SearchResults
from agents_toolkit.protocol.models import AgentKind, RecentSession
from presentation.card.fakes import recent_session

ALL = "All"
SHOP_API = "/home/user/Projects/shop-api"
SITE = "/home/user/Projects/site"
DOCS = "/home/user/Projects/docs"
OLD_SITE = "/home/user/Archive/site"

SESSIONS = (
    recent_session("a", 1, "Fix the flaky checkout tests", cwd=SHOP_API, prompts="The checkout e2e fails on CI"),
    recent_session("b", 2, "Add dark mode", cwd=SITE, agent=AgentKind.CODEX),
    recent_session("c", 3, "Write release notes", cwd=DOCS),
    recent_session("d", 5, "Миграция базы", cwd=SITE, prompts="Перенеси схему на Postgres"),
    recent_session("e", 30, "Old landing page", cwd=OLD_SITE),
)


def view(query: str | None, folder: str | None = None, page_size: int = 50) -> SearchResults:
    return session_search.view(SESSIONS, query, folder, page_size, ALL)


def ids(results: SearchResults) -> list[str]:
    return [session.session_id for session in results.results]


def test_an_empty_query_lists_every_session_newest_first_with_a_tab_per_folder() -> None:
    results = view("")

    assert ids(results) == ["a", "b", "c", "d", "e"]
    assert results.total == 5
    assert [tab.label for tab in results.tabs] == [ALL, "shop-api", "Projects/site", "docs", "Archive/site"]
    assert [tab.count for tab in results.tabs] == [5, 1, 2, 1, 1]
    assert [tab.folder for tab in results.tabs] == [None, SHOP_API, SITE, DOCS, OLD_SITE]
    assert results.tabs[0].is_selected
    assert not any(tab.is_selected for tab in results.tabs[1:])


@pytest.mark.parametrize(
    ("query", "expected"),
    [("CHECKOUT ci", "a"), ("codex", "b"), ("СХЕМУ postgres", "d"), ("archive", "e"), ("release   notes", "c")],
)
def test_every_term_must_match_the_title_folder_prompts_or_agent_ignoring_case(query: str, expected: str) -> None:
    assert ids(view(query)) == [expected]


def test_accents_are_ignored_like_case() -> None:
    sessions = (recent_session("x", 1, "Café résumé"), recent_session("y", 2, "Ёлка"))

    assert ids(session_search.view(sessions, "cafe RESUME", None, 50, ALL)) == ["x"]
    assert ids(session_search.view(sessions, "елка", None, 50, ALL)) == ["y"]


def test_a_query_nothing_matches_leaves_only_the_all_tab() -> None:
    results = view("kubernetes")

    assert results.results == ()
    assert results.total == 0
    assert [tab.label for tab in results.tabs] == [ALL]


def test_tabs_count_matches_and_hide_folders_without_any_but_keep_the_selected_one() -> None:
    any_tab = view("site")
    selected = view("site", DOCS)

    assert [tab.label for tab in any_tab.tabs] == [ALL, "Projects/site", "Archive/site"]
    assert [tab.count for tab in any_tab.tabs] == [3, 2, 1]
    assert [tab.label for tab in selected.tabs] == [ALL, "Projects/site", "docs", "Archive/site"]
    assert selected.tabs[2].count == 0
    assert selected.tabs[2].is_selected
    assert selected.results == ()


def test_a_folder_tab_lists_only_its_sessions_whatever_the_case_or_trailing_separator() -> None:
    results = view("", "/HOME/user/projects/SITE/")

    assert ids(results) == ["b", "d"]
    assert results.total == 2
    assert not results.tabs[0].is_selected
    assert [tab.folder for tab in results.tabs if tab.is_selected] == [SITE]


def test_results_are_capped_but_the_total_counts_every_match() -> None:
    results = view("", page_size=2)

    assert ids(results) == ["a", "b"]
    assert results.total == 5


def test_results_turn_pages_and_a_page_past_the_end_shows_the_last() -> None:
    second = session_search.view(SESSIONS, "", None, 2, ALL, 1)
    past = session_search.view(SESSIONS, "", None, 2, ALL, 9)

    assert ids(second) == ["c", "d"]
    assert second.page == 1
    assert second.page_count == 3
    assert ids(past) == ["e"]
    assert past.page == 2
    assert view("kubernetes").page_count == 1


def test_a_hidden_folder_leaves_the_history_with_its_sessions() -> None:
    results = session_search.view(SESSIONS, "", None, 50, ALL, folders=history.hide(history.NONE, SITE))

    assert ids(results) == ["a", "c", "e"]
    assert [tab.label for tab in results.tabs] == [ALL, "shop-api", "docs", "site"]
    assert results.tabs[0].count == 3


def test_pinned_tabs_come_right_after_all_in_pin_order_and_stay_without_matches() -> None:
    folders = history.pin(history.pin(history.pin(history.NONE, DOCS), OLD_SITE), "/home/user/Projects/gone")

    results = session_search.view(SESSIONS, "checkout", None, 50, ALL, folders=folders)

    assert [tab.label for tab in results.tabs] == [ALL, "docs", "Archive/site", "shop-api"]
    assert [tab.is_pinned for tab in results.tabs] == [False, True, True, False]
    assert [tab.count for tab in results.tabs] == [1, 0, 0, 1]


def test_terms_split_on_whitespace() -> None:
    assert session_search.terms("  dark \t mode ") == ("dark", "mode")
    assert session_search.terms(None) == ()
    assert session_search.terms("one\x1ftwo") == ("one\x1ftwo",)


def test_folder_names_on_unix_keep_their_separator() -> None:
    sessions: tuple[RecentSession, ...] = (
        recent_session("x", 1, "One", cwd="/home/user/a/site"),
        recent_session("y", 2, "Two", cwd="/home/user/b/site/"),
        recent_session("z", 3, "Three", cwd="/home/user/tools"),
    )

    results = session_search.view(sessions, "", None, 50, ALL)

    assert [tab.label for tab in results.tabs] == [ALL, "a/site", "b/site", "tools"]
