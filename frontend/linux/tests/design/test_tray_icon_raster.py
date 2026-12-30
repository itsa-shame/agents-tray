from __future__ import annotations

import hashlib
from pathlib import Path

import pytest

from agents_toolkit.design import icon_preview, robot_mark, tray_animation, tray_icon_raster
from agents_toolkit.design.icon_bitmap import IconBitmap
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.tray_icon_state import TrayIconState

ACCENT = Rgba(0x00, 0x5F, 0xB8)


def _ink_in_disc(icon: IconBitmap, center: float, radius: float) -> int:
    return sum(
        1
        for x in range(icon.width)
        for y in range(icon.height)
        if (x + 0.5 - center) ** 2 + (y + 0.5 - (icon.width - center)) ** 2 <= radius * radius
        and icon.pixel(x, y).a > 128
    )


def test_the_mark_has_a_face_cut_out_of_a_solid_head_and_antenna_balls() -> None:
    assert robot_mark.contains(8, 14.2)  # head, below the mouth
    assert not robot_mark.contains(5.5, 9.8)  # left eye
    assert not robot_mark.contains(10.5, 9.8)  # right eye
    assert not robot_mark.contains(8, 12.9)  # mouth
    assert robot_mark.contains(8, 9.8)  # between the eyes
    assert robot_mark.contains(2.8, 2.4)  # left ball
    assert robot_mark.contains(4.2, 5.5)  # left stem
    assert not robot_mark.contains(8, 4)  # between the antennas
    assert not robot_mark.contains(0.5, 15.5)  # outside the rounded corner
    assert robot_mark.PATH_DATA.startswith("F1 ")


def test_without_sessions_the_icon_is_the_mark_in_the_panel_contrast_colour() -> None:
    dark = tray_icon_raster.render(TrayIconState(32, 0, 0, False, ACCENT))
    light = tray_icon_raster.render(TrayIconState(32, 0, 0, True, ACCENT))

    assert dark.pixel(16, 28) == Rgba(255, 255, 255)
    assert light.pixel(16, 28) == Rgba(0x1B, 0x1B, 0x1B)
    assert dark.pixel(11, 19).a == 0  # the left eye stays a hole
    assert dark.pixel(16, 8).a == 0
    assert dark.pixel(26, 4).a == 255  # the right ball


def test_a_window_icon_draws_the_mark_in_its_own_colour() -> None:
    mark = Rgba(0x4C, 0xC2, 0xFF)

    icon = tray_icon_raster.render(TrayIconState(32, 0, 0, True, ACCENT, mark=mark))

    assert icon.pixel(16, 28) == mark
    assert icon.pixel(11, 19).a == 0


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
            "145f7d07021a189e1173835f51d66a582f5207e21907982bc93d90272f26ac92",
        ),
        (
            TrayIconState(16, 3, 1, True, ACCENT),
            "a1c0503825b7fd816d05496dee69183790c74f88efc301e0b19d5da33f6cbe38",
        ),
        (
            TrayIconState(22, 1, 1, False, ACCENT),
            "09c42aadcb1abe26bc52f72c29865d604a2c84d9372a0a46beb40fd42a683704",
        ),
        (
            TrayIconState(24, 12, 0, True, ACCENT),
            "bf098173f7253f046c59a152f3291508ad7d45347a7fe7808842135dcf49c3d5",
        ),
        (
            TrayIconState(32, 3, 1, False, ACCENT),
            "33317143078d38238de26900d06d85b213cee8b930eb3d8050ebf864c7270143",
        ),
        (
            TrayIconState(32, 7, 2, True, ACCENT, True),
            "fcc95fae17f09969c3985c0f5e2aeb8298fbb85ca114c88b2ab13b6460d43e38",
        ),
        (
            TrayIconState(36, 3, 0, False, ACCENT, True),
            "7629d010d7aa01526a12110ae17a29aadfc24e1f721c83d4e4cce651be0e92b3",
        ),
        (
            TrayIconState(48, 12, 5, True, ACCENT),
            "6a1d96de7d1eafa5f1ed9974b436b4f7f1275d6ec0538cae1893613f1bc99cc7",
        ),
        (
            TrayIconState(16, 2, 1, True, ACCENT, mark=Rgba(0x4C, 0xC2, 0xFF)),
            "7a10744939aa6b09d35284d4fe78330a2da6aa4ceee7e4a707f5ab51d9cecd0c",
        ),
        (
            tray_animation.at(TrayIconState(16, 3, 0, False, ACCENT), 0),
            "120ae81cb687a61fadfe38fd9ced26720fd55e5647a8426f693838deb15eff15",
        ),
        (
            tray_animation.at(TrayIconState(24, 3, 1, True, ACCENT), 8),
            "30762a21a1b455341a835cd83c54d188d714c13368ca5fdc527dc81accdd7ee8",
        ),
        (
            tray_animation.at(TrayIconState(32, 3, 1, False, ACCENT), 9),
            "1dba529afa0025eb73bba87296556f2e9d37321c7aff3d64132cc17e3ed6e230",
        ),
        (
            tray_animation.at(TrayIconState(32, 3, 1, True, ACCENT, waiting=1), 4),
            "754dc50ee090ca474be6f9a8d22592a9ac114937fcde230b431182b7f758ef5a",
        ),
        (
            tray_animation.at(TrayIconState(20, 2, 0, False, ACCENT, finished=1), 0),
            "992b28e332206618ceeff6fc144aa6172181845040137d4fafbf8fdd63091fc8",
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
        hashlib.sha256(preview.rgba).hexdigest() == "5b278e5a4473eac270286f1fd9ed050d761f5dee127a37ea7b87915b0804cccf"
    )


def test_a_state_needs_a_size() -> None:
    with pytest.raises(ValueError, match="size"):
        TrayIconState(0, 0, 0, False, ACCENT)


def test_a_partly_covered_pixel_keeps_its_colour_and_gets_partial_alpha() -> None:
    icon = tray_icon_raster.render(TrayIconState(16, 0, 0, False, ACCENT))
    edge = [icon.pixel(x, y) for x in range(16) for y in range(16) if 0 < icon.pixel(x, y).a < 255]

    assert edge
    assert all((p.r, p.g, p.b) == (255, 255, 255) for p in edge)
