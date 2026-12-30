"""The subscriptions section of the card (UI/Components/Card/SubscriptionsView.xaml).

Its header (title; the view menu and "+"), then the subscriptions and the selected one's details, in a block that keeps
its size so the card does too: tiles in a row (pages of 4), icons in two rows (scrolling sideways), or a searchable list
over the tiles and the details. Every subscription's details sit in one stack as tall as the longest, only the selected
one shown.
"""

from __future__ import annotations

from collections.abc import Callable

from gi.repository import Gtk

from agents_toolkit.design import icons
from agents_toolkit.presentation.card.view_model import CardViewModel
from agents_toolkit.ui.card.sessions import TipRegistry
from agents_toolkit.ui.card.tiles import TILE_WIDTH, details_view, list_line, tile_view
from agents_toolkit.ui.controls import ButtonKind, CardButton, Glyph
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import Dot, fill, hbox, label, margins, on_click, vbox

TILE_SPACING = 14
ICON_GAP = 7
TILE_ROW_SPACING = 2
STRIP_HEIGHT = 14
ROW_SPACING = 6
INSET = 10
_PAGER_DIM = 0.35


class SubscriptionsView(Gtk.Box):
    def __init__(self, theme: Theme, model: CardViewModel) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL, spacing=ROW_SPACING)
        self._theme = theme
        self._model = model
        self._tips: TipRegistry | None = None
        """The page's tip layer, where the tiles' tips show (set_tips)."""

        header = hbox(4)
        header.add_css_class("at-section-header")
        self._title = label("", "at-body", "at-strong")
        self._title.set_hexpand(True)
        header.append(self._title)
        self._view_button = CardButton(ButtonKind.ICON, on_click=model.show_view_menu, name="card-view-menu")
        self._add_button = CardButton(
            ButtonKind.ICON, icon=icons.PLUS, on_click=model.show_add_menu, name="card-add-subscription"
        )
        header.append(self._view_button)
        header.append(self._add_button)
        self.append(header)

        # The tiles and the details; the list lies over both while it is shown.
        self._block = Gtk.Overlay()
        body = vbox(ROW_SPACING)
        self._tile_rows = vbox(TILE_ROW_SPACING)
        self._tile_scroll = Gtk.ScrolledWindow()
        self._tile_scroll.set_policy(Gtk.PolicyType.AUTOMATIC, Gtk.PolicyType.NEVER)
        self._tile_scroll.set_child(self._tile_rows)
        self._tile_scroll.set_size_request(-1, TILE_WIDTH)
        self._all_hidden = label("", "at-caption", "at-tertiary", wrap=True)
        tile_area = vbox(0, self._tile_scroll, self._all_hidden)
        margins(tile_area, INSET, 0, INSET, 0)
        self._pager = hbox(2)
        self._pager.set_halign(Gtk.Align.CENTER)
        self._pager_box = Gtk.Box()
        self._pager_box.set_size_request(-1, STRIP_HEIGHT)
        self._pager_box.append(self._pager)
        self._pager_box.set_halign(Gtk.Align.CENTER)
        tile_area.append(self._pager_box)
        body.append(tile_area)
        self._details = Gtk.Stack(vhomogeneous=True, hhomogeneous=True)
        margins(self._details, INSET, 0, INSET, 0)
        body.append(self._details)
        self._block.set_child(body)
        self._body = body

        self._list_query = Gtk.SearchEntry()
        self._list_query.add_css_class("at-field")
        self._list_query.connect("search-changed", self._on_query)
        self._list_rows = vbox(0)
        list_scroll = Gtk.ScrolledWindow()
        list_scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        list_scroll.set_child(self._list_rows)
        list_scroll.set_vexpand(True)
        self._list = vbox(4, self._list_query, list_scroll)
        margins(self._list, INSET, 0, INSET, 0)
        self._block.add_overlay(self._list)
        self.append(self._block)

        for name in ("t",):
            model.watch(name, self._texts)
        model.watch("view_icon", lambda: self._view_button.set_icon(model.view_icon))
        model.watch("tile_rows", self._rebuild_tiles)
        model.watch("show_tile_rows", self._rebuild_tiles)
        model.watch("all_tiles_hidden", self._show_hidden_note)
        model.watch("accounts", self._rebuild_details)
        model.watch("list_tiles", self._rebuild_list)
        model.watch("show_tile_list", self._show_list)
        for name in ("page_dots", "show_pager", "can_go_to_previous_page", "can_go_to_next_page"):
            model.watch(name, self._rebuild_pager)
        theme.changed.connect(self._redraw)
        self._texts()
        self._view_button.set_icon(model.view_icon)
        self._rebuild_tiles()
        self._show_hidden_note()
        self._rebuild_details()
        self._rebuild_list()
        self._show_list()
        self._rebuild_pager()

    def _texts(self) -> None:
        t = self._model.t
        self._title.set_label(t.subscriptions)
        self._view_button.set_tooltip_text(t.subscription_view_menu)
        self._add_button.set_tooltip_text(t.add_subscription)
        self._all_hidden.set_label(t.all_tiles_hidden)
        self._list_query.set_placeholder_text(t.search_subscriptions)

    def set_tips(self, tips: TipRegistry) -> None:
        """The page's tip layer: the tiles and the list's lines show their tips there from now on."""
        self._tips = tips
        self._rebuild_tiles()
        self._rebuild_list()

    def _rebuild_tiles(self) -> None:
        model = self._model
        rows: list[Gtk.Widget] = []
        for tile_row in model.tile_rows:
            line = hbox(ICON_GAP if tile_row.icons else TILE_SPACING)
            for item in tile_row.tiles:
                line.append(tile_view(self._theme, item, self._tips))
            rows.append(line)
        fill(self._tile_rows, rows)
        self._tile_rows.set_visible(model.show_tile_rows)

    def _show_hidden_note(self) -> None:
        self._all_hidden.set_visible(self._model.all_tiles_hidden)
        self._tile_scroll.set_visible(not self._model.all_tiles_hidden)

    def _rebuild_details(self) -> None:
        model = self._model
        for child in list(_children(self._details)):
            self._details.remove(child)
        selected: Gtk.Widget | None = None
        for item in model.accounts:
            page = details_view(self._theme, item)
            self._details.add_child(page)
            if item.is_selected:
                selected = page
        if selected is not None:
            self._details.set_visible_child(selected)
        self._details.set_visible(bool(model.accounts))

    def _rebuild_list(self) -> None:
        fill(self._list_rows, [list_line(self._theme, item, self._tips) for item in self._model.list_tiles])

    def _show_list(self) -> None:
        shown = self._model.show_tile_list
        self._list.set_visible(shown)
        # The tiles and the details stay in the layout unseen, so the block keeps its height.
        self._body.set_opacity(0.0 if shown else 1.0)
        self._body.set_can_target(not shown)
        if shown and self._list_query.get_text() != self._model.tile_query:
            self._list_query.set_text(self._model.tile_query)

    def _on_query(self, entry: Gtk.SearchEntry) -> None:
        if entry.get_text() != self._model.tile_query:
            self._model.tile_query = entry.get_text()

    def _rebuild_pager(self) -> None:
        model = self._model
        self._pager.set_visible(model.show_pager)
        if not model.show_pager:
            fill(self._pager, [])
            return
        previous = _arrow(icons.CHEVRON_LEFT, model.previous_page, model.can_go_to_previous_page)
        following = _arrow(icons.CHEVRON_RIGHT, model.next_page, model.can_go_to_next_page)
        dots: list[Gtk.Widget] = [previous]
        theme = self._theme
        for page_dot in model.page_dots:
            current = page_dot.is_current
            holder = Gtk.Box()
            margins(holder, 3, 4, 3, 4)
            holder.append(Dot(6, (lambda: theme.colors.accent_fill) if current else (lambda: theme.colors.track_fill)))
            go, index = page_dot.go, page_dot.index
            on_click(holder, lambda go=go, index=index: go(index))
            dots.append(holder)
        dots.append(following)
        fill(self._pager, dots)

    def _redraw(self) -> None:
        self._rebuild_tiles()
        self._rebuild_list()
        self._rebuild_pager()


def _arrow(icon: str, go: Callable[[], None], enabled: bool) -> Gtk.Widget:
    holder = Gtk.Box()
    margins(holder, 6, 1, 6, 1)
    holder.append(Glyph(icon))
    holder.set_opacity(1.0 if enabled else _PAGER_DIM)
    on_click(holder, go)
    return holder


def _children(widget: Gtk.Widget) -> list[Gtk.Widget]:
    found: list[Gtk.Widget] = []
    child = widget.get_first_child()
    while child is not None:
        found.append(child)
        child = child.get_next_sibling()
    return found
