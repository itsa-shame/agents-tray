"""The card's view model (UI/Components/Card/ViewModels/CardViewModel.cs: no C# tests; its behaviour as the card and
the tray controller use it)."""

from __future__ import annotations

import asyncio
import dataclasses
from collections.abc import Mapping

from agents_tray.domain import accounts, pinned, sessions
from agents_tray.presentation.card.view_model import CardViewModel
from agents_tray.presentation.platform import CardDirection
from agents_tray.presentation.texts import texts_for
from agents_tray.protocol.models import (
    Account,
    AccountsState,
    AgentKind,
    Language,
    SessionStatus,
    TileColor,
    TileLook,
    TileMode,
)
from presentation.card.fakes import (
    NOW,
    SITE,
    FakeActions,
    FakeSettings,
    FakeState,
    active_session,
    recent_session,
    snapshot,
)

EN = texts_for(Language.EN)


def claude_accounts(count: int, default: str = accounts.MAIN_ID) -> AccountsState:
    """Claude's main subscription and `count - 1` token ones (w1, w2…)."""
    extra = tuple(
        Account(
            id=f"w{n}", name=f"Work {n}", is_main=False, protected_token="c", created_at=NOW, agent=AgentKind.CLAUDE
        )
        for n in range(1, count)
    )
    return dataclasses.replace(
        accounts.initial(NOW), accounts=(*accounts.initial(NOW).accounts, *extra), default_account_id=default
    )


def state(
    count: int = 1,
    *,
    view: TileMode | None = None,
    tiles: Mapping[str, TileLook] | None = None,
    default: str = accounts.MAIN_ID,
    language: Language = Language.EN,
) -> FakeState:
    base = FakeState()
    config = dataclasses.replace(
        base.config, subscription_view=view, tiles=tiles if tiles is not None else base.config.tiles, language=language
    )
    return FakeState(config=config, accounts=claude_accounts(count, default))


def card(
    *, search_in_card: bool = False, settings_in_card: bool = False
) -> tuple[CardViewModel, FakeActions, FakeSettings]:
    actions = FakeActions()
    settings = FakeSettings()
    view_model = CardViewModel(actions, EN, search_in_card, settings_in_card, settings, True)
    return view_model, actions, settings


def watched(view_model: CardViewModel) -> list[str]:
    names: list[str] = []
    view_model.watch_all(names.append)
    return names


def test_a_refresh_shows_the_tiles_the_default_selected_and_what_new_agent_starts() -> None:
    view_model, actions, settings = card()

    view_model.apply(snapshot(), state(3, default="w1"))
    view_model.new_agent()

    assert [item.row.id for item in view_model.accounts] == ["main", "w1", "w2"]
    assert [item.is_selected for item in view_model.accounts] == [False, True, False]
    assert view_model.selected_tile is not None
    assert view_model.selected_tile.id == "w1"
    assert view_model.launch_name == "Claude · Work 1"
    assert view_model.has_launch_name
    assert view_model.default_folder == "/home/user"
    assert view_model.new_agent_tip == "Claude · Work 1 · /home/user"
    assert view_model.tile_mode is TileMode.ROW
    assert len(view_model.tile_rows) == 1
    assert not view_model.show_pager
    assert actions.calls == [("new_agent_on", ("w1", None))]
    assert [tile.id for tile in settings.tiles] == ["main", "w1", "w2"]
    assert view_model.has_agents


def test_a_selected_tile_stays_selected_across_refreshes() -> None:
    view_model, _, _ = card()
    view_model.apply(snapshot(), state(3))

    view_model.accounts[2].commands.select_account("w2")
    view_model.apply(snapshot(), state(3))

    assert view_model.selected_tile is not None
    assert view_model.selected_tile.id == "w2"


def test_sessions_and_recent_fill_their_sections_with_pins_first() -> None:
    view_model, _, settings = card()
    pins = pinned.pin(pinned.NONE, sessions.to_pinned_session(recent_session("old", 300)))
    published = state()
    published = dataclasses.replace(published, config=dataclasses.replace(published.config, pinned_sessions=pins))
    scan = snapshot(
        sessions=[active_session("s1"), active_session("s2", SessionStatus.IDLE)],
        recent=[recent_session("a", 1), recent_session("b", 2)],
        recent_folders=[SITE + "/", "/home/user/docs"],
    )

    view_model.apply(scan, published)

    assert [item.row.session_id for item in view_model.sessions] == ["s1", "s2"]
    assert view_model.session_count == "2"
    assert view_model.session_summary == "1 working · 1 idle"
    assert not view_model.has_no_sessions
    assert [item.row.session_id for item in view_model.recent] == ["old", "a", "b"]
    assert [item.row.is_pinned for item in view_model.recent] == [True, False, False]
    assert view_model.has_recent
    assert view_model.recent_folders == (SITE + "/", "/home/user/docs")
    assert settings.known_folders == [SITE, "/home/user/docs"]
    assert view_model.error is None


def test_a_brief_scan_keeps_the_recent_sessions_of_the_last_detailed_one() -> None:
    view_model, _, _ = card()
    view_model.apply(snapshot(recent=[recent_session("a")], recent_folders=[SITE]), state())

    view_model.apply(snapshot(detailed=False), state())

    assert [item.row.session_id for item in view_model.recent] == ["a"]
    assert view_model.recent_folders == (SITE,)


def test_a_failed_scan_says_so_and_no_agent_shows_the_way_to_installations() -> None:
    view_model, _, _ = card()
    names = watched(view_model)

    view_model.apply(snapshot(installed=(), error="boom"), state())

    assert view_model.error == EN.read_error
    assert view_model.has_error
    assert not view_model.has_agents
    assert view_model.no_agents
    assert view_model.accounts == ()
    assert view_model.launch_name == ""
    assert {"error", "has_error", "has_agents", "no_agents"} <= set(names)


def test_hidden_tiles_leave_the_card_but_not_the_settings() -> None:
    view_model, actions, settings = card()
    hidden = {"w1": TileLook(hidden=True, color=TileColor.NONE)}

    view_model.apply(snapshot(), state(2, tiles=hidden))
    view_model.hide_tile("main")
    view_model.set_tile_color("main", TileColor.TEAL)
    view_model.show_all_tiles()

    assert [item.row.id for item in view_model.accounts] == ["main"]
    assert view_model.hidden_tile_count == 1
    assert not view_model.all_tiles_hidden
    assert [tile.id for tile in settings.tiles] == ["main", "w1"]
    assert view_model.look_of("w1").hidden
    assert actions.calls == [
        ("set_tile_look", (None, "main", TileLook(hidden=True, color=TileColor.NONE))),
        ("set_tile_look", (None, "main", TileLook(hidden=False, color=TileColor.TEAL))),
        ("show_all_tiles", ()),
    ]


def test_with_every_tile_hidden_the_tile_area_says_how_to_bring_them_back() -> None:
    view_model, _, _ = card()
    hidden = {"main": TileLook(hidden=True, color=TileColor.BLUE)}

    view_model.apply(snapshot(), state(1, tiles=hidden))

    assert view_model.all_tiles_hidden
    assert view_model.selected_tile is None
    assert view_model.new_agent_tip == "/home/user"


def test_tiles_take_their_background_and_icons_their_mode() -> None:
    view_model, _, _ = card()
    tinted = {"w1": TileLook(hidden=False, color=TileColor.PINK)}

    view_model.apply(snapshot(), state(6, tiles=tinted))

    assert view_model.tile_mode is TileMode.TWO_ROWS
    assert [len(tile_row.tiles) for tile_row in view_model.tile_rows] == [3, 3]
    assert all(tile_row.icons for tile_row in view_model.tile_rows)
    assert view_model.accounts[1].tint is TileColor.PINK
    assert view_model.accounts[0].tint is TileColor.NONE
    assert view_model.show_tile_rows
    assert not view_model.show_tile_list


def test_tiles_turn_pages_and_a_refresh_keeps_the_page() -> None:
    view_model, _, _ = card()
    turns: list[int] = []
    view_model.page_turned.connect(turns.append)
    view_model.apply(snapshot(), state(6, view=TileMode.ROW))

    view_model.next_page()
    view_model.apply(snapshot(), state(6, view=TileMode.ROW))

    assert [dot.is_current for dot in view_model.page_dots] == [False, True]
    assert view_model.show_pager
    assert [item.row.id for item in view_model.tile_rows[0].tiles] == ["w4", "w5"]
    assert view_model.can_go_to_previous_page
    assert not view_model.can_go_to_next_page
    assert turns == [1]

    view_model.page_dots[0].go(0)
    view_model.go_to_page(5)

    assert [item.row.id for item in view_model.tile_rows[0].tiles] == ["main", "w1", "w2", "w3"]
    assert turns == [1, -1]


def test_the_page_follows_the_selection_only_when_the_selected_tile_is_gone() -> None:
    view_model, _, _ = card()
    view_model.apply(snapshot(), state(6, view=TileMode.ROW, default="w5"))

    assert [dot.is_current for dot in view_model.page_dots] == [False, True]

    view_model.accounts[4].commands.select_account("w4")
    view_model.apply(snapshot(), state(6, view=TileMode.ROW))

    assert [dot.is_current for dot in view_model.page_dots] == [False, True]

    hidden = {"w4": TileLook(hidden=True, color=TileColor.NONE)}
    view_model.apply(snapshot(), state(6, view=TileMode.ROW, tiles=hidden))

    assert view_model.selected_tile is not None
    assert view_model.selected_tile.id == "main"
    assert [dot.is_current for dot in view_model.page_dots] == [True, False]


def test_a_chosen_view_switches_once_when_the_number_grows_past_its_limit() -> None:
    view_model, actions, _ = card()
    view_model.apply(snapshot(), state(4, view=TileMode.ROW))

    view_model.apply(snapshot(), state(5, view=TileMode.ROW))

    assert view_model.tile_mode is TileMode.TWO_ROWS
    assert actions.calls == [("set_subscription_view", (TileMode.TWO_ROWS,))]


def test_the_view_menu_chooses_the_list_and_its_search_filters_the_lines() -> None:
    view_model, actions, _ = card()
    view_model.apply(snapshot(), state(3))
    names = watched(view_model)

    view_model.choose_view(TileMode.LIST)
    view_model.tile_query = "work 2"

    assert view_model.tile_mode is TileMode.LIST
    assert view_model.show_tile_list
    assert view_model.tile_rows == ()
    assert [item.row.id for item in view_model.list_tiles] == ["w2"]
    assert actions.calls == [("set_subscription_view", (TileMode.LIST,))]
    assert {"tile_mode", "show_tile_list", "show_tile_rows", "view_icon", "tile_query", "list_tiles"} <= set(names)


def test_a_refresh_that_changes_nothing_raises_nothing_about_the_tiles() -> None:
    view_model, _, _ = card()
    view_model.apply(snapshot(), state(3))
    names = watched(view_model)

    view_model.apply(snapshot(), state(3))

    assert "accounts" not in names
    assert "tile_rows" not in names
    assert "sessions" not in names


def test_the_add_form_adds_a_subscription_and_closes() -> None:
    async def run() -> None:
        view_model, actions, _ = card()
        view_model.start_add()
        view_model.account_name = "Work"
        view_model.account_token = "sk-ant-token"

        task = view_model.confirm_add()
        assert view_model.busy
        assert view_model.confirm_add() is None
        assert task is not None
        await task

        assert actions.calls == [("add_account", (None, "Work", "sk-ant-token"))]
        assert not view_model.adding
        assert view_model.show_main
        assert (view_model.account_name, view_model.account_token) == ("", "")
        assert not view_model.busy

    asyncio.run(run())


def test_a_refused_subscription_keeps_the_form_and_the_token() -> None:
    async def run() -> None:
        view_model, actions, _ = card()
        actions.add_error = "taken"
        changes: list[str] = []
        view_model.adding_changed.connect(lambda: changes.append("adding"))
        view_model.start_add()
        view_model.account_token = "sk-ant-token"

        task = view_model.confirm_add()
        assert task is not None
        await task

        assert view_model.adding
        assert not view_model.show_main
        assert view_model.add_error == "taken"
        assert view_model.has_add_error
        assert view_model.account_token == "sk-ant-token"

        view_model.cancel_add()

        assert (view_model.adding, view_model.add_error, view_model.account_token) == (False, None, "")
        assert changes == ["adding", "adding"]

    asyncio.run(run())


def test_history_opens_the_search_afresh_and_brings_an_open_one_forward() -> None:
    view_model, _, _ = card(search_in_card=True)
    events: list[str] = []
    view_model.searching_changed.connect(lambda: events.append("searching"))
    view_model.search_shown_again.connect(lambda: events.append("again"))

    view_model.open_search()

    assert view_model.searching
    assert view_model.show_search_panel
    assert not view_model.show_main
    assert view_model.search.is_loading

    view_model.open_search()
    view_model.close_search()

    assert events == ["searching", "again", "searching"]
    assert view_model.show_main


def test_resuming_a_session_closes_the_search_first() -> None:
    view_model, actions, _ = card()
    view_model.apply(snapshot(recent=[recent_session("a")]), state())
    view_model.open_search()

    item = view_model.recent[0]
    item.commands.resume(item.row)

    assert not view_model.searching
    assert actions.calls == [("resume", ("a",))]


def test_the_folders_the_history_reads_go_to_the_settings() -> None:
    view_model, _, settings = card()
    view_model.apply(snapshot(recent_folders=[SITE]), state())

    view_model.open_search()
    view_model.search.load([recent_session("a", cwd="/home/user/docs/")], EN, NOW, False)

    assert settings.known_folders == [SITE, "/home/user/docs"]


def test_the_settings_open_and_close_once() -> None:
    view_model, _, settings = card(settings_in_card=True)
    events: list[str] = []
    view_model.settings_open_changed.connect(lambda: events.append("settings"))
    view_model.settings_requested.connect(lambda: events.append("requested"))
    view_model.installations_requested.connect(lambda: events.append("installations"))

    view_model.request_settings()
    view_model.request_installations()
    view_model.open_settings()

    assert view_model.settings_open
    assert view_model.show_settings_panel
    assert not view_model.show_main

    view_model.close_settings()
    view_model.close_settings()

    assert settings.closed_count == 1
    assert events == ["requested", "installations", "settings", "settings"]
    assert view_model.settings is settings


def test_a_card_hanging_from_a_top_tray_is_mirrored() -> None:
    view_model, _, _ = card()
    names = watched(view_model)

    view_model.direction = CardDirection.DOWNWARD

    assert view_model.opens_downward
    assert view_model.title_strip_at_bottom
    assert names == ["direction", "opens_downward", "title_strip_at_bottom"]
    assert not CardViewModel(
        FakeActions(), EN, False, False, FakeSettings(), False, caption_fixed_on_top=True
    ).title_strip_at_bottom


def test_buttons_raise_their_requests_and_rows_their_actions() -> None:
    async def run() -> None:
        view_model, actions, _ = card()
        view_model.apply(snapshot(sessions=[active_session("s1")]), state())
        requested: list[object] = []
        view_model.add_menu_requested.connect(lambda: requested.append("add"))
        view_model.view_menu_requested.connect(lambda: requested.append("view"))
        view_model.folders_menu_requested.connect(lambda: requested.append("folders"))
        view_model.tile_menu_requested.connect(requested.append)
        view_model.config_menu_requested.connect(lambda account_id: requested.append("config:" + account_id))

        view_model.show_add_menu()
        view_model.show_view_menu()
        view_model.show_folders_menu()
        tile = view_model.accounts[0]
        tile.commands.tile_menu(tile.row.id)
        tile.commands.config_menu(tile.row.id)
        session = view_model.sessions[0]
        session.commands.focus(session.row)
        session.commands.stop(session.row)
        session.commands.open_folder(session.row.cwd)
        tile.commands.remove_account(tile.row)
        view_model.get_token()
        await asyncio.sleep(0)

        assert requested == ["add", "view", "folders", "main", "config:main"]
        assert sorted(actions.names()) == ["focus", "open_folder", "open_setup_token", "remove_account", "stop"]

    asyncio.run(run())


def test_the_texts_follow_the_settings_language() -> None:
    view_model, _, _ = card()

    view_model.apply(snapshot(), state(language=Language.RU))

    assert view_model.t is texts_for(Language.RU)
    assert view_model.accounts[0].t is texts_for(Language.RU)
