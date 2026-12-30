from __future__ import annotations

import pytest

from agents_toolkit.design import mark_geometry
from agents_toolkit.design._rounding import format_number, round_digits, round_half_away
from agents_toolkit.design.badge_text import BadgeText

SQUARE = ((0.0, 0.0), (2.0, 0.0), (2.0, 2.0), (0.0, 2.0))  # clockwise on screen (y down)


def test_a_circle_includes_its_edge() -> None:
    assert mark_geometry.in_circle(3, 0, 0, 0, 3)
    assert not mark_geometry.in_circle(3, 0.01, 0, 0, 3)


def test_a_rounded_rect_cuts_its_corners() -> None:
    assert mark_geometry.in_rounded_rect(5, 5, 0, 0, 10, 10, 2)
    assert mark_geometry.in_rounded_rect(5, 0, 0, 0, 10, 10, 2)
    assert not mark_geometry.in_rounded_rect(0.2, 0.2, 0, 0, 10, 10, 2)
    assert not mark_geometry.in_rounded_rect(11, 5, 0, 0, 10, 10, 2)


def test_a_convex_polygon_holds_what_is_right_of_every_edge() -> None:
    assert mark_geometry.in_convex_polygon(1, 1, SQUARE)
    assert mark_geometry.in_convex_polygon(0, 1, SQUARE)
    assert not mark_geometry.in_convex_polygon(3, 1, SQUARE)
    assert not mark_geometry.in_convex_polygon(1, 1, tuple(reversed(SQUARE)))


@pytest.mark.parametrize(("x", "y", "expected"), [(1, 1, 1.0), (-3, 4, 5.0), (5, 0, 3.0), (1, 0, 0.0)])
def test_the_distance_to_a_segment_is_to_its_nearest_point(x: float, y: float, expected: float) -> None:
    assert mark_geometry.distance_to_segment(x, y, 0, 0, 2, 0) == expected


def test_a_point_segment_measures_to_the_point() -> None:
    assert mark_geometry.distance_to_segment(3, 4, 0, 0, 0, 0) == 5.0


def test_badge_digits_are_centred_strokes() -> None:
    one = BadgeText.layout("1", 10, 10, 10)
    nine_plus = BadgeText.layout("9+", 10, 10, 10)

    assert len(one.strokes) == 2
    assert len(nine_plus.strokes) == 10 + 2
    assert one.contains(10.5, 10)  # on the digit's stem
    assert not one.contains(7, 10)
    assert nine_plus.half_width == 0.5  # thin cells fall back to the minimum width
    assert BadgeText.layout("x", 10, 10, 10).strokes == ()


@pytest.mark.parametrize(
    ("value", "expected"), [(0.5, 1.0), (-0.5, -1.0), (2.5, 3.0), (0.49999999999999994, 0.0), (-1.2, -1.0)]
)
def test_rounding_goes_half_away_from_zero_exactly(value: float, expected: float) -> None:
    assert round_half_away(value) == expected


def test_rounding_to_digits_scales_like_dotnet() -> None:
    assert round_digits(0.00005, 4) == 0.0  # 0.5 after scaling, to even
    assert round_digits(0.00025, 4) == 0.0002
    assert round_digits(0.00035, 4) == 0.0004
    assert round_digits(1.00005, 4) == 1.0001  # 10000.500000000002 after scaling; Python's round() gives 1.0
    assert round_digits(2e16 + 2, 4) == 2e16 + 2


@pytest.mark.parametrize(
    ("value", "expected"), [(-0.00001, "0"), (1.0, "1"), (-2.5, "-2.5"), (3.14159, "3.1416"), (100.10001, "100.1")]
)
def test_numbers_print_like_csharp(value: float, expected: str) -> None:
    assert format_number(value) == expected
