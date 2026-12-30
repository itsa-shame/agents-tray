"""The theme as CSS: every colour token a named colour, the card's type and controls as classes.

In place of UI/Design/ThemeResources.cs (MAUI resources) and Resources/Styles.xaml (sizes, type ramp, buttons). Widgets
take their colours from the CSS where GTK draws them, and from `Theme.colors` where they draw themselves (rings, marks).
"""

from __future__ import annotations

from gi.repository import Gdk, Gtk

from agents_toolkit.design import palette
from agents_toolkit.design.theme_colors import ThemeColors, tokens
from agents_toolkit.events import Signal
from agents_toolkit.presentation.platform import ThemeInfo

_CLASSES = """
window.at-transparent { background: transparent; }
.at-surface { background-color: @at_surface_solid; border-radius: 8px; }
.at-panel { background-color: @at_surface_solid; }
label { color: @at_text_primary; }
.at-body { font-size: 14px; color: @at_text_primary; }
.at-strong { font-weight: bold; }
.at-caption { font-size: 12px; color: @at_text_secondary; }
.at-tertiary { color: @at_text_tertiary; }
.at-title-bar { font-size: 12px; color: @at_text_primary; }
.at-subtitle { font-size: 20px; font-weight: bold; color: @at_text_primary; }
.at-critical { color: @at_critical; }
.at-accent-text { color: @at_accent_text; }
.at-divider { background-color: @at_divider; min-height: 1px; min-width: 1px; }
.at-row { border-radius: 4px; padding: 6px 10px; }
.at-primary { color: @at_text_primary; }
.at-caution { color: @at_caution; }
.at-tile { border-radius: 4px; padding: 3px 4px 2px 4px; }
.at-tile.at-icon-tile { padding: 2px 2px 1px 2px; }
.at-list-line { border-radius: 4px; padding: 4px 6px; }
.at-selection-bar { background-color: @at_accent_fill; border-radius: 2px; min-height: 3px; min-width: 16px; }
.at-section-header { min-height: 28px; padding: 0 10px; }
.at-hover:hover { background-color: @at_subtle_fill_hover; }
.at-selected { background-color: @at_selection_fill; }
.at-tip { background-color: @at_surface_solid; border: 1px solid @at_surface_stroke; border-radius: 8px;
          padding: 10px 16px; }
.at-menu { background-color: @at_surface_solid; border: 1px solid @at_surface_stroke; border-radius: 8px;
           padding: 4px; }
.at-key-cap { border: 1px solid @at_divider; background-color: @at_control_fill; border-radius: 4px;
              padding: 1px 6px; }
.at-table { border: 1px solid @at_control_stroke; background-color: @at_control_fill; border-radius: 4px; }
entry.at-field, text.at-field { background-color: @at_control_fill; color: @at_text_primary; font-size: 14px;
              border: 1px solid @at_control_stroke; border-radius: 4px; min-height: 32px; }
button.at-btn { all: unset; border-radius: 4px; min-height: 32px; padding: 0 12px; font-size: 14px;
                color: @at_text_primary; }
button.at-btn label { color: inherit; font-size: inherit; }
button.at-btn:focus-visible { outline: 1px solid @at_accent_fill; outline-offset: -1px; }
button.at-btn.at-accent, button.at-btn.at-icon-accent { background-color: @at_accent_fill; color: @at_text_on_accent; }
button.at-btn.at-accent:hover, button.at-btn.at-icon-accent:hover { background-color: @at_accent_fill_hover; }
button.at-btn.at-standard { background-color: @at_control_fill; border: 1px solid @at_control_stroke; }
button.at-btn.at-standard:hover { background-color: @at_control_fill_hover; }
button.at-btn.at-danger { background-color: @at_critical; color: @at_text_on_accent; }
button.at-btn.at-icon, button.at-btn.at-icon-accent { min-width: 28px; min-height: 28px; padding: 0; }
button.at-btn.at-icon { color: @at_text_secondary; }
button.at-btn.at-icon:hover { background-color: @at_subtle_fill_hover; color: @at_text_primary; }
button.at-btn.at-text { min-height: 28px; padding: 0 8px; font-size: 12px; color: @at_accent_text; }
button.at-btn.at-text:hover { background-color: @at_subtle_fill_hover; }
button.at-btn:disabled { color: @at_text_disabled; }
button.at-btn.at-accent:disabled, button.at-btn.at-danger:disabled, button.at-btn.at-standard:disabled {
    background-color: @at_control_fill; }
scrollbar slider { min-width: 4px; min-height: 4px; }
"""


def css_name(token: str) -> str:
    """SurfaceFill → at_surface_fill."""
    snake = "".join(f"_{c.lower()}" if c.isupper() else c for c in token)
    return "at" + snake


def stylesheet(colors: ThemeColors) -> str:
    """The theme's CSS: the tokens as @define-color, the solid surface (opaque without acrylic), the classes."""
    defines = [f"@define-color {css_name(token)} {color.css()};" for token, color in tokens(colors)]
    defines.append(f"@define-color at_surface_solid {colors.surface_fill.with_alpha(255).css()};")
    return "\n".join(defines) + "\n" + _CLASSES


class Theme:
    """The colours now; `changed` fires after a new theme was applied (CSS replaced, widgets asked to redraw)."""

    def __init__(self, info: ThemeInfo) -> None:
        self.info = info
        self.colors = palette.for_theme(info.light_apps, info.transparency, info.accent)
        self.changed = Signal()
        self._provider = Gtk.CssProvider()
        display = Gdk.Display.get_default()
        if display is not None:
            Gtk.StyleContext.add_provider_for_display(
                display, self._provider, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION + 1
            )
        self._provider.load_from_string(stylesheet(self.colors))

    def apply(self, info: ThemeInfo) -> None:
        self.info = info
        self.colors = palette.for_theme(info.light_apps, info.transparency, info.accent)
        self._provider.load_from_string(stylesheet(self.colors))
        self.changed.emit()
