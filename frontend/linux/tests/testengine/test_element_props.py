from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.testengine.element_props import MAX_TEXTS, element_props
from agents_toolkit.testengine.tree import Bounds, OptionData
from testengine.fakes import FakeTree, node, window


@dataclass(frozen=True)
class SessionRowModel:
    title: str
    working: bool


@dataclass(frozen=True)
class SessionModel:
    row: SessionRowModel


def test_a_control_reports_what_it_is_shows_and_holds() -> None:
    stop = node("CardButton", "stop", text=None, bounds=Bounds(300.04, 12, 28, 28))
    row = node(
        "Box",
        "session:abc",
        node("Label", label="Explaining the build"),
        node("Label", label=""),
        node("Label", label="hidden", visible=False),
        stop,
        model=SessionModel(SessionRowModel("Explaining the build", True)),
    )
    tree = FakeTree(window("card", node("Box", None, row)))

    props = element_props(tree, row)
    stop_props = element_props(tree, stop)

    assert props["type"] == "Box"
    assert props["id"] == "session:abc"
    assert props["path"] == "session:abc"
    assert props["window"] == "card"
    assert props["visible"] is True and props["enabled"] is True
    assert props["texts"] == ["Explaining the build"]
    assert props["context"] == "SessionModel"
    assert props["model"] == {"Row.Title": "Explaining the build", "Row.Working": True}
    # A control inside the row shows the row's item, as MAUI's inherited BindingContext.
    assert stop_props["path"] == "session:abc > stop"
    assert stop_props["model"] == props["model"]
    assert stop_props["bounds"] == {"x": 300.0, "y": 12, "width": 28, "height": 28}


def test_an_unidentified_control_has_no_model_and_null_values_stay_in() -> None:
    part = node("Box", None, model=SessionModel(SessionRowModel("x", False)))
    tree = FakeTree(window("card", part))

    props = element_props(tree, part)

    assert "model" not in props
    assert props["id"] is None
    assert props["text"] is None
    assert props["bounds"] is None


def test_a_select_reports_its_options_and_state() -> None:
    select = node(
        "SelectDropDown",
        "settings-language",
        state={"selectedValue": "En", "selectedIndex": 0, "isOpen": False},
        options=(OptionData("En", "English"), OptionData("Ru", "Русский")),
        text="English",
    )
    tree = FakeTree(window("settings", select))

    props = element_props(tree, select)

    assert props["selectedValue"] == "En"
    assert props["options"] == [{"value": "En", "text": "English"}, {"value": "Ru", "text": "Русский"}]
    assert props["text"] == "English"


def test_the_texts_inside_stop_at_their_limit() -> None:
    many = node("Box", "details:main", *(node("Label", label=f"line {index}") for index in range(MAX_TEXTS + 3)))
    tree = FakeTree(window("card", many))

    texts = element_props(tree, many)["texts"]

    assert isinstance(texts, list) and len(texts) == MAX_TEXTS  # pyright: ignore[reportUnknownArgumentType]
