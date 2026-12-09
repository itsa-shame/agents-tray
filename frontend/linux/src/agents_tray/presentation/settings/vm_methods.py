"""Settings › Launch › Method (UI/Components/Settings/ViewModels/SettingsViewModel.Methods.cs).

The apps agents can start in (asked of the backend when the page shows), the default one and each subscription's own,
drafted like the other choices. An IDE needs the tray's plugin: install_helper(id) installs it, and OK / Apply wait
while a chosen IDE lacks it (only a drafted change of the methods holds them back).
"""

from __future__ import annotations

import logging

from agents_tray.domain import launch_methods as methods_rules
from agents_tray.events import Signal
from agents_tray.presentation.settings import methods_page
from agents_tray.presentation.settings.rows import LaunchMethodRow, SubscriptionMethodRow
from agents_tray.presentation.settings.vm_base import SettingsBase
from agents_tray.presentation.settings.vm_support import start
from agents_tray.protocol.models import (
    HelperInstallOutcome,
    LaunchApp,
    LaunchAppsSnapshot,
    LaunchHelperState,
    LaunchMethods,
    StopAction,
)
from agents_tray.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class MethodsPart(SettingsBase):
    _method_rows: tuple[LaunchMethodRow, ...]
    _subscription_method_rows: tuple[SubscriptionMethodRow, ...]
    _launch_apps: LaunchAppsSnapshot | None
    _loading_apps: bool
    _installing: frozenset[str]
    _install_notes: dict[str, str]
    launch_apps_changed: Signal

    def _init_methods(self) -> None:
        self._method_rows = ()
        self._subscription_method_rows = ()
        self._launch_apps = None
        self._loading_apps = False
        self._installing = frozenset()
        self._install_notes = {}
        self.launch_apps_changed = Signal()

    @property
    def method_rows(self) -> tuple[LaunchMethodRow, ...]:
        return self._method_rows

    @property
    def subscription_method_rows(self) -> tuple[SubscriptionMethodRow, ...]:
        return self._subscription_method_rows

    @property
    def has_subscription_method_rows(self) -> bool:
        return len(self._subscription_method_rows) > 0

    @property
    def is_searching_apps(self) -> bool:
        """The apps are not known yet: the page says it is looking."""
        return self._launch_apps is None

    @property
    def method_blocked_by(self) -> LaunchApp | None:
        """The chosen IDE that lacks the plugin, when one blocks saving (only a drafted change of the methods does)."""
        return self._blocking_app

    @property
    def is_method_blocked(self) -> bool:
        return self._blocking_app is not None

    @property
    def method_blocked_text(self) -> str:
        app = self._blocking_app
        return self._t.format_with(self._t.method_save_blocked, self._t.app_name(app)) if app is not None else ""

    @property
    def launch_apps(self) -> LaunchAppsSnapshot | None:
        """The apps the card and its menus know (the settings' last answer, or the card's own)."""
        return self._launch_apps

    @property
    def _blocking_app(self) -> LaunchApp | None:
        if self._draft.methods is None:
            return None
        return methods_page.blocked_by(self._launch_apps, self._shown_methods)

    @property
    def _shown_methods(self) -> LaunchMethods:
        """The methods the page shows: the drafted ones, else the saved ones."""
        if self._draft.methods is not None:
            return self._draft.methods
        return self._config.launch_methods if self._config is not None else methods_rules.NONE

    @property
    def stop_closes_tab(self) -> bool:
        """Stop closes the agent's tab (the default)."""
        return self._shown_stop == StopAction.CLOSE_TAB

    @property
    def stop_closes_window(self) -> bool:
        """Stop closes the whole window that holds the agent (an IDE's)."""
        return self._shown_stop == StopAction.CLOSE_WINDOW

    @property
    def _shown_stop(self) -> StopAction:
        """The Stop setting the page shows: the drafted one, else the saved one."""
        if self._draft.stop is not None:
            return self._draft.stop
        return self._config.stop_action if self._config is not None else StopAction.CLOSE_TAB

    def choose_stop_action(self, action: StopAction) -> None:
        """A radio of "When Stop ends an agent": drafted like the other choices."""
        self._change(self._with_draft(stop=action))

    def choose_default_method(self, app_id: str) -> None:
        """A radio row: the default method (the system's terminal is stored as none)."""
        apps = self._launch_apps
        chosen = None if apps is not None and app_id == apps.system_id else app_id
        self._change_methods(methods_rules.with_default(self._shown_methods, chosen))

    def choose_subscription_method(self, value: str) -> None:
        """A subscription's select: its key and its choice joined; the default clears its own choice."""
        parsed = methods_page.parse_choice(value)
        if parsed is not None:
            agent, account_id, app_id = parsed
            self._change_methods(methods_rules.with_subscription(self._shown_methods, agent, account_id, app_id))

    def install_helper(self, app_id: str) -> None:
        """ "Install Plugin": the tray's plugin into the IDE, then the apps again."""
        start(self._install_helper_async(app_id), _log, "installing the plugin")

    def show_launch_apps(self, apps: LaunchAppsSnapshot) -> None:
        """The card's own answer (or the page's) about the apps: the page and the blocking follow it."""
        if self._launch_apps == apps:
            return
        self._launch_apps = apps
        self._show_settings()
        self.launch_apps_changed.emit()

    def _refresh_launch_apps(self, fresh: bool) -> None:
        """The apps from the backend (`fresh`: a new scan, as when the page opens or a plugin went in)."""
        if not self._loading_apps:
            start(self._load_launch_apps_async(fresh), _log, "reading the launch methods")

    async def _load_launch_apps_async(self, fresh: bool) -> None:
        self._loading_apps = True
        try:
            self.show_launch_apps(await self._actions.launch_apps(fresh))
        except BackendError:
            _log.exception("launch: the apps could not be read")
        finally:
            self._loading_apps = False

    async def _install_helper_async(self, app_id: str) -> None:
        if app_id in self._installing:
            return
        self._installing = self._installing | {app_id}
        self._show_methods()
        try:
            outcome = await self._actions.install_helper(app_id)
        except BackendError as error:
            outcome = HelperInstallOutcome(state=LaunchHelperState.MISSING, restart_needed=False, error=str(error))
        self._installing = self._installing - {app_id}
        apps = self._launch_apps
        name = self._t.app_name_in(apps, app_id) if apps is not None else app_id
        if outcome.error is not None:
            note = self._t.format_with(self._t.plugin_install_failed, outcome.error)
        elif outcome.restart_needed:
            note = self._t.format_with(self._t.plugin_restart_note, name)
        else:
            note = ""
        self._install_notes = {**self._install_notes, app_id: note}
        self._show_methods()
        await self._load_launch_apps_async(True)

    def _change_methods(self, methods: LaunchMethods) -> None:
        self._change(self._with_draft(methods=methods))

    def _show_methods(self) -> None:
        """The page's rows and the blocking from the apps, the saved methods and the draft."""
        apps = self._launch_apps
        if apps is not None:
            shown = self._shown_methods
            self._set("method_rows", methods_page.rows(apps, shown, self._t, self._installing, self._install_notes))
            self._set("subscription_method_rows", methods_page.subscription_rows(self._tiles, apps, shown, self._t))
        self.changed(
            "is_searching_apps",
            "has_subscription_method_rows",
            "method_blocked_by",
            "is_method_blocked",
            "method_blocked_text",
            "stop_closes_tab",
            "stop_closes_window",
        )

    def _forget_methods(self) -> None:
        """The settings closed: install notes are forgotten (the apps stay known for the card)."""
        self._install_notes = {}
