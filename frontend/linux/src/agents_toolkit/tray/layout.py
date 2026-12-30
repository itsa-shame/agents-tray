"""Stable ids for the tray menu's items (App.Linux/Tray/Menu/StableMenuIds.cs, MenuLayout.cs).

An id stands for one item with one set of properties, never another: an item keeps the id of its path (the keys from
the root down to it, a repeat among its siblings counted), a new path gets a new id, and no id is given out twice.
GNOME's AppIndicator extension merges an updated layout into the items it has by id and keeps properties the new item
no longer has: with ids numbered afresh on every rebuild, a separator turned into "Language ›" and "Add subscription…"
took the language's check mark. The key of an item is everything its properties come from. Plain Python: no gi.
"""

from __future__ import annotations

from collections.abc import Callable, Mapping, Sequence
from dataclasses import dataclass
from typing import assert_never

from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, MenuSeparator, SubMenu

# Control characters no menu text holds, so a key with "/" or "#1" in it never meets another item's path.
_LEVEL_MARK = "\u001f"
_REPEAT_MARK = "\u001e"
_FIRST_ID = 1


@dataclass(frozen=True, slots=True)
class LayoutNode[T]:
    id: int
    item: T
    children: tuple[LayoutNode[T], ...]


@dataclass(frozen=True, slots=True)
class MenuLayout[T]:
    """One state of the menu as the panel sees it; id 0 is the root, which is no item of its own."""

    revision: int
    shape: str
    items: tuple[LayoutNode[T], ...]
    by_id: Mapping[int, LayoutNode[T]]

    def find(self, item_id: int) -> LayoutNode[T] | None:
        """The item with `item_id`; None for the root (0) and for an id this layout does not have."""
        return self.by_id.get(item_id)

    @staticmethod
    def empty() -> MenuLayout[T]:
        """Before the first menu: revision 1, no items."""
        return MenuLayout[T](revision=1, shape="", items=(), by_id={})


def key_of(entry: MenuEntry) -> str:
    """Everything an item's properties come from: one key, one id, one set of properties."""
    match entry:
        case MenuSeparator():
            return "-"
        case SubMenu():
            return "submenu:" + entry.text
        case MenuCommand():
            return f"command:{int(entry.is_checked)}{int(entry.is_enabled)}:{entry.text}"
        case _:
            assert_never(entry)


def children_of(entry: MenuEntry) -> tuple[MenuEntry, ...]:
    return entry.items if isinstance(entry, SubMenu) else ()


class StableMenuIds[T]:
    """Not thread-safe: one caller at a time (the main loop)."""

    def __init__(self, key: Callable[[T], str], children: Callable[[T], Sequence[T]]) -> None:
        self._key = key
        self._children = children
        self._ids_by_path: dict[str, int] = {}
        self._next_id = _FIRST_ID

    def next(self, previous: MenuLayout[T], items: Sequence[T]) -> MenuLayout[T]:
        """The layout of `items` after `previous`: its revision goes up only when the shape changed."""
        nodes = self._number(items, "")
        shape = _shape(nodes)
        revision = previous.revision if shape == previous.shape else previous.revision + 1
        by_id = {node.id: node for root in nodes for node in _descendants(root)}
        return MenuLayout(revision=revision, shape=shape, items=nodes, by_id=by_id)

    def _number(self, items: Sequence[T], parent_path: str) -> tuple[LayoutNode[T], ...]:
        repeats: dict[str, int] = {}
        nodes: list[LayoutNode[T]] = []
        for item in items:
            path = parent_path + _LEVEL_MARK + self._key(item)
            repeat = repeats.get(path, 0)
            repeats[path] = repeat + 1
            if repeat > 0:
                path += _REPEAT_MARK + str(repeat)
            nodes.append(LayoutNode(self._id_of(path), item, self._number(self._children(item), path)))
        return tuple(nodes)

    def _id_of(self, path: str) -> int:
        known = self._ids_by_path.get(path)
        if known is not None:
            return known
        new_id = self._next_id
        self._next_id += 1
        self._ids_by_path[path] = new_id
        return new_id


def menu_ids() -> StableMenuIds[MenuEntry]:
    """Ids for the tray's menu entries."""
    return StableMenuIds[MenuEntry](key_of, children_of)


def _descendants[T](node: LayoutNode[T]) -> list[LayoutNode[T]]:
    found = [node]
    for child in node.children:
        found.extend(_descendants(child))
    return found


def _shape[T](nodes: Sequence[LayoutNode[T]]) -> str:
    """The ids in order with their children: equal shapes need no new revision."""
    return ",".join(str(node.id) if not node.children else f"{node.id}({_shape(node.children)})" for node in nodes)


def escape_label(text: str) -> str:
    """dbusmenu labels use '_' for access keys; folder names keep theirs."""
    return text.replace("_", "__")
