"""The client's start: the single instance, the display backend, the GTK application (App.Linux/Program.cs).

Everything that decides whether this process becomes the tray app runs before GTK opens its display; GNOME on Wayland
gets GTK's X11 backend (XWayland), where the card can ask for its place under the tray icon.
"""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Sequence

from agents_toolkit import logs
from agents_toolkit.paths import AppPaths
from agents_toolkit.platform import display_backend
from agents_toolkit.protocol.connector import keep_from_backend
from agents_toolkit.startup import APPLICATION_ID, StartupOptions, prepare

_log = logging.getLogger(__name__)


def _require_gi() -> None:
    import gi  # noqa: PLC0415

    gi.require_version("Gtk", "4.0")
    gi.require_version("Gdk", "4.0")
    gi.require_version("Adw", "1")


def main(args: Sequence[str]) -> int:
    options = StartupOptions.parse(args)
    paths = AppPaths.default()
    handler = logs.configure(paths.log_dir)
    try:
        if options.icon_folder is not None:
            from agents_toolkit.design import icon_preview  # noqa: PLC0415

            icon_preview.save(options.icon_folder)
            return 0
        go_on, instance = prepare(options, paths)
        if not go_on:
            return 0
        _require_gi()
        # Before GTK opens its display, and before anything imports Gtk.
        display_backend.choose()
        if display_backend.choose_renderer():
            keep_from_backend(display_backend.RENDERER_VARIABLE)
        from gi.events import GLibEventLoopPolicy  # noqa: PLC0415
        from gi.repository import GLib  # noqa: PLC0415

        # GLib names the program from argv[0] otherwise (python3): WM_CLASS must be the desktop entry's StartupWMClass.
        GLib.set_prgname(APPLICATION_ID)
        # Deprecated in Python 3.14 (removal planned for 3.16); PyGObject runs asyncio on GLib only through it so far.
        asyncio.set_event_loop_policy(GLibEventLoopPolicy())  # pyright: ignore[reportDeprecated]
        from agents_toolkit.ui.application import TrayApplication  # noqa: PLC0415

        application = TrayApplication(options, paths, instance)
        return application.run([])
    except Exception:
        _log.exception("the app failed")
        raise
    finally:
        handler.close()
