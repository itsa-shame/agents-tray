"""The agents' telemetry the tray turns off at launch (Domain/Launch/Telemetry/TelemetrySwitch.cs, TelemetrySwitches.cs,
Domain/Config/TelemetryChoices.cs).

AppConfig.telemetry holds the switches the person left on, by id; every other one is off, so telemetry is off by
default. Claude Code reads two variables, Codex the key `analytics.enabled`; the Antigravity CLI keeps its choice with
the account, so it has none here. The backend's run applies them; the client only shows and drafts the choices.
"""

from __future__ import annotations

from collections.abc import Iterable
from dataclasses import dataclass

from agents_toolkit.domain.known_flags import pascal
from agents_toolkit.protocol.models import AgentKind

VARIABLE_VALUE = "1"
CONFIG_FLAG = "-c"


@dataclass(frozen=True, slots=True, kw_only=True)
class TelemetrySwitch:
    """What an agent reports that the tray turns off: by a variable set to 1, or a config key passed as -c key=false."""

    id: str
    agent: AgentKind
    variable: str | None = None
    config_key: str | None = None

    @property
    def setting(self) -> str:
        """What the agent receives, for the page: DISABLE_TELEMETRY=1 or -c analytics.enabled=false."""
        if self.variable is not None:
            return f"{self.variable}={VARIABLE_VALUE}"
        return f"{CONFIG_FLAG} {self.config_key}=false"

    @property
    def label_key(self) -> str:
        """The text naming what it turns off: Telemetry + the id in Pascal case."""
        return "Telemetry" + pascal(self.id)


CLAUDE_TELEMETRY = TelemetrySwitch(id="claude-telemetry", agent=AgentKind.CLAUDE, variable="DISABLE_TELEMETRY")
CLAUDE_ERROR_REPORTS = TelemetrySwitch(
    id="claude-error-reports", agent=AgentKind.CLAUDE, variable="DISABLE_ERROR_REPORTING"
)
CODEX_ANALYTICS = TelemetrySwitch(id="codex-analytics", agent=AgentKind.CODEX, config_key="analytics.enabled")

ALL: tuple[TelemetrySwitch, ...] = (CLAUDE_TELEMETRY, CLAUDE_ERROR_REPORTS, CODEX_ANALYTICS)


def switches_for(agent: AgentKind) -> tuple[TelemetrySwitch, ...]:
    return tuple(item for item in ALL if item.agent == agent)


def find(switch_id: str) -> TelemetrySwitch | None:
    return next((item for item in ALL if item.id == switch_id), None)


def create(allowed: Iterable[str]) -> tuple[str, ...]:
    """TelemetryChoices' constructor: the known ids, once, sorted."""
    known = {item.id for item in ALL}
    return tuple(sorted({switch_id for switch_id in allowed if switch_id in known}))


def is_off(allowed: Iterable[str], item: TelemetrySwitch) -> bool:
    return item.id not in set(allowed)


def with_switch(allowed: tuple[str, ...], item: TelemetrySwitch, off: bool) -> tuple[str, ...]:
    """The choices with `item` off (True) or left on (False)."""
    if off:
        return create(switch_id for switch_id in allowed if switch_id != item.id)
    return create([*allowed, item.id])


def equals(first: Iterable[str], second: Iterable[str]) -> bool:
    return create(first) == create(second)
