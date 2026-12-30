"""Where the app's menus open (UI.Tests/Components/Menus/MenuPlacementTests.cs)."""

from __future__ import annotations

from agents_toolkit.presentation.menus.models import MenuFrame
from agents_toolkit.presentation.menus.placement import place

CHROME = 10.0
EDGE = 8.0


def test_opens_at_the_pointer_when_it_fits() -> None:
    frame = place(380, 500, 100, 60, 150, 120, CHROME, EDGE)

    assert frame == MenuFrame(100, 60, 160, 130, 120)
    assert not frame.scrolls(120)


def test_goes_left_of_the_pointer_near_the_right_edge() -> None:
    assert place(380, 500, 350, 60, 150, 120, CHROME, EDGE).left == 190  # its right edge at the pointer


def test_stays_inside_when_neither_side_has_room() -> None:
    assert place(380, 500, 180, 60, 300, 120, CHROME, EDGE).left == 380 - EDGE - 310


def test_opens_upward_near_the_bottom() -> None:
    assert place(380, 500, 100, 450, 150, 120, CHROME, EDGE).top == 450 - 130  # its bottom at the pointer


def test_a_menu_taller_than_either_side_moves_up_until_it_fits() -> None:
    frame = place(380, 500, 100, 250, 150, 400, CHROME, EDGE)

    assert frame.top == 500 - EDGE - 410
    assert frame.height == 410
    assert not frame.scrolls(400)


def test_a_menu_taller_than_the_page_scrolls() -> None:
    frame = place(380, 500, 100, 250, 150, 33 * 32, CHROME, EDGE)

    assert frame.top == EDGE
    assert frame.height == 500 - 2 * EDGE
    assert frame.list_height == 500 - 2 * EDGE - CHROME
    assert frame.scrolls(33 * 32)


def test_a_wide_menu_takes_the_page_width_at_most() -> None:
    frame = place(380, 500, 100, 60, 900, 120, CHROME, EDGE)

    assert frame.left == EDGE
    assert frame.width == 380 - 2 * EDGE


def test_a_pointer_outside_the_page_counts_as_its_edge() -> None:
    frame = place(380, 500, -40, -40, 150, 120, CHROME, EDGE)

    assert frame.left == EDGE
    assert frame.top == EDGE
