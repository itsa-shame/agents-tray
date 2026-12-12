"""The agent versions page, "CLI Control" (UI/Components/Settings/ViewModels/SettingsViewModel.Versions.cs, its page
half; the loading half is vm_version_data.py).

A select picks the machine once a server is stored (this computer, or a server: its installs, version lists and plans
are that server's, and its choices are written there), a select picks the agent, the table lists its installs found by
the scan (the radio drafts the one the tray runs), the select under it picks a version for the selected install and
"Switch…" opens a terminal doing it; "Freeze updates" is drafted like every choice and written by OK / Apply. An agent
without installs offers its install methods instead.
"""

from __future__ import annotations

import logging

from agents_tray.domain import agents, installations, version_choices, version_prefs
from agents_tray.presentation.settings import versions_page
from agents_tray.presentation.settings.rows import InstallRow
from agents_tray.presentation.settings.select_option import SelectOption
from agents_tray.presentation.settings.versions_models import (
    EMPTY_VIEW,
    NO_FEED,
    VersionsPageInput,
    VersionsPageModel,
    VersionsPageView,
)
from agents_tray.presentation.settings.vm_base import AGENT_ORDER
from agents_tray.presentation.settings.vm_support import start
from agents_tray.presentation.settings.vm_version_data import VersionDataPart
from agents_tray.protocol.models import LOCAL_MACHINE_ID, AgentKind, InstallMethod

_log = logging.getLogger(__name__)


class VersionsPart(VersionDataPart):
    _install_method: InstallMethod | None
    _install_method_options: tuple[SelectOption[InstallMethod], ...]
    _install_rows: tuple[InstallRow, ...]
    _selected_install_method: InstallMethod | None
    _selected_target_version: str | None
    _switch_install: str | None
    _target_version_options: tuple[SelectOption[str], ...]
    _target_version: str | None
    _version_agent_options: tuple[SelectOption[AgentKind], ...]
    _versions_model: VersionsPageModel | None
    _versions_view: VersionsPageView

    def _init_versions(self) -> None:
        self._init_version_data()
        self._install_method = None
        self._install_method_options = ()
        self._install_rows = ()
        self._selected_install_method = None
        self._selected_target_version = None
        self._switch_install = None
        self._target_version_options = ()
        self._target_version = None
        self._version_agent_options = ()
        self._versions_model = None
        self._versions_view = EMPTY_VIEW

    @property
    def version_agent_options(self) -> tuple[SelectOption[AgentKind], ...]:
        """Every agent; one without installs says so ("Codex (not installed)") and can be installed from here."""
        return self._version_agent_options

    @property
    def selected_version_agent(self) -> AgentKind:
        return self._shown_version_agent

    @property
    def selected_version_machine(self) -> str:
        """The machine the Installations page shows: "local", or a server's id."""
        shown = self._shown_version_machine
        return shown if shown is not None else LOCAL_MACHINE_ID

    @property
    def versions_machine_note(self) -> str:
        """The machine shown is a server that is not connected: why, and that its installs wait for it."""
        return self._machine_note(self._shown_version_machine)

    @property
    def has_versions_machine_note(self) -> bool:
        return bool(self.versions_machine_note)

    @property
    def installs_field_text(self) -> str:
        """The installs table's label: this computer's, or the server's by its name ("Found on build box:")."""
        shown = self._shown_version_machine
        server = next((server for server in self._servers if server.id == shown), None)
        return (
            self._t.format_with(self._t.installs_field_on, server.name)
            if server is not None
            else self._t.installs_field
        )

    @property
    def install_rows(self) -> tuple[InstallRow, ...]:
        return self._install_rows

    @property
    def target_version_options(self) -> tuple[SelectOption[str], ...]:
        return self._target_version_options

    @property
    def selected_target_version(self) -> str | None:
        return self._selected_target_version

    @property
    def versions_view(self) -> VersionsPageView:
        return self._versions_view

    @property
    def has_no_install_rows(self) -> bool:
        return len(self._install_rows) == 0

    @property
    def install_method_options(self) -> tuple[SelectOption[InstallMethod], ...]:
        """The methods an agent without installs can be installed with (empty while it has one)."""
        return self._install_method_options

    @property
    def selected_install_method(self) -> InstallMethod | None:
        return self._selected_install_method

    def choose_version_agent(self, agent: AgentKind) -> None:
        """The agent select."""
        self._version_agent = agent
        self._switch_install = None
        self._target_version = None
        self._install_method = None
        self._update_versions()
        self._ensure_feed(agent, False)

    def choose_version_machine(self, machine_id: str) -> None:
        """The machine select ("local" or a server's id)."""
        self._choose_version_machine(machine_id)

    def choose_install_method(self, method: InstallMethod) -> None:
        self._install_method = method
        self._update_versions()

    def uninstall_agent(self) -> None:
        """ "Uninstall…": after a question, a terminal removes the selected install; the next scans show the result."""
        model = self._versions_model
        if model is not None and model.selected is not None and model.view.can_uninstall:
            start(self._actions.uninstall(model.selected), _log, "uninstalling an agent")

    def install_agent(self) -> None:
        """ "Install…": a terminal installs the agent with the picked method; the next scans show the result."""
        model = self._versions_model
        if model is not None and model.install_method is not None and model.view.can_install:
            self._actions.install_agent(self._shown_version_machine, self._shown_version_agent, model.install_method)

    def rescan(self) -> None:
        """⟳: scans now and fetches the version list again; the plans are made again."""
        self._plans = {}
        self._refresh_versions(True)

    def choose_target_version(self, version: str) -> None:
        """The version select."""
        self._target_version = version
        self._update_versions()

    def switch_version(self) -> None:
        """ "Switch…": a terminal moves the selected install to the picked version."""
        model = self._versions_model
        if model is not None and model.selected is not None and model.target is not None and model.view.can_switch:
            self._actions.switch_version(model.selected, model.target)

    def toggle_freeze(self) -> None:
        """ "Freeze updates", drafted."""
        agent = self._shown_version_agent
        if not self._versions_view.can_freeze:
            return
        frozen = not self._versions_view.freeze_checked
        is_frozen = installations.freeze_of(self._snapshot, agent).is_frozen
        self._change_versions(
            lambda choices: (
                version_choices.without_freeze(choices, agent)
                if frozen == is_frozen
                else version_choices.with_freeze(choices, agent, frozen)
            )
        )

    def switch_back(self) -> None:
        """A frozen agent that moved on: back to the version it was frozen at."""
        agent = self._shown_version_agent
        model = self._versions_model
        tray = model.tray if model is not None else None
        pinned = version_prefs.pref_for(self._shown_version_prefs, agent).pinned
        if tray is not None and pinned is not None and self._versions_view.can_switch_back:
            self._actions.switch_version(tray, pinned)

    def keep_version(self) -> None:
        """A frozen agent that moved on: the version it runs now becomes the one it is frozen at."""
        model = self._versions_model
        tray = model.tray if model is not None else None
        if tray is not None and tray.version is not None:
            self._actions.pin_version(self._shown_version_machine, self._shown_version_agent, tray.version)

    def choose_install(self, executable: str) -> None:
        """A row's radio: the install the tray runs, drafted."""
        agent = self._shown_version_agent
        installs = installations.installs_for(self._snapshot, agent)
        found = installations.find(installs, version_prefs.pref_for(self._shown_version_prefs, agent).install)
        saved = found if found is not None else installations.default_install(installs)
        self._switch_install = executable
        self._change_versions(
            lambda choices: (
                version_choices.without_install(choices, agent)
                if saved is not None and installations.same_path(saved.executable, executable)
                else version_choices.with_install(choices, agent, executable)
            )
        )

    def select_install(self, executable: str) -> None:
        """A tap on a row: the install a switch, an uninstall and the version select act on."""
        self._switch_install = executable
        self._target_version = None
        self._update_versions()

    def _version_agent_choices(self) -> tuple[SelectOption[AgentKind], ...]:
        """Every agent: one without installs is offered too, to be installed from here; its name says so."""
        return tuple(
            SelectOption(
                kind,
                f"{agents.display_name(kind)} ({self._t.not_installed_mark})"
                if installations.is_empty(installations.installs_for(self._snapshot, kind))
                else agents.display_name(kind),
            )
            for kind in AGENT_ORDER
        )

    def _update_versions(self) -> None:
        """Rebuilds the page from the scan, the feeds, the draft and the picks."""
        agent = self._shown_version_agent
        self._set("version_agent_options", self._version_agent_choices())
        self._show_machine_options()
        drafted = self._shown_version_choices
        feed = self._feeds.get(agent)
        model = versions_page.build(
            VersionsPageInput(
                agent=agent,
                installs=installations.installs_for(self._snapshot, agent),
                freeze=installations.freeze_of(self._snapshot, agent),
                saved=version_prefs.pref_for(self._shown_version_prefs, agent),
                draft_install=version_choices.install_of(drafted, agent) if drafted is not None else None,
                draft_freeze=version_choices.freeze_of(drafted, agent) if drafted is not None else None,
                switch_install=self._switch_install,
                target=self._target_version,
                feed=feed[0] if feed is not None else NO_FEED,
                plan=self._plan_safely,
                t=self._t,
                install_methods=self._install_methods_of(agent),
                install_choice=self._install_method,
                install_plan=lambda method: self._plan_install_safely(agent, method),
                uninstall_plan=self._plan_uninstall_safely,
            )
        )
        self._versions_model = model
        self._set(
            "install_method_options",
            tuple(SelectOption(option.method, option.text) for option in model.install_options),
        )
        self._set("selected_install_method", model.install_method)
        self._set(
            "install_rows",
            tuple(
                InstallRow(
                    executable=line.executable,
                    method=line.method,
                    version=line.version,
                    is_tray=line.is_tray,
                    is_on_path=line.is_on_path,
                    is_selected=line.is_selected,
                    on_path_text=self._t.on_path_mark,
                )
                for line in model.lines
            ),
        )
        self._set(
            "target_version_options", tuple(SelectOption(choice.version, choice.text) for choice in model.choices)
        )
        self._set("selected_target_version", model.target)
        self._set("versions_view", model.view)
        self.changed(
            "has_no_install_rows",
            "selected_version_agent",
            "selected_version_machine",
            "versions_machine_note",
            "has_versions_machine_note",
            "installs_field_text",
        )

    def _forget_version_picks(self) -> None:
        """The settings closed: the picks go, the scan and the lists stay for the next opening."""
        self._plans = {}
        self._switch_install = None
        self._target_version = None
        self._install_method = None
