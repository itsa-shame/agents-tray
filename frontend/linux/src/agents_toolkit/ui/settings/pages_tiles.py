"""The tiles page (UI/Components/Settings/SettingsView.xaml, Tiles): how the card shows the subscriptions (by their
number or one view), a table of every subscription (shown, mark and name, agent, background) and the selected row's
colours under it, its current one ringed. The marks and swatches draw in the theme's colours: the page redraws them
when the theme changes.
"""

from __future__ import annotations

import math

from gi.repository import Gtk

from agents_toolkit.design import icons, tile_tints
from agents_toolkit.presentation.settings.rows import TileSettingsRow, TileSwatch, ViewOption
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.protocol.models import AgentKind, TileColor
from agents_toolkit.ui import paint
from agents_toolkit.ui.automation import tag_model, tag_state
from agents_toolkit.ui.controls import ButtonKind, CardButton, draw_mark
from agents_toolkit.ui.paint import Context
from agents_toolkit.ui.settings.controls import Binder, Check, OptionRow, RadioGroup, check_button, enum_id
from agents_toolkit.ui.settings.layout import (
    AGENT_COLUMN,
    COLOR_COLUMN,
    SHOWN_COLUMN,
    TABLE_HELP_MARGIN,
    Header,
    cell,
    cell_label,
    empty_note,
    match_caption,
    match_label,
    row,
    section_title,
    set_match,
    spaced,
    table,
    table_line,
    toolbar,
)
from agents_toolkit.ui.theme import Theme
from agents_toolkit.ui.widgets import fill, hbox, label, on_click, vbox

_MARK_SIZE = 14  # TileListMarkSize
_NAME_SPACING = 6
_SWATCH_SIZE = 20
_SWATCH_SMALL_SIZE = 16
_SWATCH_RING = 2  # SwatchRing: its stroke, then as much padding
_SWATCH_SPACING = 4
_SWATCHES_MARGIN = (0, 6, 0, 0)


class TilesPage(Gtk.Box):
    def __init__(self, theme: Theme, model: SettingsViewModel, binder: Binder) -> None:
        super().__init__(orientation=Gtk.Orientation.VERTICAL)
        self._theme = theme
        self._model = model
        self._view_title = section_title()
        self._views = vbox(0)
        self._tiles_title = section_title()
        self._show_all = CardButton(ButtonKind.TEXT, on_click=model.show_all_tiles)
        self._header = Header((SHOWN_COLUMN, None, AGENT_COLUMN, COLOR_COLUMN))
        self._header_line = table_line()
        self._rows = vbox(0)
        self._empty = empty_note()
        self._background = label("", "at-body")
        self._swatches = spaced(hbox(_SWATCH_SPACING), _SWATCHES_MARGIN)
        self._colors = spaced(vbox(0, self._background, self._swatches), TABLE_HELP_MARGIN)
        self._help = match_caption(TABLE_HELP_MARGIN)
        tiles = table(
            toolbar(self._show_all), table_line(), self._header.widget, self._header_line, self._rows, self._empty
        )
        for child in (self._view_title, self._views, self._tiles_title, tiles, self._colors, self._help):
            self.append(child)
        binder.watch(model, "t", self._texts)
        binder.watch(model, "view_options", self._rebuild_views)
        binder.watch(model, "tile_rows", self._rebuild_rows)
        binder.watch(model, "tile_swatches", self._rebuild_swatches)
        binder.watch(
            model,
            (
                "has_tile_rows",
                "has_no_tile_rows",
                "has_selected_tile_row",
                "can_show_all_tiles",
                "tile_background_label",
            ),
            self._show_state,
        )
        binder.watch(model, "highlight", self._marks)
        binder.connect(theme.changed, self._redraw)

    def _texts(self) -> None:
        t = self._model.t
        self._view_title.set_label(t.tile_view_title)
        self._tiles_title.set_label(t.tiles_title)
        self._show_all.set_text(t.show_all_tiles)
        self._header.set_texts(t.column_shown, t.column_name, t.column_agent, t.column_background)
        self._empty.set_label(t.nothing_to_show)
        self._help.set_label(t.tiles_help)

    def _show_state(self) -> None:
        model = self._model
        self._header.widget.set_visible(model.has_tile_rows)
        self._header_line.set_visible(model.has_tile_rows)
        self._empty.set_visible(model.has_no_tile_rows)
        self._colors.set_visible(model.has_selected_tile_row)
        self._show_all.set_sensitive(model.can_show_all_tiles)
        self._background.set_label(model.tile_background_label)

    def _marks(self) -> None:
        highlight = self._model.highlight
        set_match(self._view_title, highlight.tile_view)
        set_match(self._tiles_title, highlight.tiles)
        set_match(self._help, highlight.tiles)

    def _redraw(self) -> None:
        self._rebuild_rows()
        self._rebuild_swatches()

    def _rebuild_views(self) -> None:
        group = RadioGroup()
        fill(self._views, [self._view_row(option, group) for option in self._model.view_options])

    def _view_row(self, option: ViewOption, group: RadioGroup) -> Gtk.Widget:
        mode = option.mode
        choice = OptionRow(f"tiles-view:{enum_id(mode) if mode is not None else 'auto'}")
        choice.show(option.text, option.detail)
        Check(choice.button, lambda: option.is_checked, lambda: self._model.choose_view(mode), group)
        return tag_model(choice.button, option)

    def _rebuild_rows(self) -> None:
        fill(self._rows, [self._row(item) for item in self._model.tile_rows])

    def _row(self, item: TileSettingsRow) -> Gtk.Widget:
        model = self._model
        account = item.id
        shown = check_button()
        Check(shown, lambda: item.is_shown, lambda: model.toggle_tile(account))
        name = match_label("at-body")
        name.set_label(item.name)
        set_match(name, item.is_match)
        agent = cell_label("at-secondary")
        agent.set_label(item.agent_name)
        swatch = _Swatch(self._theme, item.color, _SWATCH_SMALL_SIZE)
        swatch.set_halign(Gtk.Align.START)

        def select() -> None:
            model.select_tile_row(account)

        widget = row(
            [
                cell(shown, SHOWN_COLUMN),
                cell(hbox(_NAME_SPACING, _Mark(self._theme, item.agent, _MARK_SIZE), name), on_tap=select),
                cell(agent, AGENT_COLUMN, on_tap=select),
                cell(swatch, COLOR_COLUMN, on_tap=select),
            ],
            selected=item.is_selected,
        )
        return tag_model(widget, item)

    def _rebuild_swatches(self) -> None:
        fill(self._swatches, [self._swatch(item) for item in self._model.tile_swatches])

    def _swatch(self, item: TileSwatch) -> Gtk.Widget:
        color = item.color
        swatch = _Swatch(self._theme, color, _SWATCH_SIZE, ringed=item.is_checked, ring_room=True, crossed=item.is_none)
        swatch.set_tooltip_text(item.name)
        on_click(swatch, lambda: self._model.choose_tile_color(color))
        # Drawn, not a check button: the ring is its radio state for the test engine.
        checked = item.is_checked
        tag_state(swatch, lambda: {"isChecked": checked})
        return tag_model(swatch, item)


class _Mark(Gtk.DrawingArea):
    """An agent's mark (AgentMarkView), redrawn with the page rather than on its own on a theme change."""

    def __init__(self, theme: Theme, agent: AgentKind, size: int) -> None:
        super().__init__()
        self._theme = theme
        self._agent = agent
        self._size = size
        self.set_content_width(size)
        self.set_content_height(size)
        self.set_valign(Gtk.Align.CENTER)
        self.set_can_target(False)
        self.set_draw_func(self._draw)

    def _draw(self, _area: Gtk.DrawingArea, cr: Context, _width: int, _height: int) -> None:
        draw_mark(cr, self._theme, self._agent, self._size, 0, 0)


class _Swatch(Gtk.DrawingArea):
    """A background to pick (Swatch, SwatchSmall): the tile's tint in a hairline circle, as on the tile; in a swatch
    ring (`ring_room`) the accent ring marks the current one (`ringed`), and "none" shows a cross (`crossed`)."""

    def __init__(
        self,
        theme: Theme,
        color: TileColor,
        size: int,
        *,
        ringed: bool = False,
        ring_room: bool = False,
        crossed: bool = False,
    ) -> None:
        super().__init__()
        self._theme = theme
        self._color = color
        self._size = size
        self._ringed = ringed
        self._crossed = crossed
        outer = size + 4 * _SWATCH_RING if ring_room else size
        self.set_content_width(outer)
        self.set_content_height(outer)
        self.set_valign(Gtk.Align.CENTER)
        self.set_draw_func(self._draw)

    def _draw(self, _area: Gtk.DrawingArea, cr: Context, width: int, height: int) -> None:
        colors = self._theme.colors
        center_x, center_y = width / 2, height / 2
        radius = self._size / 2 - 0.5
        tint = tile_tints.tint(self._color, colors.is_light)
        if tint is not None:
            cr.arc(center_x, center_y, radius, 0, 2 * math.pi)
            paint.set_color(cr, tint)
            cr.fill()
        cr.arc(center_x, center_y, radius, 0, 2 * math.pi)
        cr.set_line_width(1)
        paint.set_color(cr, colors.control_stroke)
        cr.stroke()
        if self._crossed:
            half = icons.DESIGN_SIZE / 2
            cr.save()
            cr.translate(center_x - half, center_y - half)
            paint.glyph(cr, icons.CLOSE, icons.DESIGN_SIZE, colors.text_secondary)
            cr.restore()
        if self._ringed:
            cr.new_path()
            cr.arc(center_x, center_y, min(width, height) / 2 - _SWATCH_RING / 2, 0, 2 * math.pi)
            cr.set_line_width(_SWATCH_RING)
            paint.set_color(cr, colors.accent_fill)
            cr.stroke()
