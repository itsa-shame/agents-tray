"""Where the Linux card goes (App.Linux/Card/LinuxPlacement.cs, Tray/LinuxPanels.cs).

Wayland gives an app no say in where its window appears, and GNOME has no layer-shell, so on GNOME the app runs on X11
(XWayland), where a window can ask for its position and Mutter honours it. Plain Python: no gi.
"""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.presentation.platform import CardDirection

CARD_GAP = 8.0
"""Between the panel and the card (logical pixels)."""
CARD_MARGIN = 8.0
"""The least distance to the work area's edges."""

_ALWAYS_DARK_PANELS = ("gnome", "unity")


@dataclass(frozen=True, slots=True)
class PixelRect:
    x: float
    y: float
    width: float
    height: float

    @property
    def right(self) -> float:
        return self.x + self.width

    @property
    def bottom(self) -> float:
        return self.y + self.height

    def contains(self, px: float, py: float) -> bool:
        return self.x <= px < self.right and self.y <= py < self.bottom


type Point = tuple[float, float]


def _desktops(current_desktop: str | None) -> list[str]:
    return [part.strip() for part in (current_desktop or "").split(":") if part.strip()]


def prefers_x11(
    current_desktop: str | None, session_type: str | None, display: str | None, gdk_backend: str | None
) -> bool:
    """Whether GTK should use its X11 backend: a GNOME Wayland session with XWayland, unless GDK_BACKEND chose one.

    Hyprland places the card by its window rules (README); other desktops keep GTK's own choice.
    """
    return (
        (session_type or "").lower() == "wayland"
        and bool(display)
        and not gdk_backend
        and any(desktop.lower() == "gnome" for desktop in _desktops(current_desktop))
    )


def _known(click: Point | None) -> Point | None:
    """The click, unless the panel left it out or sent (0, 0) for "unknown"."""
    return click if click is not None and (click[0] != 0 or click[1] != 0) else None


def direction(work_area: PixelRect | None, click: Point | None) -> CardDirection:
    """Upward from a click in the lower half of the work area (a bottom panel), else downward.

    Without a click or a work area (Wayland: the compositor places the card) it opens downward, from the top panel
    where GNOME keeps its tray.
    """
    at = _known(click)
    if work_area is not None and at is not None and at[1] >= work_area.y + work_area.height / 2:
        return CardDirection.UPWARD
    return CardDirection.DOWNWARD


def top_left(
    work_area: PixelRect, click: Point | None, width: float, height: float, gap: float, margin: float
) -> Point:
    """The card's top-left corner: centred under the clicked icon, `gap` below a top panel (above a bottom one), and at
    least `margin` inside the work area. Without a click it goes to the top right, where GNOME keeps its tray."""
    at = _known(click)
    anchor = at[0] if at is not None else work_area.right - margin - width / 2
    x = max(work_area.x + margin, min(anchor - width / 2, work_area.right - margin - width))
    y = work_area.y + gap if direction(work_area, click) is CardDirection.DOWNWARD else work_area.bottom - gap - height
    return x, max(work_area.y + margin, y)


def panel_is_light(current_desktop: str | None, light_apps: bool) -> bool:
    """Whether the panel hosting the tray icon is light, so the icon's mark is drawn dark.

    No API reports a panel's colour, so it goes by the desktop: GNOME Shell's top bar (also Ubuntu's and Unity's) is
    dark in the light and the dark style alike; KDE Plasma's panel follows the colour scheme like the apps; elsewhere
    (Waybar and other bars) the app theme is the best guess.
    """
    dark_bar = any(desktop.lower() in _ALWAYS_DARK_PANELS for desktop in _desktops(current_desktop))
    return not dark_bar and light_apps
