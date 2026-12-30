"""The state of the app's own menus: which level is shown, where, and what was chosen (the logic of
UI/Components/Menus/MenuLayer.cs; its rows are menus.menu_rows).

The card's "+", the folder arrow, the view button, a tile's and a history tab's menus are drawn over the page by a GTK
layer as large as its parent; this class decides what it draws. While a menu is open, a click beside it closes it
(`dismiss`), the menu sits at the pointer inside the layer (menus.placement) and a long one scrolls. A submenu replaces
the list with its entries under a row that goes back. The layer follows the pointer over its parent while no menu is
open (`remember_pointer`), to know where to open.

A view watches `is_open` (show or hide the layer) and `built` (the rows of the level shown: draw them, then place the
panel with `frame(measure)` and scroll the list to its top); a row's click calls `activate(row)`, Esc calls `back()`.
C# ran a row's action on the next turn of the UI loop (a Mac Catalyst trap); a GTK layer may do the same with
GLib.idle_add, and `activate` ignores a row once the menu has closed.
"""

from __future__ import annotations

import asyncio
from collections.abc import Sequence
from dataclasses import dataclass

from agents_toolkit.presentation.card.bindable import Bindable
from agents_toolkit.presentation.menu import MenuCommand, MenuEntry
from agents_toolkit.presentation.menus import folder_menu, menu_rows, placement
from agents_toolkit.presentation.menus.folder_menu import FolderMenu
from agents_toolkit.presentation.menus.menu_rows import BuiltMenu, Measure, MenuRow, MenuRowKind
from agents_toolkit.presentation.menus.models import MenuFrame

LIST_PADDING = 4.0
STROKE = 1.0
EDGE = 8.0
"""The least distance from the layer's edges; also where a menu opens when the pointer was never seen."""
CORNER = 8.0
CHROME = 2 * (LIST_PADDING + STROKE)
"""The padding and border around the list, on both sides together."""


@dataclass(frozen=True, slots=True)
class _Level:
    title: str | None
    entries: tuple[MenuEntry, ...]


class MenuState(Bindable):
    def __init__(self) -> None:
        super().__init__()
        self._levels: tuple[_Level, ...] = ()
        self._built: BuiltMenu | None = None
        self._pending: asyncio.Future[MenuCommand | None] | None = None
        self._pointer: tuple[float, float] | None = None
        self._anchor = (EDGE, EDGE)
        self._area = (0.0, 0.0)
        self._folders: FolderMenu | None = None
        self._query = ""
        self._hidden: set[str] = set()

    @property
    def is_open(self) -> bool:
        return self._pending is not None

    @property
    def built(self) -> BuiltMenu | None:
        """The rows of the level shown; None while closed."""
        return self._built

    @property
    def folder_search(self) -> FolderMenu | None:
        """The folder menu while its own level is shown (the layer shows the search box above the list)."""
        return self._folders if len(self._levels) == 1 else None

    @property
    def query(self) -> str:
        return self._query

    @property
    def depth(self) -> int:
        """1 for the menu itself, one more for each submenu opened."""
        return len(self._levels)

    def remember_pointer(self, x: float, y: float) -> None:
        """The pointer over the layer's parent, in its coordinates; ignored while a menu is open."""
        if not self.is_open:
            self._pointer = (x, y)

    def show(
        self, menu: Sequence[MenuEntry], area_width: float, area_height: float
    ) -> asyncio.Future[MenuCommand | None]:
        """Opens `menu` at the pointer (the layer's top left when the pointer was never seen), in an area of the
        parent's size, and completes with the chosen command, or None when the menu was closed without one. The menu is
        closed by then, so the caller runs the command (a dialog or a picker it opens does not sit under the menu). An
        open menu is closed first (its caller gets None); an area without size completes with None at once."""
        self._close(None)
        loop = asyncio.get_running_loop()
        if area_width <= 0 or area_height <= 0:
            nothing: asyncio.Future[MenuCommand | None] = loop.create_future()
            nothing.set_result(None)
            return nothing

        pending: asyncio.Future[MenuCommand | None] = loop.create_future()
        self._pending = pending
        self._area = (area_width, area_height)
        self._anchor = self._pointer if self._pointer is not None else (EDGE, EDGE)
        self._levels = (_Level(None, tuple(menu)),)
        self._render()
        self.changed("is_open")
        return pending

    def show_folders(
        self, menu: FolderMenu, area_width: float, area_height: float
    ) -> asyncio.Future[MenuCommand | None]:
        """Opens the card's "New agent in" menu: a search box over its folders, then the rest of it (as `show`)."""
        self._close(None)
        self._folders = menu
        self._query = ""
        self._hidden = set()
        pending = self.show(menu.rest, area_width, area_height)
        self.changed("folder_search")
        return pending

    def search(self, text: str) -> None:
        """The folder menu's search box changed: the folders it matches."""
        if self._folders is None or text == self._query:
            return
        self._query = text
        self._render()

    def start_first(self) -> None:
        """Enter in the search box: starts the first folder it leaves."""
        menu = self._folders
        if menu is None or not self.is_open:
            return
        found = folder_menu.matching(menu, self._query, self._hidden)
        if found:
            _index, row = found[0]
            self._close(MenuCommand(row.folder, row.start, is_default=row.is_default))

    def hide_folder(self, row: MenuRow) -> None:
        """A folder's hide button: the folder leaves the list (saved at once by its action); the menu stays open."""
        if not self.is_open or row.hide is None:
            return
        self._hidden.add(row.text)
        row.hide()
        self._render()

    def activate(self, row: MenuRow) -> None:
        """A row's click: a command closes the menu with it, a submenu opens, the title row goes back."""
        if not self.is_open or not row.tappable:
            return
        match row.kind:
            case MenuRowKind.COMMAND if row.command is not None:
                self._close(row.command)
            case MenuRowKind.SUBMENU if row.submenu is not None:
                self._levels = (*self._levels, _Level(row.submenu.text, row.submenu.items))
                self._render()
            case MenuRowKind.BACK:
                self.back()
            case _:
                pass

    def back(self) -> bool:
        """Esc: back out of a submenu, else close. False when no menu was open (the Esc is someone else's)."""
        if not self.is_open:
            return False
        if len(self._levels) > 1:
            self._levels = self._levels[:-1]
            self._render()
        else:
            self._close(None)
        return True

    def dismiss(self) -> None:
        """Closes an open menu without a choice (a click beside it, the card hides, the window closes)."""
        self._close(None)

    def frame(self, measure: Measure | None = None) -> MenuFrame | None:
        """Where the panel goes and how tall its list may be, from what the shown rows ask for; None while closed. The
        folder menu's list is folder_menu.WIDTH wide and its search box sits above the list, inside the frame."""
        if self._built is None:
            return None
        searching = self.folder_search is not None
        frame = placement.place(
            self._area[0],
            self._area[1],
            self._anchor[0],
            self._anchor[1],
            folder_menu.WIDTH if searching else menu_rows.width(self._built, measure),
            self._built.height + (folder_menu.SEARCH_HEIGHT if searching else 0.0),
            CHROME,
            EDGE,
        )
        if not searching:
            return frame
        return MenuFrame(
            frame.left, frame.top, frame.width, frame.height, max(0.0, frame.list_height - folder_menu.SEARCH_HEIGHT)
        )

    def _render(self) -> None:
        level = self._levels[-1]
        if self._folders is not None and len(self._levels) == 1:
            self._built = folder_menu.build(self._folders, self._query, self._hidden)
        else:
            self._built = menu_rows.build(level.title, level.entries)
        self.changed("built")

    def _close(self, chosen: MenuCommand | None) -> None:
        pending = self._pending
        if pending is None:
            return
        was_folders = self._folders is not None
        self._pending = None
        self._levels = ()
        self._built = None
        self._folders = None
        self._query = ""
        self._hidden = set()
        self.changed("is_open", "built", *(("folder_search",) if was_folders else ()))
        if not pending.done():
            pending.set_result(chosen)
