"""Per agent, the install the tray runs and the version its updates were frozen at (Domain/Config/AgentVersionPrefs.cs,
AgentVersionSetting.cs).

config `versions` is a `Mapping[AgentKind, AgentVersionPref]`; an empty entry is left out.
"""

from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass
from types import MappingProxyType

from agents_toolkit.protocol.models import AgentKind, AgentVersionPref

NONE_PREF = AgentVersionPref(install=None, pinned=None)
NONE: Mapping[AgentKind, AgentVersionPref] = MappingProxyType({})


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentVersionSetting:
    """One agent's entry of the prefs: the install the tray runs and the frozen version."""

    agent: AgentKind
    pref: AgentVersionPref


def is_empty_pref(pref: AgentVersionPref) -> bool:
    """AgentVersionPref.IsEmpty: no install chosen and no version frozen."""
    return pref.install is None and pref.pinned is None


def is_empty(versions: Mapping[AgentKind, AgentVersionPref]) -> bool:
    return len(versions) == 0


def pref_for(versions: Mapping[AgentKind, AgentVersionPref], agent: AgentKind) -> AgentVersionPref:
    """AgentVersionPrefs.For: the agent's entry, NONE_PREF without one."""
    return versions.get(agent, NONE_PREF)


def with_pref(
    versions: Mapping[AgentKind, AgentVersionPref], agent: AgentKind, pref: AgentVersionPref
) -> Mapping[AgentKind, AgentVersionPref]:
    """AgentVersionPrefs.With: a copy with the agent's entry replaced (moved last); an empty entry is left out."""
    entries = {key: value for key, value in versions.items() if key != agent}
    if not is_empty_pref(pref):
        entries[agent] = pref
    return entries
