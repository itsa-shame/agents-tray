"""The engine's JSON (Helpers/RpcJson.cs): one line per object, non-ASCII text as it is, and C#'s names.

C# wrote anonymous objects and records with their nulls left out and dictionaries whole; `compact` builds the former.
Property names on the wire are camelCase (`elementType`), a model's keys PascalCase (`Row.Working`), an enum shown
in a control's properties or a model by its C# member name (`FiveHour`).
"""

from __future__ import annotations

import enum
import json
from collections.abc import Iterable
from datetime import datetime
from pathlib import PurePath
from typing import cast


def dumps(value: object) -> str:
    """One line of JSON; a value JSON has no type for is written as its text."""
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"), default=_fallback)


def _fallback(value: object) -> object:
    if isinstance(value, enum.Enum):
        return enum_name(value)
    if isinstance(value, datetime):
        return value.isoformat()
    if isinstance(value, PurePath):
        return str(value)
    if isinstance(value, tuple | frozenset | set):
        return list(cast(Iterable[object], value))
    return str(value)


def compact(**values: object) -> dict[str, object]:
    """An anonymous object as C# wrote it: the values that are not None, in order."""
    return {name: value for name, value in values.items() if value is not None}


def camel(name: str) -> str:
    """`element_type` → `elementType`."""
    head, *rest = name.split("_")
    return head + "".join(part[:1].upper() + part[1:] for part in rest)


def pascal(name: str) -> str:
    """`percent_text` → `PercentText`, `id` → `Id`."""
    return "".join(part[:1].upper() + part[1:] for part in name.split("_") if part)


def enum_name(value: enum.Enum) -> str:
    """An enum member as C#'s ToString names it: a camelCase string value capitalised (`fiveHour` → `FiveHour`), else
    the member's name in PascalCase (`FIVE_HOUR` → `FiveHour`); flags joined by ", " (`Ctrl, Alt`)."""
    if isinstance(value, enum.Flag):
        members = list(value)
        if len(members) > 1:
            return ", ".join(enum_name(member) for member in members)
    elif isinstance(value.value, str):
        text: str = value.value
        return text[:1].upper() + text[1:]
    name = value.name or str(value.value)
    return pascal(name.lower())
