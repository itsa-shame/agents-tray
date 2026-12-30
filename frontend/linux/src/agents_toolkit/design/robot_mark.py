"""The app's mark: a robot head with big antennas whose face is a prompt, >_<, on a 16×16 grid (UI/Design/RobotMark.cs).

The head minus the face's strokes, antenna stems with balls. The tray icon rasterizes it (`contains`); the card draws
`PATH_DATA` (`icons.mark(size)`).
"""

from __future__ import annotations

from typing import Final

from agents_toolkit.design.mark_geometry import distance_to_segment, in_circle, in_convex_polygon, in_rounded_rect

DESIGN_SIZE: Final = 16.0

PATH_DATA: Final = (
    "F1 M4.2,6.2 H11.8 A3.2,3.2 0 0 1 15,9.4 V11.8 A3.2,3.2 0 0 1 11.8,15 H4.2 A3.2,3.2 0 0 1 1,11.8 V9.4 "
    "A3.2,3.2 0 0 1 4.2,6.2 Z "
    "M4.155,7.603 A0.75,0.75 0 0 0 3.245,8.797 L4.562,9.8 L3.245,10.803 A0.75,0.75 0 0 0 4.155,11.997 "
    "L6.255,10.397 A0.75,0.75 0 0 0 6.255,9.203 Z "
    "M11.845,7.603 L9.745,9.203 A0.75,0.75 0 0 0 9.745,10.397 L11.845,11.997 A0.75,0.75 0 0 0 12.755,10.803 "
    "L11.438,9.8 L12.755,8.797 A0.75,0.75 0 0 0 11.845,7.603 Z "
    "M6.9,12.25 A0.65,0.65 0 0 0 6.9,13.55 L9.1,13.55 A0.65,0.65 0 0 0 9.1,12.25 Z "
    "M4.168,7.523 L2.268,3.223 L3.732,2.577 L5.632,6.877 Z "
    "M10.368,6.877 L12.268,2.577 L13.732,3.223 L11.832,7.523 Z "
    "M0.9,2.6 A1.9,1.9 0 0 1 4.7,2.6 A1.9,1.9 0 0 1 0.9,2.6 Z "
    "M11.3,2.6 A1.9,1.9 0 0 1 15.1,2.6 A1.9,1.9 0 0 1 11.3,2.6 Z"
)
"""Path markup (F1 = non-zero fill): the head and antennas run clockwise and the face counter-clockwise, so the face
becomes holes while overlapping parts stay filled."""

HEAD: Final = (1.0, 6.2, 15.0, 15.0, 3.2)
"""Left, top, right, bottom, corner radius."""

FACE: Final = (
    (3.7, 8.2, 5.8, 9.8, 1.5),
    (5.8, 9.8, 3.7, 11.4, 1.5),
    (12.3, 8.2, 10.2, 9.8, 1.5),
    (10.2, 9.8, 12.3, 11.4, 1.5),
    (6.9, 12.9, 9.1, 12.9, 1.3),
)
"""The face's strokes with round ends, cut out of the head: the two chevrons, then the mouth (from, to, width)."""

BALLS: Final = ((2.8, 2.6, 1.9), (13.2, 2.6, 1.9))

STEMS: Final = (
    ((4.168, 7.523), (2.268, 3.223), (3.732, 2.577), (5.632, 6.877)),
    ((10.368, 6.877), (12.268, 2.577), (13.732, 3.223), (11.832, 7.523)),
)
"""Antenna stems from inside the head to the balls, 1.6 wide, as clockwise quads."""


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
    return not any(distance_to_segment(x, y, x1, y1, x2, y2) <= width / 2 for x1, y1, x2, y2, width in FACE)
