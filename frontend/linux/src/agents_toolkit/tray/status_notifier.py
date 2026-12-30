"""The tray icon as a StatusNotifierItem (App.Linux/Tray/StatusNotifier/StatusNotifierItem.cs).

The freedesktop/KDE tray protocol that Waybar, KDE Plasma and the GNOME AppIndicator extension host. Click = Activate,
right click = the exported menu. It registers again whenever the panel's StatusNotifierWatcher (re)appears.
"""

from __future__ import annotations

import logging
import os
from dataclasses import dataclass

from gi.repository import Gio, GLib

from agents_toolkit.events import Event
from agents_toolkit.tray import dbus_menu
from agents_toolkit.tray.bus import interface_info

_log = logging.getLogger(__name__)

OBJECT_PATH = "/StatusNotifierItem"
INTERFACE = "org.kde.StatusNotifierItem"
WATCHER = "org.kde.StatusNotifierWatcher"
_WATCHER_PATH = "/StatusNotifierWatcher"
_TITLE = "Agents"

XML = """
<node>
  <interface name="org.kde.StatusNotifierItem">
    <property name="Category" type="s" access="read"/>
    <property name="Id" type="s" access="read"/>
    <property name="Title" type="s" access="read"/>
    <property name="Status" type="s" access="read"/>
    <property name="WindowId" type="i" access="read"/>
    <property name="IconName" type="s" access="read"/>
    <property name="IconPixmap" type="a(iiay)" access="read"/>
    <property name="IconAccessibleDesc" type="s" access="read"/>
    <property name="ToolTip" type="(sa(iiay)ss)" access="read"/>
    <property name="ItemIsMenu" type="b" access="read"/>
    <property name="Menu" type="o" access="read"/>
    <method name="ProvideXdgActivationToken"><arg name="token" type="s" direction="in"/></method>
    <method name="ContextMenu"><arg name="x" type="i" direction="in"/><arg name="y" type="i" direction="in"/></method>
    <method name="Activate"><arg name="x" type="i" direction="in"/><arg name="y" type="i" direction="in"/></method>
    <method name="SecondaryActivate"><arg name="x" type="i" direction="in"/><arg name="y" type="i"
      direction="in"/></method>
    <method name="Scroll"><arg name="delta" type="i" direction="in"/><arg name="orientation" type="s"
      direction="in"/></method>
    <signal name="NewIcon"/>
    <signal name="NewToolTip"/>
  </interface>
</node>
"""


@dataclass(frozen=True, slots=True)
class TrayClick:
    """Where a click on the tray icon was, in screen coordinates; (0, 0) when the panel does not say."""

    x: int
    y: int

    @property
    def is_known(self) -> bool:
        return self.x != 0 or self.y != 0


@dataclass(frozen=True, slots=True)
class TrayPixmap:
    """The icon's pixels: ARGB32 in network byte order, as IconPixmap wants them."""

    width: int
    height: int
    argb: bytes


class StatusNotifierItem:
    def __init__(self, menu: dbus_menu.DBusMenu) -> None:
        self._menu = menu
        self._connection: Gio.DBusConnection | None = None
        self._registration = 0
        self._owner_id = 0
        self._watch_id = 0
        self._service_name = f"org.kde.StatusNotifierItem-{os.getpid()}-1"
        self._pixmap: TrayPixmap | None = None
        self._tooltip = ""
        self._activation_token: str | None = None
        self.activated = Event[TrayClick]()
        """A click (or a double click on GNOME), with where the panel says it was."""
        self.context_menu_requested = Event[TrayClick]()
        """Hosts without dbusmenu ask for a context menu this way."""

    def start(self) -> None:
        """Exports the item and the menu on the session bus, owns its name, registers with a watcher when one runs."""
        connection = Gio.bus_get_sync(Gio.BusType.SESSION, None)
        self._registration = connection.register_object(
            OBJECT_PATH, interface_info(XML, INTERFACE), self._on_method, self._on_get_property, None
        )
        self._menu.export(connection)
        self._connection = connection
        self._owner_id = Gio.bus_own_name_on_connection(
            connection, self._service_name, Gio.BusNameOwnerFlags.NONE, None, None
        )
        self._watch_id = Gio.bus_watch_name_on_connection(
            connection, WATCHER, Gio.BusNameWatcherFlags.NONE, self._on_watcher_appeared, self._on_watcher_vanished
        )

    def stop(self) -> None:
        if self._connection is None:
            return
        if self._watch_id:
            Gio.bus_unwatch_name(self._watch_id)
        if self._owner_id:
            Gio.bus_unown_name(self._owner_id)
        self._menu.unexport()
        if self._registration:
            self._connection.unregister_object(self._registration)
        self._connection = None

    def update(self, pixmap: TrayPixmap, tooltip: str) -> None:
        # A frame of the icon's motion leaves the tooltip alone.
        signals = ("NewIcon",) if tooltip == self._tooltip and self._pixmap is not None else ("NewIcon", "NewToolTip")
        self._pixmap = pixmap
        self._tooltip = tooltip
        if self._connection is not None:
            for signal in signals:
                self._connection.emit_signal(None, OBJECT_PATH, INTERFACE, signal, None)

    def take_activation_token(self) -> str | None:
        """The xdg-activation token the panel sent before its last Activate (lets the card take the focus), once."""
        token, self._activation_token = self._activation_token, None
        return token

    def _pixmaps(self) -> list[tuple[int, int, bytes]]:
        pixmap = self._pixmap
        return [] if pixmap is None else [(pixmap.width, pixmap.height, pixmap.argb)]

    def _on_get_property(
        self, _connection: Gio.DBusConnection, _sender: str, _path: str, _interface: str, name: str
    ) -> GLib.Variant:
        match name:
            case "Category":
                return GLib.Variant("s", "ApplicationStatus")
            case "Id":
                return GLib.Variant("s", "agents-toolkit")
            case "Title":
                return GLib.Variant("s", _TITLE)
            case "Status":
                return GLib.Variant("s", "Active")
            case "WindowId":
                return GLib.Variant("i", 0)
            case "IconName":
                return GLib.Variant("s", "")
            case "IconPixmap":
                return GLib.Variant("a(iiay)", self._pixmaps())
            case "IconAccessibleDesc":
                # What a screen reader says for the icon; the panel reads it again on NewIcon, which update sends.
                return GLib.Variant("s", self._tooltip)
            case "ToolTip":
                return GLib.Variant("(sa(iiay)ss)", ("", [], _TITLE, self._tooltip))
            case "ItemIsMenu":
                return GLib.Variant("b", False)
            case "Menu":
                return GLib.Variant("o", dbus_menu.OBJECT_PATH)
            case _:
                # GDBus asks only for the properties the introspection data declares.
                return GLib.Variant("s", "")

    def _on_method(
        self,
        _connection: Gio.DBusConnection,
        _sender: str,
        _path: str,
        _interface: str,
        method: str,
        parameters: GLib.Variant,
        invocation: Gio.DBusMethodInvocation,
    ) -> None:
        args = parameters.unpack()
        invocation.return_value(None)
        match method:
            case "ProvideXdgActivationToken":
                self._activation_token = str(args[0])
            case "Activate" | "SecondaryActivate":
                self.activated.emit(TrayClick(int(args[0]), int(args[1])))
            case "ContextMenu":
                self.context_menu_requested.emit(TrayClick(int(args[0]), int(args[1])))
            case _:
                pass  # Scroll: nothing to do.

    def _on_watcher_appeared(self, connection: Gio.DBusConnection, _name: str, _owner: str) -> None:
        """A watcher runs (now, or a panel restarted): register with it. Never raises."""

        def registered(source: Gio.DBusConnection | None, result: Gio.AsyncResult) -> None:
            try:
                if source is not None:
                    source.call_finish(result)
                _log.info("tray: registered with the StatusNotifierWatcher")
            except GLib.Error as error:
                _log.error("tray: the StatusNotifierWatcher refused the icon: %s", error.message)

        connection.call(
            WATCHER,
            _WATCHER_PATH,
            WATCHER,
            "RegisterStatusNotifierItem",
            GLib.Variant("(s)", (self._service_name,)),
            None,
            Gio.DBusCallFlags.NONE,
            -1,
            None,
            registered,
        )

    def _on_watcher_vanished(self, _connection: Gio.DBusConnection, _name: str) -> None:
        _log.info("tray: no StatusNotifierWatcher; the icon appears when a panel starts one")
