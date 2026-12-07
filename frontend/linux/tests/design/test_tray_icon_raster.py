from __future__ import annotations

import hashlib
from pathlib import Path

import pytest

from agents_tray.design import icon_preview, robot_mark, tray_icon_raster
from agents_tray.design.icon_bitmap import IconBitmap
from agents_tray.design.rgba import Rgba
from agents_tray.design.tray_icon_state import TrayIconState

ACCENT = Rgba(0x00, 0x5F, 0xB8)


def _ink_in_disc(icon: IconBitmap, center: float, radius: float) -> int:
    return sum(
        1
        for x in range(icon.width)
        for y in range(icon.height)
        if (x + 0.5 - center) ** 2 + (y + 0.5 - (icon.width - center)) ** 2 <= radius * radius
        and icon.pixel(x, y).a > 128
    )


def test_the_mark_has_eye_holes_inside_a_solid_head_and_antenna_balls() -> None:
    assert robot_mark.contains(8, 13)  # head, below the eyes
    assert not robot_mark.contains(5.5, 10.75)  # left eye
    assert not robot_mark.contains(10.5, 10.75)  # right eye
    assert robot_mark.contains(2.8, 2.4)  # left ball
    assert robot_mark.contains(4.2, 5.5)  # left stem
    assert not robot_mark.contains(8, 4)  # between the antennas
    assert not robot_mark.contains(0.5, 15.5)  # outside the rounded corner
    assert robot_mark.PATH_DATA.startswith("F1 ")


def test_without_sessions_the_icon_is_the_mark_in_the_panel_contrast_colour() -> None:
    dark = tray_icon_raster.render(TrayIconState(32, 0, 0, False, ACCENT))
    light = tray_icon_raster.render(TrayIconState(32, 0, 0, True, ACCENT))

    assert dark.pixel(16, 26) == Rgba(255, 255, 255)
    assert light.pixel(16, 26) == Rgba(0x1B, 0x1B, 0x1B)
    assert dark.pixel(11, 21).a == 0  # the left eye stays a hole
    assert dark.pixel(16, 8).a == 0
    assert dark.pixel(26, 4).a == 255  # the right ball


def test_a_window_icon_draws_the_mark_in_its_own_colour() -> None:
    mark = Rgba(0x4C, 0xC2, 0xFF)

    icon = tray_icon_raster.render(TrayIconState(32, 0, 0, True, ACCENT, mark=mark))

    assert icon.pixel(16, 26) == mark
    assert icon.pixel(11, 21).a == 0


def test_a_working_session_gives_an_accent_badge_with_a_transparent_ring_around_it() -> None:
    icon = tray_icon_raster.render(TrayIconState(32, 3, 1, False, ACCENT))
    diameter = float(round(32 * tray_icon_raster.BADGE_SCALE))
    center = 32 - diameter / 2

    assert icon.pixel(int(center), 2) == ACCENT  # above the digit, well inside the disc
    assert icon.pixel(int(center), int(diameter + 0.5)).a == 0  # the ring just below the badge
    assert any(icon.pixel(x, int(diameter / 2)) == Rgba(255, 255, 255) for x in range(32))  # the digit


def test_waiting_sessions_give_a_grey_badge_and_more_than_nine_read_9_plus() -> None:
    icon = tray_icon_raster.render(TrayIconState(24, 12, 0, True, ACCENT))
    diameter = float(round(24 * tray_icon_raster.BADGE_SCALE))

    assert icon.pixel(int(24 - diameter / 2), int(diameter * 0.12)) == Rgba(0x6B, 0x6B, 0x6B)
    assert tray_icon_raster.badge_label(12) == "9+"
    assert tray_icon_raster.badge_label(7) == "7"


def test_a_template_icon_is_black_with_a_hollow_badge_while_sessions_wait() -> None:
    waiting = tray_icon_raster.render(TrayIconState(36, 2, 0, False, ACCENT, True))
    working = tray_icon_raster.render(TrayIconState(36, 2, 1, False, ACCENT, True))
    diameter = float(round(36 * tray_icon_raster.BADGE_SCALE))
    center = 36 - diameter / 2

    assert all(waiting.pixel(i, 35).r == 0 for i in range(36))
    # Inside the ring a waiting badge has only the digit; a working one is a disc with the digit cut out.
    assert _ink_in_disc(working, center, 5.5) > _ink_in_disc(waiting, center, 5.5) + 10


@pytest.mark.parametrize(
    ("state", "sha256"),
    [
        (
            TrayIconState(16, 0, 0, False, ACCENT),
            "69c8ffd8b28b8cda2632557cfaf232ee2b4439f5a20880fab9a0343b603f819a",
        ),
        (
            TrayIconState(16, 3, 1, True, ACCENT),
            "e7e44767c18334cee8410a4e9db0f6c6912edb95202df9d1a56b984f524260e7",
        ),
        (
            TrayIconState(22, 1, 1, False, ACCENT),
            "a3f58989ff9c3deb56222103b89c63c13b83c8e66f849cfbbcad1cdf3e48f48d",
        ),
        (
            TrayIconState(24, 12, 0, True, ACCENT),
            "9c656e6a64188ce00edfff76466dade72a2ecc149737d9c4dc78aa5d651d2a8e",
        ),
        (
            TrayIconState(32, 3, 1, False, ACCENT),
            "27eca371cb7f5df76548a71409168ce0d76e34d7064cd230a6e87d4b2fed662c",
        ),
        (
            TrayIconState(32, 7, 2, True, ACCENT, True),
            "2efec61c9e08f175c17a1d4320e7787bbc602d8878840ad31c650c14019c2128",
        ),
        (
            TrayIconState(36, 3, 0, False, ACCENT, True),
            "13dbae8048400a12384d58b735d5c5be7abda3175a029f53889016aa23099d58",
        ),
        (
            TrayIconState(48, 12, 5, True, ACCENT),
            "864f088108ba90c97c3184c44a68722f4a5f27004bf0e3ee15b6ffbd9c747a4c",
        ),
        (
            TrayIconState(16, 2, 1, True, ACCENT, mark=Rgba(0x4C, 0xC2, 0xFF)),
            "459ae2311fe02b3a5077ae4675b83c40f2e4fe60b21baf9300df9b831b67c6eb",
        ),
    ],
)
def test_the_pixels_are_byte_identical_to_the_csharp_raster(state: TrayIconState, sha256: str) -> None:
    """SHA-256 of TrayIconRaster.Render(state).Rgba from the C# code, for the same states."""
    assert hashlib.sha256(tray_icon_raster.render(state).rgba).hexdigest() == sha256


@pytest.fixture(scope="module")
def preview() -> IconBitmap:
    return icon_preview.render()


def test_the_preview_shows_every_state_on_light_and_dark_panels(preview: IconBitmap, tmp_path: Path) -> None:
    path = icon_preview.save(tmp_path / "icons")

    assert path.is_file()
    assert path.name == icon_preview.FILE_NAME
    assert preview.pixel(preview.width - 1, 1) == Rgba(0xEE, 0xEE, 0xEE)
    assert preview.pixel(preview.width - 1, preview.height - 1) == Rgba(0x1C, 0x1C, 0x1C)


def test_the_preview_is_byte_identical_to_the_csharp_one(preview: IconBitmap) -> None:
    """SHA-256 of IconPreview.Render().Rgba from the C# code."""
    assert (
        hashlib.sha256(preview.rgba).hexdigest() == "db1bd94b8da0a83fbd12646715de759582dc5db11d7823e5565b29705a2cbab8"
    )


def test_a_state_needs_a_size() -> None:
    with pytest.raises(ValueError, match="size"):
        TrayIconState(0, 0, 0, False, ACCENT)


def test_a_partly_covered_pixel_keeps_its_colour_and_gets_partial_alpha() -> None:
    icon = tray_icon_raster.render(TrayIconState(16, 0, 0, False, ACCENT))
    edge = [icon.pixel(x, y) for x in range(16) for y in range(16) if 0 < icon.pixel(x, y).a < 255]

    assert edge
    assert all((p.r, p.g, p.b) == (255, 255, 255) for p in edge)
