"""The versions page's drafted choices: the install each agent should run, and agents whose updates should be frozen
(True) or thawed (False) (Domain/Config/Draft/VersionChoices.cs).

The wire's `VersionChoices` may carry None for an empty mapping; every function here reads None as empty and returns
mappings. Compare two values with `equals`, which treats None and empty alike.
"""

from __future__ import annotations

import dataclasses
from collections.abc import Mapping
from types import MappingProxyType

from agents_toolkit.domain import version_prefs
from agents_toolkit.domain.text import equals_ignore_case
from agents_toolkit.protocol.models import AgentKind, AgentVersionPref, VersionChoices

NONE_INSTALLS: Mapping[AgentKind, str] = MappingProxyType({})
NONE_FREEZES: Mapping[AgentKind, bool] = MappingProxyType({})
NONE = VersionChoices(installs=NONE_INSTALLS, freezes=NONE_FREEZES)


def installs_of(choices: VersionChoices) -> Mapping[AgentKind, str]:
    """VersionChoices.Installs: the chosen install (its executable) per agent."""
    return choices.installs if choices.installs is not None else NONE_INSTALLS


def freezes_of(choices: VersionChoices) -> Mapping[AgentKind, bool]:
    """VersionChoices.Freezes: True = freeze, False = thaw, per agent."""
    return choices.freezes if choices.freezes is not None else NONE_FREEZES


def is_empty(choices: VersionChoices) -> bool:
    return len(installs_of(choices)) == 0 and len(freezes_of(choices)) == 0


def equals(first: VersionChoices | None, second: VersionChoices | None) -> bool:
    """C#'s value equality (None and an empty mapping alike); two Nones are equal."""
    if first is None or second is None:
        return first is None and second is None
    return dict(installs_of(first)) == dict(installs_of(second)) and dict(freezes_of(first)) == dict(freezes_of(second))


def install_of(choices: VersionChoices, agent: AgentKind) -> str | None:
    return installs_of(choices).get(agent)


def freeze_of(choices: VersionChoices, agent: AgentKind) -> bool | None:
    return freezes_of(choices).get(agent)


def with_install(choices: VersionChoices, agent: AgentKind, executable: str) -> VersionChoices:
    return VersionChoices(installs={**installs_of(choices), agent: executable}, freezes=dict(freezes_of(choices)))


def without_install(choices: VersionChoices, agent: AgentKind) -> VersionChoices:
    installs = {key: value for key, value in installs_of(choices).items() if key != agent}
    return VersionChoices(installs=installs, freezes=dict(freezes_of(choices)))


def with_freeze(choices: VersionChoices, agent: AgentKind, frozen: bool) -> VersionChoices:
    return VersionChoices(installs=dict(installs_of(choices)), freezes={**freezes_of(choices), agent: frozen})


def without_freeze(choices: VersionChoices, agent: AgentKind) -> VersionChoices:
    freezes = {key: value for key, value in freezes_of(choices).items() if key != agent}
    return VersionChoices(installs=dict(installs_of(choices)), freezes=freezes)


def against(choices: VersionChoices, saved: Mapping[AgentKind, AgentVersionPref]) -> VersionChoices | None:
    """The choices without installs equal to the saved ones (paths case aside); None when nothing is left."""
    installs = {
        agent: executable
        for agent, executable in installs_of(choices).items()
        if not equals_ignore_case(version_prefs.pref_for(saved, agent).install, executable)
    }
    left = VersionChoices(installs=installs, freezes=dict(freezes_of(choices)))
    return None if is_empty(left) else left


def apply_to(
    choices: VersionChoices, prefs: Mapping[AgentKind, AgentVersionPref]
) -> Mapping[AgentKind, AgentVersionPref]:
    """The prefs with the chosen installs (the pinned versions follow the freezes, which the backend writes)."""
    current = prefs
    for agent, executable in installs_of(choices).items():
        pref = dataclasses.replace(version_prefs.pref_for(current, agent), install=executable)
        current = version_prefs.with_pref(current, agent, pref)
    return current
