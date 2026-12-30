"""The faces the robot can make: its own, and the ones the tray icon tells the agents' state with
(WinUI/Design/RobotFace.cs, RobotEye.cs, RobotFaceShape.cs)."""

from __future__ import annotations

import enum
from dataclasses import dataclass
from typing import Final

from agents_toolkit.design.mark_geometry import distance_to_segment, in_circle, in_rounded_rect


class RobotFace(enum.Enum):
    MARK = "mark"
    """The app's mark, >_<."""
    NEUTRAL = "neutral"
    """-_-: nobody works, nobody asks."""
    SURPRISED = "surprised"
    """Wide eyes and an open mouth: an agent waits for the user."""
    EYES_DOWN = "eyesDown"
    """Open eyes at rest, between two rolls."""
    EYES_LEFT = "eyesLeft"
    EYES_UP_LEFT = "eyesUpLeft"
    EYES_UP = "eyesUp"
    EYES_UP_RIGHT = "eyesUpRight"
    EYES_RIGHT = "eyesRight"


type Stroke = tuple[float, float, float, float, float]
"""From, to, width; round ends."""

MARK_STROKES: Final[tuple[Stroke, ...]] = (
    (3.7, 8.2, 5.8, 9.8, 1.5),
    (5.8, 9.8, 3.7, 11.4, 1.5),
    (12.3, 8.2, 10.2, 9.8, 1.5),
    (10.2, 9.8, 12.3, 11.4, 1.5),
    (6.9, 12.9, 9.1, 12.9, 1.3),
)
"""The mark's own face: the two chevrons, then the mouth."""

_PUPIL_CORNER: Final = 0.45
"""The pupil's corner radius for half its side: square enough to stay crisp at 16 px."""


@dataclass(frozen=True, slots=True)
class _Eye:
    """A round hole with a square pupil left in it; `pupil_half` 0: an empty hole (an open mouth)."""

    x: float
    y: float
    radius: float
    pupil_x: float = 0
    pupil_y: float = 0
    pupil_half: float = 0

    def cuts(self, x: float, y: float) -> bool:
        if not in_circle(x, y, self.x, self.y, self.radius):
            return False
        half = self.pupil_half
        if half <= 0:
            return True
        cx = self.x + self.pupil_x
        cy = self.y + self.pupil_y
        return not in_rounded_rect(x, y, cx - half, cy - half, cx + half, cy + half, half * _PUPIL_CORNER)


@dataclass(frozen=True, slots=True)
class _Shape:
    strokes: tuple[Stroke, ...] = ()
    eyes: tuple[_Eye, ...] = ()


def _looking(x: float, y: float) -> _Shape:
    """The pupils move by whole units of the grid, so they stay sharp in a 16 px icon."""
    return _Shape(eyes=(_Eye(5, 11.5, 2.4, x, y, 1), _Eye(11, 11.5, 2.4, x, y, 1)))


_SHAPES: Final[dict[RobotFace, _Shape]] = {
    RobotFace.MARK: _Shape(MARK_STROKES),
    RobotFace.NEUTRAL: _Shape(((3.75, 10.5, 6.25, 10.5, 1.4), (9.75, 10.5, 12.25, 10.5, 1.4), (6.9, 13, 9.1, 13, 1.2))),
    RobotFace.SURPRISED: _Shape(
        eyes=(_Eye(5, 11, 2.35, pupil_half=0.75), _Eye(11, 11, 2.35, pupil_half=0.75), _Eye(8, 13.6, 0.9))
    ),
    RobotFace.EYES_DOWN: _looking(0, 0.5),
    RobotFace.EYES_LEFT: _looking(-1, 0.5),
    RobotFace.EYES_UP_LEFT: _looking(-1, -0.5),
    RobotFace.EYES_UP: _looking(0, -1.1),
    RobotFace.EYES_UP_RIGHT: _looking(1, -0.5),
    RobotFace.EYES_RIGHT: _looking(1, 0.5),
}


def cuts(face: RobotFace, x: float, y: float) -> bool:
    """Whether a point of the 16×16 design grid is cut out of the head."""
    shape = _SHAPES[face]
    return any(
        distance_to_segment(x, y, x1, y1, x2, y2) <= width / 2 for x1, y1, x2, y2, width in shape.strokes
    ) or any(eye.cuts(x, y) for eye in shape.eyes)
