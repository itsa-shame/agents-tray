"""The card's "New agent in" menu with its search (UI/Components/Menus/Models/FolderMenuModel.cs, FolderMenu.cs).

The folders to start in come first, the default one in strong text; a search box above them narrows them (case aside,
anywhere in the path) and each folder but the default has a hide button that leaves it out of "New agent in" at once,
the menu staying open. Under them the rest of the menu (Choose folder…, the default folder, a tile's configuration and
launch method). Ids as on Windows (docs/testing/harness/ui-ids.md): the search `folder-search`, a folder's row
`folder:<n>` and its hide button `folder-hide:<n>`, n being the folder's place in the whole list.
"""

from __future__ import annotations

from collections.abc import Callable, Collection
from dataclasses import dataclass, field

from agents_toolkit.domain.text import fold
from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, MenuSeparator
from agents_toolkit.presentation.menus import menu_rows
from agents_toolkit.presentation.menus.menu_rows import BuiltMenu, MenuRow, MenuRowKind

SEARCH_ID = "folder-search"
SEARCH_HEIGHT = 40.0
"""The search box with the room under it, above the list."""
WIDTH = 340.0
"""The list's width: a path needs room, and the card is narrower than the menu."""


@dataclass(frozen=True, slots=True)
class FolderMenuRow:
    """A folder of the menu. hide: leaves it out of "New agent in" (saved at once); None for the default folder."""

    folder: str
    is_default: bool
    start: Callable[[], None] = field(compare=False)
    hide: Callable[[], None] | None = field(default=None, compare=False)


@dataclass(frozen=True, slots=True)
class FolderMenu:
    folders: tuple[FolderMenuRow, ...]
    rest: tuple[MenuEntry, ...]
    search_placeholder: str
    hide_tip: str
    no_match: str


def row_id(index: int) -> str:
    return f"folder:{index}"


def hide_id(index: int) -> str:
    return f"folder-hide:{index}"


def matching(menu: FolderMenu, query: str, hidden: Collection[str]) -> tuple[tuple[int, FolderMenuRow], ...]:
    """The folders the search leaves, each with its place in the whole list; the ones hidden meanwhile left out."""
    text = fold(query.strip())
    return tuple(
        (index, row)
        for index, row in enumerate(menu.folders)
        if row.folder not in hidden and (not text or text in fold(row.folder))
    )


def build(menu: FolderMenu, query: str, hidden: Collection[str]) -> BuiltMenu:
    """The rows under the search box: the matching folders (or "No folder matches"), a separator, the rest."""
    rest = menu_rows.build(None, (MenuSeparator(), *menu.rest))
    found = matching(menu, query, hidden)
    folders = tuple(
        MenuRow(
            kind=MenuRowKind.COMMAND,
            text=row.folder,
            strong=row.is_default,
            automation_id=row_id(index),
            command=MenuCommand(row.folder, row.start, is_default=row.is_default),
            hide=row.hide,
            hide_id=hide_id(index) if row.hide is not None else None,
        )
        for index, row in found
    )
    none = (MenuRow(kind=MenuRowKind.COMMAND, text=menu.no_match, enabled=False),) if not found else ()
    return BuiltMenu((*folders, *none, *rest.rows), rest.columns)
