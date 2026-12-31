"""Hit tests the tray icon's raster uses for the robot mark and the badge digits (UI/Design/MarkGeometry.cs)."""

from __future__ import annotations

import math
from collections.abc import Sequence


def in_circle(x: float, y: float, cx: float, cy: float, r: float) -> bool:
    return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r


def in_rounded_rect(x: float, y: float, left: float, top: float, right: float, bottom: float, r: float) -> bool:
    if x < left or x > right or y < top or y > bottom:
        return False
    cx = _clamp(x, left + r, right - r)
    cy = _clamp(y, top + r, bottom - r)
    return in_circle(x, y, cx, cy, r)


def in_convex_polygon(x: float, y: float, points: Sequence[tuple[float, float]]) -> bool:
    """Inside a clockwise (screen coordinates) convex polygon: on the right of every edge."""
    count = len(points)
    for i in range(count):
        ax, ay = points[i]
        bx, by = points[(i + 1) % count]
        if (bx - ax) * (y - ay) - (by - ay) * (x - ax) < 0:
            return False
    return True


def distance_to_segment(x: float, y: float, ax: float, ay: float, bx: float, by: float) -> float:
    dx = bx - ax
    dy = by - ay
    length_squared = dx * dx + dy * dy
    t = 0.0 if length_squared == 0 else _clamp(((x - ax) * dx + (y - ay) * dy) / length_squared, 0.0, 1.0)
    ex = x - (ax + t * dx)
    ey = y - (ay + t * dy)
    return math.sqrt(ex * ex + ey * ey)


def _clamp(value: float, low: float, high: float) -> float:
    """Math.Clamp."""
    return low if value < low else high if value > high else value
