"""The .NET composite format and number rendering behind the texts (text_format.py)."""

from __future__ import annotations

import pytest

from agents_toolkit.presentation.text_format import (
    dotnet_double,
    dotnet_text,
    format_invariant,
    round_away_from_zero,
)


def test_items_are_filled_by_index_and_may_repeat() -> None:
    assert format_invariant("{1} then {0}, {1} again", "a", "b") == "b then a, b again"


def test_doubled_braces_are_literal() -> None:
    assert format_invariant("{{0}} is {0}", 5) == "{0} is 5"


def test_alignment_pads_right_or_left() -> None:
    assert format_invariant("[{0,4}][{1,-3}]", 7, "x") == "[   7][x  ]"


@pytest.mark.parametrize("bad", ["{", "}", "a { b", "{x}", "{0", "0}"])
def test_a_bad_format_fails(bad: str) -> None:
    with pytest.raises(ValueError, match="correct format"):
        format_invariant(bad, 1)


def test_an_index_past_the_values_fails() -> None:
    with pytest.raises(ValueError, match="out of"):
        format_invariant("{1}", "only one")


def test_format_specifiers_are_refused_rather_than_guessed() -> None:
    with pytest.raises(ValueError, match="not supported"):
        format_invariant("{0:N0}", 1234)


@pytest.mark.parametrize(
    ("value", "expected"),
    [(None, ""), (True, "True"), (False, "False"), (-42, "-42"), (2.0, "2"), ("text", "text")],
)
def test_values_render_as_dotnet_to_string(value: object, expected: str) -> None:
    assert dotnet_text(value) == expected


@pytest.mark.parametrize(
    ("value", "expected"),
    [
        (0.0, "0"),
        (-0.0, "-0"),
        (42.0, "42"),
        (0.1, "0.1"),
        (-2.5, "-2.5"),
        (0.1 + 0.2, "0.30000000000000004"),
        (123456789012345.0, "123456789012345"),
        (1e15, "1E+15"),
        (1234567890123456.0, "1234567890123456"),
        (1e16, "1E+16"),
        (float(2**63), "9.223372036854776E+18"),
        (1.5e300, "1.5E+300"),
        (0.0001, "0.0001"),
        (1e-5, "1E-05"),
        (2.5e-7, "2.5E-07"),
        (float("nan"), "NaN"),
        (float("inf"), "Infinity"),
        (float("-inf"), "-Infinity"),
    ],
)
def test_doubles_render_as_dotnet_invariant(value: float, expected: str) -> None:
    assert dotnet_double(value) == expected


@pytest.mark.parametrize(
    ("value", "expected"),
    [(0.5, 1.0), (1.5, 2.0), (2.5, 3.0), (-2.5, -3.0), (2.4, 2.0), (0.49999999999999994, 0.0), (41.6, 42.0)],
)
def test_rounding_takes_halves_away_from_zero(value: float, expected: float) -> None:
    assert round_away_from_zero(value) == expected
