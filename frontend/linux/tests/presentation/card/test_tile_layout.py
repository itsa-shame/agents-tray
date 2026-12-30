"""The subscriptions' layout (UI.Tests/Components/Card/TileLayoutTests.cs)."""

from __future__ import annotations

import pytest

from agents_toolkit.presentation.card import tile_layout
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.card.tile_layout import TWO_ROWS_MAX, TileLayout, layout_for
from agents_toolkit.protocol.models import AgentKind, TileMode


@pytest.mark.parametrize(
    ("count", "expected"),
    [(0, TileMode.ROW), (4, TileMode.ROW), (5, TileMode.TWO_ROWS), (16, TileMode.TWO_ROWS), (17, TileMode.LIST)],
)
def test_until_one_is_chosen_the_view_follows_the_number(count: int, expected: TileMode) -> None:
    assert tile_layout.default_view(count) is expected


def test_tiles_past_four_turn_pages_of_four_instead_of_scrolling() -> None:
    items = list(range(1, 10))
    layout = layout_for(9, TileMode.ROW)

    assert layout_for(4, TileMode.ROW).page_count == 1
    assert layout.page_count == 3
    assert not layout.scrolls
    assert layout.page_rows(items, 0) == ((1, 2, 3, 4),)
    assert layout.page_rows(items, 2) == ((9,),)
    assert layout.page_of(4) == 1
    assert layout.page_of(8) == 2
    assert layout.clamp_page(7) == 2
    assert layout.clamp_page(-1) == 0
    assert layout_for(0, TileMode.ROW).page_count == 1


def test_icons_and_the_list_have_one_page() -> None:
    items = list(range(1, 21))
    icons = layout_for(20, TileMode.TWO_ROWS)

    assert icons.page_count == 1
    assert icons.page_of(19) == 0
    assert icons.page_rows(items, 3) == icons.split(items)
    assert layout_for(20, TileMode.LIST).page_count == 1
    assert layout_for(20, TileMode.LIST).page_rows(items, 0) == ()


@pytest.mark.parametrize(("count", "rows"), [(1, (1,)), (5, (3, 2)), (9, (5, 4)), (16, (8, 8)), (19, (10, 9))])
def test_icons_are_two_rows_the_longer_first(count: int, rows: tuple[int, ...]) -> None:
    layout = layout_for(count, TileMode.TWO_ROWS)

    assert layout.mode is TileMode.TWO_ROWS
    assert layout.rows == rows
    assert layout.scrolls == (count > TWO_ROWS_MAX)


def test_the_list_has_no_rows_and_never_scrolls_sideways() -> None:
    assert layout_for(3, TileMode.LIST) == TileLayout(TileMode.LIST, ())
    assert not layout_for(30, TileMode.LIST).scrolls
    assert layout_for(0, TileMode.TWO_ROWS).rows == ()


@pytest.mark.parametrize(
    ("previous", "count", "view", "expected"),
    [
        (4, 5, TileMode.ROW, TileMode.TWO_ROWS),
        (4, 17, TileMode.ROW, TileMode.LIST),
        (16, 17, TileMode.ROW, TileMode.LIST),
        (16, 17, TileMode.TWO_ROWS, TileMode.LIST),
    ],
)
def test_reaching_a_limit_switches_to_the_next_view_once(
    previous: int, count: int, view: TileMode, expected: TileMode
) -> None:
    assert tile_layout.auto_switch(previous, count, view) is expected


@pytest.mark.parametrize(
    ("previous", "count", "view"),
    [
        (5, 6, TileMode.ROW),
        (4, 5, TileMode.TWO_ROWS),
        (4, 5, TileMode.LIST),
        (17, 18, TileMode.TWO_ROWS),
        (6, 5, TileMode.ROW),
        (5, 5, TileMode.ROW),
    ],
)
def test_a_chosen_view_stays_when_no_limit_is_crossed_upward(previous: int, count: int, view: TileMode) -> None:
    assert tile_layout.auto_switch(previous, count, view) is None


def test_splits_items_by_the_rows() -> None:
    assert layout_for(7, TileMode.TWO_ROWS).split(list(range(1, 8))) == ((1, 2, 3, 4), (5, 6, 7))


@pytest.mark.parametrize(
    ("query", "expected"),
    [
        ("", True),
        ("  ", True),
        ("work", True),
        ("WORK codex", True),
        ("plus", True),
        ("work claude", False),
        ("personal", False),
    ],
)
def test_search_needs_every_term_in_the_name_agent_or_plan(query: str, expected: bool) -> None:
    row = AccountRow(
        id="work",
        name="Work",
        plan="Codex · Plus",
        is_default=False,
        can_remove=True,
        limits=(),
        no_data_text=None,
        updated_text="",
        agent=AgentKind.CODEX,
        plan_name="Plus",
    )

    assert tile_layout.matches(row, query) == expected
