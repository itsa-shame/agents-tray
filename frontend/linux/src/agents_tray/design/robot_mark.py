"""The app's mark: a robot head with big antennas on a 16×16 grid (UI/Design/RobotMark.cs).

The head minus eye holes, antenna stems with balls. The tray icon rasterizes it (`contains`); the card draws
`PATH_DATA` (`icons.mark(size)`).
"""

from __future__ import annotations

from typing import Final

from agents_tray.design.mark_geometry import in_circle, in_convex_polygon, in_rounded_rect

DESIGN_SIZE: Final = 16.0

PATH_DATA: Final = (
    "F1 M4,7 H12 A2.5,2.5 0 0 1 14.5,9.5 V12 A2.5,2.5 0 0 1 12,14.5 H4 A2.5,2.5 0 0 1 1.5,12 V9.5 A2.5,2.5 0 0 1 4,7 Z "
    "M3.9,10.75 A1.6,1.6 0 0 0 7.1,10.75 A1.6,1.6 0 0 0 3.9,10.75 Z "
    "M8.9,10.75 A1.6,1.6 0 0 0 12.1,10.75 A1.6,1.6 0 0 0 8.9,10.75 Z "
    "M4.52,7.816 L2.52,3.516 L3.88,2.884 L5.88,7.184 Z "
    "M10.12,7.184 L12.12,2.884 L13.48,3.516 L11.48,7.816 Z "
    "M0.9,2.4 A1.9,1.9 0 0 1 4.7,2.4 A1.9,1.9 0 0 1 0.9,2.4 Z "
    "M11.3,2.4 A1.9,1.9 0 0 1 15.1,2.4 A1.9,1.9 0 0 1 11.3,2.4 Z"
)
"""Path markup (F1 = non-zero fill): the head and antennas run clockwise and the eyes counter-clockwise, so the eyes
become holes while overlapping parts stay filled."""

HEAD: Final = (1.5, 7.0, 14.5, 14.5, 2.5)
"""Left, top, right, bottom, corner radius."""

EYES: Final = ((5.5, 10.75, 1.6), (10.5, 10.75, 1.6))
"""Centre x, centre y, radius."""

BALLS: Final = ((2.8, 2.4, 1.9), (13.2, 2.4, 1.9))

STEMS: Final = (
    ((4.52, 7.816), (2.52, 3.516), (3.88, 2.884), (5.88, 7.184)),
    ((10.12, 7.184), (12.12, 2.884), (13.48, 3.516), (11.48, 7.816)),
)
"""Antenna stems from inside the head to the balls, 1.5 wide, as clockwise quads."""


def contains(x: float, y: float) -> bool:
    """Whether a point of the 16×16 design grid is inked."""
    for bx, by, br in BALLS:
        if in_circle(x, y, bx, by, br):
            return True
    for stem in STEMS:
        if in_convex_polygon(x, y, stem):
            return True
    left, top, right, bottom, radius = HEAD
    if not in_rounded_rect(x, y, left, top, right, bottom, radius):
        return False
    return not any(in_circle(x, y, ex, ey, er) for ex, ey, er in EYES)
