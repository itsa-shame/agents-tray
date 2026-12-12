"""The card's row items and the commands they bind to (UI/Components/Card/ViewModels/AccountItem.cs, PageDot.cs,
RowCommands.cs, SessionItem.cs, TileRowItem.cs).

C#'s ICommand + CommandParameter is a callable here and the view passes the parameter the XAML bound:
`commands.select_account(item.row.key)`, `commands.remove_account(item.row)`, `dot.go(dot.index)`. Items compare by
their data (the callables and the shared RowCommands aside), so a refresh that changes nothing raises nothing.
"""

from __future__ import annotations

from collections.abc import Callable
from dataclasses import KW_ONLY, dataclass, field

from agents_tray.presentation.card.models import AccountRow, RecentRow, SessionRow
from agents_tray.presentation.texts import Texts
from agents_tray.protocol.models import TileColor

_NO_PERCENT = "—"

UNAVAILABLE_OPACITY = 0.45
"""A tile of a server that cannot be reached now (U14)."""


@dataclass(frozen=True, slots=True, eq=False)
class RowCommands:
    """The commands rows bind to. One shared instance (compared by identity), so row items compare equal across
    refreshes while their data stays the same.

    select_account: shows a subscription's details under the tiles (its key, AccountRow.key).
    tile_menu: a right click on a tile: its menu (hide, background, tile settings), the tile's key.
    config_menu: the configuration in a tile's details: the menu to change it, the tile's key.
    toggle_pin: pins a finished session to the top of Recent, or unpins it (its row).
    resolve: a server's session's Resolve: the settings open on its folder's conflicts (its row).
    """

    remove_account: Callable[[AccountRow], None]
    focus: Callable[[SessionRow], None]
    open_folder: Callable[[str | None], None]
    stop: Callable[[SessionRow], None]
    resume: Callable[[RecentRow], None]
    select_account: Callable[[str], None]
    tile_menu: Callable[[str], None]
    config_menu: Callable[[str], None]
    toggle_pin: Callable[[RecentRow], None]
    resolve: Callable[[SessionRow], None]


@dataclass(frozen=True, slots=True)
class AccountItem:
    """A subscription tile with the texts its buttons need (they follow the language). The selected tile's details
    show under the tiles; "New agent" starts the selected tile. The default is chosen in the settings.

    icon: drawn as an icon (TileMode.TWO_ROWS): smaller rings, no name, the default's dot in the corner.
    tint: the background behind the tile, its icon and its list line (config `tiles`).
    progress: a launch from this tile waits for its folder's first copy to a server: how far, 0 to 100; None for none.
    """

    row: AccountRow
    is_selected: bool
    commands: RowCommands
    t: Texts
    _: KW_ONLY
    icon: bool = False
    tint: TileColor = TileColor.NONE
    progress: float | None = None

    @property
    def has_progress(self) -> bool:
        return self.progress is not None

    @property
    def progress_value(self) -> float:
        return self.progress if self.progress is not None else 0.0

    @property
    def show_machine_mark(self) -> bool:
        """A server's tile: its machine's mark in the corner."""
        return self.row.is_server

    @property
    def opacity(self) -> float:
        """A server that cannot be reached: the tile is drawn faint."""
        return 1.0 if self.row.is_available else UNAVAILABLE_OPACITY

    @property
    def show_name(self) -> bool:
        return not self.icon

    @property
    def show_corner_dot(self) -> bool:
        return self.icon and self.row.is_default

    @property
    def config_label(self) -> str:
        """The details' configuration button: the configuration's name, or "no configuration"."""
        return self.row.config_name if self.row.has_config else self.t.no_configuration

    @property
    def config_tip(self) -> str:
        """The configuration button's tooltip, with the whole name the button may cut short."""
        return f"{self.t.configuration_menu}: {self.config_label}"

    @property
    def show_config_mark(self) -> bool:
        """The tile's configuration mark next to its name (a tile, not an icon)."""
        return not self.icon and self.row.has_config

    @property
    def rings_text(self) -> str:
        """The list's line: the outer and the inner ring's percentages ("41% · 22%"), a dash for a ring without data."""
        outer = self.row.five_hour_ring
        inner = self.row.long_ring
        outer_text = outer.percent_text if outer is not None else _NO_PERCENT
        inner_text = inner.percent_text if inner is not None else _NO_PERCENT
        return f"{outer_text} · {inner_text}"


@dataclass(frozen=True, slots=True)
class PageDot:
    """A page's dot under the tiles (more than four): the current one in the accent; a click turns to it
    (`go(index)`)."""

    index: int
    is_current: bool
    go: Callable[[int], None] = field(compare=False)


@dataclass(frozen=True, slots=True)
class SessionItem:
    """A running session's row: `commands.focus(row)`, `commands.open_folder(row.cwd)`, `commands.stop(row)`."""

    row: SessionRow
    commands: RowCommands
    t: Texts


@dataclass(frozen=True, slots=True)
class TileRowItem:
    """A row of subscription tiles."""

    tiles: tuple[AccountItem, ...]

    @property
    def icons(self) -> bool:
        """A row of icons: the narrower gap that spreads eight of them across the area."""
        return bool(self.tiles) and self.tiles[0].icon
