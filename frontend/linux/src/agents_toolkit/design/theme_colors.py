"""The colour tokens of the design code: the Windows 11 look on WinUI tokens (UI/Design/ThemeColors.cs).

Every member but the two flags is published to the views (UI/Design/ThemeResources.cs) as `<Token>Color` /
`<Token>Brush`; `TOKENS` lists them under those names, so the GTK layer can turn them into CSS variables.
"""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.design.rgba import Rgba


@dataclass(frozen=True, slots=True, kw_only=True)
class ThemeColors:
    is_light: bool
    use_acrylic: bool
    surface_fill: Rgba
    surface_stroke: Rgba
    text_primary: Rgba
    text_secondary: Rgba
    text_tertiary: Rgba
    text_disabled: Rgba
    text_on_accent: Rgba
    control_fill: Rgba
    control_fill_hover: Rgba
    control_stroke: Rgba
    subtle_fill_hover: Rgba
    divider: Rgba
    track_fill: Rgba
    critical: Rgba
    caution: Rgba
    success: Rgba
    accent_base: Rgba
    accent_fill: Rgba
    accent_fill_hover: Rgba
    accent_text: Rgba
    accent_area: Rgba
    selection_fill: Rgba


# The resource token (C#'s member name) of each colour member, in ThemeResources' order.
TOKENS: tuple[tuple[str, str], ...] = (
    ("SurfaceFill", "surface_fill"),
    ("SurfaceStroke", "surface_stroke"),
    ("TextPrimary", "text_primary"),
    ("TextSecondary", "text_secondary"),
    ("TextTertiary", "text_tertiary"),
    ("TextDisabled", "text_disabled"),
    ("TextOnAccent", "text_on_accent"),
    ("ControlFill", "control_fill"),
    ("ControlFillHover", "control_fill_hover"),
    ("ControlStroke", "control_stroke"),
    ("SubtleFillHover", "subtle_fill_hover"),
    ("Divider", "divider"),
    ("TrackFill", "track_fill"),
    ("Critical", "critical"),
    ("Caution", "caution"),
    ("Success", "success"),
    ("AccentBase", "accent_base"),
    ("AccentFill", "accent_fill"),
    ("AccentFillHover", "accent_fill_hover"),
    ("AccentText", "accent_text"),
    ("AccentArea", "accent_area"),
    ("SelectionFill", "selection_fill"),
)


def tokens(colors: ThemeColors) -> tuple[tuple[str, Rgba], ...]:
    """Each published token with its colour in `colors`."""
    return tuple((token, getattr(colors, member)) for token, member in TOKENS)
