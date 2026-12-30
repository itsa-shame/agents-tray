"""The tray icon drawn at its pixel size with 4×4 supersampling, in pure Python (UI/Design/TrayIconRaster.cs).

Every platform gets the same pixels without a graphics stack: the arithmetic follows the C# step by step, so the bytes
match the MAUI client's. The badge takes the place of the right antenna's ball (the face stays whole); a transparent
ring separates it from the head on any panel colour. It is accent-coloured while any session works and grey when all
of them wait.
"""

from __future__ import annotations

import math
from typing import Final

from agents_toolkit.design import robot_mark
from agents_toolkit.design._rounding import round_half_away
from agents_toolkit.design.badge_text import BadgeText
from agents_toolkit.design.icon_bitmap import IconBitmap
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.tray_icon_state import TrayIconState

BADGE_SCALE: Final = 0.56
_SAMPLES: Final = 4
_TRANSPARENT: Final = Rgba(0, 0, 0, 0)
_BLACK: Final = Rgba(0, 0, 0)
_WHITE: Final = Rgba(255, 255, 255)
_DARK_MARK: Final = Rgba(0x1B, 0x1B, 0x1B)
_LIGHT_MARK: Final = _WHITE
_WAITING_ON_LIGHT: Final = Rgba(0x6B, 0x6B, 0x6B)
_WAITING_ON_DARK: Final = Rgba(0xC2, 0xC2, 0xC2)
_LUMA_FOR_DARK_TEXT: Final = 150


def render(state: TrayIconState) -> IconBitmap:
    size = state.size
    painter = _Painter(state)
    pixels = bytearray(size * size * 4)
    for y in range(size):
        for x in range(size):
            _write_pixel(pixels, (y * size + x) * 4, _average(painter, x, y))
    return IconBitmap(size, size, bytes(pixels))


def badge_label(sessions: int) -> str:
    return "9+" if sessions > 9 else str(sessions)


def _average(painter: _Painter, px: int, py: int) -> tuple[float, float, float, float]:
    """The premultiplied mean of the pixel's samples."""
    r = g = b = a = 0.0
    for j in range(_SAMPLES):
        for i in range(_SAMPLES):
            color = painter.color_at(px + (i + 0.5) / _SAMPLES, py + (j + 0.5) / _SAMPLES)
            alpha = color.a / 255.0
            r += color.r * alpha
            g += color.g * alpha
            b += color.b * alpha
            a += alpha
    count = float(_SAMPLES * _SAMPLES)
    return r / count, g / count, b / count, a / count


def _write_pixel(pixels: bytearray, offset: int, premultiplied: tuple[float, float, float, float]) -> None:
    r, g, b, a = premultiplied
    if a <= 0:
        return
    pixels[offset] = _to_byte(r / a)
    pixels[offset + 1] = _to_byte(g / a)
    pixels[offset + 2] = _to_byte(b / a)
    pixels[offset + 3] = _to_byte(a * 255)


def _to_byte(value: float) -> int:
    return int(min(max(round_half_away(value), 0.0), 255.0))


def _luma(c: Rgba) -> float:
    return 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b


class _Painter:
    """The colour of one sample point, in pixel coordinates; set up once per icon and never changed."""

    def __init__(self, state: TrayIconState) -> None:
        self._state = state
        self._scale = robot_mark.DESIGN_SIZE / state.size
        if state.template:
            self._mark = _BLACK
        elif state.mark is not None:
            self._mark = state.mark.with_alpha(255)
        else:
            self._mark = _DARK_MARK if state.light_panel else _LIGHT_MARK
        self._has_badge = state.sessions > 0
        diameter = float(round(state.size * BADGE_SCALE))
        self._radius = diameter / 2
        self._center_x = state.size - self._radius
        self._center_y = self._radius
        self._gap = max(1.0, state.size / 16.0)
        if state.template:
            self._badge_fill = self._mark
        elif state.working > 0:
            self._badge_fill = state.accent.with_alpha(255)
        else:
            self._badge_fill = _WAITING_ON_LIGHT if state.light_panel else _WAITING_ON_DARK
        if state.template:
            self._badge_text = _TRANSPARENT
        else:
            self._badge_text = _BLACK if _luma(self._badge_fill) > _LUMA_FOR_DARK_TEXT else _WHITE
        # A template icon cannot use colour: a waiting badge is drawn as a ring instead of a disc.
        self._hollow_badge = state.template and state.working == 0
        self._text = BadgeText.layout(badge_label(state.sessions), self._center_x, self._center_y, diameter)

    def color_at(self, x: float, y: float) -> Rgba:
        if self._has_badge:
            dx = x - self._center_x
            dy = y - self._center_y
            distance = math.sqrt(dx * dx + dy * dy)
            if distance <= self._radius + self._gap / 2:
                return self._badge_color(x, y, distance)
        return self._mark if robot_mark.contains(x * self._scale, y * self._scale) else _TRANSPARENT

    def _badge_color(self, x: float, y: float, distance: float) -> Rgba:
        inner = self._radius - self._gap / 2
        if distance > inner:
            return _TRANSPARENT
        if self._hollow_badge:
            ring = max(1.0, self._state.size / 12.0)
            return self._mark if self._text.contains(x, y) or distance >= inner - ring else _TRANSPARENT
        return self._badge_text if self._text.contains(x, y) else self._badge_fill
