"""The launch methods, configurations, requests and outcomes (docs/protocol/types.md)."""

from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass

from .._wire import BOOL, STR, Codec, Field, dict_of, enum_of, list_of, obj, opt, register, union_of
from .enums import AgentKind, AutomationPermission, LaunchAppKind, LaunchHelperState, LaunchSettlement, PromptOutcome
from .folders import FolderReview
from .server_access import ServerAccessAnswer, ServerAccessOffer


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentLaunchConfigs:
    items: tuple[LaunchConfig, ...]
    default_id: str | None = None
    subscriptions: Mapping[str, str]
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class EnvVariable:
    name: str
    value: str


@dataclass(frozen=True, slots=True, kw_only=True)
class HelperInstallOutcome:
    state: LaunchHelperState
    restart_needed: bool
    error: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class HelperSilence:
    app_id: str
    folder: str
    launch: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class UntypedPrompt:
    """A prompt that did not get into the input of the session an agent asked for (launch.promptNotTyped): the user can
    copy it."""

    agent: AgentKind
    account_id: str
    folder: str
    outcome: PromptOutcome
    prompt: str
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchApp:
    id: str
    kind: LaunchAppKind
    name: str
    path: str
    icon: str | None = None
    version: str | None = None
    helper: LaunchHelperState
    restart_pending: bool | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchAppsSnapshot:
    apps: tuple[LaunchApp, ...]
    system_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchArgument:
    flag: str
    value: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchConfig:
    id: str
    name: str
    arguments: tuple[LaunchArgument, ...]
    environment: tuple[EnvVariable, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchMethodChoice:
    agent: AgentKind
    account_id: str
    app_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchMethods:
    default_id: str | None = None
    subscriptions: tuple[LaunchMethodChoice, ...]


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeAccessNotGiven:
    """A launch on a server without the user's word on what the server may have of this computer's: nothing was started.
    The client asks and launches again with the answer (LaunchRequest.access)."""

    offer: ServerAccessOffer


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeAgentNotFound:
    agent: AgentKind
    command: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeAppMissing:
    app_id: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeCliMissing:
    path: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeFailed:
    error: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeFolderMissing:
    folder: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeFolderNotMapped:
    """A launch on a server in a folder that has no copy there yet: nothing was started. The client answers the review
    (folders.map with answers) and launches again."""

    review: FolderReview


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeHelperMissing:
    app_id: str
    name: str


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchOutcomeStarted:
    launch_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchSettled:
    launch: str
    settlement: LaunchSettlement


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchRequest:
    folder: str
    account_id: str
    resume_session_id: str | None = None
    agent: AgentKind
    sign_in: bool
    config_id: str | None = None
    machine_id: str | None = None
    call_id: str | None = None
    """Names the call for launch.cancel while it waits (a server's first copy)."""
    access: ServerAccessAnswer | None = None
    """A launch on a server: what the user lets the server have; None = not asked yet (LaunchOutcomeAccessNotGiven)."""


@dataclass(frozen=True, slots=True, kw_only=True)
class ProcessStartSpec:
    file_name: str
    arguments: tuple[str, ...]
    environment: Mapping[str, str | None]
    working_directory: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class ScriptFailure:
    permission: AutomationPermission
    error: str


type LaunchOutcome = (
    LaunchOutcomeStarted
    | LaunchOutcomeFolderMissing
    | LaunchOutcomeCliMissing
    | LaunchOutcomeAgentNotFound
    | LaunchOutcomeAppMissing
    | LaunchOutcomeHelperMissing
    | LaunchOutcomeFailed
    | LaunchOutcomeFolderNotMapped
    | LaunchOutcomeAccessNotGiven
)


LAUNCH_OUTCOME_CODEC: Codec[LaunchOutcome] = union_of(
    {
        "started": LaunchOutcomeStarted,
        "folderMissing": LaunchOutcomeFolderMissing,
        "cliMissing": LaunchOutcomeCliMissing,
        "agentNotFound": LaunchOutcomeAgentNotFound,
        "appMissing": LaunchOutcomeAppMissing,
        "helperMissing": LaunchOutcomeHelperMissing,
        "failed": LaunchOutcomeFailed,
        "folderNotMapped": LaunchOutcomeFolderNotMapped,
        "accessNotGiven": LaunchOutcomeAccessNotGiven,
    }
)


register(
    AgentLaunchConfigs,
    (
        Field("items", "items", list_of(obj(LaunchConfig))),
        Field("default_id", "defaultId", opt(STR)),
        Field("subscriptions", "subscriptions", dict_of(STR, STR)),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    EnvVariable,
    (
        Field("name", "name", STR),
        Field("value", "value", STR),
    ),
)


register(
    HelperInstallOutcome,
    (
        Field("state", "state", enum_of(LaunchHelperState)),
        Field("restart_needed", "restartNeeded", BOOL),
        Field("error", "error", opt(STR)),
    ),
)


register(
    HelperSilence,
    (
        Field("app_id", "appId", STR),
        Field("folder", "folder", STR),
        Field("launch", "launch", opt(STR)),
    ),
)


register(
    UntypedPrompt,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("account_id", "accountId", STR),
        Field("folder", "folder", STR),
        Field("outcome", "outcome", enum_of(PromptOutcome)),
        Field("prompt", "prompt", STR),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    LaunchApp,
    (
        Field("id", "id", STR),
        Field("kind", "kind", enum_of(LaunchAppKind)),
        Field("name", "name", STR),
        Field("path", "path", STR),
        Field("icon", "icon", opt(STR)),
        Field("version", "version", opt(STR)),
        Field("helper", "helper", enum_of(LaunchHelperState)),
        Field("restart_pending", "restartPending", opt(BOOL)),
    ),
)


register(
    LaunchAppsSnapshot,
    (
        Field("apps", "apps", list_of(obj(LaunchApp))),
        Field("system_id", "systemId", STR),
    ),
)


register(
    LaunchArgument,
    (
        Field("flag", "flag", STR),
        Field("value", "value", opt(STR)),
    ),
)


register(
    LaunchConfig,
    (
        Field("id", "id", STR),
        Field("name", "name", STR),
        Field("arguments", "arguments", list_of(obj(LaunchArgument))),
        Field("environment", "environment", list_of(obj(EnvVariable))),
    ),
)


register(
    LaunchMethodChoice,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("account_id", "accountId", STR),
        Field("app_id", "appId", STR),
    ),
)


register(
    LaunchMethods,
    (
        Field("default_id", "defaultId", opt(STR)),
        Field("subscriptions", "subscriptions", list_of(obj(LaunchMethodChoice))),
    ),
)


register(
    LaunchOutcomeAgentNotFound,
    (
        Field("agent", "agent", enum_of(AgentKind)),
        Field("command", "command", STR),
    ),
)


register(
    LaunchOutcomeAccessNotGiven,
    (Field("offer", "offer", obj(ServerAccessOffer)),),
)


register(
    LaunchOutcomeAppMissing,
    (Field("app_id", "appId", STR),),
)


register(
    LaunchOutcomeCliMissing,
    (Field("path", "path", STR),),
)


register(
    LaunchOutcomeFailed,
    (Field("error", "error", STR),),
)


register(
    LaunchOutcomeFolderMissing,
    (Field("folder", "folder", STR),),
)


register(
    LaunchOutcomeFolderNotMapped,
    (Field("review", "review", obj(FolderReview)),),
)


register(
    LaunchOutcomeHelperMissing,
    (
        Field("app_id", "appId", STR),
        Field("name", "name", STR),
    ),
)


register(
    LaunchOutcomeStarted,
    (Field("launch_id", "launchId", opt(STR)),),
)


register(
    LaunchSettled,
    (
        Field("launch", "launch", STR),
        Field("settlement", "settlement", enum_of(LaunchSettlement)),
    ),
)


register(
    LaunchRequest,
    (
        Field("folder", "folder", STR),
        Field("account_id", "accountId", STR),
        Field("resume_session_id", "resumeSessionId", opt(STR)),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("sign_in", "signIn", BOOL),
        Field("config_id", "configId", opt(STR)),
        Field("machine_id", "machineId", opt(STR)),
        Field("call_id", "callId", opt(STR)),
        Field("access", "access", opt(obj(ServerAccessAnswer))),
    ),
)


register(
    ProcessStartSpec,
    (
        Field("file_name", "fileName", STR),
        Field("arguments", "arguments", list_of(STR)),
        Field("environment", "environment", dict_of(STR, opt(STR))),
        Field("working_directory", "workingDirectory", opt(STR)),
    ),
)


register(
    ScriptFailure,
    (
        Field("permission", "permission", enum_of(AutomationPermission)),
        Field("error", "error", STR),
    ),
)


@dataclass(frozen=True, slots=True, kw_only=True)
class LaunchCommand:
    """AgentsToolkit.Domain.Launch.LaunchCommand: what a backend would run in a terminal for a sign-in or a
    CLI's install, switch or uninstall (`launch.*Command`; the local backend asks a server's, clients do not): the
    command, or why there is none."""

    spec: ProcessStartSpec | None = None
    refusal: LaunchOutcome | None = None


register(
    LaunchCommand,
    (
        Field("spec", "spec", opt(obj(ProcessStartSpec))),
        Field("refusal", "refusal", opt(LAUNCH_OUTCOME_CODEC)),
    ),
)
