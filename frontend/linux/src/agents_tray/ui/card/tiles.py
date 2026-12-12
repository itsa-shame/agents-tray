"""A subscription as a tile, an icon, a list line, and its details (UI/Components/Card/SubscriptionsView.xaml,
LimitView.xaml). Sizes from Resources/Styles.xaml."""

from __future__ import annotations

from gi.repository import Gtk

from agents_tray.design import icons, tile_tints
from agents_tray.presentation.card.items import AccountItem
from agents_tray.presentation.card.models import AccountRow, LimitGroup, LimitRow
from agents_tray.ui import paint
from agents_tray.ui.app_icon import AppIcon
from agents_tray.ui.automation import tag_model
from agents_tray.ui.card.sessions import TipRegistry
from agents_tray.ui.controls import AgentMarkView, ButtonKind, CardButton, Glyph, LimitRings, Meter, Ring, RingLevel
from agents_tray.ui.paint import Context
from agents_tray.ui.theme import Theme
from agents_tray.ui.widgets import Dot, hbox, label, margins, on_click, vbox

TILE_WIDTH = 76
TILE_RING_BOX = 48
ICON_SIZE = 37
ICON_RING_BOX = 30
DEFAULT_DOT_SIZE = 6
ICON_DOT_SIZE = 5
CONFIG_MARK_SIZE = 9
LAUNCH_ICON_SIZE = 12
"""The launch method's icon in a tile's top-right corner and at a list line's end."""
MACHINE_MARK_SIZE = 12
"""A server's mark in a tile's top-left corner (the launch method's icon takes the other one)."""
TILE_CORNER_MARGIN = 3
LIST_DISC_SIZE = 20
LIST_MARK_SIZE = 14
LIMIT_LABEL_COLUMN = 82
LIMIT_PERCENT_COLUMN = 51
POOL_LABEL_COLUMN = 64
POOL_PERCENT_COLUMN = 39
POOL_COLUMN_SPACING = 16


def ring_of(limit: LimitRow | None) -> Ring | None:
    if limit is None:
        return None
    level = RingLevel.CRITICAL if limit.is_critical else RingLevel.CAUTION if limit.is_caution else RingLevel.NORMAL
    return Ring(limit.percent, level)


def _percent_label(limit: LimitRow) -> Gtk.Label:
    """The percentage: yellow from 80 %, red from 95 % (LimitView's triggers)."""
    widget = label(limit.percent_text, "at-caption", xalign=1.0)
    widget.add_css_class("at-critical" if limit.is_critical else "at-caution" if limit.is_caution else "at-primary")
    return widget


def limit_view(limit: LimitRow) -> Gtk.Widget:
    """One window of a one-pool agent: its pool's name above the first window of a pool, label, percent, reset."""
    rows = vbox(0)
    if limit.show_group and limit.group:
        rows.append(margins(label(limit.group, "at-caption", "at-tertiary"), top=8))
    line = Gtk.Grid()
    margins(line, top=4)
    name = label(limit.label, "at-caption")
    name.set_size_request(LIMIT_LABEL_COLUMN, -1)
    percent = _percent_label(limit)
    percent.set_size_request(LIMIT_PERCENT_COLUMN, -1)
    reset = label(limit.reset_text, "at-caption", "at-tertiary", xalign=1.0)
    reset.set_hexpand(True)
    line.attach(name, 0, 0, 1, 1)
    line.attach(percent, 1, 0, 1, 1)
    line.attach(reset, 2, 0, 1, 1)
    rows.append(line)
    return rows


def _pool(group: LimitGroup) -> Gtk.Widget:
    column = vbox(0, margins(label(group.name or "", "at-caption", "at-tertiary"), top=4))
    for limit in group.rows:
        line = Gtk.Grid()
        margins(line, top=4)
        name = label(limit.label, "at-caption")
        name.set_size_request(POOL_LABEL_COLUMN, -1)
        percent = _percent_label(limit)
        percent.set_size_request(POOL_PERCENT_COLUMN, -1)
        reset = label(limit.reset_short, "at-caption", "at-tertiary", xalign=1.0)
        reset.set_hexpand(True)
        line.attach(name, 0, 0, 1, 1)
        line.attach(percent, 1, 0, 1, 1)
        line.attach(reset, 2, 0, 1, 1)
        column.append(line)
    return column


def details_view(theme: Theme, item: AccountItem) -> Gtk.Widget:
    """The selected subscription's details: name and plan; configuration, "Default", remove; its limit windows."""
    row = item.row
    page = vbox(0)
    page.set_name(f"details:{row.key}")
    tag_model(page, item)
    head = hbox(10)
    head.set_size_request(-1, 32)
    names = hbox(8, label(row.name, "at-body", "at-strong"))
    names.set_hexpand(True)
    if row.has_plan:
        names.append(label(row.plan, "at-caption", "at-tertiary"))
    head.append(names)
    actions = hbox(4)
    actions.set_valign(Gtk.Align.CENTER)
    config = CardButton(
        ButtonKind.TEXT,
        item.config_label,
        icons.CONFIG,
        on_click=lambda: item.commands.config_menu(row.key),
        tooltip=item.config_tip or None,
    )
    config.set_size_request(-1, -1)
    actions.append(config)
    if row.is_default:
        actions.append(label(item.t.default_badge, "at-caption", "at-accent-text"))
    if row.can_remove:
        actions.append(
            CardButton(
                ButtonKind.ICON,
                icon=icons.DELETE,
                on_click=lambda: item.commands.remove_account(row),
                tooltip=item.t.remove_account,
            )
        )
    head.append(actions)
    page.append(head)
    if row.has_one_pool:
        for limit in row.limits:
            page.append(limit_view(limit))
    else:
        grid = Gtk.Grid(column_spacing=POOL_COLUMN_SPACING, column_homogeneous=True)
        for group in row.limit_groups:
            grid.attach(_pool(group), group.column, group.grid_row, 1, 1)
        page.append(grid)
    if not row.is_available and row.unavailable_text:
        unavailable = label(row.unavailable_text, "at-caption", "at-caution", wrap=True)
        unavailable.set_name("details-unavailable")
        page.append(margins(unavailable, top=4))
    if row.has_no_data and row.no_data_text:
        page.append(margins(label(row.no_data_text, "at-caption", "at-tertiary", wrap=True), top=4))
    if row.has_updated:
        page.append(margins(label(row.updated_text, "at-caption", "at-tertiary"), top=4))
    return page


class _Tint(Gtk.DrawingArea):
    """A disc in the tile's colour, behind a list line's mark (TileTint)."""

    def __init__(self, theme: Theme, row: AccountRow, item: AccountItem) -> None:
        super().__init__()
        self._theme, self._item = theme, item
        self.set_content_width(LIST_DISC_SIZE)
        self.set_content_height(LIST_DISC_SIZE)
        self.set_draw_func(self._draw)

    def _draw(self, _area: Gtk.DrawingArea, cr: Context, width: int, height: int) -> None:
        tint = tile_tints.tint(self._item.tint, self._theme.colors.is_light)
        if tint is not None:
            cr.arc(width / 2, height / 2, width / 2, 0, 6.2832)
            paint.set_color(cr, tint)
            cr.fill()


def _text_tip(widget: Gtk.Widget, row: AccountRow, tips: TipRegistry | None) -> None:
    """The subscription's tooltip in the page's tip layer, under the tile (above it without room), not GTK's: GTK puts
    the tooltip of a widget taller than 48 px at the pointer, over the tile's own name (tip_layer.py). The text stays
    the widget's tooltip-text, which the test engine reads, with GTK's tooltip off; without a tip layer GTK's shows."""
    widget.set_tooltip_text(row.tooltip)
    if tips is None:
        return

    widget.set_has_tooltip(False)
    tips.register(widget, lambda: row.tooltip)


def tile_view(theme: Theme, item: AccountItem, tips: TipRegistry | None = None) -> Gtk.Widget:
    """A tile (76 square: rings 48, the name with the default's dot) or an icon (37: rings 30, a corner dot), the
    launch method's icon in its top-right corner; a server's: its mark in the top-left one, faint while the server
    cannot be reached, a bar at its foot while a launch from it waits for its folder's first copy."""
    row = item.row
    size = ICON_SIZE if item.icon else TILE_WIDTH
    content = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=1 if item.icon else 2)
    content.set_valign(Gtk.Align.CENTER)
    tile = Gtk.Overlay()
    tile.set_child(content)
    launch = AppIcon(LAUNCH_ICON_SIZE, "tile-launch")
    launch.show_app(row.launch_app)
    launch.set_halign(Gtk.Align.END)
    launch.set_valign(Gtk.Align.START)
    tile.add_overlay(launch)
    if item.show_machine_mark:
        tile.add_overlay(_machine_mark())
    if item.has_progress:
        tile.add_overlay(_progress_bar(theme, item.progress_value))
    tile.set_opacity(item.opacity)
    tile.set_name(f"tile:{row.key}")
    tag_model(tile, item)
    tile.add_css_class("at-tile")
    tile.add_css_class("at-hover")
    if item.icon:
        tile.add_css_class("at-icon-tile")
    tile.set_size_request(size, size)
    tile.set_valign(Gtk.Align.CENTER)
    _text_tip(tile, row, tips)
    rings_box = Gtk.Overlay()
    rings_box.set_halign(Gtk.Align.CENTER)
    rings = LimitRings(theme, ICON_RING_BOX if item.icon else TILE_RING_BOX)
    rings.show_limits(row.agent, ring_of(row.five_hour_ring), ring_of(row.long_ring), item.tint)
    rings_box.set_child(rings)
    if item.show_corner_dot:
        corner = Dot(ICON_DOT_SIZE, lambda: theme.colors.accent_fill)
        # The default's dot on the left: the launch method's icon takes the right corner.
        corner.set_halign(Gtk.Align.START)
        corner.set_valign(Gtk.Align.START)
        rings_box.add_overlay(corner)
    content.append(rings_box)
    if item.show_name:
        name_row = hbox(4)
        name_row.set_halign(Gtk.Align.CENTER)
        if row.is_default:
            name_row.append(Dot(DEFAULT_DOT_SIZE, lambda: theme.colors.accent_fill))
        if item.show_config_mark:
            name_row.append(Glyph(icons.CONFIG, CONFIG_MARK_SIZE))
        name = label(row.name, "at-caption", "at-primary")
        name.set_max_width_chars(10)
        if item.is_selected:
            name.add_css_class("at-strong")
        name_row.append(name)
        content.append(name_row)
    bar = Gtk.Box()
    bar.add_css_class("at-selection-bar")
    bar.set_size_request(16, 3)
    bar.set_halign(Gtk.Align.CENTER)
    bar.set_opacity(1.0 if item.is_selected else 0.0)
    content.append(bar)
    on_click(tile, lambda: item.commands.select_account(row.key))
    on_click(tile, lambda: item.commands.tile_menu(row.key), button=3)
    return tile


def _machine_mark() -> Gtk.Widget:
    """A server's mark in the tile's top-left corner (`tile-machine`)."""
    mark = Glyph(icons.SERVER, MACHINE_MARK_SIZE)
    mark.set_name("tile-machine")
    mark.add_css_class("at-tertiary")
    mark.set_halign(Gtk.Align.START)
    mark.set_valign(Gtk.Align.START)
    margins(mark, TILE_CORNER_MARGIN, TILE_CORNER_MARGIN)
    return mark


def _progress_bar(theme: Theme, percent: float) -> Gtk.Widget:
    """A launch's first copy to the server, at the tile's foot (`tile-progress`)."""
    bar = Meter(theme)
    bar.set_value(percent, False)
    bar.set_name("tile-progress")
    bar.set_valign(Gtk.Align.END)
    margins(bar, TILE_CORNER_MARGIN, 0, TILE_CORNER_MARGIN, TILE_CORNER_MARGIN)
    return bar


def list_line(theme: Theme, item: AccountItem, tips: TipRegistry | None = None) -> Gtk.Widget:
    """A line of the list view: the mark on the tile's colour, dot, name, plan, configuration, both percentages, the
    launch method's icon."""
    row = item.row
    line = hbox(8)
    line.set_name(f"tile:{row.key}")
    tag_model(line, item)
    line.add_css_class("at-list-line")
    line.add_css_class("at-hover")
    if item.is_selected:
        line.add_css_class("at-selected")
    _text_tip(line, row, tips)
    mark = Gtk.Overlay()
    mark.set_child(_Tint(theme, row, item))
    agent = AgentMarkView(theme, row.agent, LIST_MARK_SIZE)
    agent.set_halign(Gtk.Align.CENTER)
    agent.set_valign(Gtk.Align.CENTER)
    mark.add_overlay(agent)
    line.append(mark)
    names = hbox(6)
    names.set_hexpand(True)
    if row.is_default:
        names.append(Dot(DEFAULT_DOT_SIZE, lambda: theme.colors.accent_fill))
    name = label(row.name, "at-caption", "at-primary")
    if item.is_selected:
        name.add_css_class("at-strong")
    names.append(name)
    if row.has_plan:
        names.append(label(row.plan, "at-caption", "at-tertiary"))
    if row.has_config:
        names.append(label(row.config_name, "at-caption", "at-tertiary"))
    line.append(names)
    line.append(label(item.rings_text, "at-caption"))
    launch = AppIcon(LAUNCH_ICON_SIZE, "tile-launch")
    launch.show_app(row.launch_app)
    line.append(launch)
    on_click(line, lambda: item.commands.select_account(row.key))
    on_click(line, lambda: item.commands.tile_menu(row.key), button=3)
    return line
