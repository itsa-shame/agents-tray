"""Everything that differs on a Linux desktop (App.Linux/Shell/LinuxShell.cs; UI/Common/Platform/IPlatformShell.cs).

A StatusNotifierItem tray icon with a DBusMenu, the card as an undecorated window placed under the clicked icon where
the display allows it, the panel windows (history, settings), the theme from libadwaita, focusing a session's terminal
under Hyprland, the folder picker. Everything runs on the main loop.
"""

from __future__ import annotations

import asyncio
import contextlib
import logging
import os
from collections.abc import Sequence
from pathlib import Path
from typing import Protocol

from gi.repository import Gio, GLib, Gtk

from agents_toolkit.design.icon_bitmap import IconBitmap
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.events import Event, Signal
from agents_toolkit.platform import focus, theme
from agents_toolkit.presentation.menu import MenuEntry
from agents_toolkit.presentation.platform import ThemeInfo, TrayIconFormat
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.tray.dbus_menu import DBusMenu
from agents_toolkit.tray.status_notifier import StatusNotifierItem, TrayClick, TrayPixmap
from agents_toolkit.ui.card_window import CardWindow

_log = logging.getLogger(__name__)

TRAY_PIXELS = 32
_MENU_WAIT = 1.0
"""How long the panel's AboutToShow waits for the controller's fresh menu."""


def install_dir() -> Path:
    """Where agents-toolkit-cli and agents-toolkit-backend are: AGENTS_TOOLKIT_BIN (a development run), else the
    folder that holds this package (an install: ~/.local/lib/agents-toolkit/<version>)."""
    configured = os.environ.get("AGENTS_TOOLKIT_BIN")
    return Path(configured) if configured else Path(__file__).resolve().parents[2]


class ShellObserver(Protocol):
    """Who watches the shell's native parts: a test build's engine (testengine.shell.EngineShell)."""

    def tray_menu_shown(self, menu: Sequence[MenuEntry]) -> bool:
        """The app shows its tray menu; True when the panel gets it too (the engine records it instead)."""
        ...

    def tray_updated(self, icon: IconBitmap, tooltip: str) -> None: ...

    def card_shown(self) -> None: ...

    def card_hidden(self) -> None: ...


class LinuxShell:
    history_in_window = True
    settings_in_window = True
    supports_hotkeys = False
    """Wayland has no global shortcuts: the compositor binds `agents-toolkit --show` instead."""
    tray_menu_opens_card = True
    """GNOME's AppIndicator host opens the menu on a single click: the menu starts with "Open card"."""
    caption_fixed_on_top = False
    tray_icon_format = TrayIconFormat(TRAY_PIXELS, False)

    def __init__(self, card: CardWindow) -> None:
        self.card = card
        self.tray_activated = Signal()
        self.tray_menu_requested = Signal()
        self.theme_changed = Signal()
        self.panel_window_dismissed = Event[Gtk.Window]()
        self._menu = DBusMenu(self._request_menu)
        self._item = StatusNotifierItem(self._menu)
        self._item.activated.connect(self._activate)
        # A host without dbusmenu asks for a context menu, which only the panel could draw: open the card instead.
        self._item.context_menu_requested.connect(self._activate)
        self._menu_request: asyncio.Future[None] | None = None
        self.observer: ShellObserver | None = None
        """Set by a test build's engine before the tray starts."""
        theme.watch_theme(self.theme_changed.emit)

    @property
    def cli_path(self) -> Path:
        return install_dir() / "agents-toolkit-cli"

    @property
    def backend_path(self) -> Path:
        return install_dir() / "agents-toolkit-backend"

    def read_theme(self) -> ThemeInfo:
        return theme.read_theme()

    def start_tray(self) -> None:
        if not os.environ.get("DBUS_SESSION_BUS_ADDRESS"):
            _log.error("tray: no D-Bus session bus (DBUS_SESSION_BUS_ADDRESS), so no tray icon")
            return
        try:
            self._item.start()
        except GLib.Error as error:
            _log.error("tray: could not export the tray icon on the session bus: %s", error.message)
            return
        display = "X11, the card goes under the tray icon" if self._is_x11() else "Wayland, the compositor places it"
        _log.info("display: %s", display)
        spawn(self._request_menu(), _log, "tray menu")

    def stop_tray(self) -> None:
        self._item.stop()

    def update_tray(self, icon: IconBitmap, tooltip: str) -> None:
        if self.observer is not None:
            self.observer.tray_updated(icon, tooltip)
        self._item.update(TrayPixmap(icon.width, icon.height, icon.to_argb_big_endian()), tooltip)

    def show_tray_menu(self, menu: Sequence[MenuEntry]) -> None:
        if self.observer is None or self.observer.tray_menu_shown(menu):
            self._menu.update(menu)
        if self._menu_request is not None and not self._menu_request.done():
            self._menu_request.set_result(None)

    def show_card(self) -> None:
        if self.observer is not None:
            self.observer.card_shown()
        self.card.show_card(self._item.take_activation_token())

    def hide_card(self) -> None:
        if self.observer is not None:
            self.observer.card_hidden()
        self.card.hide_card()

    async def record_hotkey(self) -> KeyChord | None:
        """Wayland has no global shortcuts: nothing to record."""
        return None

    def cancel_hotkey_recording(self) -> None:
        return None

    async def focus_session(self, pid: int) -> bool:
        """Brings a session's terminal forward (Hyprland); hyprctl runs off the main loop."""
        return await asyncio.to_thread(focus.focus_session, pid)

    async def pick_folder(self, owner: object | None, initial: str) -> str | None:
        """A folder the user picks (the portal's dialog where there is one), or None when they cancel."""
        dialog = Gtk.FileDialog(modal=True)
        if initial and os.path.isdir(initial):
            dialog.set_initial_folder(Gio.File.new_for_path(initial))
        done: asyncio.Future[str | None] = asyncio.get_running_loop().create_future()

        def finished(source: Gtk.FileDialog | None, result: Gio.AsyncResult) -> None:
            folder: str | None = None
            try:
                if source is not None:
                    chosen = source.select_folder_finish(result)
                    folder = chosen.get_path()
            except GLib.Error as error:
                if not error.matches(Gtk.DialogError.quark(), Gtk.DialogError.DISMISSED):
                    _log.error("folder picker: %s", error.message)
            if not done.done():
                done.set_result(folder)

        dialog.select_folder(owner if isinstance(owner, Gtk.Window) else None, None, finished)
        return await done

    async def pick_file(self, owner: object | None) -> str | None:
        """A file the user picks (Add machine's private key), starting in ~/.ssh where there is one; None when they
        cancel (docs/remote-agents/ui.md: Gtk.FileDialog)."""
        dialog = Gtk.FileDialog(modal=True)
        ssh = os.path.join(os.path.expanduser("~"), ".ssh")
        if os.path.isdir(ssh):
            dialog.set_initial_folder(Gio.File.new_for_path(ssh))
        done: asyncio.Future[str | None] = asyncio.get_running_loop().create_future()

        def finished(source: Gtk.FileDialog | None, result: Gio.AsyncResult) -> None:
            path: str | None = None
            try:
                if source is not None:
                    chosen = source.open_finish(result)
                    path = chosen.get_path()
            except GLib.Error as error:
                if not error.matches(Gtk.DialogError.quark(), Gtk.DialogError.DISMISSED):
                    _log.error("file picker: %s", error.message)
            if not done.done():
                done.set_result(path)

        dialog.open(owner if isinstance(owner, Gtk.Window) else None, None, finished)
        return await done

    def _is_x11(self) -> bool:
        return self.card.get_display().__gtype__.name == "GdkX11Display"

    def _activate(self, click: TrayClick) -> None:
        self.card.remember_click(click.x, click.y)
        self.tray_activated.emit()

    async def _request_menu(self) -> None:
        """Asks the controller for a fresh menu (recent folders, language) before the panel shows it."""
        request: asyncio.Future[None] = asyncio.get_running_loop().create_future()
        self._menu_request = request
        self.tray_menu_requested.emit()
        with contextlib.suppress(TimeoutError):
            await asyncio.wait_for(request, _MENU_WAIT)
