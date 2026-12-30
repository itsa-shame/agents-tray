"""Straight (not premultiplied) RGBA pixels, rows top to bottom (UI/Design/IconBitmap.cs)."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.design.rgba import Rgba

_CHANNELS = 4


@dataclass(frozen=True, slots=True)
class IconBitmap:
    width: int
    height: int
    rgba: bytes

    def __post_init__(self) -> None:
        if self.width < 0 or self.height < 0 or len(self.rgba) != self.width * self.height * _CHANNELS:
            raise ValueError(f"{len(self.rgba)} bytes do not make {self.width}×{self.height} RGBA pixels")

    def pixel(self, x: int, y: int) -> Rgba:
        i = (y * self.width + x) * _CHANNELS
        return Rgba(self.rgba[i], self.rgba[i + 1], self.rgba[i + 2], self.rgba[i + 3])

    def to_bgra(self) -> bytes:
        """B, G, R, A per pixel (Windows icons)."""
        return self._swizzle(2, 1, 0, 3)

    def to_argb_big_endian(self) -> bytes:
        """A, R, G, B per pixel, i.e. ARGB32 in network byte order: what StatusNotifierItem's IconPixmap takes."""
        return self._swizzle(3, 0, 1, 2)

    def _swizzle(self, first: int, second: int, third: int, fourth: int) -> bytes:
        result = bytearray(len(self.rgba))
        for target, source in enumerate((first, second, third, fourth)):
            result[target::_CHANNELS] = self.rgba[source::_CHANNELS]
        return bytes(result)
