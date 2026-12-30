"""The tile backgrounds' tints (UI/Design/TileTints.cs).

A tint fills the disc inside a tile's rings, behind the agent's mark: the hue at a partial alpha, so it sits on the
card's surface (acrylic or solid) in either theme and the mark stays readable on it; dark themes get more, since a hue
shows less on dark.
"""

from __future__ import annotations

from types import MappingProxyType
from typing import Final

from agents_toolkit.design.rgba import Rgba
from agents_toolkit.protocol.models import TileColor

_LIGHT_ALPHA: Final = 72
_DARK_ALPHA: Final = 96

# Windows' accent hues (Settings -> Personalization -> Colours), so the tints sit well with the system's.
_HUES: Final = MappingProxyType(
    {
        TileColor.RED: Rgba(232, 17, 35),
        TileColor.ORANGE: Rgba(247, 99, 12),
        TileColor.YELLOW: Rgba(255, 185, 0),
        TileColor.GREEN: Rgba(16, 137, 62),
        TileColor.TEAL: Rgba(0, 153, 188),
        TileColor.BLUE: Rgba(0, 120, 212),
        TileColor.PURPLE: Rgba(135, 100, 184),
        TileColor.PINK: Rgba(227, 0, 140),
        TileColor.GRAY: Rgba(122, 117, 116),
    }
)


def tint(color: TileColor, light: bool) -> Rgba | None:
    """The colour behind the tile in the theme; None for none."""
    hue = _HUES.get(color)
    return None if hue is None else hue.with_alpha(_LIGHT_ALPHA if light else _DARK_ALPHA)
