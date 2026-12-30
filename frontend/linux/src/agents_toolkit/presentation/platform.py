"""What the desktop tells the shared code (UI/Common/Platform/CardDirection.cs, ThemeInfo.cs, TrayIconFormat.cs)."""

from __future__ import annotations

import enum
from dataclasses import dataclass

from agents_toolkit.design.rgba import Rgba


class CardDirection(enum.Enum):
    """Which way the card opens from the tray icon, and so the order of its sections.

    UPWARD: from a tray at the bottom of the screen: the launch line at the top, the gear at the bottom.
    DOWNWARD: from a tray at the top (GNOME's top bar): the sections in reverse order, the gear at the top.
    """

    UPWARD = "upward"
    DOWNWARD = "downward"


@dataclass(frozen=True, slots=True)
class ThemeInfo:
    """What the desktop says about its look: app light/dark, transparency, accent, panel light/dark, and whether
    animations are on (off: the tray icon stands still)."""

    light_apps: bool
    transparency: bool
    accent: Rgba | None
    light_panel: bool
    animations: bool = True


@dataclass(frozen=True, slots=True)
class TrayIconFormat:
    """The tray icon's pixels per side and whether it is a menu-bar template image (macOS only)."""

    size: int
    template: bool
