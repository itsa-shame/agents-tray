"""The history's pager (UI.Tests/Components/Card/RecentListTests.cs: the pager cases)."""

from __future__ import annotations

import pytest

from agents_toolkit.presentation.history import pager


@pytest.mark.parametrize(
    ("current", "count", "expected"),
    [
        (0, 1, (0,)),
        (2, 5, (0, 1, 2, 3, 4)),
        (0, 12, (0, 1, -1, 11)),
        (5, 12, (0, -1, 4, 5, 6, -1, 11)),
        (2, 12, (0, 1, 2, 3, -1, 11)),
        (11, 12, (0, -1, 10, 11)),
        (3, 7, (0, 1, 2, 3, 4, 5, 6)),
    ],
)
def test_the_pager_shows_the_ends_the_current_page_and_its_neighbours_with_gaps(
    current: int, count: int, expected: tuple[int, ...]
) -> None:
    assert pager.pages(current, count) == tuple(None if page < 0 else page for page in expected)
