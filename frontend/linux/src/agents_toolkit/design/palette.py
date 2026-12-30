"""A port of the Rainmeter skins' Design.lua: theme + accent -> colour tokens (UI/Design/Palette.cs)."""

from __future__ import annotations

from dataclasses import replace
from typing import Final

from agents_toolkit.design._rounding import round_half_away
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.theme_colors import ThemeColors

ACCENT_SOFTNESS: Final = 0.25
"""The raw accent was too contrasty on the acrylic card; it fades toward the surface."""

_DEFAULT_ACCENT: Final = Rgba(0, 120, 212)
_WHITE: Final = Rgba(255, 255, 255)
_DARK_SURFACE: Final = Rgba(32, 32, 32)
_UNSET: Final = Rgba(0, 0, 0, 0)  # C#'s default(Rgba), replaced by the accent tokens in for_theme
_ABGR_BYTE: Final = 0xFF


def for_theme(light: bool, transparency: bool, accent: Rgba | None) -> ThemeColors:
    """The tokens of a light or dark theme, with or without acrylic (transparency), around an accent (default blue)."""
    accent_base = accent if accent is not None else _DEFAULT_ACCENT
    surface = _WHITE if light else _DARK_SURFACE
    fill = mix(shade(accent_base, -0.10) if light else shade(accent_base, 0.40), surface, ACCENT_SOFTNESS)
    text = mix(shade(accent_base, -0.31) if light else shade(accent_base, 0.66), surface, ACCENT_SOFTNESS / 2)
    neutral = _light_tokens(transparency) if light else _dark_tokens(transparency)
    return replace(
        neutral,
        accent_base=accent_base,
        accent_fill=fill,
        accent_fill_hover=fill.with_alpha(230),
        accent_text=text,
        accent_area=fill.with_alpha(64),
        selection_fill=fill.with_alpha(96),
    )


def from_abgr(value: int | None) -> Rgba | None:
    """HKCU\\Software\\Microsoft\\Windows\\DWM AccentColor is 0xAABBGGRR; 0 means missing."""
    if not value:
        return None
    return Rgba(value & _ABGR_BYTE, (value >> 8) & _ABGR_BYTE, (value >> 16) & _ABGR_BYTE)


def shade(color: Rgba, step: float) -> Rgba:
    """Windows 11 accent shades: lighter ones move toward white, darker ones toward black (in HSL)."""
    h, s, lightness = _to_hsl(color)
    shaded = lightness + (1 - lightness) * step if step > 0 else lightness * (1 + step)
    return _from_hsl(h, s, _clamp(shaded, 0, 1), color.a)


def mix(color: Rgba, target: Rgba, amount: float) -> Rgba:
    """`color` moved toward `target` by `amount` (0..1); the alpha stays `color`'s."""
    k = _clamp(amount, 0, 1)

    def channel(start: int, end: int) -> int:
        return int(round_half_away(start + (end - start) * k))

    return Rgba(channel(color.r, target.r), channel(color.g, target.g), channel(color.b, target.b), color.a)


def _light_tokens(acrylic: bool) -> ThemeColors:
    return ThemeColors(
        is_light=True,
        use_acrylic=acrylic,
        surface_fill=Rgba(249, 249, 249, 40) if acrylic else Rgba(249, 249, 249, 242),
        surface_stroke=Rgba(0, 0, 0, 26),
        text_primary=Rgba(0, 0, 0, 228),
        text_secondary=Rgba(0, 0, 0, 158),
        text_tertiary=Rgba(0, 0, 0, 114),
        text_disabled=Rgba(0, 0, 0, 92),
        text_on_accent=Rgba(255, 255, 255),
        control_fill=Rgba(255, 255, 255, 179),
        control_fill_hover=Rgba(249, 249, 249, 128),
        control_stroke=Rgba(0, 0, 0, 15),
        subtle_fill_hover=Rgba(0, 0, 0, 9),
        divider=Rgba(0, 0, 0, 15),
        track_fill=Rgba(0, 0, 0, 24),
        critical=Rgba(196, 43, 28),
        caution=Rgba(157, 93, 0),
        success=Rgba(15, 123, 15),
        accent_base=_UNSET,
        accent_fill=_UNSET,
        accent_fill_hover=_UNSET,
        accent_text=_UNSET,
        accent_area=_UNSET,
        selection_fill=_UNSET,
    )


def _dark_tokens(acrylic: bool) -> ThemeColors:
    return ThemeColors(
        is_light=False,
        use_acrylic=acrylic,
        surface_fill=Rgba(32, 32, 32, 70) if acrylic else Rgba(44, 44, 44, 242),
        surface_stroke=Rgba(117, 117, 117, 102),
        text_primary=Rgba(255, 255, 255),
        text_secondary=Rgba(255, 255, 255, 197),
        text_tertiary=Rgba(255, 255, 255, 135),
        text_disabled=Rgba(255, 255, 255, 93),
        text_on_accent=Rgba(0, 0, 0),
        control_fill=Rgba(255, 255, 255, 15),
        control_fill_hover=Rgba(255, 255, 255, 21),
        control_stroke=Rgba(255, 255, 255, 18),
        subtle_fill_hover=Rgba(255, 255, 255, 15),
        divider=Rgba(255, 255, 255, 21),
        track_fill=Rgba(255, 255, 255, 40),
        critical=Rgba(255, 153, 164),
        caution=Rgba(252, 225, 0),
        success=Rgba(108, 203, 95),
        accent_base=_UNSET,
        accent_fill=_UNSET,
        accent_fill_hover=_UNSET,
        accent_text=_UNSET,
        accent_area=_UNSET,
        selection_fill=_UNSET,
    )


def _clamp(value: float, low: float, high: float) -> float:
    return low if value < low else high if value > high else value


def _to_hsl(c: Rgba) -> tuple[float, float, float]:
    r, g, b = c.r / 255.0, c.g / 255.0, c.b / 255.0
    high, low = max(r, g, b), min(r, g, b)
    lightness = (high + low) / 2
    if high == low:
        return 0.0, 0.0, lightness
    d = high - low
    s = d / (2 - high - low) if lightness > 0.5 else d / (high + low)
    if high == r:
        h = (g - b) / d + (6 if g < b else 0)
    elif high == g:
        h = (b - r) / d + 2
    else:
        h = (r - g) / d + 4
    return h / 6, s, lightness


def _from_hsl(h: float, s: float, lightness: float, alpha: int) -> Rgba:
    if s == 0:
        v = int(round_half_away(lightness * 255))
        return Rgba(v, v, v, alpha)
    q = lightness * (1 + s) if lightness < 0.5 else lightness + s - lightness * s
    p = 2 * lightness - q

    def channel(t: float) -> int:
        return int(round_half_away(_hue_to_rgb(p, q, t) * 255))

    return Rgba(channel(h + 1.0 / 3), channel(h), channel(h - 1.0 / 3), alpha)


def _hue_to_rgb(p: float, q: float, t: float) -> float:
    t = t + 1 if t < 0 else t - 1 if t > 1 else t
    if t < 1.0 / 6:
        return p + (q - p) * 6 * t
    if t < 0.5:
        return q
    if t < 2.0 / 3:
        return p + (q - p) * (2.0 / 3 - t) * 6
    return p
