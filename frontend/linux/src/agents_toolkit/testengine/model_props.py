"""The plain values of the item a control is bound to (Services/Ui/ModelProps.cs).

Strings, numbers, booleans, enums and times of the item — its dataclass fields, its properties, its public attributes —
and, one level down, those of the dataclasses (C#'s records) it holds (`SessionItem.row` → `Row.Working`,
`Row.PercentText`), so a test reads what a row shows without the row naming each part. Names are C#'s: PascalCase
(`is_pinned` → `IsPinned`), enums by their C# member name. Callables, collections, None and other classes (the texts)
are left out.
"""

from __future__ import annotations

import dataclasses
import enum
import logging
from collections.abc import Iterator
from datetime import datetime

from agents_toolkit.testengine.rpc_json import enum_name, pascal

_log = logging.getLogger(__name__)

MAX_VALUES = 48

type Plain = str | bool | int | float


def model_props(model: object) -> dict[str, Plain]:
    values: dict[str, Plain] = {}
    for name, value in _members(model):
        if len(values) >= MAX_VALUES:
            break
        plain = plain_value(value)
        if plain is not None:
            values[pascal(name)] = plain
            continue
        if not _is_record(value):
            continue
        for inner_name, inner_value in _members(value):
            inner = plain_value(inner_value)
            if len(values) < MAX_VALUES and inner is not None:
                values[f"{pascal(name)}.{pascal(inner_name)}"] = inner
    return values


def plain_value(value: object) -> Plain | None:
    """A value JSON carries as it is, an enum by its C# name, a time in ISO 8601; None for anything else."""
    if isinstance(value, enum.Enum):
        return enum_name(value)
    if isinstance(value, bool | int | float | str):
        return value
    if isinstance(value, datetime):
        return value.isoformat()
    return None


def _is_record(value: object) -> bool:
    return dataclasses.is_dataclass(value) and not isinstance(value, type)


def _members(model: object) -> Iterator[tuple[str, object]]:
    """The public members of `model` with their values: dataclass fields, then properties, then instance attributes."""
    seen: set[str] = set()
    if _is_record(model):
        for field in dataclasses.fields(model):  # pyright: ignore[reportArgumentType]
            if _public(field.name):
                seen.add(field.name)
                yield field.name, getattr(model, field.name)
    for cls in type(model).__mro__:
        for name, attribute in vars(cls).items():
            if not isinstance(attribute, property) or not _public(name) or name in seen:
                continue
            seen.add(name)
            try:
                value: object = getattr(model, name)
            except Exception:
                _log.debug("test engine: %s.%s could not be read", type(model).__name__, name, exc_info=True)
                continue
            yield name, value
    instance = getattr(model, "__dict__", None)
    if isinstance(instance, dict):
        for name, value in tuple(instance.items()):  # pyright: ignore[reportUnknownVariableType, reportUnknownArgumentType]
            if isinstance(name, str) and _public(name) and name not in seen:
                seen.add(name)
                yield name, value


def _public(name: str) -> bool:
    return not name.startswith("_")
