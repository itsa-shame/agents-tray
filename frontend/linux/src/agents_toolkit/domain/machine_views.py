"""What a published state says about one machine (Protocol/BackendStateViews.cs): this computer's settings, or a
connected server's own (PublishedState.servers: its launch configurations and version choices live in its database)."""

from __future__ import annotations

import dataclasses
from collections.abc import Mapping, Sequence

from agents_toolkit.domain import launch
from agents_toolkit.protocol.models import (
    AgentKind,
    AgentLaunchConfigs,
    AgentVersionPref,
    AppConfig,
    ServerSettings,
    is_local_machine,
)


def server_settings_of(servers: Sequence[ServerSettings], machine_id: str | None) -> ServerSettings | None:
    """The server's own settings; None for this computer and for a server whose subscriptions are not listed."""
    if is_local_machine(machine_id):
        return None
    return next((server for server in servers if server.machine_id == machine_id), None)


def launch_configs_of(
    config: AppConfig, servers: Sequence[ServerSettings], machine_id: str | None, agent: AgentKind
) -> AgentLaunchConfigs:
    """The launch configurations a subscription of `machine_id` uses: this computer's, else the server's (none, stamped
    with the machine, while the server published none)."""
    if is_local_machine(machine_id):
        return launch.configs_for(config.launch_configs, agent)
    server = server_settings_of(servers, machine_id)
    if server is None:
        return dataclasses.replace(launch.AGENT_CONFIGS_NONE, machine_id=machine_id)
    return launch.configs_for(server.launch_configs, agent)


def versions_of(
    config: AppConfig, servers: Sequence[ServerSettings], machine_id: str | None
) -> Mapping[AgentKind, AgentVersionPref]:
    """The version choices of `machine_id`'s agents: this computer's, else the server's."""
    if is_local_machine(machine_id):
        return config.versions
    server = server_settings_of(servers, machine_id)
    return server.versions if server is not None else {}
