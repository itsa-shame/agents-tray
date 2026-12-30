"""Small GTK helpers the views share: labels in the card's type ramp, boxes, clicks, hover, reversible order, dots.

In place of the MAUI client's Styles (TypeBody, TypeCaption…), HoverBehavior, ReversibleStack and the tap gesture
recognizers.
"""

from __future__ import annotations

import math
from collections.abc import Callable, Sequence

from gi.repository import Gtk, Pango

from agents_toolkit.design.rgba import Rgba
from agents_toolkit.ui import paint
from agents_toolkit.ui.paint import Context


def label(
    text: str = "",
    *classes: str,
    wrap: bool = False,
    xalign: float = 0.0,
    name: str | None = None,
    ellipsize: Pango.EllipsizeMode = Pango.EllipsizeMode.END,
) -> Gtk.Label:
    """A label with the card's classes (`at-body`, `at-caption`, `at-tertiary`, `at-strong`…): one line ending in "…"
    unless it wraps."""
    widget = Gtk.Label(label=text, xalign=xalign)
    for css_class in classes:
        widget.add_css_class(css_class)
    if wrap:
        widget.set_wrap(True)
        widget.set_wrap_mode(Pango.WrapMode.WORD_CHAR)
        widget.set_natural_wrap_mode(Gtk.NaturalWrapMode.WORD)
    else:
        widget.set_ellipsize(ellipsize)
        widget.set_single_line_mode(True)
    if name:
        widget.set_name(name)
    return widget


def box(orientation: Gtk.Orientation, spacing: int = 0, *children: Gtk.Widget) -> Gtk.Box:
    widget = Gtk.Box(orientation=orientation, spacing=spacing)
    for child in children:
        widget.append(child)
    return widget


def hbox(spacing: int = 0, *children: Gtk.Widget) -> Gtk.Box:
    return box(Gtk.Orientation.HORIZONTAL, spacing, *children)


def vbox(spacing: int = 0, *children: Gtk.Widget) -> Gtk.Box:
    return box(Gtk.Orientation.VERTICAL, spacing, *children)


def margins(widget: Gtk.Widget, left: int = 0, top: int = 0, right: int = 0, bottom: int = 0) -> Gtk.Widget:
    """XAML's Thickness order: left, top, right, bottom."""
    widget.set_margin_start(left)
    widget.set_margin_top(top)
    widget.set_margin_end(right)
    widget.set_margin_bottom(bottom)
    return widget


def clear(container: Gtk.Box) -> None:
    child = container.get_first_child()
    while child is not None:
        following = child.get_next_sibling()
        container.remove(child)
        child = following


def fill(container: Gtk.Box, children: Sequence[Gtk.Widget]) -> None:
    """Replaces a box's children (a BindableLayout's items rebuilt)."""
    clear(container)
    for child in children:
        container.append(child)


def reorder(container: Gtk.Box, children: Sequence[Gtk.Widget], reverse: bool) -> None:
    """A ReversibleStack: the children in order, or reversed (a card that opens downward)."""
    clear(container)
    for child in reversed(children) if reverse else children:
        container.append(child)


def on_click(widget: Gtk.Widget, handler: Callable[[], None], button: int = 1, taps: int = 1) -> Gtk.GestureClick:
    """A tap gesture: `handler` after a release of `button` (1 primary, 3 secondary), on the `taps`-th press."""
    gesture = Gtk.GestureClick()
    gesture.set_button(button)

    def released(_gesture: Gtk.GestureClick, presses: int, _x: float, _y: float) -> None:
        if presses == taps:
            handler()

    gesture.connect("released", released)
    widget.add_controller(gesture)
    return gesture


def on_hover(widget: Gtk.Widget, changed: Callable[[bool], None]) -> Gtk.EventControllerMotion:
    """HoverBehavior: `changed(True)` when the pointer enters, `changed(False)` when it leaves."""
    motion = Gtk.EventControllerMotion()

    def entered(_motion: Gtk.EventControllerMotion, _x: float, _y: float) -> None:
        changed(True)

    def left(_motion: Gtk.EventControllerMotion) -> None:
        changed(False)

    motion.connect("enter", entered)
    motion.connect("leave", left)
    widget.add_controller(motion)
    return motion


class Dot(Gtk.DrawingArea):
    """A filled circle in a colour that follows the theme (the default subscription's dot, a pager's dots)."""

    def __init__(self, diameter: int, color: Callable[[], Rgba]) -> None:
        super().__init__()
        self._color = color
        self.set_content_width(diameter)
        self.set_content_height(diameter)
        self.set_valign(Gtk.Align.CENTER)
        self.set_halign(Gtk.Align.CENTER)
        self.set_can_target(False)
        self.set_draw_func(self._draw)

    def _draw(self, _area: Gtk.DrawingArea, cr: Context, width: int, height: int) -> None:
        cr.arc(width / 2, height / 2, min(width, height) / 2, 0, 2 * math.pi)
        paint.set_color(cr, self._color())
        cr.fill()


def divider(margin_x: int = 0, margin_y: int = 10) -> Gtk.Widget:
    """SectionDivider: a 1 px line across the content (C# reached 6 past its inset with negative margins, which GTK
    refuses)."""
    line = Gtk.Box()
    line.add_css_class("at-divider")
    line.set_margin_start(margin_x)
    line.set_margin_end(margin_x)
    line.set_margin_top(margin_y)
    line.set_margin_bottom(margin_y)
    return line
