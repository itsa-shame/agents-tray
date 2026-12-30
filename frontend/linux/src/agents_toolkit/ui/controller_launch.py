"""The launch methods in the controller (UI/Common/Shell/TrayController.Launch.cs).

The apps the backend found, asked at start and whenever the card opens (the settings' Method page asks for itself),
which the tiles' icons and "Launch in" menus show; what an IDE launch tells late (launch.helperSilent); and the
launches "New agent" looks busy for, from their answer until launch.settled (or pending_launches.MAX_AGE at the
latest; all of them when the backend was connected again), a server's also while its call waits for the folder.
"""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Callable
from datetime import UTC, datetime

from gi.repository import Gdk, GLib, GObject

from agents_toolkit.presentation.card.pending_launches import MAX_AGE
from agents_toolkit.presentation.card.view_model import CardViewModel
from agents_toolkit.presentation.settings.page_ids import SettingsPageId
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.presentation.shell.agent_actions import AgentActions
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.models import HelperSilence, LaunchSettled, SessionsSnapshot
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

_SECRET_HINT = "x-kde-passwordManagerHint"
_EXPIRY_MARGIN_SECONDS = 1.0
"""A launch's busy look is checked again this long after its MAX_AGE is over."""


def _now() -> datetime:
    return datetime.now(UTC)


def _copy(text: str) -> None:
    display = Gdk.Display.get_default()
    if display is not None:
        display.get_clipboard().set(text)


def _copy_secret(text: str) -> bool:
    """With the hint password managers give, by which a clipboard manager leaves the text out of its history."""
    display = Gdk.Display.get_default()
    if display is None:
        return False
    value = GObject.Value(GObject.TYPE_STRING, text)
    hint = Gdk.ContentProvider.new_for_bytes(_SECRET_HINT, GLib.Bytes.new(b"secret"))
    return display.get_clipboard().set_content(
        Gdk.ContentProvider.new_union([Gdk.ContentProvider.new_for_value(value), hint])
    )


class LaunchMethodsLink:
    """Keeps the card's apps in step with the settings', tells the silent helper and feeds the card the launches it
    waits on."""

    def __init__(
        self,
        backend: RemoteBackend,
        actions: AgentActions,
        settings: SettingsViewModel,
        model: CardViewModel,
        last: Callable[[], SessionsSnapshot | None],
        show_settings_page: Callable[[SettingsPageId], None],
    ) -> None:
        """`last`: the latest scan (the card is shown again from it); `show_settings_page`: opens a settings page."""
        self._backend = backend
        self._actions = actions
        self._settings = settings
        self._model = model
        self._last = last
        backend.helper_silent.connect(self._tell_silent)
        backend.launch_settled.connect(self._settled)
        backend.prompt_not_typed.connect(actions.tell_prompt_not_typed)
        actions.copy_text = _copy
        actions.copy_secret = _copy_secret
        backend.reconnected.connect(model.reset_launches)
        actions.launch_started.connect(self._started)
        actions.launch_call_returned.connect(self._returned)
        actions.open_method_settings = lambda: show_settings_page(SettingsPageId.METHOD)
        settings.launch_apps_changed.connect(self._show)

    def refresh(self) -> None:
        """Asks the backend for the apps (a scan of a few seconds' age will do); the settings and the card follow."""
        spawn(self._refresh_async(), _log, "launch apps")

    async def _refresh_async(self) -> None:
        try:
            self._settings.show_launch_apps(await self._actions.launch_apps(False))
        except BackendError as error:
            _log.error("launch: the apps could not be read: %s", error.message)

    def _show(self) -> None:
        self._model.launch_apps = self._settings.launch_apps
        last = self._last()
        if last is not None:
            self._model.apply(last, self._backend.state)

    def _tell_silent(self, silence: HelperSilence) -> None:
        self._actions.tell_helper_silent(silence, self._model.launch_apps)

    def _started(self, launch_id: str) -> None:
        """ "New agent" looks busy until the launch settles, or MAX_AGE at the latest."""
        self._model.launch_started(launch_id, _now())
        delay = MAX_AGE.total_seconds() + _EXPIRY_MARGIN_SECONDS
        asyncio.get_running_loop().call_later(delay, lambda: self._model.expire_launches(_now()))

    def _settled(self, settled: LaunchSettled) -> None:
        _log.info("launch: %s %s", settled.launch, settled.settlement.value)
        self._model.launch_settled(settled.launch, _now())

    def _returned(self, placeholder: str) -> None:
        """A server's launch call returned: the client's own pending launch for it is settled (its started launch, if
        any, is waited on by its own id)."""
        self._model.launch_settled(placeholder, _now())
