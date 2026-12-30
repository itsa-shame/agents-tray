"""The launch configurations page, like an IDE's run configurations
(UI/Components/Settings/ViewModels/SettingsViewModel.Configurations.cs, its state and rebuilding; the toolbar's
methods are in vm_config_commands.py).

A select picks the agent, a table lists its configurations ("without configuration" first; the radio is the one "New
agent" uses; + − ⧉), and the selected one is edited under it: its name, its flags (the agent's known flags from a
select, "other flag…" for any other; − ↑ ↓) and its environment variables, with the command line it adds and its
problems. Everything is drafted like the other pages. The row editors live across refreshes and are rebuilt only when
the configuration shown differs from them (another one selected, Cancel, a change from elsewhere), so typing never
loses the caret.
"""

from __future__ import annotations

import dataclasses
import posixpath

from agents_toolkit.domain import agents, known_flags, launch, launch_presets, launch_rules, telemetry, tray_variables
from agents_toolkit.domain.known_flags import FlagSpec
from agents_toolkit.domain.text import fold
from agents_toolkit.presentation.settings.row_editors import EnvRowEditor, FlagRowEditor
from agents_toolkit.presentation.settings.rows import (
    LaunchConfigRow,
    SubscriptionConfigRow,
    TelemetryRow,
    TrayVariableRow,
)
from agents_toolkit.presentation.settings.select_option import SelectOption
from agents_toolkit.presentation.settings.sheets.configuration_sheet import ConfigurationSheet
from agents_toolkit.presentation.settings.vm_base import SettingsBase
from agents_toolkit.protocol.models import AgentKind, AgentLaunchConfigs, LaunchConfig, SettingsDraft

OTHER_OPTION = "\u0001other"
EMPTY_OPTION = "\u0001empty"
INHERIT_OPTION = "\u0001inherit"
CHOICE_SEPARATOR = "\u0002"
_NEW_LINE = "\n"  # Environment.NewLine where the client runs


class ConfigurationsPart(SettingsBase):
    _config_name: str
    _config_preview: str
    _config_problems: str
    _config_rows: tuple[LaunchConfigRow, ...]
    _editor_for: str | None
    _filling_editors: bool
    _env_options: tuple[SelectOption[str], ...]
    _env_rows: tuple[EnvRowEditor, ...]
    _flag_options: tuple[SelectOption[str], ...]
    _flag_rows: tuple[FlagRowEditor, ...]
    _launch_agent: AgentKind | None
    _launch_agent_options: tuple[SelectOption[AgentKind], ...]
    _new_config_options: tuple[SelectOption[str], ...]
    _selected_config_id: str | None
    _subscription_config_rows: tuple[SubscriptionConfigRow, ...]
    _tray_variable_rows: tuple[TrayVariableRow, ...]
    _telemetry_rows: tuple[TelemetryRow, ...]

    def _init_configurations(self) -> None:
        self._config_name = ""
        self._config_preview = ""
        self._config_problems = ""
        self._config_rows = ()
        self._editor_for = None
        # While the editors are filled from a configuration: what their controls echo back is not an edit (GTK's
        # entry reports a programmatic text change as a deletion and an insertion; taken as edits, the name bounced
        # between the entry and the view model for ever).
        self._filling_editors = False
        self._env_options = ()
        self._env_rows = ()
        self._flag_options = ()
        self._flag_rows = ()
        self._launch_agent = None
        self._launch_agent_options = ()
        self._new_config_options = ()
        self._selected_config_id = None
        self._subscription_config_rows = ()
        self._tray_variable_rows = ()
        self._telemetry_rows = ()

    @property
    def new_config_options(self) -> tuple[SelectOption[str], ...]:
        """The "new configuration" picker: an empty one, or a copy of one of the agent's presets."""
        return self._new_config_options

    @property
    def subscription_config_rows(self) -> tuple[SubscriptionConfigRow, ...]:
        """The agent's subscriptions, each with the configuration it starts with."""
        return self._subscription_config_rows

    @property
    def has_subscription_config_rows(self) -> bool:
        return len(self._subscription_config_rows) > 0

    @property
    def tray_variable_rows(self) -> tuple[TrayVariableRow, ...]:
        """The variables the tray itself sets for the agent, read-only."""
        return self._tray_variable_rows

    @property
    def telemetry_rows(self) -> tuple[TelemetryRow, ...]:
        """The shown agent's telemetry switches: ticked = off at launch, all ticked until one is unticked."""
        return self._telemetry_rows

    @property
    def has_telemetry_rows(self) -> bool:
        return len(self._telemetry_rows) > 0

    @property
    def has_telemetry_note(self) -> bool:
        """The agent keeps its telemetry choice itself (the Antigravity CLI): a note shows instead of the table."""
        return not self.has_telemetry_rows

    @property
    def telemetry_note(self) -> str:
        return self._t.telemetry_antigravity_note if self._shown_launch_agent == AgentKind.ANTIGRAVITY else ""

    def toggle_telemetry(self, switch_id: str) -> None:
        """Ticks or unticks one of the agent's telemetry switches in the draft."""
        item = telemetry.find(switch_id)
        if item is None:
            return
        shown = self._shown_telemetry
        self._change(
            lambda draft: dataclasses.replace(
                draft, telemetry=telemetry.with_switch(shown, item, not telemetry.is_off(shown, item))
            )
        )

    @property
    def _shown_telemetry(self) -> tuple[str, ...]:
        if self._draft.telemetry is not None:
            return self._draft.telemetry
        return self._config.telemetry if self._config is not None else ()

    @property
    def launch_agent_options(self) -> tuple[SelectOption[AgentKind], ...]:
        return self._launch_agent_options

    @property
    def selected_launch_agent(self) -> AgentKind:
        return self._shown_launch_agent

    @property
    def config_rows(self) -> tuple[LaunchConfigRow, ...]:
        return self._config_rows

    @property
    def flag_rows(self) -> tuple[FlagRowEditor, ...]:
        return self._flag_rows

    @property
    def env_rows(self) -> tuple[EnvRowEditor, ...]:
        return self._env_rows

    @property
    def flag_options(self) -> tuple[SelectOption[str], ...]:
        """The "Add flag…" select: the agent's known flags not used yet, then "other flag…" (OTHER_OPTION)."""
        return self._flag_options

    @property
    def env_options(self) -> tuple[SelectOption[str], ...]:
        """The "Add variable…" select: the agent's known variables not used yet, then "other…" (OTHER_OPTION)."""
        return self._env_options

    @property
    def has_config_editor(self) -> bool:
        return self._selected_config is not None

    @property
    def has_flag_rows(self) -> bool:
        return len(self._flag_rows) > 0

    @property
    def has_env_rows(self) -> bool:
        return len(self._env_rows) > 0

    @property
    def can_edit_config(self) -> bool:
        """✎: a configuration is selected ("No configuration" has no sheet)."""
        return self._selected_config is not None

    @property
    def can_remove_config(self) -> bool:
        return self._selected_config is not None

    @property
    def can_remove_flag(self) -> bool:
        return any(row.is_selected for row in self._flag_rows)

    @property
    def can_remove_variable(self) -> bool:
        return any(row.is_selected for row in self._env_rows)

    @property
    def config_preview(self) -> str:
        return self._config_preview

    @property
    def config_problems(self) -> str:
        return self._config_problems

    @property
    def has_config_problems(self) -> bool:
        return len(self._config_problems) > 0

    @property
    def config_name(self) -> str:
        """The selected configuration's name; each change is drafted."""
        return self._config_name

    @config_name.setter
    def config_name(self, value: str) -> None:
        # An echo of the entry while the editors are filled is not an edit.
        if self._filling_editors:
            return
        if self._set("config_name", value):
            self._push_editors()

    @property
    def _shown_launch_agent(self) -> AgentKind:
        """The agent the page shows: the chosen one, else the default agent, else the first one installed."""
        found = self._found_or_all_agents()
        if self._launch_agent is not None and self._launch_agent in found:
            return self._launch_agent
        if self._config is not None and self._config.default_agent in found:
            return self._config.default_agent
        return found[0] if found else AgentKind.CLAUDE

    @property
    def _shown_agent_configs(self) -> AgentLaunchConfigs:
        """The agent's configurations as the page shows them: the drafted ones, else the saved ones."""
        if self._draft.launch is not None:
            shown = self._draft.launch
        else:
            shown = self._config.launch_configs if self._config is not None else launch.LAUNCH_CONFIGS_NONE
        return launch.configs_for(shown, self._shown_launch_agent)

    @property
    def _selected_config(self) -> LaunchConfig | None:
        return launch.find(self._shown_agent_configs, self._selected_config_id)

    def _change_launch(self, configs: AgentLaunchConfigs) -> None:
        agent = self._shown_launch_agent

        def change(current: SettingsDraft) -> SettingsDraft:
            if current.launch is not None:
                every = current.launch
            else:
                every = self._config.launch_configs if self._config is not None else launch.LAUNCH_CONFIGS_NONE
            return dataclasses.replace(current, launch=launch.with_agent(every, agent, configs))

        self._change(change)

    def _push_editors(self) -> None:
        """The editors' state drafted as the selected configuration."""
        if self._filling_editors:
            return
        selected = self._selected_config
        edited = self._from_editors(selected) if selected is not None else None
        if edited is not None and edited != selected:
            self._change_launch(launch.replace(self._shown_agent_configs, edited))
        else:
            self._update_configurations()

    def _from_editors(self, config: LaunchConfig) -> LaunchConfig:
        return dataclasses.replace(
            config,
            name=self._config_name,
            arguments=tuple(row.to_argument() for row in self._flag_rows),
            environment=tuple(row.to_variable() for row in self._env_rows),
        )

    def _update_configurations(self) -> None:
        """Rebuilds the table, the pickers, the preview and the problems; the editors only when they no longer match."""
        t = self._t
        agent = self._shown_launch_agent
        configs = self._shown_agent_configs
        selected = self._selected_config
        self._set(
            "launch_agent_options",
            tuple(SelectOption(kind, agents.display_name(kind)) for kind in self._found_or_all_agents()),
        )
        self._set("config_rows", self._config_table(agent, configs))
        if selected is None:
            self._editor_for = None
            self._set("flag_rows", ())
            self._set("env_rows", ())
            self._set("config_preview", "")
            self._set("config_problems", "")
        else:
            if self._editor_for != selected.id or self._from_editors(selected) != selected:
                self._rebuild_editors(agent, selected)
            self._set("config_preview", t.format_with(t.config_preview, launch_rules.preview(agent, selected)))
            problems = launch_rules.check(agent, selected, configs.items)
            self._set("config_problems", _NEW_LINE.join(t.problem_text(problem) for problem in problems))
        self._set(
            "new_config_options",
            (
                SelectOption(EMPTY_OPTION, t.empty_configuration),
                *(
                    SelectOption(preset.id, f"{preset.name}  ·  {' '.join(launch_rules.arguments(agent, preset))}")
                    for preset in launch_presets.presets_for(agent)
                ),
            ),
        )
        self._set("subscription_config_rows", self._subscription_rows(agent, configs))
        codex_home = posixpath.join(self._data_folder, "codex", tray_variables.SUBSCRIPTION_SHOWN_AS)
        self._set(
            "tray_variable_rows",
            tuple(
                TrayVariableRow(
                    name=variable.name,
                    value=variable.value,
                    help=t.tray_variable_help(variable),
                    tag=t.session_only_tag,
                )
                for variable in tray_variables.tray_variables_for(agent, codex_home)
            ),
        )
        shown_telemetry = self._shown_telemetry
        self._set(
            "telemetry_rows",
            tuple(
                TelemetryRow(
                    id=item.id,
                    label=t.telemetry_label(item),
                    setting=item.setting,
                    is_off=telemetry.is_off(shown_telemetry, item),
                )
                for item in telemetry.switches_for(agent)
            ),
        )
        used_flags = {row.flag for row in self._flag_rows}
        self._set(
            "flag_options",
            (
                *(
                    SelectOption(spec.flag, f"{spec.flag}  ·  {t.flag_help(agent, spec)}")
                    for spec in known_flags.flags_for(agent)
                    if spec.flag not in used_flags
                ),
                SelectOption(OTHER_OPTION, t.other_flag),
            ),
        )
        used_names = {fold(row.name) for row in self._env_rows}
        self._set(
            "env_options",
            (
                *(
                    SelectOption(spec.name, f"{spec.name}  ·  {t.env_help(spec)}")
                    for spec in known_flags.environment_for(agent)
                    if fold(spec.name) not in used_names
                ),
                SelectOption(OTHER_OPTION, t.other_variable),
            ),
        )
        self._raise_configurations()

    def _config_table(self, agent: AgentKind, configs: AgentLaunchConfigs) -> tuple[LaunchConfigRow, ...]:
        none = LaunchConfigRow(
            id=None,
            name=self._t.no_configuration,
            arguments="",
            is_default=configs.default_id is None,
            is_selected=self._selected_config_id is None,
        )
        return (
            none,
            *(
                LaunchConfigRow(
                    id=item.id,
                    name=item.name,
                    arguments=" ".join(launch_rules.arguments(agent, item)),
                    is_default=item.id == configs.default_id,
                    is_selected=item.id == self._selected_config_id,
                )
                for item in configs.items
            ),
        )

    def _subscription_rows(self, agent: AgentKind, configs: AgentLaunchConfigs) -> tuple[SubscriptionConfigRow, ...]:
        """Each subscription of the agent with a select: the agent's default (named), none, or one of its
        configurations."""
        default = launch.default_of(configs)
        default_text = self._t.agent_default(default.name if default is not None else None)
        rows: list[SubscriptionConfigRow] = []
        for tile in self._tiles:
            # This computer's configurations: a server's subscriptions choose among the server's own (decision 4).
            if tile.agent != agent or not tile.is_local:
                continue
            prefix = tile.id + CHOICE_SEPARATOR
            choice = launch.choice_of(configs, tile.id)
            options = (
                SelectOption(prefix + INHERIT_OPTION, default_text),
                SelectOption(prefix + launch.NONE_CHOICE, self._t.no_configuration),
                *(SelectOption(prefix + item.id, item.name) for item in configs.items),
            )
            selected = prefix + (choice if choice is not None else INHERIT_OPTION)
            rows.append(SubscriptionConfigRow(id=tile.id, name=tile.name, options=options, selected=selected))
        return tuple(rows)

    def _rebuild_editors(self, agent: AgentKind, config: LaunchConfig) -> None:
        self._filling_editors = True
        try:
            self._editor_for = config.id
            self._config_name = config.name
            self.changed("config_name")
            self._set(
                "flag_rows",
                tuple(
                    self._flag_editor(known_flags.find(agent, argument.flag), argument.flag, argument.value)
                    for argument in config.arguments
                ),
            )
            self._set(
                "env_rows", tuple(self._env_editor(variable.name, variable.value) for variable in config.environment)
            )
        finally:
            # The entry may have echoed a step on the way (""): the editors hold the configuration as it is.
            self._config_name = config.name
            self._filling_editors = False

    def _flag_editor(self, spec: FlagSpec | None, flag: str, value: str | None) -> FlagRowEditor:
        help_text = self._t.flag_help(self._shown_launch_agent, spec) if spec is not None else ""
        return FlagRowEditor(
            spec, flag, value, help_text, self._t.dangerous_flag, self._push_editors, self._select_flag_row
        )

    def _env_editor(self, name: str, value: str) -> EnvRowEditor:
        spec = next(
            (known for known in known_flags.environment_for(self._shown_launch_agent) if known.name == name), None
        )
        help_text = self._t.env_help(spec) if spec is not None else ""
        return EnvRowEditor(spec is not None, name, value, help_text, self._push_editors, self._select_env_row)

    def _select_flag_row(self, selected: FlagRowEditor) -> None:
        for row in self._flag_rows:
            row.is_selected = row is selected
        self._raise_configurations()

    def _select_env_row(self, selected: EnvRowEditor) -> None:
        for row in self._env_rows:
            row.is_selected = row is selected
        self._raise_configurations()

    def _raise_configurations(self) -> None:
        self.changed(
            "selected_launch_agent",
            "has_config_editor",
            "has_flag_rows",
            "has_env_rows",
            "can_remove_config",
            "can_remove_flag",
            "can_remove_variable",
            "has_config_problems",
            "has_subscription_config_rows",
            "has_telemetry_rows",
            "has_telemetry_note",
            "telemetry_note",
            "can_edit_config",
        )
        sheet = self.sheet
        if isinstance(sheet, ConfigurationSheet):
            sheet.refresh()
