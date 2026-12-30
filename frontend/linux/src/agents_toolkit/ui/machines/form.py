"""The pieces remote agents' windows share (the Windows client's Resources/Theme.xaml: WizardPadding, FormLabelColumn,
PortWidth, PatternsHeight, StepHeaderSpacing, FormRowMargin, RunResultMargin, OutputBox, OutputText; TypeWrap): a
wrapping text that takes the width it is given, a monospace text, a form's two columns, a box of output that scrolls,
and the windows' footer.
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk, Pango

from agents_toolkit.ui.controls import ButtonKind, CardButton
from agents_toolkit.ui.settings.layout import (
    FOOTER_BUTTON_SPACING,
    FOOTER_BUTTON_WIDTH,
    FOOTER_PADDING,
    FORM_LABEL_SPACING,
    Margin,
    form_button,
    spaced,
    table_line,
)
from agents_toolkit.ui.widgets import hbox, label, vbox

WIZARD_PADDING: Margin = (24, 16, 24, 8)
FORM_LABEL_COLUMN = 170
FORM_ROW_SPACING = 6
FORM_ROW_MARGIN: Margin = (0, 6, 0, 0)
PORT_WIDTH = 90
PATTERNS_HEIGHT = 120
STEP_HEADER_SPACING = 18
RUN_RESULT_MARGIN: Margin = (0, 0, 0, 8)
OUTPUT_PADDING: Margin = (8, 6, 8, 6)
LISTING_LINES = 6
"""A listing of more lines than this scrolls in a box of PatternsHeight."""


def wrapped(*classes: str, name: str | None = None, expand: bool = False) -> Gtk.Label:
    """A text that wraps at the width it is given (TypeWrap): it asks for no width of its own, so a long one never
    widens the window; `expand` in a form's value column."""
    widget = label("", *classes, wrap=True, name=name)
    widget.set_max_width_chars(1)
    widget.set_halign(Gtk.Align.FILL)
    widget.set_hexpand(expand)
    return widget


def mono(name: str | None = None, *, wrap: bool = False) -> Gtk.Label:
    """A selectable monospace text (OutputText): a fingerprint, a command's raw words, git's rules. GTK selects a
    selectable text whole when the focus passes through it; the selection goes when the focus leaves."""
    widget = Gtk.Label(xalign=0.0, yalign=0.0, selectable=True)
    widget.add_css_class("at-mono")
    unselect_on_blur(widget)
    if wrap:
        widget.set_wrap(True)
        widget.set_wrap_mode(Pango.WrapMode.WORD_CHAR)
        widget.set_max_width_chars(1)
        widget.set_hexpand(True)
    if name:
        widget.set_name(name)
    return widget


def listing_box(content: Gtk.Label) -> Gtk.Widget:
    """OutputBox around a listing: as high as its lines up to LISTING_LINES, past that a box of PatternsHeight that
    scrolls (a scrolled window sized by its content cut a wrapping listing short)."""
    if content.get_text().count("\n") < LISTING_LINES:
        spaced(content, OUTPUT_PADDING)
        frame = Gtk.Box()
        frame.append(content)
        frame.add_css_class("at-output")
        return frame
    return output_box(content, fixed=True)


def output_box(content: Gtk.Widget, max_height: int = PATTERNS_HEIGHT, *, fixed: bool = False) -> Gtk.ScrolledWindow:
    """OutputBox: a framed box that scrolls its content; as high as the content up to `max_height`, or always that
    high (`fixed`: a text box to type into)."""
    spaced(content, OUTPUT_PADDING)
    scroll = Gtk.ScrolledWindow()
    # A listing wraps and grows to its natural height; only a box to type into scrolls sideways.
    scroll.set_policy(Gtk.PolicyType.AUTOMATIC if fixed else Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
    scroll.set_child(content)
    scroll.add_css_class("at-output")
    scroll.set_max_content_height(max_height)
    if fixed:
        scroll.set_min_content_height(max_height)
    else:
        scroll.set_propagate_natural_height(True)
    return scroll


def page_scroll(content: Gtk.Widget) -> Gtk.ScrolledWindow:
    """A window's page that scrolls vertically, padded like the wizard. It does not scroll to the focused control by
    itself: a focus given while wrapped texts were still taking their height left the page scrolled past its top."""
    scroll = Gtk.ScrolledWindow()
    scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
    scroll.set_child(spaced(content, WIZARD_PADDING))
    viewport = scroll.get_child()
    if isinstance(viewport, Gtk.Viewport):
        viewport.set_scroll_to_focus(False)
    scroll.set_vexpand(True)
    return scroll


def form_grid() -> Gtk.Grid:
    """A form's two columns: the labels (FormLabelColumn wide) and the controls."""
    return Gtk.Grid(row_spacing=FORM_ROW_SPACING, column_spacing=FORM_LABEL_SPACING)


def field_label(*, top: bool = False) -> Gtk.Label:
    """A form's label in its fixed column; long ones wrap there. `top`: aligned with a list's first line."""
    widget = label("", "at-body", wrap=True)
    widget.set_max_width_chars(1)
    widget.set_size_request(FORM_LABEL_COLUMN, -1)
    widget.set_valign(Gtk.Align.START if top else Gtk.Align.CENTER)
    if top:
        widget.set_margin_top(6)
    return widget


def footer(start: Gtk.Widget | None, *end: Gtk.Widget) -> Gtk.Box:
    """A window's footer under a line: `start` on the left, the rest on the right."""
    right = hbox(FOOTER_BUTTON_SPACING, *end)
    right.set_halign(Gtk.Align.END)
    right.set_hexpand(True)
    row = hbox(0, *((start,) if start is not None else ()), right)
    return vbox(0, table_line(), spaced(row, FOOTER_PADDING))


def footer_button(kind: ButtonKind, action: Callable[[], None], name: str) -> CardButton:
    """A footer's button, at least FooterButtonWidth wide."""
    return form_button(kind, action, name, FOOTER_BUTTON_WIDTH)


def unselect_on_blur(label: Gtk.Label) -> None:
    """A selectable text the mouse selects, which the keyboard's focus passes by: GTK gives a selectable label the
    focus and selects its text when the focus moves through it (a step that hid the focused control showed the
    fingerprint selected). Its selection goes when it loses the focus a click gave it."""
    label.set_focusable(False)

    def changed(widget: Gtk.Label, _spec: object) -> None:
        if not widget.has_focus():
            widget.select_region(0, 0)

    label.connect("notify::has-focus", changed)
