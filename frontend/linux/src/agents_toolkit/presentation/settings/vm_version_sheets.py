"""The Installations page's sheets (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/ViewModels/SettingsViewModel.VersionSheets.cs): Install… for an agent without installs, Switch
version… and Uninstall… for the selected install. Each runs what the page ran (a terminal on the machine shown) and
waits for the page's own scan to show the result.

What the view binds: `can_open_install`, `can_open_install_actions`; open_install(), open_switch(), open_uninstall()."""

from __future__ import annotations

import logging

from agents_toolkit.domain import agents, installations, semver
from agents_toolkit.presentation.settings.sheets.versions_sheet import VersionsSheet, VersionsSheetKind, Waiting
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.settings.vm_versions import VersionsPart
from agents_toolkit.protocol.models import AgentInstall, AgentKind

_log = logging.getLogger(__name__)


def _nothing() -> str | None:
    return None


class VersionSheetsPart(VersionsPart):
    @property
    def can_open_install(self) -> bool:
        """Install…: the agent shown has no install on the machine shown."""
        return self.has_no_install_rows

    @property
    def can_open_install_actions(self) -> bool:
        """Switch version… and Uninstall…: an install is selected (its sheet says when it cannot run)."""
        model = self._versions_model
        return model is not None and model.selected is not None

    def open_install(self) -> None:
        if not self.can_open_install:
            return
        agent = self._shown_version_agent
        name = agents.display_name(agent)
        self._close_sheet()
        self._open_sheet(
            VersionsSheet(
                VersionsSheetKind.INSTALL,
                self._t,
                lambda t: t.format_with(t.install_sheet_title, name),
                lambda: self._versions_view.can_install,
                lambda: self._run_install(agent),
            )
        )

    def open_switch(self) -> None:
        model = self._versions_model
        install = model.selected if model is not None else None
        if install is None:
            return
        name = agents.display_name(install.agent)
        self._close_sheet()
        self._open_sheet(
            VersionsSheet(
                VersionsSheetKind.SWITCH,
                self._t,
                lambda t: t.format_with(t.switch_sheet_title, name),
                lambda: self._versions_view.can_switch,
                lambda: self._run_switch(install),
                install.executable,
            )
        )

    def open_uninstall(self) -> None:
        model = self._versions_model
        install = model.selected if model is not None else None
        if install is None:
            return
        t = self._t
        name = agents.display_name(install.agent)
        self._close_sheet()
        self._open_sheet(
            VersionsSheet(
                VersionsSheetKind.UNINSTALL,
                t,
                lambda texts: texts.format_with(texts.uninstall_title, name),
                lambda: self._versions_view.can_uninstall,
                lambda: self._run_uninstall(install),
                t.format_with(t.uninstall_text, name, install.executable),
            )
        )

    def _run_install(self, agent: AgentKind) -> Waiting:
        """A terminal installs the agent with the picked method; done once the scan finds an install of it."""
        self.install_agent()

        def done() -> str | None:
            found = installations.default_install(installations.installs_for(self._snapshot, agent))
            if found is None:
                return None
            return self._t.format_with(self._t.versions_installed, agents.display_name(agent), found.version or "")

        return done

    def _run_switch(self, install: AgentInstall) -> Waiting:
        """A terminal moves the install to the picked version; done once the scan shows that version there."""
        model = self._versions_model
        target = model.target if model is not None else None
        if target is None or not self._versions_view.can_switch:
            return _nothing
        self._actions.switch_version(install, target)

        def done() -> str | None:
            now = installations.find(installations.installs_for(self._snapshot, install.agent), install.executable)
            if now is None or not _same_version(now.version, target):
                return None
            return self._t.format_with(self._t.versions_switched, agents.display_name(install.agent), target)

        return done

    def _run_uninstall(self, install: AgentInstall) -> Waiting:
        """A terminal removes the install; done once the scan no longer finds it."""
        if not self._versions_view.can_uninstall:
            return _nothing
        start(self._actions.uninstall(install), _log, "uninstalling an agent")

        def done() -> str | None:
            if installations.find(installations.installs_for(self._snapshot, install.agent), install.executable):
                return None
            name = agents.display_name(install.agent)
            return self._t.format_with(self._t.versions_uninstalled, name, install.executable)

        return done


def _same_version(found: str | None, target: str) -> bool:
    if found == target:
        return True
    have, want = semver.parse(found), semver.parse(target)
    return have is not None and want is not None and have == want
