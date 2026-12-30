"""The variables the tray sets in an agent's process itself, which a configuration may not set
(Domain/Launch/Configurations/TrayVariables.cs, TrayVariable.cs, TrayVariableWhen.cs).

They exist only in that session's process: nothing saves them, and they are gone when the session ends.
"""

from __future__ import annotations

import enum
from dataclasses import dataclass

from agents_toolkit.domain import launch_names
from agents_toolkit.domain.known_flags import pascal
from agents_toolkit.protocol.models import AgentKind

SUBSCRIPTION_SHOWN_AS = "<subscription>"
FOLDER_SHOWN_AS = "<subscription folder>"


class TrayVariableWhen(enum.StrEnum):
    """When the tray sets a variable in an agent's process."""

    OTHER_SUBSCRIPTION = "otherSubscription"
    """For a subscription besides the agent's main one."""
    ALWAYS = "always"
    """For every launch from the tray."""
    FROZEN = "frozen"
    """While the agent's updates are frozen (Installations)."""
    BROWSER_PROFILE = "browserProfile"
    """For a subscription with a browser profile (Settings › Subscriptions)."""


@dataclass(frozen=True, slots=True, kw_only=True)
class TrayVariable:
    """A variable the tray sets for the session: its name, the value as the page shows it, when."""

    name: str
    value: str
    when: TrayVariableWhen

    @property
    def help_key(self) -> str:
        return "TrayVariable" + pascal(self.name)


def tray_variables_for(agent: AgentKind, codex_home_example: str) -> tuple[TrayVariable, ...]:
    """TrayVariables.For: the agent's tray variables; `codex_home_example` is the folder the page shows for Codex."""
    match agent:
        case AgentKind.CODEX:
            return (
                TrayVariable(
                    name=launch_names.CODEX_HOME_VARIABLE,
                    value=codex_home_example,
                    when=TrayVariableWhen.OTHER_SUBSCRIPTION,
                ),
            )
        case AgentKind.ANTIGRAVITY:
            return (
                TrayVariable(
                    name=launch_names.SSH_VARIABLE,
                    value=launch_names.SSH_VALUE,
                    when=TrayVariableWhen.OTHER_SUBSCRIPTION,
                ),
                TrayVariable(name=launch_names.AGY_AUTO_UPDATE_VARIABLE, value="true", when=TrayVariableWhen.FROZEN),
            )
        case _:
            return (
                TrayVariable(
                    name=launch_names.CLAUDE_CONFIG_DIR_VARIABLE,
                    value=FOLDER_SHOWN_AS,
                    when=TrayVariableWhen.OTHER_SUBSCRIPTION,
                ),
                TrayVariable(
                    name=launch_names.CLAUDE_CHROME_VARIABLE, value="1", when=TrayVariableWhen.BROWSER_PROFILE
                ),
                TrayVariable(
                    name=launch_names.TRAY_ACCOUNT_VARIABLE, value=SUBSCRIPTION_SHOWN_AS, when=TrayVariableWhen.ALWAYS
                ),
            )
