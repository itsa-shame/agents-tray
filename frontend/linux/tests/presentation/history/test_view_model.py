"""The session search panel (UI/Components/History/ViewModels/SessionSearchViewModel.cs: no C# tests; its behaviour
as the card and the history window use it)."""

from __future__ import annotations

from agents_toolkit.domain import accounts, history, pinned, sessions
from agents_toolkit.presentation.history.view_model import PAGE_SIZE, SessionSearchViewModel
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import Language, RecentSession
from presentation.card.fakes import NOW, SITE, RecordingRows, recent_session

EN = texts_for(Language.EN)
DOCS = "/home/user/projects/docs"


def search(rows: RecordingRows | None = None) -> tuple[SessionSearchViewModel, list[str]]:
    closed: list[str] = []
    view_model = SessionSearchViewModel((rows or RecordingRows()).commands(), EN, lambda: closed.append("closed"))
    return view_model, closed


def many(count: int) -> list[RecentSession]:
    return [recent_session(f"s{n}", n + 1, cwd=SITE if n % 2 == 0 else DOCS) for n in range(count)]


def test_the_search_starts_reading_then_lists_the_sessions_read() -> None:
    view_model, _ = search()
    folders_read: list[str] = []
    view_model.folders_read.connect(lambda: folders_read.append("read"))

    view_model.begin(EN)

    assert view_model.is_loading
    assert view_model.tabs == ()
    assert view_model.results == ()
    assert not view_model.has_no_results
    assert view_model.range_text == ""

    view_model.load([recent_session("a", 1), recent_session("b", 2, cwd=DOCS + "/")], EN, NOW, False)

    assert not view_model.is_loading
    assert [tab.label for tab in view_model.tabs] == ["All", "site", "docs"]
    assert [tab.count_text for tab in view_model.tabs] == ["2", "1", "1"]
    assert [item.row.session_id for item in view_model.results] == ["a", "b"]
    assert all(item.in_history for item in view_model.results)
    assert view_model.range_text == EN.search_range_text(1, 2, 2)
    assert view_model.folders == (SITE, DOCS)
    assert folders_read == ["read"]


def test_typing_filters_from_the_first_page_and_a_tab_narrows_to_its_folder() -> None:
    view_model, _ = search()
    view_model.begin(EN)
    view_model.load([recent_session("a", 1, "Dark mode"), recent_session("b", 2, "Docs", cwd=DOCS)], EN, NOW, False)
    names: list[str] = []
    view_model.watch_all(names.append)

    view_model.query = "dark"

    assert [item.row.session_id for item in view_model.results] == ["a"]
    assert {"query", "results", "tabs", "range_text"} <= set(names)

    view_model.query = ""
    docs = view_model.tabs[2]
    docs.select(docs.folder)

    assert [item.row.session_id for item in view_model.results] == ["b"]
    assert [tab.is_selected for tab in view_model.tabs] == [False, False, True]


def test_nothing_found_says_so_and_a_failure_shows_the_error() -> None:
    view_model, _ = search()
    view_model.begin(EN)
    view_model.load([recent_session("a")], EN, NOW, False)

    view_model.query = "kubernetes"

    assert view_model.has_no_results

    view_model.begin(EN)
    view_model.fail("cannot read")

    assert view_model.error == "cannot read"
    assert view_model.has_error
    assert not view_model.has_no_results
    assert view_model.query == ""


def test_results_come_in_pages_with_a_pager_and_page_changes_scroll_up() -> None:
    view_model, _ = search()
    view_model.begin(EN)
    view_model.load(many(PAGE_SIZE * 4 + 5), EN, NOW, False)
    scrolled: list[str] = []
    view_model.page_changed.connect(lambda: scrolled.append("top"))

    assert view_model.has_pages
    assert [item.label for item in view_model.pages] == ["1", "2", "…", "5"]
    assert not view_model.can_go_to_previous_page
    assert view_model.can_go_to_next_page

    view_model.next_page()
    last = view_model.pages[-1]
    last.go(last.page)

    assert [item.label for item in view_model.pages] == ["1", "…", "4", "5"]
    assert [item.is_current for item in view_model.pages] == [False, False, False, True]
    assert view_model.range_text == EN.search_range_text(121, 125, 125)
    assert not view_model.can_go_to_next_page
    assert scrolled == ["top", "top"]

    view_model.go_to_page(4)
    view_model.go_to_page(9)

    assert scrolled == ["top", "top"]


def test_the_rows_follow_the_pins_and_the_hidden_folders() -> None:
    view_model, _ = search()
    view_model.begin(EN)
    view_model.load([recent_session("a"), recent_session("b", 2, cwd=DOCS)], EN, NOW, False)
    pins = pinned.pin(pinned.NONE, sessions.to_pinned_session(recent_session("a")))
    state = accounts.initial(NOW)

    view_model.apply_config(history.hide(history.NONE, DOCS), pins, state)

    assert [(item.row.session_id, item.row.is_pinned) for item in view_model.results] == [("a", True)]
    assert view_model.is_pinned(SITE) is False

    view_model.apply_config(history.pin(history.NONE, SITE), pins, state)

    assert view_model.is_pinned(SITE + "/")
    assert [tab.is_pinned for tab in view_model.tabs] == [False, True, False]


def test_a_tab_s_right_click_asks_for_its_menu_and_rows_run_their_commands() -> None:
    rows = RecordingRows()
    view_model, closed = search(rows)
    view_model.begin(EN)
    view_model.load([recent_session("a")], EN, NOW, False)
    menus: list[str] = []
    view_model.tab_menu_requested.connect(menus.append)

    for tab in view_model.tabs:
        tab.menu(tab.folder)
    item = view_model.results[0]
    item.commands.resume(item.row)
    item.commands.toggle_pin(item.row)
    view_model.close()

    assert menus == [SITE]
    assert rows.calls == [("resume", "a"), ("toggle_pin", "a")]
    assert closed == ["closed"]
