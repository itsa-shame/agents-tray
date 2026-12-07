"""Small helpers over Gio.DBus for the exported tray objects."""

from __future__ import annotations

from gi.repository import Gio


def interface_info(xml: str, name: str) -> Gio.DBusInterfaceInfo:
    """The interface `name` of an introspection document; the documents are this package's own, so it is there."""
    info = Gio.DBusNodeInfo.new_for_xml(xml).lookup_interface(name)
    if info is None:
        raise ValueError(f"no interface {name} in the introspection data")
    return info
