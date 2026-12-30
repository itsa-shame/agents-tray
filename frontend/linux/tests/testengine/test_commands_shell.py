from __future__ import annotations

import asyncio
from pathlib import Path

import pytest

from agents_toolkit.design import tray_animation, tray_icon_raster
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.tray_icon_state import TrayIconState
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.presentation.menu import MenuCommand, MenuEntry, SubMenu
from agents_toolkit.protocol.models import HotkeyAction, HotkeyModifiers
from agents_toolkit.testengine import commands_shell
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.shell import EngineShell
from testengine.fakes import FakeTree, Rig, rig, window


class FakeTray:
    """The app's tray handlers: a right click shows `menu` through the shell, as the controller does."""

    def __init__(self, shell: EngineShell, menu: tuple[MenuEntry, ...] | None) -> None:
        self._shell = shell
        self._menu = menu
        self.activations = 0
        self.hotkeys: list[HotkeyAction] = []

    def activate(self) -> None:
        self.activations += 1

    def request_menu(self) -> None:
        if self._menu is not None:
            menu = self._menu
            asyncio.get_running_loop().call_soon(lambda: self._shell.tray_menu_shown(menu))

    def press_hotkey(self, action: HotkeyAction) -> None:
        self.hotkeys.append(action)


def tray_rig(tmp_path: Path, menu: tuple[MenuEntry, ...] | None, ran: list[str]) -> tuple[Rig, FakeTray]:
    del ran
    test_rig = rig(tmp_path, FakeTree(window("card")))
    tray = FakeTray(test_rig.engine.shell, menu)
    test_rig.engine.shell.attach(tray)
    return test_rig, tray


def menu(ran: list[str]) -> tuple[MenuEntry, ...]:
    return (
        MenuCommand("Settings…", lambda: ran.append("settings")),
        SubMenu("Language", (MenuCommand("Русский", lambda: ran.append("ru")),)),
    )


def test_a_right_click_answers_the_menu_the_app_showed_and_an_entry_runs_by_its_texts(tmp_path: Path) -> None:
    ran: list[str] = []
    test_rig, _tray = tray_rig(tmp_path, menu(ran), ran)

    async def run() -> tuple[object, object]:
        shown = (await test_rig.call("tray.menu"))["result"]
        invoked = await test_rig.call("tray.invoke", {"path": ["Language", "Русский"]})
        return shown, invoked

    shown, invoked = asyncio.run(run())

    assert isinstance(shown, list) and shown[0]["text"] == "Settings…"  # pyright: ignore[reportUnknownArgumentType]
    assert invoked == {"jsonrpc": "2.0", "id": 1, "result": None}
    assert ran == ["ru"]
    actions = [(entry["kind"], entry["action"]) for entry in test_rig.entries()]
    assert actions == [("tray", "menu-requested"), ("menu", "shown"), ("menu", "chosen")]


def test_no_menu_shown_is_the_wrong_state(tmp_path: Path, monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setattr(commands_shell, "TRAY_MENU_WAIT", 0.01)
    test_rig, _tray = tray_rig(tmp_path, None, [])

    shown = asyncio.run(test_rig.call("tray.menu"))
    invoked = asyncio.run(test_rig.call("tray.invoke", {"path": ["Settings…"]}))

    for message in (shown, invoked):
        error = message["error"]
        assert isinstance(error, dict) and error["code"] == RpcErrorCode.WRONG_STATE


def test_the_menu_reaches_the_panel_only_when_a_person_drives(tmp_path: Path) -> None:
    driven = rig(tmp_path / "a", FakeTree(window("card")))
    by_hand = rig(tmp_path / "b", FakeTree(window("card")), native=True)

    assert driven.engine.shell.tray_menu_shown(()) is False
    assert by_hand.engine.shell.tray_menu_shown(()) is True


def test_the_tray_state_is_what_the_icon_shows(tmp_path: Path) -> None:
    test_rig, _tray = tray_rig(tmp_path, None, [])
    facts = TrayIconState(32, 12, 3, False, Rgba(0x33, 0x66, 0xCC, 0xFF), waiting=1, finished=2)
    state = tray_animation.at(facts, 0)

    not_yet = asyncio.run(test_rig.call("tray.state"))
    test_rig.app.state = state
    test_rig.engine.shell.tray_updated(tray_icon_raster.render(state), "12 sessions, 3 working")
    shown = asyncio.run(test_rig.call("tray.state"))["result"]

    error = not_yet["error"]
    assert isinstance(error, dict) and error["code"] == RpcErrorCode.WRONG_STATE
    assert shown == {
        "tooltip": "12 sessions, 3 working",
        "sessions": 12,
        "working": 3,
        "waiting": 1,
        "finished": 2,
        "face": "surprised",
        "lamp": "yellow",
        "badge": "9+",
        "drawn": True,
    }


def test_the_tray_click_and_a_shortcut_reach_the_app(tmp_path: Path) -> None:
    test_rig, tray = tray_rig(tmp_path, None, [])

    asyncio.run(test_rig.call("tray.activate"))
    asyncio.run(test_rig.call("hotkey.press", {"action": "toggleCard"}))
    asyncio.run(test_rig.call("hotkey.press", {"action": "History"}))
    bad = asyncio.run(test_rig.call("hotkey.press", {"action": "fly"}))

    assert tray.activations == 1
    assert tray.hotkeys == [HotkeyAction.TOGGLE_CARD, HotkeyAction.HISTORY]
    error = bad["error"]
    assert isinstance(error, dict) and error["code"] == RpcErrorCode.INVALID_PARAMS
    assert "ToggleCard, NewAgent, History" in str(error["message"])  # pyright: ignore[reportUnknownArgumentType]
    pressed = [entry["args"] for entry in test_rig.entries() if entry["action"] == "pressed"]
    assert pressed == [{"action": "ToggleCard"}, {"action": "History"}]


def test_a_chord_without_a_recording_waits_for_the_next_one(tmp_path: Path) -> None:
    test_rig, _tray = tray_rig(tmp_path, None, [])

    async def run() -> tuple[object, KeyChord | None]:
        early = (await test_rig.call("hotkey.record", {"modifiers": "Ctrl, Alt", "key": "K"}))["result"]
        return early, await test_rig.engine.shell.record_hotkey()

    early, chord = asyncio.run(run())

    assert early == {"delivered": False}
    assert chord == KeyChord(modifiers=HotkeyModifiers.CTRL | HotkeyModifiers.ALT, key="K")
    assert commands_shell.parse_modifiers("none") == HotkeyModifiers.NONE
    with pytest.raises(EngineError):
        commands_shell.parse_modifiers("Control")


def test_a_dialog_waits_for_the_clients_button_and_is_journaled(tmp_path: Path) -> None:
    test_rig, _tray = tray_rig(tmp_path, None, [])

    async def run() -> tuple[object, object, bool]:
        asking = asyncio.ensure_future(test_rig.engine.dialogs.confirm(None, "Stop?", "It ends.", "Stop", "Cancel"))
        await asyncio.sleep(0)
        pending = (await test_rig.call("pending"))["result"]
        answered = (await test_rig.call("dialog.answer", {"button": "Stop"}))["result"]
        return pending, answered, await asking

    pending, answered, accepted = asyncio.run(run())

    assert pending == {"dialog": {"dialog": "confirm", "title": "Stop?", "message": "It ends.",
                                  "buttons": ["Stop", "Cancel"]}}  # fmt: skip
    assert answered == {"delivered": True}
    assert accepted is True
    actions = [(entry["origin"], entry["action"]) for entry in test_rig.entries() if entry["kind"] == "dialog"]
    assert actions == [("app", "asked"), ("engine", "answered")]


def test_the_folder_picker_waits_for_the_client_and_a_session_is_not_focused(tmp_path: Path) -> None:
    test_rig, _tray = tray_rig(tmp_path, None, [])
    shell = test_rig.engine.shell

    async def run() -> tuple[object, str | None, bool]:
        picking = asyncio.ensure_future(shell.pick_folder(None, "/home/user"))
        await asyncio.sleep(0)
        pending = (await test_rig.call("pending"))["result"]
        await test_rig.call("picker.answer", {"folder": "/home/user/site"})
        return pending, await picking, await shell.focus_session(42)

    pending, folder, focused = asyncio.run(run())

    assert pending == {"picker": {"initialFolder": "/home/user"}}
    assert folder == "/home/user/site"
    assert focused is True
    assert test_rig.platform.focused == []


def test_a_person_driving_gets_the_native_picker_and_focus(tmp_path: Path) -> None:
    test_rig = rig(tmp_path, FakeTree(window("card")), native=True)
    shell = test_rig.engine.shell

    async def run() -> tuple[str | None, bool]:
        return await shell.pick_folder(None, "/home/user"), await shell.focus_session(42)

    assert asyncio.run(run()) == ("/native/folder", False)
    assert test_rig.platform.focused == [42]


def test_the_key_file_picker_is_answered_the_folder_picker_s_way(tmp_path: Path) -> None:
    test_rig, _tray = tray_rig(tmp_path, None, [])
    shell = test_rig.engine.shell

    async def run() -> tuple[object, str | None]:
        picking = asyncio.ensure_future(shell.pick_file(None))
        await asyncio.sleep(0)
        pending = (await test_rig.call("pending"))["result"]
        await test_rig.call("picker.answer", {"folder": "/home/user/.ssh/id_ed25519"})
        return pending, await picking

    pending, file = asyncio.run(run())

    assert pending == {"picker": {"kind": "file"}}
    assert file == "/home/user/.ssh/id_ed25519"
    pickers = [(entry["action"], entry.get("args")) for entry in test_rig.entries() if entry["kind"] == "picker"]
    assert pickers == [("requested", {"kind": "file"}), ("answered", {"file": "/home/user/.ssh/id_ed25519"})]


def test_a_choice_s_message_is_journaled_with_it(tmp_path: Path) -> None:
    test_rig, _tray = tray_rig(tmp_path, None, [])
    dialogs = test_rig.engine.dialogs

    async def run() -> tuple[object, str | None]:
        asking = asyncio.ensure_future(
            dialogs.choose(
                None, "Stop keeping site in step?", "Cancel", "Delete the copy", ("Keep the copy",), "On it."
            )
        )
        await asyncio.sleep(0)
        pending = (await test_rig.call("pending"))["result"]
        await test_rig.call("dialog.answer", {"button": "Keep the copy"})
        return pending, await asking

    pending, chosen = asyncio.run(run())

    assert pending == {"dialog": {"dialog": "choose", "title": "Stop keeping site in step?", "message": "On it.",
                                  "buttons": ["Keep the copy", "Delete the copy", "Cancel"]}}  # fmt: skip
    assert chosen == "Keep the copy"
