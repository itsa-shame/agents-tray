"""Parsed SVG path segments as absolute `M L C Z` (UI/Design/SvgPathSimplifier.cs).

Relative coordinates are resolved, H/V become lines, S/Q/T become cubic curves, and arcs become one cubic curve per
quarter turn or less, with radii scaled up when they cannot reach the end point (SVG 1.1 F.6.5 and F.6.6). The
arithmetic follows the C# expression by expression, so both produce the same numbers.
"""

from __future__ import annotations

import math
from collections.abc import Iterable
from dataclasses import dataclass
from typing import Final

from agents_toolkit.design._rounding import format_number
from agents_toolkit.design.path_segment import PathSegment

_QUARTER_TURN: Final = math.pi / 2
_TOLERANCE: Final = 1e-9


def simplify(segments: Iterable[PathSegment]) -> str:
    """The segments as space-separated tokens: `M x y`, `L x y`, `C x1 y1 x2 y2 x y`, `Z`, numbers to 4 decimals."""
    state = _State()
    for segment in segments:
        state.take(segment)
    return " ".join(state.tokens)


@dataclass(frozen=True, slots=True)
class _Point:
    x: float
    y: float

    def __add__(self, other: _Point) -> _Point:
        return _Point(self.x + other.x, self.y + other.y)

    def __sub__(self, other: _Point) -> _Point:
        return _Point(self.x - other.x, self.y - other.y)

    def __rmul__(self, k: float) -> _Point:
        return _Point(k * self.x, k * self.y)

    def reflected_about(self, center: _Point) -> _Point:
        """This point mirrored through `center`."""
        return center + (center - self)


_ORIGIN: Final = _Point(0.0, 0.0)


class _State:
    """The pen while the segments are read: where it is, where its subpath started, the last curves' controls."""

    def __init__(self) -> None:
        self.tokens: list[str] = []
        self._current = _ORIGIN
        self._start = _ORIGIN
        self._last_cubic_control: _Point | None = None
        self._last_quad_control: _Point | None = None

    def take(self, segment: PathSegment) -> None:
        command = segment.command.upper()
        origin = self._current if segment.command.islower() else _ORIGIN
        a = segment.args

        def at(i: int) -> _Point:
            return origin + _Point(a[i], a[i + 1])

        cubic_control: _Point | None = None
        quad_control: _Point | None = None
        match command:
            case "M":
                self._current = self._start = at(0)
                self._emit("M", self._current)
            case "L":
                self._line_to(at(0))
            case "H":
                self._line_to(_Point(a[0] + origin.x, self._current.y))
            case "V":
                self._line_to(_Point(self._current.x, a[0] + origin.y))
            case "C":
                cubic_control = self._curve_to(at(0), at(2), at(4))
            case "S":
                mirrored = self._mirrored(self._last_cubic_control)
                cubic_control = self._curve_to(mirrored, at(0), at(2))
            case "Q":
                quad_control = self._quad_to(at(0), at(2))
            case "T":
                quad_control = self._quad_to(self._mirrored(self._last_quad_control), at(0))
            case "A":
                self._arc_to(a[0], a[1], a[2], a[3] != 0, a[4] != 0, at(5))
            case _:
                self.tokens.append("Z")
                self._current = self._start
        self._last_cubic_control = cubic_control
        self._last_quad_control = quad_control

    def _mirrored(self, control: _Point | None) -> _Point:
        return self._current if control is None else control.reflected_about(self._current)

    def _emit(self, command: str, *points: _Point) -> None:
        self.tokens.append(command)
        for point in points:
            self.tokens.append(format_number(point.x))
            self.tokens.append(format_number(point.y))

    def _line_to(self, end: _Point) -> None:
        self._emit("L", end)
        self._current = end

    def _curve_to(self, control1: _Point, control2: _Point, end: _Point) -> _Point:
        """Returns the second control point, which a following S mirrors."""
        self._emit("C", control1, control2, end)
        self._current = end
        return control2

    def _quad_to(self, control: _Point, end: _Point) -> _Point:
        """Returns the quadratic control point, which a following T mirrors."""
        start = self._current
        self._curve_to(start + (2.0 / 3) * (control - start), end + (2.0 / 3) * (control - end), end)
        return control

    def _arc_to(self, rx: float, ry: float, rotation_degrees: float, large_arc: bool, sweep: bool, end: _Point) -> None:
        if abs(end.x - self._current.x) < _TOLERANCE and abs(end.y - self._current.y) < _TOLERANCE:
            return
        if rx == 0 or ry == 0:
            self._line_to(end)
            return

        arc = _Arc.through(self._current, end, abs(rx), abs(ry), rotation_degrees * math.pi / 180, large_arc, sweep)
        count = max(1, math.ceil(abs(arc.sweep) / _QUARTER_TURN - _TOLERANCE))
        step = arc.sweep / count
        handle = (4.0 / 3) * math.tan(step / 4)
        for i in range(count):
            start_angle = arc.start_angle + i * step
            end_angle = start_angle + step
            target = end if i == count - 1 else arc.point_at(end_angle)
            self._curve_to(
                arc.point_at(start_angle) + handle * arc.tangent_at(start_angle),
                target - handle * arc.tangent_at(end_angle),
                target,
            )


@dataclass(frozen=True, slots=True)
class _Arc:
    """An elliptical arc in center form (SVG 1.1 F.6.5), radii already scaled to fit (F.6.6)."""

    center: _Point
    rx: float
    ry: float
    cos: float
    sin: float
    start_angle: float
    sweep: float

    @staticmethod
    def through(
        start: _Point, end: _Point, rx: float, ry: float, rotation: float, large_arc: bool, sweep: bool
    ) -> _Arc:
        cos, sin = math.cos(rotation), math.sin(rotation)
        half = 0.5 * (start - end)
        p = _Point(cos * half.x + sin * half.y, -sin * half.x + cos * half.y)
        scale = p.x * p.x / (rx * rx) + p.y * p.y / (ry * ry)
        if scale > 1:
            rx *= math.sqrt(scale)
            ry *= math.sqrt(scale)

        numerator = rx * rx * ry * ry - rx * rx * p.y * p.y - ry * ry * p.x * p.x
        denominator = rx * rx * p.y * p.y + ry * ry * p.x * p.x
        ratio = numerator / denominator if denominator != 0 else math.nan
        k = math.sqrt(_max_with_nan(0.0, ratio)) * (-1 if large_arc == sweep else 1)
        c = _Point(k * rx * p.y / ry, -k * ry * p.x / rx)
        mid = 0.5 * (start + end)
        center = _Point(cos * c.x - sin * c.y + mid.x, sin * c.x + cos * c.y + mid.y)
        u = _Point((p.x - c.x) / rx, (p.y - c.y) / ry)
        v = _Point((-p.x - c.x) / rx, (-p.y - c.y) / ry)
        start_angle = _angle(_Point(1.0, 0.0), u)
        delta = _angle(u, v)
        if not sweep and delta > 0:
            delta -= 2 * math.pi
        elif sweep and delta < 0:
            delta += 2 * math.pi
        return _Arc(center, rx, ry, cos, sin, start_angle, delta)

    def point_at(self, angle: float) -> _Point:
        x, y = self.rx * math.cos(angle), self.ry * math.sin(angle)
        return self.center + _Point(self.cos * x - self.sin * y, self.sin * x + self.cos * y)

    def tangent_at(self, angle: float) -> _Point:
        """The derivative of point_at: the curve handles point along it."""
        x, y = -self.rx * math.sin(angle), self.ry * math.cos(angle)
        return _Point(self.cos * x - self.sin * y, self.sin * x + self.cos * y)


def _angle(u: _Point, v: _Point) -> float:
    return math.atan2(u.x * v.y - u.y * v.x, u.x * v.x + u.y * v.y)


def _max_with_nan(low: float, value: float) -> float:
    """Math.Max: NaN wins, where Python's max() would keep the first argument."""
    return value if math.isnan(value) else max(low, value)
