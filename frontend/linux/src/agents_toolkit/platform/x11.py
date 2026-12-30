"""The X11 calls GTK 4 no longer wraps (App.Linux/Interop/X11Windows.cs).

Choosing the X11 backend, a window's work area, and a window asking for its position (WM_NORMAL_HINTS with USPosition,
which Mutter honours instead of placing the window itself). GTK maps the window and, in an idle right after, rewrites
those hints without a position; Mutter reads them only when it handles the map, so it usually sees GTK's.
`wait_until_managed` therefore holds the main loop until Mutter has taken the window on, and the window is moved once
more: GTK has drawn nothing yet, and Mutter shows an X11 window only with its first frame, so nobody sees where Mutter
put it.
"""

from __future__ import annotations

import ctypes
import time
from functools import cache

from gi.repository import Gdk, GObject, Gtk

from agents_toolkit.platform.placement import PixelRect, Point

_US_POSITION = 1 << 0
_P_POSITION = 1 << 2
_NORMAL_STATE = 1


class _GdkRectangle(ctypes.Structure):
    _fields_ = [("x", ctypes.c_int), ("y", ctypes.c_int), ("width", ctypes.c_int), ("height", ctypes.c_int)]


class _XSizeHints(ctypes.Structure):
    _fields_ = [
        ("flags", ctypes.c_long),
        *((name, ctypes.c_int) for name in (
            "x", "y", "width", "height", "min_width", "min_height", "max_width", "max_height", "width_inc",
            "height_inc", "min_aspect_x", "min_aspect_y", "max_aspect_x", "max_aspect_y", "base_width", "base_height",
            "win_gravity",
        )),
    ]  # fmt: skip


@cache
def _gtk() -> ctypes.CDLL:
    library = ctypes.CDLL("libgtk-4.so.1")
    library.gdk_x11_display_get_xdisplay.restype = ctypes.c_void_p
    library.gdk_x11_display_get_xdisplay.argtypes = [ctypes.c_void_p]
    library.gdk_x11_surface_get_xid.restype = ctypes.c_ulong
    library.gdk_x11_surface_get_xid.argtypes = [ctypes.c_void_p]
    library.gdk_x11_monitor_get_workarea.argtypes = [ctypes.c_void_p, ctypes.POINTER(_GdkRectangle)]
    library.gdk_x11_surface_set_skip_taskbar_hint.argtypes = [ctypes.c_void_p, ctypes.c_int]
    library.gdk_x11_surface_set_skip_pager_hint.argtypes = [ctypes.c_void_p, ctypes.c_int]
    return library


@cache
def _x11() -> ctypes.CDLL:
    library = ctypes.CDLL("libX11.so.6")
    library.XGetWMNormalHints.argtypes = [
        ctypes.c_void_p, ctypes.c_ulong, ctypes.POINTER(_XSizeHints), ctypes.POINTER(ctypes.c_long),
    ]  # fmt: skip
    library.XSetWMNormalHints.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.POINTER(_XSizeHints)]
    library.XMoveWindow.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_int, ctypes.c_int]
    library.XFlush.argtypes = [ctypes.c_void_p]
    library.XInternAtom.restype = ctypes.c_ulong
    library.XInternAtom.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_int]
    library.XGetWindowProperty.argtypes = [
        ctypes.c_void_p, ctypes.c_ulong, ctypes.c_ulong, ctypes.c_long, ctypes.c_long, ctypes.c_int, ctypes.c_ulong,
        ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_ulong),
        ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.c_void_p),
    ]  # fmt: skip
    library.XFree.argtypes = [ctypes.c_void_p]
    return library


def _pointer(value: GObject.Object) -> int:
    """The C pointer of a GObject: what PyGObject keeps in its __gpointer__ capsule."""
    get_pointer = ctypes.pythonapi.PyCapsule_GetPointer
    get_pointer.restype = ctypes.c_void_p
    get_pointer.argtypes = [ctypes.py_object, ctypes.c_char_p]
    return int(get_pointer(value.__gpointer__, None))  # type: ignore[attr-defined]


def is_x11(display: Gdk.Display) -> bool:
    """Whether the display is an X11 one (XWayland or an X11 session)."""
    return display.__gtype__.name == "GdkX11Display"


def _monitor_at(display: Gdk.Display, point: Point) -> Gdk.Monitor | None:
    monitors = display.get_monitors()
    for index in range(monitors.get_n_items()):
        monitor = monitors.get_item(index)
        if isinstance(monitor, Gdk.Monitor):
            geometry = monitor.get_geometry()
            if PixelRect(geometry.x, geometry.y, geometry.width, geometry.height).contains(*point):
                return monitor
    return None


def work_area(window: Gtk.Window, point: Point | None) -> PixelRect | None:
    """The work area (without panels and docks) of the monitor holding `point`, else of the window's, in logical
    pixels; None before the window has a surface or off X11."""
    surface = window.get_surface()
    display = window.get_display()
    if surface is None or not is_x11(display):
        return None
    monitor = (_monitor_at(display, point) if point is not None else None) or display.get_monitor_at_surface(surface)
    if monitor is None:
        return None
    area = _GdkRectangle()
    _gtk().gdk_x11_monitor_get_workarea(_pointer(monitor), ctypes.byref(area))
    return PixelRect(area.x, area.y, area.width, area.height) if area.width > 0 and area.height > 0 else None


def _handles(window: Gtk.Window) -> tuple[int, int] | None:
    surface = window.get_surface()
    display = window.get_display()
    if surface is None or not is_x11(display):
        return None
    xdisplay = _gtk().gdk_x11_display_get_xdisplay(_pointer(display))
    xid = _gtk().gdk_x11_surface_get_xid(_pointer(surface))
    return (xdisplay, xid) if xdisplay and xid else None


def keep_out_of_switchers(window: Gtk.Window) -> None:
    """The card is no app window: not in the dock, the taskbar or the window switcher (X11's skip hints)."""
    surface = window.get_surface()
    if surface is None or not is_x11(window.get_display()):
        return
    gtk = _gtk()
    gtk.gdk_x11_surface_set_skip_taskbar_hint(_pointer(surface), 1)
    gtk.gdk_x11_surface_set_skip_pager_hint(_pointer(surface), 1)


def place(window: Gtk.Window, x: float, y: float) -> None:
    """Moves the realized window to (x, y) in logical pixels and marks the position as chosen, so the window manager
    keeps it when the window is mapped next."""
    handles = _handles(window)
    surface = window.get_surface()
    if handles is None or surface is None:
        return
    xdisplay, xid = handles
    scale = max(1, surface.get_scale_factor())
    left, top = round(x * scale), round(y * scale)
    x11 = _x11()
    hints = _XSizeHints()
    supplied = ctypes.c_long()
    x11.XGetWMNormalHints(xdisplay, xid, ctypes.byref(hints), ctypes.byref(supplied))
    hints.flags |= _US_POSITION | _P_POSITION
    hints.x, hints.y = left, top
    x11.XSetWMNormalHints(xdisplay, xid, ctypes.byref(hints))
    x11.XMoveWindow(xdisplay, xid, left, top)
    x11.XFlush(xdisplay)


def _state_of(xdisplay: int, xid: int, wm_state: int) -> int:
    """The first value of the window's WM_STATE (a round trip, which also flushes GTK's map request); -1 if none."""
    actual_type, actual_format = ctypes.c_ulong(), ctypes.c_int()
    items, after, data = ctypes.c_ulong(), ctypes.c_ulong(), ctypes.c_void_p()
    status = _x11().XGetWindowProperty(
        xdisplay, xid, wm_state, 0, 2, 0, wm_state,
        ctypes.byref(actual_type), ctypes.byref(actual_format), ctypes.byref(items), ctypes.byref(after),
        ctypes.byref(data),
    )  # fmt: skip
    try:
        if status == 0 and actual_format.value == 32 and items.value > 0 and data.value:
            return int(ctypes.cast(data, ctypes.POINTER(ctypes.c_long))[0])
        return -1
    finally:
        if data.value:
            _x11().XFree(data)


def wait_until_managed(window: Gtk.Window, limit: float) -> tuple[bool, float]:
    """Blocks until the window manager has taken the mapped window on (WM_STATE Normal), at most `limit` seconds;
    (managed, seconds waited). Runs on the main loop, so GTK can neither rewrite the hints nor draw meanwhile."""
    start = time.monotonic()
    handles = _handles(window)
    if handles is None:
        return False, 0.0
    xdisplay, xid = handles
    wm_state = _x11().XInternAtom(xdisplay, b"WM_STATE", 0)
    while (waited := time.monotonic() - start) < limit:
        if _state_of(xdisplay, xid, wm_state) == _NORMAL_STATE:
            return True, waited
        time.sleep(0.001)
    return False, time.monotonic() - start
