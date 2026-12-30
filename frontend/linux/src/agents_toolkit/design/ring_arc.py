"""The filled part of a limit ring: an arc clockwise from the top of a circle (UI/Design/RingArc.cs).

`path_data` gives absolute path data with its arcs already turned into cubic curves (`svg_path_data.simplify`);
`outline` gives the same as drawing commands. The rings stroke them (3 px, round caps in the MAUI client's LimitRings).
"""

from __future__ import annotations

import math

from agents_toolkit.design.outline import EMPTY, Outline, outline_of
from agents_toolkit.design.svg_path_data import simplify


def path_data(center: float, radius: float, fraction: float) -> str:
    """`center` is the circle's centre on both axes (the ring sits in a square); `fraction` the share used, 0 to 1:
    nothing below or at 0 (or NaN), the whole circle from 1."""
    if not fraction > 0:
        return ""

    r = _number(radius)
    top = _point(center, center - radius)
    if fraction >= 1:
        bottom = _point(center, center + radius)
        return simplify(f"M {top} A {r} {r} 0 0 1 {bottom} A {r} {r} 0 0 1 {top}")

    angle = -math.pi / 2 + 2 * math.pi * fraction
    end = _point(center + radius * math.cos(angle), center + radius * math.sin(angle))
    large_arc = 1 if fraction > 0.5 else 0
    return simplify(f"M {top} A {r} {r} 0 {large_arc} 1 {end}")


def outline(center: float, radius: float, fraction: float) -> Outline:
    """`path_data` as drawing commands; empty when nothing is used."""
    data = path_data(center, radius, fraction)
    return outline_of(data) if data else EMPTY


def _point(x: float, y: float) -> str:
    return _number(x) + " " + _number(y)


def _number(value: float) -> str:
    """The shortest text that reads back as the same double, as C#'s "R" format writes it."""
    return repr(float(value))
