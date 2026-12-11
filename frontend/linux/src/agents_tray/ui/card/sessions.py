"""A running session in the card (UI/Components/Card/CardPage.xaml: the session row template).

Status dot (working: accent, waiting: caution, else tertiary), title and details, the context gauge on the right; on
hover the gauge gives way to the buttons (go to the window, open the folder, stop). A click on the text goes to the
session's window.
"""

from __future__ import annotations

from collections.abc import Callable
from typing import Protocol

from gi.repository import Gtk

from agents_tray.design import icons
from agents_tray.design.rgba import Rgba
from agents_tray.presentation.card.items import SessionItem
from agents_tray.presentation.tips.models import SessionTip
from agents_tray.ui.automation import tag_model
from agents_tray.ui.controls import ButtonKind, CardButton, Meter
from agents_tray.ui.theme import Theme
from agents_tray.ui.widgets import Dot, hbox, label, margins, on_click, on_hover, vbox

ROW_LEAD_COLUMN = 16
SESSION_ASIDE_COLUMN = 84
SESSION_GAUGE_WIDTH = 64


class TipRegistry(Protocol):
    """The tip layer of the page a widget lives in: hovering the widget shows its tip (a session's card, or plain text)
    after a moment."""

    def register(self, widget: Gtk.Widget, tip: Callable[[], SessionTip | str | None]) -> None: ...


def session_row(theme: Theme, item: SessionItem, tips: TipRegistry | None) -> Gtk.Widget:
    row = item.row
    t = item.t
    line = hbox(0)
    line.set_name(f"session:{row.session_id}")
    tag_model(line, item)
    line.add_css_class("at-row")
    line.add_css_class("at-hover")

    def dot_color() -> Rgba:
        colors = theme.colors
        return colors.accent_fill if row.working else colors.caution if row.waiting else colors.text_tertiary

    dot = Dot(8, dot_color)
    dot.set_valign(Gtk.Align.START)
    dot.set_halign(Gtk.Align.START)
    margins(dot, 0, 6, 0, 0)
    lead = Gtk.Box()
    lead.set_size_request(ROW_LEAD_COLUMN, -1)
    lead.append(dot)
    line.append(lead)

    text = vbox(0, label(row.title, "at-body"), margins(label(row.details, "at-caption"), top=2))
    text.set_hexpand(True)
    margins(text, 0, 0, 8, 0)
    on_click(text, lambda: item.commands.focus(row))
    line.append(text)

    aside = Gtk.Stack()
    aside.set_size_request(SESSION_ASIDE_COLUMN, -1)
    gauge = vbox(0)
    gauge.set_size_request(SESSION_GAUGE_WIDTH, -1)
    gauge.set_halign(Gtk.Align.END)
    gauge.set_valign(Gtk.Align.CENTER)
    percent = label(row.percent_text, "at-body", xalign=1.0)
    if row.warn:
        percent.add_css_class("at-critical")
    gauge.append(percent)
    if row.has_percent:
        meter = Meter(theme)
        meter.set_value(row.percent, row.warn)
        margins(meter, top=4)
        gauge.append(meter)
    actions = hbox(0)
    actions.set_halign(Gtk.Align.END)
    actions.set_valign(Gtk.Align.CENTER)
    # A server's session: its folder is the server's, its terminal here (if any) a local runner's: the row offers only
    # Stop, and a click on its text attaches a terminal again or brings that one forward.
    if row.is_local:
        actions.append(
            CardButton(ButtonKind.ICON, icon=icons.WINDOW, name="focus", tooltip=t.go_to_window,
                       on_click=lambda: item.commands.focus(row))
        )  # fmt: skip
        actions.append(
            CardButton(ButtonKind.ICON, icon=icons.FOLDER, name="open-folder", tooltip=t.open_folder,
                       on_click=lambda: item.commands.open_folder(row.cwd))
        )  # fmt: skip
    actions.append(
        CardButton(ButtonKind.ICON, icon=icons.STOP, name="stop", tooltip=t.stop_session,
                   on_click=lambda: item.commands.stop(row))
    )  # fmt: skip
    aside.add_named(gauge, "gauge")
    aside.add_named(actions, "actions")
    aside.set_visible_child_name("gauge")
    line.append(aside)
    on_hover(line, lambda hovered: aside.set_visible_child_name("actions" if hovered else "gauge"))
    if tips is not None:
        tips.register(line, lambda: row.tip)
    return line
