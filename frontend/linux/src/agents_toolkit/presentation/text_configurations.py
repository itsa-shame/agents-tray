"""The texts of the settings' launch configurations page and the descriptions of the agents' known flags
(UI/Resources/Texts.Configurations.cs).

The methods take the C# Domain's launch types (Domain/Launch/Configurations: FlagSpec, EnvSpec, TrayVariable,
LaunchProblem) by their shape, the `*Like` protocols below, so any port of them with the same fields fits. Their enums
(TrayVariableWhen, LaunchProblemKind) are matched by member name, whatever its spelling (`OTHER_SUBSCRIPTION`,
`OtherSubscription`); the resource names of the descriptions come from `_pascal`, C#'s `KnownFlags.Pascal`.
"""

from __future__ import annotations

import enum
from typing import Protocol

from agents_toolkit.domain import agents
from agents_toolkit.presentation.text_base import Text, TextsBase
from agents_toolkit.protocol.models import AgentKind


class FlagLike(Protocol):
    """A known flag of an agent's CLI (C#: FlagSpec): `--model`."""

    @property
    def flag(self) -> str: ...


class EnvLike(Protocol):
    """A known environment variable of an agent (C#: EnvSpec): `ANTHROPIC_MODEL`."""

    @property
    def name(self) -> str: ...


class TelemetryLike(Protocol):
    """A telemetry switch (C#: TelemetrySwitch) by the key of its text."""

    @property
    def label_key(self) -> str: ...


class TrayVariableLike(Protocol):
    """A variable the tray sets for a session (C#: TrayVariable), and when (TrayVariableWhen)."""

    @property
    def name(self) -> str: ...

    @property
    def when(self) -> enum.Enum: ...


class LaunchProblemLike(Protocol):
    """A problem of a configuration (C#: LaunchProblem): its LaunchProblemKind and the flag or variable it is about."""

    @property
    def kind(self) -> enum.Enum: ...

    @property
    def subject(self) -> str: ...


# LaunchProblemKind's members, by `_member_key`, to their texts; C# falls back to ProblemVariableUnsafe.
_PROBLEM_KEYS = {
    "nameempty": "ProblemNameEmpty",
    "nametaken": "ProblemNameTaken",
    "flaginvalid": "ProblemFlagInvalid",
    "flagreserved": "ProblemFlagReserved",
    "valuemissing": "ProblemValueMissing",
    "valuenottaken": "ProblemValueNotTaken",
    "valuenotachoice": "ProblemValueNotAChoice",
    "valueunsafe": "ProblemValueUnsafe",
    "variableinvalid": "ProblemVariableInvalid",
    "variablereserved": "ProblemVariableReserved",
}

# TrayVariableWhen's members, by `_member_key`, to their texts; C# falls back to TrayVariableWhenAlways.
_WHEN_KEYS = {
    "othersubscription": "TrayVariableWhenOtherSubscription",
    "frozen": "TrayVariableWhenFrozen",
    "browserprofile": "TrayVariableWhenBrowserProfile",
}


class ConfigurationTexts(TextsBase):
    __slots__ = ()

    settings_configurations = Text("SettingsConfigurations")
    configurations_field = Text("ConfigurationsField")
    no_configuration = Text("NoConfiguration")
    add_configuration = Text("AddConfiguration")
    remove_configuration = Text("RemoveConfiguration")
    copy_configuration = Text("CopyConfiguration")
    new_configuration_name = Text("NewConfigurationName")
    config_name_field = Text("ConfigNameField")
    arguments_field = Text("ArgumentsField")
    column_arguments = Text("ColumnArguments")
    add_flag = Text("AddFlag")
    other_flag = Text("OtherFlag")
    remove_row = Text("RemoveRow")
    move_up = Text("MoveUp")
    move_down = Text("MoveDown")
    environment_field = Text("EnvironmentField")
    add_variable = Text("AddVariable")
    other_variable = Text("OtherVariable")
    config_preview = Text("ConfigPreview")
    configurations_help = Text("ConfigurationsHelp")
    dangerous_flag = Text("DangerousFlag")
    problem_name_empty = Text("ProblemNameEmpty")
    problem_name_taken = Text("ProblemNameTaken")
    problem_flag_invalid = Text("ProblemFlagInvalid")
    problem_flag_reserved = Text("ProblemFlagReserved")
    problem_value_missing = Text("ProblemValueMissing")
    problem_value_not_taken = Text("ProblemValueNotTaken")
    problem_value_not_a_choice = Text("ProblemValueNotAChoice")
    problem_value_unsafe = Text("ProblemValueUnsafe")
    problem_variable_invalid = Text("ProblemVariableInvalid")
    problem_variable_reserved = Text("ProblemVariableReserved")
    problem_variable_unsafe = Text("ProblemVariableUnsafe")
    configuration_menu = Text("ConfigurationMenu")
    edit_configurations = Text("EditConfigurations")
    search_words_configurations = Text("SearchWordsConfigurations")
    agent_default_choice = Text("AgentDefaultChoice")
    agent_default_none = Text("AgentDefaultNone")

    new_configuration = Text("NewConfiguration")
    empty_configuration = Text("EmptyConfiguration")
    subscriptions_config_help = Text("SubscriptionsConfigHelp")
    tray_variables_field = Text("TrayVariablesField")
    session_only_tag = Text("SessionOnlyTag")
    tray_variables_help = Text("TrayVariablesHelp")
    tray_variable_when_other_subscription = Text("TrayVariableWhenOtherSubscription")
    tray_variable_when_always = Text("TrayVariableWhenAlways")
    tray_variable_when_frozen = Text("TrayVariableWhenFrozen")
    tray_variable_when_browser_profile = Text("TrayVariableWhenBrowserProfile")
    configuration_tip = Text("ConfigurationTip")
    config_column_chosen = Text("ConfigColumnChosen")
    settings_telemetry = Text("SettingsTelemetry")
    search_words_telemetry = Text("SearchWordsTelemetry")
    telemetry_field = Text("TelemetryField")
    telemetry_help = Text("TelemetryHelp")
    telemetry_antigravity_note = Text("TelemetryAntigravityNote")

    def telemetry_label(self, item: TelemetryLike) -> str:
        """What a telemetry switch turns off (its label key: Telemetry + its id in Pascal case)."""
        return self.text(item.label_key)

    def agent_default(self, config_name: str | None) -> str:
        """ "Agent default (Plan)", or "Agent default (none)" while the agent has no default."""
        if config_name is None:
            return self.agent_default_none
        return self.format_with(self.agent_default_choice, config_name)

    def tray_variable_help(self, variable: TrayVariableLike) -> str:
        """What a variable the tray sets is for, and when it sets it."""
        when = self.text(_WHEN_KEYS.get(_member_key(variable.when), "TrayVariableWhenAlways"))
        return f"{self.text('TrayVariable' + _pascal(variable.name))} ({when})"

    def flag_help(self, agent: AgentKind, flag: FlagLike) -> str:
        """What a known flag does, from the agent's own help."""
        return self.text("Flag" + agents.display_name(agent) + _pascal(flag.flag))

    def env_help(self, variable: EnvLike) -> str:
        return self.text("Env" + _pascal(variable.name))

    def problem_text(self, problem: LaunchProblemLike) -> str:
        """A problem of a configuration, naming the flag or variable it is about."""
        key = _PROBLEM_KEYS.get(_member_key(problem.kind), "ProblemVariableUnsafe")
        return self.format_with(self.text(key), problem.subject)


def _pascal(name: str) -> str:
    """`--permission-mode` → `PermissionMode`, `ANTHROPIC_MODEL` → `AnthropicModel` (Domain: KnownFlags.Pascal)."""
    parts = name.replace("_", "-").split("-")
    return "".join(part[0].upper() + part[1:].lower() for part in parts if part)


def _member_key(member: enum.Enum) -> str:
    return member.name.replace("_", "").lower()
