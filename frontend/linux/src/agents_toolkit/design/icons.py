"""Stroke icons on a 12×12 grid and the robot mark as drawable outlines (UI/Design/Icons.cs).

Each icon is XAML path data, as in C#; `parse(icon)` gives its outline at the grid's size and `fitted(icon, size)`
scales it into a `size` square (what Stretch.Uniform did in MAUI). The MAUI client's Glyph strokes them 1.2 wide
with round caps and joins. Arcs are already turned into cubic curves, so cairo draws every icon with move_to /
line_to / curve_to / close_path.
"""

from __future__ import annotations

from functools import lru_cache
from types import MappingProxyType
from typing import Final

from agents_toolkit.design import robot_mark
from agents_toolkit.design.outline import Outline, outline_of
from agents_toolkit.design.svg_path_data import fit_xaml, simplify_xaml
from agents_toolkit.protocol.models import LaunchAppKind, TileMode

DESIGN_SIZE: Final = 12.0
"""The grid the icons are drawn on (Glyph.DesignSize)."""

PLUS: Final = "M6,1.5 L6,10.5 M1.5,6 L10.5,6"

CHECK: Final = "M2.5,6.2 L5,8.7 L9.5,3.3"
"""A check mark (a ticked check box)."""

LIST: Final = "M1.5,3 L2,3 M4,3 L10.5,3 M1.5,6 L2,6 M4,6 L10.5,6 M1.5,9 L2,9 M4,9 L10.5,9"
"""Lines with a dot each: show the subscriptions as a list."""

TILES: Final = (
    "M1.5,1.5 L5,1.5 L5,5 L1.5,5 Z M7,1.5 L10.5,1.5 L10.5,5 L7,5 Z M1.5,7 L5,7 L5,10.5 L1.5,10.5 Z "
    "M7,7 L10.5,7 L10.5,10.5 L7,10.5 Z"
)
"""Four squares: show the subscriptions as tiles."""

SMALL_ICONS: Final = (
    "M1.5,2.5 L3.5,2.5 L3.5,4.5 L1.5,4.5 Z M5,2.5 L7,2.5 L7,4.5 L5,4.5 Z M8.5,2.5 L10.5,2.5 L10.5,4.5 L8.5,4.5 Z "
    "M1.5,7.5 L3.5,7.5 L3.5,9.5 L1.5,9.5 Z M5,7.5 L7,7.5 L7,9.5 L5,9.5 Z M8.5,7.5 L10.5,7.5 L10.5,9.5 L8.5,9.5 Z"
)
"""Two rows of small squares: show the subscriptions as icons."""

MINUS: Final = "M1.5,6 L10.5,6"

RESIZE_GRIP: Final = "M10.5,4.5 L4.5,10.5 M10.5,8 L8,10.5"
"""Two strokes across a corner: drag it to make a sheet bigger."""

WARNING: Final = "M6,1.3 L11,10.3 L1,10.3 Z M6,4.6 L6,7.1 M6,8.7 L6,8.75"
"""A triangle with an exclamation mark: something wants the user (an IDE to restart)."""

EXPAND_ALL: Final = "M3,4.5 L6,1.5 L9,4.5 M3,7.5 L6,10.5 L9,7.5"
"""Two chevrons apart (expand all)."""

COLLAPSE_ALL: Final = "M3,1.5 L6,4.5 L9,1.5 M3,10.5 L6,7.5 L9,10.5"
"""Two chevrons toward each other (collapse all)."""

CHEVRON_DOWN: Final = "M2.5,4.5 L6,8 L9.5,4.5"
CHEVRON_RIGHT: Final = "M4.5,2.5 L8,6 L4.5,9.5"
CHEVRON_LEFT: Final = "M7.5,2.5 L4,6 L7.5,9.5"
ARROW_LEFT: Final = "M10.5,6 L1.5,6 M5,2.5 L1.5,6 L5,9.5"
ARROW_RIGHT: Final = "M1.5,6 L10.5,6 M7,2.5 L10.5,6 L7,9.5"
ARROW_UP: Final = "M6,10.5 L6,1.5 M2.5,5 L6,1.5 L9.5,5"
ARROW_DOWN: Final = "M6,1.5 L6,10.5 M2.5,7 L6,10.5 L9.5,7"

CONFIG: Final = "M1.5,3.5 L10.5,3.5 M1.5,8.5 L10.5,8.5 M4,1.5 L4,5.5 M8,6.5 L8,10.5"
"""Two sliders (a launch configuration)."""

COPY: Final = "M4,4 L10.5,4 L10.5,10.5 L4,10.5 Z M1.5,8 L1.5,1.5 L8,1.5"
"""Two overlapping sheets (copy)."""

DELETE: Final = "M1.5,3 L10.5,3 M4.5,3 L4.5,1.5 L7.5,1.5 L7.5,3 M2.5,3 L3,10.5 L9,10.5 L9.5,3 M5,5 L5,8.5 M7,5 L7,8.5"

WINDOW: Final = "M1.5,2 L10.5,2 L10.5,10 L1.5,10 Z M1.5,4.5 L10.5,4.5"
FOLDER: Final = "M1,2.5 L4.5,2.5 L5.5,3.8 L11,3.8 L11,10 L1,10 Z"
STOP: Final = "M3,3 L9,3 L9,9 L3,9 Z"

RESUME: Final = "M3.5,2 L10,6 L3.5,10 Z"
"""A play triangle: resume a finished session."""

RESUME_BAR: Final = "M2.5,2.5 L2.5,9.5 M5,2 L10.5,6 L5,10 Z"
"""A bar and a play triangle: carry on with a finished session (the card's Recent rows)."""

HISTORY: Final = "M1.5,6 A4.5,4.5 0 1 1 10.5,6 A4.5,4.5 0 1 1 1.5,6 Z M6,3.5 L6,6.2 L7.8,7.4"
SEARCH: Final = "M1.5,5 A3.5,3.5 0 1 1 8.5,5 A3.5,3.5 0 1 1 1.5,5 Z M7.6,7.6 L10.5,10.5"
CLOSE: Final = "M2.5,2.5 L9.5,9.5 M9.5,2.5 L2.5,9.5"
PIN: Final = "M4,1.5 L8,1.5 M5,1.5 L5,5 L3,7 L9,7 L7,5 L7,1.5 M6,7 L6,10.5"
EYE_OFF: Final = (
    "M1,6 A6,6 0 0 1 11,6 A6,6 0 0 1 1,6 Z M4.6,6 A1.4,1.4 0 1 1 7.4,6 A1.4,1.4 0 1 1 4.6,6 Z M2,10.5 L10,1.5"
)
"""An eye struck through: hide (a folder of "New agent in")."""

REFRESH: Final = "M10.5,6 A4.5,4.5 0 1 1 9.18,2.82 M9.18,0.6 L9.18,2.82 L6.96,2.82"
"""A circular arrow (scan again). The arc ends exactly on its circle, so its curves close up."""

RENAME: Final = "M8,1.5 L10.5,4 L4,10.5 L1.5,10.5 L1.5,8 Z M6.75,2.75 L9.25,5.25"
"""A pencil (rename)."""

AGENT: Final = "M2.5,4 L9.5,4 L9.5,10 L2.5,10 Z M6,4 L6,2 M4.5,6.5 L4.7,6.5 M7.3,6.5 L7.5,6.5 M4.5,8.3 L7.5,8.3"
"""A robot face (the settings' agents page)."""

TERMINAL: Final = "M1.5,2 L10.5,2 L10.5,10 L1.5,10 Z M3.5,4.75 L5.25,6.25 L3.5,7.75 M6.5,7.75 L8.5,7.75"
"""A console window with a prompt."""

CODE: Final = "M4,3 L1.5,6 L4,9 M8,3 L10.5,6 L8,9 M6.8,2 L5.2,10"
"""Code brackets and a slash: a VS Code build without an icon of its own."""

IDE: Final = "M1.5,1.5 L10.5,1.5 L10.5,10.5 L1.5,10.5 Z M3.5,8.5 L7,8.5"
"""A square with a bar at its foot: a JetBrains IDE without an icon of its own."""

KEYBOARD: Final = "M1,3 L11,3 L11,9 L1,9 Z M3,5 L3.2,5 M5,5 L5.2,5 M7,5 L7.2,5 M9,5 L9.2,5 M3.5,7 L8.5,7"
"""A keyboard: keys and a space bar."""

SETTINGS: Final = (
    "M4.97,0.70 L7.03,0.70 L7.13,2.06 L7.99,2.41 L9.02,1.52 L10.48,2.98 L9.59,4.01 L9.94,4.87 L11.30,4.97 L11.30,7.03 "
    "L9.94,7.13 L9.59,7.99 L10.48,9.02 L9.02,10.48 L7.99,9.59 L7.13,9.94 L7.03,11.30 L4.97,11.30 L4.87,9.94 L4.01,9.59 "
    "L2.98,10.48 L1.52,9.02 L2.41,7.99 L2.06,7.13 L0.70,7.03 L0.70,4.97 L2.06,4.87 L2.41,4.01 L1.52,2.98 L2.98,1.52 "
    "L4.01,2.41 L4.87,2.06 Z M4.3,6 A1.7,1.7 0 1 1 7.7,6 A1.7,1.7 0 1 1 4.3,6 Z"
)
"""A cog with eight teeth around a ring (settings)."""

PENDING: Final = (
    "M6,3.5 L6.8,3.6 L7.5,4 L8,4.5 L8.4,5.2 L8.5,6 L8.4,6.8 L8,7.5 L7.5,8 L6.8,8.4 "
    "L6,8.5 L5.2,8.4 L4.5,8 L4,7.5 L3.6,6.8 L3.5,6 L3.6,5.2 L4,4.5 L4.5,4 L5.2,3.6 Z"
)
"""A small open circle: a step that has not started."""

SERVER: Final = (
    "M1.5,1.5 L10.5,1.5 L10.5,5.25 L1.5,5.25 Z M1.5,6.75 L10.5,6.75 L10.5,10.5 L1.5,10.5 Z M3.5,3.4 L3.6,3.4 "
    "M3.5,8.6 L3.6,8.6"
)
"""Two stacked units with a light each: a server (a machine other than this computer)."""

DETACHED: Final = "M1.5,10.5 L4.5,7.5 M7.5,4.5 L10.5,1.5 M3.5,4.5 L5.5,6.5 M6.5,5.5 L8.5,7.5"
"""A cord pulled apart: a server's session that no terminal here shows."""

ALL: Final = MappingProxyType(
    {
        "Plus": PLUS,
        "Check": CHECK,
        "List": LIST,
        "Tiles": TILES,
        "SmallIcons": SMALL_ICONS,
        "Minus": MINUS,
        "Warning": WARNING,
        "ExpandAll": EXPAND_ALL,
        "CollapseAll": COLLAPSE_ALL,
        "ChevronDown": CHEVRON_DOWN,
        "ChevronRight": CHEVRON_RIGHT,
        "ChevronLeft": CHEVRON_LEFT,
        "ArrowLeft": ARROW_LEFT,
        "ArrowRight": ARROW_RIGHT,
        "ArrowUp": ARROW_UP,
        "ArrowDown": ARROW_DOWN,
        "Config": CONFIG,
        "Copy": COPY,
        "Delete": DELETE,
        "Window": WINDOW,
        "Folder": FOLDER,
        "Stop": STOP,
        "Resume": RESUME,
        "ResumeBar": RESUME_BAR,
        "History": HISTORY,
        "Search": SEARCH,
        "Close": CLOSE,
        "Pin": PIN,
        "Refresh": REFRESH,
        "Rename": RENAME,
        "Agent": AGENT,
        "Terminal": TERMINAL,
        "Code": CODE,
        "Ide": IDE,
        "Keyboard": KEYBOARD,
        "Settings": SETTINGS,
        "Pending": PENDING,
        "Server": SERVER,
        "Detached": DETACHED,
    }
)
"""Every stroke icon by its C# name."""


def for_view(view: TileMode) -> str:
    """The icon of a subscription view (the view button shows the current one)."""
    match view:
        case TileMode.TWO_ROWS:
            return SMALL_ICONS
        case TileMode.LIST:
            return LIST
        case _:
            return TILES


@lru_cache(maxsize=256)
def parse(data: str) -> Outline:
    """Path data as an outline at its own coordinates, its arcs turned into cubic curves first."""
    return outline_of(simplify_xaml(data))


@lru_cache(maxsize=256)
def fitted(data: str, size: float) -> Outline:
    """The outline scaled uniformly into a `size` square and centred (`svg_path_data.fit_xaml`)."""
    return outline_of(fit_xaml(data, size))


def mark(size: float) -> Outline:
    """The robot head, so the card and the tray icon draw the same shape; non-zero fill."""
    return fitted(robot_mark.PATH_DATA, size)


def for_launch_app(kind: LaunchAppKind) -> str:
    """The glyph of a launch method's kind, when the app has no icon a client can read."""
    match kind:
        case LaunchAppKind.VS_CODE:
            return CODE
        case LaunchAppKind.JET_BRAINS:
            return IDE
        case LaunchAppKind.NEOVIM:
            return CODE
        case _:
            return TERMINAL
