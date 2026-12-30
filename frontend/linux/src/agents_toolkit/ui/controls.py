"""The card's drawn controls (UI/Common/Controls: Glyph, CardButton, Meter, LimitRings, AgentMarkView, MarkView).

A glyph strokes in its CSS colour (`get_color`), so a button's hover and disabled colours reach its icon through the
stylesheet; the rings, the marks and the meter draw in the theme's colours, redrawn when the theme changes.
"""

from __future__ import annotations

import enum
import math
from collections.abc import Callable
from dataclasses import dataclass

from gi.repository import Gtk, Pango

from agents_toolkit.design import icons, ring_arc, tile_tints
from agents_toolkit.design.agent_marks import mark_for
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.protocol.models import AgentKind, TileColor
from agents_toolkit.ui import paint
from agents_toolkit.ui.automation import tag_state
from agents_toolkit.ui.paint import Context
from agents_toolkit.ui.theme import Theme

_SPINNER_SIZE = 14
"""A busy button's spinner (CardButton.cs RingSize)."""


def _rgba_of(widget: Gtk.Widget) -> Rgba:
    color = widget.get_color()
    return Rgba(round(color.red * 255), round(color.green * 255), round(color.blue * 255), round(color.alpha * 255))


class Glyph(Gtk.DrawingArea):
    """A 12×12 stroke icon (design.icons), 1.2 wide with round caps, in the widget's CSS colour."""

    def __init__(self, icon: str = "", size: float = icons.DESIGN_SIZE) -> None:
        super().__init__()
        self._icon = icon
        self._size = size
        self.set_content_width(round(size))
        self.set_content_height(round(size))
        self.set_valign(Gtk.Align.CENTER)
        self.set_halign(Gtk.Align.CENTER)
        self.set_can_target(False)
        self.set_draw_func(self._draw)

    def set_icon(self, icon: str) -> None:
        if icon != self._icon:
            self._icon = icon
            self.set_visible(bool(icon))
            self.queue_draw()

    def _draw(self, _area: Gtk.DrawingArea, cr: Context, _width: int, _height: int) -> None:
        if self._icon:
            paint.glyph(cr, self._icon, self._size, _rgba_of(self))


class ButtonKind(enum.Enum):
    ACCENT = "at-accent"
    STANDARD = "at-standard"
    ICON = "at-icon"
    ICON_ACCENT = "at-icon-accent"
    TEXT = "at-text"
    DANGER = "at-danger"


def kind_name(kind: ButtonKind) -> str:
    """The kind as WinUI's ButtonKind names it (`Accent`, `IconAccent`): the engine's `kind`."""
    return "".join(part.capitalize() for part in kind.name.split("_"))


class CardButton(Gtk.Button):
    """The card's button: an optional icon and text, styled by kind (CardButton.cs + Styles); the text ends in "…". A
    busy one turns a small spinner in its icon's place (in the text's colour) and stays clickable; the test engine reads
    it as `busy`, and its kind as `kind`."""

    def __init__(
        self,
        kind: ButtonKind = ButtonKind.STANDARD,
        text: str = "",
        icon: str = "",
        on_click: Callable[[], None] | None = None,
        name: str | None = None,
        tooltip: str | None = None,
    ) -> None:
        super().__init__()
        self.add_css_class("at-btn")
        self.add_css_class(kind.value)
        self._kind = kind
        box = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL, spacing=8)
        box.set_halign(Gtk.Align.CENTER)
        box.set_valign(Gtk.Align.CENTER)
        self._icon = icon
        self._busy = False
        self._spinner = Gtk.Spinner()
        self._spinner.set_size_request(_SPINNER_SIZE, _SPINNER_SIZE)
        self._spinner.set_valign(Gtk.Align.CENTER)
        self._spinner.set_visible(False)
        self._glyph = Glyph(icon)
        self._glyph.set_visible(bool(icon))
        self._label = Gtk.Label(label=text)
        self._label.set_ellipsize(Pango.EllipsizeMode.END)
        self._label.set_visible(bool(text))
        box.append(self._spinner)
        box.append(self._glyph)
        box.append(self._label)
        self.set_child(box)
        tag_state(self, lambda: {"busy": self._busy, "kind": kind_name(self._kind)})
        if name:
            self.set_name(name)
        if tooltip:
            self.set_tooltip_text(tooltip)
        if on_click is not None:
            click = on_click

            def clicked(_button: Gtk.Button) -> None:
                click()

            self.connect("clicked", clicked)

    def set_text(self, text: str) -> None:
        self._label.set_label(text)
        self._label.set_visible(bool(text))

    def keep_whole(self) -> None:
        """The text is never cut: the button keeps its full width and a wrapping neighbour gives way."""
        self._label.set_ellipsize(Pango.EllipsizeMode.NONE)

    def set_kind(self, kind: ButtonKind) -> None:
        """Another style (Update in accent while the server needs it)."""
        if kind is self._kind:
            return
        self.remove_css_class(self._kind.value)
        self.add_css_class(kind.value)
        self._kind = kind

    def set_icon(self, icon: str) -> None:
        self._icon = icon
        self._glyph.set_icon(icon)
        self._glyph.set_visible(bool(icon) and not self._busy)

    def set_busy(self, busy: bool) -> None:
        """Something the button started is under way: the spinner in the icon's place."""
        if busy == self._busy:
            return
        self._busy = busy
        self._spinner.set_visible(busy)
        self._spinner.set_spinning(busy)
        self._glyph.set_visible(bool(self._icon) and not busy)


class Meter(Gtk.DrawingArea):
    """A 4 px bar: the track and the filled share, corners rounded by 2 (Meter.cs)."""

    def __init__(self, theme: Theme) -> None:
        super().__init__()
        self._theme = theme
        self._percent = 0.0
        self._critical = False
        self.set_content_height(4)
        self.set_valign(Gtk.Align.CENTER)
        self.set_draw_func(self._draw)
        theme.changed.connect(self.queue_draw)

    def set_value(self, percent: float, critical: bool) -> None:
        self._percent, self._critical = percent, critical
        self.queue_draw()

    def _draw(self, _area: Gtk.DrawingArea, cr: Context, width: int, height: int) -> None:
        colors = self._theme.colors
        paint.rounded_rectangle(cr, 0, 0, width, height, 2)
        paint.set_color(cr, colors.track_fill)
        cr.fill()
        share = max(0.0, min(self._percent, 100.0)) / 100
        if share > 0:
            paint.rounded_rectangle(cr, 0, 0, width * share, height, 2)
            paint.set_color(cr, colors.critical if self._critical else colors.accent_fill)
            cr.fill()


class RingLevel(enum.Enum):
    NORMAL = "normal"
    CAUTION = "caution"
    CRITICAL = "critical"


@dataclass(frozen=True, slots=True)
class Ring:
    """One limit as a ring: how much is used and how close to the end."""

    percent: float
    level: RingLevel


def _mark_color(theme: Theme, agent: AgentKind) -> Rgba:
    return mark_for(agent).brand or theme.colors.text_primary


def draw_mark(cr: Context, theme: Theme, agent: AgentKind, size: float, x: float, y: float) -> None:
    cr.save()
    cr.translate(x, y)
    paint.fill(cr, icons.fitted(mark_for(agent).path_data, size), _mark_color(theme, agent))
    cr.restore()


class LimitRings(Gtk.DrawingArea):
    """A tile's two limits around its agent's mark on the tile's tint (LimitRings.cs): 3 px rings 2 apart in a box of
    40 and more, 2 px rings 1 apart below; the mark 26/56 of the box."""

    DEFAULT_BOX = 56.0
    _MARK_SHARE = 26.0 / DEFAULT_BOX
    _SMALL_BOX = 40.0

    def __init__(self, theme: Theme, box: float = DEFAULT_BOX) -> None:
        super().__init__()
        self._theme = theme
        self._box = box
        self._agent = AgentKind.CLAUDE
        self._outer: Ring | None = None
        self._inner: Ring | None = None
        self._tint = TileColor.NONE
        self.set_content_width(round(box))
        self.set_content_height(round(box))
        self.set_can_target(False)
        self.set_draw_func(self._draw)
        theme.changed.connect(self.queue_draw)

    def show_limits(self, agent: AgentKind, outer: Ring | None, inner: Ring | None, tint: TileColor) -> None:
        self._agent, self._outer, self._inner, self._tint = agent, outer, inner, tint
        self.queue_draw()

    def _draw(self, _area: Gtk.DrawingArea, cr: Context, _width: int, _height: int) -> None:
        colors = self._theme.colors
        box = self._box
        stroke = 2.0 if box < self._SMALL_BOX else 3.0
        gap = 1.0 if box < self._SMALL_BOX else 2.0
        center = box / 2
        outer_radius = (box - stroke) / 2
        inner_radius = outer_radius - stroke - gap
        tint = tile_tints.tint(self._tint, colors.is_light)
        if tint is not None:
            cr.arc(center, center, outer_radius - stroke / 2, 0, 2 * math.pi)
            paint.set_color(cr, tint)
            cr.fill()
        for radius, ring in ((outer_radius, self._outer), (inner_radius, self._inner)):
            paint.stroke(cr, ring_arc.outline(center, radius, 1), colors.track_fill, stroke, round_caps=False)
            if ring is not None:
                level_color = {
                    RingLevel.CRITICAL: colors.critical,
                    RingLevel.CAUTION: colors.caution,
                    RingLevel.NORMAL: colors.accent_fill,
                }[ring.level]
                paint.stroke(cr, ring_arc.outline(center, radius, ring.percent / 100), level_color, stroke)
        mark = round(box * self._MARK_SHARE)
        draw_mark(cr, self._theme, self._agent, mark, center - mark / 2, center - mark / 2)


class AgentMarkView(Gtk.DrawingArea):
    """An agent's mark in its brand colour, or the text colour for a mark without one (AgentMarkView.cs)."""

    def __init__(self, theme: Theme, agent: AgentKind = AgentKind.CLAUDE, size: float = 40.0) -> None:
        super().__init__()
        self._theme = theme
        self._agent = agent
        self._size = size
        self.set_content_width(round(size))
        self.set_content_height(round(size))
        self.set_can_target(False)
        self.set_draw_func(lambda _a, cr, _w, _h: draw_mark(cr, self._theme, self._agent, self._size, 0, 0))
        theme.changed.connect(self.queue_draw)

    def set_agent(self, agent: AgentKind) -> None:
        if agent != self._agent:
            self._agent = agent
            self.queue_draw()


class MarkView(Gtk.DrawingArea):
    """The app's own mark (the robot), 16 px, in the accent text colour (MarkView.cs)."""

    _SIZE = 16

    def __init__(self, theme: Theme) -> None:
        super().__init__()
        self._theme = theme
        self.set_content_width(self._SIZE)
        self.set_content_height(self._SIZE)
        self.set_valign(Gtk.Align.CENTER)
        self.set_can_target(False)
        self.set_draw_func(
            lambda _a, cr, _w, _h: paint.fill(cr, icons.mark(self._SIZE), self._theme.colors.accent_text)
        )
        theme.changed.connect(self.queue_draw)
