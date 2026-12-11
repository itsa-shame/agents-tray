"""The Installations page's actions: scans, version lists, what a switch, install or uninstall would run, the terminals
that run them, the update freeze and the pinned version (UI/Common/Shell/AgentActions.Versions.cs).

The C# partial class is a base class here: AgentActions (agent_actions.py) derives from VersionActions.
"""

from __future__ import annotations

import dataclasses
import logging

from agents_tray.domain import agents, installations, semver, version_choices, version_prefs
from agents_tray.presentation.shell.agent_actions_core import AgentActionsCore
from agents_tray.presentation.tasks import spawn
from agents_tray.protocol.models import (
    AgentFeed,
    AgentInstall,
    AgentKind,
    AgentVersionPref,
    InstallMethod,
    SwitchPlan,
    VersionChoices,
    VersionsSnapshot,
)
from agents_tray.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class VersionActions(AgentActionsCore):
    async def scan_versions(self) -> VersionsSnapshot:
        return await self._backend.installations.snapshot(None)

    async def version_feed(self, agent: AgentKind, refresh: bool) -> AgentFeed:
        return await self._backend.installations.feed(agent, refresh)

    async def cached_version_feed(self, agent: AgentKind) -> AgentFeed | None:
        return await self._backend.installations.cached_feed(agent)

    async def plan_switch(self, install: AgentInstall, version: str) -> SwitchPlan:
        return await self._backend.installations.plan_switch(install, version)

    async def install_methods(self, agent: AgentKind) -> tuple[InstallMethod, ...]:
        return await self._backend.installations.install_methods(None, agent)

    async def plan_install(self, agent: AgentKind, method: InstallMethod) -> SwitchPlan:
        return await self._backend.installations.plan_install(None, agent, method)

    def install_agent(self, agent: AgentKind, method: InstallMethod) -> None:
        """A terminal installing the agent by the method: the CLI plans the command again and runs it."""
        spawn(
            self._tell(self._backend.launch.install(None, agent, method), self._texts.launch_error),
            _log,
            "versions: install",
        )

    async def plan_uninstall(self, install: AgentInstall) -> SwitchPlan:
        return await self._backend.installations.plan_uninstall(install)

    async def uninstall(self, install: AgentInstall) -> None:
        """After a question, a terminal removing the install: the CLI scans again and removes only what it finds."""
        texts = self._texts
        name = agents.display_name(install.agent)
        if await self._confirm(
            texts.format_with(texts.uninstall_title, name),
            texts.format_with(texts.uninstall_text, name, install.executable),
            texts.uninstall_confirm,
        ):
            await self._tell(self._backend.launch.uninstall(install), self._texts.launch_error)

    def switch_version(self, install: AgentInstall, version: str) -> None:
        """A terminal moving the install to the version; a pinned version follows it once the terminal opened."""
        spawn(self._switch_version(install, version), _log, "versions: switch")

    def pin_version(self, agent: AgentKind, version: str) -> None:
        """The version the tray keeps the agent at (agent_versions.pinned)."""
        parsed = semver.parse(version)
        self._save_version_pref(
            agent,
            dataclasses.replace(self._pref_of(agent), pinned=str(parsed) if parsed is not None else None),
        )

    async def apply_freezes(self, choices: VersionChoices) -> None:
        """Freezes or thaws each agent's own updates, then pins the version of the install the tray uses (a freeze)
        or lets it go (a thaw)."""
        for agent, frozen in version_choices.freezes_of(choices).items():
            try:
                installs = await self._backend.installations.set_freeze(None, agent, frozen)
                tray = installations.chosen(installs, self._state.config)
                tray_version = tray.version if tray is not None else None
                self._save_version_pref(
                    agent, dataclasses.replace(self._pref_of(agent), pinned=tray_version if frozen else None)
                )
                shown = tray_version if tray_version is not None else "?"
                _log.info("versions: %s updates %s", agents.code(agent), "frozen at " + shown if frozen else "thawed")
            except BackendError as error:
                _log.exception("versions: could not %s %s", "freeze" if frozen else "thaw", agents.code(agent))
                spawn(self.info(self._texts.action_error, error.message), _log, "versions: tell a failed freeze")

    def set_subscription_config(
        self, agent: AgentKind, account_id: str, choice: str | None, machine_id: str | None = None
    ) -> None:
        """A tile's "Configuration": its own choice of its agent's launch configurations (None follows the agent's
        default, domain.launch.NONE_CHOICE is none, else a configuration's id); a server's subscription chooses among
        the server's, saved there."""
        self._change(lambda: self._backend.settings.set_subscription_config(machine_id, agent, account_id, choice))

    async def _switch_version(self, install: AgentInstall, version: str) -> None:
        if (
            await self._tell(self._backend.launch.switch(install, version), self._texts.launch_error)
            and self._pref_of(install.agent).pinned is not None
        ):
            self.pin_version(install.agent, version)

    def _pref_of(self, agent: AgentKind) -> AgentVersionPref:
        return version_prefs.pref_for(self._state.config.versions, agent)

    def _save_version_pref(self, agent: AgentKind, pref: AgentVersionPref) -> None:
        self._change(lambda: self._backend.settings.set_version_pref(None, agent, pref))
