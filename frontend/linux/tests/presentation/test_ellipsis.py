"""The middle ellipsis (UI.Tests/Common/Text/MiddleEllipsisTests.cs)."""

from __future__ import annotations

import pytest

from agents_toolkit.presentation import ellipsis

PATH = "D:\\Projects\\clients\\site\\a-very-long-folder-name"


def _width(text: str) -> float:
    """A made-up measure: every character is 10 wide, the ellipsis too."""
    return len(text) * 10


def test_text_that_fits_stays_whole() -> None:
    assert ellipsis.shorten(PATH, len(PATH)) == PATH
    assert ellipsis.shorten(PATH, len(PATH) + 5) == PATH


def test_a_cut_text_keeps_its_start_and_more_of_its_end() -> None:
    # 30 characters kept: a third from the start, two thirds from the end, where a path names its folder.
    assert ellipsis.shorten(PATH, 30) == "D:\\Project…ery-long-folder-name"


@pytest.mark.parametrize("keep", [0, -3])
def test_nothing_kept_leaves_the_ellipsis(keep: int) -> None:
    assert ellipsis.shorten(PATH, keep) == "…"


def test_one_kept_character_is_the_last() -> None:
    assert ellipsis.shorten(PATH, 1) == "…e"


def test_empty_text_stays_empty() -> None:
    assert ellipsis.shorten("", 0) == ""


def test_longest_fit_finds_the_most_characters_that_fit() -> None:
    fitted = ellipsis.fit(PATH, 205, _width)

    assert len(fitted) == 20
    assert "…" in fitted
    assert _width(fitted) <= 205
    assert _width(ellipsis.shorten(PATH, 20)) > 205


def test_fit_keeps_text_that_fits_untouched() -> None:
    assert ellipsis.fit(PATH, 10_000, _width) == PATH


def test_fit_leaves_the_ellipsis_when_nothing_fits() -> None:
    assert ellipsis.fit(PATH, 5, _width) == "…"
