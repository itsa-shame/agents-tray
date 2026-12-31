"""What Settings › Agents › Configurations shows, laid out like Launch › Method
(WinUI/Components/Settings/Helpers/ConfigurationsPage.cs): a select of the agent's subscriptions ("All subscriptions"
first: the agent's default), and one table whose radio marks the picked one's configuration. A table of the
subscriptions of its own under this one left the window with a few of them."""

from __future__ import annotations

from collections.abc import Sequence
from typing import Final

from traika_client.domain import launch, launch_rules
from traika_client.presentation.card.models import AccountRow
from traika_client.presentation.settings.rows import INHERIT_CONFIG_ID, LaunchConfigRow
from traika_client.presentation.settings.select_option import SelectOption
from traika_client.presentation.texts import Texts
from traika_client.protocol.models import AgentKind, AgentLaunchConfigs

ALL_SCOPE: Final = ""
"""The select's "All subscriptions": the table then sets the agent's default."""


def scope_options(tiles: Sequence[AccountRow], agent: AgentKind, t: Texts) -> tuple[SelectOption[str], ...]:
    """ "All subscriptions", then the agent's subscriptions of this computer: a server's choose among the server's own
    configurations (docs/remote-agents/PLAN.md, decision 4)."""
    own = (SelectOption(tile.id, tile.name) for tile in tiles if tile.agent == agent and tile.is_local)
    return (SelectOption(ALL_SCOPE, t.method_scope_all), *own)


def rows(
    agent: AgentKind, configs: AgentLaunchConfigs, scope: str, selected_id: str | None, t: Texts
) -> tuple[LaunchConfigRow, ...]:
    """The table of `scope`: "No configuration" and the agent's configurations, the scope's choice checked; for a
    subscription "Agent default (…)" first, checked while it has no choice of its own."""
    chosen = _chosen(configs, scope)

    def row(config_id: str | None, name: str, arguments: str = "") -> LaunchConfigRow:
        return LaunchConfigRow(
            id=config_id,
            name=name,
            arguments=arguments,
            is_default=config_id == chosen,
            is_selected=config_id == selected_id,
        )

    default = launch.default_of(configs)
    inherit = row(INHERIT_CONFIG_ID, t.agent_default(default.name if default is not None else None))
    return (
        *(() if scope == ALL_SCOPE else (inherit,)),
        row(None, t.no_configuration),
        *(row(item.id, item.name, " ".join(launch_rules.arguments(agent, item))) for item in configs.items),
    )


def choose(configs: AgentLaunchConfigs, scope: str, config_id: str | None) -> AgentLaunchConfigs:
    """A row's radio: the agent's default, or the picked subscription's own choice (its default row clears it)."""
    if scope == ALL_SCOPE:
        return launch.with_default(configs, config_id)
    if config_id == INHERIT_CONFIG_ID:
        return launch.with_subscription(configs, scope, None)
    return launch.with_subscription(configs, scope, config_id if config_id is not None else launch.NONE_CHOICE)


def _chosen(configs: AgentLaunchConfigs, scope: str) -> str | None:
    if scope == ALL_SCOPE:
        return configs.default_id
    own = launch.choice_of(configs, scope)
    if own is None:
        return INHERIT_CONFIG_ID
    return None if own == launch.NONE_CHOICE else own
