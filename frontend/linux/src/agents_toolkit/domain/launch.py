"""Named launch configurations per agent, like an IDE's run configurations (Domain/Launch/LaunchConfig.cs:
LaunchArgument, LaunchConfig, AgentLaunchConfigs, LaunchConfigs; AgentLaunchConfig.cs, LaunchConfigKey.cs,
LaunchConfigChoice.cs, LaunchConfigChoiceKey.cs).

`AgentLaunchConfigs` holds one agent's configurations in their order, its default (None: a plain launch) and each
subscription's own choice (`subscriptions`: a configuration's id, or NONE_CHOICE; a subscription not listed follows
the agent's default). config `launchConfigs` is a `Mapping[AgentKind, AgentLaunchConfigs]`.
"""

from __future__ import annotations

import dataclasses
import re
from collections.abc import Iterable, Mapping
from dataclasses import dataclass
from types import MappingProxyType

from agents_toolkit.domain.text import lower_invariant
from agents_toolkit.protocol.models import AgentKind, AgentLaunchConfigs, LaunchArgument, LaunchConfig

MAX_NAME_LENGTH = 40
"""LaunchConfig.MaxNameLength: a longer name is cut where it is read, and refused where it is edited."""

NONE_CHOICE = ""
"""A subscription's choice of no configuration, whatever the agent's default."""

MAX_ITEMS = 30
"""More than this many configurations of one agent in the settings are ignored."""

MAX_ID_LENGTH = 32

AGENT_CONFIGS_NONE = AgentLaunchConfigs(items=(), default_id=None, subscriptions=MappingProxyType({}))
"""AgentLaunchConfigs.None."""

LAUNCH_CONFIGS_NONE: Mapping[AgentKind, AgentLaunchConfigs] = MappingProxyType({})
"""LaunchConfigs.None."""

_DASHES = re.compile(r"-{2,}")
_ID_PATTERN = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchConfigKey:
    """A launch configuration's key: ids are unique per agent."""

    agent: AgentKind
    id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchConfigChoiceKey:
    """A subscription's launch choice key: one choice per agent and subscription."""

    agent: AgentKind
    account_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentLaunchConfig:
    """A launch configuration with the agent it belongs to."""

    agent: AgentKind
    config: LaunchConfig

    @property
    def key(self) -> LaunchConfigKey:
        return LaunchConfigKey(agent=self.agent, id=self.config.id)


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchConfigChoice:
    """A subscription's own launch configuration: a configuration's id, or NONE_CHOICE for none."""

    agent: AgentKind
    account_id: str
    config_id: str

    @property
    def key(self) -> LaunchConfigChoiceKey:
        return LaunchConfigChoiceKey(agent=self.agent, account_id=self.account_id)


# LaunchArgument


def has_value(argument: LaunchArgument) -> bool:
    """A flag with a value (`--model opus`), not a switch (`--verbose`): its value is neither None nor empty."""
    return bool(argument.value)


# AgentLaunchConfigs


def is_empty(configs: AgentLaunchConfigs) -> bool:
    return len(configs.items) == 0


def find(configs: AgentLaunchConfigs, config_id: str | None) -> LaunchConfig | None:
    if config_id is None:
        return None
    return next((item for item in configs.items if item.id == config_id), None)


def default_of(configs: AgentLaunchConfigs) -> LaunchConfig | None:
    """AgentLaunchConfigs.Default: the configuration "New agent" uses; None = a plain launch."""
    return find(configs, configs.default_id)


def choice_of(configs: AgentLaunchConfigs, account_id: str) -> str | None:
    """The subscription's own choice (an id or NONE_CHOICE), or None when it follows the agent's default."""
    choice = configs.subscriptions.get(account_id)
    if choice is None:
        return None
    return choice if choice == NONE_CHOICE or find(configs, choice) is not None else None


def for_subscription(configs: AgentLaunchConfigs, account_id: str) -> LaunchConfig | None:
    """The configuration a launch on the subscription uses: its own choice, else the agent's default; None = none."""
    choice = choice_of(configs, account_id)
    if choice is None:
        return default_of(configs)
    if choice == NONE_CHOICE:
        return None
    return find(configs, choice)


def with_subscription(configs: AgentLaunchConfigs, account_id: str, choice: str | None) -> AgentLaunchConfigs:
    """The subscription's choice set (an id or NONE_CHOICE), or cleared with None so it follows the default. A choice
    of a configuration the agent does not have clears it too."""
    subscriptions = {key: value for key, value in configs.subscriptions.items() if key != account_id}
    if choice is not None and (choice == NONE_CHOICE or find(configs, choice) is not None):
        subscriptions[account_id] = choice
    return dataclasses.replace(configs, subscriptions=subscriptions)


def add(configs: AgentLaunchConfigs, config: LaunchConfig) -> AgentLaunchConfigs:
    """The configuration added last."""
    return dataclasses.replace(configs, items=(*configs.items, config))


def replace(configs: AgentLaunchConfigs, config: LaunchConfig) -> AgentLaunchConfigs:
    """The configuration with `config`'s id replaced by it, in its place."""
    return dataclasses.replace(configs, items=tuple(config if item.id == config.id else item for item in configs.items))


def remove(configs: AgentLaunchConfigs, config_id: str) -> AgentLaunchConfigs:
    """Without the configuration; the default and the subscriptions that chose it follow the default again."""
    return AgentLaunchConfigs(
        items=tuple(item for item in configs.items if item.id != config_id),
        default_id=None if configs.default_id == config_id else configs.default_id,
        subscriptions={key: value for key, value in configs.subscriptions.items() if value != config_id},
    )


def with_default(configs: AgentLaunchConfigs, config_id: str | None) -> AgentLaunchConfigs:
    """The configuration "New agent" uses; an id of none here means none."""
    found = find(configs, config_id)
    return dataclasses.replace(configs, default_id=found.id if found is not None else None)


# LaunchConfigs


def configs_for(launch: Mapping[AgentKind, AgentLaunchConfigs], agent: AgentKind) -> AgentLaunchConfigs:
    """LaunchConfigs.For: the agent's configurations; none when it is not listed."""
    return launch.get(agent, AGENT_CONFIGS_NONE)


def with_agent(
    launch: Mapping[AgentKind, AgentLaunchConfigs], agent: AgentKind, configs: AgentLaunchConfigs
) -> Mapping[AgentKind, AgentLaunchConfigs]:
    """LaunchConfigs.With: a copy with the agent's configurations replaced. An agent with none stays listed (saved as
    an empty list), so the built-in presets do not come back once its configurations were all removed."""
    return {**launch, agent: configs}


def fill_from(
    launch: Mapping[AgentKind, AgentLaunchConfigs], defaults: Mapping[AgentKind, AgentLaunchConfigs]
) -> Mapping[AgentKind, AgentLaunchConfigs]:
    """The agents `launch` does not list yet, taken from `defaults` (the presets for a new user)."""
    return {**launch, **{agent: configs for agent, configs in defaults.items() if agent not in launch}}


def new_id(name: str, taken: Iterable[str]) -> str:
    """LaunchConfigs.NewId: an id made from the name (lower-case letters, digits and dashes), unique among `taken`."""
    built = "".join(char if "a" <= char <= "z" or "0" <= char <= "9" else "-" for char in lower_invariant(name))
    slug = _DASHES.sub("-", built).strip("-")
    slug = "config" if slug == "" else slug[: MAX_ID_LENGTH - 4].rstrip("-")
    used = set(taken)
    candidate = slug
    n = 2
    while candidate in used:
        candidate = f"{slug}-{n}"
        n += 1
    return candidate


def is_id(config_id: str | None) -> bool:
    """LaunchConfigs.IsId: lower-case letters and digits in dash-separated words, at most MAX_ID_LENGTH."""
    return config_id is not None and 0 < len(config_id) <= MAX_ID_LENGTH and _ID_PATTERN.match(config_id) is not None
