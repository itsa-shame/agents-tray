"""The computed values of the agents' installs and how one moves to another version
(Domain/Installations/AgentInstall.cs, AgentInstalls.cs, AgentFeed.cs, VersionList.cs, VersionsSnapshot.cs,
SwitchPlan.cs, UpdateOwner.cs; Domain/Processes/ProcessStartSpec.cs).

`same_path` follows C# on Linux, where the client runs: paths compare with case.
"""

from __future__ import annotations

import dataclasses
import enum
from collections.abc import Mapping
from datetime import datetime, timedelta
from types import MappingProxyType

from agents_toolkit.domain import agents, shell_quote, version_prefs
from agents_toolkit.domain.text import is_letter_or_digit
from agents_toolkit.protocol.models import (
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AppConfig,
    FreezeState,
    InstallMethod,
    ProcessStartSpec,
    SwitchPlanRemoveFiles,
    SwitchPlanRun,
    VersionList,
    VersionsSnapshot,
)

FEED_FRESH_FOR = timedelta(hours=1)
"""AgentFeed.FreshFor: how long a fetched version list is used before it is fetched again."""

EMPTY_VERSION_LIST = VersionList(versions=(), latest=None, stable=None)
EMPTY_SNAPSHOT = VersionsSnapshot(installs=(), freezes=MappingProxyType({}))
NO_ENVIRONMENT: Mapping[str, str | None] = MappingProxyType({})
"""ProcessStartSpec.NoEnvironment."""

_UNQUOTED = frozenset("-_./:\\@=")
_OWN_INSTALLER = (InstallMethod.NATIVE, InstallMethod.STANDALONE, InstallMethod.SCRIPT)
_PACKAGE_MANAGERS = (InstallMethod.HOMEBREW, InstallMethod.WIN_GET, InstallMethod.SYSTEM_PACKAGE)


class UpdateOwner(enum.StrEnum):
    """Who replaces an install with a newer version."""

    AGENT = "agent"
    """The agent itself, in the background (Claude native and npm, the Antigravity CLI)."""
    PACKAGE_MANAGER = "packageManager"
    """A package manager, when the user runs it (Homebrew, WinGet, apt...)."""
    USER = "user"
    """Only the user, by hand (Codex: it offers an update, the user starts it)."""


# AgentInstall


def updates(install: AgentInstall) -> UpdateOwner:
    """AgentInstall.Updates: Codex never replaces itself; Claude and agy do unless they came from a package manager."""
    if install.method in _PACKAGE_MANAGERS:
        return UpdateOwner.PACKAGE_MANAGER
    if install.agent == AgentKind.CODEX or install.method == InstallMethod.OTHER:
        return UpdateOwner.USER
    return UpdateOwner.AGENT


# AgentInstalls


def no_installs(agent: AgentKind) -> AgentInstalls:
    """AgentInstalls.None: an agent found nowhere."""
    return AgentInstalls(agent=agent, installs=(), on_path=None, daemon_version=None)


def is_empty(installs: AgentInstalls) -> bool:
    return len(installs.installs) == 0


def default_install(installs: AgentInstalls) -> AgentInstall | None:
    """AgentInstalls.Default: the install the tray runs while none is chosen, as the locator picks it: the agent's own
    installer's place (Claude native, Codex standalone, the agy script), else what PATH runs, else the first one."""
    own = next((install for install in installs.installs if install.method in _OWN_INSTALLER), None)
    if own is not None:
        return own
    on_path = installs.on_path
    if on_path is not None:
        found = next((install for install in installs.installs if same_path(install.executable, on_path)), None)
        if found is not None:
            return found
    return installs.installs[0] if installs.installs else None


def find(installs: AgentInstalls, executable: str | None) -> AgentInstall | None:
    if executable is None:
        return None
    return next((install for install in installs.installs if same_path(install.executable, executable)), None)


def chosen(installs: AgentInstalls, config: AppConfig) -> AgentInstall | None:
    """The install the tray runs: the one chosen on the versions page while it still exists, else the default."""
    found = find(installs, version_prefs.pref_for(config.versions, installs.agent).install)
    return found if found is not None else default_install(installs)


def same_path(first: str, second: str) -> bool:
    """Paths compare without trailing separators, with case (Linux)."""
    return normalize_path(first) == normalize_path(second)


def normalize_path(path: str) -> str:
    return path.rstrip("\\/")


# AgentFeed


def is_fresh(feed: AgentFeed, now: datetime) -> bool:
    return now - feed.fetched_at < FEED_FRESH_FOR


# VersionsSnapshot


def installs_for(snapshot: VersionsSnapshot, agent: AgentKind) -> AgentInstalls:
    """VersionsSnapshot.For: the agent's installs; none when the scan did not list it."""
    return next((installs for installs in snapshot.installs if installs.agent == agent), no_installs(agent))


def freeze_of(snapshot: VersionsSnapshot, agent: AgentKind) -> FreezeState:
    found = snapshot.freezes.get(agent)
    return found if found is not None else FreezeState(is_frozen=False, places=())


def with_freezes(snapshot: VersionsSnapshot, freezes: Mapping[AgentKind, bool]) -> VersionsSnapshot:
    """A copy with these agents' freezes set (as applied, before a scan reads them back), the places kept."""
    merged: dict[AgentKind, FreezeState] = {}
    for agent in agents.ALL:
        if agent not in snapshot.freezes and agent not in freezes:
            continue
        state = freeze_of(snapshot, agent)
        frozen = freezes.get(agent)
        merged[agent] = dataclasses.replace(state, is_frozen=frozen) if frozen is not None else state
    return dataclasses.replace(snapshot, freezes=merged)


def log_lines(snapshot: VersionsSnapshot) -> tuple[str, ...]:
    """A short line per agent for the log: method, version and executable of each install."""
    return tuple(_log_line(installs) for installs in snapshot.installs)


def _log_line(installs: AgentInstalls) -> str:
    if is_empty(installs):
        return f"{agents.code(installs.agent)}: not installed"
    described = "; ".join(
        f"{_method_name(install.method)} {install.version or '?'} {install.executable}" for install in installs.installs
    )
    return f"{agents.code(installs.agent)}: {described}"


def _method_name(method: InstallMethod) -> str:
    """The C# enum member's name: "npm" -> "Npm", "winGet" -> "WinGet"."""
    return method.value[:1].upper() + method.value[1:]


# SwitchPlan and ProcessStartSpec


def process_spec_of(file_name: str, *arguments: str) -> ProcessStartSpec:
    """ProcessStartSpec.Of: a process with its arguments, the environment untouched, the working folder inherited."""
    return ProcessStartSpec(
        file_name=file_name, arguments=arguments, environment=NO_ENVIRONMENT, working_directory=None
    )


def run_display(plan: SwitchPlanRun) -> str:
    """SwitchPlan.Run.Display: the command as a shell would show it."""
    return " ".join(_quote(part) for part in (plan.spec.file_name, *plan.spec.arguments))


def remove_files_display(plan: SwitchPlanRemoveFiles) -> str:
    """SwitchPlan.RemoveFiles.Display: the files and folders removed, comma-separated."""
    return ", ".join(plan.paths)


def _quote(part: str) -> str:
    plain = part != "" and all(is_letter_or_digit(char) or char in _UNQUOTED for char in part)
    return part if plain else shell_quote.posix(part)
