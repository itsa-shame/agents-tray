"""The launch methods in the controller (UI/Common/Shell/TrayController.Launch.cs).

The apps the backend found, asked at start and whenever the card opens (the settings' Method page asks for itself),
which the tiles' icons and "Launch in" menus show; and what an IDE launch tells late (launch.helperSilent).
"""

from __future__ import annotations

import logging
from collections.abc import Callable

from agents_tray.presentation.card.view_model import CardViewModel
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.presentation.settings.view_model import SettingsViewModel
from agents_tray.presentation.shell.agent_actions import AgentActions
from agents_tray.presentation.tasks import spawn
from agents_tray.protocol.backend import RemoteBackend
from agents_tray.protocol.models import HelperSilence, SessionsSnapshot
from agents_tray.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class LaunchMethodsLink:
    """Keeps the card's apps in step with the settings' and tells the silent helper."""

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
