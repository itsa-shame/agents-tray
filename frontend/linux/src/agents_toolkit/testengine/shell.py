"""The platform shell's native parts made drivable and journaled (Services/Shell/EngineShell.cs).

With the engine driving (no `--ui-test-native`) the tray menu is recorded instead of handed to the panel, the folder
picker and shortcut recording wait for the client's answer and a session is not focused; the tray icon, the windows
and their places stay the shell's own. The engine raises the tray's and the shortcuts' events itself
(`activate_tray`, `request_tray_menu`, `press_hotkey`) through the TrayPort the GTK side gives it.

EngineShell is the PlatformActions the controller hands AgentActions, and LinuxShell's observer (ui.shell): the menu
shown, the icon updated, the card shown and hidden.
"""

from __future__ import annotations

import asyncio
import contextlib
from collections.abc import Sequence
from typing import Protocol

from agents_toolkit.design.icon_bitmap import IconBitmap
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.presentation.menu import MenuEntry
from agents_toolkit.presentation.shell.ports import PlatformActions
from agents_toolkit.protocol.models import HotkeyAction
from agents_toolkit.testengine import menu_data
from agents_toolkit.testengine.errors import EngineError, RpcErrorCode
from agents_toolkit.testengine.journal import ActionJournal, JournalEntry, JournalOrigin
from agents_toolkit.testengine.pending import PendingAnswers
from agents_toolkit.testengine.rpc_json import enum_name


class TrayPort(Protocol):
    """The app's handlers of the tray and the shortcuts, as the panel and the desktop would raise them."""

    def activate(self) -> None:
        """A click on the tray icon."""
        ...

    def request_menu(self) -> None:
        """A right click: the app builds its menu and shows it (EngineShell.tray_menu_shown)."""
        ...

    def press_hotkey(self, action: HotkeyAction) -> None: ...


class EngineShell:
    def __init__(self, platform: PlatformActions, journal: ActionJournal, native: bool) -> None:
        self._platform = platform
        self._journal = journal
        self._native = native
        self._tray: TrayPort | None = None
        self._menu_request: asyncio.Future[tuple[MenuEntry, ...]] | None = None
        self.last_tray_menu: tuple[MenuEntry, ...] | None = None
        """The tray menu last shown, for `tray.menu` and `tray.invoke`."""
        self.tray_icon: IconBitmap | None = None
        """The icon the tray shows now, for `tray.state`; None before the tray started."""
        self.tray_tooltip: str | None = None
        self.folders = PendingAnswers[str | None]()
        self.chords = PendingAnswers[KeyChord | None]()

    def attach(self, tray: TrayPort) -> None:
        self._tray = tray

    def close(self) -> None:
        self.folders.cancel_all(None)
        self.chords.cancel_all(None)

    # What the engine raises.

    def activate_tray(self) -> None:
        tray = self._require_tray()
        self._note("tray", "activate", origin=JournalOrigin.ENGINE)
        tray.activate()

    async def request_tray_menu(self, wait: float) -> tuple[MenuEntry, ...] | None:
        """A right click on the tray icon: the app builds its menu (after asking the backend for the recent folders)
        and shows it. The menu it shows within `wait` seconds, else None."""
        tray = self._require_tray()
        shown: asyncio.Future[tuple[MenuEntry, ...]] = asyncio.get_running_loop().create_future()
        self._menu_request = shown
        self._note("tray", "menu-requested", origin=JournalOrigin.ENGINE)
        tray.request_menu()
        with contextlib.suppress(TimeoutError):
            return await asyncio.wait_for(shown, wait)
        return None

    def press_hotkey(self, action: HotkeyAction) -> None:
        tray = self._require_tray()
        self._note("hotkey", "pressed", {"action": enum_name(action)}, JournalOrigin.ENGINE)
        tray.press_hotkey(action)

    # LinuxShell's observer.

    def tray_menu_shown(self, menu: Sequence[MenuEntry]) -> bool:
        """Records the menu; True when the panel shows it too (`--ui-test-native`)."""
        entries = tuple(menu)
        self.last_tray_menu = entries
        request, self._menu_request = self._menu_request, None
        if request is not None and not request.done():
            request.set_result(entries)
        self._note("menu", "shown", {"menu": "tray", "entries": menu_data.of(entries)})
        return self._native

    def tray_updated(self, icon: IconBitmap, tooltip: str) -> None:
        self.tray_icon = icon
        self.tray_tooltip = tooltip

    def card_shown(self) -> None:
        self._note("shell", "card-shown")

    def card_hidden(self) -> None:
        self._note("shell", "card-hidden")

    # PlatformActions.

    async def focus_session(self, pid: int) -> bool:
        self._note("shell", "focus-session", {"pid": pid})
        return await self._platform.focus_session(pid) if self._native else True

    async def pick_folder(self, owner: object | None, initial: str) -> str | None:
        args: dict[str, object] = {"initialFolder": initial}
        self._note("picker", "requested", args)
        if self._native:
            return await self._platform.pick_folder(owner, initial)
        folder = await self.folders.request(args)
        self._note("picker", "cancelled" if folder is None else "answered", {"folder": folder}, JournalOrigin.ENGINE)
        return folder

    async def pick_file(self, owner: object | None) -> str | None:
        """A file picker's answer comes the folder picker's way (`shell.answerPicker`): a path, or None
        (EngineShell.PickFileAsync)."""
        args: dict[str, object] = {"kind": "file"}
        self._note("picker", "requested", args)
        if self._native:
            return await self._platform.pick_file(owner)
        file = await self.folders.request(args)
        self._note("picker", "cancelled" if file is None else "answered", {"file": file}, JournalOrigin.ENGINE)
        return file

    async def record_hotkey(self) -> KeyChord | None:
        self._note("hotkey", "recording")
        if self._native:
            return await self._platform.record_hotkey()
        chord = await self.chords.request({"recording": True})
        action = "recording-cancelled" if chord is None else "recorded"
        self._note("hotkey", action, {"chord": _chord_text(chord)}, JournalOrigin.ENGINE)
        return chord

    def cancel_hotkey_recording(self) -> None:
        if self._native:
            self._platform.cancel_hotkey_recording()
        else:
            self.chords.cancel_all(None)

    def _require_tray(self) -> TrayPort:
        if self._tray is None:
            raise EngineError(RpcErrorCode.WRONG_STATE, "The app has not started its tray yet.")
        return self._tray

    def _note(
        self,
        kind: str,
        action: str,
        args: dict[str, object] | None = None,
        origin: JournalOrigin = JournalOrigin.APP,
    ) -> None:
        self._journal.append(JournalEntry(origin=origin, kind=kind, action=action, args=args))


def _chord_text(chord: KeyChord | None) -> str | None:
    if chord is None:
        return None
    return f"{enum_name(chord.modifiers)} {chord.key or ''}".strip()
