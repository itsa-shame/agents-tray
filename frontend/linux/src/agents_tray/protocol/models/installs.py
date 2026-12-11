"""The agents' installs, version lists and switch plans (docs/protocol/types.md)."""

from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass
from datetime import datetime

from .._wire import BOOL, DATETIME, STR, Codec, Field, dict_of, enum_of, list_of, obj, opt, register, union_of
from .enums import AgentKind, InstallMethod, SwitchBlock
from .launch import ProcessStartSpec


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentFeed:
    agent: AgentKind
    list: VersionList
    fetched_at: datetime


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentInstall:
    agent: AgentKind
    method: InstallMethod
    executable: str
    version: str | None = None
    kept_versions: tuple[str, ...]
    package_id: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentInstalls:
    agent: AgentKind
    installs: tuple[AgentInstall, ...]
    on_path: str | None = None
    daemon_version: str | None = None
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FreezeState:
    is_frozen: bool
    places: tuple[str, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanRemoveFiles:
    paths: tuple[str, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanReplaceAgy:
    executable: str


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanRun:
    spec: ProcessStartSpec


@dataclass(frozen=True, slots=True, kw_only=True)
class SwitchPlanUnsupported:
    reason: SwitchBlock
    tool: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionList:
    versions: tuple[str, ...]
    latest: str | None = None
    stable: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionsSnapshot:
    installs: tuple[AgentInstalls, ...]
    freezes: Mapping[AgentKind, FreezeState]


type SwitchPlan = SwitchPlanRun | SwitchPlanReplaceAgy | SwitchPlanRemoveFiles | SwitchPlanUnsupported


SWITCH_PLAN_CODEC: Codec[SwitchPlan] = union_of(
    {
        "run": SwitchPlanRun,
        "replaceAgy": SwitchPlanReplaceAgy,
        "removeFiles": SwitchPlanRemoveFiles,
        "unsupported": SwitchPlanUnsupported,
    }
)


register(
    AgentFeed,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("list", "list", obj(VersionList)),
        Field("fetched_at", "fetchedAt", DATETIME),
    ),
)


register(
    AgentInstall,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("method", "method", enum_of(InstallMethod)),
        Field("executable", "executable", STR),
        Field("version", "version", opt(STR)),
        Field("kept_versions", "keptVersions", list_of(STR)),
        Field("package_id", "packageId", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    AgentInstalls,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("installs", "installs", list_of(obj(AgentInstall))),
        Field("on_path", "onPath", opt(STR)),
        Field("daemon_version", "daemonVersion", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    FreezeState,
    (
        Field("is_frozen", "isFrozen", BOOL),
        Field("places", "places", list_of(STR)),
    ),
)


register(
    SwitchPlanRemoveFiles,
    (Field("paths", "paths", list_of(STR)),),
)


register(
    SwitchPlanReplaceAgy,
    (Field("executable", "executable", STR),),
)


register(
    SwitchPlanRun,
    (Field("spec", "spec", obj(ProcessStartSpec)),),
)


register(
    SwitchPlanUnsupported,
    (
        Field("reason", "reason", enum_of(SwitchBlock)),
        Field("tool", "tool", opt(STR)),
    ),
)


register(
    VersionList,
    (
        Field("versions", "versions", list_of(STR)),
        Field("latest", "latest", opt(STR)),
        Field("stable", "stable", opt(STR)),
    ),
)


register(
    VersionsSnapshot,
    (
        Field("installs", "installs", list_of(obj(AgentInstalls))),
        Field("freezes", "freezes", dict_of(enum_of(AgentKind), obj(FreezeState))),
    ),
)
