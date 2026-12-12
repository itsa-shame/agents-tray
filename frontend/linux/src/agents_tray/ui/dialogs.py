"""The app's dialogs as libadwaita alerts (UI/Common/Shell/MauiDialogs.cs; presentation.shell.ports.Dialogs).

Over a libadwaita window (the card, the panel windows) an alert opens inside that window, so the card keeps the focus
while it asks, as the MAUI client's page alerts did.
"""

from __future__ import annotations

import asyncio
from collections.abc import Sequence

from gi.repository import Adw, Gio, GLib, Gtk

_CANCEL = "cancel"
_ACCEPT = "accept"
_DESTROY = "destroy"


async def _ask(dialog: Adw.AlertDialog, owner: object) -> str:
    """Shows the dialog over `owner` (a window, else none) and waits for the response id."""
    done: asyncio.Future[str] = asyncio.get_running_loop().create_future()

    def answered(source: Adw.AlertDialog | None, result: Gio.AsyncResult) -> None:
        response = _CANCEL
        try:
            if source is not None:
                response = source.choose_finish(result)
        except GLib.Error:
            pass
        if not done.done():
            done.set_result(response)

    parent = owner if isinstance(owner, Gtk.Widget) else None
    dialog.choose(parent, None, answered)
    return await done


class AdwDialogs:
    async def alert(self, owner: object, title: str, message: str, cancel: str) -> None:
        dialog = Adw.AlertDialog(heading=title, body=message)
        dialog.add_response(_CANCEL, cancel)
        dialog.set_close_response(_CANCEL)
        await _ask(dialog, owner)

    async def confirm(self, owner: object, title: str, message: str, accept: str, cancel: str) -> bool:
        dialog = Adw.AlertDialog(heading=title, body=message)
        dialog.add_response(_CANCEL, cancel)
        dialog.add_response(_ACCEPT, accept)
        dialog.set_response_appearance(_ACCEPT, Adw.ResponseAppearance.SUGGESTED)
        dialog.set_default_response(_ACCEPT)
        dialog.set_close_response(_CANCEL)
        return await _ask(dialog, owner) == _ACCEPT

    async def choose(
        self,
        owner: object,
        title: str,
        cancel: str,
        destruction: str | None,
        buttons: Sequence[str],
        message: str = "",
    ) -> str | None:
        """The chosen button's text; `cancel` when dismissed, as MAUI's action sheet answers. `message`: what the
        choice is about, under the title (Unmap's question)."""
        dialog = Adw.AlertDialog(heading=title, body=message)
        dialog.add_response(_CANCEL, cancel)
        ids = {f"button-{index}": text for index, text in enumerate(buttons)}
        for response, text in ids.items():
            dialog.add_response(response, text)
        if destruction is not None:
            dialog.add_response(_DESTROY, destruction)
            dialog.set_response_appearance(_DESTROY, Adw.ResponseAppearance.DESTRUCTIVE)
        dialog.set_close_response(_CANCEL)
        response = await _ask(dialog, owner)
        if response == _DESTROY:
            return destruction
        return ids.get(response, cancel)
