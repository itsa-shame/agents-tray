"""Reads SVG path data and rewrites it as absolute `M L C Z` (UI/Design/SvgPathData.cs).

Exported icons use the compact SVG grammar (`50.357-28.257.843` is three numbers; the arc flags in `0 013.046` are
`0 1` followed by `3.046`). `simplify` leaves only absolute moves, lines and cubic curves, which cairo draws as they
are (`outline.outline_of` turns the result into drawing commands).
"""

from __future__ import annotations

import math
from typing import Final

from agents_toolkit.design._rounding import format_number
from agents_toolkit.design.path_segment import PathSegment
from agents_toolkit.design.svg_path_simplifier import simplify as simplify_segments

_COMMANDS: Final = "MmLlHhVvCcSsQqTtAaZz"
_ARITIES: Final = {"M": 2, "L": 2, "T": 2, "H": 1, "V": 1, "S": 4, "Q": 4, "C": 6, "A": 7}
_ARC_FLAG_INDEXES: Final = (3, 4)


class PathDataError(ValueError):
    """Malformed path data (C#'s FormatException)."""


def parse(data: str) -> tuple[PathSegment, ...]:
    """The segments of `data`; extra pairs after a move are lines, as SVG defines."""
    return _Parser(data).run()


def simplify(data: str) -> str:
    """The same outline as absolute moves, lines and cubic curves, numbers rounded to 4 decimals."""
    return simplify_segments(parse(data))


def simplify_xaml(data: str) -> str:
    """`simplify` for XAML path data, which may start with a fill rule (`F0` even-odd, `F1` non-zero): the rule stays
    in front of the simplified path."""
    rule, body = _split_fill_rule(data)
    return rule + simplify(body)


def fit_xaml(data: str, size: float) -> str:
    """`simplify_xaml`, then the outline scaled uniformly into a `size` square and centred, from the bounds of its
    points and control points: what Stretch.Uniform does."""
    rule, body = _split_fill_rule(data)
    tokens = simplify(body).split()
    min_x, min_y, max_x, max_y = _bounds(tokens)
    width = max_x - min_x
    height = max_y - min_y
    if not (width > 0 or height > 0):
        return rule + " ".join(tokens)

    scale = min(size / width if width > 0 else math.inf, size / height if height > 0 else math.inf)
    offset_x = (size - width * scale) / 2 - min_x * scale
    offset_y = (size - height * scale) / 2 - min_y * scale
    fitted: list[str] = []
    is_y = False
    for token in tokens:
        value = _number(token)
        if value is None:
            fitted.append(token)
            is_y = False
            continue
        fitted.append(format_number(value * scale + offset_y if is_y else value * scale + offset_x))
        is_y = not is_y
    return rule + " ".join(fitted)


def arity(command: str) -> int:
    """Numbers each command takes per segment."""
    return _ARITIES.get(command.upper(), 0)


def _split_fill_rule(data: str) -> tuple[str, str]:
    """A leading XAML fill rule (`F0`, `F1`) with its space, and the path data after it."""
    trimmed = data.lstrip()
    if len(trimmed) >= 2 and trimmed[0] in "Ff" and trimmed[1] in "01":
        return "F" + trimmed[1] + " ", trimmed[2:]
    return "", trimmed


def _bounds(tokens: list[str]) -> tuple[float, float, float, float]:
    """The bounds of every coordinate pair in simplified data (absolute commands, numbers in x y pairs)."""
    min_x = min_y = math.inf
    max_x = max_y = -math.inf
    is_y = False
    for token in tokens:
        value = _number(token)
        if value is None:
            is_y = False
            continue
        if is_y:
            min_y, max_y = min(min_y, value), max(max_y, value)
        else:
            min_x, max_x = min(min_x, value), max(max_x, value)
        is_y = not is_y
    return min_x, min_y, max_x, max_y


def _number(token: str) -> float | None:
    try:
        return float(token)
    except ValueError:
        return None


def _is_ascii_letter(c: str) -> bool:
    return c.isascii() and c.isalpha()


def _is_ascii_digit(c: str) -> bool:
    return "0" <= c <= "9"


class _Parser:
    """One pass over the text: commands, their numbers, and the segments they make."""

    def __init__(self, data: str) -> None:
        self._data = data
        self._position = 0
        self._command = ""
        self._segments_of_command = 0
        self._pending: list[float] = []
        self._segments: list[PathSegment] = []

    def run(self) -> tuple[PathSegment, ...]:
        while self._skip_separators():
            c = self._data[self._position]
            if _is_ascii_letter(c):
                self._start_command(c)
            else:
                self._read_argument()
        self._end_command()
        if not self._segments:
            raise PathDataError("The path data is empty.")
        return tuple(self._segments)

    def _skip_separators(self) -> bool:
        data = self._data
        while self._position < len(data) and (data[self._position].isspace() or data[self._position] == ","):
            self._position += 1
        return self._position < len(data)

    def _start_command(self, c: str) -> None:
        if c not in _COMMANDS:
            raise PathDataError(f"Unknown path command '{c}' at {self._position}.")
        self._end_command()
        self._command = c
        self._segments_of_command = 0
        self._position += 1
        if arity(c) == 0:
            self._segments.append(PathSegment(c, ()))
            self._segments_of_command = 1

    def _end_command(self) -> None:
        if self._command and (self._pending or self._segments_of_command == 0):
            raise PathDataError(f"Path command '{self._command}' is missing numbers.")

    def _read_argument(self) -> None:
        count = arity(self._command) if self._command else 0
        if count == 0:
            raise PathDataError(f"Unexpected number at {self._position}.")
        is_flag = self._command.upper() == "A" and len(self._pending) in _ARC_FLAG_INDEXES
        self._pending.append(self._read_flag() if is_flag else self._read_number())
        if len(self._pending) == count:
            self._segments.append(PathSegment(self._segment_command(), tuple(self._pending)))
            self._pending = []
            self._segments_of_command += 1

    def _segment_command(self) -> str:
        """Pairs after the first one of a move are lines (relative after a relative move)."""
        if self._segments_of_command > 0 and self._command in ("M", "m"):
            return "l" if self._command == "m" else "L"
        return self._command

    def _read_flag(self) -> float:
        c = self._data[self._position]
        if c not in "01":
            raise PathDataError(f"An arc flag must be 0 or 1 at {self._position}.")
        self._position += 1
        return float(c)

    def _read_number(self) -> float:
        data = self._data
        start = self._position
        text = ""
        if self._position < len(data) and data[self._position] in "+-":
            text += data[self._position]
            self._position += 1
        digits, text = self._read_digits(text)
        if self._position < len(data) and data[self._position] == ".":
            text += "."
            self._position += 1
            more, text = self._read_digits(text)
            digits += more
        if digits == 0:
            raise PathDataError(f"Expected a number at {start}.")
        value = float(text + self._read_exponent())
        if not math.isfinite(value):
            raise PathDataError(f"The number at {start} is out of range.")
        return value

    def _read_digits(self, text: str) -> tuple[int, str]:
        data = self._data
        begin = self._position
        while self._position < len(data) and _is_ascii_digit(data[self._position]):
            self._position += 1
        return self._position - begin, text + data[begin : self._position]

    def _read_exponent(self) -> str:
        """`e` with its sign and digits; nothing when no digits follow (the `e` belongs to whatever comes next)."""
        data = self._data
        if self._position >= len(data) or data[self._position] not in "eE":
            return ""
        mark = self._position
        exponent = "e"
        self._position += 1
        if self._position < len(data) and data[self._position] in "+-":
            exponent += data[self._position]
            self._position += 1
        digits, exponent = self._read_digits(exponent)
        if digits == 0:
            self._position = mark
            return ""
        return exponent
