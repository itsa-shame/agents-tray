"""What the shared code asks of the GTK layer (UI/Common/Shell/ICardHost.cs, IDialogs.cs; the parts of
UI/Common/Platform/IPlatformShell.cs that AgentActions uses). The GTK layer implements them; view models and actions
only call them, so they stay free of gi and testable with fakes.

A window is opaque here (`object`): the GTK layer passes its own windows through.
"""

from __future__ import annotations

from collections.abc import Sequence
from contextlib import AbstractContextManager
from typing import Protocol

from agents_toolkit.domain.hotkeys import KeyChord


class Dialogs(Protocol):
    """The app's dialogs over a window (MauiDialogs; a test build's engine answers them itself)."""

    async def alert(self, owner: object, title: str, message: str, cancel: str) -> None: ...

    async def confirm(self, owner: object, title: str, message: str, accept: str, cancel: str) -> bool: ...

    async def choose(
        self,
        owner: object,
        title: str,
        cancel: str,
        destruction: str | None,
        buttons: Sequence[str],
        message: str = "",
    ) -> str | None:
        """The chosen button's text; `cancel` or None when dismissed. `message`: what the choice is about, under the
        title; "" for none."""
        ...


class CardHost(Protocol):
    """Where actions show their questions and errors: the card, opened first if needed."""

    @property
    def picker_owner(self) -> object | None:
        """The window a folder picker belongs to: the settings window while it is open, else the card."""
        ...

    def dialog_owner(self) -> object:
        """The window an alert goes to: the settings window while it is the active one, else the card (opened)."""
        ...

    def hold_open(self) -> AbstractContextManager[None]:
        """While a dialog or picker is open, losing focus must not hide the card."""
        ...


class PlatformActions(Protocol):
    """The platform shell's part AgentActions uses."""

    async def focus_session(self, pid: int) -> bool:
        """Brings a session's terminal forward; False when it is not found."""
        ...

    async def pick_folder(self, owner: object | None, initial: str) -> str | None:
        """A folder the user picks, or None when they cancel."""
        ...

    async def pick_file(self, owner: object | None) -> str | None:
        """A file the user picks (Add machine's private key, starting in ~/.ssh), or None when they cancel."""
        ...

    async def record_hotkey(self) -> KeyChord | None:
        """The next key combination pressed anywhere; None when cancelled or not supported (Linux: always None)."""
        ...

    def cancel_hotkey_recording(self) -> None: ...
