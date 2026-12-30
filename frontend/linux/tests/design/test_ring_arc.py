from __future__ import annotations

import math

import pytest

from agents_toolkit.design import ring_arc
from agents_toolkit.design.outline import CurveTo, MoveTo

FIRST_HALF = "M 10 5 C 12.7614 5 15 7.2386 15 10 C 15 12.7614 12.7614 15 10 15"


@pytest.mark.parametrize("fraction", [0, -0.2, math.nan])
def test_nothing_used_draws_nothing(fraction: float) -> None:
    assert ring_arc.path_data(10, 5, fraction) == ""
    assert ring_arc.outline(10, 5, fraction).is_empty


def test_a_quarter_runs_clockwise_from_the_top() -> None:
    assert ring_arc.path_data(10, 5, 0.25) == "M 10 5 C 12.7614 5 15 7.2386 15 10"


def test_half_ends_at_the_bottom() -> None:
    assert ring_arc.path_data(10, 5, 0.5) == FIRST_HALF


def test_three_quarters_take_the_large_arc_and_end_on_the_left() -> None:
    data = ring_arc.path_data(10, 5, 0.75)

    assert data.startswith(FIRST_HALF)
    assert data.endswith(" 5 10")
    assert data.split(" ").count("C") == 3


@pytest.mark.parametrize("fraction", [1, 1.6])
def test_full_or_more_closes_the_circle(fraction: float) -> None:
    assert ring_arc.path_data(10, 5, fraction) == FIRST_HALF + " C 7.2386 15 5 12.7614 5 10 C 5 7.2386 7.2386 5 10 5"


def test_a_small_share_is_one_short_curve() -> None:
    data = ring_arc.path_data(10, 5, 0.1)

    assert data.startswith("M 10 5 C ")
    assert data.endswith(" 12.9389 5.9549")
    assert data.split(" ").count("C") == 1


@pytest.mark.parametrize(
    ("fraction", "expected"),
    [
        (
            0.3333,
            "M 24 1.5 C 32.0376 1.5 39.4648 5.7876 43.4844 12.748 C 47.5039 19.7083 47.5053 28.2843 43.4879 35.2459",
        ),
        (
            0.9,
            "M 24 1.5 C 35.0676 1.5 44.4916 9.5489 46.223 20.4802 C 47.9543 31.4115 41.4788 41.9787 30.9529 45.3988 "
            "C 20.427 48.8188 8.9769 44.0761 3.9524 34.2148 C -1.0722 24.3535 1.821 12.3025 10.7748 5.7971",
        ),
    ],
)
def test_a_tile_ring_matches_the_csharp_path(fraction: float, expected: str) -> None:
    """Paths the C# RingArc writes for the 48 px rings' outer radius."""
    assert ring_arc.path_data(24, 22.5, fraction) == expected


def test_the_outline_is_the_path_as_drawing_commands() -> None:
    outline = ring_arc.outline(10, 5, 0.25)

    assert outline.commands == (MoveTo(10, 5), CurveTo(12.7614, 5, 15, 7.2386, 15, 10))
