"""The settings, the draft, the handshake and the published state (docs/protocol/types.md)."""

from __future__ import annotations

from collections.abc import Mapping
from dataclasses import dataclass, field
from datetime import datetime

from .._wire import BOOL, DATETIME, INT, STR, Field, dict_of, enum_of, list_of, obj, opt, register
from .accounts import AccountsState, DefaultChoice
from .browsers import SubscriptionBrowser
from .enums import AgentKind, HotkeyModifiers, Language, StopAction, TerminalTarget, TileColor, TileMode
from .launch import AgentLaunchConfigs, LaunchMethods


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentVersionPref:
    install: str | None = None
    pinned: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentSessions:
    """What an agent may do with other agents through the tray's MCP server (docs/open-session/PLAN.md)."""

    open: bool = False
    headless: bool = False
    send: bool = False
    """Also send the prompt of a session it opens; nothing without `open`."""


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentToken:
    """A token for the tray's MCP server (docs/mcp-tokens/PLAN.md); its text stays with the backend."""

    id: str
    name: str
    allowed: AgentSessions
    subscriptions: tuple[str, ...]
    """The ids of this computer's subscriptions whose settings the tray writes it into."""
    skill: bool = False
    """Their agents also get the skill that tells when and how to use the server."""


@dataclass(frozen=True, slots=True, kw_only=True)
class AgentTokenText:
    """AgentsToolkit.Protocol.Models.AgentTokenText: a token's text for the user to copy (settings.agentToken)."""

    token: str = field(repr=False)
    entry: str = field(repr=False)
    """The tray's MCP server with the token as JSON; empty while the token allows nothing."""


@dataclass(frozen=True, slots=True, kw_only=True)
class AppConfig:
    language: Language
    home: str
    terminal: TerminalTarget
    terminal_app: str | None = None
    default_agent: AgentKind
    pinned_folder: str | None = None
    last_folder: str | None = None
    hotkeys: Hotkeys
    subscription_view: TileMode | None = None
    tiles: Mapping[str, TileLook]
    history: HistoryFolders
    pinned_sessions: tuple[PinnedSession, ...]
    versions: Mapping[AgentKind, AgentVersionPref]
    launch_configs: Mapping[AgentKind, AgentLaunchConfigs]
    launch_methods: LaunchMethods
    stop_action: StopAction = StopAction.CLOSE_TAB
    agent_tokens: tuple[AgentToken, ...] = ()
    """The tokens for the tray's MCP server: what this computer's agents may do with other agents."""
    browsers: tuple[SubscriptionBrowser, ...] = ()
    """Each subscription's browser profile, by its key."""
    hidden_folders: tuple[str, ...] = ()
    """Folders left out of "New agent in"; the default folder never is."""
    telemetry: tuple[str, ...] = ()
    """The telemetry switches left on, by id; every other one is off at launch."""
    shared_memory: bool = False
    shared_toolkit: bool = False
    """The shared toolkit is enabled on this computer (docs/shared-toolkit/PLAN.md)."""
    """Shared memory is wanted on this computer: the backend runs the store while it is set. Changed by
    memory.setEnabled, not by settings.apply."""


@dataclass(frozen=True, slots=True, kw_only=True)
class BackendHello:
    protocol: int
    client: str
    build: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class BackendInfo:
    data_dir: str
    saves_changes: bool


@dataclass(frozen=True, slots=True, kw_only=True)
class BackendWelcome:
    protocol: int
    info: BackendInfo
    state: PublishedState
    build: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class FolderPin:
    folder: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class HistoryFolders:
    pinned: tuple[str, ...] | None = None
    hidden: tuple[str, ...] | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class Hotkey:
    modifiers: HotkeyModifiers
    key: str


@dataclass(frozen=True, slots=True, kw_only=True)
class Hotkeys:
    toggle_card: Hotkey | None = None
    new_agent: Hotkey | None = None
    history: Hotkey | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class PinnedSession:
    id: str
    agent: AgentKind
    account_id: str | None = None
    title: str
    cwd: str
    last_activity: datetime
    machine_id: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class ServerSettings:
    """AgentsToolkit.Protocol.Models.ServerSettings: a connected server's own settings as the local backend publishes them
    (its launch configurations, each with its machine, and its version choices)."""

    machine_id: str
    launch_configs: Mapping[AgentKind, AgentLaunchConfigs]
    versions: Mapping[AgentKind, AgentVersionPref]


@dataclass(frozen=True, slots=True, kw_only=True)
class PublishedState:
    """This computer's settings, the subscriptions of this computer and of every server the backend has, and each such
    server's own settings."""

    config: AppConfig
    accounts: AccountsState
    servers: tuple[ServerSettings, ...] = ()


@dataclass(frozen=True, slots=True, kw_only=True)
class SettingsDraft:
    language: Language | None = None
    default: DefaultChoice | None = None
    folder: FolderPin | None = None
    terminal: TerminalTarget | None = None
    hotkeys: Hotkeys | None = None
    view: ViewChoice | None = None
    tiles: Mapping[str, TileLook] | None = None
    history: HistoryFolders | None = None
    versions: VersionChoices | None = None
    launch: Mapping[AgentKind, AgentLaunchConfigs] | None = None
    terminal_app: TerminalAppChoice | None = None
    methods: LaunchMethods | None = None
    stop: StopAction | None = None
    agent_tokens: tuple[AgentToken, ...] | None = None
    hidden: tuple[str, ...] | None = None
    telemetry: tuple[str, ...] | None = None
    browsers: tuple[SubscriptionBrowser, ...] | None = None
    """The subscriptions' browser profiles, as a whole."""


@dataclass(frozen=True, slots=True, kw_only=True)
class TerminalAppChoice:
    app: str | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class TileLook:
    hidden: bool
    color: TileColor


@dataclass(frozen=True, slots=True, kw_only=True)
class VersionChoices:
    installs: Mapping[AgentKind, str] | None = None
    freezes: Mapping[AgentKind, bool] | None = None


@dataclass(frozen=True, slots=True, kw_only=True)
class ViewChoice:
    mode: TileMode | None = None


register(
    AgentVersionPref,
    (
        Field("install", "install", opt(STR)),
        Field("pinned", "pinned", opt(STR)),
    ),
)


register(
    AgentSessions,
    (
        Field("open", "open", BOOL),
        Field("headless", "headless", BOOL),
        Field("send", "send", BOOL),
    ),
)


register(
    AgentToken,
    (
        Field("id", "id", STR),
        Field("name", "name", STR),
        Field("allowed", "allowed", obj(AgentSessions)),
        Field("subscriptions", "subscriptions", list_of(STR)),
        Field("skill", "skill", BOOL),
    ),
)


register(
    AgentTokenText,
    (
        Field("token", "token", STR),
        Field("entry", "entry", STR),
    ),
)


register(
    AppConfig,
    (
        Field("language", "language", enum_of(Language)),
        Field("home", "home", STR),
        Field("terminal", "terminal", enum_of(TerminalTarget)),
        Field("terminal_app", "terminalApp", opt(STR)),
        Field("default_agent", "defaultAgent", enum_of(AgentKind)),
        Field("pinned_folder", "pinnedFolder", opt(STR)),
        Field("last_folder", "lastFolder", opt(STR)),
        Field("hotkeys", "hotkeys", obj(Hotkeys)),
        Field("subscription_view", "subscriptionView", opt(enum_of(TileMode))),
        Field("tiles", "tiles", dict_of(STR, obj(TileLook))),
        Field("history", "history", obj(HistoryFolders)),
        Field("pinned_sessions", "pinnedSessions", list_of(obj(PinnedSession))),
        Field("versions", "versions", dict_of(enum_of(AgentKind), obj(AgentVersionPref))),
        Field("launch_configs", "launchConfigs", dict_of(enum_of(AgentKind), obj(AgentLaunchConfigs))),
        Field("launch_methods", "launchMethods", obj(LaunchMethods)),
        Field("stop_action", "stopAction", enum_of(StopAction)),
        Field("agent_tokens", "agentTokens", list_of(obj(AgentToken))),
        Field("hidden_folders", "hiddenFolders", list_of(STR)),
        Field("telemetry", "telemetry", list_of(STR)),
        Field("browsers", "browsers", list_of(obj(SubscriptionBrowser))),
        Field("shared_memory", "sharedMemory", BOOL),
        Field("shared_toolkit", "sharedToolkit", BOOL),
    ),
)


register(
    BackendHello,
    (
        Field("protocol", "protocol", INT),
        Field("client", "client", STR),
        Field("build", "build", opt(STR)),
    ),
)


register(
    BackendInfo,
    (
        Field("data_dir", "dataDir", STR),
        Field("saves_changes", "savesChanges", BOOL),
    ),
)


register(
    BackendWelcome,
    (
        Field("protocol", "protocol", INT),
        Field("info", "info", obj(BackendInfo)),
        Field("state", "state", obj(PublishedState)),
        Field("build", "build", opt(STR)),
    ),
)


register(
    FolderPin,
    (Field("folder", "folder", opt(STR)),),
)


register(
    HistoryFolders,
    (
        Field("pinned", "pinned", opt(list_of(STR))),
        Field("hidden", "hidden", opt(list_of(STR))),
    ),
)


register(
    Hotkey,
    (
        Field("modifiers", "modifiers", enum_of(HotkeyModifiers)),
        Field("key", "key", STR),
    ),
)


register(
    Hotkeys,
    (
        Field("toggle_card", "toggleCard", opt(obj(Hotkey))),
        Field("new_agent", "newAgent", opt(obj(Hotkey))),
        Field("history", "history", opt(obj(Hotkey))),
    ),
)


register(
    PinnedSession,
    (
        Field("id", "id", STR),
        Field("agent", "agent", enum_of(AgentKind)),
        Field("account_id", "accountId", opt(STR)),
        Field("title", "title", STR),
        Field("cwd", "cwd", STR),
        Field("last_activity", "lastActivity", DATETIME),
        Field("machine_id", "machineId", opt(STR)),
    ),
)


register(
    ServerSettings,
    (
        Field("machine_id", "machineId", STR),
        Field("launch_configs", "launchConfigs", dict_of(enum_of(AgentKind), obj(AgentLaunchConfigs))),
        Field("versions", "versions", dict_of(enum_of(AgentKind), obj(AgentVersionPref))),
    ),
)


register(
    PublishedState,
    (
        Field("config", "config", obj(AppConfig)),
        Field("accounts", "accounts", obj(AccountsState)),
        Field("servers", "servers", list_of(obj(ServerSettings))),
    ),
)


register(
    SettingsDraft,
    (
        Field("language", "language", opt(enum_of(Language))),
        Field("default", "default", opt(obj(DefaultChoice))),
        Field("folder", "folder", opt(obj(FolderPin))),
        Field("terminal", "terminal", opt(enum_of(TerminalTarget))),
        Field("hotkeys", "hotkeys", opt(obj(Hotkeys))),
        Field("view", "view", opt(obj(ViewChoice))),
        Field("tiles", "tiles", opt(dict_of(STR, obj(TileLook)))),
        Field("history", "history", opt(obj(HistoryFolders))),
        Field("versions", "versions", opt(obj(VersionChoices))),
        Field("launch", "launch", opt(dict_of(enum_of(AgentKind), obj(AgentLaunchConfigs)))),
        Field("terminal_app", "terminalApp", opt(obj(TerminalAppChoice))),
        Field("methods", "methods", opt(obj(LaunchMethods))),
        Field("stop", "stop", opt(enum_of(StopAction))),
        Field("agent_tokens", "agentTokens", opt(list_of(obj(AgentToken)))),
        Field("hidden", "hidden", opt(list_of(STR))),
        Field("telemetry", "telemetry", opt(list_of(STR))),
        Field("browsers", "browsers", opt(list_of(obj(SubscriptionBrowser)))),
    ),
)


register(
    TerminalAppChoice,
    (Field("app", "app", opt(STR)),),
)


register(
    TileLook,
    (
        Field("hidden", "hidden", BOOL),
        Field("color", "color", enum_of(TileColor)),
    ),
)


register(
    VersionChoices,
    (
        Field("installs", "installs", opt(dict_of(enum_of(AgentKind), STR))),
        Field("freezes", "freezes", opt(dict_of(enum_of(AgentKind), BOOL))),
    ),
)


register(
    ViewChoice,
    (Field("mode", "mode", opt(enum_of(TileMode))),),
)
