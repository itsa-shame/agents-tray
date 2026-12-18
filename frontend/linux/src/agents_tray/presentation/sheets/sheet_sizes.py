"""The size a sheet's card takes when its corner grip is dragged (the Windows client's Common/Sheets/SheetSizes.cs).

The card sits in the middle of the window, so the corner follows the pointer when each side grows by the pointer's
move. It is never smaller than it opens and never bigger than the room the window gives it.
"""

from __future__ import annotations

from dataclasses import dataclass


@dataclass(frozen=True, slots=True)
class SheetSize:
    width: float
    height: float


def resized(start: SheetSize, moved_x: float, moved_y: float, minimum: SheetSize, room: SheetSize) -> SheetSize:
    """The card's size after the pointer moved by (`moved_x`, `moved_y`) since the drag began at `start`; `minimum` is
    the size it opens with, `room` the window's room for it."""
    return SheetSize(
        _clamp(start.width + 2 * moved_x, minimum.width, room.width),
        _clamp(start.height + 2 * moved_y, minimum.height, room.height),
    )


def _clamp(length: float, minimum: float, room: float) -> float:
    """A side's length: at least its opening length, at most the room (unless the room is the smaller)."""
    return min(max(length, minimum), max(minimum, room))
