"""Fakes for the card's and the history's view models: the actions, the settings port, the published state and data."""

from __future__ import annotations

from collections.abc import Mapping, Sequence
from dataclasses import dataclass, field
from datetime import UTC, datetime, timedelta

from agents_tray.domain import accounts, config
from agents_tray.domain.hotkeys import KeyChord
from agents_tray.presentation.card.items import RowCommands
from agents_tray.presentation.card.models import AccountRow, RecentRow, SessionRow
from agents_tray.presentation.settings.page_ids import SettingsPageId
from agents_tray.protocol.models import (
    AccountsState,
    AccountUsage,
    ActiveSession,
    AgentFeed,
    AgentInstall,
    AgentKind,
    AppConfig,
    BackendInfo,
    HelperInstallOutcome,
    HistoryFolders,
    HotkeyAction,
    InstallMethod,
    LaunchAppsSnapshot,
    LaunchHelperState,
    RecentSession,
    SeedItem,
    ServerSettings,
    SessionsSnapshot,
    SessionStatus,
    SettingsDraft,
    SwitchPlan,
    TileLook,
    TileMode,
    VersionChoices,
    VersionsSnapshot,
)

NOW = datetime.fromtimestamp(1_794_917_000, tz=UTC)
SITE = "/home/user/projects/site"


class FakeActions:
    """CardActions that record what the card asked for; `add_error` is what adding a subscription answers."""

    def __init__(self) -> None:
        self.calls: list[tuple[str, object]] = []
        self.add_error: str | None = None

    def names(self) -> list[str]:
        return [name for name, _ in self.calls]

    # CardActions

    def new_agent_on(self, tile: AccountRow, folder: str | None) -> None:
        self.calls.append(("new_agent_on", (tile.id, folder)))

    def resume(self, row: RecentRow) -> None:
        self.calls.append(("resume", row.session_id))

    async def focus(self, row: SessionRow) -> None:
        self.calls.append(("focus", row.session_id))

    def open_folder(self, folder: str | None) -> None:
        self.calls.append(("open_folder", folder))

    async def stop(self, row: SessionRow) -> None:
        self.calls.append(("stop", row.session_id))

    def set_subscription_view(self, view: TileMode) -> None:
        self.calls.append(("set_subscription_view", view))

    def set_tile_look(self, machine_id: str | None, account_id: str, look: TileLook) -> None:
        self.calls.append(("set_tile_look", (machine_id, account_id, look)))

    def show_all_tiles(self) -> None:
        self.calls.append(("show_all_tiles", None))

    def toggle_pinned_session(self, row: RecentRow) -> None:
        self.calls.append(("toggle_pinned_session", row.session_id))

    def set_history_folders(self, folders: HistoryFolders) -> None:
        self.calls.append(("set_history_folders", folders))

    # SettingsActions

    def apply_settings(self, draft: SettingsDraft) -> None:
        self.calls.append(("apply_settings", draft))

    async def pick_folder(self) -> str | None:
        return None

    async def rename_account(self, account_id: str, name: str) -> str | None:
        return None

    async def remove_account(self, row: AccountRow) -> None:
        self.calls.append(("remove_account", row.id))

    async def add_account(self, name: str, token: str) -> str | None:
        self.calls.append(("add_account", (name, token)))
        return self.add_error

    async def seed_choices(self, agent: AgentKind) -> tuple[SeedItem, ...]:
        return ()

    async def add_folder_account(self, agent: AgentKind, name: str, items: Sequence[SeedItem]) -> str | None:
        return None

    def open_setup_token(self) -> None:
        self.calls.append(("open_setup_token", None))

    def sign_in(self, agent: AgentKind) -> None:
        self.calls.append(("sign_in", agent))

    def open_data_folder(self) -> None:
        self.calls.append(("open_data_folder", None))

    async def launch_apps(self, fresh: bool) -> LaunchAppsSnapshot:
        return LaunchAppsSnapshot(apps=(), system_id="linux-terminal")

    async def install_helper(self, app_id: str) -> HelperInstallOutcome:
        return HelperInstallOutcome(state=LaunchHelperState.INSTALLED, restart_needed=False)

    def set_subscription_launch(
        self, agent: AgentKind, account_id: str, app_id: str | None, machine_id: str | None = None
    ) -> None:
        self.calls.append(("set_subscription_launch", (agent, account_id, app_id)))

    async def automatic_terminal(self) -> str:
        return ""

    async def record_hotkey(self) -> KeyChord | None:
        return None

    def cancel_hotkey_recording(self) -> None:
        pass

    async def scan_versions(self) -> VersionsSnapshot:
        raise NotImplementedError

    async def version_feed(self, agent: AgentKind, refresh: bool) -> AgentFeed:
        raise NotImplementedError

    async def cached_version_feed(self, agent: AgentKind) -> AgentFeed | None:
        return None

    async def plan_switch(self, install: AgentInstall, version: str) -> SwitchPlan:
        raise NotImplementedError

    def switch_version(self, install: AgentInstall, version: str) -> None:
        pass

    def pin_version(self, agent: AgentKind, version: str) -> None:
        pass

    async def install_methods(self, agent: AgentKind) -> tuple[InstallMethod, ...]:
        return ()

    async def plan_install(self, agent: AgentKind, method: InstallMethod) -> SwitchPlan:
        raise NotImplementedError

    def install_agent(self, agent: AgentKind, method: InstallMethod) -> None:
        pass

    async def plan_uninstall(self, install: AgentInstall) -> SwitchPlan:
        raise NotImplementedError

    async def uninstall(self, install: AgentInstall) -> None:
        pass

    async def apply_freezes(self, choices: VersionChoices) -> None:
        pass


class FakeSettings:
    """CardSettings that keep what the card handed over."""

    def __init__(self) -> None:
        self.known_folders: list[str] = []
        self.tiles: list[AccountRow] = []
        self.installed: list[AgentKind] = []
        self.closed_count = 0

    def set_known_folders(self, folders: Sequence[str]) -> None:
        self.known_folders = list(folders)

    def apply(
        self, state: object, tiles: Sequence[AccountRow], installed: Sequence[AgentKind], signed_in: object
    ) -> None:
        self.tiles = list(tiles)
        self.installed = list(installed)

    def closed(self) -> None:
        self.closed_count += 1

    def show_page(self, page: SettingsPageId) -> None:
        pass

    def begin_add_folder(self, agent: AgentKind) -> None:
        pass

    def cancel_editing(self) -> bool:
        return False

    def set_taken(self, taken: Sequence[HotkeyAction]) -> None:
        pass


@dataclass(frozen=True, slots=True)
class FakeState:
    """The backend's published state as the card reads it."""

    config: AppConfig = field(default_factory=lambda: config.defaults("/home/user"))
    accounts: AccountsState = field(default_factory=lambda: accounts.initial(NOW))
    info: BackendInfo = field(
        default_factory=lambda: BackendInfo(data_dir="/home/user/.local/share", saves_changes=True)
    )
    servers: tuple[ServerSettings, ...] = ()


class RecordingRows:
    """RowCommands whose calls are recorded."""

    def __init__(self) -> None:
        self.calls: list[tuple[str, object]] = []

    def commands(self) -> RowCommands:
        return RowCommands(
            remove_account=lambda row: self.calls.append(("remove_account", row.id)),
            focus=lambda row: self.calls.append(("focus", row.session_id)),
            open_folder=lambda folder: self.calls.append(("open_folder", folder)),
            stop=lambda row: self.calls.append(("stop", row.session_id)),
            resume=lambda row: self.calls.append(("resume", row.session_id)),
            select_account=lambda account_id: self.calls.append(("select_account", account_id)),
            tile_menu=lambda account_id: self.calls.append(("tile_menu", account_id)),
            config_menu=lambda account_id: self.calls.append(("config_menu", account_id)),
            toggle_pin=lambda row: self.calls.append(("toggle_pin", row.session_id)),
        )


def snapshot(
    *,
    sessions: Sequence[ActiveSession] = (),
    recent: Sequence[RecentSession] = (),
    recent_folders: Sequence[str] = (),
    installed: Sequence[AgentKind] = (AgentKind.CLAUDE,),
    usage: Mapping[str, AccountUsage] | None = None,
    detailed: bool = True,
    error: str | None = None,
    main_plan: str | None = "Max 5x",
) -> SessionsSnapshot:
    return SessionsSnapshot(
        sessions=tuple(sessions),
        error=error,
        usage=usage or {},
        main_plan=main_plan,
        recent=tuple(recent),
        recent_folders=tuple(recent_folders),
        detailed=detailed,
        now=NOW,
        installed=tuple(installed),
        signed_in=tuple(installed),
    )


def active_session(
    session_id: str = "abc",
    status: SessionStatus = SessionStatus.BUSY,
    *,
    cwd: str = SITE,
    account_id: str = "main",
    agent: AgentKind = AgentKind.CLAUDE,
    percent: int | None = 41,
    used: int | None = 412_000,
    window: int | None = 1_000_000,
    model: str | None = "claude-opus-5-5",
) -> ActiveSession:
    return ActiveSession(
        pid=4242,
        session_id=session_id,
        title="Fixing tests",
        status=status,
        cwd=cwd,
        account_id=account_id,
        context_percent=percent,
        used_tokens=used,
        window_tokens=window,
        model=model,
        started_at=NOW,
        proc_start=777,
        agent=agent,
    )


def recent_session(
    session_id: str,
    hours_ago: float = 1,
    title: str = "",
    *,
    cwd: str = SITE,
    agent: AgentKind = AgentKind.CLAUDE,
    account_id: str | None = None,
    prompts: str = "",
) -> RecentSession:
    return RecentSession(
        session_id=session_id,
        title=title or "Session " + session_id,
        cwd=cwd,
        last_activity=NOW - timedelta(hours=hours_ago),
        agent=agent,
        account_id=account_id,
        prompt_text=prompts,
    )
