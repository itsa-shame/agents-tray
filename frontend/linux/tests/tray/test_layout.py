"""The cases of App.Linux.Tests/Tray/Menu/StableMenuIdsTests.cs."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.presentation.menu import MenuCommand, MenuSeparator, SubMenu
from agents_toolkit.tray.layout import MenuLayout, StableMenuIds, escape_label, key_of


@dataclass(frozen=True, eq=False)
class Item:
    key: str
    children: tuple[Item, ...] = ()


EMPTY = MenuLayout[Item].empty()


def _ids() -> StableMenuIds[Item]:
    return StableMenuIds[Item](lambda item: item.key, lambda item: item.children)


def leaf(key: str) -> Item:
    return Item(key)


def sub(key: str, *children: Item) -> Item:
    return Item(key, children)


def test_numbers_the_items_from_one_and_leaves_zero_to_the_root() -> None:
    layout = _ids().next(EMPTY, [leaf("a"), leaf("b")])

    assert [node.id for node in layout.items] == [1, 2]
    assert layout.find(0) is None


def test_the_first_menu_raises_the_revision_of_the_empty_one() -> None:
    assert _ids().next(EMPTY, [leaf("a")]).revision == EMPTY.revision + 1


def test_the_same_items_keep_their_ids_and_the_revision() -> None:
    ids = _ids()
    first = ids.next(EMPTY, [leaf("a"), sub("s", leaf("c"))])
    second = ids.next(first, [leaf("a"), sub("s", leaf("c"))])

    assert first.shape == second.shape
    assert first.revision == second.revision


def test_a_layout_with_the_same_shape_still_carries_the_new_items() -> None:
    ids = _ids()
    first = ids.next(EMPTY, [leaf("a")])
    fresh = leaf("a")
    second = ids.next(first, [fresh])

    assert second.items[0].item is fresh
    found = second.find(second.items[0].id)
    assert found is not None and found.item is fresh


def test_a_changed_key_gets_a_new_id_and_raises_the_revision() -> None:
    ids = _ids()
    first = ids.next(EMPTY, [leaf("a"), leaf("b")])
    second = ids.next(first, [leaf("a"), leaf("b checked")])

    assert first.items[0].id == second.items[0].id
    assert first.items[1].id != second.items[1].id
    assert second.revision == first.revision + 1


def test_an_id_never_passes_to_another_key() -> None:
    ids = _ids()
    first = ids.next(EMPTY, [leaf("separator"), leaf("x")])
    second = ids.next(first, [sub("Language"), leaf("x")])

    assert first.items[0].id != second.items[0].id
    assert first.items[0].id not in second.by_id


def test_a_key_that_comes_back_gets_its_old_id() -> None:
    ids = _ids()
    first = ids.next(EMPTY, [leaf("a")])
    second = ids.next(first, [leaf("b")])
    third = ids.next(second, [leaf("a")])

    assert third.items[0].id == first.items[0].id


def test_equal_siblings_get_ids_of_their_own_that_stay() -> None:
    ids = _ids()
    first = ids.next(EMPTY, [leaf("-"), leaf("a"), leaf("-")])
    second = ids.next(first, [leaf("-"), leaf("a"), leaf("-")])

    assert first.items[0].id != first.items[2].id
    assert [node.id for node in first.items] == [node.id for node in second.items]


def test_the_same_key_under_another_parent_is_another_item() -> None:
    layout = _ids().next(EMPTY, [sub("x", leaf("a")), sub("y", leaf("a"))])

    assert layout.items[0].children[0].id != layout.items[1].children[0].id


def test_keys_may_hold_any_text_without_meeting_another_items_path() -> None:
    layout = _ids().next(EMPTY, [leaf("proj"), leaf("proj"), leaf("proj#1"), leaf("a/b"), sub("a", leaf("b"))])

    assert len(layout.by_id) == 6


def test_every_item_is_found_by_its_id_children_too() -> None:
    layout = _ids().next(EMPTY, [leaf("a"), sub("s", leaf("c"))])
    child = layout.items[1].children[0]

    assert layout.find(child.id) is child
    assert len(layout.by_id) == 3
    assert layout.find(99) is None


def test_moving_an_item_changes_the_shape() -> None:
    ids = _ids()
    first = ids.next(EMPTY, [leaf("a"), leaf("b")])
    second = ids.next(first, [leaf("b"), leaf("a")])

    assert first.shape != second.shape
    assert second.revision == first.revision + 1


def test_a_menu_entry_s_key_is_everything_its_properties_come_from() -> None:
    assert key_of(MenuSeparator()) == "-"
    assert key_of(SubMenu("Language", ())) == "submenu:Language"
    assert key_of(MenuCommand("English", lambda: None, is_checked=True)) == "command:11:English"
    assert key_of(MenuCommand("Quit", lambda: None, is_enabled=False)) == "command:00:Quit"


def test_underscores_are_doubled_so_the_panel_shows_them() -> None:
    assert escape_label("my_project") == "my__project"
