"""The rows of a menu level, as data a GTK menu layer draws (UI/Components/Menus/MenuRows.cs without its MAUI views).

Built from MenuEntry data like a WinUI menu: a command (the default entry in strong text, a disabled one greyed out and
inert, a check mark where set), a separator, a submenu (a chevron on the right), and over a submenu's entries a row that
goes back. A list with check marks or a way back gives every row the mark column, and one with submenus the chevron
column, so its texts line up. A row is [mark column] text [chevron column], ROW_HEIGHT tall with ROW_PADDING on either
side, its whole text as its tip; a separator is a hairline SEPARATOR_HEIGHT tall. Marks are design.icons path data.
"""

from __future__ import annotations

import enum
import math
from collections.abc import Callable, Sequence
from dataclasses import dataclass, field

from agents_toolkit.design import icons
from agents_toolkit.domain.text import utf16_length
from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, MenuSeparator, SubMenu

ROW_HEIGHT = 32.0
SEPARATOR_HEIGHT = 9.0
MIN_LIST_WIDTH = 160.0
MARK_COLUMN = 16.0
COLUMN_GAP = 8.0
ROW_PADDING = 8.0
"""Left and right, each."""

FALLBACK_CHAR_WIDTH = 7.5
"""A character's width where a text cannot be measured yet."""

AUTOMATION_PREFIX = "menu-item:"

type Measure = Callable[[str, bool], float]
"""A text's width as the toolkit draws it (the text, whether strong); 0 or less when it cannot tell."""


class MenuRowKind(enum.Enum):
    BACK = "back"
    """A submenu's title over its entries, with a chevron to the left: goes back to the menu it came from."""
    COMMAND = "command"
    SUBMENU = "submenu"
    SEPARATOR = "separator"


@dataclass(frozen=True, slots=True, kw_only=True)
class MenuRow:
    """A row of a menu's list.

    strong: the text in the strong style (the default command, a submenu's title).
    enabled: False greys the text out (a disabled command; it takes no click).
    mark: the icon in the mark column (a check, the back chevron), None for none.
    chevron: the icon in the chevron column (a submenu's), None for none.
    automation_id: `menu-item:<id>` for a command with an id (the test engine finds the row by it).
    hide: a folder row's hide button (the folder menu, menus.folder_menu); None for none. hide_id: that button's id.
    """

    kind: MenuRowKind
    text: str = ""
    strong: bool = False
    enabled: bool = True
    mark: str | None = None
    chevron: str | None = None
    automation_id: str | None = None
    command: MenuCommand | None = None
    submenu: SubMenu | None = None
    hide: Callable[[], None] | None = field(default=None, compare=False)
    hide_id: str | None = None

    @property
    def height(self) -> float:
        return SEPARATOR_HEIGHT if self.kind is MenuRowKind.SEPARATOR else ROW_HEIGHT

    @property
    def tappable(self) -> bool:
        """The row takes a click (and shows the hover fill): the way back, a submenu, an enabled command."""
        return self.kind in (MenuRowKind.BACK, MenuRowKind.SUBMENU) or (
            self.kind is MenuRowKind.COMMAND and self.enabled
        )

    @property
    def has_text(self) -> bool:
        return self.kind is not MenuRowKind.SEPARATOR


@dataclass(frozen=True, slots=True)
class MenuColumns:
    """Whether the list has the mark column and the chevron column."""

    marks: bool
    chevrons: bool

    @property
    def mark_width(self) -> float:
        return MARK_COLUMN + COLUMN_GAP if self.marks else 0.0

    @property
    def chevron_width(self) -> float:
        return COLUMN_GAP + MARK_COLUMN if self.chevrons else 0.0


@dataclass(frozen=True, slots=True)
class BuiltMenu:
    """A built list: its rows, their columns, their total height and the width beside the texts."""

    rows: tuple[MenuRow, ...]
    columns: MenuColumns

    @property
    def height(self) -> float:
        total = 0.0
        for row in self.rows:
            total += row.height
        return total

    @property
    def fixed_width(self) -> float:
        return 2 * ROW_PADDING + self.columns.mark_width + self.columns.chevron_width


def build(title: str | None, entries: Sequence[MenuEntry]) -> BuiltMenu:
    """title: the submenu's title over its entries (a row that goes back); None for the menu itself."""
    columns = MenuColumns(
        title is not None or any(isinstance(entry, MenuCommand) and entry.is_checked for entry in entries),
        any(isinstance(entry, SubMenu) for entry in entries),
    )
    rows: list[MenuRow] = []
    if title is not None:
        rows.append(MenuRow(kind=MenuRowKind.BACK, text=title, strong=True, mark=icons.CHEVRON_LEFT))
        rows.append(MenuRow(kind=MenuRowKind.SEPARATOR))
    rows.extend(_row(entry) for entry in entries)
    return BuiltMenu(tuple(rows), columns)


def width(built: BuiltMenu, measure: Measure | None = None) -> float:
    """The width the list asks for: its widest text as the toolkit measures it (an estimate where it cannot), plus the
    columns beside the texts, at least MIN_LIST_WIDTH."""
    widest = 0.0
    for row in built.rows:
        if not row.has_text:
            continue
        measured = measure(row.text, row.strong) if measure is not None else 0.0
        widest = max(widest, measured if measured > 0 else utf16_length(row.text) * FALLBACK_CHAR_WIDTH)
    return max(MIN_LIST_WIDTH, math.ceil(widest) + built.fixed_width)


def id_of(command_id: str) -> str:
    """The automation id of a command's row: `menu-item:` and the command's id."""
    return AUTOMATION_PREFIX + command_id


def _row(entry: MenuEntry) -> MenuRow:
    match entry:
        case MenuCommand():
            return MenuRow(
                kind=MenuRowKind.COMMAND,
                text=entry.text,
                strong=entry.is_default,
                enabled=entry.is_enabled,
                mark=icons.CHECK if entry.is_checked else None,
                automation_id=id_of(entry.id) if entry.id is not None else None,
                command=entry,
            )
        case SubMenu():
            return MenuRow(kind=MenuRowKind.SUBMENU, text=entry.text, chevron=icons.CHEVRON_RIGHT, submenu=entry)
        case MenuSeparator():
            return MenuRow(kind=MenuRowKind.SEPARATOR)
