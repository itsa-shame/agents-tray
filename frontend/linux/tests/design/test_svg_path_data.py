from __future__ import annotations

from collections.abc import Iterable

import pytest

from agents_toolkit.design import svg_path_data
from agents_toolkit.design.path_segment import PathSegment
from agents_toolkit.design.svg_path_data import PathDataError


def _number(value: float) -> str:
    """C#'s double.ToString(InvariantCulture) for the short numbers here."""
    return str(int(value)) if value.is_integer() else repr(value)


def _describe(segments: Iterable[PathSegment]) -> str:
    return " | ".join(s.command + ("" if not s.args else " " + " ".join(_number(a) for a in s.args)) for s in segments)


@pytest.mark.parametrize(
    ("data", "expected"),
    [
        ("M0 0a6.105 6.105 0 013.046-.415", "M 0 0 | a 6.105 6.105 0 0 1 3.046 -0.415"),
        ("m50.228 170.321 50.357-28.257.843-2.463", "m 50.228 170.321 | l 50.357 -28.257 | l 0.843 -2.463"),
        (
            "M79.917,75.250 C84.583,78.750 91.583,76.417 85.167,70.000 Z",
            "M 79.917 75.25 | C 84.583 78.75 91.583 76.417 85.167 70 | Z",
        ),
        ("M1e2-1E-1h.5v-.25", "M 100 -0.1 | h 0.5 | v -0.25"),
        ("M0 0a.5.5 0 1 0 1 1 .5.5 0 0 11 1z", "M 0 0 | a 0.5 0.5 0 1 0 1 1 | a 0.5 0.5 0 0 1 1 1 | z"),
    ],
)
def test_parses_the_compact_svg_grammar(data: str, expected: str) -> None:
    assert _describe(svg_path_data.parse(data)) == expected


@pytest.mark.parametrize(
    "data",
    [
        "M0 0 X1 1",
        "M0 0 a1 1 0 2 1 1 1",
        "1 2",
        "M0",
        "M0 0 C1 1 2 2",
        "M0 0 Z 1",
        "",
        "M0 0 L1 -",
        "M1e999 0",
        "M1e 2",
    ],
)
def test_rejects_malformed_path_data(data: str) -> None:
    with pytest.raises(PathDataError):
        svg_path_data.parse(data)


@pytest.mark.parametrize(
    ("data", "expected"),
    [
        ("m1 1 h2 v2 l-1 1 z m1 0 l1 1", "M 1 1 L 3 1 L 3 3 L 2 4 Z M 2 1 L 3 2"),
        ("M0 0 1 1 2 2", "M 0 0 L 1 1 L 2 2"),
        ("M0 0 H5 V5 h-1 v-1", "M 0 0 L 5 0 L 5 5 L 4 5 L 4 4"),
        ("M0 0 C1 0 2 1 2 2 S3 4 4 4", "M 0 0 C 1 0 2 1 2 2 C 2 3 3 4 4 4"),
        ("M0 0 L2 2 S3 4 4 4", "M 0 0 L 2 2 C 2 2 3 4 4 4"),
        ("M0 0 Q3 0 3 3", "M 0 0 C 2 0 3 1 3 3"),
        ("M0 0 Q3 0 3 3 T6 6", "M 0 0 C 2 0 3 1 3 3 C 3 5 4 6 6 6"),
        ("M0 0 c1 0 2 1 2 2 s1 2 2 2", "M 0 0 C 1 0 2 1 2 2 C 2 3 3 4 4 4"),
    ],
)
def test_simplifies_to_absolute_lines_and_cubic_curves(data: str, expected: str) -> None:
    assert svg_path_data.simplify(data) == expected


def test_a_half_circle_becomes_two_quarter_curves_ending_exactly_at_the_arc_end() -> None:
    assert svg_path_data.simplify("M0 0 A1 1 0 0 1 2 0") == "M 0 0 C 0 -0.5523 0.4477 -1 1 -1 C 1.5523 -1 2 -0.5523 2 0"


@pytest.mark.parametrize(
    ("data", "expected"),
    [
        ("F1 M0 0 A1 1 0 0 1 2 0", "F1 M 0 0 C 0 -0.5523 0.4477 -1 1 -1 C 1.5523 -1 2 -0.5523 2 0"),
        (" F0M0 0 L1 1", "F0 M 0 0 L 1 1"),
        ("M0 0 A1 1 0 0 1 2 0", "M 0 0 C 0 -0.5523 0.4477 -1 1 -1 C 1.5523 -1 2 -0.5523 2 0"),
    ],
)
def test_xaml_data_keeps_its_fill_rule_and_loses_its_arcs(data: str, expected: str) -> None:
    assert svg_path_data.simplify_xaml(data) == expected


@pytest.mark.parametrize(
    ("data", "size", "expected"),
    [
        ("M0 0 L10 0 L10 20 Z", 10, "M 2.5 0 L 7.5 0 L 7.5 10 Z"),
        ("M2 2 L6 2 L6 4 Z", 8, "M 0 2 L 8 2 L 8 6 Z"),
        ("F1 M0 0 L2 2", 4, "F1 M 0 0 L 4 4"),
        ("M0 0 C 0 4 4 4 4 0", 8, "M 0 0 C 0 8 8 8 8 0"),
        ("M3 3", 8, "M 3 3"),
    ],
)
def test_fitting_scales_the_outline_into_the_box_keeping_its_proportions(data: str, size: float, expected: str) -> None:
    assert svg_path_data.fit_xaml(data, size) == expected


def test_a_circle_of_two_arcs_becomes_curves_and_the_next_subpath_starts_where_it_says() -> None:
    simplified = svg_path_data.simplify("M1.5,6 A4.5,4.5 0 1 1 10.5,6 A4.5,4.5 0 1 1 1.5,6 Z M6,3.5 L6,6.2 L7.8,7.4")

    assert "A" not in simplified
    assert simplified.startswith("M 1.5 6 C ")
    assert simplified.split(" ").count("C") == 4
    assert simplified.endswith("Z M 6 3.5 L 6 6.2 L 7.8 7.4")


def test_the_sweep_flag_picks_the_side_of_the_arc() -> None:
    assert svg_path_data.simplify("M0 0 A1 1 0 0 0 2 0") == "M 0 0 C 0 0.5523 0.4477 1 1 1 C 1.5523 1 2 0.5523 2 0"


def test_an_arc_whose_radius_is_too_small_is_scaled_up_instead_of_breaking() -> None:
    assert (
        svg_path_data.simplify("M0 0 a1 1 0 0 1 3 0")
        == "M 0 0 C 0 -0.8284 0.6716 -1.5 1.5 -1.5 C 2.3284 -1.5 3 -0.8284 3 0"
    )


@pytest.mark.parametrize(
    ("data", "expected"),
    [("M0 0 A0 1 0 0 1 2 2", "M 0 0 L 2 2"), ("M1 1 A1 1 0 0 1 1 1 L2 2", "M 1 1 L 2 2")],
)
def test_degenerate_arcs_become_lines_or_disappear(data: str, expected: str) -> None:
    assert svg_path_data.simplify(data) == expected


def test_numbers_round_like_csharp_and_lose_negative_zero() -> None:
    assert svg_path_data.simplify("M0.00004 -0.00004 L1.23456 2.5") == "M 0 0 L 1.2346 2.5"


@pytest.mark.parametrize(("command", "count"), [("M", 2), ("h", 1), ("s", 4), ("C", 6), ("a", 7), ("Z", 0)])
def test_each_command_takes_its_numbers(command: str, count: int) -> None:
    assert svg_path_data.arity(command) == count
