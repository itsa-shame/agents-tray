"""Simplified path data as drawing commands, for cairo's move_to / line_to / curve_to / close_path.

In place of MAUI's PathGeometryConverter (UI/Design/Icons.cs: Parse): it reads what `svg_path_data.simplify` and
`svg_path_data.fit_xaml` write (absolute `M L C Z`, optionally after a XAML fill rule `F0` / `F1`).
"""

from __future__ import annotations

import enum
from dataclasses import dataclass
from typing import Final


class FillRule(enum.Enum):
    """XAML's fill rules; path data without `F0` / `F1` fills even-odd, as XAML's does."""

    EVEN_ODD = "even-odd"
    NON_ZERO = "non-zero"


@dataclass(frozen=True, slots=True)
class MoveTo:
    x: float
    y: float


@dataclass(frozen=True, slots=True)
class LineTo:
    x: float
    y: float


@dataclass(frozen=True, slots=True)
class CurveTo:
    """A cubic Bézier curve from the current point: two control points, then the end point."""

    x1: float
    y1: float
    x2: float
    y2: float
    x: float
    y: float


@dataclass(frozen=True, slots=True)
class ClosePath:
    pass


type PathCommand = MoveTo | LineTo | CurveTo | ClosePath


@dataclass(frozen=True, slots=True)
class Outline:
    """A path to fill or stroke: its commands in order and the fill rule they were drawn for."""

    commands: tuple[PathCommand, ...]
    fill_rule: FillRule = FillRule.EVEN_ODD

    @property
    def is_empty(self) -> bool:
        return not self.commands


EMPTY: Final = Outline(())

_RULES: Final = {"F0": FillRule.EVEN_ODD, "F1": FillRule.NON_ZERO}
_NUMBERS: Final = {"M": 2, "L": 2, "C": 6, "Z": 0}


def outline_of(data: str) -> Outline:
    """The drawing commands of simplified path data; an empty string is an empty outline."""
    tokens = data.split()
    rule = FillRule.EVEN_ODD
    if tokens and tokens[0].upper() in _RULES:
        rule = _RULES[tokens[0].upper()]
        tokens = tokens[1:]

    commands: list[PathCommand] = []
    i = 0
    while i < len(tokens):
        command = tokens[i]
        count = _NUMBERS.get(command)
        if count is None:
            raise ValueError(f"Not simplified path data: '{command}' at token {i}")
        numbers = _numbers(tokens[i + 1 : i + 1 + count], count, command)
        commands.append(_command(command, numbers))
        i += 1 + count
    return Outline(tuple(commands), rule)


def _numbers(tokens: list[str], count: int, command: str) -> tuple[float, ...]:
    if len(tokens) != count:
        raise ValueError(f"'{command}' takes {count} numbers, got {len(tokens)}")
    try:
        return tuple(float(token) for token in tokens)
    except ValueError as error:
        raise ValueError(f"'{command}' has a number that is not one: {tokens}") from error


def _command(command: str, n: tuple[float, ...]) -> PathCommand:
    match command:
        case "M":
            return MoveTo(n[0], n[1])
        case "L":
            return LineTo(n[0], n[1])
        case "C":
            return CurveTo(n[0], n[1], n[2], n[3], n[4], n[5])
        case _:
            return ClosePath()
