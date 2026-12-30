from __future__ import annotations

import asyncio
from pathlib import Path

from agents_toolkit.testengine.driver import SelectOutcome
from agents_toolkit.testengine.errors import RpcErrorCode
from testengine.fakes import FakeTree, Node, Rig, node, rig, window


def card_tree(taps: list[str]) -> tuple[FakeTree, dict[str, Node]]:
    new_agent = node("CardButton", "card-new-agent", on_tap=lambda: taps.append("new-agent"))
    hidden = node("CardButton", "card-add-confirm", visible=False, on_tap=lambda: taps.append("confirm"))
    disabled = node("CardButton", "card-settings", enabled=False, on_tap=lambda: taps.append("settings"))
    name = node("Entry", "card-add-name", text="")
    check = node("CheckButton", "folders-pinned", state={"isChecked": False})
    language = node("SelectDropDown", "settings-language", state={"selectedValue": "En"})
    controls = {"new": new_agent, "name": name, "check": check, "language": language}
    tree = FakeTree(window("card", new_agent, hidden, disabled, name), window("settings", check, language))
    return tree, controls


def engine_actions(test_rig: Rig) -> list[str]:
    return [
        f"{entry['action']} {entry.get('window', '')}:{entry.get('target', '')}"
        for entry in test_rig.entries()
        if entry["origin"] == "engine" and entry["kind"] == "action"
    ]


def error_code(message: dict[str, object]) -> object:
    error = message["error"]
    assert isinstance(error, dict)
    return error["code"]  # pyright: ignore[reportUnknownVariableType]


def test_hello_tells_the_app_and_its_windows(tmp_path: Path) -> None:
    tree, _controls = card_tree([])
    test_rig = rig(tmp_path, tree)

    hello = asyncio.run(test_rig.call("hello"))["result"]

    assert isinstance(hello, dict)
    assert hello["protocol"] == 1
    assert hello["os"] == "Linux"
    assert hello["started"] is True and hello["loaded"] is True and hello["native"] is False
    assert hello["windows"] == ["card", "settings"]
    assert hello["journal"] == str(tmp_path / "artifacts" / "ui-actions.jsonl")
    assert "version" not in hello


def test_a_click_acts_and_is_journaled_with_the_properties_before_and_after(tmp_path: Path) -> None:
    taps: list[str] = []
    tree, _controls = card_tree(taps)
    test_rig = rig(tmp_path, tree)

    message = asyncio.run(test_rig.call("click", {"target": {"window": "card", "path": ["card-new-agent"]}}))

    assert taps == ["new-agent"]
    result = message["result"]
    assert isinstance(result, dict) and result["id"] == "card-new-agent"
    entry = test_rig.entries()[-1]
    assert entry["origin"] == "engine" and entry["kind"] == "action" and entry["action"] == "click"
    assert entry["window"] == "card" and entry["target"] == "card-new-agent"
    assert entry["elementType"] == "CardButton"
    assert entry["args"] == {"button": "primary", "taps": 1}
    assert isinstance(entry["before"], dict) and isinstance(entry["after"], dict)


def test_a_hidden_disabled_ambiguous_or_misread_click_is_refused(tmp_path: Path) -> None:
    taps: list[str] = []
    tree, _controls = card_tree(taps)
    tree.open.append(window("history", node("CardButton", "card-new-agent")))
    test_rig = rig(tmp_path, tree)

    def code(params: object) -> object:
        return error_code(asyncio.run(test_rig.call("click", params)))

    assert code({"target": "card-add-confirm"}) == RpcErrorCode.NOT_ACTIONABLE
    assert code({"target": "card-settings"}) == RpcErrorCode.NOT_ACTIONABLE
    assert code({"target": "card-new-agent"}) == RpcErrorCode.AMBIGUOUS
    assert code({"target": "card-gone"}) == RpcErrorCode.NOT_FOUND
    assert code({"target": {"window": "card", "path": ["card-new-agent"]}, "button": "middle"}) == (
        RpcErrorCode.INVALID_PARAMS
    )
    assert code({"target": {"window": "card", "path": ["card-new-agent"]}, "taps": 3}) == RpcErrorCode.INVALID_PARAMS
    assert taps == []


def test_fill_and_toggle_change_the_control(tmp_path: Path) -> None:
    tree, controls = card_tree([])
    test_rig = rig(tmp_path, tree)

    filled = asyncio.run(test_rig.call("fill", {"target": "card-add-name", "text": "Work", "submit": True}))
    toggled = asyncio.run(test_rig.call("toggle", {"target": "folders-pinned", "value": True}))

    assert controls["name"].text == "Work"
    filled_props = filled["result"]
    assert isinstance(filled_props, dict) and filled_props["text"] == "Work"
    toggled_props = toggled["result"]
    assert isinstance(toggled_props, dict) and toggled_props["isChecked"] is True
    assert engine_actions(test_rig) == ["fill card:card-add-name", "toggle settings:folders-pinned"]


def test_a_select_with_a_list_of_its_own_journals_the_option_click_a_person_makes(tmp_path: Path) -> None:
    tree, controls = card_tree([])
    test_rig = rig(tmp_path, tree)

    message = asyncio.run(test_rig.call("select", {"target": {"window": "settings", "path": ["settings-language"]},
                                                   "value": "Ru"}))  # fmt: skip

    assert controls["language"].state["selectedValue"] == "Ru"
    result = message["result"]
    assert isinstance(result, dict) and result["selectedValue"] == "Ru"
    assert engine_actions(test_rig) == ["select settings:settings-language", "click settings:select-option:Ru"]
    assert test_rig.entries()[-1]["args"] == {"button": "primary", "taps": 1, "option": "Ru"}


def test_an_app_drawn_select_has_its_option_row_tapped(tmp_path: Path) -> None:
    taps: list[str] = []
    tree, _controls = card_tree(taps)
    tree.open[1].children.append(node("Box", "select-option:Ru", on_tap=lambda: taps.append("Ru")))
    tree.open[1].children[-1].parent = tree.open[1]
    test_rig = rig(tmp_path, tree, select=SelectOutcome.OPENED)

    asyncio.run(test_rig.call("select", {"target": "settings-language", "value": "Ru"}))

    assert taps == ["Ru"]
    assert engine_actions(test_rig) == ["select settings:settings-language", "click settings:select-option:Ru"]


def test_a_wait_answers_once_the_control_meets_it_or_times_out_with_what_it_saw(tmp_path: Path) -> None:
    tree, controls = card_tree([])
    test_rig = rig(tmp_path, tree)

    async def later_checked() -> dict[str, object]:
        waiting = asyncio.ensure_future(
            test_rig.call("waitFor", {"target": "folders-pinned", "match": {"isChecked": True}, "timeoutMs": 2000})
        )
        await asyncio.sleep(0.1)
        controls["check"].state["isChecked"] = True
        return await waiting

    reached = asyncio.run(later_checked())
    timed_out = asyncio.run(test_rig.call("waitFor", {"target": "card-add-confirm", "state": "visible",
                                                      "timeoutMs": 60}))  # fmt: skip
    detached = asyncio.run(test_rig.call("waitFor", {"target": "card-gone", "state": "detached"}))

    result = reached["result"]
    assert isinstance(result, dict) and result["isChecked"] is True
    assert error_code(timed_out) == RpcErrorCode.TIMEOUT
    error = timed_out["error"]
    assert isinstance(error, dict)
    assert error["message"] == "card-add-confirm did not become visible within 60 ms."
    assert error["data"]["last"]["visible"] is False  # pyright: ignore[reportUnknownMemberType, reportIndexIssue]
    assert detached == {"jsonrpc": "2.0", "id": 1, "result": None}


def test_queries_and_trees_read_without_acting(tmp_path: Path) -> None:
    tree, _controls = card_tree([])
    test_rig = rig(tmp_path, tree)

    one = asyncio.run(test_rig.call("query", {"target": "card-gone"}))["result"]
    every = asyncio.run(test_rig.call("queryAll", {"target": {"window": "card", "path": ["card-*"]}}))["result"]
    trees = asyncio.run(test_rig.call("tree", {"window": "settings"}))["result"]
    windows = asyncio.run(test_rig.call("windows"))["result"]

    assert one is None
    assert isinstance(every, list) and len(every) == 4  # pyright: ignore[reportUnknownArgumentType]
    assert isinstance(trees, dict) and list(trees) == ["settings"]  # pyright: ignore[reportUnknownArgumentType]
    assert isinstance(windows, list) and windows[0] == {  # pyright: ignore[reportUnknownArgumentType]
        "name": "card",
        "title": "Card",
        "width": 380,
        "height": 400,
    }
    assert engine_actions(test_rig) == []


def test_a_screenshot_goes_under_the_artifacts_by_a_plain_name(tmp_path: Path) -> None:
    tree, _controls = card_tree([])
    test_rig = rig(tmp_path, tree)

    shot = asyncio.run(test_rig.call("screenshot", {"window": "card", "name": "card-open"}))
    bad = asyncio.run(test_rig.call("screenshot", {"window": "card", "name": "../escape"}))

    assert shot["result"] == {"path": str(tmp_path / "artifacts" / "screenshots" / "card-open.png")}
    assert error_code(bad) == RpcErrorCode.INVALID_PARAMS


def test_a_note_and_the_exit_are_journaled(tmp_path: Path) -> None:
    tree, _controls = card_tree([])
    test_rig = rig(tmp_path, tree)

    note = asyncio.run(test_rig.call("note", {"text": "phase 2"}))["result"]
    exited = asyncio.run(test_rig.call("exit"))["result"]

    assert isinstance(note, dict) and note["kind"] == "note" and note["action"] == "phase 2" and note["seq"] == 1
    assert exited == {"delivered": True}
    assert test_rig.app.exits == 1
    assert test_rig.entries()[-1]["action"] == "exit"


def test_a_fill_of_a_password_box_is_journaled_without_its_text(tmp_path: Path) -> None:
    password = node("PasswordEntry", "add-machine-password", state={"isEmpty": True})
    test_rig = rig(tmp_path, FakeTree(window("add-machine", password)))

    asyncio.run(test_rig.call("fill", {"target": "add-machine-password", "text": "made-up secret"}))

    entry = test_rig.entries()[-1]
    assert entry["args"] == {"text": "(hidden)", "submit": False}
    assert password.text == "made-up secret"
