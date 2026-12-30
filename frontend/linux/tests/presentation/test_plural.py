"""Plural forms (UI.Tests/Common/Text/FormattingTests.cs: Russian_plurals)."""

from __future__ import annotations

import pytest

from agents_toolkit.presentation import plural
from agents_toolkit.protocol.models import Language


@pytest.mark.parametrize(
    ("n", "expected"),
    [(1, "сессия"), (2, "сессии"), (5, "сессий"), (11, "сессий"), (21, "сессия"), (22, "сессии"), (112, "сессий")],
)
def test_russian_plurals(n: int, expected: str) -> None:
    assert plural.ru(n, "сессия", "сессии", "сессий") == expected


@pytest.mark.parametrize(("n", "expected"), [(12, "many"), (14, "many"), (24, "few"), (-3, "few"), (0, "many")])
def test_russian_teens_take_many_and_the_sign_does_not_count(n: int, expected: str) -> None:
    assert plural.ru(n, "one", "few", "many") == expected


@pytest.mark.parametrize(("n", "expected"), [(1, "session"), (-1, "session"), (0, "sessions"), (2, "sessions")])
def test_english_has_one_and_many(n: int, expected: str) -> None:
    assert plural.pick(Language.EN, n, "session", "sessions?", "sessions") == expected


def test_russian_picks_by_its_own_rule() -> None:
    assert plural.pick(Language.RU, 3, "сессия", "сессии", "сессий") == "сессии"
