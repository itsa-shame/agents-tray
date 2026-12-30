"""A launch method's icon (UI/Common/Controls/AppIcon.cs, Platform/Shell/AppIcons.cs).

The app's own icon as the system has it: an image file the backend named (a JetBrains IDE's SVG, a desktop entry's
icon path) or a name in the icon theme (the desktop entry's Icon=); the kind's glyph when there is none. A file's
texture is read once and kept.
"""

from __future__ import annotations

import logging
import os

from gi.repository import Gdk, GLib, Gtk

from agents_toolkit.design import icons
from agents_toolkit.protocol.models import LaunchApp
from agents_toolkit.ui.automation import tag_state
from agents_toolkit.ui.controls import Glyph

_log = logging.getLogger(__name__)

_textures: dict[str, Gdk.Texture | None] = {}


def _texture(path: str) -> Gdk.Texture | None:
    """The image at `path`, read once; None when it cannot be read."""
    if path not in _textures:
        try:
            _textures[path] = Gdk.Texture.new_from_filename(path)
        except GLib.Error as error:
            _log.info("launch: no icon in %s: %s", path, error.message)
            _textures[path] = None
    return _textures[path]


class AppIcon(Gtk.Box):
    """`size` square: the app's icon, else its kind's glyph; nothing while there is no app."""

    def __init__(self, size: int, name: str | None = None) -> None:
        super().__init__()
        self._size = size
        self._app: LaunchApp | None = None
        self._image = Gtk.Image()
        self._image.set_pixel_size(size)
        self._glyph = Glyph("", size)
        self.append(self._image)
        self.append(self._glyph)
        self.set_can_target(False)
        self.set_valign(Gtk.Align.CENTER)
        if name is not None:
            self.set_name(name)
        tag_state(self, lambda: {"app": self._app.id if self._app is not None else None})
        self.show_app(None)

    def show_app(self, app: LaunchApp | None) -> None:
        self._app = app
        self.set_visible(app is not None)
        if app is None:
            return
        icon = app.icon
        if icon and os.path.isabs(icon):
            texture = _texture(icon) if os.path.isfile(icon) else None
            if texture is not None:
                self._image.set_from_paintable(texture)
                self._show_image(True)
                return
        elif icon and Gtk.IconTheme.get_for_display(self.get_display()).has_icon(icon):
            self._image.set_from_icon_name(icon)
            self._show_image(True)
            return
        self._glyph.set_icon(icons.for_launch_app(app.kind))
        self._show_image(False)

    def _show_image(self, image: bool) -> None:
        self._image.set_visible(image)
        self._glyph.set_visible(not image)
