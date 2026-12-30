from __future__ import annotations

import pytest

from agents_toolkit.testengine import tree_dump
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.finder import find, find_all, find_one, matches_id
from agents_toolkit.testengine.rpc_params import UiTarget
from agents_toolkit.testengine.tree import is_shown, path_of, window_name_of
from testengine.fakes import FakeTree, node, window


def settings_tree() -> FakeTree:
    """The settings laid out twice (the window's tree and the card's tabs, one hidden), a table with rows."""
    tree_nav = node("Box", "settings-nav:Language")
    tabs_nav = node("Box", "settings-nav:Language")
    rows = node(
        "Box",
        "subscriptions-rows",
        node("Box", "subscription:work", node("Button", "rename"), node("Label", label="Work")),
        node("Box", "subscription:main", node("Button", "rename")),
    )
    settings = window(
        "settings",
        node("Box", None, tree_nav),
        node("Box", None, tabs_nav, visible=False),
        rows,
        node("Button", "settings-ok"),
    )
    card = window("card", node("Button", "settings-ok"))
    return FakeTree(settings, card)


def test_an_id_matches_itself_and_a_star_every_id_it_starts() -> None:
    assert matches_id("install:/usr/bin/claude", "install:*")
    assert matches_id("settings-ok", "settings-ok")
    assert not matches_id("settings-ok-2", "settings-ok")
    assert not matches_id(None, "*")
    assert not matches_id("", "*")


def test_each_id_of_a_path_is_looked_up_inside_what_the_one_before_found() -> None:
    tree = settings_tree()

    rename = find(tree, UiTarget("settings", ("subscription:work", "rename")))

    assert path_of(tree, rename) == "subscriptions-rows > subscription:work > rename"
    assert window_name_of(tree, rename) == "settings"
    assert len(find_all(tree, UiTarget("settings", ("subscriptions-rows", "subscription:*")))) == 2
    assert len(find_all(tree, UiTarget("settings", ("subscription:*", "rename")))) == 2


def test_of_several_matches_the_one_shown_is_meant() -> None:
    tree = settings_tree()

    nav = find(tree, UiTarget.of("settings-nav:Language", "settings"))

    assert is_shown(tree, nav)


def test_several_shown_matches_are_ambiguous_and_none_is_not_found_with_the_trees() -> None:
    tree = settings_tree()

    with pytest.raises(EngineError) as ambiguous:
        find_one(tree, UiTarget.of("settings-ok"))
    assert ambiguous.value.code == RpcErrorCode.AMBIGUOUS
    assert "2 controls match settings-ok" in ambiguous.value.message

    assert find_one(tree, UiTarget.of("settings-ok", "card")) is not None
    assert find_one(tree, UiTarget.of("settings-gone")) is None
    with pytest.raises(EngineError) as missing:
        find(tree, UiTarget.of("settings-gone", "card"))
    assert missing.value.code == RpcErrorCode.NOT_FOUND
    data = missing.value.data
    assert data == {
        "windows": {"card": {"type": "Window", "id": "card", "children": [{"type": "Button", "id": "settings-ok"}]}}
    }


def test_a_window_that_is_not_open_is_not_found() -> None:
    with pytest.raises(EngineError) as error:
        find_all(settings_tree(), UiTarget.of("settings-ok", "history"))

    assert error.value.code == RpcErrorCode.NOT_FOUND
    assert "open: settings, card" in error.value.message


def test_a_tree_keeps_only_what_is_asked_for() -> None:
    tree = settings_tree()
    settings = tree.open[0]

    ids_only = tree_dump.tree_dump(tree, settings, tree_dump.IDS_ONLY)
    shown = tree_dump.tree_dump(tree, settings, tree_dump.SHOWN)
    full = tree_dump.tree_dump(tree, settings, tree_dump.FULL)

    assert ids_only is not None and shown is not None and full is not None
    assert len(_list(ids_only["children"])) == 3  # the hidden tabs left out
    assert len(_list(full["children"])) == 4
    hidden = _list(full["children"])[1]
    assert isinstance(hidden, dict) and hidden["visible"] is False


def _list(value: object) -> list[object]:
    assert isinstance(value, list)
    return list(value)  # pyright: ignore[reportUnknownArgumentType]
