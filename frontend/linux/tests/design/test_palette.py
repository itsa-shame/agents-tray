from __future__ import annotations

import dataclasses

import pytest

from agents_toolkit.design import palette, theme_colors
from agents_toolkit.design.rgba import Rgba

BLUE = Rgba(0, 120, 212)


def _luma(c: Rgba) -> float:
    return 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b


def test_reads_the_dwm_accent_as_abgr() -> None:
    assert palette.from_abgr(0xFF563412) == Rgba(0x12, 0x34, 0x56)
    assert palette.from_abgr(0) is None
    assert palette.from_abgr(None) is None


def test_light_and_dark_tokens_match_the_rainmeter_design_code() -> None:
    light = palette.for_theme(True, True, None)
    dark = palette.for_theme(False, False, None)

    assert light.is_light
    assert light.use_acrylic
    assert light.surface_fill == Rgba(249, 249, 249, 40)
    assert light.text_primary == Rgba(0, 0, 0, 228)
    assert light.track_fill == Rgba(0, 0, 0, 24)
    assert light.critical == Rgba(196, 43, 28)

    assert not dark.is_light
    assert not dark.use_acrylic
    assert dark.surface_fill == Rgba(44, 44, 44, 242)
    assert dark.text_secondary == Rgba(255, 255, 255, 197)
    assert dark.text_on_accent == Rgba(0, 0, 0)


def test_accent_shades_follow_the_windows_palette_and_soften_toward_the_surface() -> None:
    light = palette.for_theme(True, True, BLUE)
    dark = palette.for_theme(False, True, BLUE)

    assert light.accent_base == BLUE
    assert _luma(light.accent_fill) < _luma(palette.mix(BLUE, Rgba(255, 255, 255), palette.ACCENT_SOFTNESS))
    assert _luma(dark.accent_fill) > _luma(BLUE)
    assert _luma(light.accent_text) < _luma(light.accent_fill)
    assert light.accent_fill_hover.a == 230
    assert light.accent_area.a == 64


@pytest.mark.parametrize("light", [True, False])
def test_the_selection_is_the_accent_fill_let_through_the_surface(light: bool) -> None:
    colors = palette.for_theme(light, False, BLUE)

    assert colors.selection_fill == colors.accent_fill.with_alpha(96)


def test_shade_and_mix_stay_in_range() -> None:
    c = Rgba(10, 200, 30)

    assert palette.shade(c, 1) == Rgba(255, 255, 255)
    assert palette.shade(c, -1) == Rgba(0, 0, 0)
    assert palette.mix(c, Rgba(0, 0, 0), 0) == c
    assert palette.mix(c, Rgba(0, 0, 0), 2) == Rgba(0, 0, 0)
    assert palette.shade(Rgba(128, 128, 128), 0) == Rgba(128, 128, 128)


@pytest.mark.parametrize(
    ("light", "fill", "text"),
    [
        (True, Rgba(64, 145, 207), Rgba(32, 105, 160)),
        (False, Rgba(65, 141, 199), Rgba(139, 189, 227)),
    ],
)
def test_the_default_accent_gives_the_csharp_tokens(light: bool, fill: Rgba, text: Rgba) -> None:
    """Values the C# Palette produces for the default accent, so the HSL and rounding steps match."""
    for transparency in (True, False):
        colors = palette.for_theme(light, transparency, None)

        assert colors.accent_base == BLUE
        assert colors.accent_fill == fill
        assert colors.accent_fill_hover == fill.with_alpha(230)
        assert colors.accent_text == text
        assert colors.accent_area == fill.with_alpha(64)


def test_the_published_tokens_name_every_colour_member() -> None:
    colors = palette.for_theme(True, False, BLUE)
    colour_members = [f.name for f in dataclasses.fields(colors) if f.name not in ("is_light", "use_acrylic")]

    assert [member for _, member in theme_colors.TOKENS] == colour_members
    assert theme_colors.tokens(colors)[0] == ("SurfaceFill", colors.surface_fill)
    assert dict(theme_colors.tokens(colors))["SelectionFill"] == colors.selection_fill


def test_a_colour_rejects_channels_outside_a_byte() -> None:
    with pytest.raises(ValueError, match=r"Rgba\.g"):
        Rgba(0, 256, 0)


def test_a_colour_converts_for_cairo_and_css() -> None:
    assert Rgba(255, 0, 51, 0).unit() == (1.0, 0.0, 0.2, 0.0)
    assert Rgba(0, 120, 212).css() == "rgba(0, 120, 212, 1)"
    assert Rgba(0, 0, 0, 228).css() == "rgba(0, 0, 0, 0.8941)"
