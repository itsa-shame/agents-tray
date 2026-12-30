"""A finished session's row, a history tab and a page number (UI/Components/History/RecentRowView.xaml(.cs) and the
item templates of SearchView.xaml).

The row is the card's Recent and the session history's: the history glyph (a pin in the accent when pinned to the top
of Recent), title and details, the pin button (shown on hover; its place kept, so nothing shifts) and, in the card, the
resume button (a bar and a play triangle); in the session history a click on the glyph or the text resumes instead.
Resting the pointer on it shows its tip (the page's TipLayer). A tab is a folder's label and count over the selection
bar (a pin before a pinned folder; a right click opens its menu). A page number is a text button, the current one an
accent button; a gap is a "…".
"""

from __future__ import annotations

from functools import cache

from gi.repository import Gdk, Gtk, Pango

from agents_toolkit.design import icons
from agents_toolkit.presentation.history.items import PagerItem, RecentItem, SearchTabItem
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton, Glyph
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.tip_layer import TipLayer
from agents_toolkit.ui.widgets import hbox, label, on_click, on_hover, vbox

ROW_LEAD_COLUMN = 16
TAB_SPACING = 4
TAB_LINE_SPACING = 6
SELECTION_BAR_WIDTH = 16
SELECTION_BAR_HEIGHT = 3
ICON_BUTTON_SIZE = 28
_GLYPH_TOP = 3
_TEXT_GAP = 8
_DETAILS_TOP = 2

_CSS = """
.at-tab { padding: 6px 10px 2px 10px; border-radius: 4px; }
.at-selection-bar { background-color: @at_accent_fill; border-radius: 2px; }
.at-accent-glyph { color: @at_accent_fill; }
"""
"""What theme.py lacks: the tab's padding (TabPadding 10,6,10,2), the selection bar, a glyph in the accent fill."""


@cache
def _styles(display: Gdk.Display) -> Gtk.CssProvider:
    provider = Gtk.CssProvider()
    provider.load_from_string(_CSS)
    Gtk.StyleContext.add_provider_for_display(display, provider, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION + 1)
    return provider


def install_styles() -> None:
    """Adds this module's classes to the display's styles (once)."""
    display = Gdk.Display.get_default()
    if display is not None:
        _styles(display)


def _glyph(icon: str, css_class: str) -> Glyph:
    glyph = Glyph(icon)
    glyph.add_css_class(css_class)
    return glyph


def recent_row_view(theme: Theme, item: RecentItem, tips: TipLayer | None = None) -> Gtk.Widget:
    """A finished session's row (`recent:<session id>`, with `open` in the history, `pin` and, in the card, `resume`).
    `theme` keeps the card's row factories alike; the row takes its colours from the stylesheet."""
    del theme
    install_styles()
    row = item.row
    commands = item.commands
    line = hbox(0)
    line.set_name(f"recent:{row.session_id}")
    tag_model(line, item)
    line.add_css_class("at-row")
    line.add_css_class("at-hover")

    lead = hbox(0)
    lead.set_size_request(ROW_LEAD_COLUMN, -1)
    lead.set_hexpand(False)
    glyph = _glyph(icons.PIN, "at-accent-glyph") if row.is_pinned else _glyph(icons.HISTORY, "at-caption")
    glyph.set_halign(Gtk.Align.START)
    glyph.set_valign(Gtk.Align.START)
    glyph.set_margin_top(_GLYPH_TOP)
    lead.append(glyph)
    title = label(row.title, "at-body")
    details = label(row.details, "at-caption")
    details.set_margin_top(_DETAILS_TOP)
    text = vbox(0, title, details)
    text.set_hexpand(True)
    text.set_margin_end(_TEXT_GAP)
    opener = hbox(0, lead, text)
    opener.set_hexpand(True)
    if item.in_history:
        # In the history a click on the glyph or the text resumes; the buttons stay separate.
        opener.set_name("open")
        on_click(opener, lambda: commands.resume(row))
    line.append(opener)

    pin = CardButton(
        ButtonKind.ICON, icon=icons.PIN, name="pin", tooltip=item.pin_tip, on_click=lambda: commands.toggle_pin(row)
    )
    pin.set_valign(Gtk.Align.CENTER)
    line.append(pin)
    _show_on_hover(line, pin)
    if item.show_resume_button:
        resume = CardButton(
            ButtonKind.ICON,
            icon=icons.RESUME_BAR,
            name="resume",
            tooltip=item.t.resume,
            on_click=lambda: commands.resume(row),
        )
        resume.set_valign(Gtk.Align.CENTER)
        line.append(resume)
    if tips is not None:
        tips.register(line, lambda: row.tip)
    return line


def _show_on_hover(row: Gtk.Widget, button: Gtk.Widget) -> None:
    """The button is seen and takes clicks only while the pointer is on the row; its place is kept meanwhile."""

    def changed(hovered: bool) -> None:
        button.set_opacity(1.0 if hovered else 0.0)
        button.set_can_target(hovered)

    changed(False)
    on_hover(row, changed)


def tab_view(item: SearchTabItem) -> Gtk.Widget:
    """A tab (`history-tab:<folder>`, `history-tab:all`): a click selects it, a right click opens a folder's menu."""
    install_styles()
    tab = vbox(TAB_SPACING)
    tab.set_name("history-tab:" + (item.folder if item.folder is not None else "all"))
    tag_model(tab, item)
    tab.add_css_class("at-tab")
    tab.add_css_class("at-hover")
    if item.folder is not None:
        tab.set_tooltip_text(item.folder)
    pin = _glyph(icons.PIN, "at-caption")
    pin.set_visible(item.is_pinned)
    name = label(item.label, "at-body", ellipsize=Pango.EllipsizeMode.NONE)
    if item.is_selected:
        name.add_css_class("at-strong")
    count = label(item.count_text, "at-caption", "at-tertiary", ellipsize=Pango.EllipsizeMode.NONE)
    tab.append(hbox(TAB_LINE_SPACING, pin, name, count))
    bar = Gtk.Box()
    bar.add_css_class("at-selection-bar")
    bar.set_size_request(SELECTION_BAR_WIDTH, SELECTION_BAR_HEIGHT)
    bar.set_halign(Gtk.Align.CENTER)
    # Transparent unless selected, so nothing shifts.
    bar.set_opacity(1.0 if item.is_selected else 0.0)
    tab.append(bar)
    on_click(tab, lambda: item.select(item.folder))
    on_click(tab, lambda: item.menu(item.folder), button=3)
    return tab


def pager_item_view(item: PagerItem) -> Gtk.Widget:
    """A page number (`go(page)` on a click; the current one in the accent), or a gap."""
    if item.is_gap:
        gap = label(item.label, "at-body", "at-tertiary", xalign=0.5, ellipsize=Pango.EllipsizeMode.NONE)
        gap.set_valign(Gtk.Align.CENTER)
        return gap
    kind = ButtonKind.ACCENT if item.is_current else ButtonKind.TEXT
    button = CardButton(kind, text=item.label, on_click=lambda: item.go(item.page))
    button.set_size_request(ICON_BUTTON_SIZE, -1)
    button.set_valign(Gtk.Align.CENTER)
    return button
