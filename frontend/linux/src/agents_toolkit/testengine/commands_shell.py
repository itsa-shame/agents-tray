"""The native parts the engine stands in for: `tray.activate`, `tray.menu`, `tray.state`, `tray.invoke`,
`hotkey.press`, `hotkey.record`, `picker.answer`, `dialog.answer`, `pending` (Commands/ShellCommands.cs).

Linux has no global shortcuts (LinuxShell.supports_hotkeys): as the C# engine did for such a shell, `hotkey.press`
still raises the shortcut's action in the app, and `hotkey.record` answers a recording only if one waits (the settings
offer none on Linux, so the chord is kept and `delivered` is false).
"""

from __future__ import annotations

from agents_toolkit.design import tray_icon_raster
from agents_toolkit.design.robot_face import RobotFace
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.protocol.models import HotkeyAction, HotkeyModifiers
from agents_toolkit.testengine import menu_data
from agents_toolkit.testengine.command_table import CommandTable
from agents_toolkit.testengine.engine import Engine
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode, bad_params
from agents_toolkit.testengine.journal import JournalEntry, JournalOrigin
from agents_toolkit.testengine.rpc_json import compact, enum_name
from agents_toolkit.testengine.rpc_params import RpcParams

TRAY_MENU_WAIT = 1.0
"""Seconds a tray menu request waits for the app's menu (a Linux panel waits as long)."""


def register[N](table: CommandTable, engine: Engine[N]) -> None:
    commands = _ShellCommands(engine)
    (
        table.add("tray.activate", commands.tray_activate)
        .add("tray.menu", commands.tray_menu)
        .add("tray.state", commands.tray_state)
        .add("tray.invoke", commands.tray_invoke)
        .add("hotkey.press", commands.hotkey_press)
        .add("hotkey.record", commands.hotkey_record)
        .add("picker.answer", commands.picker_answer)
        .add("dialog.answer", commands.dialog_answer)
        .add("pending", commands.pending)
    )


def parse_action(name: str) -> HotkeyAction:
    """A shortcut's action by its C# name, any case (`toggleCard`, `ToggleCard`)."""
    for action in HotkeyAction:
        if action.value.lower() == name.lower():
            return action
    names = ", ".join(enum_name(action) for action in HotkeyAction)
    raise bad_params(f"'action' must be one of {names}, not '{name}'.")


def parse_modifiers(text: str) -> HotkeyModifiers:
    """`"Ctrl, Alt"` (C#'s flags text, any case; `None` for none)."""
    members = HotkeyModifiers.__members__
    modifiers = HotkeyModifiers.NONE
    for part in (item.strip() for item in text.split(",")):
        member = members.get(part.upper())
        if member is None:
            names = ", ".join(enum_name(item) for item in members.values())
            raise bad_params(f"'modifiers' must be a combination of {names}.")
        modifiers |= member
    return modifiers


def _face_name(face: RobotFace) -> str:
    """The face's name for a test: the frames of the rolling eyes are one face."""
    still = (RobotFace.MARK, RobotFace.NEUTRAL, RobotFace.SURPRISED)
    return face.value if face in still else "rolling"


class _ShellCommands[N]:
    def __init__(self, engine: Engine[N]) -> None:
        self._engine = engine
        self._shell = engine.shell

    async def tray_activate(self, _params: RpcParams) -> object:
        self._shell.activate_tray()
        return None

    async def tray_menu(self, _params: RpcParams) -> object:
        """A right click on the tray icon; answers the menu the app showed (within a second, as a panel waits)."""
        menu = await self._shell.request_tray_menu(TRAY_MENU_WAIT)
        if menu is None:
            raise EngineError(RpcErrorCode.WRONG_STATE, "The app showed no tray menu.")
        return menu_data.of(menu)

    async def tray_state(self, _params: RpcParams) -> object:
        """The icon's tooltip, the sessions it counts (the working, the waiting ones, those whose turn ended unseen),
        the badge's label (left out without one), the face, the lamp's colour (left out without a lamp), and whether the
        icon handed to the tray is the one drawn for that state."""
        if not self._engine.app.started:
            raise EngineError(RpcErrorCode.WRONG_STATE, "The app has no tray.")
        state = self._engine.app.icon_state()
        if state is None:
            raise EngineError(RpcErrorCode.WRONG_STATE, "The tray icon is not shown yet.")
        shown = self._shell.tray_icon
        return compact(
            tooltip=self._shell.tray_tooltip,
            sessions=state.sessions,
            working=state.working,
            waiting=state.waiting,
            finished=state.finished,
            face=_face_name(state.face),
            lamp=None if state.lamp <= 0 else "yellow" if state.waiting > 0 else "green",
            badge=tray_icon_raster.badge_label(state.sessions) if state.sessions > 0 else None,
            drawn=shown is not None and shown.rgba == tray_icon_raster.render(state).rgba,
        )

    async def tray_invoke(self, params: RpcParams) -> object:
        """Chooses an entry of the tray menu last shown by its texts (`{"path": ["Language", "Русский"]}`)."""
        path = params.strings("path")
        menu = self._shell.last_tray_menu
        if menu is None:
            raise EngineError(RpcErrorCode.WRONG_STATE, "No tray menu was shown; call tray.menu.")
        command = menu_data.find(menu, path)
        self._engine.journal.append(
            JournalEntry(
                origin=JournalOrigin.ENGINE, kind="menu", action="chosen", args={"menu": "tray", "path": list(path)}
            )
        )
        with self._engine.engine_acting():
            command.run()
        return None

    async def hotkey_press(self, params: RpcParams) -> object:
        self._shell.press_hotkey(parse_action(params.string("action")))
        return None

    async def hotkey_record(self, params: RpcParams) -> object:
        """The chord a shortcut recording gets: `{"modifiers": "Ctrl, Alt", "key": "K"}`, or `{"cancel": true}`."""
        if params.optional_bool("cancel") is True:
            return {"delivered": self._shell.chords.answer(None)}
        modifiers = parse_modifiers(params.optional_string("modifiers") or "None")
        chord = KeyChord(modifiers=modifiers, key=params.optional_string("key"))
        return {"delivered": self._shell.chords.answer(chord)}

    async def picker_answer(self, params: RpcParams) -> object:
        return {"delivered": self._shell.folders.answer(params.optional_string("folder"))}

    async def dialog_answer(self, params: RpcParams) -> object:
        return {"delivered": self._engine.dialogs.answers.answer(params.string("button"))}

    async def pending(self, _params: RpcParams) -> object:
        return compact(
            dialog=self._engine.dialogs.answers.waiting,
            picker=self._shell.folders.waiting,
            hotkey=self._shell.chords.waiting,
        )
