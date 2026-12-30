"""Plural forms of a counted word (UI/Common/Text/Plural.cs)."""

from __future__ import annotations

from agents_toolkit.protocol.models import Language


def pick(language: Language, n: int, one: str, few: str, many: str) -> str:
    """The form for `n`: English has one and many (1 session, 2 sessions), Russian also few."""
    if language == Language.RU:
        return ru(n, one, few, many)
    return one if abs(n) == 1 else many


def ru(n: int, one: str, few: str, many: str) -> str:
    """Russian plural form: 1 сессия, 2 сессии, 5 сессий, 21 сессия."""
    absolute = abs(n)
    last_two = absolute % 100
    last = absolute % 10
    if last == 1 and last_two != 11:
        return one
    return few if 2 <= last <= 4 and not 12 <= last_two <= 14 else many
