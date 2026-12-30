"""Short numbers, durations and percents (UI.Tests/Common/Text/FormattingTests.cs)."""

from __future__ import annotations

from datetime import timedelta

import pytest

from agents_toolkit.presentation import formatting
from agents_toolkit.protocol.models import Language


@pytest.mark.parametrize(
    ("count", "expected"),
    [(999, "999"), (1_000, "1k"), (412_400, "412k"), (1_000_000, "1M"), (1_250_000, "1.2M")],
)
def test_tokens_are_short(count: int, expected: str) -> None:
    assert formatting.tokens(count) == expected


@pytest.mark.parametrize(
    ("count", "expected"),
    [(1_500, "2k"), (412_500, "413k"), (999_500, "1000k"), (1_999_999, "1.9M"), (-5, "-5")],
)
def test_tokens_round_half_away_and_cut_millions(count: int, expected: str) -> None:
    assert formatting.tokens(count) == expected


@pytest.mark.parametrize(
    ("seconds", "english", "russian"),
    [
        (30, "<1m", "<1 мин"),
        (45 * 60, "45m", "45 мин"),
        (2 * 3600 + 14 * 60, "2h 14m", "2 ч 14 мин"),
        (3 * 3600, "3h", "3 ч"),
        (3 * 86400 + 4 * 3600 + 59 * 60, "3d 4h", "3 д 4 ч"),
    ],
)
def test_durations_use_two_units_at_most(seconds: int, english: str, russian: str) -> None:
    span = timedelta(seconds=seconds)
    assert formatting.duration(span, Language.EN) == english
    assert formatting.duration(span, Language.RU) == russian


def test_negative_durations_count_as_zero() -> None:
    assert formatting.duration(timedelta(minutes=-5), Language.EN) == "<1m"


def test_durations_floor_to_whole_minutes() -> None:
    assert formatting.duration(timedelta(minutes=2, seconds=59, microseconds=999_999), Language.EN) == "2m"
    assert formatting.duration(timedelta(days=2), Language.EN) == "2d"


@pytest.mark.parametrize(("value", "expected"), [(0.4, "0%"), (41.6, "42%"), (140, "100%"), (-3, "0%")])
def test_percent_is_clamped_and_rounded(value: float, expected: str) -> None:
    assert formatting.percent(value) == expected


@pytest.mark.parametrize(("value", "expected"), [(0.5, "1%"), (2.5, "3%"), (99.5, "100%"), (float("inf"), "100%")])
def test_percent_rounds_halves_away_from_zero(value: float, expected: str) -> None:
    assert formatting.percent(value) == expected
