"""The app's own menus, drawn over a page (UI/Components/Menus/MenuLayer.cs, the views of MenuRows.cs, IMenuHost.cs).

The card's "+", the folder arrow, the view button, a tile's and a history tab's menus. The layer's widget is an overlay
child of the page's Gtk.Overlay, as large as the page. While a menu is open it is shown and catches every click: a
click beside the menu closes it, a click on a row chooses it. Closed, it is hidden (never made input-transparent), so
it takes no input. A controller on the overlay follows the pointer, so a menu opens where the pointer is. What is shown,
where and what was chosen is presentation.menus.menu_state's; this module draws its rows: [mark column] text [chevron
column], ROW_HEIGHT tall, separators SEPARATOR_HEIGHT, a submenu's way back on top, the hover fill on rows that take a
click, the list scrolling when it does not fit. As in C#, a row's click acts on the next turn of the main loop.

MenuLayer is a plain object that owns its widget (`widget`), so its `show` is not Gtk.Widget.show.
"""

from __future__ import annotations

from collections.abc import Callable, Sequence
from functools import cache

from gi.repository import Gdk, GLib, Gtk, Pango

from agents_toolkit.design import icons
from agents_toolkit.presentation.menu import MenuCommand, MenuEntry
from agents_toolkit.presentation.menus import folder_menu
from agents_toolkit.presentation.menus.folder_menu import FolderMenu
from agents_toolkit.presentation.menus.menu_rows import SEPARATOR_HEIGHT, MenuColumns, MenuRow, MenuRowKind
from agents_toolkit.presentation.menus.menu_state import MenuState
from agents_toolkit.presentation.menus.models import MenuFrame
from agents_toolkit.ui.automation import tag_model
from agents_toolkit.ui.controls import ButtonKind, CardButton, Glyph
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import clear, label, on_click

_CSS = """
.at-menu-row { padding: 0 8px; border-radius: 4px; }
label.at-menu-disabled { color: @at_text_disabled; }
"""
"""What theme.py lacks: a row's padding (MenuRows.RowPadding 8,0) with the hover fill's corners, a disabled text."""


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


def _later(action: Callable[[], None]) -> None:
    """Runs `action` on the next turn of the main loop (C#'s Later: the gesture's handler returns first)."""

    def run() -> bool:
        action()
        return GLib.SOURCE_REMOVE

    GLib.idle_add(run)


def _inside(frame: MenuFrame | None, x: float, y: float) -> bool:
    if frame is None:
        return False
    return frame.left <= x < frame.left + frame.width and frame.top <= y < frame.top + frame.height


_SEARCH_GAP = 6
"""Under the search box, above the list."""


class MenuLayer:
    """The menu layer of a page (C#'s IMenuHost.Menus): `attach` it to the page's overlay, then `await show(menu)`."""

    def __init__(self, theme: Theme) -> None:
        _install_styles()
        self._theme = theme
        self.state = MenuState()
        """What the layer shows (watched: `is_open`, `built`)."""
        self.widget = Gtk.Fixed()
        """The layer itself: hidden while no menu is open."""
        self._overlay: Gtk.Overlay | None = None
        self._frame: MenuFrame | None = None

        # One list in one scroll view for the layer's life: a level change swaps the rows only.
        self._list = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
        self._scroll = Gtk.ScrolledWindow()
        self._scroll.set_policy(Gtk.PolicyType.NEVER, Gtk.PolicyType.AUTOMATIC)
        self._scroll.set_child(self._list)
        self._panel = Gtk.Box(orientation=Gtk.Orientation.VERTICAL)
        self._panel.add_css_class("at-menu")
        # The folder menu's search box, over the list while that menu's own level is shown.
        self._search = Gtk.SearchEntry()
        self._search.set_name(folder_menu.SEARCH_ID)
        self._search.add_css_class("at-body")
        self._search.set_size_request(-1, round(folder_menu.SEARCH_HEIGHT) - _SEARCH_GAP)
        self._search.set_margin_bottom(_SEARCH_GAP)
        self._search.set_visible(False)
        self._search.connect("search-changed", self._on_search_changed)
        self._search.connect("activate", self._on_search_activate)
        self._search.connect("stop-search", self._on_stop_search)
        self._panel.append(self._search)
        self._panel.append(self._scroll)
        self.widget.put(self._panel, 0, 0)

        # Labels styled as the rows' texts, never shown: their Pango layouts measure a text as a row draws it.
        self._probe_body = self._probe("at-body")
        self._probe_strong = self._probe("at-body", "at-strong")

        catcher = Gtk.GestureClick()
        catcher.set_button(0)
        catcher.connect("released", self._on_catcher_released)
        self.widget.add_controller(catcher)
        self.widget.set_visible(False)
        self.state.watch("is_open", self._on_open_changed)
        self.state.watch("built", self._on_built)
        self.state.watch("folder_search", self._on_folder_search)

    @property
    def is_open(self) -> bool:
        return self.state.is_open

    def attach(self, overlay: Gtk.Overlay) -> None:
        """Lays the layer over the overlay's page (attach it after the tip layer: the last overlay child is on top)
        and follows the pointer over the page."""
        self._overlay = overlay
        overlay.add_overlay(self.widget)
        motion = Gtk.EventControllerMotion()
        motion.set_propagation_phase(Gtk.PropagationPhase.CAPTURE)
        motion.connect("enter", self._on_pointer)
        motion.connect("motion", self._on_pointer)
        overlay.add_controller(motion)

    async def show(self, menu: Sequence[MenuEntry]) -> MenuCommand | None:
        """Opens `menu` at the pointer and completes with the chosen command, or None when it was closed without one
        (MenuState.show). Hidden, the layer has no size of its own, so the menu is placed in its parent's."""
        width, height = self._area()
        return await self.state.show(menu, width, height)

    async def show_folders(self, menu: FolderMenu) -> MenuCommand | None:
        """Opens the card's "New agent in" menu: its search box (focused) over the folders, then the rest."""
        width, height = self._area()
        return await self.state.show_folders(menu, width, height)

    def back(self) -> bool:
        """Esc: out of a submenu, else closes; False when no menu was open (the Esc is someone else's)."""
        return self.state.back()

    def dismiss(self) -> None:
        """Closes an open menu without a choice (the card hides, the window closes)."""
        self.state.dismiss()

    def _probe(self, *classes: str) -> Gtk.Label:
        probe = label("", *classes)
        probe.set_visible(False)
        probe.set_can_target(False)
        self.widget.put(probe, 0, 0)
        return probe

    def _area(self) -> tuple[float, float]:
        parent = self._overlay if self._overlay is not None else self.widget.get_parent()
        if parent is None:
            return 0.0, 0.0
        return float(parent.get_width()), float(parent.get_height())

    def _measure(self, text: str, strong: bool) -> float:
        probe = self._probe_strong if strong else self._probe_body
        width, _height = probe.create_pango_layout(text).get_pixel_size()
        return float(width)

    def _on_pointer(self, _motion: Gtk.EventControllerMotion, x: float, y: float) -> None:
        self.state.remember_pointer(x, y)

    def _on_catcher_released(self, _gesture: Gtk.GestureClick, _presses: int, x: float, y: float) -> None:
        """A click beside the menu closes it; one on the menu is its rows' business."""
        if not _inside(self._frame, x, y):
            _later(self.state.dismiss)

    def _on_open_changed(self) -> None:
        self.widget.set_visible(self.state.is_open)

    def _on_search_changed(self, entry: Gtk.SearchEntry) -> None:
        self.state.search(entry.get_text())

    def _on_search_activate(self, _entry: Gtk.SearchEntry) -> None:
        """Enter: the first folder the search leaves."""
        _later(self.state.start_first)

    def _on_stop_search(self, _entry: Gtk.SearchEntry) -> None:
        """Esc in the search box closes the menu, as Esc elsewhere does."""
        _later(self.dismiss)

    def _on_folder_search(self) -> None:
        """The folder menu opened or closed: its search box shown, empty and focused, or hidden."""
        menu = self.state.folder_search
        self._search.set_visible(menu is not None)
        if menu is None:
            return
        self._search.set_placeholder_text(menu.search_placeholder)
        if self._search.get_text() != self.state.query:
            self._search.set_text(self.state.query)
        self._search.grab_focus()

    def _on_built(self) -> None:
        """Shows the current level: its rows, then size and place from what they ask for, the list at its top."""
        built = self.state.built
        clear(self._list)
        if built is None:
            self._frame = None
            return
        for row in built.rows:
            self._list.append(self._row(row, built.columns))
        # The rows' height is known exactly: given to the list, the scroll view never keeps a stale size.
        self._list.set_size_request(-1, round(built.height))
        frame = self.state.frame(self._measure)
        self._frame = frame
        if frame is not None:
            self._place(frame)

    def _place(self, frame: MenuFrame) -> None:
        self._scroll.set_size_request(-1, round(frame.list_height))
        self._panel.set_size_request(round(frame.width), round(frame.height))
        self.widget.move(self._panel, frame.left, frame.top)
        self._scroll.get_vadjustment().set_value(0)

    def _row(self, row: MenuRow, columns: MenuColumns) -> Gtk.Widget:
        if row.kind is MenuRowKind.SEPARATOR:
            return _separator()
        widget = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL)
        widget.add_css_class("at-menu-row")
        widget.set_size_request(-1, round(row.height))
        widget.set_tooltip_text(row.text)
        if row.automation_id is not None:
            widget.set_name(row.automation_id)
            tag_model(widget, row)
        if columns.marks:
            widget.append(_column(columns.mark_width, row.mark, Gtk.Align.START))
        text = label(row.text, "at-body", ellipsize=Pango.EllipsizeMode.MIDDLE)
        if row.strong:
            text.add_css_class("at-strong")
        if not row.enabled:
            text.add_css_class("at-menu-disabled")
        text.set_hexpand(True)
        text.set_valign(Gtk.Align.CENTER)
        widget.append(text)
        if columns.chevrons:
            widget.append(_column(columns.chevron_width, row.chevron, Gtk.Align.END))
        if row.hide is not None:
            widget.append(self._hide_button(row))
        if row.tappable:
            widget.add_css_class("at-hover")
            on_click(widget, lambda: _later(lambda: self.state.activate(row)))
        return widget

    def _hide_button(self, row: MenuRow) -> Gtk.Widget:
        """A folder's hide button: the folder leaves the list (saved at once), the menu stays open."""
        menu = self.state.folder_search
        button = CardButton(
            ButtonKind.ICON,
            icon=icons.EYE_OFF,
            on_click=lambda: _later(lambda: self.state.hide_folder(row)),
            name=row.hide_id,
            tooltip=menu.hide_tip if menu is not None else None,
        )
        button.set_valign(Gtk.Align.CENTER)
        return button


def _column(width: float, icon: str | None, align: Gtk.Align) -> Gtk.Widget:
    """The mark or chevron column: its glyph (in the primary text colour) at the column's start or end."""
    column = Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL)
    column.set_size_request(round(width), -1)
    column.set_hexpand(False)
    column.set_can_target(False)
    if icon is not None:
        glyph = Glyph(icon)
        glyph.add_css_class("at-body")
        glyph.set_halign(align)
        glyph.set_hexpand(True)
        column.append(glyph)
    return column


def _separator() -> Gtk.Widget:
    """A hairline across the list with room above and below, SEPARATOR_HEIGHT tall in all."""
    height = round(SEPARATOR_HEIGHT)
    line = Gtk.Box()
    line.add_css_class("at-divider")
    line.set_margin_top((height - 1) // 2)
    line.set_margin_bottom(height - 1 - (height - 1) // 2)
    line.set_can_target(False)
    return line
