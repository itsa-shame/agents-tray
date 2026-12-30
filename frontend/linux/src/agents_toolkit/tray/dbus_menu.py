"""The tray menu exported as com.canonical.dbusmenu (App.Linux/Tray/Menu/DBusMenu.cs).

The panel (Waybar, Plasma, the GNOME AppIndicator extension) draws it and reports clicks back. Item 0 is the root; the
items' ids come from StableMenuIds: one key, one id, one set of properties. The menu is rebuilt when the root is about
to show, not for a submenu: a rebuild while a submenu opened recreated the items and closed it again.
"""

from __future__ import annotations

import logging
from collections.abc import Awaitable, Callable, Mapping, Sequence

from gi.repository import Gio, GLib

from agents_toolkit.presentation.menu import MenuCommand, MenuEntry
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.tray.bus import interface_info
from agents_toolkit.tray.layout import LayoutNode, MenuLayout, menu_ids
from agents_toolkit.tray.menu_properties import MENU_PROPERTIES, ROOT_ID, ROOT_PROPERTIES, Property, item_properties

_log = logging.getLogger(__name__)

OBJECT_PATH = "/MenuBar"
INTERFACE = "com.canonical.dbusmenu"
_MENU_ERROR = "com.canonical.dbusmenu.Error"

XML = """
<node>
  <interface name="com.canonical.dbusmenu">
    <property name="Version" type="u" access="read"/>
    <property name="TextDirection" type="s" access="read"/>
    <property name="Status" type="s" access="read"/>
    <property name="IconThemePath" type="as" access="read"/>
    <method name="GetLayout"><arg name="parentId" type="i" direction="in"/><arg name="recursionDepth" type="i"
      direction="in"/><arg name="propertyNames" type="as" direction="in"/><arg name="revision" type="u"
      direction="out"/><arg name="layout" type="(ia{sv}av)" direction="out"/></method>
    <method name="GetGroupProperties"><arg name="ids" type="ai" direction="in"/><arg name="propertyNames" type="as"
      direction="in"/><arg name="properties" type="a(ia{sv})" direction="out"/></method>
    <method name="GetProperty"><arg name="id" type="i" direction="in"/><arg name="name" type="s"
      direction="in"/><arg name="value" type="v" direction="out"/></method>
    <method name="Event"><arg name="id" type="i" direction="in"/><arg name="eventId" type="s" direction="in"/><arg
      name="data" type="v" direction="in"/><arg name="timestamp" type="u" direction="in"/></method>
    <method name="EventGroup"><arg name="events" type="a(isvu)" direction="in"/><arg name="idErrors" type="ai"
      direction="out"/></method>
    <method name="AboutToShow"><arg name="id" type="i" direction="in"/><arg name="needUpdate" type="b"
      direction="out"/></method>
    <method name="AboutToShowGroup"><arg name="ids" type="ai" direction="in"/><arg name="updatesNeeded" type="ai"
      direction="out"/><arg name="idErrors" type="ai" direction="out"/></method>
    <signal name="LayoutUpdated"><arg name="revision" type="u"/><arg name="parent" type="i"/></signal>
  </interface>
</node>
"""


def _variants(properties: Mapping[str, Property]) -> dict[str, GLib.Variant]:
    return {name: GLib.Variant(signature, value) for name, (signature, value) in properties.items()}


def _node(node_id: int, properties: Mapping[str, Property], children: Sequence[LayoutNode[MenuEntry]]) -> GLib.Variant:
    return GLib.Variant(
        "(ia{sv}av)",
        (
            node_id,
            _variants(properties),
            [_node(child.id, item_properties(child.item), child.children) for child in children],
        ),
    )


class DBusMenu:
    def __init__(self, refresh: Callable[[], Awaitable[None]]) -> None:
        """`refresh` asks the controller for a fresh menu, which arrives through `update`."""
        self._refresh = refresh
        self._ids = menu_ids()
        self._layout: MenuLayout[MenuEntry] = MenuLayout[MenuEntry].empty()
        self._connection: Gio.DBusConnection | None = None
        self._registration = 0

    def export(self, connection: Gio.DBusConnection) -> None:
        self._connection = connection
        self._registration = connection.register_object(
            OBJECT_PATH, interface_info(XML, INTERFACE), self._on_method, self._on_get_property, None
        )

    def unexport(self) -> None:
        if self._connection is not None and self._registration:
            self._connection.unregister_object(self._registration)
            self._registration = 0

    def update(self, entries: Sequence[MenuEntry]) -> None:
        """Replaces the menu (its commands always, for their current state); tells the panel when its layout changed."""
        before = self._layout
        self._layout = self._ids.next(before, entries)
        if self._layout.revision != before.revision and self._connection is not None:
            self._connection.emit_signal(
                None, OBJECT_PATH, INTERFACE, "LayoutUpdated", GLib.Variant("(ui)", (self._layout.revision, ROOT_ID))
            )

    def _on_get_property(
        self, _connection: Gio.DBusConnection, _sender: str, _path: str, _interface: str, name: str
    ) -> GLib.Variant:
        # GDBus asks only for the properties the introspection data declares.
        signature, value = MENU_PROPERTIES.get(name, ("s", ""))
        return GLib.Variant(signature, value)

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
        match method:
            case "GetLayout":
                self._get_layout(int(args[0]), invocation)
            case "GetGroupProperties":
                found = [
                    (node.id, _variants(item_properties(node.item))) for i in args[0] if (node := self._layout.find(i))
                ]
                invocation.return_value(GLib.Variant("(a(ia{sv}))", (found,)))
            case "GetProperty":
                invocation.return_dbus_error(_MENU_ERROR, "Not supported")
            case "Event":
                self._run(int(args[0]), str(args[1]))
                invocation.return_value(None)
            case "EventGroup":
                for event in args[0]:
                    self._run(int(event[0]), str(event[1]))
                invocation.return_value(GLib.Variant("(ai)", ([],)))
            case "AboutToShow":
                spawn(self._about_to_show(invocation, int(args[0]) == ROOT_ID, single=True), _log, "tray menu")
            case "AboutToShowGroup":
                root = ROOT_ID in (int(item) for item in args[0])
                spawn(self._about_to_show(invocation, root, single=False), _log, "tray menu")
            case _:
                invocation.return_dbus_error("org.freedesktop.DBus.Error.UnknownMethod", f"No method {method}")

    def _get_layout(self, parent_id: int, invocation: Gio.DBusMethodInvocation) -> None:
        """The subtree under parent_id, every property of every item (the specification allows it).

        An id the layout no longer has (an item rebuilt under a new key) is an error, not the root in its place.
        """
        layout = self._layout
        if parent_id == ROOT_ID:
            node = _node(ROOT_ID, ROOT_PROPERTIES, layout.items)
        elif (parent := layout.find(parent_id)) is not None:
            node = _node(parent.id, item_properties(parent.item), parent.children)
        else:
            invocation.return_dbus_error(_MENU_ERROR, f"No menu item {parent_id}")
            return
        invocation.return_value(GLib.Variant.new_tuple(GLib.Variant("u", layout.revision), node))

    async def _about_to_show(self, invocation: Gio.DBusMethodInvocation, root: bool, single: bool) -> None:
        changed = False
        if root:
            before = self._layout.revision
            try:
                await self._refresh()
            finally:
                changed = self._layout.revision != before
        if single:
            invocation.return_value(GLib.Variant("(b)", (changed,)))
        else:
            invocation.return_value(GLib.Variant("(aiai)", ([ROOT_ID] if changed else [], [])))

    def _run(self, item_id: int, event: str) -> None:
        node = self._layout.find(item_id)
        if event != "clicked" or node is None:
            return
        command = node.item
        if isinstance(command, MenuCommand) and command.is_enabled:
            # After the reply: the panel waits for it, and a command may open a window.
            def run() -> bool:
                try:
                    command.run()
                except Exception:
                    _log.exception('tray menu: "%s" failed', command.text)
                return GLib.SOURCE_REMOVE

            GLib.idle_add(run)
