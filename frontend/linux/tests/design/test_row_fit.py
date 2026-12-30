from __future__ import annotations

import math

import pytest

from agents_toolkit.design import row_fit


def test_items_that_fit_keep_their_natural_widths() -> None:
    assert row_fit.widths([70, 40], [True, True], 8, 200) == (70, 40)


def test_the_last_shrinking_item_gives_up_the_excess_first() -> None:
    # 70 + 8 + 40 = 118, 18 too wide: the plan (last) loses 18, the name keeps its width.
    assert row_fit.widths([70, 40], [True, True], 8, 100) == (70, 22)


def test_an_earlier_shrinking_item_gives_up_what_the_last_one_could_not() -> None:
    # 50 too wide: the plan goes to nothing (40), the name loses the other 10.
    assert row_fit.widths([70, 40], [True, True], 8, 68) == (60, 0)


def test_items_that_do_not_shrink_keep_their_width_even_when_the_row_stays_too_wide() -> None:
    # A tile's name row: dot 6, configuration mark 9, name 56, spacing 4, in 68.
    assert row_fit.widths([6, 9, 56], [False, False, True], 4, 68) == (6, 9, 45)
    assert row_fit.widths([6, 9, 56], [False, False, True], 4, 10) == (6, 9, 0)


def test_an_unbounded_row_keeps_every_natural_width() -> None:
    assert row_fit.widths([300, 200], [True, True], 8, math.inf) == (300, 200)


def test_an_empty_row_has_no_widths() -> None:
    assert row_fit.widths([], [], 8, 100) == ()


def test_negative_natural_widths_count_as_nothing() -> None:
    assert row_fit.widths([-5, 40], [True, True], 0, 100) == (0, 40)


def test_natural_widths_and_shrink_flags_must_pair_up() -> None:
    with pytest.raises(ValueError, match="2 widths but 1 shrink flags"):
        row_fit.widths([70, 40], [True], 8, 100)
