"""A panel window: the history or the settings in a window of their own (App.Linux/Panels/PanelWindows.cs,
PanelFrameStyle.cs).

libadwaita's frame: a header bar in the page's colour, rounded corners, a close button; GNOME centres a new window.
Esc raises `dismissed` (the controller backs out of a menu or an editor first, then closes the window).
"""

from __future__ import annotations

from gi.repository import Adw, Gdk, Gtk

from agents_toolkit.events import Signal

_MIN_WIDTH = 860
_MIN_HEIGHT = 560


class PanelWindow(Adw.Window):
    def __init__(
        self, application: Gtk.Application, title: str, name: str, size: tuple[int, int], content: Gtk.Widget
    ) -> None:
        super().__init__(application=application, title=title)
        self.set_name(name)
        self.add_css_class("at-panel")
        width, height = size
        self.set_default_size(width, height)
        # As small as a small screen needs: a window bigger than the screen would hide its buttons.
        self.set_size_request(min(width, _MIN_WIDTH), min(height, _MIN_HEIGHT))
        toolbar = Adw.ToolbarView()
        header = Adw.HeaderBar()
        self._title = Adw.WindowTitle(title=title)
        header.set_title_widget(self._title)
        toolbar.add_top_bar(header)
        toolbar.set_content(content)
        self.set_content(toolbar)
        self.dismissed = Signal()
        keys = Gtk.EventControllerKey()
        keys.connect("key-pressed", self._on_key)
        self.add_controller(keys)

    def rename(self, title: str) -> None:
        """A language change renames the open windows."""
        self.set_title(title)
        self._title.set_title(title)

    def _on_key(self, _controller: Gtk.EventControllerKey, keyval: int, _code: int, _state: Gdk.ModifierType) -> bool:
        if keyval != Gdk.KEY_Escape:
            return False
        self.dismissed.emit()
        return True
