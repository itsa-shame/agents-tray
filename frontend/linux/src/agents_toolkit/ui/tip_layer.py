"""A session row's tip, drawn by the app over the page (UI/Components/Tips/TipLayer.cs, HoverTip.cs, ITipHost.cs,
SessionTipView.xaml(.cs)).

`register(row, tip)` gives a row its tip: resting the pointer on the row for DELAY_MS shows the tip, leaving the row or
pressing a button on it hides it (HoverTip). The layer's widget is an overlay child of the page's Gtk.Overlay, over the
whole page and taking no input; the overlay does not measure it, so a tip never makes the page taller. The tip goes
under the row at the pointer, or above the row without room under it, always inside the layer (TipLayer.Place). The
tip is a fixed TIP_WIDTH wide card in sections (SessionTipView): the title in strong text (two lines at most),
agent · subscription · state, under a hairline the context (label, numbers, the bar), the prompts (two lines each), the
facts with their labels in a TIP_LABEL_COLUMN column, the folder; whatever does not fit ends in "…".

TipLayer is a plain object that owns its widget (`widget`), so its `show` and `hide` are not Gtk.Widget's.

A widget can also have a plain text tip (a subscription's tile and list line: the C# client's ToolTip), shown the same
way in a narrower card (TextTipView). GTK puts its own tooltip at the pointer for a widget taller than 48 px (GTK 4's
gtk_tooltip_position), which over a tile lays it on the tile's name, and libadwaita's tooltip lets that show through;
such a widget keeps its text as `tooltip-text` (the test engine reads it) with GTK's tooltip turned off.
"""

from __future__ import annotations

from collections.abc import Callable
from functools import cache

from gi.repository import Gdk, GLib, Gtk, Pango

from agents_toolkit.presentation.tips.models import EMPTY_TIP, SessionTip, TipFact
from agents_toolkit.ui.controls import Meter
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import fill, hbox, label, vbox

DELAY_MS = 500
"""How long the pointer rests on a row before its tip shows (HoverTip.Delay)."""
GAP = 4.0
EDGE = 8.0
POINTER_OFFSET = 24.0
TIP_WIDTH = 320
TIP_SECTION_SPACING = 10
TIP_LINE_SPACING = 2
TIP_BAR_SPACING = 4
TIP_PROMPT_SPACING = 4
TIP_COLUMN_SPACING = 10
TIP_LABEL_COLUMN = 110
TEXT_TIP_CHARS = 40
"""The widest a text tip's line grows, in characters, before it wraps."""
_TITLE_LINES = 2
_PROMPT_LINES = 2

_CSS = """
label.at-tip-text { font-size: 12px; color: @at_text_primary; }
label.at-tip-text.at-tip-warn { color: @at_critical; }
"""
"""What theme.py lacks: caption-size text in the primary colour (the values), critical when the context is full."""

type TipSource = Callable[[], SessionTip | str | None]
"""A widget's tip as it is now (read when the tip shows): a session's card, or plain text."""


@cache
def _styles(display: Gdk.Display) -> Gtk.CssProvider:
    provider = Gtk.CssProvider()
    provider.load_from_string(_CSS)
    Gtk.StyleContext.add_provider_for_display(display, provider, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION + 1)
    return provider


def _install_styles() -> None:
    display = Gdk.Display.get_default()
    if display is not None:
        _styles(display)


def _clamp(value: float, low: float, high: float) -> float:
    return max(low, min(value, high))


def _lines(text: str, lines: int, *classes: str) -> Gtk.Label:
    """A label that wraps up to `lines` lines, the last one ending in "…"."""
    widget = label(text, *classes, wrap=True)
    widget.set_ellipsize(Pango.EllipsizeMode.END)
    widget.set_lines(lines)
    return widget


def _value(text: str = "") -> Gtk.Label:
    """A value: caption size in the primary colour, one line."""
    return label(text, "at-tip-text")


class SessionTipView(Gtk.Box):
    """The tip's card; `show_tip` fills it with a session's tip."""

    def __init__(self, theme: Theme) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=TIP_SECTION_SPACING)
        self.add_css_class("at-tip")
        self.set_size_request(TIP_WIDTH, -1)
        self.set_can_target(False)

        self._title = _lines("", _TITLE_LINES, "at-body", "at-strong")
        self._subtitle = label("", "at-caption")
        line = Gtk.Box()
        line.add_css_class("at-divider")

        self._context_label = label("", "at-caption", "at-strong", ellipsize=Pango.EllipsizeMode.NONE)
        self._context_text = label("", "at-tip-text", xalign=1.0)
        self._context_text.set_hexpand(True)
        self._meter = Meter(theme)
        self._meter.set_hexpand(True)
        context = vbox(TIP_BAR_SPACING, hbox(TIP_COLUMN_SPACING, self._context_label, self._context_text), self._meter)

        self._prompts_label = label("", "at-caption", "at-strong")
        self._prompts = vbox(TIP_PROMPT_SPACING)
        self._prompts_section = vbox(TIP_LINE_SPACING, self._prompts_label, self._prompts)

        self._facts = vbox(TIP_LINE_SPACING)
        self._folder = label("", "at-caption", "at-tertiary", ellipsize=Pango.EllipsizeMode.MIDDLE)

        for section in (
            vbox(TIP_LINE_SPACING, self._title, self._subtitle),
            line,
            context,
            self._prompts_section,
            vbox(TIP_LINE_SPACING, self._facts, self._folder),
        ):
            self.append(section)

    def show_tip(self, tip: SessionTip) -> None:
        self._title.set_label(tip.title)
        self._subtitle.set_label(tip.subtitle)
        self._context_label.set_label(tip.context_label)
        self._context_text.set_label(tip.context_text)
        if tip.context_warn:
            self._context_text.add_css_class("at-tip-warn")
        else:
            self._context_text.remove_css_class("at-tip-warn")
        self._meter.set_value(tip.context_percent, tip.context_warn)
        self._meter.set_visible(tip.has_context)
        self._prompts_section.set_visible(tip.has_prompts)
        self._prompts_label.set_label(tip.prompts_label)
        fill(self._prompts, [_lines(prompt, _PROMPT_LINES, "at-tip-text") for prompt in tip.prompts])
        fill(self._facts, [_fact(fact) for fact in tip.facts])
        self._folder.set_label(tip.folder)


class TextTipView(Gtk.Box):
    """A plain text tip in the tip's card: the lines as given, each wrapping past TEXT_TIP_CHARS characters."""

    def __init__(self) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self.add_css_class("at-tip")
        self.set_can_target(False)
        self._text = label("", "at-tip-text", wrap=True)
        self._text.set_max_width_chars(TEXT_TIP_CHARS)
        # Natural width as the unwrapped line (up to TEXT_TIP_CHARS), not the longest word.
        self._text.set_natural_wrap_mode(Gtk.NaturalWrapMode.NONE)
        self.append(self._text)

    def show_text(self, text: str) -> None:
        """The text, the card as wide as its longest line (up to TEXT_TIP_CHARS): the layer's Gtk.Fixed gives a child
        only its minimum width, which for a wrapping label is a word or less."""
        self._text.set_label(text)
        self.set_size_request(-1, -1)
        natural = self.measure(Gtk.Orientation.HORIZONTAL, -1)[1]
        self.set_size_request(natural, -1)


def _fact(fact: TipFact) -> Gtk.Widget:
    """A labelled line: the label in a column TIP_LABEL_COLUMN wide, the value in the rest."""
    name = label(fact.label, "at-caption", "at-tertiary")
    name.set_size_request(TIP_LABEL_COLUMN, -1)
    name.set_max_width_chars(1)
    value = _value(fact.value)
    value.set_hexpand(True)
    return hbox(TIP_COLUMN_SPACING, name, value)


class TipLayer:
    """The tip layer of a page (C#'s ITipHost.Tips): `attach` it to the page's overlay, `register` its rows."""

    def __init__(self, theme: Theme) -> None:
        _install_styles()
        self.widget = Gtk.Fixed()
        """The layer itself: always shown (it needs a size to place a tip in), never a target of the pointer."""
        self.widget.set_can_target(False)
        self._session_view = SessionTipView(theme)
        self._text_view = TextTipView()
        for view in (self._session_view, self._text_view):
            view.set_visible(False)
            self.widget.put(view, 0, 0)
        self._view: Gtk.Widget = self._session_view
        """The view the tip shown is in."""
        self._owner: Gtk.Widget | None = None
        """The row whose tip is shown."""
        self._pending: tuple[Gtk.Widget, TipSource] | None = None
        """The row the pointer rests on, waiting for its tip, and where its tip comes from."""
        self._pointer_x = 0.0
        self._timer = 0

    def attach(self, overlay: Gtk.Overlay) -> None:
        """Lays the layer over the overlay's page (before the menu layer, which goes over it)."""
        overlay.add_overlay(self.widget)

    def register(self, widget: Gtk.Widget, tip: TipSource) -> None:
        """HoverTip.Tip: `widget` shows `tip()` after the pointer rests on it, hides it when the pointer leaves or
        presses (or the widget goes away)."""

        def entered(motion: Gtk.EventControllerMotion, x: float, _y: float) -> None:
            owner = motion.get_widget()
            if owner is not None:
                self._start(owner, tip, x)

        def moved(motion: Gtk.EventControllerMotion, x: float, _y: float) -> None:
            pending = self._pending
            if pending is not None and pending[0] is motion.get_widget():
                self._pointer_x = x

        def left(motion: Gtk.EventControllerMotion) -> None:
            self._stop(motion.get_widget())

        def pressed(gesture: Gtk.GestureClick, _presses: int, _x: float, _y: float) -> None:
            self._stop(gesture.get_widget())

        def unmapped(owner: Gtk.Widget) -> None:
            self._stop(owner)

        motion = Gtk.EventControllerMotion()
        motion.connect("enter", entered)
        motion.connect("motion", moved)
        motion.connect("leave", left)
        widget.add_controller(motion)
        press = Gtk.GestureClick()
        press.set_button(0)
        press.set_propagation_phase(Gtk.PropagationPhase.CAPTURE)
        press.connect("pressed", pressed)
        widget.add_controller(press)
        widget.connect("unmap", unmapped)

    def show(self, tip: SessionTip | str, owner: Gtk.Widget, pointer_x: float) -> None:
        """Shows `tip` for `owner` (a widget somewhere under the layer's overlay), the pointer at `pointer_x` on it."""
        self._owner = owner
        self._view.set_visible(False)
        self._view = self._text_view if isinstance(tip, str) else self._session_view
        # Shown first: GTK measures a hidden widget as 0 wide, and the text view sizes itself from its measure.
        self._view.set_visible(True)
        if isinstance(tip, str):
            self._text_view.show_text(tip)
        else:
            self._session_view.show_tip(tip)
        if not self._place(owner, pointer_x):
            self.hide(owner)

    def hide(self, owner: Gtk.Widget | None) -> None:
        """Hides the tip if `owner`'s is the one shown."""
        if owner is not None and owner is self._owner:
            self._owner = None
            self._view.set_visible(False)

    def _place(self, owner: Gtk.Widget, pointer_x: float) -> bool:
        """Under the row at the pointer, or above it without room under it, inside the layer; False when the row is
        not under the layer (or the layer has no size)."""
        width, height = self.widget.get_width(), self.widget.get_height()
        found, bounds = owner.compute_bounds(self.widget)
        if not found or width <= 0 or height <= 0:
            return False
        minimum, natural, _, _ = self._view.measure(Gtk.Orientation.HORIZONTAL, -1)
        # A session's card is TIP_WIDTH wide (its labels wrap within it); a text tip as wide as its lines.
        view_width = max(TIP_WIDTH, minimum) if self._view is self._session_view else natural
        view_height = self._view.measure(Gtk.Orientation.VERTICAL, view_width)[0]
        row_left, row_top = bounds.get_x(), bounds.get_y()
        left = _clamp(row_left + pointer_x - POINTER_OFFSET, EDGE, max(EDGE, width - view_width - EDGE))
        below = row_top + bounds.get_height() + GAP
        top = below if below + view_height <= height - EDGE else max(EDGE, row_top - view_height - GAP)
        self.widget.move(self._view, left, top)
        return True

    def _start(self, owner: Gtk.Widget, tip: TipSource, pointer_x: float) -> None:
        self._cancel_timer()
        self._pending = (owner, tip)
        self._pointer_x = pointer_x
        self._timer = GLib.timeout_add(DELAY_MS, self._on_timer)

    def _stop(self, owner: Gtk.Widget | None) -> None:
        pending = self._pending
        if pending is not None and pending[0] is owner:
            self._pending = None
            self._cancel_timer()
        self.hide(owner)

    def _cancel_timer(self) -> None:
        if self._timer:
            GLib.source_remove(self._timer)
            self._timer = 0

    def _on_timer(self) -> bool:
        self._timer = 0
        pending = self._pending
        self._pending = None
        if pending is not None:
            owner, source = pending
            tip = source()
            if tip and tip != EMPTY_TIP and owner.get_mapped():
                self.show(tip, owner, self._pointer_x)
        return GLib.SOURCE_REMOVE
