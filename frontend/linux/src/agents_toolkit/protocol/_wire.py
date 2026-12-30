"""The protocol's JSON as the backend writes it (ProtocolJson, docs/protocol/README.md), for the models.

camelCase names, enums as camelCase strings ([Flags] ones as "win, alt"), nulls left out, Domain's closed hierarchies
with a leading "kind". A missing value reads as its type's empty value, as System.Text.Json fills a missing
constructor parameter; a value of the wrong shape is a WireError.
"""

from __future__ import annotations

import enum
import re
from collections.abc import Mapping
from dataclasses import dataclass
from datetime import UTC, datetime, timedelta, timezone
from typing import Any, cast, override


class WireError(ValueError):
    """A value that does not read as the type the protocol says."""


class Codec[T]:
    """Reads and writes one type's JSON."""

    def encode(self, value: T) -> object:
        raise NotImplementedError

    def decode(self, data: object, path: str) -> T:
        raise NotImplementedError

    def missing(self, path: str) -> T:
        """The value of a property the JSON left out."""
        raise WireError(f"{path}: missing")


@dataclass(frozen=True, slots=True)
class Field:
    """A dataclass field, its name on the wire and its codec."""

    py_name: str
    wire_name: str
    codec: Codec[Any]


type Params = tuple[tuple[str, Codec[Any]], ...]

_OBJECTS: dict[type, tuple[Field, ...]] = {}
_FLAGS: dict[type, tuple[tuple[str, enum.IntFlag], ...]] = {}

_DATETIME = re.compile(r"^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2})(?:\.(\d{1,7}))?(Z|[+-]\d{2}:\d{2})?$")
_TIMESPAN = re.compile(r"^(-)?(?:(\d+)\.)?(\d{1,2}):(\d{2}):(\d{2})(?:\.(\d{1,7}))?$")


def _fail(path: str, expected: str, data: object) -> WireError:
    return WireError(f"{path}: expected {expected}, got {type(data).__name__}")


class _Str(Codec[str]):
    @override
    def encode(self, value: str) -> object:
        return value

    @override
    def decode(self, data: object, path: str) -> str:
        if not isinstance(data, str):
            raise _fail(path, "a string", data)
        return data

    @override
    def missing(self, path: str) -> str:
        return ""


class _Bool(Codec[bool]):
    @override
    def encode(self, value: bool) -> object:
        return value

    @override
    def decode(self, data: object, path: str) -> bool:
        if not isinstance(data, bool):
            raise _fail(path, "a boolean", data)
        return data

    @override
    def missing(self, path: str) -> bool:
        return False


class _BoolTrue(_Bool):
    @override
    def missing(self, path: str) -> bool:
        return True


class _Int(Codec[int]):
    @override
    def encode(self, value: int) -> object:
        return value

    @override
    def decode(self, data: object, path: str) -> int:
        if isinstance(data, bool) or not isinstance(data, int):
            raise _fail(path, "an integer", data)
        return data

    @override
    def missing(self, path: str) -> int:
        return 0


class _Float(Codec[float]):
    @override
    def encode(self, value: float) -> object:
        return int(value) if value.is_integer() else value

    @override
    def decode(self, data: object, path: str) -> float:
        if isinstance(data, bool) or not isinstance(data, int | float):
            raise _fail(path, "a number", data)
        return float(data)

    @override
    def missing(self, path: str) -> float:
        return 0.0


def _fraction(digits: str | None) -> int:
    """Seven digits of a .NET fraction of a second as microseconds."""
    return int((digits or "0").ljust(6, "0")[:6])


def _fraction_text(microseconds: int) -> str:
    return f".{microseconds:06d}".rstrip("0") if microseconds else ""


class _DateTime(Codec[datetime]):
    """DateTimeOffset / DateTime in ISO 8601: an offset (Z, +HH:MM) or none (a local time)."""

    @override
    def encode(self, value: datetime) -> object:
        text = value.strftime("%Y-%m-%dT%H:%M:%S") + _fraction_text(value.microsecond)
        offset = value.utcoffset()
        if offset is None:
            return text
        minutes = int(offset.total_seconds()) // 60
        sign = "-" if minutes < 0 else "+"
        hours, rest = divmod(abs(minutes), 60)
        return f"{text}{sign}{hours:02d}:{rest:02d}"

    @override
    def decode(self, data: object, path: str) -> datetime:
        match = _DATETIME.match(data) if isinstance(data, str) else None
        if match is None:
            raise _fail(path, "an ISO 8601 date and time", data)
        year, month, day, hour, minute, second = (int(match.group(i)) for i in range(1, 7))
        zone = match.group(8)
        tz: timezone | None = None
        if zone == "Z":
            tz = UTC
        elif zone:
            sign = -1 if zone[0] == "-" else 1
            tz = timezone(sign * timedelta(hours=int(zone[1:3]), minutes=int(zone[4:6])))
        return datetime(year, month, day, hour, minute, second, _fraction(match.group(7)), tzinfo=tz)

    @override
    def missing(self, path: str) -> datetime:
        return datetime.min.replace(tzinfo=UTC)


class _TimeSpan(Codec[timedelta]):
    """TimeSpan in its constant format: [-][d.]hh:mm:ss[.fffffff]."""

    @override
    def encode(self, value: timedelta) -> object:
        negative = value < timedelta(0)
        total = -value if negative else value
        days = total.days
        hours, rest = divmod(total.seconds, 3600)
        minutes, seconds = divmod(rest, 60)
        fraction = f".{total.microseconds * 10:07d}" if total.microseconds else ""
        prefix = ("-" if negative else "") + (f"{days}." if days else "")
        return f"{prefix}{hours:02d}:{minutes:02d}:{seconds:02d}{fraction}"

    @override
    def decode(self, data: object, path: str) -> timedelta:
        match = _TIMESPAN.match(data) if isinstance(data, str) else None
        if match is None:
            raise _fail(path, "a time span", data)
        span = timedelta(
            days=int(match.group(2) or 0),
            hours=int(match.group(3)),
            minutes=int(match.group(4)),
            seconds=int(match.group(5)),
            microseconds=_fraction(match.group(6)),
        )
        return -span if match.group(1) else span

    @override
    def missing(self, path: str) -> timedelta:
        return timedelta(0)


class _None(Codec[None]):
    """The result of a method that returns nothing."""

    @override
    def encode(self, value: None) -> object:
        return None

    @override
    def decode(self, data: object, path: str) -> None:
        return None

    @override
    def missing(self, path: str) -> None:
        return None


class _Optional[T](Codec[T | None]):
    def __init__(self, inner: Codec[T]) -> None:
        self.inner = inner

    @override
    def encode(self, value: T | None) -> object:
        return None if value is None else self.inner.encode(value)

    @override
    def decode(self, data: object, path: str) -> T | None:
        return None if data is None else self.inner.decode(data, path)

    @override
    def missing(self, path: str) -> T | None:
        return None


class _List[T](Codec[tuple[T, ...]]):
    def __init__(self, item: Codec[T]) -> None:
        self.item = item

    @override
    def encode(self, value: tuple[T, ...]) -> object:
        return [self.item.encode(item) for item in value]

    @override
    def decode(self, data: object, path: str) -> tuple[T, ...]:
        if not isinstance(data, list):
            raise _fail(path, "an array", data)
        items = cast(list[object], data)
        return tuple(self.item.decode(item, f"{path}[{index}]") for index, item in enumerate(items))

    @override
    def missing(self, path: str) -> tuple[T, ...]:
        return ()


class _Dict[K, V](Codec[Mapping[K, V]]):
    def __init__(self, key: Codec[K], value: Codec[V]) -> None:
        self.key = key
        self.value = value

    @override
    def encode(self, value: Mapping[K, V]) -> object:
        return {cast(str, self.key.encode(key)): self.value.encode(item) for key, item in value.items()}

    @override
    def decode(self, data: object, path: str) -> Mapping[K, V]:
        if not isinstance(data, dict):
            raise _fail(path, "an object", data)
        entries = cast(dict[str, object], data)
        return {
            self.key.decode(key, f"{path}.{key}"): self.value.decode(item, f"{path}.{key}")
            for key, item in entries.items()
        }

    @override
    def missing(self, path: str) -> Mapping[K, V]:
        return {}


class _StrEnum[E: enum.StrEnum](Codec[E]):
    def __init__(self, cls: type[E]) -> None:
        self.cls = cls

    @override
    def encode(self, value: E) -> object:
        return value.value

    @override
    def decode(self, data: object, path: str) -> E:
        if not isinstance(data, str):
            raise _fail(path, f"a {self.cls.__name__}", data)
        try:
            return self.cls(data)
        except ValueError:
            raise WireError(f"{path}: {data!r} is not a {self.cls.__name__}") from None

    @override
    def missing(self, path: str) -> E:
        # default(T) of a C# enum: its member of value 0, declared first.
        return next(iter(self.cls))


class _Flags[E: enum.IntFlag](Codec[E]):
    """A [Flags] enum: the names of its set flags in ascending order, joined with ", " ("win, alt")."""

    def __init__(self, cls: type[E]) -> None:
        self.cls = cls

    def _names(self) -> tuple[tuple[str, enum.IntFlag], ...]:
        return _FLAGS[self.cls]

    @override
    def encode(self, value: E) -> object:
        names = self._names()
        for wire, member in names:
            if member.value == value.value:
                return wire
        parts = [wire for wire, member in names if member.value and member.value & value.value == member.value]
        return ", ".join(parts) if parts else str(value.value)

    @override
    def decode(self, data: object, path: str) -> E:
        if isinstance(data, int) and not isinstance(data, bool):
            return self.cls(data)
        if not isinstance(data, str):
            raise _fail(path, f"a {self.cls.__name__}", data)
        by_wire = dict(self._names())
        value = 0
        for part in (part.strip() for part in data.split(",")):
            if part not in by_wire:
                raise WireError(f"{path}: {part!r} is not a {self.cls.__name__}")
            value |= by_wire[part].value
        return self.cls(value)

    @override
    def missing(self, path: str) -> E:
        return self.cls(0)


class _Object[T](Codec[T]):
    """A registered dataclass; its fields are looked up when used, so the classes may refer to each other."""

    def __init__(self, cls: type[T]) -> None:
        self.cls = cls

    def _fields(self) -> tuple[Field, ...]:
        try:
            return _OBJECTS[self.cls]
        except KeyError:
            raise WireError(f"{self.cls.__name__} is not a protocol model") from None

    @override
    def encode(self, value: T) -> object:
        written: dict[str, object] = {}
        for field in self._fields():
            item = getattr(value, field.py_name)
            if item is not None:
                written[field.wire_name] = field.codec.encode(item)
        return written

    @override
    def decode(self, data: object, path: str) -> T:
        if not isinstance(data, dict):
            raise _fail(path, f"a {self.cls.__name__} object", data)
        entries = cast(dict[str, object], data)
        values: dict[str, object] = {}
        for field in self._fields():
            item = entries.get(field.wire_name)
            where = f"{path}.{field.wire_name}"
            values[field.py_name] = field.codec.missing(where) if item is None else field.codec.decode(item, where)
        return self.cls(**values)


class _ObjectOr[T](_Object[T]):
    """A registered dataclass an older backend leaves out: its own default then."""

    def __init__(self, cls: type[T], default: T) -> None:
        super().__init__(cls)
        self.default = default

    @override
    def missing(self, path: str) -> T:
        return self.default


class _Union(Codec[Any]):
    """A closed hierarchy: each case a registered dataclass, written with "kind" first."""

    def __init__(self, cases: Mapping[str, type[Any]]) -> None:
        self.by_kind: dict[str, _Object[Any]] = {kind: _Object[Any](case) for kind, case in cases.items()}
        self.by_type: dict[type[Any], str] = {case: kind for kind, case in cases.items()}

    @override
    def encode(self, value: Any) -> object:
        case = cast(type[Any], type(cast(object, value)))
        kind = self.by_type.get(case)
        if kind is None:
            raise WireError(f"{case.__name__} is not a case of this hierarchy")
        fields = cast(dict[str, object], self.by_kind[kind].encode(value))
        return {"kind": kind, **fields}

    @override
    def decode(self, data: object, path: str) -> Any:
        if not isinstance(data, dict):
            raise _fail(path, "an object with a kind", data)
        entries = cast(dict[str, object], data)
        kind = entries.get("kind")
        if not isinstance(kind, str) or kind not in self.by_kind:
            raise WireError(f"{path}: unknown kind {kind!r}")
        return self.by_kind[kind].decode(entries, path)


STR: Codec[str] = _Str()
BOOL: Codec[bool] = _Bool()
BOOL_TRUE: Codec[bool] = _BoolTrue()
"""A boolean whose C# default is true: left out by an older backend, it reads as true."""
INT: Codec[int] = _Int()
FLOAT: Codec[float] = _Float()
DATETIME: Codec[datetime] = _DateTime()
TIMESPAN: Codec[timedelta] = _TimeSpan()
NONE: Codec[None] = _None()


def opt[T](inner: Codec[T]) -> Codec[T | None]:
    return _Optional(inner)


def list_of[T](item: Codec[T]) -> Codec[tuple[T, ...]]:
    return _List(item)


def dict_of[K, V](key: Codec[K], value: Codec[V]) -> Codec[Mapping[K, V]]:
    return _Dict(key, value)


def enum_of[E: enum.Enum](cls: type[E]) -> Codec[E]:
    if issubclass(cls, enum.IntFlag):
        return cast(Codec[E], _Flags(cls))
    if issubclass(cls, enum.StrEnum):
        return cast(Codec[E], _StrEnum(cls))
    raise TypeError(f"{cls.__name__}: neither a StrEnum nor an IntFlag")


def obj[T](cls: type[T]) -> Codec[T]:
    return _Object(cls)


def obj_or[T](cls: type[T], default: T) -> Codec[T]:
    return _ObjectOr(cls, default)


def union_of(cases: Mapping[str, type[Any]]) -> Codec[Any]:
    return _Union(cases)


def register(cls: type, fields: tuple[Field, ...]) -> None:
    _OBJECTS[cls] = fields


def register_flags(cls: type[enum.IntFlag], names: tuple[tuple[str, enum.IntFlag], ...]) -> None:
    _FLAGS[cls] = names


def encode_params(params: Params, *values: object) -> dict[str, object]:
    """A method's named parameters; a None one is left out, as the C# client leaves out a null."""
    return {name: codec.encode(value) for (name, codec), value in zip(params, values, strict=True) if value is not None}


def to_json[T](codec: Codec[T], value: T) -> object:
    return codec.encode(value)


def from_json[T](codec: Codec[T], data: object) -> T:
    return codec.decode(data, "$")
