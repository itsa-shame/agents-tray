"""The settings' look (Resources/Styles.xaml: the settings' sizes, TreeRow, Table, TableLine, TreeForm, KeyCap,
SectionTitle; UI/Common/Controls/MatchLabel.cs).

A few CSS classes over the theme's (ui/theme.py), the margins and column widths as named numbers, and builders for
the pieces every page repeats: labels a search marks, tables (toolbar, column headers, rows of cells side by side,
the selection fill under the hover fill), the form under a table and its buttons.
"""

from __future__ import annotations

from collections.abc import Callable, Sequence

from gi.repository import Gdk, Gtk, Pango

from agents_toolkit.ui.automation import tag_state
from agents_toolkit.ui.controls import ButtonKind, CardButton, Glyph
from agents_toolkit.ui.widgets import hbox, label, margins, on_click, vbox

type Margin = tuple[int, int, int, int]
"""XAML's Thickness: left, top, right, bottom."""

# The frame (SettingsView.Arrange, window layout).
NAV_WIDTH = 220
NAV_PADDING: Margin = (0, 8, 0, 8)
QUERY_MARGIN: Margin = (8, 0, 8, 8)
CONTENT_PADDING: Margin = (24, 8, 0, 8)
PAGE_PADDING: Margin = (0, 0, 16, 0)
CRUMBS_MARGIN: Margin = (0, 0, 0, 8)
CRUMB_SPACING = 6
CONTROL_HEIGHT = 32
FOOTER_PADDING: Margin = (16, 12, 16, 12)
FOOTER_BUTTON_WIDTH = 88
FOOTER_BUTTON_SPACING = 8
TREE_CHEVRON_PADDING: Margin = (8, 5, 6, 5)
TREE_TITLE_PADDING: Margin = (0, 5, 8, 5)
TREE_INDENT = 16
LINK_SPACING = 2

# The pages.
FORM_LABEL_SPACING = 12
FORM_MARGIN: Margin = (0, 4, 0, 0)
SELECT_WIDTH = 200
SECTION_MARGIN: Margin = (0, 12, 0, 4)
HELP_MARGIN: Margin = (0, 0, 0, 6)
EDITOR_MARGIN: Margin = (0, 8, 0, 0)
NESTED_MARGIN: Margin = (28, 0, 0, 0)
"""A choice under the one it needs."""
FIELD_LABEL_MARGIN: Margin = (0, 12, 0, 4)
FORM_BUTTONS_MARGIN: Margin = (0, 16, 0, 0)
FORM_BUTTON_WIDTH = 96
FORM_BUTTON_SPACING = 8
TREE_FORM_MARGIN: Margin = (0, 12, 0, 6)

# The tables.
TABLE_LABEL_MARGIN: Margin = (0, 16, 0, 6)
TABLE_TOOLBAR_PADDING = 2
TABLE_TOOLBAR_SPACING = 2
TABLE_CELL_PADDING: Margin = (8, 6, 8, 6)
TABLE_EMPTY_MARGIN: Margin = (0, 28, 0, 28)
TABLE_HELP_MARGIN: Margin = (0, 8, 0, 0)
SHOWN_COLUMN = 72
AGENT_COLUMN = 112
COLOR_COLUMN = 96
DEFAULT_COLUMN = 112
PLAN_COLUMN = 160
METHOD_COLUMN = 136
VERSION_COLUMN = 84
PLUGIN_COLUMN = 150
"""The Method page's plugin column: its state, or "Install Plugin"."""
BUTTON_HEIGHT = CONTROL_HEIGHT + 2
"""A standard button's height: 32 inside its 1 px border (ui/theme.py, button.at-btn.at-standard)."""
TABLE_ACTION_ROW_HEIGHT = BUTTON_HEIGHT + TABLE_CELL_PADDING[1] + TABLE_CELL_PADDING[3]
"""A row of the Method page: as high as one with its "Install Plugin" button and the cell padding, so rows with a state
text or a dash line up with it."""
METHOD_ICON_SIZE = 16
ARGUMENTS_COLUMN = 220
TOKEN_NAME_COLUMN = 130
TOKEN_RIGHTS_COLUMN = 190
FLAG_COLUMN = 240
ADD_PICKER_WIDTH = 210
ADD_PICKER_LIST_CHARS = 64
"""AddPickerListWidth (520) in characters: an add picker's list keeps long options readable."""

_CSS = """
.at-match { background-color: @at_accent_area; }
.at-secondary { color: @at_text_secondary; }
.at-glyph { color: @at_text_secondary; }
.at-match-ring > button { box-shadow: inset 0 0 0 2px @at_accent_fill; }
.at-tree-form { border: 1px solid @at_control_stroke; background-color: @at_control_fill; border-radius: 4px;
                padding: 12px; }
.at-key-cap.at-recording { border-color: @at_accent_fill; }
"""

# The provider per display, added once (the theme's named colours resolve through the display's cascade).
_PROVIDERS: dict[str, Gtk.CssProvider] = {}


def install_style() -> None:
    """Adds the settings' classes to the default display, once."""
    display = Gdk.Display.get_default()
    if display is None or display.get_name() in _PROVIDERS:
        return
    provider = Gtk.CssProvider()
    provider.load_from_string(_CSS)
    Gtk.StyleContext.add_provider_for_display(display, provider, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION + 2)
    _PROVIDERS[display.get_name()] = provider


def spaced[W: Gtk.Widget](widget: W, margin: Margin) -> W:
    margins(widget, *margin)
    return widget


def toggle_class(widget: Gtk.Widget, css_class: str, on: bool) -> None:
    if on:
        widget.add_css_class(css_class)
    else:
        widget.remove_css_class(css_class)


def set_match(widget: Gtk.Widget, on: bool) -> None:
    """MatchLabel.IsMatch: the accent area behind a label a search hit; the test engine reads it as `isMatch`."""
    toggle_class(widget, "at-match", on)
    tag_state(widget, lambda: {"isMatch": on})


def match_label(*classes: str, wrap: bool = False, name: str | None = None) -> Gtk.Label:
    """A label a search can mark; it hugs its text, so the mark covers only the words."""
    widget = label("", *classes, wrap=wrap, name=name)
    widget.set_halign(Gtk.Align.START)
    return widget


def section_title(name: str | None = None) -> Gtk.Label:
    """SectionTitle (TypeBodyStrong) a search can mark, with SettingsSectionMargin."""
    return spaced(match_label("at-body", "at-strong", name=name), SECTION_MARGIN)


def caption(margin: Margin = (0, 0, 0, 0), *classes: str, name: str | None = None) -> Gtk.Label:
    """A wrapping caption (TypeCaption, LineBreakMode WordWrap)."""
    return spaced(label("", "at-caption", *classes, wrap=True, name=name), margin)


def match_caption(margin: Margin = (0, 0, 0, 0), name: str | None = None) -> Gtk.Label:
    """A wrapping caption a search can mark (the help under a table). It takes the page's width: a wrapping label that
    hugs its text gets GTK's guess of a paragraph's width and breaks its lines well short of the table's edge."""
    widget = match_label("at-caption", wrap=True, name=name)
    widget.set_halign(Gtk.Align.FILL)
    return spaced(widget, margin)


def glyph(icon: str) -> Glyph:
    """A stand-alone glyph in the secondary text colour (Glyph.cs)."""
    widget = Glyph(icon)
    widget.add_css_class("at-glyph")
    return widget


def field_row(caption_label: Gtk.Label, control: Gtk.Widget) -> Gtk.Box:
    """A form line: its label, then the control (Grid Auto,Auto with FormLabelSpacing, SettingsFormMargin)."""
    caption_label.set_valign(Gtk.Align.CENTER)
    return spaced(hbox(FORM_LABEL_SPACING, caption_label, control), FORM_MARGIN)


def form_button(
    kind: ButtonKind, action: Callable[[], None], name: str | None = None, width: int = FORM_BUTTON_WIDTH
) -> CardButton:
    """A form's or the footer's button, at least `width` wide (FormButtonWidth, FooterButtonWidth)."""
    button = CardButton(kind, on_click=action, name=name)
    button.set_size_request(width, -1)
    return button


def tree_form(*children: Gtk.Widget) -> Gtk.Box:
    """TreeForm: a control-filled box with a hairline under a table (a new subscription's form)."""
    form = vbox(0, *children)
    form.add_css_class("at-tree-form")
    return spaced(form, TREE_FORM_MARGIN)


def table(*children: Gtk.Widget) -> Gtk.Box:
    """Table: a hairline box around the toolbar, the headers and the rows."""
    box = vbox(0, *children)
    box.add_css_class("at-table")
    box.set_overflow(Gtk.Overflow.HIDDEN)
    return box


def table_line() -> Gtk.Widget:
    """TableLine: a line across the table between its toolbar, headers and rows."""
    line = Gtk.Box()
    line.add_css_class("at-divider")
    return line


def toolbar(*children: Gtk.Widget) -> Gtk.Box:
    bar = hbox(TABLE_TOOLBAR_SPACING, *children)
    margins(bar, *(TABLE_TOOLBAR_PADDING,) * 4)
    return bar


def cell_label(*classes: str, ellipsize: Pango.EllipsizeMode = Pango.EllipsizeMode.END) -> Gtk.Label:
    """A cell's one-line text: it asks for no width of its own, so the column's width holds."""
    widget = label("", "at-body", *classes, ellipsize=ellipsize)
    widget.set_max_width_chars(1)
    return widget


def wrapping_cell_label(*classes: str) -> Gtk.Label:
    """A cell's text that goes on in a second line instead of ending in "…"; the column's width holds here too."""
    widget = label("", "at-body", *classes, wrap=True)
    widget.set_max_width_chars(1)
    return widget


def cell(
    content: Gtk.Widget,
    width: int | None = None,
    name: str | None = None,
    on_tap: Callable[[], None] | None = None,
) -> Gtk.Box:
    """A cell padded like TableCellPadding: `width` wide, or taking the rest of the row (None). Cells sit side by side,
    not nested, so a tap reaches only one of them."""
    box = Gtk.Box()
    spaced(content, TABLE_CELL_PADDING)
    content.set_hexpand(True)
    content.set_valign(Gtk.Align.CENTER)
    box.append(content)
    if width is None:
        box.set_hexpand(True)
    else:
        box.set_size_request(width, -1)
        box.set_hexpand(False)
    if name:
        box.set_name(name)
    if on_tap is not None:
        on_click(box, on_tap)
    return box


def row(
    cells: Sequence[Gtk.Widget],
    *,
    selected: bool = False,
    name: str | None = None,
    tooltip: str | None = None,
    hover: bool = True,
) -> Gtk.Box:
    """TreeRow: the cells over the hover fill, over the selection fill (square, edge to edge); `hover` False for a
    row of editors (a flag, a variable), which has the selection fill only."""
    inner = hbox(0, *cells)
    if hover:
        inner.add_css_class("at-hover")
    inner.set_hexpand(True)
    outer = Gtk.Box()
    outer.append(inner)
    toggle_class(outer, "at-selected", selected)
    if name:
        outer.set_name(name)
    if tooltip:
        outer.set_tooltip_text(tooltip)
    return outer


def empty_note(name: str | None = None) -> Gtk.Label:
    """An empty table's text, centred in the tertiary colour (TableEmptyMargin)."""
    note = label("", "at-body", "at-tertiary", xalign=0.5, name=name)
    note.set_halign(Gtk.Align.CENTER)
    return spaced(note, TABLE_EMPTY_MARGIN)


class Header:
    """A table's column headers: captions padded like the rows' cells, so the columns line up."""

    def __init__(self, widths: Sequence[int | None]) -> None:
        self._labels = tuple(cell_label() for _ in widths)
        for caption_label in self._labels:
            caption_label.remove_css_class("at-body")
            caption_label.add_css_class("at-caption")
        self.widget = hbox(0, *(cell(text, width) for text, width in zip(self._labels, widths, strict=True)))

    def set_texts(self, *texts: str) -> None:
        for caption_label, text in zip(self._labels, texts, strict=True):
            caption_label.set_label(text)
