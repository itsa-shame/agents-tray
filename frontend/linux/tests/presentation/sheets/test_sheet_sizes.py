"""A sheet's size under its corner grip (SheetSizesTests.cs)."""

from __future__ import annotations

from agents_toolkit.presentation.sheets.sheet_sizes import SheetSize, resized

OPENING = SheetSize(640, 488)
ROOM = SheetSize(1000, 700)


def test_each_side_grows_by_twice_the_move_so_the_corner_follows_the_pointer() -> None:
    assert resized(OPENING, 50, 20, OPENING, ROOM) == SheetSize(740, 528)


def test_the_card_never_gets_smaller_than_it_opens() -> None:
    assert resized(SheetSize(700, 500), -100, -100, OPENING, ROOM) == OPENING


def test_the_card_stops_at_the_window_s_room() -> None:
    assert resized(OPENING, 400, 400, OPENING, ROOM) == ROOM


def test_a_window_smaller_than_the_opening_size_keeps_the_opening_size() -> None:
    assert resized(SheetSize(500, 400), 30, 30, OPENING, SheetSize(500, 400)) == OPENING
