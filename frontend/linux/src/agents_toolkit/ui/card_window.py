"""The card as an undecorated GTK window (App.Linux/Card/CardWindow.cs, UI/Common/Shell/TrayController.Sizing.cs).

On X11 (GNOME runs the app on XWayland, placement.prefers_x11) the card asks for its place under the clicked tray icon;
on Wayland the compositor places windows, so the card goes where it puts a new window (a Hyprland rule floats it next
to the bar). Its height is what its content wants at the card's width, within the work area: GTK measures the content
itself, so the MAUI head's surface layout and height correction have no counterpart here.
"""

from __future__ import annotations

import logging

from gi.repository import Adw, Gdk, Gtk

from agents_toolkit.platform import x11
from agents_toolkit.platform.placement import CARD_GAP, CARD_MARGIN, Point, direction, top_left
from agents_toolkit.presentation.platform import CardDirection

_log = logging.getLogger(__name__)

CARD_WIDTH = 380
MIN_CARD_HEIGHT = 160
_MANAGE_WAIT = 0.2
"""How long a show may wait for Mutter to take the card on (x11.wait_until_managed)."""
_FALLBACK_SCREEN_ROOM = 96
_FALLBACK_MAX_HEIGHT = 900


class CardWindow(Adw.Window):
    def __init__(self, application: Gtk.Application, title: str) -> None:
        super().__init__(application=application, title=title)
        self.set_decorated(False)
        self.set_resizable(False)
        self.add_css_class("at-transparent")
        self.set_name("card")
        self._last_click: Point | None = None
        """The last click on the tray icon the panel reported; the icon stays put, so later shows use it too."""

    def remember_click(self, x: int, y: int) -> None:
        if x != 0 or y != 0:
            self._last_click = (float(x), float(y))

    def _is_x11(self) -> bool:
        return x11.is_x11(self.get_display())

    def max_height(self) -> float:
        """The tallest card that fits next to the tray."""
        if self._is_x11():
            self.realize()
            area = x11.work_area(self, self._last_click)
            if area is not None:
                return area.height - CARD_GAP - CARD_MARGIN
        monitors = self.get_display().get_monitors()
        monitor = monitors.get_item(0) if monitors.get_n_items() else None
        if isinstance(monitor, Gdk.Monitor):
            return monitor.get_geometry().height - _FALLBACK_SCREEN_ROOM
        return _FALLBACK_MAX_HEIGHT

    def direction(self) -> CardDirection:
        """X11: the side the card is placed on (the clicked icon's half of the work area); else downward."""
        if not self._is_x11():
            return CardDirection.DOWNWARD
        self.realize()
        return direction(x11.work_area(self, self._last_click), self._last_click)

    def card_size(self) -> tuple[int, int]:
        """The card's size: its content's natural height at CARD_WIDTH, within MIN_CARD_HEIGHT and the work area."""
        child = self.get_content()
        natural = MIN_CARD_HEIGHT
        if child is not None:
            _minimum, natural, _, _ = child.measure(Gtk.Orientation.VERTICAL, CARD_WIDTH)
        high = max(MIN_CARD_HEIGHT, int(self.max_height()))
        return CARD_WIDTH, max(MIN_CARD_HEIGHT, min(natural, high))

    def show_card(self, activation_token: str | None) -> None:
        """Sizes the card and shows it; the panel's activation token lets the compositor give it the focus."""
        width, height = self.card_size()
        self.set_default_size(width, height)
        if activation_token:
            self.set_startup_id(activation_token)
        if not self._is_x11():
            self.present()
            return
        self.realize()
        x11.keep_out_of_switchers(self)
        self._place(width, height, log=True)
        self.present()
        # Mutter may have centred it after all (GTK's idle rewrites the hints right after the map): move it again once
        # Mutter has it, before GTK draws its first frame.
        managed, waited = x11.wait_until_managed(self, _MANAGE_WAIT)
        self._place(width, height, log=False)
        if not managed:
            _log.info("card: the window manager had not taken the card on after %.0f ms", waited * 1000)

    def resize_card(self) -> None:
        width, height = self.card_size()
        self.set_default_size(width, height)
        # Above a bottom panel the card's top moves with its height.
        if self.get_visible() and self._is_x11():
            self._place(width, height, log=False)

    def hide_card(self) -> None:
        self.set_visible(False)

    def _place(self, width: float, height: float, log: bool) -> None:
        area = x11.work_area(self, self._last_click)
        if area is None:
            return
        x, y = top_left(area, self._last_click, width, height, CARD_GAP, CARD_MARGIN)
        x11.place(self, x, y)
        if log:
            click = f"{self._last_click[0]:.0f},{self._last_click[1]:.0f}" if self._last_click else "unknown"
            _log.info(
                "card: placed at %.0f,%.0f (X11), work area %.0f,%.0f %.0fx%.0f, click %s",
                x, y, area.x, area.y, area.width, area.height, click,
            )  # fmt: skip
