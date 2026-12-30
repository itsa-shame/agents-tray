"""The launch configurations page's controls: the agent select, the table's radio and toolbar ("+", −, ⧉, ✎: a new or
the selected configuration in its sheet, docs/settings-sheets/PLAN.md), the subscriptions' selects, and the flags' and
variables' toolbars in the sheet (UI/Components/Settings/ViewModels/SettingsViewModel.Configurations.cs, its commands).
The sheet drafts as the page did; its Cancel takes the draft back to what it was when it opened."""

from __future__ import annotations

import dataclasses
from collections.abc import Callable, Mapping

from agents_toolkit.domain import known_flags, launch, launch_presets
from agents_toolkit.domain.text import fold
from agents_toolkit.presentation.settings.sheets.configuration_sheet import ConfigurationSheet
from agents_toolkit.presentation.settings.vm_configurations import (
    CHOICE_SEPARATOR,
    EMPTY_OPTION,
    INHERIT_OPTION,
    OTHER_OPTION,
    ConfigurationsPart,
)
from agents_toolkit.protocol.models import AgentKind, AgentLaunchConfigs, LaunchConfig

_Snapshot = tuple[Mapping[AgentKind, AgentLaunchConfigs] | None, str | None]


class ConfigCommandsPart(ConfigurationsPart):
    def choose_launch_agent(self, agent: AgentKind) -> None:
        """The agent select."""
        self._launch_agent = agent
        self._selected_config_id = None
        self._update_configurations()

    def choose_config(self, config_id: str | None) -> None:
        """The radio: the configuration "New agent" uses (None = none), drafted."""
        self._selected_config_id = config_id
        self._change_launch(launch.with_default(self._shown_agent_configs, config_id))

    def select_config(self, config_id: str | None) -> None:
        """A tap on a row: the toolbar acts on its configuration."""
        self._selected_config_id = config_id
        self._update_configurations()

    def add_config(self) -> None:
        """ "+": a new configuration in its sheet, empty until another start is picked there."""
        snapshot = self._keep_configs()
        self.add_config_from(EMPTY_OPTION)
        self._open_config_sheet(snapshot, EMPTY_OPTION)

    def edit_config(self, config_id: str | None = None) -> None:
        """✎ and a double click on a row: the configuration in its sheet ("No configuration" has none)."""
        target = config_id if config_id is not None else self._selected_config_id
        if target is None or launch.find(self._shown_agent_configs, target) is None:
            return
        self._selected_config_id = target
        snapshot = self._keep_configs()
        self._update_configurations()
        self._open_config_sheet(snapshot, None)

    def _keep_configs(self) -> _Snapshot:
        """What a configuration's sheet takes the page back to on Cancel: the drafted configurations, the selection."""
        self._close_sheet()
        return self._draft.launch, self._selected_config_id

    def _open_config_sheet(self, snapshot: _Snapshot, start: str | None) -> None:
        """`start`: a new configuration's start (it is drafted already); None for one that is edited."""

        def start_from(choice: str) -> None:
            self._restore_configs(snapshot)
            self.add_config_from(choice)

        self._open_sheet(
            ConfigurationSheet(
                self._t,
                self.new_config_options if start is not None else (),
                start,
                start_from,
                lambda: self._restore_configs(snapshot),
                lambda: self.config_name,
            )
        )

    def _restore_configs(self, snapshot: _Snapshot) -> None:
        drafted, selected = snapshot
        self._selected_config_id = selected
        if self._draft.launch != drafted:
            self._change(self._with_draft(launch=drafted))
        else:
            self._update_configurations()

    def add_config_from(self, choice: str) -> None:
        """The "new configuration" picker: EMPTY_OPTION, or a preset's id."""
        configs = self._shown_agent_configs
        preset = next(
            (item for item in launch_presets.presets_for(self._shown_launch_agent) if item.id == choice), None
        )
        if preset is None:
            name = _unique_name(lambda n: self._t.format_with(self._t.new_configuration_name, n), configs)
            base = LaunchConfig(id="", name=name, arguments=(), environment=())
            seed = name
        else:
            preset_name = preset.name
            name = _unique_name(lambda n: preset_name if n == 1 else f"{preset_name} ({n})", configs, 1)
            base = preset
            seed = preset.id
        config = dataclasses.replace(base, id=launch.new_id(seed, (item.id for item in configs.items)), name=name)
        self._selected_config_id = config.id
        self._change_launch(launch.add(configs, config))

    def remove_config(self) -> None:
        config = self._selected_config
        if config is not None:
            self._selected_config_id = None
            self._change_launch(launch.remove(self._shown_agent_configs, config.id))

    def copy_config(self) -> None:
        config = self._selected_config
        if config is None:
            return
        configs = self._shown_agent_configs
        name = _unique_name(lambda n: f"{config.name} ({n})", configs)
        copy = dataclasses.replace(config, id=launch.new_id(name, (item.id for item in configs.items)), name=name)
        self._selected_config_id = copy.id
        self._change_launch(launch.add(configs, copy))

    def choose_subscription_config(self, value: str) -> None:
        """A subscription's select: its id and its choice joined; the agent's default clears its own choice."""
        at = value.find(CHOICE_SEPARATOR)
        if at <= 0:
            return
        choice = value[at + 1 :]
        configs = launch.with_subscription(
            self._shown_agent_configs, value[:at], None if choice == INHERIT_OPTION else choice
        )
        self._change_launch(configs)

    def add_flag(self, choice: str) -> None:
        """The "Add flag…" select: a known flag, or an empty "other" one (OTHER_OPTION)."""
        if self._selected_config is None:
            return
        spec = None if choice == OTHER_OPTION else known_flags.find(self._shown_launch_agent, choice)
        row = self._flag_editor(spec, spec.flag if spec is not None else "--", None)
        self._set("flag_rows", (*self._flag_rows, row))
        self._select_flag_row(row)
        self._push_editors()

    def remove_flag(self) -> None:
        self._set("flag_rows", tuple(row for row in self._flag_rows if not row.is_selected))
        self._push_editors()

    def move_flag_up(self) -> None:
        self._move_flag(-1)

    def move_flag_down(self) -> None:
        self._move_flag(1)

    def add_variable(self, choice: str) -> None:
        """The "Add variable…" select: a known variable, or an empty "other" one (OTHER_OPTION)."""
        if self._selected_config is None:
            return
        row = self._env_editor(choice if choice != OTHER_OPTION else "", "")
        self._set("env_rows", (*self._env_rows, row))
        self._select_env_row(row)
        self._push_editors()

    def remove_variable(self) -> None:
        self._set("env_rows", tuple(row for row in self._env_rows if not row.is_selected))
        self._push_editors()

    def _move_flag(self, step: int) -> None:
        rows = list(self._flag_rows)
        at = next((index for index, row in enumerate(rows) if row.is_selected), -1)
        if at < 0 or at + step < 0 or at + step >= len(rows):
            return
        rows[at], rows[at + step] = rows[at + step], rows[at]
        self._set("flag_rows", tuple(rows))
        self._push_editors()


def _unique_name(name: Callable[[int], str], configs: AgentLaunchConfigs, first: int | None = None) -> str:
    """The first name not taken by the agent's configurations (case aside), counting from `first` (else one past the
    count)."""
    taken = {fold(item.name) for item in configs.items}
    n = first if first is not None else len(configs.items) + 1
    while fold(name(n)) in taken:
        n += 1
    return name(n)
