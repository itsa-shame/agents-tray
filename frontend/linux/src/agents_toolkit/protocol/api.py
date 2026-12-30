# The protocol's methods (docs/protocol/methods.md), kept in step with the C# API interfaces by hand.
from __future__ import annotations

from collections.abc import Awaitable, Mapping
from typing import Protocol

from ._wire import BOOL, INT, NONE, STR, Codec, Params, dict_of, encode_params, enum_of, list_of, obj, opt
from .models import (
    FOLDER_MAP_OUTCOME_CODEC,
    LAUNCH_OUTCOME_CODEC,
    SESSION_STOP_OUTCOME_CODEC,
    SWITCH_PLAN_CODEC,
    AccountsChange,
    AgentFeed,
    AgentInstall,
    AgentInstalls,
    AgentKind,
    AgentTokenText,
    AgentVersionPref,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    CleanData,
    FolderAnswers,
    FolderMapOutcome,
    FolderResolution,
    FolderState,
    HelperInstallOutcome,
    HistoryFolders,
    HostKeyOffer,
    Hotkey,
    HotkeyAction,
    InstallMethod,
    Language,
    LaunchAppsSnapshot,
    LaunchOutcome,
    LaunchRequest,
    Machine,
    MachineProbe,
    MachineRunOutcome,
    MemoryDiffLine,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    MemoryPageInfo,
    MemoryPageText,
    MemorySaveOutcome,
    MutagenInfo,
    NewBrowserProfile,
    PublicKeyFile,
    RecentSession,
    SeedItem,
    SessionFocusOutcome,
    SessionsQuery,
    SessionsSnapshot,
    SessionStop,
    SessionStopOutcome,
    SettingsDraft,
    SetupLogin,
    SetupRequest,
    SwitchPlan,
    SyncDirection,
    SyncReport,
    TerminalTarget,
    TileLook,
    TileMode,
    ToolkitChangeInfo,
    ToolkitHistoryPageInfo,
    ToolkitInfo,
    ToolkitMergeResult,
    ToolkitPreviewInfo,
    ToolkitUndoResult,
    VersionsSnapshot,
)

# The protocol's constants (BackendProtocol).
VERSION = 5
INSTANCE_FOLDER = "backend"
SOCKET_NAME = "backend.sock"
HELLO = "hello"
EXIT = "backend.exit"
STATE_CHANGED = "state.changed"
SCRIPT_FAILED = "launch.scriptFailed"
HELPER_SILENT = "launch.helperSilent"
LAUNCH_SETTLED = "launch.settled"
PROMPT_NOT_TYPED = "launch.promptNotTyped"
MACHINES_PROGRESS = "machines.progress"
MACHINES_CHANGED = "machines.changed"
FOLDERS_CHANGED = "folders.changed"
MACHINES_LIST = "machines.list"
MACHINES_HOST_KEY = "machines.hostKey"
MACHINES_TRUST_HOST_KEY = "machines.trustHostKey"
MACHINES_PUBLIC_KEYS = "machines.publicKeys"
MACHINES_CREATE_KEY = "machines.createKey"
MACHINES_PROBE = "machines.probe"
MACHINES_SET_UP = "machines.setUp"
MACHINES_UPDATE = "machines.update"
MACHINES_CLEAN = "machines.clean"
MACHINES_REMOVE = "machines.remove"
MACHINES_RENAME = "machines.rename"
MACHINES_CANCEL = "machines.cancel"
MACHINES_END_SESSION = "machines.endSession"
# Folder mappings. What the local backend asks of a server (what its terminals would run, its copies of folders) is
# the machine protocol's (docs/protocol/relay.md), which no client speaks.
FOLDERS_LIST = "folders.list"
FOLDERS_MAP = "folders.map"
FOLDERS_UNMAP = "folders.unmap"
FOLDERS_SET_IGNORES = "folders.setIgnores"
FOLDERS_RESOLVE = "folders.resolve"
FOLDERS_EXCHANGE = "folders.exchange"
FOLDERS_MUTAGEN = "folders.mutagen"
# The shared memory and the copy between agents (docs/shared-memory/PLAN.md).
SUBSCRIPTIONS_SET_SHARED_MEMORY = "subscriptions.setSharedMemory"
SUBSCRIPTIONS_SET_SHARED_TOOLKIT = "subscriptions.setSharedToolkit"
MEMORY_CHANGED = "memory.changed"
MEMORY_INFO = "memory.info"
MEMORY_SET_ENABLED = "memory.setEnabled"
MEMORY_IMPORT_PREVIEW = "memory.importPreview"
MEMORY_IMPORT = "memory.import"
MEMORY_CLEAR = "memory.clear"

# The shared memory's browser (docs/memory-browser/PLAN.md).
MEMORY_PAGES = "memory.pages"
MEMORY_PAGE = "memory.page"
MEMORY_PAGE_DIFF = "memory.pageDiff"
MEMORY_SAVE_PAGE = "memory.savePage"
# The shared toolkit (docs/shared-toolkit/PLAN.md).
TOOLKIT_CHANGED = "toolkit.changed"
TOOLKIT_INFO = "toolkit.info"
TOOLKIT_MERGE_PREVIEW = "toolkit.mergePreview"
TOOLKIT_ENABLE = "toolkit.enable"
TOOLKIT_DISABLE = "toolkit.disable"
TOOLKIT_RESOLVE = "toolkit.resolve"
TOOLKIT_HISTORY = "toolkit.history"
TOOLKIT_CHANGE = "toolkit.change"
TOOLKIT_RESTORE = "toolkit.restore"
TOOLKIT_UNDO = "toolkit.undo"
TOOLKIT_CLEAR_HISTORY = "toolkit.clearHistory"
# Browsers of this computer and a subscription's profile (docs/chrome-profiles/PLAN.md).
BROWSERS_LIST = "browsers.list"
BROWSERS_OPEN = "browsers.open"
BROWSERS_CREATE = "browsers.create"
SESSIONS_SCAN = "sessions.scan"
SESSIONS_HISTORY = "sessions.history"
SESSIONS_RECENT_FOLDERS = "sessions.recentFolders"
SESSIONS_FOCUS = "sessions.focus"
SESSIONS_STOP = "sessions.stop"
SESSIONS_ATTACH = "sessions.attach"
SUBSCRIPTIONS_RENAME = "subscriptions.rename"
SUBSCRIPTIONS_SET_DEFAULT = "subscriptions.setDefault"
SUBSCRIPTIONS_REMOVE = "subscriptions.remove"
SUBSCRIPTIONS_DELETE_FOLDER = "subscriptions.deleteFolder"
SUBSCRIPTIONS_SEED_CHOICES = "subscriptions.seedChoices"
SUBSCRIPTIONS_ADD_WITH_FOLDER = "subscriptions.addWithFolder"
SUBSCRIPTIONS_SET_MASTER = "subscriptions.setMaster"
SUBSCRIPTIONS_SYNC_PREVIEW = "subscriptions.syncPreview"
SUBSCRIPTIONS_SYNC = "subscriptions.sync"
SETTINGS_APPLY = "settings.apply"
SETTINGS_SET_LANGUAGE = "settings.setLanguage"
SETTINGS_SET_TERMINAL = "settings.setTerminal"
SETTINGS_SET_HOTKEY = "settings.setHotkey"
SETTINGS_SET_TILE_LOOK = "settings.setTileLook"
SETTINGS_SHOW_ALL_TILES = "settings.showAllTiles"
SETTINGS_SET_SUBSCRIPTION_VIEW = "settings.setSubscriptionView"
SETTINGS_PIN_FOLDER = "settings.pinFolder"
SETTINGS_SET_DEFAULT_AGENT = "settings.setDefaultAgent"
SETTINGS_SET_HISTORY_FOLDERS = "settings.setHistoryFolders"
SETTINGS_SET_HIDDEN_FOLDERS = "settings.setHiddenFolders"
SETTINGS_TOGGLE_PINNED_SESSION = "settings.togglePinnedSession"
SETTINGS_SET_SUBSCRIPTION_CONFIG = "settings.setSubscriptionConfig"
SETTINGS_SET_VERSION_PREF = "settings.setVersionPref"
SETTINGS_SET_SUBSCRIPTION_LAUNCH = "settings.setSubscriptionLaunch"
SETTINGS_AGENT_TOKEN = "settings.agentToken"
INSTALLATIONS_SNAPSHOT = "installations.snapshot"
INSTALLATIONS_SCAN = "installations.scan"
INSTALLATIONS_CACHED_FEED = "installations.cachedFeed"
INSTALLATIONS_FEED = "installations.feed"
INSTALLATIONS_INSTALL_METHODS = "installations.installMethods"
INSTALLATIONS_PLAN_INSTALL = "installations.planInstall"
INSTALLATIONS_PLAN_SWITCH = "installations.planSwitch"
INSTALLATIONS_PLAN_UNINSTALL = "installations.planUninstall"
INSTALLATIONS_SET_FREEZE = "installations.setFreeze"
LAUNCH_LAUNCH = "launch.launch"
LAUNCH_CANCEL = "launch.cancel"
LAUNCH_INSTALL = "launch.install"
LAUNCH_SWITCH = "launch.switch"
LAUNCH_UNINSTALL = "launch.uninstall"
LAUNCH_OPEN_FOLDER = "launch.openFolder"
LAUNCH_OPEN_DATA_FOLDER = "launch.openDataFolder"
LAUNCH_AUTOMATIC_TERMINAL = "launch.automaticTerminal"
LAUNCH_APPS = "launch.apps"
LAUNCH_INSTALL_HELPER = "launch.installHelper"
LAUNCH_SETTINGS = "launch.settings"


class Caller(Protocol):
    """Sends one request and reads its result with the codec."""

    def __call__[T](self, method: str, params: Mapping[str, object] | None, result: Codec[T]) -> Awaitable[T]: ...


_SESSIONS_SCAN_PARAMS: Params = (("query", obj(SessionsQuery)),)
_SESSIONS_SCAN_RESULT: Codec[SessionsSnapshot] = obj(SessionsSnapshot)
_SESSIONS_HISTORY_PARAMS: Params = (
    ("excludeIds", list_of(STR)),
    ("max", INT),
)
_SESSIONS_HISTORY_RESULT: Codec[tuple[RecentSession, ...]] = list_of(obj(RecentSession))
_SESSIONS_RECENT_FOLDERS_PARAMS: Params = (("max", INT),)
_SESSIONS_RECENT_FOLDERS_RESULT: Codec[tuple[str, ...]] = list_of(STR)
_SESSIONS_FOCUS_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("pid", INT),
)
_SESSIONS_FOCUS_RESULT: Codec[SessionFocusOutcome] = obj(SessionFocusOutcome)
_SESSIONS_STOP_PARAMS: Params = (("stop", obj(SessionStop)),)
_SESSIONS_STOP_RESULT: Codec[SessionStopOutcome] = SESSION_STOP_OUTCOME_CODEC
_SESSIONS_ATTACH_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("pid", INT),
)
_SESSIONS_ATTACH_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_SUBSCRIPTIONS_RENAME_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
    ("name", STR),
)
_SUBSCRIPTIONS_RENAME_RESULT: Codec[AccountsChange] = obj(AccountsChange)
_SUBSCRIPTIONS_SET_DEFAULT_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
)
_SUBSCRIPTIONS_SET_DEFAULT_RESULT: Codec[AccountsChange] = obj(AccountsChange)
_SUBSCRIPTIONS_REMOVE_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
)
_SUBSCRIPTIONS_REMOVE_RESULT: Codec[AccountsChange] = obj(AccountsChange)
_SUBSCRIPTIONS_DELETE_FOLDER_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("id", STR),
)
_SUBSCRIPTIONS_SEED_CHOICES_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("sharedToolkit", BOOL),
)
_SUBSCRIPTIONS_SEED_CHOICES_RESULT: Codec[tuple[SeedItem, ...]] = list_of(obj(SeedItem))
_SUBSCRIPTIONS_ADD_WITH_FOLDER_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("name", STR),
    ("items", list_of(obj(SeedItem))),
    ("sharedMemory", BOOL),
    ("sharedToolkit", BOOL),
)
_SUBSCRIPTIONS_ADD_WITH_FOLDER_RESULT: Codec[AccountsChange] = obj(AccountsChange)
_SUBSCRIPTIONS_SET_SHARED_MEMORY_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
    ("connected", BOOL),
)
_SUBSCRIPTIONS_SET_SHARED_TOOLKIT_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
    ("connected", BOOL),
    ("choices", opt(dict_of(STR, STR))),
)
_TOOLKIT_INFO_RESULT: Codec[ToolkitInfo] = obj(ToolkitInfo)
_TOOLKIT_PREVIEW_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("joining", opt(STR)),
    ("choices", opt(dict_of(STR, STR))),
)
_TOOLKIT_PREVIEW_RESULT: Codec[ToolkitPreviewInfo] = obj(ToolkitPreviewInfo)
_TOOLKIT_CHOICES_PARAMS: Params = (("choices", dict_of(STR, STR)),)
_TOOLKIT_HISTORY_PARAMS: Params = (("before", opt(STR)), ("limit", INT), ("key", opt(STR)))
_TOOLKIT_HISTORY_RESULT: Codec[ToolkitHistoryPageInfo] = obj(ToolkitHistoryPageInfo)
_TOOLKIT_RECORD_PARAMS: Params = (("id", STR),)
_TOOLKIT_RESTORE_PARAMS: Params = (("id", STR), ("key", STR))
_TOOLKIT_CHANGE_RESULT: Codec[ToolkitChangeInfo] = obj(ToolkitChangeInfo)
_TOOLKIT_UNDO_RESULT: Codec[ToolkitUndoResult] = obj(ToolkitUndoResult)
_TOOLKIT_ENABLE_RESULT: Codec[ToolkitMergeResult] = obj(ToolkitMergeResult)
_MEMORY_INFO_RESULT: Codec[MemoryInfo] = obj(MemoryInfo)
_MEMORY_SET_ENABLED_PARAMS: Params = (("enabled", BOOL),)
_MEMORY_IMPORT_PREVIEW_RESULT: Codec[tuple[MemoryImportGroup, ...]] = list_of(obj(MemoryImportGroup))
_MEMORY_IMPORT_PARAMS: Params = (("choices", list_of(obj(MemoryImportChoice))),)
_MEMORY_IMPORT_RESULT: Codec[MemoryImportResult] = obj(MemoryImportResult)
_MEMORY_PAGES_PARAMS: Params = (("query", opt(STR)),)
_MEMORY_PAGES_RESULT: Codec[tuple[MemoryPageInfo, ...]] = list_of(obj(MemoryPageInfo))
_MEMORY_PAGE_PARAMS: Params = (("workspace", STR), ("project", STR), ("path", STR))
_MEMORY_PAGE_RESULT: Codec[MemoryPageText] = obj(MemoryPageText)
_MEMORY_PAGE_DIFF_PARAMS: Params = (*_MEMORY_PAGE_PARAMS, ("versionId", STR))
_MEMORY_PAGE_DIFF_RESULT: Codec[tuple[MemoryDiffLine, ...]] = list_of(obj(MemoryDiffLine))
_MEMORY_SAVE_PAGE_PARAMS: Params = (*_MEMORY_PAGE_DIFF_PARAMS, ("body", STR))
_MEMORY_SAVE_PAGE_RESULT: Codec[MemorySaveOutcome] = enum_of(MemorySaveOutcome)
_SUBSCRIPTIONS_SET_MASTER_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
)
_SUBSCRIPTIONS_SET_MASTER_RESULT: Codec[AccountsChange] = obj(AccountsChange)
_SUBSCRIPTIONS_SYNC_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
    ("direction", enum_of(SyncDirection)),
    ("items", opt(list_of(obj(SeedItem)))),
)
_SUBSCRIPTIONS_SYNC_RESULT: Codec[SyncReport] = obj(SyncReport)
_SETTINGS_APPLY_PARAMS: Params = (("draft", obj(SettingsDraft)),)
_SETTINGS_SET_LANGUAGE_PARAMS: Params = (("language", enum_of(Language)),)
_SETTINGS_SET_TERMINAL_PARAMS: Params = (("terminal", enum_of(TerminalTarget)),)
_SETTINGS_SET_HOTKEY_PARAMS: Params = (
    ("action", enum_of(HotkeyAction)),
    ("hotkey", opt(obj(Hotkey))),
)
_SETTINGS_SET_TILE_LOOK_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("id", STR),
    ("look", obj(TileLook)),
)
_SETTINGS_SET_SUBSCRIPTION_VIEW_PARAMS: Params = (("view", enum_of(TileMode)),)
_SETTINGS_PIN_FOLDER_PARAMS: Params = (("folder", opt(STR)),)
_SETTINGS_SET_DEFAULT_AGENT_PARAMS: Params = (("agent", enum_of(AgentKind)),)
_SETTINGS_SET_HISTORY_FOLDERS_PARAMS: Params = (("folders", obj(HistoryFolders)),)
_SETTINGS_SET_HIDDEN_FOLDERS_PARAMS: Params = (("folders", list_of(STR)),)
_SETTINGS_TOGGLE_PINNED_SESSION_PARAMS: Params = (("session", obj(RecentSession)),)
_SETTINGS_SET_SUBSCRIPTION_CONFIG_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("accountId", STR),
    ("choice", opt(STR)),
)
_SETTINGS_SET_VERSION_PREF_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("pref", obj(AgentVersionPref)),
)
_SETTINGS_SET_SUBSCRIPTION_LAUNCH_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("accountId", STR),
    ("appId", opt(STR)),
)
_SETTINGS_AGENT_TOKEN_PARAMS: Params = (("id", STR),)
_SETTINGS_AGENT_TOKEN_RESULT: Codec[AgentTokenText] = obj(AgentTokenText)
_INSTALLATIONS_SNAPSHOT_PARAMS: Params = (("machineId", opt(STR)),)
_INSTALLATIONS_SNAPSHOT_RESULT: Codec[VersionsSnapshot] = obj(VersionsSnapshot)
_INSTALLATIONS_SCAN_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
)
_INSTALLATIONS_SCAN_RESULT: Codec[AgentInstalls] = obj(AgentInstalls)
_INSTALLATIONS_CACHED_FEED_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
)
_INSTALLATIONS_CACHED_FEED_RESULT: Codec[AgentFeed | None] = opt(obj(AgentFeed))
_INSTALLATIONS_FEED_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("refresh", BOOL),
)
_INSTALLATIONS_FEED_RESULT: Codec[AgentFeed] = obj(AgentFeed)
_INSTALLATIONS_INSTALL_METHODS_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
)
_INSTALLATIONS_INSTALL_METHODS_RESULT: Codec[tuple[InstallMethod, ...]] = list_of(enum_of(InstallMethod))
_INSTALLATIONS_PLAN_INSTALL_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("method", enum_of(InstallMethod)),
)
_INSTALLATIONS_PLAN_INSTALL_RESULT: Codec[SwitchPlan] = SWITCH_PLAN_CODEC
_INSTALLATIONS_PLAN_SWITCH_PARAMS: Params = (
    ("install", obj(AgentInstall)),
    ("version", STR),
)
_INSTALLATIONS_PLAN_SWITCH_RESULT: Codec[SwitchPlan] = SWITCH_PLAN_CODEC
_INSTALLATIONS_PLAN_UNINSTALL_PARAMS: Params = (("install", obj(AgentInstall)),)
_INSTALLATIONS_PLAN_UNINSTALL_RESULT: Codec[SwitchPlan] = SWITCH_PLAN_CODEC
_INSTALLATIONS_SET_FREEZE_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("frozen", BOOL),
)
_INSTALLATIONS_SET_FREEZE_RESULT: Codec[AgentInstalls] = obj(AgentInstalls)
_LAUNCH_LAUNCH_PARAMS: Params = (("request", obj(LaunchRequest)),)
_LAUNCH_LAUNCH_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_LAUNCH_CANCEL_PARAMS: Params = (("id", STR),)
_LAUNCH_CANCEL_RESULT: Codec[bool] = BOOL
_LAUNCH_INSTALL_PARAMS: Params = (
    ("machineId", opt(STR)),
    ("agent", enum_of(AgentKind)),
    ("method", enum_of(InstallMethod)),
)
_LAUNCH_INSTALL_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_LAUNCH_SWITCH_PARAMS: Params = (
    ("install", obj(AgentInstall)),
    ("version", STR),
)
_LAUNCH_SWITCH_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_LAUNCH_UNINSTALL_PARAMS: Params = (("install", obj(AgentInstall)),)
_LAUNCH_UNINSTALL_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_LAUNCH_OPEN_FOLDER_PARAMS: Params = (("folder", STR),)
_LAUNCH_OPEN_FOLDER_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_LAUNCH_OPEN_DATA_FOLDER_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_LAUNCH_AUTOMATIC_TERMINAL_RESULT: Codec[str] = STR
_LAUNCH_APPS_PARAMS: Params = (("fresh", BOOL),)
_LAUNCH_APPS_RESULT: Codec[LaunchAppsSnapshot] = obj(LaunchAppsSnapshot)
_LAUNCH_INSTALL_HELPER_PARAMS: Params = (("appId", STR),)
_LAUNCH_INSTALL_HELPER_RESULT: Codec[HelperInstallOutcome] = obj(HelperInstallOutcome)

_MACHINES_LIST_RESULT: Codec[tuple[Machine, ...]] = list_of(obj(Machine))
_MACHINES_HOST_KEY_PARAMS: Params = (
    ("address", STR),
    ("port", INT),
)
_MACHINES_HOST_KEY_RESULT: Codec[HostKeyOffer] = obj(HostKeyOffer)
_MACHINES_TRUST_HOST_KEY_PARAMS: Params = (
    ("address", STR),
    ("port", INT),
    ("fingerprint", STR),
)
_MACHINES_TRUST_HOST_KEY_RESULT: Codec[HostKeyOffer] = obj(HostKeyOffer)
_MACHINES_PUBLIC_KEYS_RESULT: Codec[tuple[PublicKeyFile, ...]] = list_of(obj(PublicKeyFile))
_MACHINES_CREATE_KEY_RESULT: Codec[PublicKeyFile] = obj(PublicKeyFile)
_MACHINES_PROBE_PARAMS: Params = (("login", obj(SetupLogin)),)
_MACHINES_PROBE_RESULT: Codec[MachineProbe] = obj(MachineProbe)
_MACHINES_SET_UP_PARAMS: Params = (
    ("run", STR),
    ("session", STR),
    ("request", obj(SetupRequest)),
)
_MACHINES_SET_UP_RESULT: Codec[MachineRunOutcome] = obj(MachineRunOutcome)
_MACHINES_UPDATE_PARAMS: Params = (
    ("run", STR),
    ("machineId", STR),
)
_MACHINES_UPDATE_RESULT: Codec[MachineRunOutcome] = obj(MachineRunOutcome)
_MACHINES_CLEAN_PARAMS: Params = (
    ("run", STR),
    ("machineId", opt(STR)),
    ("session", opt(STR)),
    ("data", obj(CleanData)),
)
_MACHINES_CLEAN_RESULT: Codec[MachineRunOutcome] = obj(MachineRunOutcome)
_MACHINES_REMOVE_PARAMS: Params = (("machineId", STR),)
_MACHINES_RENAME_PARAMS: Params = (
    ("machineId", STR),
    ("name", STR),
)
_MACHINES_RENAME_RESULT: Codec[Machine] = obj(Machine)
_MACHINES_CANCEL_PARAMS: Params = (("run", STR),)
_MACHINES_CANCEL_RESULT: Codec[bool] = BOOL
_MACHINES_END_SESSION_PARAMS: Params = (("session", STR),)

_FOLDERS_LIST_RESULT: Codec[tuple[FolderState, ...]] = list_of(obj(FolderState))
_MUTAGEN_RESULT: Codec[MutagenInfo] = obj(MutagenInfo)
_FOLDERS_MAP_PARAMS: Params = (
    ("machineId", STR),
    ("folder", STR),
    ("answers", opt(obj(FolderAnswers))),
)
_FOLDERS_UNMAP_PARAMS: Params = (
    ("machineId", STR),
    ("folder", STR),
    ("deleteCopy", BOOL),
)
_FOLDERS_SET_IGNORES_PARAMS: Params = (
    ("machineId", STR),
    ("folder", STR),
    ("ignores", list_of(STR)),
)
_FOLDERS_RESOLVE_PARAMS: Params = (
    ("machineId", STR),
    ("folder", STR),
    ("resolution", obj(FolderResolution)),
)
_FOLDERS_EXCHANGE_PARAMS: Params = (
    ("machineId", STR),
    ("folder", STR),
)
_FOLDER_STATE_RESULT: Codec[FolderState] = obj(FolderState)


_BROWSERS_LIST_RESULT: Codec[BrowserInventory] = obj(BrowserInventory)
_BROWSERS_OPEN_PARAMS: Params = (("profile", obj(BrowserProfile)),)
_BROWSERS_OPEN_RESULT: Codec[LaunchOutcome] = LAUNCH_OUTCOME_CODEC
_BROWSERS_CREATE_PARAMS: Params = (
    ("browser", enum_of(BrowserKind)),
    ("agent", enum_of(AgentKind)),
    ("accountId", STR),
)
_BROWSERS_CREATE_RESULT: Codec[NewBrowserProfile] = obj(NewBrowserProfile)


class BrowsersApi:
    """The browsers of this computer (IBrowsersApi): Chrome and Edge and their profiles, a profile opened or made."""

    def __init__(self, call: Caller) -> None:
        self._call = call

    async def list(self) -> BrowserInventory:
        """The browsers installed here, each with the profiles of its `Local State` and whether Claude in Chrome is in
        each. Nothing is written."""
        return await self._call(BROWSERS_LIST, None, _BROWSERS_LIST_RESULT)

    async def open(self, profile: BrowserProfile) -> LaunchOutcome:
        """The browser started on a profile; `failed` when it is not installed or did not start."""
        return await self._call(BROWSERS_OPEN, encode_params(_BROWSERS_OPEN_PARAMS, profile), _BROWSERS_OPEN_RESULT)

    async def create(self, browser: BrowserKind, agent: AgentKind, account_id: str) -> NewBrowserProfile:
        """A new profile for a subscription: the browser started on a new folder (for Claude with the extension's store
        page open). The client then drafts it as the subscription's profile."""
        return await self._call(
            BROWSERS_CREATE,
            encode_params(_BROWSERS_CREATE_PARAMS, browser, agent, account_id),
            _BROWSERS_CREATE_RESULT,
        )


class FoldersApi:
    """Folder mappings (IFoldersApi): a local folder and its copy on a server, the files kept in step by Mutagen and
    the history by git; each mapping's state comes as folders.changed."""

    def __init__(self, call: Caller) -> None:
        self._call = call

    async def list(self) -> tuple[FolderState, ...]:
        """Every mapping, by machine, then local folder."""
        return await self._call(FOLDERS_LIST, None, _FOLDERS_LIST_RESULT)

    async def mutagen(self) -> MutagenInfo:
        """Mutagen as this computer has it: its version, whether it is downloaded, its daemon and the daemon's
        sessions. Nothing is started for the answer."""
        return await self._call(FOLDERS_MUTAGEN, None, _MUTAGEN_RESULT)

    async def map(self, machine_id: str, folder: str, answers: FolderAnswers | None = None) -> FolderMapOutcome:
        """Without `answers`: the review of a new mapping (or the mapping, when there is one). With them: the mapping
        stored and its first pass started in the background."""
        return await self._call(
            FOLDERS_MAP, encode_params(_FOLDERS_MAP_PARAMS, machine_id, folder, answers), FOLDER_MAP_OUTCOME_CODEC
        )

    async def unmap(self, machine_id: str, folder: str, delete_copy: bool) -> None:
        """Ends a mapping; the copy on the server is deleted with `delete_copy`, else kept. The local folder stays."""
        return await self._call(
            FOLDERS_UNMAP, encode_params(_FOLDERS_UNMAP_PARAMS, machine_id, folder, delete_copy), NONE
        )

    async def set_ignores(self, machine_id: str, folder: str, ignores: tuple[str, ...]) -> FolderState:
        """The mapping's own patterns replaced; the synchronization takes them up."""
        return await self._call(
            FOLDERS_SET_IGNORES,
            encode_params(_FOLDERS_SET_IGNORES_PARAMS, machine_id, folder, ignores),
            _FOLDER_STATE_RESULT,
        )

    async def resolve(self, machine_id: str, folder: str, resolution: FolderResolution) -> FolderState:
        """One conflict or diverged ref resolved: one side kept, the other's version moved aside."""
        return await self._call(
            FOLDERS_RESOLVE,
            encode_params(_FOLDERS_RESOLVE_PARAMS, machine_id, folder, resolution),
            _FOLDER_STATE_RESULT,
        )

    async def exchange(self, machine_id: str, folder: str) -> FolderState:
        """The files flushed and the history exchanged now, rather than at the next round."""
        return await self._call(
            FOLDERS_EXCHANGE, encode_params(_FOLDERS_EXCHANGE_PARAMS, machine_id, folder), _FOLDER_STATE_RESULT
        )


class MachinesApi:
    def __init__(self, call: Caller) -> None:
        self._call = call

    async def list(self) -> tuple[Machine, ...]:
        """This computer first, then the servers the settings store."""
        return await self._call(MACHINES_LIST, None, _MACHINES_LIST_RESULT)

    async def host_key(self, address: str, port: int) -> HostKeyOffer:
        """The server's host key as it presents it now, for the user to confirm; nothing is trusted."""
        return await self._call(
            MACHINES_HOST_KEY, encode_params(_MACHINES_HOST_KEY_PARAMS, address, port), _MACHINES_HOST_KEY_RESULT
        )

    async def trust_host_key(self, address: str, port: int, fingerprint: str) -> HostKeyOffer:
        """The key trusted when the server still presents the one of `fingerprint`."""
        return await self._call(
            MACHINES_TRUST_HOST_KEY,
            encode_params(_MACHINES_TRUST_HOST_KEY_PARAMS, address, port, fingerprint),
            _MACHINES_TRUST_HOST_KEY_RESULT,
        )

    async def public_keys(self) -> tuple[PublicKeyFile, ...]:
        """The user's public keys (~/.ssh/*.pub), one of which the service user gets."""
        return await self._call(MACHINES_PUBLIC_KEYS, None, _MACHINES_PUBLIC_KEYS_RESULT)

    async def create_key(self) -> PublicKeyFile:
        """A new ed25519 key pair in ~/.ssh, under a name no file has."""
        return await self._call(MACHINES_CREATE_KEY, None, _MACHINES_CREATE_KEY_RESULT)

    async def probe(self, login: SetupLogin) -> MachineProbe:
        """What the setup login finds on the server, and a setup session when it reaches root."""
        return await self._call(MACHINES_PROBE, encode_params(_MACHINES_PROBE_PARAMS, login), _MACHINES_PROBE_RESULT)

    async def set_up(self, run: str, session: str, request: SetupRequest) -> MachineRunOutcome:
        """Sets the server of `session` up; the session ends with it, whatever the result. `run` is the client's id of
        the run: its progress carries it, `cancel` names it."""
        return await self._call(
            MACHINES_SET_UP, encode_params(_MACHINES_SET_UP_PARAMS, run, session, request), _MACHINES_SET_UP_RESULT
        )

    async def update(self, run: str, machine_id: str) -> MachineRunOutcome:
        """Updates a stored server to this tray's build with the key alone."""
        return await self._call(
            MACHINES_UPDATE, encode_params(_MACHINES_UPDATE_PARAMS, run, machine_id), _MACHINES_UPDATE_RESULT
        )

    async def clean(self, run: str, machine_id: str | None, session: str | None, data: CleanData) -> MachineRunOutcome:
        """Cleans a server: a stored one through its root helper with the key (`machine_id`), or through a setup
        session's login (`session`); the machine is forgotten here afterwards."""
        return await self._call(
            MACHINES_CLEAN,
            encode_params(_MACHINES_CLEAN_PARAMS, run, machine_id, session, data),
            _MACHINES_CLEAN_RESULT,
        )

    async def remove(self, machine_id: str) -> None:
        """Forgets a stored server here; nothing on the server changes."""
        return await self._call(MACHINES_REMOVE, encode_params(_MACHINES_REMOVE_PARAMS, machine_id), NONE)

    async def rename(self, machine_id: str, name: str) -> Machine:
        """A stored server's name changed here (trimmed, 1 to 40, one line); its id, link and server stay as they
        are. The machine as stored now; machines.changed follows."""
        return await self._call(
            MACHINES_RENAME, encode_params(_MACHINES_RENAME_PARAMS, machine_id, name), _MACHINES_RENAME_RESULT
        )

    async def cancel(self, run: str) -> bool:
        """Cancels a run; False when none of that id runs."""
        return await self._call(MACHINES_CANCEL, encode_params(_MACHINES_CANCEL_PARAMS, run), _MACHINES_CANCEL_RESULT)

    async def end_session(self, session: str) -> None:
        """Ends a setup session: its password is forgotten."""
        return await self._call(MACHINES_END_SESSION, encode_params(_MACHINES_END_SESSION_PARAMS, session), NONE)


class SessionsApi:
    def __init__(self, call: Caller) -> None:
        self._call = call

    async def scan(self, query: SessionsQuery) -> SessionsSnapshot:
        return await self._call(SESSIONS_SCAN, encode_params(_SESSIONS_SCAN_PARAMS, query), _SESSIONS_SCAN_RESULT)

    async def history(self, exclude_ids: tuple[str, ...], max: int) -> tuple[RecentSession, ...]:
        return await self._call(
            SESSIONS_HISTORY, encode_params(_SESSIONS_HISTORY_PARAMS, exclude_ids, max), _SESSIONS_HISTORY_RESULT
        )

    async def recent_folders(self, max: int) -> tuple[str, ...]:
        return await self._call(
            SESSIONS_RECENT_FOLDERS,
            encode_params(_SESSIONS_RECENT_FOLDERS_PARAMS, max),
            _SESSIONS_RECENT_FOLDERS_RESULT,
        )

    async def focus(self, machine_id: str | None, pid: int) -> SessionFocusOutcome:
        return await self._call(
            SESSIONS_FOCUS, encode_params(_SESSIONS_FOCUS_PARAMS, machine_id, pid), _SESSIONS_FOCUS_RESULT
        )

    async def stop(self, stop: SessionStop) -> SessionStopOutcome:
        return await self._call(SESSIONS_STOP, encode_params(_SESSIONS_STOP_PARAMS, stop), _SESSIONS_STOP_RESULT)

    async def attach(self, machine_id: str | None, pid: int) -> LaunchOutcome:
        """A terminal here (the subscription's launch method) that attaches again to the server's session whose process
        is `pid` on `machine_id`: one in the tray's tmux that no terminal shows (ActiveSession.detached). Started with a
        launch id, then launch.settled as for a launch."""
        return await self._call(
            SESSIONS_ATTACH, encode_params(_SESSIONS_ATTACH_PARAMS, machine_id, pid), _SESSIONS_ATTACH_RESULT
        )


class SubscriptionsApi:
    def __init__(self, call: Caller) -> None:
        self._call = call

    async def rename(self, machine_id: str | None, id: str, name: str) -> AccountsChange:
        return await self._call(
            SUBSCRIPTIONS_RENAME,
            encode_params(_SUBSCRIPTIONS_RENAME_PARAMS, machine_id, id, name),
            _SUBSCRIPTIONS_RENAME_RESULT,
        )

    async def set_default(self, machine_id: str | None, id: str) -> AccountsChange:
        return await self._call(
            SUBSCRIPTIONS_SET_DEFAULT,
            encode_params(_SUBSCRIPTIONS_SET_DEFAULT_PARAMS, machine_id, id),
            _SUBSCRIPTIONS_SET_DEFAULT_RESULT,
        )

    async def remove(self, machine_id: str | None, id: str) -> AccountsChange:
        return await self._call(
            SUBSCRIPTIONS_REMOVE,
            encode_params(_SUBSCRIPTIONS_REMOVE_PARAMS, machine_id, id),
            _SUBSCRIPTIONS_REMOVE_RESULT,
        )

    async def delete_folder(self, machine_id: str | None, agent: AgentKind, id: str) -> None:
        return await self._call(
            SUBSCRIPTIONS_DELETE_FOLDER, encode_params(_SUBSCRIPTIONS_DELETE_FOLDER_PARAMS, machine_id, agent, id), NONE
        )

    async def seed_choices(
        self, machine_id: str | None, agent: AgentKind, shared_toolkit: bool = True
    ) -> tuple[SeedItem, ...]:
        """`shared_toolkit`: the new subscription is to be connected to the shared toolkit, which then brings its
        kinds instead of the copy."""
        return await self._call(
            SUBSCRIPTIONS_SEED_CHOICES,
            encode_params(_SUBSCRIPTIONS_SEED_CHOICES_PARAMS, machine_id, agent, shared_toolkit),
            _SUBSCRIPTIONS_SEED_CHOICES_RESULT,
        )

    async def add_with_folder(
        self,
        machine_id: str | None,
        agent: AgentKind,
        name: str,
        items: tuple[SeedItem, ...],
        shared_memory: bool = True,
        shared_toolkit: bool = True,
    ) -> AccountsChange:
        """`shared_memory`: Connect to common memory; `shared_toolkit`: Connect to shared toolkit."""
        return await self._call(
            SUBSCRIPTIONS_ADD_WITH_FOLDER,
            encode_params(
                _SUBSCRIPTIONS_ADD_WITH_FOLDER_PARAMS, machine_id, agent, name, items, shared_memory, shared_toolkit
            ),
            _SUBSCRIPTIONS_ADD_WITH_FOLDER_RESULT,
        )

    async def set_shared_memory(self, machine_id: str | None, id: str, connected: bool) -> AccountsChange:
        """A subscription's Connect to common memory."""
        return await self._call(
            SUBSCRIPTIONS_SET_SHARED_MEMORY,
            encode_params(_SUBSCRIPTIONS_SET_SHARED_MEMORY_PARAMS, machine_id, id, connected),
            _SUBSCRIPTIONS_SET_MASTER_RESULT,
        )

    async def set_shared_toolkit(
        self, machine_id: str | None, id: str, connected: bool, choices: Mapping[str, str] | None = None
    ) -> AccountsChange:
        """A subscription's box on the Toolkit page; connected while the toolkit is on, its folder joins as a merge
        with the choices made for its conflicts."""
        return await self._call(
            SUBSCRIPTIONS_SET_SHARED_TOOLKIT,
            encode_params(_SUBSCRIPTIONS_SET_SHARED_TOOLKIT_PARAMS, machine_id, id, connected, choices),
            _SUBSCRIPTIONS_SET_MASTER_RESULT,
        )

    async def set_master(self, machine_id: str | None, id: str) -> AccountsChange:
        return await self._call(
            SUBSCRIPTIONS_SET_MASTER,
            encode_params(_SUBSCRIPTIONS_SET_MASTER_PARAMS, machine_id, id),
            _SUBSCRIPTIONS_SET_MASTER_RESULT,
        )

    async def sync_preview(
        self, machine_id: str | None, id: str, direction: SyncDirection, items: tuple[SeedItem, ...] | None = None
    ) -> SyncReport:
        """What a sync with the master would change; `items` None = all the agent's items (the result lists them)."""
        return await self._call(
            SUBSCRIPTIONS_SYNC_PREVIEW,
            encode_params(_SUBSCRIPTIONS_SYNC_PARAMS, machine_id, id, direction, items),
            _SUBSCRIPTIONS_SYNC_RESULT,
        )

    async def sync(
        self, machine_id: str | None, id: str, direction: SyncDirection, items: tuple[SeedItem, ...] | None = None
    ) -> SyncReport:
        """Mirrors the items between the subscription and its master, files replaced or removed backed up first."""
        return await self._call(
            SUBSCRIPTIONS_SYNC,
            encode_params(_SUBSCRIPTIONS_SYNC_PARAMS, machine_id, id, direction, items),
            _SUBSCRIPTIONS_SYNC_RESULT,
        )


class MemoryApi:
    """The shared memory (IMemoryApi): one store on this computer for every connected subscription and agent; its
    state comes as memory.changed."""

    def __init__(self, call: Caller) -> None:
        self._call = call

    async def info(self) -> MemoryInfo:
        """The store as it stands, with its data folder's size. Nothing is started for the answer."""
        return await self._call(MEMORY_INFO, None, _MEMORY_INFO_RESULT)

    async def set_enabled(self, enabled: bool) -> MemoryInfo:
        """Saves the setting, then starts or stops the store; the rest follows as memory.changed."""
        return await self._call(
            MEMORY_SET_ENABLED, encode_params(_MEMORY_SET_ENABLED_PARAMS, enabled), _MEMORY_INFO_RESULT
        )

    async def clear(self) -> MemoryInfo:
        """Removes everything the store holds (pages, sessions, observations, the servers' keys) and the record of
        what was imported; the store is stopped for it and started again when enabled."""
        return await self._call(MEMORY_CLEAR, None, _MEMORY_INFO_RESULT)

    async def import_preview(self) -> tuple[MemoryImportGroup, ...]:
        """What the agents' own memory here holds, by project and type; needs the running store."""
        return await self._call(MEMORY_IMPORT_PREVIEW, None, _MEMORY_IMPORT_PREVIEW_RESULT)

    async def import_notes(self, choices: tuple[MemoryImportChoice, ...]) -> MemoryImportResult:
        """Writes the notes of the chosen groups into the store."""
        return await self._call(MEMORY_IMPORT, encode_params(_MEMORY_IMPORT_PARAMS, choices), _MEMORY_IMPORT_RESULT)

    async def pages(self, query: str | None) -> tuple[MemoryPageInfo, ...]:
        """The pages of every project, the last changed first; with `query` those that have every word of it."""
        return await self._call(MEMORY_PAGES, encode_params(_MEMORY_PAGES_PARAMS, query), _MEMORY_PAGES_RESULT)

    async def page(self, workspace: str, project: str, path: str) -> MemoryPageText:
        """A page's text and versions; refused when the page is there no more."""
        params = encode_params(_MEMORY_PAGE_PARAMS, workspace, project, path)
        return await self._call(MEMORY_PAGE, params, _MEMORY_PAGE_RESULT)

    async def page_diff(self, workspace: str, project: str, path: str, version_id: str) -> tuple[MemoryDiffLine, ...]:
        """What a version changed against the one before it; empty for the first."""
        params = encode_params(_MEMORY_PAGE_DIFF_PARAMS, workspace, project, path, version_id)
        return await self._call(MEMORY_PAGE_DIFF, params, _MEMORY_PAGE_DIFF_RESULT)

    async def save_page(self, workspace: str, project: str, path: str, version_id: str, body: str) -> MemorySaveOutcome:
        """A page's edited text over the version it was made from; a page changed since is left as it is."""
        params = encode_params(_MEMORY_SAVE_PAGE_PARAMS, workspace, project, path, version_id, body)
        return await self._call(MEMORY_SAVE_PAGE, params, _MEMORY_SAVE_PAGE_RESULT)


class ToolkitApi:
    """The shared toolkit (IToolkitApi): one set of skills, rules, subagents and MCP servers kept in step across
    the connected subscriptions; its state comes as toolkit.changed."""

    def __init__(self, call: Caller) -> None:
        self._call = call

    async def info(self) -> ToolkitInfo:
        """The toolkit as the last pass left it."""
        return await self._call(TOOLKIT_INFO, None, _TOOLKIT_INFO_RESULT)

    async def merge_preview(
        self, machine_id: str | None = None, joining: str | None = None, choices: Mapping[str, str] | None = None
    ) -> ToolkitPreviewInfo:
        """What a merge would do, nothing written: the first one (no `joining`), or a subscription joining the
        enabled toolkit; with `choices`, the changes after them."""
        return await self._call(
            TOOLKIT_MERGE_PREVIEW,
            encode_params(_TOOLKIT_PREVIEW_PARAMS, machine_id, joining, choices),
            _TOOLKIT_PREVIEW_RESULT,
        )

    async def enable(self, choices: Mapping[str, str]) -> ToolkitMergeResult:
        """The first merge with a variant for each conflict, then the setting; refused (`done` False, nothing
        written) while a conflict has no choice."""
        return await self._call(TOOLKIT_ENABLE, encode_params(_TOOLKIT_CHOICES_PARAMS, choices), _TOOLKIT_ENABLE_RESULT)

    async def disable(self) -> ToolkitInfo:
        """The setting off; every folder keeps what it holds."""
        return await self._call(TOOLKIT_DISABLE, None, _TOOLKIT_INFO_RESULT)

    async def resolve(self, choices: Mapping[str, str]) -> ToolkitInfo:
        """The open conflicts settled with the chosen variants."""
        return await self._call(TOOLKIT_RESOLVE, encode_params(_TOOLKIT_CHOICES_PARAMS, choices), _TOOLKIT_INFO_RESULT)

    async def history(self, before: str | None, limit: int, key: str | None = None) -> ToolkitHistoryPageInfo:
        """A page of the history (docs/toolkit-history/PLAN.md), the newest change first: the changes older than
        `before`, only those of `key` (`kind/name`) when it is given."""
        return await self._call(
            TOOLKIT_HISTORY, encode_params(_TOOLKIT_HISTORY_PARAMS, before, limit, key), _TOOLKIT_HISTORY_RESULT
        )

    async def change(self, id: str) -> ToolkitChangeInfo:
        """One change with the diff of each entry."""
        return await self._call(TOOLKIT_CHANGE, encode_params(_TOOLKIT_RECORD_PARAMS, id), _TOOLKIT_CHANGE_RESULT)

    async def restore(self, id: str, key: str) -> ToolkitInfo:
        """The entry's value after the change back into every connected folder."""
        return await self._call(TOOLKIT_RESTORE, encode_params(_TOOLKIT_RESTORE_PARAMS, id, key), _TOOLKIT_INFO_RESULT)

    async def undo(self, id: str) -> ToolkitUndoResult:
        """The values before the change back where nothing changed them since."""
        return await self._call(TOOLKIT_UNDO, encode_params(_TOOLKIT_RECORD_PARAMS, id), _TOOLKIT_UNDO_RESULT)

    async def clear_history(self) -> ToolkitInfo:
        """Every record forgotten; the history starts again from the present set."""
        return await self._call(TOOLKIT_CLEAR_HISTORY, None, _TOOLKIT_INFO_RESULT)


class SettingsApi:
    def __init__(self, call: Caller) -> None:
        self._call = call

    async def apply(self, draft: SettingsDraft) -> None:
        return await self._call(SETTINGS_APPLY, encode_params(_SETTINGS_APPLY_PARAMS, draft), NONE)

    async def set_language(self, language: Language) -> None:
        return await self._call(SETTINGS_SET_LANGUAGE, encode_params(_SETTINGS_SET_LANGUAGE_PARAMS, language), NONE)

    async def set_terminal(self, terminal: TerminalTarget) -> None:
        return await self._call(SETTINGS_SET_TERMINAL, encode_params(_SETTINGS_SET_TERMINAL_PARAMS, terminal), NONE)

    async def set_hotkey(self, action: HotkeyAction, hotkey: Hotkey | None) -> None:
        return await self._call(SETTINGS_SET_HOTKEY, encode_params(_SETTINGS_SET_HOTKEY_PARAMS, action, hotkey), NONE)

    async def set_tile_look(self, machine_id: str | None, id: str, look: TileLook) -> None:
        return await self._call(
            SETTINGS_SET_TILE_LOOK, encode_params(_SETTINGS_SET_TILE_LOOK_PARAMS, machine_id, id, look), NONE
        )

    async def show_all_tiles(self) -> None:
        return await self._call(SETTINGS_SHOW_ALL_TILES, None, NONE)

    async def set_subscription_view(self, view: TileMode) -> None:
        return await self._call(
            SETTINGS_SET_SUBSCRIPTION_VIEW, encode_params(_SETTINGS_SET_SUBSCRIPTION_VIEW_PARAMS, view), NONE
        )

    async def pin_folder(self, folder: str | None) -> None:
        return await self._call(SETTINGS_PIN_FOLDER, encode_params(_SETTINGS_PIN_FOLDER_PARAMS, folder), NONE)

    async def set_default_agent(self, agent: AgentKind) -> None:
        return await self._call(
            SETTINGS_SET_DEFAULT_AGENT, encode_params(_SETTINGS_SET_DEFAULT_AGENT_PARAMS, agent), NONE
        )

    async def set_history_folders(self, folders: HistoryFolders) -> None:
        return await self._call(
            SETTINGS_SET_HISTORY_FOLDERS, encode_params(_SETTINGS_SET_HISTORY_FOLDERS_PARAMS, folders), NONE
        )

    async def set_hidden_folders(self, folders: tuple[str, ...]) -> None:
        """The folders left out of "New agent in" as a whole, saved at once (the card's folder menu hides one)."""
        return await self._call(
            SETTINGS_SET_HIDDEN_FOLDERS, encode_params(_SETTINGS_SET_HIDDEN_FOLDERS_PARAMS, folders), NONE
        )

    async def toggle_pinned_session(self, session: RecentSession) -> None:
        return await self._call(
            SETTINGS_TOGGLE_PINNED_SESSION, encode_params(_SETTINGS_TOGGLE_PINNED_SESSION_PARAMS, session), NONE
        )

    async def set_subscription_config(
        self, machine_id: str | None, agent: AgentKind, account_id: str, choice: str | None
    ) -> None:
        return await self._call(
            SETTINGS_SET_SUBSCRIPTION_CONFIG,
            encode_params(_SETTINGS_SET_SUBSCRIPTION_CONFIG_PARAMS, machine_id, agent, account_id, choice),
            NONE,
        )

    async def set_version_pref(self, machine_id: str | None, agent: AgentKind, pref: AgentVersionPref) -> None:
        return await self._call(
            SETTINGS_SET_VERSION_PREF, encode_params(_SETTINGS_SET_VERSION_PREF_PARAMS, machine_id, agent, pref), NONE
        )

    async def set_subscription_launch(
        self, machine_id: str | None, agent: AgentKind, account_id: str, app_id: str | None
    ) -> None:
        return await self._call(
            SETTINGS_SET_SUBSCRIPTION_LAUNCH,
            encode_params(_SETTINGS_SET_SUBSCRIPTION_LAUNCH_PARAMS, machine_id, agent, account_id, app_id),
            NONE,
        )

    async def agent_token(self, token_id: str) -> AgentTokenText:
        """The text of a saved token for the tray's MCP server, which the user copies; the state never carries it."""
        return await self._call(
            SETTINGS_AGENT_TOKEN, encode_params(_SETTINGS_AGENT_TOKEN_PARAMS, token_id), _SETTINGS_AGENT_TOKEN_RESULT
        )


class InstallationsApi:
    def __init__(self, call: Caller) -> None:
        self._call = call

    async def snapshot(self, machine_id: str | None) -> VersionsSnapshot:
        return await self._call(
            INSTALLATIONS_SNAPSHOT,
            encode_params(_INSTALLATIONS_SNAPSHOT_PARAMS, machine_id),
            _INSTALLATIONS_SNAPSHOT_RESULT,
        )

    async def scan(self, machine_id: str | None, agent: AgentKind) -> AgentInstalls:
        return await self._call(
            INSTALLATIONS_SCAN, encode_params(_INSTALLATIONS_SCAN_PARAMS, machine_id, agent), _INSTALLATIONS_SCAN_RESULT
        )

    async def cached_feed(self, agent: AgentKind, machine_id: str | None = None) -> AgentFeed | None:
        """The version list as last downloaded by the machine's backend (None = this computer's: not sent)."""
        return await self._call(
            INSTALLATIONS_CACHED_FEED,
            encode_params(_INSTALLATIONS_CACHED_FEED_PARAMS, machine_id, agent),
            _INSTALLATIONS_CACHED_FEED_RESULT,
        )

    async def feed(self, agent: AgentKind, refresh: bool, machine_id: str | None = None) -> AgentFeed:
        """The version list the machine's backend downloads (None = this computer's: not sent)."""
        return await self._call(
            INSTALLATIONS_FEED,
            encode_params(_INSTALLATIONS_FEED_PARAMS, machine_id, agent, refresh),
            _INSTALLATIONS_FEED_RESULT,
        )

    async def install_methods(self, machine_id: str | None, agent: AgentKind) -> tuple[InstallMethod, ...]:
        return await self._call(
            INSTALLATIONS_INSTALL_METHODS,
            encode_params(_INSTALLATIONS_INSTALL_METHODS_PARAMS, machine_id, agent),
            _INSTALLATIONS_INSTALL_METHODS_RESULT,
        )

    async def plan_install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> SwitchPlan:
        return await self._call(
            INSTALLATIONS_PLAN_INSTALL,
            encode_params(_INSTALLATIONS_PLAN_INSTALL_PARAMS, machine_id, agent, method),
            _INSTALLATIONS_PLAN_INSTALL_RESULT,
        )

    async def plan_switch(self, install: AgentInstall, version: str) -> SwitchPlan:
        return await self._call(
            INSTALLATIONS_PLAN_SWITCH,
            encode_params(_INSTALLATIONS_PLAN_SWITCH_PARAMS, install, version),
            _INSTALLATIONS_PLAN_SWITCH_RESULT,
        )

    async def plan_uninstall(self, install: AgentInstall) -> SwitchPlan:
        return await self._call(
            INSTALLATIONS_PLAN_UNINSTALL,
            encode_params(_INSTALLATIONS_PLAN_UNINSTALL_PARAMS, install),
            _INSTALLATIONS_PLAN_UNINSTALL_RESULT,
        )

    async def set_freeze(self, machine_id: str | None, agent: AgentKind, frozen: bool) -> AgentInstalls:
        return await self._call(
            INSTALLATIONS_SET_FREEZE,
            encode_params(_INSTALLATIONS_SET_FREEZE_PARAMS, machine_id, agent, frozen),
            _INSTALLATIONS_SET_FREEZE_RESULT,
        )


class LaunchApi:
    def __init__(self, call: Caller) -> None:
        self._call = call

    async def launch(self, request: LaunchRequest) -> LaunchOutcome:
        return await self._call(LAUNCH_LAUNCH, encode_params(_LAUNCH_LAUNCH_PARAMS, request), _LAUNCH_LAUNCH_RESULT)

    async def cancel(self, launch_or_call: str) -> bool:
        """Gives a launch up: a waiting call by its request's call_id, or a launch whose agent has not opened by its id."""
        return await self._call(
            LAUNCH_CANCEL, encode_params(_LAUNCH_CANCEL_PARAMS, launch_or_call), _LAUNCH_CANCEL_RESULT
        )

    async def install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> LaunchOutcome:
        return await self._call(
            LAUNCH_INSTALL, encode_params(_LAUNCH_INSTALL_PARAMS, machine_id, agent, method), _LAUNCH_INSTALL_RESULT
        )

    async def switch(self, install: AgentInstall, version: str) -> LaunchOutcome:
        return await self._call(
            LAUNCH_SWITCH, encode_params(_LAUNCH_SWITCH_PARAMS, install, version), _LAUNCH_SWITCH_RESULT
        )

    async def uninstall(self, install: AgentInstall) -> LaunchOutcome:
        return await self._call(
            LAUNCH_UNINSTALL, encode_params(_LAUNCH_UNINSTALL_PARAMS, install), _LAUNCH_UNINSTALL_RESULT
        )

    async def open_folder(self, folder: str) -> LaunchOutcome:
        return await self._call(
            LAUNCH_OPEN_FOLDER, encode_params(_LAUNCH_OPEN_FOLDER_PARAMS, folder), _LAUNCH_OPEN_FOLDER_RESULT
        )

    async def open_data_folder(self) -> LaunchOutcome:
        return await self._call(LAUNCH_OPEN_DATA_FOLDER, None, _LAUNCH_OPEN_DATA_FOLDER_RESULT)

    async def automatic_terminal(self) -> str:
        return await self._call(LAUNCH_AUTOMATIC_TERMINAL, None, _LAUNCH_AUTOMATIC_TERMINAL_RESULT)

    async def apps(self, fresh: bool) -> LaunchAppsSnapshot:
        return await self._call(LAUNCH_APPS, encode_params(_LAUNCH_APPS_PARAMS, fresh), _LAUNCH_APPS_RESULT)

    async def install_helper(self, app_id: str) -> HelperInstallOutcome:
        return await self._call(
            LAUNCH_INSTALL_HELPER, encode_params(_LAUNCH_INSTALL_HELPER_PARAMS, app_id), _LAUNCH_INSTALL_HELPER_RESULT
        )
