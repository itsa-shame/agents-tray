"""The card's and the history's row items (UI/Components/Card/ViewModels/AccountItem.cs, TileRowItem.cs, PageDot.cs;
History/ViewModels/RecentItem.cs, PagerItem.cs: no C# tests, their computed members)."""

from __future__ import annotations

import dataclasses

from agents_toolkit.presentation.card.items import AccountItem, PageDot, TileRowItem
from agents_toolkit.presentation.card.models import AccountRow, LimitLevel, LimitRow, RecentRow
from agents_toolkit.presentation.history.items import PagerItem, RecentItem
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import Language, LimitWindow
from presentation.card.fakes import RecordingRows

EN = texts_for(Language.EN)


def limit(percent_text: str, window: LimitWindow) -> LimitRow:
    return LimitRow(
        label="", percent=41, percent_text=percent_text, reset_text="", level=LimitLevel.NORMAL, window=window
    )


def row(*limits: LimitRow, config_name: str = "", is_default: bool = True) -> AccountRow:
    return AccountRow(
        id="main",
        name="Main",
        plan="Max 5x",
        is_default=is_default,
        can_remove=False,
        limits=limits,
        no_data_text=None,
        updated_text="",
        config_name=config_name,
    )


def test_a_tile_names_its_configuration_and_an_icon_shows_the_default_dot() -> None:
    commands = RecordingRows().commands()
    tile = AccountItem(row(config_name="Plan"), True, commands, EN)
    icon = AccountItem(row(), False, commands, EN, icon=True)

    assert tile.show_name
    assert tile.show_config_mark
    assert tile.config_label == "Plan"
    assert tile.config_tip == f"{EN.configuration_menu}: Plan"
    assert not tile.show_corner_dot
    assert not icon.show_name
    assert icon.show_corner_dot
    assert not icon.show_config_mark
    assert icon.config_label == EN.no_configuration


def test_the_list_line_reads_both_rings_with_a_dash_for_a_missing_one() -> None:
    commands = RecordingRows().commands()

    both = AccountItem(row(limit("41%", LimitWindow.FIVE_HOUR), limit("22%", LimitWindow.WEEKLY)), True, commands, EN)
    outer = AccountItem(row(limit("41%", LimitWindow.FIVE_HOUR)), True, commands, EN)

    assert both.rings_text == "41% · 22%"
    assert outer.rings_text == "41% · —"


def test_items_compare_by_their_data_with_the_shared_commands() -> None:
    commands = RecordingRows().commands()

    assert AccountItem(row(), True, commands, EN) == AccountItem(row(), True, commands, EN)
    assert AccountItem(row(), True, commands, EN) != AccountItem(row(), True, RecordingRows().commands(), EN)
    assert PageDot(1, True, lambda _: None) == PageDot(1, True, lambda _: None)
    assert TileRowItem((AccountItem(row(), True, commands, EN, icon=True),)).icons
    assert not TileRowItem(()).icons


def test_a_history_row_has_no_resume_button_and_a_pin_tip_that_follows_the_pin() -> None:
    commands = RecordingRows().commands()
    recent = RecentRow(session_id="abc", title="Title", details="", cwd="/home/user/site")

    card_row = RecentItem(recent, commands, EN)
    history_row = RecentItem(dataclasses.replace(recent, is_pinned=True), commands, EN, in_history=True)

    assert card_row.show_resume_button
    assert card_row.pin_tip == EN.pin_session
    assert not history_row.show_resume_button
    assert history_row.pin_tip == EN.unpin_session
    assert PagerItem(-1, "…", False, True, lambda _: None).is_page is False
