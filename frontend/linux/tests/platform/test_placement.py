"""The cases of App.Linux.Tests/Card/LinuxPlacementTests.cs and Tray/LinuxPanelsTests.cs."""

from __future__ import annotations

import pytest

from agents_toolkit.platform.placement import PixelRect, Point, direction, panel_is_light, prefers_x11, top_left
from agents_toolkit.presentation.platform import CardDirection

GAP = 8.0
MARGIN = 8.0
# A 1920×1080 screen with GNOME's top bar (32 px) and Ubuntu's dock on the left (66 px).
WORK_AREA = PixelRect(66, 32, 1854, 1048)


@pytest.mark.parametrize(
    ("desktop", "session", "display", "backend"),
    [
        ("ubuntu:GNOME", "wayland", ":0", None),
        ("GNOME", "wayland", ":1", ""),
        ("gnome-classic:GNOME", "wayland", ":0", None),
    ],
)
def test_gnome_on_wayland_with_xwayland_runs_on_x11(
    desktop: str, session: str, display: str, backend: str | None
) -> None:
    assert prefers_x11(desktop, session, display, backend)


@pytest.mark.parametrize(
    ("desktop", "session", "display", "backend"),
    [
        ("ubuntu:GNOME", "wayland", None, None),
        ("ubuntu:GNOME", "wayland", "", None),
        ("ubuntu:GNOME", "wayland", ":0", "wayland"),
        ("ubuntu:GNOME", "x11", ":0", None),
        ("Hyprland", "wayland", ":0", None),
        ("KDE", "wayland", ":0", None),
        (None, None, None, None),
    ],
)
def test_elsewhere_gtk_picks_its_backend_itself(
    desktop: str | None, session: str | None, display: str | None, backend: str | None
) -> None:
    assert not prefers_x11(desktop, session, display, backend)


def test_the_card_goes_under_the_icon_below_a_top_panel() -> None:
    assert top_left(WORK_AREA, (1712, 16), 380, 570, GAP, MARGIN) == (1712 - 190, 32 + GAP)


def test_near_the_screen_edge_the_card_stays_inside_the_work_area() -> None:
    assert top_left(WORK_AREA, (1900, 16), 380, 570, GAP, MARGIN)[0] == 1920 - MARGIN - 380


def test_above_a_bottom_panel_the_card_ends_above_it() -> None:
    assert top_left(PixelRect(0, 0, 1920, 1040), (300, 1060), 380, 570, GAP, MARGIN) == (300 - 190, 1040 - GAP - 570)


@pytest.mark.parametrize("click", [None, (0.0, 0.0)])
def test_without_a_click_the_card_goes_to_the_top_right_corner(click: Point | None) -> None:
    assert top_left(WORK_AREA, click, 380, 570, GAP, MARGIN) == (1920 - MARGIN - 380, 32 + GAP)


def test_the_card_opens_downward_under_a_top_panel_and_upward_above_a_bottom_one() -> None:
    assert direction(WORK_AREA, (1712, 16)) is CardDirection.DOWNWARD
    assert direction(PixelRect(0, 0, 1920, 1040), (300, 1060)) is CardDirection.UPWARD


@pytest.mark.parametrize("click", [None, (0.0, 0.0)])
def test_without_a_click_the_card_opens_downward(click: Point | None) -> None:
    assert direction(WORK_AREA, click) is CardDirection.DOWNWARD


def test_without_a_work_area_the_card_opens_downward() -> None:
    assert direction(None, (300, 1060)) is CardDirection.DOWNWARD


@pytest.mark.parametrize("click_y", [16.0, 1060.0])
def test_the_direction_matches_the_side_the_card_is_placed_on(click_y: float) -> None:
    area = PixelRect(0, 32, 1920, 1008)
    _, y = top_left(area, (300, click_y), 380, 570, GAP, MARGIN)

    expected = 32 + GAP if direction(area, (300, click_y)) is CardDirection.DOWNWARD else 1040 - GAP - 570
    assert y == expected


def test_a_card_taller_than_the_work_area_starts_at_its_top() -> None:
    assert top_left(PixelRect(0, 0, 1920, 1040), (300, 1060), 380, 2000, GAP, MARGIN)[1] == MARGIN


@pytest.mark.parametrize("desktop", ["GNOME", "ubuntu:GNOME", "GNOME-Classic:GNOME", "gnome", "Unity"])
def test_gnome_shell_top_bar_is_dark_whatever_the_app_theme(desktop: str) -> None:
    assert not panel_is_light(desktop, True)
    assert not panel_is_light(desktop, False)


@pytest.mark.parametrize(
    ("desktop", "light_apps"),
    [("KDE", True), ("KDE", False), ("Hyprland", True), ("Hyprland", False), ("sway", True), ("", True), (None, False)],
)
def test_other_panels_follow_the_app_theme(desktop: str | None, light_apps: bool) -> None:
    assert panel_is_light(desktop, light_apps) == light_apps
