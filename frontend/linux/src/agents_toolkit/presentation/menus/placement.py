"""Where the app's own menus open (UI/Components/Menus/Helpers/MenuPlacement.cs).

The app draws its menus itself, the same on every system (native ones fit neither the card nor its style), so it places
them the way native menus are placed: the top-left corner at the pointer; to the pointer's left when there is no room
to its right; above the pointer when there is no room below; and, too tall for either, moved up until it fits, as tall
as the page allows, its list scrolling. Always at least `edge` inside the page.
"""

from __future__ import annotations

from agents_toolkit.presentation.menus.models import MenuFrame


def place(
    host_width: float,
    host_height: float,
    pointer_x: float,
    pointer_y: float,
    content_width: float,
    content_height: float,
    chrome: float,
    edge: float,
) -> MenuFrame:
    """host_*: the page's size. pointer_*: the pointer, in page coordinates. content_width: the widest entry, without
    the menu's own padding and border. content_height: all entries' heights together. chrome: the padding and border
    around the list, on both sides together. edge: the least distance from the page's edges."""
    max_width = max(0.0, host_width - 2 * edge)
    max_height = max(0.0, host_height - 2 * edge)
    width = min(content_width + chrome, max_width)
    height = min(content_height + chrome, max_height)
    x = _clamp(pointer_x, edge, max(edge, host_width - edge))
    y = _clamp(pointer_y, edge, max(edge, host_height - edge))
    return MenuFrame(
        _start(x, width, host_width, edge),
        _start(y, height, host_height, edge),
        width,
        height,
        max(0.0, height - chrome),
    )


def _start(pointer: float, size: float, host: float, edge: float) -> float:
    """Along one axis: at the pointer, else ending at it, else as far from the start as the page allows."""
    if pointer + size <= host - edge:
        return pointer
    if pointer - size >= edge:
        return pointer - size
    return max(edge, host - edge - size)


def _clamp(value: float, low: float, high: float) -> float:
    if value < low:
        return low
    return high if value > high else value
