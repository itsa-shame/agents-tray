"""Development aid for `--render-icons <folder>` (UI/Design/IconPreview.cs).

Every tray icon state at the usual tray sizes on light and dark panels, enlarged, in one PNG.
"""

from __future__ import annotations

from pathlib import Path
from typing import Final

from agents_toolkit.design import png_encoder, tray_animation, tray_icon_raster
from agents_toolkit.design.icon_bitmap import IconBitmap
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.tray_icon_state import TrayIconState

FILE_NAME: Final = "tray-icons.png"
_ZOOM: Final = 8
_GAP: Final = 4
_SIZES: Final = (16, 24, 32)
_STATES: Final = (
    (0, 0, 0, 0, False, 0),
    (3, 0, 0, 0, False, 0),
    (3, 1, 0, 0, False, 0),
    (3, 1, 0, 0, False, 8),
    (3, 1, 0, 0, False, 9),
    (3, 0, 1, 0, False, 4),
    (12, 2, 1, 0, False, 0),
    (3, 0, 0, 1, False, 0),
    (2, 0, 0, 0, True, 0),
    (2, 1, 0, 0, True, 0),
)
"""Sessions, working, waiting, finished, template, the tick the motion is shown at."""

_ACCENT_ON_LIGHT: Final = Rgba(0x00, 0x5F, 0xB8)
_ACCENT_ON_DARK: Final = Rgba(0x99, 0xEB, 0xFF)
_LIGHT_BACKGROUND: Final = 0xEE
_DARK_BACKGROUND: Final = 0x1C


def render() -> IconBitmap:
    cell = max(_SIZES) * _ZOOM + _GAP * 2
    width = cell * len(_STATES)
    height = cell * len(_SIZES) * 2
    pixels = bytearray(width * height * 4)
    for theme in range(2):
        light = theme == 0
        _fill(pixels, width, theme * height // 2, height // 2, _LIGHT_BACKGROUND if light else _DARK_BACKGROUND)
        for row, size in enumerate(_SIZES):
            for column, (sessions, working, waiting, finished, template, tick) in enumerate(_STATES):
                accent = _ACCENT_ON_LIGHT if light else _ACCENT_ON_DARK
                facts = TrayIconState(
                    size,
                    sessions,
                    working,
                    light,
                    accent,
                    template and light,
                    waiting=waiting,
                    finished=finished,
                )
                icon = tray_icon_raster.render(tray_animation.at(facts, tick))
                _blit(pixels, width, icon, column * cell + _GAP, (theme * len(_SIZES) + row) * cell + _GAP)
    return IconBitmap(width, height, bytes(pixels))


def save(folder: str | Path) -> Path:
    """Writes the preview as `<folder>/tray-icons.png`, creating the folder; returns the file's path."""
    directory = Path(folder)
    directory.mkdir(parents=True, exist_ok=True)
    path = directory / FILE_NAME
    path.write_bytes(png_encoder.encode(render()))
    return path


def _fill(pixels: bytearray, width: int, top: int, rows: int, gray: int) -> None:
    start = top * width * 4
    end = (top + rows) * width * 4
    pixels[start:end] = bytes((gray, gray, gray, 255)) * ((end - start) // 4)


def _blit(pixels: bytearray, width: int, icon: IconBitmap, left: int, top: int) -> None:
    """Draws the icon enlarged with nearest-neighbour pixels, blended over the background.

    Each icon pixel becomes a ZOOM×ZOOM block over the cell's solid background, so one blend per icon pixel gives what
    the C# loop's blend per output pixel gives."""
    for sy in range(icon.height):
        for sx in range(icon.width):
            color = icon.pixel(sx, sy)
            alpha = color.a / 255.0
            first = ((top + sy * _ZOOM) * width + left + sx * _ZOOM) * 4
            under = pixels[first : first + 4]
            block = bytes(
                (
                    _blend(color.r, under[0], alpha),
                    _blend(color.g, under[1], alpha),
                    _blend(color.b, under[2], alpha),
                    under[3],
                )
            )
            for dy in range(_ZOOM):
                offset = ((top + sy * _ZOOM + dy) * width + left + sx * _ZOOM) * 4
                pixels[offset : offset + _ZOOM * 4] = block * _ZOOM


def _blend(top: int, bottom: int, alpha: float) -> int:
    """`Math.Round` to even, as C#'s default."""
    return round(top * alpha + bottom * (1 - alpha))
