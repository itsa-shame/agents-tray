"""The checks a configuration passes before the tray uses it, and how it becomes the agent's command line
(Domain/Launch/Configurations/LaunchConfigRules.cs, LaunchProblem.cs, LaunchProblemKind.cs).

Each flag is its own argument, its value the next one (every agent here reads `--flag value`). Values may not hold the
characters cmd.exe would read itself when an npm `.cmd` launcher re-parses the line, nor control characters; a flag
the tray sets itself (resume, the folder, print mode) is refused.
"""

from __future__ import annotations

import enum
import re
from collections.abc import Iterable, Mapping
from dataclasses import dataclass

from agents_toolkit.domain import agents, known_flags
from agents_toolkit.domain.known_flags import FlagKind
from agents_toolkit.domain.launch import has_value
from agents_toolkit.domain.text import equals_ignore_case, fold, is_control, trim, utf16_length
from agents_toolkit.protocol.models import AgentKind, EnvVariable, LaunchArgument, LaunchConfig

MAX_VALUE_LENGTH = 1024

_SHELL_CHARACTERS = frozenset('"&|<>^%!')
_FLAG_PATTERN = re.compile(r"^--?[A-Za-z0-9][A-Za-z0-9_-]*$")
_VARIABLE_PATTERN = re.compile(r"^[A-Za-z_][A-Za-z0-9_]{0,63}$")


class LaunchProblemKind(enum.StrEnum):
    """What is wrong with a part of a configuration."""

    NAME_EMPTY = "nameEmpty"
    NAME_TAKEN = "nameTaken"
    FLAG_INVALID = "flagInvalid"
    FLAG_RESERVED = "flagReserved"
    VALUE_MISSING = "valueMissing"
    VALUE_NOT_TAKEN = "valueNotTaken"
    VALUE_NOT_A_CHOICE = "valueNotAChoice"
    VALUE_UNSAFE = "valueUnsafe"
    VARIABLE_INVALID = "variableInvalid"
    VARIABLE_RESERVED = "variableReserved"
    VARIABLE_UNSAFE = "variableUnsafe"


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchProblem:
    """A problem and where it is: the name (index -1), the flag at `index`, or the variable at it."""

    kind: LaunchProblemKind
    index: int
    subject: str


def check(agent: AgentKind, config: LaunchConfig, others: Iterable[LaunchConfig]) -> tuple[LaunchProblem, ...]:
    """Every problem of the configuration: its name (empty, or taken by another of `others` case aside), then each
    flag's, then each variable's."""
    problems: list[LaunchProblem] = []
    name = trim(config.name)
    if name == "":
        problems.append(LaunchProblem(kind=LaunchProblemKind.NAME_EMPTY, index=-1, subject=""))
    elif any(other.id != config.id and equals_ignore_case(trim(other.name), name) for other in others):
        problems.append(LaunchProblem(kind=LaunchProblemKind.NAME_TAKEN, index=-1, subject=name))
    for index, argument in enumerate(config.arguments):
        kind = _check_argument(agent, argument)
        if kind is not None:
            problems.append(LaunchProblem(kind=kind, index=index, subject=argument.flag))
    for index, variable in enumerate(config.environment):
        kind = _check_variable(variable)
        if kind is not None:
            problems.append(LaunchProblem(kind=kind, index=index, subject=variable.name))
    return tuple(problems)


def arguments(agent: AgentKind, config: LaunchConfig) -> tuple[str, ...]:
    """The configuration's flags as command-line arguments, in order: a value as the next argument, or joined with "="
    for a flag whose value is optional (a separate one could be read as the next argument)."""
    parts: list[str] = []
    for argument in config.arguments:
        if not has_value(argument) or argument.value is None:
            parts.append(argument.flag)
            continue
        spec = known_flags.find(agent, argument.flag)
        value = trim(argument.value)
        if spec is not None and spec.kind == FlagKind.OPTIONAL:
            parts.append(f"{argument.flag}={value}")
        else:
            parts.extend((argument.flag, value))
    return tuple(parts)


def environment(config: LaunchConfig) -> Mapping[str, str]:
    """The configuration's variables for the agent's process: by name case aside, the first spelling with the last
    value. (C# gives a case-insensitive dictionary; this one is a plain mapping keyed by that spelling.)"""
    names: dict[str, str] = {}
    values: dict[str, str] = {}
    for variable in config.environment:
        key = fold(variable.name)
        names.setdefault(key, variable.name)
        values[key] = variable.value
    return {names[key]: values[key] for key in names}


def preview(agent: AgentKind, config: LaunchConfig) -> str:
    """The command line a configuration adds, as the page shows it (parts with spaces in quotes)."""
    shown = [f'"{part}"' if " " in part else part for part in arguments(agent, config)]
    return " ".join([agents.command_name(agent), *shown])


def _check_argument(agent: AgentKind, argument: LaunchArgument) -> LaunchProblemKind | None:
    if _FLAG_PATTERN.match(argument.flag) is None:
        return LaunchProblemKind.FLAG_INVALID
    if known_flags.is_reserved_flag(agent, argument.flag):
        return LaunchProblemKind.FLAG_RESERVED
    spec = known_flags.find(agent, argument.flag)
    kind = spec.kind if spec is not None else None
    value = trim(argument.value) if argument.value is not None else ""
    if kind == FlagKind.SWITCH and value:
        return LaunchProblemKind.VALUE_NOT_TAKEN
    if kind in (FlagKind.VALUE, FlagKind.CHOICE) and not value:
        return LaunchProblemKind.VALUE_MISSING
    if spec is not None and kind == FlagKind.CHOICE and value not in spec.choices:
        return LaunchProblemKind.VALUE_NOT_A_CHOICE
    if not _is_safe(value, for_command_line=True):
        return LaunchProblemKind.VALUE_UNSAFE
    return None


def _check_variable(variable: EnvVariable) -> LaunchProblemKind | None:
    if _VARIABLE_PATTERN.match(variable.name) is None:
        return LaunchProblemKind.VARIABLE_INVALID
    if known_flags.is_reserved_variable(variable.name):
        return LaunchProblemKind.VARIABLE_RESERVED
    return None if _is_safe(variable.value, for_command_line=False) else LaunchProblemKind.VARIABLE_UNSAFE


def _is_safe(value: str, *, for_command_line: bool) -> bool:
    return (
        utf16_length(value) <= MAX_VALUE_LENGTH
        and not any(is_control(char) for char in value)
        and (not for_command_line or not any(char in _SHELL_CHARACTERS for char in value))
    )
