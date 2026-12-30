"""Settings › Launch › Method (UI/Components/Settings/ViewModels/SettingsViewModel.Methods.cs).

Laid out like Configurations: a select of the subscriptions ("All subscriptions" first), then the table of the apps
agents can start in (asked of the backend when the page shows) with the picked one's method checked: the default for
all of them, or a subscription's own ("Default (…)" follows the default). Drafted like the other choices. An IDE needs
the tray's plugin: install_helper(id) installs it, and OK / Apply wait while a chosen IDE lacks it (only a drafted
change of the methods holds them back).
"""

from __future__ import annotations

import dataclasses
import logging

from agents_toolkit.domain import launch_methods as methods_rules
from agents_toolkit.events import Signal
from agents_toolkit.presentation.settings import methods_page
from agents_toolkit.presentation.settings.rows import LaunchMethodRow
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import (
    AgentKind,
    AgentSessions,
    HelperInstallOutcome,
    LaunchApp,
    LaunchAppsSnapshot,
    LaunchHelperState,
    LaunchMethods,
    StopAction,
)
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class MethodsPart(SettingsBase):
    _method_scope_options: tuple[SelectOption[str], ...]
    _method_scope: str
    _method_rows: tuple[LaunchMethodRow, ...]
    _launch_apps: LaunchAppsSnapshot | None
    _loading_apps: bool
    _installing: frozenset[str]
    _install_notes: dict[str, str]
    launch_apps_changed: Signal

    def _init_methods(self) -> None:
        self._method_scope_options = ()
        self._method_scope = methods_page.ALL_SCOPE
        self._method_rows = ()
        self._launch_apps = None
        self._loading_apps = False
        self._installing = frozenset()
        self._install_notes = {}
        self.launch_apps_changed = Signal()

    @property
    def method_scope_options(self) -> tuple[SelectOption[str], ...]:
        return self._method_scope_options

    @property
    def selected_method_scope(self) -> str:
        """The select's value: "All subscriptions" or a subscription's key (one that is gone falls back to all)."""
        return self._shown_method_scope

    @property
    def method_rows(self) -> tuple[LaunchMethodRow, ...]:
        return self._method_rows

    @property
    def method_choice_column(self) -> str:
        """The radio column's header: the default for all subscriptions, a subscription's own choice otherwise."""
        return self._t.column_default if self._is_all_method_scope else self._t.method_column_chosen

    @property
    def method_table_help(self) -> str:
        """What the table sets, under it."""
        return self._t.method_help if self._is_all_method_scope else self._t.method_subscriptions_help

    @property
    def method_notes(self) -> str:
        """What the last installs said ("restart Rider…"), one line each, under the table."""
        return "\n".join(row.note for row in self._method_rows if row.has_note)

    @property
    def has_method_notes(self) -> bool:
        return self.method_notes != ""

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
    def stop_options(self) -> tuple[SelectOption[StopAction], ...]:
        """What Stop closes besides the agent: its tab (the default), or the whole window (an IDE's)."""
        return (
            SelectOption(StopAction.CLOSE_TAB, self._t.stop_close_tab),
            SelectOption(StopAction.CLOSE_WINDOW, self._t.stop_close_window),
        )

    @property
    def selected_stop(self) -> StopAction:
        """The Stop setting the page shows: the drafted one, else the saved one."""
        if self._draft.stop is not None:
            return self._draft.stop
        return self._config.stop_action if self._config is not None else StopAction.CLOSE_TAB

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
    def _shown_method_scope(self) -> str:
        """The picked subscription while it is still listed, else all of them."""
        if any(option.value == self._method_scope for option in self._method_scope_options):
            return self._method_scope
        return methods_page.ALL_SCOPE

    @property
    def _is_all_method_scope(self) -> bool:
        return self._shown_method_scope == methods_page.ALL_SCOPE

    def choose_stop_action(self, action: StopAction) -> None:
        """The select "When Stop stops an agent": drafted like the other choices."""
        self._change(self._with_draft(stop=action))

    @property
    def agents_open_sessions(self) -> bool:
        """Agents may open sessions of other agents (docs/open-session/PLAN.md); off until ticked."""
        return self._shown_agent_sessions.open

    @property
    def agents_run_headless(self) -> bool:
        """Agents may run other agents without a terminal; off until ticked."""
        return self._shown_agent_sessions.headless

    def toggle_agents_open_sessions(self) -> None:
        shown = self._shown_agent_sessions
        self._change(self._with_draft(agent_sessions=dataclasses.replace(shown, open=not shown.open)))

    def toggle_agents_run_headless(self) -> None:
        shown = self._shown_agent_sessions
        self._change(self._with_draft(agent_sessions=dataclasses.replace(shown, headless=not shown.headless)))

    @property
    def _shown_agent_sessions(self) -> AgentSessions:
        """What agents may do with others as the page shows it: drafted, else saved."""
        if self._draft.agent_sessions is not None:
            return self._draft.agent_sessions
        return self._config.agent_sessions if self._config is not None else AgentSessions()

    def choose_method_scope(self, scope: str) -> None:
        """The select: "All subscriptions" or a subscription; the table shows its methods."""
        self._method_scope = scope
        self._show_methods()

    def show_methods_of(self, agent: AgentKind, key: str) -> None:
        """The page on `agent`'s subscription of key `key` (a tile's "Edit launch methods…": its AccountRow.key)."""
        self._method_scope = methods_page.key_of(agent, key)
        self._show_methods()

    def choose_method(self, row_id: str) -> None:
        """A row's radio: the default for all subscriptions (the system's terminal is stored as none), else the picked
        subscription's own ("Default (…)" clears it)."""
        subscription = methods_page.parse_key(self._shown_method_scope)
        if subscription is not None:
            agent, account_id = subscription
            own = None if row_id == methods_page.INHERIT_ROW_ID else row_id
            self._change_methods(methods_rules.with_subscription(self._shown_methods, agent, account_id, own))
            return
        apps = self._launch_apps
        chosen = None if apps is not None and row_id == apps.system_id else row_id
        self._change_methods(methods_rules.with_default(self._shown_methods, chosen))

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
        """The select, the table and the blocking from the apps, the subscriptions, the saved methods and the draft."""
        self._set("method_scope_options", methods_page.scope_options(self._tiles, self._t))
        apps = self._launch_apps
        if apps is not None:
            rows = methods_page.rows(
                apps, self._shown_methods, self._shown_method_scope, self._t, self._installing, self._install_notes
            )
            self._set("method_rows", rows)
        self.changed(
            "selected_method_scope",
            "method_choice_column",
            "method_table_help",
            "method_notes",
            "has_method_notes",
            "is_searching_apps",
            "method_blocked_by",
            "is_method_blocked",
            "method_blocked_text",
            "stop_options",
            "selected_stop",
            "agents_open_sessions",
            "agents_run_headless",
        )

    def _forget_methods(self) -> None:
        """The settings closed: install notes are forgotten and the page opens on all subscriptions again (the apps
        stay known for the card)."""
        self._install_notes = {}
        self._method_scope = methods_page.ALL_SCOPE
