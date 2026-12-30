"""The badge's digits as rounded strokes on a 4×6 grid, "9+" for ten and more (UI/Design/BadgeText.cs).

Legible at 5–8 px without a font, and identical on every platform.
"""

from __future__ import annotations

from dataclasses import dataclass
from types import MappingProxyType
from typing import Final

from agents_toolkit.design.mark_geometry import distance_to_segment

type _Polyline = tuple[tuple[float, float], ...]
type Stroke = tuple[float, float, float, float]
"""A segment's ends: ax, ay, bx, by."""

_GRID_WIDTH: Final = 4.0
_GRID_HEIGHT: Final = 6.0

_GLYPHS: Final[MappingProxyType[str, tuple[_Polyline, ...]]] = MappingProxyType(
    {
        "0": (((1, 0), (3, 0), (4, 1), (4, 5), (3, 6), (1, 6), (0, 5), (0, 1), (1, 0)),),
        "1": (((0.8, 1.3), (2.4, 0), (2.4, 6)),),
        "2": (((0, 1), (1, 0), (3, 0), (4, 1), (4, 2.2), (0, 6), (4, 6)),),
        "3": (((0, 0), (4, 0), (1.8, 2.6), (3, 2.6), (4, 3.6), (4, 5), (3, 6), (1, 6), (0, 5)),),
        "4": (((3, 6), (3, 0), (0, 4.2), (4, 4.2)),),
        "5": (((4, 0), (0.3, 0), (0, 2.8), (3, 2.6), (4, 3.6), (4, 5), (3, 6), (0, 6)),),
        "6": (
            ((3.6, 0), (1.6, 0.4), (0, 2.6), (0, 5), (1, 6), (3, 6), (4, 5), (4, 3.6), (3, 2.6), (1, 2.6), (0, 3.4)),
        ),
        "7": (((0, 0), (4, 0), (1.4, 6)),),
        "8": (
            ((1, 0), (3, 0), (4, 0.9), (4, 1.9), (3, 2.8), (1, 2.8), (0, 1.9), (0, 0.9), (1, 0)),
            ((1, 2.8), (3, 2.8), (4, 3.8), (4, 5), (3, 6), (1, 6), (0, 5), (0, 3.8), (1, 2.8)),
        ),
        "9": (
            ((0.4, 6), (2.4, 5.6), (4, 3.4), (4, 1), (3, 0), (1, 0), (0, 1), (0, 2.4), (1, 3.4), (3, 3.4), (4, 2.6)),
        ),
        "+": (((0.4, 3), (3.6, 3)), ((2, 1.4), (2, 4.6))),
    }
)


@dataclass(frozen=True, slots=True)
class BadgeText:
    """The label's strokes in pixel coordinates and their half width."""

    strokes: tuple[Stroke, ...]
    half_width: float

    @staticmethod
    def layout(label: str, center_x: float, center_y: float, badge_diameter: float) -> BadgeText:
        """The label centred on the badge; two glyphs get a smaller cell so "9+" fits the disc."""
        height = badge_diameter * (0.40 if len(label) > 1 else 0.52)
        unit = height / _GRID_HEIGHT
        glyph_width = _GRID_WIDTH * unit
        spacing = unit * 1.6
        total_width = len(label) * glyph_width + (len(label) - 1) * spacing
        left = center_x - total_width / 2
        top = center_y - height / 2
        strokes: list[Stroke] = []
        for glyph in label:
            for line in _GLYPHS.get(glyph, ()):
                for i in range(1, len(line)):
                    (x0, y0), (x1, y1) = line[i - 1], line[i]
                    strokes.append((left + x0 * unit, top + y0 * unit, left + x1 * unit, top + y1 * unit))
            left += glyph_width + spacing
        return BadgeText(tuple(strokes), max(0.5, unit * 0.58))

    def contains(self, x: float, y: float) -> bool:
        half_width = self.half_width
        return any(distance_to_segment(x, y, ax, ay, bx, by) <= half_width for ax, ay, bx, by in self.strokes)
