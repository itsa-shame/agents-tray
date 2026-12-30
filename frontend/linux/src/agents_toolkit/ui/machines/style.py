"""The look of remote agents' screens over the theme's (the Windows client's Resources/Theme.xaml: SuccessBrush,
StateBrush, OutputBox, OutputText, the step header): a state's colour by its level, the run's output box in a
monospace font, the step header's numbers, a framed box for a note. Added once per display."""

from __future__ import annotations

from functools import cache

from gi.repository import Gdk, Gtk

from agents_toolkit.presentation.state_level import StateLevel

_CSS = """
.at-success { color: @at_success; }
.at-state-normal { color: @at_text_primary; }
.at-state-busy { color: @at_accent_text; }
.at-state-caution { color: @at_caution; }
.at-state-critical { color: @at_critical; }
.at-output { border: 1px solid @at_control_stroke; background-color: @at_control_fill; border-radius: 4px; }
.at-mono { font-family: monospace; font-size: 12px; color: @at_text_primary; }
.at-note-box { border: 1px solid @at_control_stroke; background-color: @at_control_fill; border-radius: 4px;
               padding: 10px 12px; }
.at-step-number { border: 1px solid @at_control_stroke; border-radius: 10px; min-width: 20px; min-height: 20px;
                  font-size: 12px; }
.at-step-number.at-step-current { background-color: @at_accent_fill; color: @at_text_on_accent;
                                  border-color: @at_accent_fill; }
.at-step-number.at-step-done { border-color: @at_accent_fill; color: @at_accent_text; }
.at-faint { opacity: 0.55; }
"""

_LEVEL_CLASSES = {
    StateLevel.NORMAL: "at-state-normal",
    StateLevel.BUSY: "at-state-busy",
    StateLevel.CAUTION: "at-state-caution",
    StateLevel.CRITICAL: "at-state-critical",
}


@cache
def _styles(display: Gdk.Display) -> Gtk.CssProvider:
    provider = Gtk.CssProvider()
    provider.load_from_string(_CSS)
    Gtk.StyleContext.add_provider_for_display(display, provider, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION + 3)
    return provider


def install_styles() -> None:
    """Adds this module's classes to the display's styles (once)."""
    display = Gdk.Display.get_default()
    if display is not None:
        _styles(display)


def show_level(widget: Gtk.Widget, level: StateLevel) -> None:
    """The state's colour: the level's class on, the others off (StateBrush)."""
    for other, css_class in _LEVEL_CLASSES.items():
        if other is level:
            widget.add_css_class(css_class)
        else:
            widget.remove_css_class(css_class)
