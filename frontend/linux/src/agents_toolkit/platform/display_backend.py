"""Choosing GTK's display backend before GTK starts (App.Linux/Interop/X11Windows.cs: UseX11Backend).

Only Gdk is imported here: PyGObject initializes GTK when `Gtk` is imported, and the choice must come before that.
"""

from __future__ import annotations

import os

from agents_toolkit.platform.placement import prefers_x11

RENDERER_VARIABLE = "GSK_RENDERER"


def choose_renderer() -> bool:
    """GTK's cairo renderer unless the user chose one: a tray card needs no GPU, and the GL / Vulkan renderers' driver
    memory roughly doubled the client's (measured on GNOME: 172 MB PSS with the GPU renderer, 91 MB with cairo).
    True when this process set it; then it must not reach the processes it starts."""
    if os.environ.get(RENDERER_VARIABLE):
        return False
    os.environ[RENDERER_VARIABLE] = "cairo"
    return True


def choose() -> bool:
    """GNOME on Wayland: GTK's X11 backend (XWayland), where the card can ask for its place; True when chosen."""
    env = os.environ
    if not prefers_x11(
        env.get("XDG_CURRENT_DESKTOP"), env.get("XDG_SESSION_TYPE"), env.get("DISPLAY"), env.get("GDK_BACKEND")
    ):
        return False
    import gi  # noqa: PLC0415

    gi.require_version("Gdk", "4.0")
    from gi.repository import Gdk  # noqa: PLC0415

    Gdk.set_allowed_backends("x11")
    return True
