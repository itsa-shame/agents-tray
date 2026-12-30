"""Identifiers that end up in file names and command lines, so they are checked strictly (Domain/Ids.cs)."""

from __future__ import annotations

import re
from collections.abc import Iterable
from itertools import count

from agents_toolkit.domain.text import lower_invariant

MAX_ACCOUNT_SLUG_LENGTH = 30

_SESSION_ID = re.compile(r"\A[A-Za-z0-9-]{1,64}\Z")
_ACCOUNT_ID = re.compile(r"\A[a-z0-9][a-z0-9-]{0,39}\Z")
_NOT_SLUG_CHARS = re.compile(r"[^a-z0-9]+")


def is_session_id(value: str | None) -> bool:
    return value is not None and _SESSION_ID.match(value) is not None


def is_account_id(value: str | None) -> bool:
    return value is not None and _ACCOUNT_ID.match(value) is not None


def account_id_for(name: str, taken_ids: Iterable[str]) -> str:
    """A subscription id made from its name (lower-case letters, digits and dashes; "account" when nothing is left),
    with "-2", "-3"... when it is among `taken_ids`."""
    slug = _NOT_SLUG_CHARS.sub("-", lower_invariant(name)).strip("-")
    slug = slug[:MAX_ACCOUNT_SLUG_LENGTH].strip("-") if len(slug) > MAX_ACCOUNT_SLUG_LENGTH else slug
    slug = slug or "account"
    taken = set(taken_ids)
    if slug not in taken:
        return slug
    return next(candidate for candidate in (f"{slug}-{n}" for n in count(2)) if candidate not in taken)
