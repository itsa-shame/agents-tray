"""What the agent versions page loads from the backend: the scan of the installs, the version lists, the plans and the
install methods (UI/Components/Settings/ViewModels/SettingsViewModel.Versions.cs, its loading half; the machine shown
from the Windows client's R7: this computer, or a stored server whose installs, lists and plans are that server's).

The scan runs when the page shows and again while it stays open (every refresh, at most every few seconds; a switch in
a terminal shows up by itself); the version list comes from the feeds, an hour old at most, a failed fetch tried again
after a minute. A plan or method list is asked for once and the page is built again when it arrives.
"""

from __future__ import annotations

import logging
import math
import time
from collections.abc import Callable, Coroutine, Mapping
from datetime import UTC, datetime
from types import MappingProxyType
from typing import Any

from agents_toolkit.domain import installations, machine_views, version_choices
from agents_toolkit.presentation.settings.versions_models import FeedView
from agents_toolkit.presentation.settings.vm_base import AGENT_ORDER, SettingsBase
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.protocol.models import (
    LOCAL_MACHINE_ID,
    AgentFeed,
    AgentInstall,
    AgentKind,
    AgentVersionPref,
    InstallMethod,
    SwitchBlock,
    SwitchPlan,
    SwitchPlanUnsupported,
    VersionChoices,
    VersionsSnapshot,
)
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)

RESCAN_EVERY = 5.0
"""Seconds between two scans while the page stays open (C#: RescanEvery)."""

RETRY_FEED_AFTER = 60.0
"""Seconds before a failed version list is fetched again (C#: RetryFeedAfter)."""

_NEVER = -math.inf  # DateTime.MinValue


class VersionDataPart(SettingsBase):
    _feeds: Mapping[AgentKind, tuple[FeedView, float]]
    _freezes_in_flight: Mapping[AgentKind, bool] | None
    _planning: frozenset[str]
    _plans: Mapping[str, SwitchPlan]
    _install_methods: Mapping[AgentKind, tuple[InstallMethod, ...]]
    _rescan_pending: bool
    _scanned_at: float
    _scanning: bool
    _snapshot: VersionsSnapshot
    _version_agent: AgentKind | None
    _version_machine: str | None

    def _init_version_data(self) -> None:
        self._feeds = MappingProxyType({})
        self._freezes_in_flight = None
        self._planning = frozenset()
        self._plans = MappingProxyType({})
        self._install_methods = MappingProxyType({})
        self._rescan_pending = False
        self._scanned_at = _NEVER
        self._scanning = False
        self._snapshot = installations.EMPTY_SNAPSHOT
        self._version_agent = None
        self._version_machine = None

    @property
    def _shown_version_agent(self) -> AgentKind:
        """The agent the page shows: the chosen one, else this computer's default agent while it is found, else the
        first one found, else Claude."""
        if self._version_agent is not None:
            return self._version_agent
        found = self._found_version_agents()
        config = self._config
        if config is not None and self._shown_version_machine is None and config.default_agent in found:
            return config.default_agent
        return found[0] if found else AgentKind.CLAUDE

    @property
    def _shown_version_machine(self) -> str | None:
        """The server the page shows while it is stored; None for this computer."""
        chosen = self._version_machine
        return chosen if chosen is not None and any(server.id == chosen for server in self._servers) else None

    @property
    def _shown_version_prefs(self) -> Mapping[AgentKind, AgentVersionPref]:
        """The version choices of the machine shown as saved: this computer's settings, else the server's."""
        config = self._config
        if config is None:
            return MappingProxyType({})
        servers = self._state.servers if self._state is not None else ()
        return machine_views.versions_of(config, servers, self._shown_version_machine)

    @property
    def _shown_version_choices(self) -> VersionChoices | None:
        """The drafted choices of the machine shown."""
        machine = self._shown_version_machine
        return self._draft.versions if machine is None else self._server_versions.get(machine)

    def _found_version_agents(self) -> tuple[AgentKind, ...]:
        """The agents with an install the scan found, or counted as installed by the card (on the machine shown)."""
        machine = self._shown_version_machine
        installed = self._installed if machine is None else self._installed_on(machine)
        return tuple(
            agent
            for agent in AGENT_ORDER
            if not installations.is_empty(installations.installs_for(self._snapshot, agent)) or agent in installed
        )

    def _found_or_all_agents(self) -> tuple[AgentKind, ...]:
        """The agents found, else every agent (the configurations page offers these)."""
        found = self._found_version_agents()
        return found if found else AGENT_ORDER

    def _refresh_versions(self, force: bool) -> None:
        """The page shows or stays open: scan again (at most every few seconds unless forced) and load the version
        list."""
        if not self._scanning and (force or time.monotonic() - self._scanned_at > RESCAN_EVERY):
            start(self._scan_versions_async(force), _log, "scanning the agents' installs")
        # Asked for every agent at once: an agent picked later shows its methods without waiting for the backend.
        for agent in AGENT_ORDER:
            self._install_methods_of(agent)
        self._ensure_feed(self._shown_version_agent, force)

    async def _scan_versions_async(self, force: bool) -> None:
        self._scanning = True
        machine = self._shown_version_machine
        try:
            scanned = await self._actions.scan_versions(machine)
            if machine != self._shown_version_machine:
                # Another machine was chosen meanwhile: its own scan follows.
                return
            # A scan that started before a freeze was written must not show the old state.
            writing = self._freezes_in_flight
            self._snapshot = installations.with_freezes(scanned, writing) if writing is not None else scanned
            self._scanned_at = time.monotonic()
            self._update_versions()
            if force:
                self.changed("selected_version_agent")
        finally:
            self._scanning = False
            if self._rescan_pending:
                self._rescan_pending = False
                start(self._scan_versions_async(False), _log, "scanning the agents' installs")

    async def _apply_freezes_async(self, choices: VersionChoices) -> None:
        """The freezes as applied until the write ends, then a scan reads them back (a failed write shows as it is)."""
        freezes = version_choices.freezes_of(choices)
        self._freezes_in_flight = freezes
        self._snapshot = installations.with_freezes(self._snapshot, freezes)
        self._update_versions()
        try:
            await self._actions.apply_freezes(choices)
        finally:
            self._freezes_in_flight = None
            self._rescan_versions_now()

    def _rescan_versions_now(self) -> None:
        """A scan right away (after a scan in progress, which may predate the change)."""
        if self._scanning:
            self._rescan_pending = True
            return
        start(self._scan_versions_async(False), _log, "scanning the agents' installs")

    def _ensure_feed(self, agent: AgentKind, refresh: bool) -> None:
        """The cached list at once, then a fetch when it is missing or old (a failure is tried again after a minute)."""
        start(self._ensure_feed_async(agent, refresh), _log, "loading a version list")

    async def _ensure_feed_async(self, agent: AgentKind, refresh: bool) -> None:
        view, at = self._feeds.get(agent, (None, _NEVER))
        if view is not None and view.loading:
            return
        if view is None:
            cached = await self._cached_feed_async(agent)
            # Another call may have started a fetch meanwhile.
            view, at = self._feeds.get(agent, (None, _NEVER))
            if view is not None and view.loading:
                return
            if view is None and cached is not None:
                view, at = FeedView(feed=cached, loading=False, error=None), _NEVER
                self._set_feed(agent, view, at)
        previous = view.feed if view is not None else None
        fresh = previous is not None and installations.is_fresh(previous, datetime.now(UTC))
        failed_lately = view is not None and view.error is not None and time.monotonic() - at < RETRY_FEED_AFTER
        if refresh or (not fresh and not failed_lately):
            start(self._load_feed_async(agent, refresh, previous), _log, "fetching a version list")

    async def _load_feed_async(self, agent: AgentKind, refresh: bool, previous: AgentFeed | None) -> None:
        self._set_feed(agent, FeedView(feed=previous, loading=True, error=None), time.monotonic())
        machine = self._shown_version_machine
        try:
            feed = await self._actions.version_feed(machine, agent, refresh)
            if machine == self._shown_version_machine:
                self._set_feed(agent, FeedView(feed=feed, loading=False, error=None), time.monotonic())
        except BackendError as error:
            if machine == self._shown_version_machine:
                self._set_feed(agent, FeedView(feed=previous, loading=False, error=error.message), time.monotonic())

    async def _cached_feed_async(self, agent: AgentKind) -> AgentFeed | None:
        try:
            return await self._actions.cached_version_feed(self._shown_version_machine, agent)
        except BackendError:
            return None

    def _set_feed(self, agent: AgentKind, view: FeedView, at: float) -> None:
        self._feeds = {**self._feeds, agent: (view, at)}
        self._update_versions()

    def _plan_safely(self, install: AgentInstall, version: str) -> SwitchPlan | None:
        return self._plan_of(
            f"switch|{install.executable}|{install.version or ''}|{version}",
            lambda: self._actions.plan_switch(install, version),
        )

    def _plan_uninstall_safely(self, install: AgentInstall) -> SwitchPlan | None:
        return self._plan_of(
            f"uninstall|{install.executable}|{install.version or ''}", lambda: self._actions.plan_uninstall(install)
        )

    def _plan_install_safely(self, agent: AgentKind, method: InstallMethod) -> SwitchPlan | None:
        machine = self._shown_version_machine
        return self._plan_of(
            f"install|{machine}|{agent.value}|{method.value}",
            lambda: self._actions.plan_install(machine, agent, method),
        )

    def _plan_of(self, key: str, plan: Callable[[], Coroutine[Any, Any, SwitchPlan]]) -> SwitchPlan | None:
        """A plan the backend made already, else None: it is asked for, and the page is built again when it arrives. A
        plan it cannot make (an install it no longer finds) shows as one that cannot run."""
        known = self._plans.get(key)
        if known is not None:
            return known
        if key not in self._planning:
            self._planning = self._planning | {key}
            start(self._load_plan_async(key, plan), _log, "planning a version change")
        return None

    async def _load_plan_async(self, key: str, plan: Callable[[], Coroutine[Any, Any, SwitchPlan]]) -> None:
        try:
            result: SwitchPlan = await plan()
        except BackendError:
            result = SwitchPlanUnsupported(reason=SwitchBlock.UNKNOWN_INSTALL)
        finally:
            self._planning = self._planning - {key}
        self._plans = {**self._plans, key: result}
        self._update_versions()

    def _install_methods_of(self, agent: AgentKind) -> tuple[InstallMethod, ...] | None:
        """The methods the agent can be installed with, once the backend said; None until then."""
        methods = self._install_methods.get(agent)
        if methods is not None:
            return methods
        machine = self._shown_version_machine
        key = f"methods|{machine}|{agent.value}"
        if key not in self._planning:
            self._planning = self._planning | {key}
            start(self._load_install_methods_async(machine, agent, key), _log, "listing the install methods")
        return None

    async def _load_install_methods_async(self, machine: str | None, agent: AgentKind, key: str) -> None:
        try:
            methods: tuple[InstallMethod, ...] = tuple(await self._actions.install_methods(machine, agent))
        except BackendError:
            # A machine that cannot answer offers no method; the page says why it cannot install.
            methods = ()
        finally:
            self._planning = self._planning - {key}
        if machine != self._shown_version_machine:
            return
        self._install_methods = {**self._install_methods, agent: methods}
        self._update_versions()

    def _choose_version_machine(self, machine_id: str) -> None:
        """The machine select: another machine's installs, lists and plans, read afresh."""
        machine = None if machine_id == LOCAL_MACHINE_ID else machine_id
        if machine == self._version_machine:
            return
        self._version_machine = machine
        self._version_agent = None
        self._snapshot = installations.EMPTY_SNAPSHOT
        self._scanned_at = _NEVER
        self._feeds = MappingProxyType({})
        self._install_methods = MappingProxyType({})
        self._forget_version_picks()
        self._update_versions()
        self._refresh_versions(True)

    def _change_versions(self, change: Callable[[VersionChoices], VersionChoices]) -> None:
        """A change of the machine shown's drafted choices: this computer's draft, or the server's own."""
        machine = self._shown_version_machine
        if machine is None:
            self._change(
                lambda draft: self._with_draft(
                    versions=_or_none(change(draft.versions if draft.versions is not None else version_choices.NONE))
                )(draft)
            )
            return
        current = self._server_versions.get(machine, version_choices.NONE)
        changed = version_choices.against(change(current), self._shown_version_prefs)
        others = {key: value for key, value in self._server_versions.items() if key != machine}
        if changed is not None and not version_choices.is_empty(changed):
            others[machine] = changed
        self._server_versions = MappingProxyType(others)
        self._show_settings()

    async def _apply_server_versions_async(self, machine_id: str, choices: VersionChoices) -> None:
        """A server's drafted installs and freezes written there, then its installs read again."""
        await self._actions.apply_server_versions(machine_id, choices)
        if self._shown_version_machine == machine_id:
            self._rescan_versions_now()

    def _forget_version_picks(self) -> None:
        """The settings closed or the machine changed: the picks go (versions)."""
        raise NotImplementedError


def _or_none(choices: VersionChoices) -> VersionChoices | None:
    return None if version_choices.is_empty(choices) else choices
