"""What the desktop says about its look (App.Linux/Shell/LinuxShell.cs: ReadTheme), through libadwaita.

Light or dark from Adw.StyleManager (the desktop's colour scheme), the system accent where libadwaita reports one
(1.6+), no transparency (GTK draws the card opaque), the panel's colour by desktop (placement.panel_is_light), the
desktop's animations from Gtk.Settings (GNOME: Accessibility › Reduce Animation).
"""

from __future__ import annotations

import os
from collections.abc import Callable

from gi.repository import Adw, Gtk

from agents_toolkit.design.rgba import Rgba
from agents_toolkit.platform.placement import panel_is_light
from agents_toolkit.presentation.platform import ThemeInfo


def _accent(manager: Adw.StyleManager) -> Rgba | None:
    get_accent = getattr(manager, "get_accent_color_rgba", None)
    if get_accent is None or not manager.get_system_supports_accent_colors():
        return None
    color = get_accent()
    return Rgba(round(color.red * 255), round(color.green * 255), round(color.blue * 255))


def read_theme() -> ThemeInfo:
    manager = Adw.StyleManager.get_default()
    light = not manager.get_dark()
    return ThemeInfo(
        light_apps=light,
        transparency=False,
        accent=_accent(manager),
        light_panel=panel_is_light(os.environ.get("XDG_CURRENT_DESKTOP"), light),
        animations=_animations(),
    )


def _animations() -> bool:
    settings = Gtk.Settings.get_default()
    return settings is None or bool(settings.get_property("gtk-enable-animations"))


def watch_theme(changed: Callable[[], None]) -> None:
    """Calls `changed` when the desktop switches between light and dark, changes its accent or turns its animations on
    or off."""
    manager = Adw.StyleManager.get_default()
    manager.connect("notify::dark", lambda *_: changed())
    if hasattr(manager, "get_accent_color_rgba"):
        manager.connect("notify::accent-color-rgba", lambda *_: changed())
    settings = Gtk.Settings.get_default()
    if settings is not None:
        settings.connect("notify::gtk-enable-animations", lambda *_: changed())
