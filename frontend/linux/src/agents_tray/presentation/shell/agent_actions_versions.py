"""The Installations page's actions: scans, version lists, what a switch, install or uninstall would run, the terminals
that run them, the update freeze and the pinned version (UI/Common/Shell/AgentActions.Versions.cs; the machine of each
call from the Windows client's R7: None is this computer, a server's go there).

The C# partial class is a base class here: AgentActions (agent_actions.py) derives from VersionActions.
"""

from __future__ import annotations

import dataclasses
import logging

from agents_tray.domain import agents, installations, machine_views, semver, version_choices, version_prefs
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
    async def scan_versions(self, machine_id: str | None) -> VersionsSnapshot:
        return await self._backend.installations.snapshot(machine_id)

    async def version_feed(self, machine_id: str | None, agent: AgentKind, refresh: bool) -> AgentFeed:
        return await self._backend.installations.feed(agent, refresh, machine_id)

    async def cached_version_feed(self, machine_id: str | None, agent: AgentKind) -> AgentFeed | None:
        return await self._backend.installations.cached_feed(agent, machine_id)

    async def plan_switch(self, install: AgentInstall, version: str) -> SwitchPlan:
        return await self._backend.installations.plan_switch(install, version)

    async def install_methods(self, machine_id: str | None, agent: AgentKind) -> tuple[InstallMethod, ...]:
        return await self._backend.installations.install_methods(machine_id, agent)

    async def plan_install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> SwitchPlan:
        return await self._backend.installations.plan_install(machine_id, agent, method)

    def install_agent(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> None:
        """A terminal installing the agent by the method: the CLI plans the command again and runs it (a server's
        through ssh there)."""
        spawn(
            self._tell(self._backend.launch.install(machine_id, agent, method), self._texts.launch_error),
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

    def pin_version(self, machine_id: str | None, agent: AgentKind, version: str) -> None:
        """The version the tray keeps the agent at on the machine (agent_versions.pinned; a server's there)."""
        parsed = semver.parse(version)
        self._save_version_pref(
            machine_id,
            agent,
            dataclasses.replace(self._pref_of(machine_id, agent), pinned=str(parsed) if parsed is not None else None),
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
                    None,
                    agent,
                    dataclasses.replace(self._pref_of(None, agent), pinned=tray_version if frozen else None),
                )
                shown = tray_version if tray_version is not None else "?"
                _log.info("versions: %s updates %s", agents.code(agent), "frozen at " + shown if frozen else "thawed")
            except BackendError as error:
                _log.exception("versions: could not %s %s", "freeze" if frozen else "thaw", agents.code(agent))
                spawn(self.info(self._texts.action_error, error.message), _log, "versions: tell a failed freeze")

    async def apply_server_versions(self, machine_id: str, choices: VersionChoices) -> None:
        """A server's drafted installs and freezes (its own settings, decision 4): the install the tray runs and the
        version a freeze keeps are saved there; a freeze written there. A failure is told; the rest goes on."""
        for agent, executable in version_choices.installs_of(choices).items():
            await self._set_pref(
                machine_id, agent, dataclasses.replace(self._pref_of(machine_id, agent), install=executable)
            )
        for agent, frozen in version_choices.freezes_of(choices).items():
            await self._apply_server_freeze(machine_id, agent, frozen)

    async def _apply_server_freeze(self, machine_id: str, agent: AgentKind, frozen: bool) -> None:
        try:
            installs = await self._backend.installations.set_freeze(machine_id, agent, frozen)
        except BackendError as error:
            _log.exception(
                "versions: could not %s %s on %s", "freeze" if frozen else "thaw", agents.code(agent), machine_id
            )
            await self.info(self._texts.action_error, error.message)
            return
        prefs = self._pref_of(machine_id, agent)
        found = installations.find(installs, prefs.install)
        tray = found if found is not None else installations.default_install(installs)
        pinned = tray.version if frozen and tray is not None else None
        await self._set_pref(machine_id, agent, dataclasses.replace(prefs, pinned=pinned))
        _log.info("versions: %s updates on %s %s", agents.code(agent), machine_id, "frozen" if frozen else "thawed")

    async def _set_pref(self, machine_id: str, agent: AgentKind, pref: AgentVersionPref) -> bool:
        """A server's version choice saved there now; a failure told."""
        return await self._try_change(lambda: self._backend.settings.set_version_pref(machine_id, agent, pref))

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
            and self._pref_of(install.machine_id, install.agent).pinned is not None
        ):
            self.pin_version(install.machine_id, install.agent, version)

    def _pref_of(self, machine_id: str | None, agent: AgentKind) -> AgentVersionPref:
        """The agent's version choice on the machine: this computer's settings, else the server's own."""
        state = self._state
        return version_prefs.pref_for(machine_views.versions_of(state.config, state.servers, machine_id), agent)

    def _save_version_pref(self, machine_id: str | None, agent: AgentKind, pref: AgentVersionPref) -> None:
        self._change(lambda: self._backend.settings.set_version_pref(machine_id, agent, pref))
