"""A colour as four 8-bit channels, straight (not premultiplied) alpha (UI/Design/Rgba.cs)."""

from __future__ import annotations

from dataclasses import dataclass, replace

_CHANNEL_MAX = 255


@dataclass(frozen=True, slots=True)
class Rgba:
    r: int
    g: int
    b: int
    a: int = _CHANNEL_MAX

    def __post_init__(self) -> None:
        for name in ("r", "g", "b", "a"):
            value: int = getattr(self, name)
            if not 0 <= value <= _CHANNEL_MAX:
                raise ValueError(f"Rgba.{name} must be 0..255, got {value}")

    def with_alpha(self, alpha: int) -> Rgba:
        return replace(self, a=alpha)

    def unit(self) -> tuple[float, float, float, float]:
        """The channels as 0..1, the order cairo's `set_source_rgba` takes."""
        return (self.r / _CHANNEL_MAX, self.g / _CHANNEL_MAX, self.b / _CHANNEL_MAX, self.a / _CHANNEL_MAX)

    def css(self) -> str:
        """The colour as a CSS value, `rgba(r, g, b, alpha)` with alpha as 0..1 (what MAUI's Color.FromRgba made)."""
        alpha = f"{self.a / _CHANNEL_MAX:.4f}".rstrip("0").rstrip(".")
        return f"rgba({self.r}, {self.g}, {self.b}, {alpha})"
