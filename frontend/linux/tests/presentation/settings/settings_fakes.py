"""SettingsActions in memory, the backend's state and the card's tiles, for the settings' view model tests.

Every coroutine of the fake takes a turn of the loop before it answers, as a call to the backend does; a test lets the
answers arrive with `settle()`.
"""

from __future__ import annotations

import asyncio
import dataclasses
from collections.abc import Callable, Coroutine, Mapping, Sequence
from dataclasses import dataclass, field
from datetime import UTC, datetime
from types import CoroutineType
from typing import Any

from agents_toolkit.domain import config as config_rules
from agents_toolkit.domain import installations
from agents_toolkit.domain.hotkeys import KeyChord
from agents_toolkit.events import Event
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings.page_ids import TerminalSetting
from agents_toolkit.presentation.settings.view_model import SettingsViewModel
from agents_toolkit.presentation.shell.agent_actions_master import SyncAnswer
from agents_toolkit.presentation.texts import texts_for
from agents_toolkit.protocol.models import (
    Account,
    AccountsState,
    AgentFeed,
    AgentInstall,
    AgentKind,
    AppConfig,
    BackendInfo,
    BrowserInventory,
    BrowserKind,
    BrowserProfile,
    BrowserProfileInfo,
    CleanData,
    FolderResolution,
    FolderState,
    HelperInstallOutcome,
    HostKeyOffer,
    InstalledBrowser,
    InstallMethod,
    Language,
    LaunchAppsSnapshot,
    LaunchHelperState,
    Machine,
    MachineProbe,
    MachineProgress,
    MachineRunOutcome,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    MemoryState,
    PublicKeyFile,
    SeedItem,
    ServerScan,
    ServerSettings,
    SessionsSnapshot,
    SettingsDraft,
    SetupLogin,
    SetupRequest,
    SwitchBlock,
    SwitchPlan,
    SwitchPlanUnsupported,
    SyncDirection,
    SyncReport,
    ToolkitChangeInfo,
    ToolkitHistoryPageInfo,
    ToolkitInfo,
    ToolkitMergeResult,
    ToolkitPreviewInfo,
    ToolkitUndoResult,
    VersionChoices,
    VersionsSnapshot,
)
from agents_toolkit.protocol.rpc import BackendError, BackendErrorCode

HOME = "/home/user"
DATA_DIR = "/home/user/.local/share/AgentsToolkit"
NOW = datetime(2026, 11, 17, 12, 0, tzinfo=UTC)


async def settle() -> None:
    """Lets every pending answer of the fake arrive (and what it starts in turn)."""
    for _ in range(20):
        await asyncio.sleep(0)


def run(scenario: Callable[[], Coroutine[Any, Any, None]]) -> None:
    """Runs an async test body on a fresh loop."""
    asyncio.run(scenario())


ACCOUNTS = AccountsState(
    accounts=(), default_account_id="main", default_codex_account_id="codex", default_antigravity_account_id=""
)
INFO = BackendInfo(data_dir=DATA_DIR, saves_changes=True)
UNKNOWN_PLAN = SwitchPlanUnsupported(reason=SwitchBlock.UNKNOWN_INSTALL)
CHROME = BrowserKind.CHROME
FOUND_BROWSERS = BrowserInventory(
    browsers=(
        InstalledBrowser(
            browser=CHROME,
            profiles=(
                BrowserProfileInfo(folder="Default", name="Personal", has_claude_extension=False),
                BrowserProfileInfo(folder="Profile 2", name="Work", has_claude_extension=True),
            ),
        ),
    )
)


@dataclass(frozen=True, slots=True)
class State:
    """The backend's published state as the settings read it (card.settings_port.PublishedState)."""

    config: AppConfig
    accounts: AccountsState = ACCOUNTS
    info: BackendInfo = INFO
    servers: tuple[ServerSettings, ...] = ()


def saved_config(**changes: object) -> AppConfig:
    return dataclasses.replace(config_rules.defaults(HOME), **changes)


def tile(
    account_id: str,
    name: str,
    agent: AgentKind = AgentKind.CLAUDE,
    *,
    is_default: bool = False,
    can_remove: bool = True,
    plan_name: str = "",
    machine_id: str | None = None,
    machine_name: str = "",
    has_folder: bool = False,
    is_master: bool = False,
) -> AccountRow:
    """A subscription's tile; a main one (`can_remove` False) or one with a folder can be the master."""
    return AccountRow(
        id=account_id,
        name=name,
        plan=plan_name,
        is_default=is_default,
        can_remove=can_remove,
        limits=(),
        no_data_text=None,
        updated_text="",
        agent=agent,
        plan_name=plan_name,
        machine_id=machine_id,
        machine_name=machine_name,
        has_folder=has_folder,
        is_master=is_master,
    )


MAIN = tile("main", "Main", is_default=True, can_remove=False, plan_name="Max 5x", is_master=True)
WORK = tile("work", "Work", plan_name="Pro")
CODEX = tile("codex", "Main", AgentKind.CODEX, can_remove=False, plan_name="Plus")


def _unknown_plan(_install: AgentInstall, _version: str) -> SwitchPlan:
    return UNKNOWN_PLAN


def _memory_switched(enabled: bool) -> MemoryInfo | None:
    """The store right after its switch: its build on the way when enabled, off otherwise."""
    return MemoryInfo(version="3.7.5", enabled=enabled, state=MemoryState.DOWNLOADING if enabled else MemoryState.OFF)


def _no_previews() -> list[ToolkitPreviewInfo]:
    return []


@dataclass
class FakeSettingsActions:
    """Records what the settings ask and answers with the values set on it."""

    calls: list[tuple[str, tuple[object, ...]]] = field(default_factory=list[tuple[str, tuple[object, ...]]])
    applied: list[SettingsDraft] = field(default_factory=list[SettingsDraft])
    apply_saves: bool = True
    """What a save of the draft answers: False is a refusal the shell has told."""
    folder: str | None = None
    rename_error: str | None = None
    add_error: str | None = None
    seeds: tuple[SeedItem, ...] = ()
    copies: bool = True
    """What copy_token answers."""
    terminal: str = "kitty"
    snapshot: VersionsSnapshot = installations.EMPTY_SNAPSHOT
    feeds: dict[AgentKind, AgentFeed] = field(default_factory=dict[AgentKind, AgentFeed])
    feed_error: str | None = None
    switch_plan: Callable[[AgentInstall, str], SwitchPlan] = _unknown_plan
    methods: dict[AgentKind, tuple[InstallMethod, ...]] = field(
        default_factory=dict[AgentKind, tuple[InstallMethod, ...]]
    )
    install_plan: SwitchPlan = UNKNOWN_PLAN
    uninstall_plan: SwitchPlan = UNKNOWN_PLAN
    scans: int = 0
    apps: LaunchAppsSnapshot = field(default_factory=lambda: LaunchAppsSnapshot(apps=(), system_id="linux-terminal"))
    helper_outcome: HelperInstallOutcome = field(
        default_factory=lambda: HelperInstallOutcome(state=LaunchHelperState.INSTALLED, restart_needed=True)
    )
    browsers: BrowserInventory = FOUND_BROWSERS
    new_profile: BrowserProfile | None = field(
        default_factory=lambda: BrowserProfile(browser=CHROME, folder="AgentsToolkit-work")
    )
    master: str = "Main"
    master_error: str | None = None
    sync_report: SyncReport | None = None
    sync_error: str | None = None
    memory_error: str | None = None
    """What set_shared_memory answers."""
    toolkit: ToolkitInfo = field(default_factory=ToolkitInfo)
    """What toolkit_info answers; its `enabled` is the Add window's toolkit_enabled."""
    previews: list[ToolkitPreviewInfo] = field(default_factory=_no_previews)
    """What toolkit_preview answers, in turn; none left: the backend refuses."""
    merged: ToolkitMergeResult = field(
        default_factory=lambda: ToolkitMergeResult(done=True, info=ToolkitInfo(enabled=True))
    )
    """What enable_toolkit answers."""
    toolkit_error: str | None = None
    """What set_shared_toolkit answers."""
    pages: list[ToolkitHistoryPageInfo | None] = field(default_factory=lambda: [])
    """What toolkit_history answers, in turn; None: the backend refuses; none left: an empty page."""
    changes: dict[str, ToolkitChangeInfo] = field(default_factory=lambda: {})
    """What toolkit_change answers by id; another id: the backend refuses."""
    held_changes: dict[str, asyncio.Future[ToolkitChangeInfo]] = field(default_factory=lambda: {})
    """Changes whose answer waits until the test gives it (before `changes`)."""
    undo_left: tuple[str, ...] = ()
    """What undo_toolkit answers it left as it is."""
    subscriptions: tuple[Account, ...] = ()
    """What subscriptions_on answers, for every machine."""
    memory: MemoryInfo | None = field(default_factory=lambda: MemoryInfo(version="3.7.5"))
    """What memory_info answers; None: the backend refuses."""
    memory_answer: Callable[[bool], MemoryInfo | None] = _memory_switched
    """What set_memory_enabled answers for a value; None: the backend refuses."""
    cleaned: Callable[[], MemoryInfo | None] = lambda: MemoryInfo(
        version="3.7.5", enabled=True, state=MemoryState.RUNNING, installed=True, data_bytes=0
    )
    """What clean_memory answers: None for a no to the question; raising refuses."""
    import_groups: tuple[MemoryImportGroup, ...] | None = ()
    """What memory_import_preview answers; None: the backend refuses."""
    imported: MemoryImportResult | None = field(default_factory=MemoryImportResult)
    """What import_memory answers; None: the backend refuses."""
    _chord: asyncio.Future[KeyChord | None] | None = None
    progress: Event[MachineProgress] = field(default_factory=Event[MachineProgress])
    this_build: str = "1.0.0+test"

    def named(self, name: str) -> list[tuple[object, ...]]:
        """The arguments of each call of `name`, in order."""
        return [arguments for called, arguments in self.calls if called == name]

    async def copy_token(self, token_id: str, entry: bool) -> bool:
        self.calls.append(("copy_token", (token_id, entry)))
        return self.copies

    def press(self, chord: KeyChord | None) -> None:
        """The key combination a recording waits for."""
        assert self._chord is not None, "nothing is recording"
        self._chord.set_result(chord)
        self._chord = None

    @property
    def recording(self) -> bool:
        return self._chord is not None

    def apply_settings(self, draft: SettingsDraft) -> CoroutineType[Any, Any, bool]:
        """Records the draft at once (the tests read it without waiting), then answers `apply_saves`."""
        self.applied.append(draft)
        saves = self.apply_saves

        async def answer() -> bool:
            await asyncio.sleep(0)
            return saves

        return answer()

    async def pick_folder(self) -> str | None:
        await asyncio.sleep(0)
        return self.folder

    async def rename_account(self, machine_id: str | None, account_id: str, name: str) -> str | None:
        self.calls.append(("rename_account", (machine_id, account_id, name)))
        await asyncio.sleep(0)
        return self.rename_error

    async def remove_account(self, row: AccountRow) -> None:
        self.calls.append(("remove_account", (row,)))
        await asyncio.sleep(0)

    async def seed_choices(
        self, machine_id: str | None, agent: AgentKind, shared_toolkit: bool = True
    ) -> tuple[SeedItem, ...]:
        self.calls.append(("seed_choices", (machine_id, agent, shared_toolkit)))
        await asyncio.sleep(0)
        return self.seeds

    async def add_folder_account(
        self,
        machine_id: str | None,
        agent: AgentKind,
        name: str,
        items: Sequence[SeedItem],
        shared_memory: bool = True,
        shared_toolkit: bool = True,
    ) -> str | None:
        self.calls.append(("add_folder_account", (machine_id, agent, name, tuple(items))))
        self.calls.append(("add_folder_extras", (shared_memory, shared_toolkit)))
        await asyncio.sleep(0)
        return self.add_error

    async def set_shared_memory(self, machine_id: str | None, account_id: str, connected: bool) -> str | None:
        self.calls.append(("set_shared_memory", (machine_id, account_id, connected)))
        await asyncio.sleep(0)
        return self.memory_error

    def toolkit_enabled(self) -> bool:
        return self.toolkit.enabled

    async def toolkit_info(self) -> ToolkitInfo:
        self.calls.append(("toolkit_info", ()))
        await asyncio.sleep(0)
        return self.toolkit

    async def toolkit_preview(
        self, machine_id: str | None, joining: str | None, choices: Mapping[str, str] | None
    ) -> ToolkitPreviewInfo:
        self.calls.append(("toolkit_preview", (machine_id, joining, dict(choices) if choices is not None else None)))
        await asyncio.sleep(0)
        if not self.previews:
            raise BackendError(BackendErrorCode.FAILED, "the toolkit cannot be read")
        return self.previews.pop(0)

    async def enable_toolkit(self, choices: Mapping[str, str]) -> ToolkitMergeResult:
        self.calls.append(("enable_toolkit", (dict(choices),)))
        await asyncio.sleep(0)
        return self.merged

    async def disable_toolkit(self) -> ToolkitInfo:
        self.calls.append(("disable_toolkit", ()))
        await asyncio.sleep(0)
        return ToolkitInfo()

    async def resolve_toolkit(self, choices: Mapping[str, str]) -> ToolkitInfo:
        self.calls.append(("resolve_toolkit", (dict(choices),)))
        await asyncio.sleep(0)
        return ToolkitInfo(enabled=True)

    async def set_shared_toolkit(
        self, machine_id: str | None, account_id: str, connected: bool, choices: Mapping[str, str] | None = None
    ) -> str | None:
        self.calls.append(
            ("set_shared_toolkit", (machine_id, account_id, connected, dict(choices) if choices is not None else None))
        )
        await asyncio.sleep(0)
        return self.toolkit_error

    async def toolkit_history(self, before: str | None, limit: int, key: str | None = None) -> ToolkitHistoryPageInfo:
        self.calls.append(("toolkit_history", (before, limit, key)))
        await asyncio.sleep(0)
        if not self.pages:
            return ToolkitHistoryPageInfo()
        page = self.pages.pop(0)
        if page is None:
            raise BackendError(BackendErrorCode.FAILED, "the history cannot be read")
        return page

    async def toolkit_change(self, record_id: str) -> ToolkitChangeInfo:
        self.calls.append(("toolkit_change", (record_id,)))
        held = self.held_changes.get(record_id)
        if held is not None:
            return await held
        await asyncio.sleep(0)
        change = self.changes.get(record_id)
        if change is None:
            raise BackendError(BackendErrorCode.FAILED, "the history cannot be read")
        return change

    async def restore_toolkit(self, record_id: str, key: str) -> ToolkitInfo:
        self.calls.append(("restore_toolkit", (record_id, key)))
        await asyncio.sleep(0)
        return ToolkitInfo(enabled=True, last_change="restored")

    async def undo_toolkit(self, record_id: str) -> ToolkitUndoResult:
        self.calls.append(("undo_toolkit", (record_id,)))
        await asyncio.sleep(0)
        return ToolkitUndoResult(info=ToolkitInfo(enabled=True), left=self.undo_left)

    async def clear_toolkit_history(self) -> ToolkitInfo:
        self.calls.append(("clear_toolkit_history", ()))
        await asyncio.sleep(0)
        return ToolkitInfo(enabled=True, last_change="cleared")

    def subscriptions_on(self, machine_id: str | None) -> tuple[Account, ...]:
        return self.subscriptions

    async def memory_info(self) -> MemoryInfo:
        self.calls.append(("memory_info", ()))
        await asyncio.sleep(0)
        if self.memory is None:
            raise BackendError(BackendErrorCode.FAILED, "no answer")
        return self.memory

    async def set_memory_enabled(self, enabled: bool) -> MemoryInfo:
        self.calls.append(("set_memory_enabled", (enabled,)))
        await asyncio.sleep(0)
        info = self.memory_answer(enabled)
        if info is None:
            raise BackendError(BackendErrorCode.STORAGE, "the disk is full")
        return info

    async def clean_memory(self) -> MemoryInfo | None:
        self.calls.append(("clean_memory", ()))
        await asyncio.sleep(0)
        return self.cleaned()

    def open_memory_browser(self) -> None:
        self.calls.append(("open_memory_browser", ()))

    async def memory_import_preview(self) -> tuple[MemoryImportGroup, ...]:
        self.calls.append(("memory_import_preview", ()))
        await asyncio.sleep(0)
        if self.import_groups is None:
            raise BackendError(BackendErrorCode.FAILED, "the folder cannot be read")
        return self.import_groups

    async def import_memory(self, choices: Sequence[MemoryImportChoice]) -> MemoryImportResult:
        self.calls.append(("import_memory", (tuple(choices),)))
        await asyncio.sleep(0)
        if self.imported is None:
            raise BackendError(BackendErrorCode.FAILED, "the store is off")
        return self.imported

    def master_name(self, machine_id: str | None, agent: AgentKind) -> str:
        return self.master

    async def set_master(self, machine_id: str | None, account_id: str) -> str | None:
        self.calls.append(("set_master", (machine_id, account_id)))
        await asyncio.sleep(0)
        return self.master_error

    async def sync_preview(
        self, machine_id: str | None, account_id: str, direction: SyncDirection, items: Sequence[SeedItem] | None
    ) -> SyncAnswer:
        self.calls.append(("sync_preview", (machine_id, account_id, direction, items)))
        await asyncio.sleep(0)
        return SyncAnswer(self.sync_report, self.sync_error)

    async def sync(
        self, machine_id: str | None, account_id: str, direction: SyncDirection, items: Sequence[SeedItem]
    ) -> SyncAnswer:
        self.calls.append(("sync", (machine_id, account_id, direction, tuple(items))))
        await asyncio.sleep(0)
        return SyncAnswer(self.sync_report, self.sync_error)

    async def list_browsers(self) -> BrowserInventory:
        self.calls.append(("list_browsers", ()))
        await asyncio.sleep(0)
        return self.browsers

    def open_browser(self, profile: BrowserProfile) -> None:
        self.calls.append(("open_browser", (profile,)))

    async def create_browser_profile(
        self, browser: BrowserKind, agent: AgentKind, account_id: str
    ) -> BrowserProfile | None:
        self.calls.append(("create_browser_profile", (browser, agent, account_id)))
        await asyncio.sleep(0)
        return self.new_profile

    def sign_in(self, machine_id: str | None, agent: AgentKind) -> None:
        self.calls.append(("sign_in", (machine_id, agent)))

    def open_add_subscription(self, machine_id: str | None, agent: AgentKind) -> None:
        self.calls.append(("open_add_subscription", (machine_id, agent)))

    def open_data_folder(self) -> None:
        self.calls.append(("open_data_folder", ()))

    async def launch_apps(self, fresh: bool) -> LaunchAppsSnapshot:
        self.calls.append(("launch_apps", (fresh,)))
        await asyncio.sleep(0)
        return self.apps

    async def install_helper(self, app_id: str) -> HelperInstallOutcome:
        self.calls.append(("install_helper", (app_id,)))
        await asyncio.sleep(0)
        return self.helper_outcome

    async def automatic_terminal(self) -> str:
        self.calls.append(("automatic_terminal", ()))
        await asyncio.sleep(0)
        return self.terminal

    async def record_hotkey(self) -> KeyChord | None:
        self._chord = asyncio.get_running_loop().create_future()
        return await self._chord

    def cancel_hotkey_recording(self) -> None:
        self.calls.append(("cancel_hotkey_recording", ()))
        if self._chord is not None:
            self.press(None)

    async def scan_versions(self, machine_id: str | None) -> VersionsSnapshot:
        self.scans += 1
        self.calls.append(("scan_versions", (machine_id,)))
        await asyncio.sleep(0)
        return self.snapshot

    async def version_feed(self, machine_id: str | None, agent: AgentKind, refresh: bool) -> AgentFeed:
        self.calls.append(("version_feed", (machine_id, agent, refresh)))
        await asyncio.sleep(0)
        if self.feed_error is not None:
            raise BackendError(BackendErrorCode.NETWORK, self.feed_error)
        return self.feeds[agent]

    async def cached_version_feed(self, machine_id: str | None, agent: AgentKind) -> AgentFeed | None:
        await asyncio.sleep(0)
        return None

    async def plan_switch(self, install: AgentInstall, version: str) -> SwitchPlan:
        await asyncio.sleep(0)
        return self.switch_plan(install, version)

    def switch_version(self, install: AgentInstall, version: str) -> None:
        self.calls.append(("switch_version", (install, version)))

    def pin_version(self, machine_id: str | None, agent: AgentKind, version: str) -> None:
        self.calls.append(("pin_version", (machine_id, agent, version)))

    async def install_methods(self, machine_id: str | None, agent: AgentKind) -> tuple[InstallMethod, ...]:
        self.calls.append(("install_methods", (machine_id, agent)))
        await asyncio.sleep(0)
        return self.methods.get(agent, ())

    async def plan_install(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> SwitchPlan:
        await asyncio.sleep(0)
        return self.install_plan

    def install_agent(self, machine_id: str | None, agent: AgentKind, method: InstallMethod) -> None:
        self.calls.append(("install_agent", (machine_id, agent, method)))

    async def plan_uninstall(self, install: AgentInstall) -> SwitchPlan:
        await asyncio.sleep(0)
        return self.uninstall_plan

    async def uninstall(self, install: AgentInstall) -> None:
        self.calls.append(("uninstall", (install,)))
        await asyncio.sleep(0)

    async def apply_freezes(self, choices: VersionChoices) -> None:
        self.calls.append(("apply_freezes", (choices,)))
        await asyncio.sleep(0)

    async def apply_server_versions(self, machine_id: str, choices: VersionChoices) -> None:
        self.calls.append(("apply_server_versions", (machine_id, choices)))
        await asyncio.sleep(0)

    # The Machines page's actions: recorded; the setup calls are not used by the settings' tests.

    async def host_key(self, address: str, port: int) -> HostKeyOffer:
        raise NotImplementedError

    async def trust_host_key(self, address: str, port: int, fingerprint: str) -> HostKeyOffer:
        raise NotImplementedError

    async def public_keys(self) -> tuple[PublicKeyFile, ...]:
        raise NotImplementedError

    async def create_key(self) -> PublicKeyFile:
        raise NotImplementedError

    async def probe(self, login: SetupLogin) -> MachineProbe:
        raise NotImplementedError

    async def set_up(self, run: str, session: str, request: SetupRequest) -> MachineRunOutcome:
        raise NotImplementedError

    async def update_machine(self, run: str, machine_id: str) -> MachineRunOutcome:
        raise NotImplementedError

    async def clean_machine(
        self, run: str, machine_id: str | None, session: str | None, data: CleanData
    ) -> MachineRunOutcome:
        raise NotImplementedError

    async def cancel_run(self, run: str) -> bool:
        return False

    def end_session(self, session: str) -> None:
        self.calls.append(("end_session", (session,)))

    async def rename_machine(self, machine_id: str, name: str) -> str | None:
        self.calls.append(("rename_machine", (machine_id, name)))
        await asyncio.sleep(0)
        return None

    async def remove_machine(self, machine: Machine) -> None:
        self.calls.append(("remove_machine", (machine.id,)))
        await asyncio.sleep(0)

    async def pick_key_file(self) -> str | None:
        return None

    def open_add_machine(self) -> None:
        self.calls.append(("open_add_machine", ()))

    def open_clean(self, machine: Machine) -> None:
        self.calls.append(("open_clean", (machine.id,)))

    async def map_folder(self, machine_id: str) -> None:
        self.calls.append(("map_folder", (machine_id,)))
        await asyncio.sleep(0)

    async def unmap_folder(self, folder: FolderState) -> None:
        self.calls.append(("unmap_folder", (folder.local_folder,)))
        await asyncio.sleep(0)

    async def set_folder_ignores(self, folder: FolderState, ignores: Sequence[str]) -> str | None:
        self.calls.append(("set_folder_ignores", (folder.local_folder, tuple(ignores))))
        await asyncio.sleep(0)
        return None

    async def resolve_folder(self, folder: FolderState, resolution: FolderResolution) -> None:
        self.calls.append(("resolve_folder", (folder.local_folder, resolution)))
        await asyncio.sleep(0)

    async def exchange_folder(self, folder: FolderState) -> None:
        self.calls.append(("exchange_folder", (folder.local_folder,)))
        await asyncio.sleep(0)

    def open_folder(self, folder: str | None) -> None:
        self.calls.append(("open_folder", (folder,)))


@dataclass
class Opened:
    """A settings view model with its fake actions and what `close` was asked."""

    view_model: SettingsViewModel
    actions: FakeSettingsActions
    closes: list[None]


def open_settings(
    actions: FakeSettingsActions | None = None,
    *,
    terminal: TerminalSetting = TerminalSetting.EMULATOR,
    show_hotkeys: bool = False,
    language: Language = Language.EN,
) -> Opened:
    """The settings as the Linux client makes them (no shortcuts page, a terminal emulator page) unless asked."""
    fake = actions if actions is not None else FakeSettingsActions()
    closes: list[None] = []
    view_model = SettingsViewModel(fake, texts_for(language), terminal, show_hotkeys, lambda: closes.append(None))
    return Opened(view_model, fake, closes)


def scan_of(
    installed: Sequence[AgentKind] = (AgentKind.CLAUDE,),
    signed_in: Sequence[AgentKind] = (),
    servers: Sequence[ServerScan] = (),
) -> SessionsSnapshot:
    """The card's last scan as the settings read it: what is installed and signed in here and on each server."""
    return SessionsSnapshot(
        sessions=(),
        usage={},
        recent=(),
        recent_folders=(),
        detailed=False,
        now=NOW,
        installed=tuple(installed),
        signed_in=tuple(signed_in),
        servers=tuple(servers),
    )


def show(
    opened: Opened,
    config: AppConfig | None = None,
    tiles: Sequence[AccountRow] = (MAIN, WORK),
    installed: Sequence[AgentKind] = (AgentKind.CLAUDE,),
    signed_in: Sequence[AgentKind] = (),
    *,
    servers: Sequence[ServerScan] = (),
    server_settings: Sequence[ServerSettings] = (),
) -> None:
    """The card hands the settings the backend's state and its tiles (CardSettings.apply)."""
    state = State(config if config is not None else saved_config(), servers=tuple(server_settings))
    opened.view_model.apply(state, tiles, scan_of(installed, signed_in, servers))
